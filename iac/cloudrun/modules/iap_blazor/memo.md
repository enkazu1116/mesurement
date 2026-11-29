# Blazor 前面 LB + IAP + Cloud Armor

## 構成
Browser → HTTPS LB → **Cloud Armor（WAF）** → IAP → Cloud Run（Blazor）

## Cloud Armor で入れているもの
1. **Per-IP rate limit**（throttle → 429）
2. **OWASP CRS 4.22 preconfigured WAF**  
   sqli / xss / lfi / rfi / rce / protocolattack / scannerdetection / sessionfixation  
   sensitivity 既定 1（誤検知を抑える）
3. **preview モード**（`waf_preview_mode=true`）  
   ルールは評価・ログするが遮断しない。dev 導入時向け。

## 注意
- Cloud Armor は **外部 HTTPS LB があるときだけ**有効（`enable_iap_blazor=true`）。
- Adaptive Protection は Managed Protection Plus が必要な場合があるため既定オフ。
- SignalR の再接続が多いとレート制限に当たりうる。必要なら `rate_limit_requests_per_interval` を上げる。
