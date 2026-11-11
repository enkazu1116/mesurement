# Terraform layout

```text
deploy/terraform/
  modules/           # reusable building blocks
  infra/             # GCP platform (VPC, GKE, Cloud SQL, AR, app GSAs)
  apps/              # in-cluster API + Blazor workloads
  observability/     # Cloud Trace/Logging/Metrics + OTel Collector + Grafana
```

## Apply order

```bash
cd deploy/terraform/infra && terraform apply
cd ../apps && terraform apply
cd ../observability && terraform apply
```

`apps` points OTLP at the in-cluster collector DNS name; apply `observability` before expecting traces/metrics to land in Google Cloud.
