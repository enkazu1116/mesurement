# GKE + Cloud Run hybrid

Blazor Server stays on **GKE Autopilot** (session affinity / SignalR).  
The Measurement API can run on **Cloud Run** instead of an in-cluster Deployment to scale to zero when idle.

```text
[Browser] → GKE LoadBalancer → measurement-app (Blazor)
                                      │
                                      ▼  Api__BaseUrl
                               Cloud Run measurement-api
                                      │
                                      ▼  Direct VPC + /cloudsql socket
                               Cloud SQL (private IP)
```

## Apply (hybrid)

```bash
cd deploy/terraform/infra && terraform apply -var='environment=staging'
cd ../cloudrun && terraform apply
cd ../apps && terraform apply -var='api_platform=cloudrun'
cd ../observability && terraform apply -var='alert_email=ops@example.com'
```

## Apply (API back on GKE)

```bash
cd deploy/terraform/apps && terraform apply -var='api_platform=gke'
# optional: destroy Cloud Run stack when unused
cd ../cloudrun && terraform destroy
```

## Notes

- Cloud Run uses the same `measurement-api` GSA (`cloudsql.client`) and mounts Cloud SQL via the native `/cloudsql` volume + Direct VPC egress (no Serverless VPC Access connector fee).
- Platform IAM may allow unauthenticated invoke (`allow_unauthenticated=true`); the API still requires app JWT.
- OTel on Cloud Run currently relies on stdout → Cloud Logging unless you later point OTLP at a Google exporter; in-cluster collector is GKE-local.
- Release strategies (`canary` / `blue_green`) apply to GKE workloads. Cloud Run revisions/traffic splitting can be added later.
