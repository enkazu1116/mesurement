# Release strategies

`apps` stack supports three strategies via `-var='release_strategy=...'`.

## rolling (default)

Single Deployment, `maxUnavailable=0` / `maxSurge=1`.  
Use for low-risk config/image bumps.

```bash
cd deploy/terraform/apps
terraform apply -var='release_strategy=rolling'
```

## canary

Two Deployments share the Service (`app=` selector). Traffic ≈ replica ratio.

```bash
# 1) start canary (~33% if stable=2, canary=1)
terraform apply \
  -var='release_strategy=canary' \
  -var='stable_replicas=2' \
  -var='canary_replicas=1' \
  -var='api_canary_image=asia-northeast1-docker.pkg.dev/PROJECT/measurement/api:2' \
  -var='app_canary_image=asia-northeast1-docker.pkg.dev/PROJECT/measurement/app:2'

# 2) promote: point primary image to the new tag and switch back to rolling
# or raise canary_replicas / lower stable_replicas gradually

# 3) abort: canary_replicas=0 (or re-apply rolling with previous image)
```

## blue_green

Blue and green Deployments; Service selects `slot=active_slot` only.

```bash
# deploy new build onto the idle slot (example: active=blue, ship green)
terraform apply \
  -var='release_strategy=blue_green' \
  -var='active_slot=blue' \
  -var='idle_replicas=1' \
  -var='api_green_image=.../api:2' \
  -var='app_green_image=.../app:2'

# cut over
terraform apply \
  -var='release_strategy=blue_green' \
  -var='active_slot=green' \
  -var='idle_replicas=1' \
  -var='api_green_image=.../api:2' \
  -var='app_green_image=.../app:2'

# instant rollback: active_slot=blue
```

## When to use which

| Change type | Suggested strategy |
| --- | --- |
| Docs / tiny config | `rolling` |
| App logic / API contract risk | `canary` |
| Major version / risky migration | `blue_green` (warm idle with `idle_replicas=1`) |

Watch restart / error / uptime alerts in `observability` during the soak window before promoting.
