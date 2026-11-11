# Terraform layout

```text
deploy/terraform/
  modules/           # reusable building blocks
  infra/             # GCP platform (VPC, GKE, Cloud SQL, AR, identities)
  apps/              # API + Blazor workloads + release strategy
  observability/     # Trace/Logging/Metrics, Cloud Monitoring, alerts, budget
```

## Apply order

```bash
cd deploy/terraform/infra && terraform apply -var='environment=staging'
cd ../apps && terraform apply -var='release_strategy=rolling'
cd ../observability && terraform apply -var='alert_email=ops@example.com'
```

## Related docs

- `deploy/RELIABILITY.md` — backups, cost budget, alert notifications, failure playbook
- `deploy/RELEASE.md` — rolling / canary / blue-green
- `deploy/OBSERVABILITY.md` — telemetry path
