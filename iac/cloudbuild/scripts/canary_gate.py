#!/usr/bin/env python3
"""カナリアリビジョンの健全性を Cloud Monitoring の指標で判定する。

Cloud Build（cloud-sdk:slim）から呼ばれる。外部ライブラリは使わない。

判定に使う指標（どちらもリビジョン単位）:
  - run.googleapis.com/request_count     … 5xx の割合
  - run.googleapis.com/request_latencies … P95 レイテンシ（max_p95_ms=0 なら判定しない）

終了コード:
  0  … 合格（昇格してよい）
  10 … 不合格（ロールバックすべき）
  20 … リクエスト数が min_requests 未満で判定できない
  1  … 指標の取得に失敗した（呼び出し側はロールバック扱いにする）

アクセストークンは環境変数 ACCESS_TOKEN で受け取る（gcloud auth print-access-token）。
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys
import urllib.parse
import urllib.request
from datetime import datetime, timezone

MONITORING_API = "https://monitoring.googleapis.com/v3"

EXIT_PASS = 0
EXIT_FAIL = 10
EXIT_LOW_TRAFFIC = 20


def parse_args() -> argparse.Namespace:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--project", required=True)
    p.add_argument("--service", required=True)
    p.add_argument("--revision", required=True)
    p.add_argument("--start", required=True, help="判定窓の開始（RFC3339, UTC）")
    p.add_argument("--max-5xx-ratio", type=float, required=True)
    p.add_argument("--max-p95-ms", type=float, required=True, help="0 ならレイテンシを判定しない")
    p.add_argument("--min-requests", type=int, required=True)
    return p.parse_args()


def list_time_series(project: str, token: str, params: dict[str, str]) -> list[dict]:
    series: list[dict] = []
    page_token = ""
    while True:
        query = dict(params)
        if page_token:
            query["pageToken"] = page_token
        url = f"{MONITORING_API}/projects/{project}/timeSeries?{urllib.parse.urlencode(query)}"
        req = urllib.request.Request(url, headers={"Authorization": f"Bearer {token}"})
        with urllib.request.urlopen(req, timeout=30) as resp:
            body = json.load(resp)
        series.extend(body.get("timeSeries", []))
        page_token = body.get("nextPageToken", "")
        if not page_token:
            return series


def point_value(point: dict) -> float:
    value = point.get("value", {})
    if "int64Value" in value:
        return float(value["int64Value"])
    if "doubleValue" in value:
        return float(value["doubleValue"])
    return 0.0


def main() -> int:
    args = parse_args()
    token = os.environ.get("ACCESS_TOKEN", "")
    if not token:
        print("ACCESS_TOKEN is empty", file=sys.stderr)
        return 1

    start = datetime.fromisoformat(args.start.replace("Z", "+00:00"))
    end = datetime.now(timezone.utc)
    # 窓全体を 1 点に集約する（最小 60 秒）
    window_sec = max(60, math.ceil((end - start).total_seconds()))

    base_filter = (
        'resource.type="cloud_run_revision"'
        f' AND resource.labels.service_name="{args.service}"'
        f' AND resource.labels.revision_name="{args.revision}"'
    )
    interval = {
        "interval.startTime": start.strftime("%Y-%m-%dT%H:%M:%SZ"),
        "interval.endTime": end.strftime("%Y-%m-%dT%H:%M:%SZ"),
        "aggregation.alignmentPeriod": f"{window_sec}s",
    }

    # ----- リクエスト数（レスポンスクラス別） -----
    counts = list_time_series(args.project, token, {
        **interval,
        "filter": f'{base_filter} AND metric.type="run.googleapis.com/request_count"',
        "aggregation.perSeriesAligner": "ALIGN_DELTA",
        "aggregation.crossSeriesReducer": "REDUCE_SUM",
        "aggregation.groupByFields": "metric.labels.response_code_class",
    })
    total = 0.0
    errors_5xx = 0.0
    for ts in counts:
        klass = ts.get("metric", {}).get("labels", {}).get("response_code_class", "")
        n = sum(point_value(p) for p in ts.get("points", []))
        total += n
        if klass == "5xx":
            errors_5xx += n

    # ----- P95 レイテンシ -----
    p95_ms = None
    if args.max_p95_ms > 0:
        latencies = list_time_series(args.project, token, {
            **interval,
            "filter": f'{base_filter} AND metric.type="run.googleapis.com/request_latencies"',
            "aggregation.perSeriesAligner": "ALIGN_DELTA",
            "aggregation.crossSeriesReducer": "REDUCE_PERCENTILE_95",
        })
        values = [point_value(p) for ts in latencies for p in ts.get("points", [])]
        p95_ms = max(values) if values else None

    ratio = (errors_5xx / total) if total > 0 else 0.0
    summary = {
        "service": args.service,
        "revision": args.revision,
        "window_sec": window_sec,
        "requests": int(total),
        "errors_5xx": int(errors_5xx),
        "ratio_5xx": round(ratio, 4),
        "p95_ms": None if p95_ms is None else round(p95_ms, 1),
        "max_5xx_ratio": args.max_5xx_ratio,
        "max_p95_ms": args.max_p95_ms,
        "min_requests": args.min_requests,
    }

    reasons: list[str] = []
    # 件数が少なくても 5xx が閾値件数を超えていれば不合格にする（低トラフィックでの見逃し防止）
    if errors_5xx > 0 and ratio > args.max_5xx_ratio and errors_5xx >= max(1, args.min_requests * args.max_5xx_ratio):
        reasons.append(f"5xx ratio {ratio:.2%} > {args.max_5xx_ratio:.2%}")
    if total >= args.min_requests and p95_ms is not None and p95_ms > args.max_p95_ms:
        reasons.append(f"P95 {p95_ms:.0f}ms > {args.max_p95_ms:.0f}ms")

    if reasons:
        summary["result"] = "fail"
        summary["reasons"] = reasons
        print(json.dumps(summary, ensure_ascii=False))
        return EXIT_FAIL

    if total < args.min_requests:
        summary["result"] = "low_traffic"
        print(json.dumps(summary, ensure_ascii=False))
        return EXIT_LOW_TRAFFIC

    summary["result"] = "pass"
    print(json.dumps(summary, ensure_ascii=False))
    return EXIT_PASS


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as exc:  # 取得失敗は呼び出し側でロールバック扱い
        print(f"canary gate error: {exc}", file=sys.stderr)
        sys.exit(1)
