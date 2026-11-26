# Blazor サービス層テスト一覧

実装済みチェックリスト（`dotnet test`: 97 Passed / 2 Skipped）。

凡例:

- ☑ … 実装・実行済み
- 正常 … HTTP 成功（主に 200）
- 異常 … HTTP 失敗（400 / 404 / 500 など）

---

## CustomerService

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET MCustomers | 結果: 200 → 一覧1件 |
| ☑ | 異常 | 入力: GET MCustomers | 結果: 500 → null |
| ☑ | 正常 | 入力: POST add-customer code=C001 name=顧客A | 結果: 200 → 成功レスポンス |
| ☑ | 異常 | 入力: POST add-customer | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: POST add-customer name=null | 結果: customerName= 空文字送信 |
| ☑ | 正常 | 入力: PUT edit-customer id=1 name=顧客B | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-customer | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT delete-customer id=1 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-customer | 結果: 404 → 失敗レスポンス返却 |

---

## SiteService

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET sites-customer customerId=1 | 結果: 200 → 一覧1件 |
| ☑ | 異常 | 入力: GET sites-customer | 結果: 500 → null |
| ☑ | 正常 | 入力: POST add-site customerId=1 code=S001 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-site | 結果: 400 → レスポンス返却（status未検査） |
| ☑ | 正常 | 入力: PUT edit-site id=10 name=現場B | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-site | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT delete-site id=10 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-site | 結果: 404 → 失敗レスポンス返却 |

---

## BuildingService

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET buildings-site siteId=10 | 結果: 200 → 一覧1件 |
| ☑ | 異常 | 入力: GET buildings-site | 結果: 500 → null |
| ☑ | 正常 | 入力: POST add-building siteId=10 number=2 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-building | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT edit-building id=20 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-building | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: POST copy-building-append source=20 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST copy-building-append | 結果: 400 → レスポンス返却（status未検査） |
| ☑ | 正常 | 入力: POST copy-building-insertbefore anchor=1 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST copy-building-insertbefore | 結果: 400 → レスポンス返却（status未検査） |
| ☑ | 正常 | 入力: PUT delete-building buildingId=20 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-building | 結果: 404 → 失敗レスポンス返却 |

---

## FloorService

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET floors-building buildingId=20 | 結果: 200 → 一覧1件 |
| ☑ | 異常 | 入力: GET floors-building | 結果: 500 → null |
| ☑ | 正常 | 入力: POST add-floor buildingId=20 floorNumber=2 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-floor | 結果: 400 → null |
| ☑ | 正常 | 入力: POST edit-floor id=30 floorNumber=3 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST edit-floor | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: POST copy-floor-append source=30 copyRooms=True | 結果: 200 → true |
| ☑ | 異常 | 入力: POST copy-floor-append | 結果: 400 → false |
| ☑ | 正常 | 入力: POST copy-floor-append（InsertBefore現行）buildingId=20 | 結果: 200 → true |
| ☑ | 異常 | 入力: POST copy-floor-append（InsertBefore現行） | 結果: 400 → false |
| ☑ | 正常 | 入力: PUT delete-floor floorId=30 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-floor | 結果: 404 → 失敗レスポンス返却 |

---

## RoomService

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: POST add-room floorId=30 roomNumber=101 templateId=39 | 結果: 200 → Room id=40 |
| ☑ | 異常 | 入力: POST add-room | 結果: 400 → null |
| ☑ | 正常 | 入力: POST add-room templateId=55 | 結果: クエリに floorPlanTemplateId=55 |
| ☑ | 正常 | 入力: POST add-room insertRoomNumber=100 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-room insert | 結果: 400 → レスポンス返却 |
| ☑ | 正常 | 入力: POST copy-room-append sourceRoomId=40 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST copy-room-append | 結果: 400 → レスポンス返却 |
| ☑ | 正常 | 入力: POST copy-room-insertbefore anchor=101 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST copy-room-insertbefore | 結果: 400 → レスポンス返却 |
| ☑ | 正常 | 入力: PUT delete-room roomId=40 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-room | 結果: 400 → レスポンス返却 |
| ☑ | 正常 | 入力: PUT edit-room id=40 roomNumber=201 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-room | 結果: 400 → 失敗レスポンス返却 |

---

## FloorPlanService（窓配置）

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET floorplans-room roomId=40 | 結果: 200 → FloorPlan id=50 |
| ☑ | 異常 | 入力: GET floorplans-room | 結果: 500 → null |
| ☑ | 正常 | 入力: PUT edit-floorplan id=50 name=更新間取り | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-floorplan | 結果: 400 → 失敗レスポンス返却 |

---

## WindowNumberService（窓配置）

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET get-windownumber id=60 | 結果: 200 → WindowNumber |
| ☑ | 異常 | 入力: GET get-windownumber | 結果: 404 → null |
| ☑ | 正常 | 入力: POST add-windownumber [list] | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-windownumber | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT edit-windownumber [list] | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-windownumber | 結果: 400 → 失敗レスポンス返却 |

---

## WindowDetailService（窓配置）

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET getwindowdetail windowNumberId=60 | 結果: 200 → Detail id=70 |
| ☑ | 異常 | 入力: GET getwindowdetail | 結果: 500 → null |
| ☑ | 正常 | 入力: PUT edit-windowdetail manufacturer=メーカーA | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-windowdetail | 結果: 400 → 失敗レスポンス返却 |

---

## FloorPlanTemplateService（窓配置テンプレ）

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET floorplan-templates | 結果: 200 → 一覧1件 |
| ☑ | 異常 | 入力: GET floorplan-templates | 結果: 500 → null |
| ☑ | 正常 | 入力: GET floorplan-template id=50 | 結果: 200 → 1件 |
| ☑ | 異常 | 入力: GET floorplan-template | 結果: 404 → null |
| ☑ | 正常 | 入力: POST add-floorplantemplate（InsertUser/UpdateUser→空） | 結果: 200 → id=50 |
| ☑ | 異常 | 入力: POST add-floorplantemplate | 結果: 400 → null |
| ☑ | 正常 | 入力: PUT edit-floorplantemplate | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-floorplantemplate | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT delete-floorplantemplate id=50 | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT delete-floorplantemplate | 結果: 404 → 失敗レスポンス返却 |

---

## WindowNumberTemplateService（窓配置テンプレ）

| | 区分 | 入力 | 結果 |
|---|---|---|---|
| ☑ | 正常 | 入力: GET get-windownumbertemplate id=60 | 結果: 200 → 1件 |
| ☑ | 異常 | 入力: GET get-windownumbertemplate | 結果: 404 → null |
| ☑ | 正常 | 入力: POST add-windownumbertemplate [list] | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: POST add-windownumbertemplate | 結果: 400 → 失敗レスポンス返却 |
| ☑ | 正常 | 入力: PUT edit-windownumbertemplate [list] | 結果: 200 → 成功 |
| ☑ | 異常 | 入力: PUT edit-windownumbertemplate | 結果: 400 → 失敗レスポンス返却 |

---

## 補足

- 異常系の「失敗レスポンス返却」は、catch 後も `HttpResponseMessage` が残る現行挙動を指す。
- `FloorService.CopyFloorInsertBefore` は現行どおり `copy-floor-append` を叩くことを検証している。
- 画面（bUnit）は対象外。
