# GKE Observability

All Cloud Trace / Logging / Metrics / Grafana resources live in one stack:

`deploy/terraform/observability` → `modules/observability`

| Signal | Path |
| --- | --- |
| **Logs** | Container stdout → Cloud Logging (`WORKLOADS`). API also emits JSON lines via NLog. |
| **Traces** | Apps (OpenTelemetry) → in-cluster OTel Collector → **Cloud Trace**. |
| **Metrics** | GKE system metrics + Managed Prometheus; app OTel metrics → Collector → **GMP** / Cloud Monitoring. |
| **UI** | Grafana LoadBalancer + Cloud Monitoring dashboard from the observability module. |

## Apply order

```bash
cd deploy/terraform/infra && terraform apply -var='environment=staging'
cd ../apps && terraform apply
cd ../observability && terraform apply -var='alert_email=ops@example.com'
```

See also `deploy/RELIABILITY.md` (alerts/budget/backups) and `deploy/RELEASE.md` (canary / blue-green).

Rebuild and push `api:1` / `app:1` after OpenTelemetry code changes so pods export OTLP.

## Grafana

- Service: `grafana` (LoadBalancer) in namespace `measurement`
- User: `admin`
- Password: `terraform output -raw grafana_admin_password` in `deploy/terraform/observability`

## Useful filters

Cloud Logging:

```text
resource.type="k8s_container"
resource.labels.cluster_name="measurement"
resource.labels.namespace_name="measurement"
```

Cloud Trace services: `measurement-api`, `measurement-app`.
