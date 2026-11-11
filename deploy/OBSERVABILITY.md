# GKE Observability

Stack wired for the measurement Autopilot cluster:

| Signal | Path |
| --- | --- |
| **Logs** | Container stdout → Cloud Logging (`WORKLOADS`). API also emits JSON lines via NLog. |
| **Traces** | Apps (OpenTelemetry) → in-cluster OTel Collector → **Cloud Trace**. |
| **Metrics** | GKE system metrics + Managed Prometheus; app OTel metrics → Collector → **Google Managed Service for Prometheus** / Cloud Monitoring. |
| **UI** | Grafana LoadBalancer in `measurement` (Cloud Monitoring / Logging / Trace datasources) and the Cloud Monitoring dashboard from Terraform. |

## Apply order

```bash
cd deploy/terraform/infra && terraform apply
cd ../k8s && terraform apply
```

Rebuild and push `api:1` / `app:1` after the OpenTelemetry code changes so pods export OTLP.

## Grafana

- Service: `grafana` (LoadBalancer) in namespace `measurement`
- User: `admin`
- Password: Terraform output `grafana_admin_password`

## Useful filters

Cloud Logging:

```text
resource.type="k8s_container"
resource.labels.cluster_name="measurement"
resource.labels.namespace_name="measurement"
```

Cloud Trace services: `measurement-api`, `measurement-app`.
