# Reliability: alerts, cost, backups

現状のギャップだった「通知なしアラート」「バックアップ無効」「コスト監視なし」を、環境プロファイルと observability スタックで埋めています。

## Environment profiles (`infra.environment`)

| Profile | SQL | Backups | PITR | Notes |
| --- | --- | --- | --- | --- |
| `dev` (default) | stopped (`NEVER`), micro, zonal | off | off | コスト最小。動かして使う前に start が必要 |
| `staging` | always on | 7 days | off | 日常検証・自動バックアップ |
| `prod` | HA regional + larger tier | 14 days | on | 本番想定（コスト増） |

```bash
cd deploy/terraform/infra
terraform apply -var='environment=staging'
```

## Alerts & notifications (`observability`)

Policies (wired when channels are set):

- Container restart rate
- API ERROR log rate (log-based metric)
- Container memory pressure
- Cloud SQL CPU / disk
- Optional external uptime check on the web LB `/health`

```bash
cd deploy/terraform/observability
terraform apply \
  -var='alert_email=ops@example.com' \
  -var='alert_webhook_url=https://hooks.slack.com/services/...' \
  -var='uptime_check_host=34.x.x.x' \
  -var='billing_account_id=XXXXXX-XXXXXX-XXXXXX' \
  -var='monthly_budget_amount=15000'
```

Budget alerts fire at 50% / 90% / 100% of the monthly amount (default JPY 15,000).

## Failure playbook (short)

1. Alert fires → Cloud Monitoring / Cloud Logging / Cloud Trace
2. If during a release → roll back canary (scale canary to 0) or flip `active_slot` back
3. If SQL-related → check activation policy / backups / restore from automated backup
4. If cost → check budget dashboard; stop idle SQL (`environment=dev`) or shrink release replicas
