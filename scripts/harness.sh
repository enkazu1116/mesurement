#!/usr/bin/env bash
# =============================================================================
# C# / .NET 品質ハーネス & CI ランナー (時間計測・PC負荷監視付き)
#
# 使い方:
#   ./scripts/harness.sh [--mode quick|ci|full] [--strict] [--strict-format]
#
# モード:
#   quick : 静的解析ビルド + 脆弱性監査 + フォーマット検査 + Blazor単体/Arch + API Arch (Docker不要)
#   ci    : quick + API PostgreSQL統合テスト (Testcontainers) + カバレッジ集計 (ReportGenerator)
#   full  : ci + ミューテーションテスト (Stryker.NET)
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
cd "${REPO_ROOT}"

MODE="ci"
STRICT_HARNESS="false"
STRICT_FORMAT="false"
STRICT_AUDIT="false"
REPORT_DIR="${REPO_ROOT}/harness-reports"
METRICS_RAW="${REPORT_DIR}/resource-samples.csv"
STEP_RESULTS="${REPORT_DIR}/step-results.tsv"

while [[ $# -gt 0 ]]; do
    case "$1" in
        --mode)
            MODE="${2:-ci}"
            shift 2
            ;;
        --strict)
            STRICT_HARNESS="true"
            shift
            ;;
        --strict-format)
            STRICT_FORMAT="true"
            shift
            ;;
        --strict-audit)
            STRICT_AUDIT="true"
            shift
            ;;
        -h|--help)
            sed -n '2,14p' "$0"
            exit 0
            ;;
        *)
            echo "Unknown option: $1" >&2
            exit 2
            ;;
    esac
done

mkdir -p "${REPORT_DIR}"
rm -f "${METRICS_RAW}" "${STEP_RESULTS}"
echo "timestamp,step,cpu_pct,mem_used_mb,mem_avail_mb,load1" > "${METRICS_RAW}"
printf "step\tstatus\tduration_sec\tavg_cpu_pct\tmax_cpu_pct\tavg_mem_mb\tmax_mem_mb\tmax_load1\tnotes\n" > "${STEP_RESULTS}"

# -----------------------------------------------------------------------------
# PC負荷サンプラー (バックグラウンドで0.5秒間隔で /proc/stat, /proc/meminfo を監視)
# -----------------------------------------------------------------------------
MONITOR_PID=""
CURRENT_STEP_FILE="${REPORT_DIR}/.current_step"
echo "init" > "${CURRENT_STEP_FILE}"

start_monitor() {
    python3 - "${METRICS_RAW}" "${CURRENT_STEP_FILE}" <<'PYEOF' &
import sys, time

out_path = sys.argv[1]
step_path = sys.argv[2]

def read_cpu():
    with open("/proc/stat", "r") as f:
        parts = f.readline().split()[1:]
    vals = [int(x) for x in parts]
    idle = vals[3] + (vals[4] if len(vals) > 4 else 0)
    total = sum(vals)
    return idle, total

def read_mem():
    info = {}
    with open("/proc/meminfo", "r") as f:
        for line in f:
            k, v = line.split(":", 1)
            info[k.strip()] = int(v.strip().split()[0])
    total_kb = info.get("MemTotal", 0)
    avail_kb = info.get("MemAvailable", 0)
    used_kb = max(0, total_kb - avail_kb)
    return used_kb / 1024.0, avail_kb / 1024.0

def read_load1():
    with open("/proc/loadavg", "r") as f:
        return float(f.read().split()[0])

prev_idle, prev_total = read_cpu()
with open(out_path, "a", buffering=1) as out:
    while True:
        time.sleep(0.5)
        idle, total = read_cpu()
        d_idle = idle - prev_idle
        d_total = total - prev_total
        cpu_pct = 0.0 if d_total <= 0 else (1.0 - d_idle / d_total) * 100.0
        prev_idle, prev_total = idle, total
        mem_used, mem_avail = read_mem()
        load1 = read_load1()
        try:
            with open(step_path, "r") as sf:
                step = sf.read().strip()
        except Exception:
            step = "unknown"
        out.write(f"{time.time():.3f},{step},{cpu_pct:.1f},{mem_used:.1f},{mem_avail:.1f},{load1:.2f}\n")
PYEOF
    MONITOR_PID=$!
}

stop_monitor() {
    if [[ -n "${MONITOR_PID}" ]] && kill -0 "${MONITOR_PID}" 2>/dev/null; then
        kill "${MONITOR_PID}" 2>/dev/null || true
        wait "${MONITOR_PID}" 2>/dev/null || true
    fi
}
trap stop_monitor EXIT

# -----------------------------------------------------------------------------
# ステップ実行ヘルパー (時間・ステータス・負荷集計)
# -----------------------------------------------------------------------------
OVERALL_FAILED=0

run_step() {
    local step_id="$1"
    local step_label="$2"
    local allow_fail="$3"
    shift 3

    echo ""
    echo "=================================================================="
    echo "[HARNESS] ${step_label} (${step_id})"
    echo "=================================================================="
    echo "${step_id}" > "${CURRENT_STEP_FILE}"

    local start_ts end_ts duration rc
    start_ts=$(python3 -c 'import time; print(f"{time.time():.3f}")')
    set +e
    "$@"
    rc=$?
    set -e
    end_ts=$(python3 -c 'import time; print(f"{time.time():.3f}")')
    duration=$(python3 -c "print(f'{${end_ts} - ${start_ts}:.2f}')")

    # サンプラーが最低1点記録するのを少し待つ
    sleep 0.6

    local status_str="PASS"
    local note=""
    if [[ ${rc} -ne 0 ]]; then
        if [[ "${allow_fail}" == "true" ]]; then
            status_str="WARN"
            note="exit=${rc} (advisory)"
        else
            status_str="FAIL"
            note="exit=${rc}"
            OVERALL_FAILED=1
        fi
    fi

    # 該当ステップの負荷統計を算出
    local stats
    stats=$(python3 - "${METRICS_RAW}" "${step_id}" <<'PYEOF'
import csv, sys
path, target = sys.argv[1], sys.argv[2]
cpus, mems, loads = [], [], []
with open(path, "r") as f:
    for row in csv.DictReader(f):
        if row["step"] == target:
            cpus.append(float(row["cpu_pct"]))
            mems.append(float(row["mem_used_mb"]))
            loads.append(float(row["load1"]))
if not cpus:
    print("0.0\t0.0\t0.0\t0.0\t0.00")
else:
    print(f"{sum(cpus)/len(cpus):.1f}\t{max(cpus):.1f}\t{sum(mems)/len(mems):.1f}\t{max(mems):.1f}\t{max(loads):.2f}")
PYEOF
)
    printf "%s\t%s\t%s\t%s\t%s\n" "${step_label}" "${status_str}" "${duration}" "${stats}" "${note}" >> "${STEP_RESULTS}"
    echo "[HARNESS] ${step_label} -> ${status_str} (${duration}s)"
}

# -----------------------------------------------------------------------------
# メイン実行
# -----------------------------------------------------------------------------
TOTAL_START=$(python3 -c 'import time; print(f"{time.time():.3f}")')
start_monitor

BUILD_PROPS="-p:StrictHarness=${STRICT_HARNESS}"

# 1. ローカル .NET ツール復元
run_step "tool_restore" "Restore .NET local tools" "false" \
    dotnet tool restore

# 2. ビルド + 全 Roslyn 静的解析 + NuGetAudit
run_step "build_blazor" "Build & Static Analysis (Blazor)" "false" \
    dotnet build MeasurementApp_BlazorServer/MeasurementApp.Server.sln --no-incremental ${BUILD_PROPS}

run_step "build_api" "Build & Static Analysis (API)" "false" \
    dotnet build MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.sln --no-incremental ${BUILD_PROPS}

# 3. フォーマット検証 (CSharpier)
FORMAT_ALLOW_FAIL="true"
if [[ "${STRICT_FORMAT}" == "true" ]]; then
    FORMAT_ALLOW_FAIL="false"
fi
run_step "format_check" "Format Check (CSharpier)" "${FORMAT_ALLOW_FAIL}" \
    dotnet csharpier check MeasurementApp_BlazorServer MeasurementSystemAPI_Ver1.0.5.1

# 4. 依存パッケージ脆弱性監査 (OWASP Dependency-Check 相当)
AUDIT_ALLOW_FAIL="true"
if [[ "${STRICT_AUDIT}" == "true" ]]; then
    AUDIT_ALLOW_FAIL="false"
fi
run_step "vuln_audit" "Vulnerability Audit (NuGet)" "${AUDIT_ALLOW_FAIL}" \
    bash -c '
        out_blazor=$(dotnet list MeasurementApp_BlazorServer/MeasurementApp.Server.sln package --vulnerable --include-transitive)
        out_api=$(dotnet list MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.sln package --vulnerable --include-transitive)
        echo "$out_blazor"
        echo "$out_api"
        if echo "$out_blazor$out_api" | grep -qE "Critical|High"; then
            echo "WARNING: High/Critical vulnerable packages detected!" >&2
            exit 1
        fi
    '

# 5. Blazor 単体テスト + アーキテクチャテスト + カバレッジ
rm -rf MeasurementApp_BlazorServer/MeasurementApp.Server.Tests/TestResults
run_step "test_blazor" "Unit & Architecture Tests (Blazor)" "false" \
    dotnet test MeasurementApp_BlazorServer/MeasurementApp.Server.Tests/MeasurementApp.Server.Tests.csproj \
        --no-build \
        --collect:"XPlat Code Coverage" \
        --logger "trx;LogFileName=blazor-tests.trx"

# 5b. ドメイン単体テスト (DB・Docker 不要。全モードで実行)
rm -rf MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests/TestResults
run_step "test_domain" "Unit Tests (Domain)" "false" \
    dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests/MeasurementSystem.Domain.Tests.csproj \
        --no-build \
        --collect:"XPlat Code Coverage" \
        --logger "trx;LogFileName=domain-tests.trx"

# 6. API テスト (quick はアーキテクチャ/単体テストのみ、ci/full は Testcontainers 含む全テスト)
rm -rf MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/TestResults
if [[ "${MODE}" == "quick" ]]; then
    run_step "test_api_quick" "Architecture & Unit Tests (API quick)" "false" \
        dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/MeasurementSystemAPI.Tests.csproj \
            --no-build \
            --filter "Category=Architecture|FullyQualifiedName~PasswordHasherTests|FullyQualifiedName~IapJwtValidatorTests|FullyQualifiedName~AppUserAuthenticatorTests" \
            --collect:"XPlat Code Coverage"
else
    run_step "test_api_full" "Integration & Architecture Tests (API + PostgreSQL)" "false" \
        dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/MeasurementSystemAPI.Tests.csproj \
            --no-build \
            --collect:"XPlat Code Coverage" \
            --logger "trx;LogFileName=api-tests.trx"
fi

# 7. カバレッジレポート生成 (ReportGenerator)
if [[ "${MODE}" == "ci" || "${MODE}" == "full" ]]; then
    run_step "coverage_report" "Coverage Report (ReportGenerator)" "false" \
        dotnet reportgenerator \
            "-reports:MeasurementApp_BlazorServer/MeasurementApp.Server.Tests/TestResults/**/coverage.cobertura.xml;MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/TestResults/**/coverage.cobertura.xml;MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests/TestResults/**/coverage.cobertura.xml" \
            "-targetdir:${REPORT_DIR}/coverage" \
            "-reporttypes:Html;MarkdownSummaryGithub;JsonSummary"
fi

# 8. ミューテーションテスト (Stryker.NET) - full モードのみ
if [[ "${MODE}" == "full" ]]; then
    run_step "mutation_blazor" "Mutation Testing (Stryker Blazor)" "false" \
        bash -c 'cd MeasurementApp_BlazorServer/MeasurementApp.Server.Tests && dotnet stryker --config-file stryker-config.json'

    run_step "mutation_api" "Mutation Testing (Stryker API Security)" "false" \
        bash -c 'cd MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests && dotnet stryker --config-file stryker-config.json'
fi

echo "done" > "${CURRENT_STEP_FILE}"
stop_monitor
TOTAL_END=$(python3 -c 'import time; print(f"{time.time():.3f}")')
TOTAL_DURATION=$(python3 -c "print(f'{${TOTAL_END} - ${TOTAL_START}:.2f}')")

# -----------------------------------------------------------------------------
# サマリーレポート生成 (Markdown & JSON)
# -----------------------------------------------------------------------------
python3 - "${STEP_RESULTS}" "${METRICS_RAW}" "${REPORT_DIR}/latest-report.md" "${REPORT_DIR}/latest-metrics.json" "${MODE}" "${TOTAL_DURATION}" <<'PYEOF'
import csv, json, os, platform, sys

step_tsv, raw_csv, md_out, json_out, mode, total_dur = sys.argv[1:7]

steps = []
with open(step_tsv, "r") as f:
    for row in csv.DictReader(f, delimiter="\t"):
        steps.append(row)

all_cpu, all_mem, all_load = [], [], []
with open(raw_csv, "r") as f:
    for row in csv.DictReader(f):
        all_cpu.append(float(row["cpu_pct"]))
        all_mem.append(float(row["mem_used_mb"]))
        all_load.append(float(row["load1"]))

mem_total_mb = 0.0
with open("/proc/meminfo", "r") as f:
    for line in f:
        if line.startswith("MemTotal:"):
            mem_total_mb = int(line.split()[1]) / 1024.0
            break

summary = {
    "mode": mode,
    "total_duration_sec": float(total_dur),
    "host": {
        "cpu_cores": os.cpu_count(),
        "mem_total_mb": round(mem_total_mb, 1),
        "platform": platform.platform(),
    },
    "overall_load": {
        "avg_cpu_pct": round(sum(all_cpu)/len(all_cpu), 1) if all_cpu else 0.0,
        "peak_cpu_pct": round(max(all_cpu), 1) if all_cpu else 0.0,
        "avg_mem_used_mb": round(sum(all_mem)/len(all_mem), 1) if all_mem else 0.0,
        "peak_mem_used_mb": round(max(all_mem), 1) if all_mem else 0.0,
        "peak_load1": round(max(all_load), 2) if all_load else 0.0,
    },
    "steps": steps,
}

with open(json_out, "w") as f:
    json.dump(summary, f, indent=2, ensure_ascii=False)

lines = [
    f"# Harness Execution Report (mode: `{mode}`)",
    "",
    f"- **Total Duration**: `{total_dur}s`",
    f"- **Host**: `{os.cpu_count()} vCPU` / `{mem_total_mb:.0f} MB RAM`",
    f"- **Overall CPU**: Avg `{summary['overall_load']['avg_cpu_pct']}%` / Peak `{summary['overall_load']['peak_cpu_pct']}%`",
    f"- **Overall Memory**: Avg `{summary['overall_load']['avg_mem_used_mb']} MB` / Peak `{summary['overall_load']['peak_mem_used_mb']} MB`",
    f"- **Peak Load Avg (1m)**: `{summary['overall_load']['peak_load1']}`",
    "",
    "| Step | Status | Duration (s) | Avg CPU (%) | Peak CPU (%) | Avg Mem (MB) | Peak Mem (MB) | Peak Load1 | Notes |",
    "| :--- | :---: | ---: | ---: | ---: | ---: | ---: | ---: | :--- |",
]
for s in steps:
    lines.append(
        f"| {s['step']} | {s['status']} | {s['duration_sec']} | {s['avg_cpu_pct']} | {s['max_cpu_pct']} | {s['avg_mem_mb']} | {s['max_mem_mb']} | {s['max_load1']} | {s['notes']} |"
    )

report_text = "\n".join(lines) + "\n"
with open(md_out, "w") as f:
    f.write(report_text)

print("\n" + report_text)
PYEOF

exit "${OVERALL_FAILED}"
