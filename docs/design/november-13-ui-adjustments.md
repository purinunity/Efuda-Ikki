# 11月13日 カットイン・リザルト配置 技術設計書

## 1. 基本情報と承認

| 項目 | 内容 |
| --- | --- |
| 機能 ID | NOV13-UI |
| 設計書パス | docs/design/november-13-ui-adjustments.md |
| 改訂 / 状態 | 1 / Implemented |
| 作成者 / 作成・更新日 | Codex / 2026-11-18 JST |
| 要求元 | ../../1113修正依頼まとめ.md の先頭2項目 |
| 既存設計 | november-ui-requests.md 改訂2。過去の承認・結果を維持し、今回の追加変更を別設計とする |
| 環境 | Unity 2022.3.62f2、uGUI 1.0.0、TMP 3.0.7、Windows Editor |

| 改訂 | 承認状態 | 承認者 | 日時 | 対象範囲 | 発言 |
| --- | --- | --- | --- | --- | --- |
| 1 | 承認済み | ユーザー | 2026-11-18 JST（承認メッセージの正確な時刻は未取得） | 以下の文字サイズ・領域・札配置 | 本チャットで4設計改訂1の提示に続く「承認」 |

## 2. 目的・要件・対象範囲

- UI1: 手札公開時の両者の得点・減点を持ち点と同じ見かけの文字サイズにする。
- UI2: 勝利・敗北リザルトの両者の手札5枚・共通札2枚・特殊札1枚を背景の枠内へ配置する。
- 保留のタイトル・敗北仮背景、画像差し替え、最高得点ラウンドの選出処理は対象外。

## 3. 現状調査と影響範囲

- `Assets/Prefabs/UI/Game/Showdown.prefab` の PlayerScore / CpuScore / PlayerLifeDeduction / CpuLifeDeduction は fontSize=36、Auto Size=OFF。latestには得点2件の36のOverrideも存在する。
- `Assets/Prefabs/UI/Components/character_hud.prefab` の PlayerLife / CPULife は200。親の倍率は 0.009259259 × 0.3 × 107.99999 ≒ 0.3 であり、見かけは約60。単純にカットインを200にすると大きすぎる。
- `Assets/Prefabs/UI/Game/MatchResult.prefab` の手札はPanel直下、共通札・特殊札はPlayer/CpuCommonSpecialFrame直下。表示処理は既存Imageへのsprite設定だけ。
- 2048×1152の `win_background.png` / `lose_background.png` を画像で確認。両背景の札枠配置は共通。
- Console・実Game View・最新Sceneの実効Override全件は未確認。実装前にEditorで読み取り照合し、下記以外の変更が必要なら再レビューする。

## 4. 技術設計

既存ShowdownCutInPopup、MatchResultPanel、character_hudを再利用。文字と札の位置はEditorで保存し、ランタイムでレイアウトを生成しない。計算・入力・寿命・購読・非同期・最高得点選出は変更しない。得点・減点4表示の最終文字サイズを60とし、減点の出現拡大・フェードは維持する。持ち点側には書き込まない。

## 5. 部品一覧とPrefab設計

```text
latest / 既存Canvas
├─ Showdown [既存Prefab]
│  └─ Stage
│     ├─ PlayerScore / CpuScore [TMP]
│     └─ PlayerLifeDeduction / CpuLifeDeduction [TMP]
└─ MatchResult [既存Prefab、MatchResultPanel]
   └─ Panel
      ├─ PlayerHand1..5 / CpuHand1..5 [Image]
      └─ PlayerCommonSpecialFrame / CpuCommonSpecialFrame
         └─ 既存Common1 / Common2 / Special [Image]
```

新規Prefab・動的生成なし。既存参照、配列順、UnityEvent、背景、親階層、CanvasScalerを維持。部品を個別に確認後、latestの既存インスタンスへ反映する。

## 6. Inspector設定と既存値の保護

| 対象 | 現在値 | 設計値 | 影響 |
| --- | --- | --- | --- |
| Showdown得点・減点4TMP fontSize / fontSizeBase | 36 | 60 | Auto Size=OFF、既存Font/Material維持 |
| latest得点2TMPのfontSize Override | 36 | 60 | 対象プロパティのみ更新 |
| 両減点RectTransform sizeDelta | (0,0) | (64,64) | 基準2048×1152で約176×56の領域を約240×120へ拡張。中心・既存±12の位置は維持 |
| 手札5枚のanchor X | 左端0.3、右端約0.57000005、各幅0.04640625 | 各内枠の [624+112i,720+112i]/2048、i=0..4 | 背景画像内枠と一致 |
| PlayerHand1..5 anchor Y | [0.38,0.49] | [1-720/1152,1-592/1152] | 上段の内枠 |
| CpuHand1..5 anchor Y | [0.07,0.18] | [1-1072/1152,1-944/1152] | 下段の内枠 |
| Common1の親内anchor X | [0.03258624,0.23741376] | [16/464,112/464] | 全体X=[1296,1392]/2048 |
| Common2の親内anchor X | [0.27758622,0.48241377] | [128/464,224/464] | 全体X=[1408,1504]/2048 |
| Specialの親内anchor X | [0.76258624,0.9674138] | [352/464,448/464] | 全体X=[1632,1728]/2048 |
| 共通・特殊の親内anchor Y | [0.0049999356,0.99500006] | [0,1] | 現在の親の上下端が内枠と一致 |

上記札ImageのanchoredPosition=0、sizeDelta=0、pivot=(0.5,0.5)を維持。Player/CpuCommonSpecialFrameの保存値を維持する。Scene側の対応する位置Overrideは同じ設計値へ追従する範囲のみ許可。無関係なApply/Revert、Reset/OnValidateによる自動上書き、フォント資産の変更は禁止。フィールド移行なし。承認後、変更直前の対象値とOverrideを退避し、復元は対象差分だけで行う。

## 7. 実装計画

1. 承認後、最新Sceneの実効サイズ・参照を照合し保存値を記録。
2. EditorでShowdownとMatchResultの対象プロパティだけを変更。
3. latestの対象Overrideを追従し、資産差分を確認。
4. 既存UI検証テストのサイズ期待値を更新し、表示と回帰を検証。

変更予定は上記2Prefab、`Assets/Scenes/latest.unity`、`Assets/Tests/Editor/NovemberUiRequestTests.cs` および関連UI authoringテストの該当期待値。必要なら本件専用Editorテストを追加。Packages/ProjectSettings/画像/meta/GUIDは維持。

## 8. 検証計画・受け入れ条件

| ID | 方法 | 期待結果 |
| --- | --- | --- |
| UI-T1 | InspectorとGame View、1920×1080 / 1280×720 | 得点・減点の最終サイズが持ち点と一致。0、20、-15、999999で文字欠けなし |
| UI-T2 | 勝敗リザルトで両者全16スロットに札を設定 | 札が内枠へ一致し黄色枠を侵食せず、両解像度でずれない |
| UI-T3 | 既存最高得点テスト・表示の再開閉 | 同点・空履歴・再表示で既存の札選出を維持 |
| UI-T4 | コンパイル、関連EditMode、資産・参照・Override差分 | 対象以外の値不変、参照切れ・Missing Script・新規Consoleエラーなし |

実機・配布ビルド・Profilerは今回の静的表示修正の対象外。Editor未接続の場合は表示未検証と記録し完了扱いしない。

## 9. リスク・未決事項とレビュー

SceneにPrefab外の追加縮尺があれば実効60との一致をEditorで再確認する。上記値で文字欠けや位置不一致が残り、対象領域や設計値を広げる場合は改訂する。画像の寸法に依存するため、背景差し替えは別設計。

## 10. 実装結果

改訂1の承認範囲を実装・検証し、2026-11-18 JSTにImplemented。

- 変更資産: `Assets/Prefabs/UI/Game/Showdown.prefab`、`Assets/Prefabs/UI/Game/MatchResult.prefab`、`Assets/Scenes/latest.unity`。
- 4TMPを60へ、減点sizeDeltaを(64,64)へ変更。16札のanchorを背景内枠へ配置。Sceneは得点2件の36→60だけを更新。
- `Assets/Tests/Editor/Revision1024Tests.cs` と、ビルド前検証から使われる `Assets/Editor/Migrations/NovemberUiAuthoring.cs` の検証期待値を60へ追従。旧移行処理は再実行していない。
- 1920×1080/1280×720の実Game Viewで勝敗の全札と文字を確認。4TMPと持ち点の実効サイズ一致。保存値220差分は承認対象のみ、GUID・参照・画像・持ち点保存値は維持。
- UI-T1～T4の通常値・両解像度・参照・回帰検証を完了。6桁の値は全字可視だが2行へ折り返し、減点は領域超過フラグが立つ制限がある。6桁が1行に収まるとは扱わない。
- 最終の全321テスト成功。実機・ビルド・全ロケール・OSマウスによる全操作は未実施。

[変更詳細・検証・試行履歴・残課題](evidence/nov13/validation.md)、[全テストXML](evidence/nov13/final-tests.xml)。承認範囲外の保存値変更なし。ユーザーの既存フォント変更は作業開始時の内容に保持。

## 11. 改訂履歴

| 改訂 | 日付 | 内容 | 承認への影響 |
| --- | --- | --- | --- |
| 1 | 2026-11-18 JST | 文字の実効サイズと画像内枠を調査し設計 | In Review、未承認 |

| 1 | 2026-11-18 JST | 本チャットの「承認」を記録し、承認範囲を実装・検証。全321テスト成功 | Approved → Implemented |
