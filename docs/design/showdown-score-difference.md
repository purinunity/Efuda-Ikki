# 手札公開時の差分ダメージ 技術設計書

## 1. 基本情報と承認

| 項目 | 内容 |
| --- | --- |
| 機能 ID / 設計書 | NOV13-DAMAGE / docs/design/showdown-score-difference.md |
| 改訂 / 状態 | 1 / Implemented |
| 作成者 / 日付 | Codex / 2026-11-18 JST |
| 要求元 | ../../1113修正依頼まとめ.md の減点不具合 |
| 環境 | Unity 2022.3.62f2、既存Core asmdef、Test Framework 1.1.33 |

| 改訂 | 承認状態 | 承認者 | 日時 | 対象範囲 | 発言 |
| --- | --- | --- | --- | --- | --- |
| 1 | 承認済み | ユーザー | 2026-11-18 JST（承認メッセージの正確な時刻は未取得） | 勝敗確定後の差分ダメージと回帰テスト | 本チャットで4設計改訂1の提示に続く「承認」 |

## 2. 目的・要件・対象範囲

勝ち20点・負け5点なら負け側の減点を15にする。一騎・バトルグラウンド共通。特殊札適用後の最終得点同士の差を使い、勝敗・同点判定と特殊札の発動順は維持する。

## 3. 現状調査と影響範囲

`Assets/Scripts/Core/SpecialCardOutcomeCalculator.cs` のCalculateDamageは現在、勝者のScoreをそのまま返す。`SpecialCardResolver`がCore結果を表示層へ渡し、`ShowdownCutInDataBuilder`が同じDamageで表示上の持ち点を予測し、`ShowdownFlowService.Commit`が一度だけ実持ち点を減算する。既存`SpecialCardEffectPolicyTests.WinnerDamage_EqualsFinalWinningScore`も旧動作を期待している。表示だけの問題ではない。Console・現Editorのコンパイルは未確認。

## 4. 技術設計

CoreのCalculateDamageを唯一の計算元として、2人対戦では `max(0, 勝者最終得点 - 敗者最終得点)` を返す。計算途中はlongで差を取りint範囲へ丸める。null、勝者なし、不正index、対戦相手なしは0。2人以外の入力では勝者以外の最高得点との差とする。nullの手は0点とする。同点・相子札は既存の勝者なしを維持し0ダメージ。負け側が0点なら勝者得点分。勝敗判定そのもの、役評価、消費札、Commitの重複防止を変更しない。

## 5. 部品一覧とPrefab設計

新規UI・Prefabなし。既存ShowdownCutInPopupとMatchResultPanelを再利用。階層・コンポーネント・Inspector参照・イベント・寿命は変更しない。

## 6. Inspector設定と既存値の保護

Scene/Prefab/ScriptableObject/Inspector保存値の変更なし。フィールド移行、OnValidate、初期化上書きなし。既存セーブの形式・保存値を維持。ランタイム持ち点のみ新ルールによって減少する。

## 7. 実装計画

1. 承認後にCoreの計算を変更。
2. `Assets/Tests/EditMode/SpecialCardEffectPolicyTests.cs` の旧ルール期待値を是正し差分・境界テストを追加。
3. `Assets/Tests/Editor/SpecialCardResolverTests.cs`、`SessionBoundaryTests.cs`など関連テストの旧ダメージ期待値を確認・追従。
4. 表示データ、実持ち点、結果履歴の一致を検証して記録。

Packages/ProjectSettingsの変更なし。復元は本件のコード・テスト差分のみ。

## 8. 検証計画・受け入れ条件

| ID | 種別・入力 | 期待結果 |
| --- | --- | --- |
| D1 | EditMode: 20対5、5対20、20対0、同点 | 15、15、20、0 |
| D2 | 特殊札の加点・倍率・交換・相子適用後 | 最終得点差、引分は0。効果順・勝者を維持 |
| D3 | null・不正index・相手なし・数値上限 | 例外やオーバーフローなし、定義どおりの値 |
| D4 | Prepare→表示データ→Commit→再Commit | 減点表示・実持ち点・履歴が一致、二重減算なし |
| D5 | 両モードPlay確認・関連テスト・Console | 勝敗両方向で差分減点、新規エラーなし |

性能変更ではなくProfiler不要。ビルド・実機は対象外。未実施検証は成功と記載しない。

## 9. リスク・未決事項とレビュー

旧計算を期待するテストは不具合再導入を防ぐため仕様に合わせて更新する。差分減点により対戦時間が変わるが、持ち点・CPU強度の追加調整は含めない。

## 10. 実装結果

改訂1の承認範囲を実装・検証し、2026-11-18 JSTにImplemented。

- `Assets/Scripts/Core/SpecialCardOutcomeCalculator.cs` で、勝者と相手の最終得点差をlongで計算し0～int上限へ丸める。相手なし・不正indexは0。
- `Assets/Tests/EditMode/SpecialCardEffectPolicyTests.cs`、`Assets/Tests/Editor/SpecialCardResolverTests.cs` に差分・無効入力・表示/Commit整合テストを追加し旧ルール期待値を追従。
- 20対5の両方向でDamage=15、負け側85、勝ち側100、履歴一致、再Commitで二重減算なし。特殊札適用順・相子・同点など既存効果テストも成功。
- 全321テスト成功。Scene/Prefab/Inspector/セーブ形式は本機能による変更なし。実機・配布ビルドは未実施。

[結果と試行履歴](evidence/nov13/validation.md)、[全テストXML](evidence/nov13/final-tests.xml)。実装の設計差分・再承認事項なし。

## 11. 改訂履歴

| 改訂 | 日付 | 内容 | 承認への影響 |
| --- | --- | --- | --- |
| 1 | 2026-11-18 JST | 原因と差分計算・表示整合の設計 | In Review、未承認 |

| 1 | 2026-11-18 JST | 本チャットの「承認」を記録し、承認範囲を実装・検証。全321テスト成功 | Approved → Implemented |
