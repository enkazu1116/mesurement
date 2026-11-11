# Terraform layout

```text
deploy/terraform/
  modules/           # reusable building blocks
  infra/             # GCP platform (VPC, GKE, Cloud SQL, AR, identities)
  cloudrun/          # optional Measurement API on Cloud Run
  apps/              # Blazor on GKE (+ API on GKE when api_platform=gke)
  observability/     # Trace/Logging/Metrics, Cloud Monitoring, alerts, budget
```

## Apply order (GKE-only API)

```bash
cd deploy/terraform/infra && terraform apply -var='environment=staging'
cd ../apps && terraform apply -var='api_platform=gke'
cd ../observability && terraform apply -var='alert_email=ops@example.com'
```

## Apply order (hybrid: API on Cloud Run)

```bash
cd deploy/terraform/infra && terraform apply -var='environment=staging'
cd ../cloudrun && terraform apply
cd ../apps && terraform apply -var='api_platform=cloudrun'
cd ../observability && terraform apply -var='alert_email=ops@example.com'
```

## Related docs

- `deploy/HYBRID.md` — GKE + Cloud Run pattern
- `deploy/RELIABILITY.md` — backups, cost budget, alert notifications
- `deploy/RELEASE.md` — rolling / canary / blue-green (GKE)
- `deploy/OBSERVABILITY.md` — telemetry path
