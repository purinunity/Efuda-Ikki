# 改訂3・4 実装・検証記録

2026-11-28 JST。ユーザーの「改訂３，４承認」に基づく作業。Unity 2022.3.62f2、Windows64 Editor、uGUI/TMPの既存構成を使用。実装コミット `4f335c6`。設計書は [battleground-spec-alignment.md](../../battleground-spec-alignment.md)。

## 実装

- GameplayUiReferences：自身のSceneがbattlegroundのときだけ、既存GameCanvasのCanvasGroupを取得。Awakeで描画・入力を遮断する。新しいserialized field・アセット・Scene階層変更なし。
- GameplaySessionPresentation：BGテーマと初期配置後のCoinToss入口で表示。Cancelの冒頭で非表示・Tooltip終了。呼び出し時の世代をprivate iteratorへ渡し、Cancel後の遅延初回実行・子iteratorからの再表示も防ぐ。
- GameSessionFlow：BG正常終了でpresentation.Cancel→theme.Deactivate→既存メニュー遷移。一騎の終了順と既存復元を保持。
- MatchFlow：同じ相手との2局目以降のTryDeal/NewMatch UIリセットを除去。次対戦の開始時だけ再抽選・使用済みリセット。
- BattleGroundSpecialCardPolicy：攻撃・防御不採用かつ自由札候補ありの場合に1回だけ確率判定。当選時未使用①→②、外れなら不使用。CPU現在持ち点による50/40/30%を維持。

## 自動検証

コンパイル成功、エラー0、警告0。Unity EditMode runnerで全337テスト成功、失敗0、skip0。EnterPlayModeを含むScene統合試験もこの337件に含む。結果は [tests-final.json](tests-final.json)。

- sceneLoaded後・Start前の非表示と、Canvas.willRenderCanvasesごとの可視BG背景・枠・人物・HUD・4枚の配布・初回同期配置を監視。
- メニューからの開始・連打・降参取消/確定・結果→復帰・再開始・ロック中/解放済み直接起動・勝利後の次戦を実Singleロードで確認。
- 実session.Cancel、GameManager無効化の直後と後続フレームで、通常テーマの復元中も非表示・入力不可・Tooltip終了を確認。
- Cancel前に取得済みのCoinTossをCancel後に初回MoveNextしても再表示しないことを確認。
- 実MatchFlowを進めて両者が4局で1枚ずつ消費。4枚の参照、CPU枠順、使用済み集合を保持し、局間の抽選乱数を消費しないことを確認。5局目に全既使用札を強制選択しても効果へ採用されないことを確認。
- 同MatchFlowの次Runで新しいPlayerState/4枚/使用済み空を確認。次相手の状態はこの単体試験では設定し、勝利からの実ルーティングはScene試験が別途確認する。
- 現在持ち点100/101/200/201と閾値直前/一致、使用済み/無効自由枠の組合せ、外れ後の再抽選禁止を検証。候補ありの乱数1回、候補なし・攻撃/防御採用時の自由抽選0回を確認。
- 既存UiEventSubscriptionTestsのRoundResetSelectsNoUseCardWithoutRestoringUsedCards等により、使用済み色・選択解除・NewMatchリセットも回帰確認。

runnerはEnterPlayModeのドメインリロード中に一時interruptedと表示したが、再実行せず同じrunの完了を待った。最終337件すべての個別passed結果を保存した。

## 実Editor・表示確認

一時的なメモリ進行Repositoryを使用し、1920×1080と1280×720で対戦表示・降参・結果・メニュー復帰を確認。1280では降参取消後に再度確定し、1920では復帰後の新規開始100/100も確認した。uGUI操作はUnityのEventSystem経由で実ボタンを押した。

ローカル画像：game-1920.png、game-1280.png、surrender-1920.png、result-1920.png、result-1280.png、menu-1920.png、menu-1280.png。画像は目視し、BG人物・背景・HUD、部品配置、結果と復帰先を確認。自動の描画フレーム監視と、安定表示の画像確認は区別する。

実Playで特殊札を選択し、交換決定2回と手札公開まで操作した。カットインのInput.GetKeyDown待ちにはUnity連携のキー送信が反映されず、Windows computer-useも状態取得が遅延して完走に至らなかった。この追加OS操作確認を成功として記録しない。同じ相手の次局までの消費・表示保持は、上記の実MatchFlowとUIコンポーネント回帰で検証している。

単独PlayのConsole error/warningは0。QA用Game Viewサイズの削除時にRemoveCustomSizeへ相対indexを渡した1回の補助コマンドがInvalid indexを出したため、ラベルを再確認して絶対indexで削除した。製品コードの不具合ではない。解除後にConsoleをクリアして元のlatest/Full HDでPlayを再開し、再びerror/warning 0を確認した。

## 保存値と既存差分の保護

[asset-check.json](asset-check.json) の126資産ハッシュがすべて開始時と一致。Scene/Prefab/ScriptableObject/ProjectSettings/Packagesに今回の差分なし。LiberationSans fallbackも退避値と一致。YujiSyukuの既存変更を保持し、仕様書のユーザー追記・依頼書・AssetOrganizationを今回のコミットへ含めていない。

PlayerPrefsの進行本体、backup、既存2キーは開始時と一致。確認に使用したメモリRepositoryを実PlayerPrefsProgressRepositoryへ復帰。一時Game Viewサイズを削除し、元のFull HD（index3、サイズ候補7件）、latestのPlay状態へ戻した。Scene dirty=false、ゲーム画面非表示・タイトル表示を最終確認した。

## 未実施・対象外

実機・フルWindowsビルド・全ロケール・Profiler・OS入力だけでの対戦完走は未実施。既知の旧一騎仕様との差（祭札/呪札の効果量、特殊札処理順）は本承認範囲外として維持。ロード失敗の復旧UIと完全な無暗転切り替えも設計の対象外。
