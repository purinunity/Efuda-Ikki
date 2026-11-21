# 一騎CPU特殊札の使用条件 技術設計書

## 1. 基本情報と承認

| 項目 | 内容 |
| --- | --- |
| 機能 ID / 設計書 | NOV13-CPU / docs/design/ikki-cpu-special-card-conditions.md |
| 改訂 / 状態 | 1 / Implemented |
| 作成者 / 日付 | Codex / 2026-11-18 JST |
| 要求元 | ../../1113修正依頼まとめ.md の末尾2項目 |
| 環境 | Unity 2022.3.62f2、既存Core asmdef、Test Framework 1.1.33 |

| 改訂 | 承認状態 | 承認者 | 日時 | 対象範囲 | 発言 |
| --- | --- | --- | --- | --- | --- |
| 1 | 承認済み | ユーザー | 2026-11-18 JST（承認メッセージの正確な時刻は未取得） | レベル5～8固定枠2、レベル7賭札の条件 | 本チャットで4設計改訂1の提示に続く「承認」 |

## 2. 目的・要件・対象範囲

レベル5～8の固定枠2は二双以下で使用。レベル7の賭札は三珠以下で使用。固定枠優先順、自由枠確率、初期持ち点、所持札、他レベルの条件は維持する。

## 3. 現状調査と影響範囲

`Assets/Scripts/Gameplay/Controllers/CpuLevelDefinition.cs` のCpuLevelCatalogに条件が集中。5～8のFixedCard2=Aiko、現在条件AtMostIsso。レベル7のFixedCard1=Bet、現在条件NisoThroughSuzi。`CPUController`がこれを`CpuSpecialCardPolicy`へ渡す。AtMostNisoとAtMostSanjuの条件判定は既にCoreに存在。LINE原文は未取得だが、今回の依頼書に変更後条件が記載されている。Console・現Editor状態は未確認。

## 4. 技術設計

既存CpuLevelDefinition / CpuSpecialCardPolicyを再利用。5～8のFixedCard2ConditionをAtMostNisoへ、7のFixedCard1ConditionをAtMostSanjuへ変更。条件は境界を含む。固定枠1が条件成立なら枠1優先を維持し、固定枠2が条件成立しても常に選ばれるとは限らない。バトルグラウンドは別設計の専用方針に分岐し、この一騎レベル表を流用しない。

## 5. 部品一覧とPrefab設計

新規UI・Prefabなし。既存CPUControllerコンポーネント・Scene参照・階層を維持。変更はコード内の不変定義のみ。

## 6. Inspector設定と既存値の保護

Inspector保存値、難易度係数、ScriptableObject、カード参照・配列順・イベント変更なし。フィールド改名・移行・Reset/OnValidate変更なし。既存セーブ形式を維持する。

## 7. 実装計画

1. 承認後、CpuLevelCatalogの5条件だけを変更。
2. `Assets/Tests/EditMode/CpuDecisionPolicyTests.cs` と既存Editorのレベル定義・CPU選択テストを確認し該当期待値を更新。
3. 各境界と優先順のテストを追加・実行し結果記録。

Packages/ProjectSettings変更なし。復元は本件差分だけ。既存一般条件の列挙値は変えない。

## 8. 検証計画・受け入れ条件

| ID | 入力 | 期待結果 |
| --- | --- | --- |
| C1 | レベル5～8、固定枠1が使用不能、見えず・一双・二双・三珠 | 固定枠2が前3役で条件成立、三珠で不成立 |
| C2 | レベル7の賭札、見えず・一双・二双・三珠・次の上位役 | 三珠以下で成立、上位で不成立 |
| C3 | 固定枠1と2の両条件成立、使用済み札、対象札欠落 | 既存優先順・使用済み除外・安全な未選択を維持 |
| C4 | レベル1～4・9、関連EditMode、コンパイル | 既存条件・持ち点・自由枠確率不変、新規エラーなし |

CPU判定は乱数を固定して検証し、意思決定強度による揺らぎと区別する。性能・実機測定は対象外。

## 9. リスク・未決事項とレビュー

条件変更で賭札の発動機会が増える。得点や札効果の調整は別設計。新しい公開APIや寿命処理は不要。

## 10. 実装結果

改訂1の承認範囲を実装・検証し、2026-11-18 JSTにImplemented。

- `Assets/Scripts/Gameplay/Controllers/CpuLevelDefinition.cs` の5条件だけを設計どおり変更。
- `Assets/Tests/Editor/CatalogCharacterizationTests.cs` の該当期待値を更新し、新規 `Assets/Tests/Editor/NovemberBattleGroundTests.cs` でレベル5～8の二双/三珠境界、7の賭札の見えず～三珠成立・光不成立を検証。
- 固定優先順・使用済み除外を含む既存CPUテストと全321テスト成功。他レベル・持ち点・札・自由枠確率・保存資産を維持。
- 実機・性能測定は対象外につき未実施。

[結果と試行履歴](evidence/nov13/validation.md)、[全テストXML](evidence/nov13/final-tests.xml)。実装の設計差分・再承認事項なし。

## 11. 改訂履歴

| 改訂 | 日付 | 内容 | 承認への影響 |
| --- | --- | --- | --- |
| 1 | 2026-11-18 JST | 変更対象5条件と境界・優先順を設計 | In Review、未承認 |

| 1 | 2026-11-18 JST | 本チャットの「承認」を記録し、承認範囲を実装・検証。全321テスト成功 | Approved → Implemented |
