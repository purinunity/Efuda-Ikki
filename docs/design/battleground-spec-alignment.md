# バトルグラウンド仕様適用 技術設計書

## 1. 基本情報と承認

| 項目 | 内容 |
| --- | --- |
| 機能 ID / 設計書 | NOV13-BG / docs/design/battleground-spec-alignment.md |
| 改訂 / 状態 | 3 / In Review（改訂1・2の承認・実装・検証履歴を維持） |
| 作成者 / 日付 | Codex / 2026-11-18 JST、改訂3更新2026-11-27 JST |
| 要求元 | ../../1113修正依頼まとめ.md のモード実装依頼。最新版では保留表記なし |
| 仕様 | ../specs/絵札一騎（バトルグラウンドモード）仕様書.md（2026-11-06） |
| 既存設計 | session-state-boundaries.md。既存分離構造と承認履歴を維持し、今回の動作変更を別承認とする |
| 環境 | Unity 2022.3.62f2、既存uGUI/TMP、Windows Editor。Package/ProjectSettings変更なし |

| 改訂 | 承認状態 | 承認者 | 日時 | 対象範囲 | 発言 |
| --- | --- | --- | --- | --- | --- |
| 1 | 承認済み | ユーザー | 2026-11-18 JST（承認メッセージの正確な時刻は未取得） | 以下の開始・連戦・札配布・CPU選択・終了導線 | 本チャットで4設計改訂1の提示に続く「承認」 |
| 2 | 承認済み | ユーザー | 2026-11-21 JST（発言の正確な時刻は未取得） | 第12節の専用Scene、往復遷移、Build Settings、検証・コミット | 本チャットで改訂2提示と6項目の追加コミット依頼に続く「承認」 |
| 3 | 未承認 | — | — | 第13節の開始・終了時の通常画面露出防止と回帰検証 | — |

以下の第2～11節は改訂1、第12節は改訂2の記録。2026-11-21の追加要求に対して改訂2を提示し、6項目の追加コミット依頼に続く「承認」を受領。第1節に記録した改訂2の範囲を実装・検証した。今回のレビュー対象は第13節「改訂3：開始・終了時の通常画面露出防止」。2026-11-27の修正依頼は本改訂への明示承認として扱わず、承認までは調査・文書作成のみ行う。

## 2. 目的・要件・対象範囲

新規に全体を作り直すのではなく既存連戦を11月6日仕様へ整合する。

| ID | 要件・受け入れ条件 |
| --- | --- |
| B1 | 解放済みモードのメニューから開始。CPU初戦100、勝つたび次戦+15（100→115→130） |
| B2 | 毎ラウンド、プレイヤーは鬼札・未使用札を除く12種から重複なし4枚。解放状況や手動選択には依存させない |
| B3 | CPUは防御3種から1枚、汎用9種から1枚、残り10種から2枚。4枚は重複なし・鬼札なし |
| B4 | CPUは攻撃→防御→自由①→自由②の順に使用判定し、1枚まで使用 |
| B5 | 勝利リザルト→次戦。敗北・リタイアで連勝数と最高記録を表示・保存してメニューへ戻る |

仮背景は保留。既存の最終ボス撃破によるモード解放条件、通常札52枚、手札交換、既存テーマ、通常対戦の演出を維持。

## 3. 現状調査と影響範囲

| 既存資産・コード | 確認した現在の挙動 | 変更 |
| --- | --- | --- |
| UI/Menu/TitleUIManager.cs | モード選択後に特殊札選択へ遷移 | BGは手動選択を経ず開始 |
| Gameplay/Session/MatchFlow.cs | CPU持ち点を毎試合100へ設定、特殊札は試合開始時だけセット | 連勝数からCPU持ち点を決め、各ラウンド開始時に抽選 |
| Gameplay/BattleGround/BattleGroundFlow.cs / BattleGroundRunState.cs | プレイヤー持ち点・未使用特殊札を持ち越し、勝利後に報酬 | 持ち点・連勝数は保持、特殊札持ち越しと報酬導線は外す |
| Gameplay/Controllers/CpuSetupService.cs / CPUController.cs | 一騎の固定枠・自由枠・意思決定強度を流用 | BG専用配布と判定を明示分岐 |
| Gameplay/Session/GameSessionFlow.cs | 勝利後記録・報酬・次戦、敗北はタイトルへ | 報酬を呼ばず次戦、敗北・リタイアは記録後メニューへ |
| UI/Presentation/GameEndNavigationService.cs | タイトル / ステージ選択へ戻るAPI | モード選択へ戻るAPIを追加 |
| UI/Game/MatchResult.prefab、UI/BattleGround/BattleGroundHud.cs | 既存結果パネルとリタイア入力あり | 連勝サマリーと戻るボタンに既存部品を再利用 |

表のコードパスは`Assets/Scripts/`からの相対。Prefabは`Assets/Prefabs/`からの相対。既存BattleGroundModeTestsは薬草・札報酬・持ち越しを明示的に期待するため、新しい連戦テストを追加して旧導線の契約を更新する。現在のConsole・実Editor接続・全資産の実効参照は未確認。

## 4. 技術設計

### 責務と状態

- `BattleGroundRunState`: 連勝数・プレイヤー持ち点を所有。CPU次戦持ち点は100+15×連勝数から導出。計算はlongで行いint上限へ丸める。
- 新規 `BattleGroundSpecialCardPolicy`（Core）: 安定ID、役、CPU現在持ち点、乱数だけから配布順と使用indexを決定。Unityへの依存を入れない。
- 新規 `BattleGroundSpecialCardService`（Gameplay/BattleGround）: 既存の両者のCardsプールから安定IDで実Cardへ接続し、PlayerStateとCPUのラウンド専用選択情報を更新。
- `MatchFlow`: 各ラウンドの通常札初期化前にBG専用配布を実行し、使用済み・選択状態と表示をリセット。以降は既存の交換・公開・Commitを利用。
- `CPUController`: モードを明示設定し、BGなら専用方針、一騎なら既存方針を呼ぶ。次のモード開始時に状態をリセット。Find/名前逆引きでモードを推測しない。
- `GameSessionFlow`: 勝利カウント・記録保存→既存勝利結果→次戦。敗北・リタイアは記録保存→既存結果＋連勝サマリー→ShowMainMenu。既存のキャンセル世代と一度だけの勝利処理を維持。

### CPU使用条件

攻撃枠は福札5/10/15=一双以上、晴札/倍札=二双以上、雨札=二双以下、祭札/賭札=三珠以下、換札=一双以下。防御枠は封札/呪札=二双以上、相子札=二双以下。

固定2枠が使えないとき、CPUの現在持ち点が100以下なら50%、101～200なら40%、201以上なら30%で自由枠を使用する。自由①を先に試し、失敗した場合は自由②にも同じ確率を独立に適用する案とする。使用済み・欠落札は飛ばす。攻撃・防御枠には一騎用の意思決定強度を掛けず条件を直接判定する。

乱数は既存IRandomSource相当を注入し、重複除外した候補から非復元抽出する。12種が不足した場合は開始・当該ラウンドを中止し明示エラーを出し、札を捏造・共有アセットを補正しない。

### 明示的な採用案と仕様の余白

- プレイヤー持ち点は初戦100・以後残存値を引き継ぐ既存方針を維持する。仕様書には回復・毎試合リセットの記載がないため、新たな回復は入れない。
- 仕様に報酬画面がないため、既存の薬草/特殊札報酬を連戦経路から外す。報酬Prefabと既存サービス自体は削除しない。
- 「自由札①から使用する」は上記の独立判定案とする。確率を2枠共通の1回判定とする要望なら承認前に改訂する。
- CPUの人物抽選と同人物連続回避は既存のまま。特殊札のラウンド内使用回数は1枚につき1回、次ラウンドで新たに抽選・リセットする。

Awake/OnEnableで保存値を上書きしない。新規Core/Serviceは通常クラスとしUnityイベント購読なし。Coroutine終了、リタイア、再開始は既存Cancel/世代管理を使い旧配布状態をクリア。セーブキーや形式は維持し、既存RecordBattleGroundStreakを勝利時・終了時に利用する。性能は1ラウンド最大12候補の抽選で、毎フレーム検索は追加しない。

## 5. 部品一覧とPrefab設計

```text
既存メニューCanvas
└─ ModeSelect [既存MainMenuPanel、BGボタン・最高記録]
既存ゲームCanvas
├─ Gameplay / character_hud / BattleGroundHud [連勝・リタイア]
├─ Showdown [既存カットイン]
└─ MatchResult / Panel [既存MatchResultPanel]
   ├─ Summary [TMP、連勝・最高記録]
   └─ ContinueButton [Button、次戦 / メニューへ]
```

新規画面・Prefab・静的階層生成なし。敗北用の専用情報は既存結果画面のsummaryOverrideで表示し、専用背景は追加しない。BGの勝利結果は既存勝利画面を再利用。静的配置やイベントの保存値は変更せず、内容・可視状態のみ既存APIで更新する。

## 6. Inspector設定と既存値の保護

Scene/Prefab/ScriptableObjectの保存値変更は予定しない。既存両Cardsプール、BG HUD、結果・メニュー参照を再利用。新しいシリアライズフィールド不要。使用順はラウンド中の別データに保持し、アセットの配列順を変更しない。報酬Prefabの非接続化や一括削除・Override整理はしない。GUID/meta、UnityEvent、セーブ形式を維持。実装時に参照不足が見つかり保存値の変更が必要なら改訂して再承認する。

## 7. 実装計画

1. 承認後、専用Core方針・テストを作成し12種のカテゴリ・抽選と優先順を確定。
2. 専用配布Service、CPUのモード分岐、MatchFlowの毎ラウンド配布・持ち点を接続。
3. BattleGroundFlow/RunStateとGameSessionFlowの報酬・持ち越し経路を変更。
4. TitleUIManagerのBG開始導線とGameEndNavigationServiceの戻り先を変更。
5. `Assets/Tests/Editor/BattleGroundModeTests.cs`、`SessionBoundaryTests.cs`等の該当契約を更新し専用Core・統合テストを追加。
6. 連戦、敗北、リタイア、キャンセル、再開始をEditorで検証・記録。

変更予定は上記コード、新規Policy/Serviceとmeta・テスト。既存画像やフォント資産・Scene/Prefab・Packages/ProjectSettingsの変更なし。ロールバックは本設計による差分のみで、既存ユーザー差分を巻き戻さない。

## 8. 検証計画・受け入れ条件

| ID | 種別・操作 | 期待結果 |
| --- | --- | --- |
| B-T1 | EditMode、固定乱数で繰り返し配布 | 両者4種、重複なし、鬼札・未使用札なし。CPU防御1以上・汎用1以上 |
| B-T2 | 全12札×役境界×枠優先 | 指定条件・攻撃→防御→自由①→自由②、1枚だけ使用 |
| B-T3 | CPU現在持ち点100/101/200/201、乱数境界 | 50/40/40/30%、独立判定と順序が設計どおり |
| B-T4 | 初戦→2勝→次戦、次ラウンド | CPU100→115→130、連勝0→1→2、持ち点残存、毎ラウンド再配布 |
| B-T5 | 勝利→敗北 / リタイア / 再起動 | 正しい記録保存、サマリー表示、メニュー復帰、最高記録復元 |
| B-T6 | 連打、開始直後/抽選後/公開待ち/結果待ちの終了・再開始 | 二重開始・勝利二重記録・古いルーチンの更新なし |
| B-T7 | 一騎へ戻る・ロック中のBG開始 | 一騎の配布・選択・持ち点を維持、未解放開始は禁止 |
| B-T8 | 1920×1080 / 1280×720のEditor操作 | 連勝・リタイア・結果・復帰が操作可能、参照切れ・新規Consoleエラーなし |
| B-T9 | コンパイル・全EditMode・保存資産差分 | 回帰成功、対象外資産・設定不変 |

ビルド・実機・全ロケール確認・Profilerは今回対象外。未実施は明記し必要なEditor検証が残ればImplementedにしない。

## 9. リスク・未決事項とレビュー

承認対象には仕様の余白に対する3つの採用案（残存持ち点維持、報酬導線撤去、自由2枠の独立確率判定）を含む。既存報酬仕様からの実質的な変更なので、過去の設計承認を流用しない。実Editorで両プールの12種と参照を検証するまで資産充足は未確認として扱う。

## 10. 実装結果

改訂1の承認範囲を実装・検証し、2026-11-18 JSTにImplemented。

- 新規 `Assets/Scripts/Core/BattleGroundSpecialCardPolicy.cs`、`Assets/Scripts/Gameplay/BattleGround/BattleGroundSpecialCardService.cs` と各metaで専用抽選・CPU条件を実装。
- `BattleGroundFlow` / `BattleGroundRunState` / `CpuSetupService` / `CPUController` / `MatchFlow` / `GameSessionFlow` / `TitleUIManager` / `GameEndNavigationService` を承認どおり接続。既存Prefab・ScriptableObject・セーブ形式は変更なし。
- 毎ラウンド抽選、CPU100+15×連勝数、残存持ち点維持、報酬を経ない次戦、終了時保存とメニュー復帰を実装。候補不足は明示エラーで中止。旧報酬資産・サービスは保持。
- 新規Core/Editorテストで500回抽選・全札条件・優先順位・確率境界・リセット・異常・2勝後敗北を検証。既存BattleGroundModeTests/SessionBoundaryTestsの該当契約と試験用札プールを追従。
- 全321テスト成功。実Sceneで必要な12種を確認し、1280/1920のGame Viewで表示を確認。実Button.onClickを使った降参取消/確定、結果→メニュー、再開始を確認。実MatchFlow終了境界への勝利注入後、次戦のプレイヤー63/CPU115と報酬非表示を確認。
- メモリ進行Repositoryで検証し、元Repository復帰後の進行JSON一致を確認。単独Play中のConsoleエラー/警告0。一時解像度を削除してFull HDへ復元。
- バッチ検証起動の無題SceneによるAudioListener重複を避けるため、試験クラスにPrepareBatchValidationを追加した。ゲームScene・音声設定は変更していない。
- 通常操作だけで対戦を勝利まで完走する検証、OSマウス全操作、実機、ビルド、全ロケール、Profilerは未実施。

[変更詳細・証跡・試行履歴・残課題](evidence/nov13/validation.md)、[全テストXML](evidence/nov13/final-tests.xml)。設計の採用案どおり実装し、仕様・資産構成の追加変更なし。

## 11. 改訂履歴

| 改訂 | 日付 | 内容 | 承認への影響 |
| --- | --- | --- | --- |
| 1 | 2026-11-18 JST | 11月6日仕様と既存連戦の差分、再利用・変更範囲を設計 | In Review、未承認 |

| 1 | 2026-11-18 JST | 本チャットの「承認」を記録し、承認範囲を実装・検証。全321テスト成功 | Approved → Implemented |
| 2 | 2026-11-21 JST | BG専用Sceneと往復遷移を設計。改訂1のゲームルールを維持 | In Review、改訂2の承認待ち |

## 12. 改訂2：バトルグラウンド専用Scene

### 1. 基本情報と承認

NOV13-BG改訂2、Implemented。Unity 2022.3.62f2、既存uGUI/TMP、Windows Editor。テンプレート `docs/templates/feature-design.md` の項目に従う。承認欄は第1節に記載。改訂1の実装・承認・321テストの結果は削除しない。

### 2. 目的・要件・対象範囲

- `Assets/Scenes/battleground.unity` を新設し、BGの対戦・連戦・結果をそのSceneで実行する。
- `latest.unity` はタイトル・メニュー・一騎モードを担当。BGボタンは専用Sceneへの切り替えを行う。
- 敗北・降参後はlatestを読み直し、タイトルではなくモード選択メニューを表示する。
- SingleロードでSceneを入れ替え、カメラ・AudioListener・EventSystem・GameManagerを二重に生存させない。
- 改訂1の札抽選・CPU条件・100+15×連勝・残存持ち点・記録・表示調整は維持する。一騎専用Sceneの新設、保留背景、共通Prefabの再設計は対象外。
- 実装・検証後、現在の `feature/kazutaka`（ユーザー指定のkazutakaブランチ）に当チャットの実装差分をコミットする。前回6項目の未コミット差分を依存として含め、既存ユーザー変更のフォント・AssetOrganization等は含めない。pushは今回の依頼対象に含まれていない。

### 3. 現状調査と影響範囲

2026-11-21にコード・YAML・Build Settings・Gitを読み取り調査。実Editorの現状・Console・dirty状態は未確認。承認後の変更前にEditorで照合する。

| 対象 | 確認した現状 | 改訂2での変更 |
| --- | --- | --- |
| latest.unity | GameManagerにTitleUIManagerとUiRootCoordinatorのScene参照がある。両メニュー/ゲームCanvasを同Sceneに保持 | メニューのBG開始呼び出しを専用Sceneロードへ。latestの保存値は維持 |
| TitleUIManager | SelectBattleGroundMode→StartGame、Startは常にタイトル表示 | BGロード要求と、戻り先メニュー指定の一度だけの消費 |
| GameEndNavigationService | 同Scene内のShowMainMenu、参照がなければEditor停止 | 専用Sceneからはlatestへ戻る。従来の一騎・テスト時動作を維持 |
| GameModeManager | static GameModeDataを保持。MonoBehaviourのAwakeにはDontDestroyOnLoad処理あり | 新たな永続Managerは追加しない。専用SceneにこのMonoBehaviourは複製せず、static APIを使用 |
| GameSettings | 既存のInstance二重生成防止とDontDestroyOnLoadあり | 設定値を再利用。専用Scene直起動用には同設定のSceneオブジェクトを配置し、既存Instanceがあれば既存ガードで破棄 |
| UiPrefabBuildValidator | latestのメニューとゲーム両方を前提とする | latest用検証を維持し、BG用Scene構成検証を追加 |
| EditorBuildSettings.asset | SampleScene無効、latest有効。BG Sceneなし | 順序と既存状態を維持し、battlegroundを有効で末尾へ追加 |

### 4. 技術設計

- 新規 `GameSceneNavigation`（UI/Presentation）にmain/BGの固定Sceneパス、ロード中状態、メニュー復帰の一時要求を集約する。名前検索で依存を取得しない。
- BG開始時は解放条件を既存APIで検証し、新しいGameModeDataを設定して `SceneManager.LoadSceneAsync` のSingleでロードする。連打中の追加要求は無視する。
- 復帰要求は一度だけ消費する。TitleUIManager.Startは復帰要求があればShowMainMenu、それ以外は従来のShowTitleScreen。非同期ロード失敗時はロックを解除し要求を破棄してエラーを表示する。ロード完了時にもロード中状態を解放し、購読を残さない。
- 新規 `BattleGroundSceneEntry`（Gameplay/BattleGround、MonoBehaviour）を専用Sceneへ配置。`[SerializeField] private GameManager gameManager` を明示参照し、Startで解放条件を確認して新しいBGセッションを一度だけ開始する。StartGameWithMode側に既存EnsureSessionFlowがあるため、別コンポーネントのStart実行順へ依存させない。
- 専用Scene直起動は解放済みなら新規BG開始、未解放ならlatestのメニューへ戻る。以前の連勝・選択札を引き継がない。
- 終了時は既存の記録保存・結果表示が完了してから戻り要求を作りlatestへ切り替える。Scene破棄時のGameManager.OnDisableで入力・Coroutine・イベント・テーマを既存のCancel経路により解除する。
- 新たなDontDestroyOnLoadオブジェクトやセーブキーは追加しない。Sceneを跨ぐのは既存のモードデータとメニュー復帰の一時要求だけ。対戦状態・カード実体・Sceneオブジェクトの参照を跨いで保持しない。

### 5. 部品・Prefab・Scene構成

Unity EditorのScene保存/APIでlatestの構成を新しいSceneとして保存し、専用Scene内だけを整理する。既存SceneやPrefabを移動せず、新Sceneは新しいmeta/GUIDを持つ。静的階層を実行時コードで生成しない。

```text
Assets/Scenes/latest.unity [既存、タイトル・メニュー・一騎]
Assets/Scenes/battleground.unity [新規]
├─ Main Camera [Camera, AudioListener、1組]
├─ EventSystem [既存入力構成、1個]
├─ GameSetting [既存と同設定]
├─ GameManager [GameManager, BattleGroundSceneEntry]
│  ├─ PlayerController [既存]
│  └─ CPUContoroller [既存CPUController]
├─ UIManager [既存参照構成]
├─ GameCanvas [Canvas, CanvasScaler, CanvasGroup, GameplayUiReferences]
│  ├─ GameplayScreen [既存Gameplay.prefab、Nested Prefab・カード群を維持]
│  └─ OverlayLayer [既存CoinToss / Showdown / MatchResult / 降参 / 役一覧 / 捨札 / 旧Reward部品]
└─ TooltipCanvas [既存SpecialCardTooltip.prefab]
```

MenuCanvas・TitleUIManager・GameModeManager・UiRootCoordinatorは専用Sceneに置かない。旧Reward部品は改訂1同様に未使用で保持し、GameplayUiReferencesの参照契約を無関係に変えない。既存画面Prefab、CanvasScaler、カード52枚、両特殊札14枚、ボタン・UnityEvent・アンカー・フォントを再利用する。

### 6. Inspector設定と保存値の保護

既存latestの保存値変更は予定しない。下表は新規Sceneに複製する構成との差分であり、既存PrefabへのApplyは禁止。

| 対象 / Property | 複製元の確認値 | 新Sceneの設計値 | 理由 |
| --- | --- | --- | --- |
| GameManager.titleUIManager | latestのMenuCanvas上のTitleUIManager、fileID 2069531787 | null | 専用SceneにタイトルUIを置かない |
| GameManager.uiRootCoordinator | fileID 479954184 | null | 専用SceneはゲームCanvasだけを表示 |
| GameManager上のUiRootCoordinator | menuRoot=2069531792、gameplayRoot=1241104509 | 新Scene内でのみコンポーネントを除去 | 存在しないメニュー参照を残さない |
| GameCanvas.CanvasGroup | Alpha=0、Interactable=0、BlocksRaycasts=0 | すべて1 | メニュー用表示切替を経ずゲームを表示 |
| BattleGroundSceneEntry.gameManager | 新規 | 同SceneのGameManager | Inspector明示接続 |
| その他ゲーム・設定・Tooltip参照 | latestで設定済み | 新Sceneの対応する実体、共有アセットは同一GUID | 別Sceneへの直接参照を残さず値を維持 |
| Build Settings | 無効SampleScene、有効latest | その順序・有効状態を保持して有効battlegroundを追加 | プレイヤーからのSceneロードを可能にする |

フィールド改名・型変更なし。初期化時に既存の調整値を上書きしない。承認後にScene/Prefabの保存値・GUID・参照・Overrideを退避し、新Sceneへの参照再接続と上表以外の変更がないことを照合する。実測と異なる設定の変更が必要なら再レビューする。

### 7. 実装・コミット計画

1. 改訂2の明示承認を記録し、Unityの現状態・既存差分を退避。
2. 遷移サービスとScene開始コンポーネント・テストを実装。
3. Editorで専用Sceneを保存・整理し、参照を接続して個別検証。
4. Build SettingsとScene別検証を更新し、往復遷移・回帰を検証。
5. 結果と残課題を本書へ追記。対応差分だけを `feature/kazutaka` にコミットしコミットIDを報告。

予定ファイル: 新Scene/meta、新規2script/meta、TitleUIManager、GameEndNavigationService、UiPrefabBuildValidator、新規Scene遷移/参照/Playテスト、必要な既存テストの該当期待値、EditorBuildSettings、本設計と索引。Unityバージョン・Package・描画/入力方式は変更しない。復元は今回の差分だけとし、前回実装とユーザー既存変更は維持する。

### 8. 検証・受け入れ条件

| ID | 方法 | 期待結果 |
| --- | --- | --- |
| SC1 | 解放済みメニューからBGボタン、連打 | activeScene=battleground、開始1回、CPU100・双方4枚 |
| SC2 | 勝利→次戦、敗北・降参→結果→メニュー | 連戦はBG Scene内、CPU+15、終了はlatestのモード選択へ。最高記録保持 |
| SC3 | BG→メニュー→一騎→BGを繰り返す | 古いセッション・連勝・入力待ちを残さず、モード別条件を維持 |
| SC4 | BG Scene直起動の解放/未解放 | 解放済みは開始、未解放はメニュー。勝手に解放・保存データ変更をしない |
| SC5 | 両SceneのInspector/Prefab/参照比較 | Missing Script・参照切れなし、Camera/AudioListener/EventSystem各1個、新Sceneの参照が自身/共有アセットだけを指す |
| SC6 | 1920×1080・1280×720で開始・Tooltip・結果・降参操作 | 改訂1の見た目・文字・札配置を維持、操作と復帰が可能 |
| SC7 | コンパイル、関連/全EditMode・Play、両SceneのBuild前検証、必要なSceneロードのプレイヤービルド確認 | エラーなし、Build Settingsへ両Sceneを含み、Editor専用フォールバックに依存せず往復可能 |
| SC8 | 既存差分とコミット内容の照合 | feature/kazutakaに当チャットの対応差分だけをコミット。ユーザーの既存フォント差分等は含まない |

Sceneロードはモックだけでなく実PlayのSingleロードで確認する。セーブは一時Repositoryで検証して元へ戻す。ビルド未実施なら理由を記載してプレイヤーでの確認成功とは扱わない。Profiler・実機・全ロケールは今回の対象外。

### 9. リスク・未決事項

- Scene間で共有するのはPrefab/アセット。既存Sceneの役割はタイトル・メニュー・一騎として維持し、BG Sceneにメニューは複製しない。
- Scene専用の配置差が将来増えるため、両Sceneのゲーム資産参照と保存値を検証する。一括Prefab Applyや巨大な全画面Prefabの新設では解決しない。
- 復帰後にタイトルへ戻ってしまう、非同期ロード中の多重起動、DontDestroyOnLoadの重複を重点検証する。
- 現在のブランチは実際に `feature/kazutaka`。別名の新しいkazutakaブランチは作らない。
- 実装を妨げる仕様上の未決事項なし。Editorの現在状態・ビルド環境は実装前/検証時に確認し、未確認を成功扱いしない。

### 10. 実装結果

2026-11-21 JST、改訂2の承認範囲を実装・検証しImplemented。

- 新規Scene: `Assets/Scenes/battleground.unity`（GUID 87d4df3db6dbed44faf9ed6592e86459）。Unity Editorで既存構成を複製・整理し、既存Prefab接続とゲームの保存値を維持。
- 新規コード: `Assets/Scripts/UI/Presentation/GameSceneNavigation.cs`、`Assets/Scripts/Gameplay/BattleGround/BattleGroundSceneEntry.cs` と各meta。
- 変更コード: TitleUIManager、GameEndNavigationService、GameplayUiReferences、UiPrefabBuildValidator。GameplayUiReferencesは既存の役一覧コントローラーがCanvas上にあるため、親無効化から既存Close APIへ変更。初期化整合のみで、責務・保存値・表示仕様の追加変更はない。
- `ProjectSettings/EditorBuildSettings.asset` に有効battlegroundの3行だけを追加。Unityバージョン・Package・他設定変更なし。
- `Assets/Tests/Editor/BattleGroundSceneTests.cs` とmetaを追加。専用Scene構成、実Singleロード、重複要求、未解放・解放済み直起動、古い連勝のリセット、降参からメニュー復帰、一騎選択、再開始、勝利後の専用Scene内連戦を検証。
- 最終全325テスト成功（旧321件を含む、失敗0、skip0）。Windows64 Developmentビルドは有効2Sceneを含み成功、エラー0・警告0。
- 実Game Viewの1920×1080/1280×720で表示確認。保存済みButton.onClick経路で降参取消・確定・結果・メニュー復帰を確認し、単独PlayのConsoleエラー・警告0。
- 元latestのScene分離前後SHA-256一致、保存値比較差分0。新Sceneのゲーム部分の差分は承認したCanvasGroup3値とGameManager2参照だけ。メニュー等の削除、新Entry追加以外の無関係なOverrideなし。既存meta/GUID変更0、欠落0。
- 検証が動的生成したYujiSyukuとLiberationSans Fallbackの差分は開始時へ復元し、ユーザーの既存フォント変更を保持。進行Repositoryも元へ復帰し、JSON一致確認。
- 実機、全ロケール、OSマウスだけの全対戦完走、生成Windowsプレイヤーの全操作、Profilerは未実施。勝利確認は終了境界の状態注入を使い、その後の実Session/結果/次戦を検証した。

[変更内容・検証・試行履歴](evidence/battleground-scene/validation.md)、[全テストXML](evidence/battleground-scene/tests-final.xml)、[Windowsビルド結果](evidence/battleground-scene/windows-build.json)。

ユーザー指定どおり、前回6項目と改訂2の対応差分を `feature/kazutaka` へコミットする。コミット後のIDはローカルの `docs/design/evidence/battleground-scene/completion.json` と本チャットの完了報告へ記録する。ユーザーの既存フォント・修正依頼書・AssetOrganizationはコミット対象外。

### 11. 改訂履歴

2026-11-21 JST、ユーザー追加要求に基づき改訂2を作成してIn Review。その後の明示的な「承認」を記録しApprovedへ。実装・全325テスト・両解像度の実Play表示/往復・Windowsビルドを確認してImplementedへ。承認履歴と未実施事項は維持。

## 13. 改訂3：開始・終了時の通常画面露出防止

### 1. 基本情報と承認

NOV13-BG改訂3、In Review、2026-11-27 JST作成。要求は本チャットの「バトルグラウンドモード開始時と終了時に一瞬通常モードの画面が表示されているのを修正せよ」。テンプレート `docs/templates/feature-design.md` に従う。承認記録は第1節。改訂1・2の承認を今回の変更へ流用しない。

環境はUnity 2022.3.62f2、uGUI 1.0.0、TMP 3.0.7、Localization 1.5.13、Test Framework 1.1.33、StandaloneWindows64。バージョン・Package・ProjectSettings・セーブ形式は変更しない。

### 2. 目的・要件・対象範囲

BGの初期化と通常表示への復元の間だけ、既存GameCanvasの描画・入力を遮断する。開始の待機と終了時のテーマ復元・入力解除は保持する。

| ID | 要件・受け入れ条件 |
| --- | --- |
| TR1 | メニューから開始、解放済みの専用Scene直起動、再開始のいずれでも、BGの通常背景・人物・通常モードHUDが描画されない |
| TR2 | BGのテーマ、HUD、札の初期配置が完了してから画面を表示し、コイントス・対戦・連戦の操作ができる |
| TR3 | 敗北・降参後の結果からメニューへ戻る際、通常テーマ復元前に描画・入力を遮断し、latestのモード選択へ戻る |
| TR4 | キャンセル・無効化・開始失敗時も復元前に遮断する。復元処理、世代管理、二重開始防止、記録保存、一騎モードの表示制御を維持する |
| TR5 | Scene・Prefab・ScriptableObject・画像・フォント・既存meta/GUID・Inspector保存値を変更しない |

対象外は新しいフェード演出・待機画面、テーマデザイン変更、ロード方式変更、欠落アセットやSceneロード失敗の自動復旧。遷移中にGameCanvasを隠した期間は既存カメラの単色背景が見える。固定の待機時間や演出時間は追加しない。単色背景の色自体は変更しない。

### 3. 現状調査と影響範囲

2026-11-27にコード、Scene/Prefab YAML、関連テスト、Editor状態を読み取り調査した。

| 対象 | 確認した事実 | 予定変更・影響 |
| --- | --- | --- |
| Assets/Scripts/Gameplay/BattleGround/BattleGroundSceneEntry.cs:10–34 | Startで最低1フレーム待ち、ロード完了を待って開始 | 待機を維持。変更予定なし |
| Assets/Scripts/Gameplay/Session/MatchFlow.cs:87–124 | テーマ適用後にUpdateImmediately、次にCoinTossを呼ぶ | この既存順序を表示開始の境界に利用。変更予定なし |
| Assets/Scripts/UI/Presentation/GameUiUpdateService.cs:54–65 | UpdateImmediatelyはRenderとRecoverFromStalledUpdateで同期配置を完了する | 変更予定なし |
| Assets/Scripts/UI/Gameplay/GameplayUiReferences.cs | GameCanvas上に存在。Awakeで既存オーバーレイ・Tooltipを初期化 | BG限定のCanvasGroup表示APIと初期遮断を追加 |
| Assets/Scripts/UI/Presentation/GameplaySessionPresentation.cs | CoinTossは初期UI更新後の表示境界。Cancelで既存パネルを閉じる | CoinToss入口で表示、Cancel先頭で遮断・Tooltip終了 |
| Assets/Scripts/Gameplay/Session/GameSessionFlow.cs:91–99,177–188 | 正常終了でtheme.Deactivate→非同期ロード、finallyのCancelでも復元 | BG正常終了で復元前にpresentation.Cancelを呼ぶ |
| Assets/Scripts/UI/BattleGround/BattleGroundVisualTheme.cs:68–84 | Deactivateが通常の背景・枠・人物・札表示へ復元する | 復元契約を維持。変更予定なし |
| Assets/Scenes/battleground.unity | GameCanvasのCanvasGroupはalpha/interactable/blocksRaycasts=1。TitleUIManager/UiRootCoordinatorは未配置 | 既存CanvasGroupを実行中だけ制御。保存資産は変更しない |
| Assets/Tests/Editor/BattleGroundSceneTests.cs | WaitForRun後の状態は確認するが初期化・復元途中の描画は確認しない | 描画直前のフレーム監視を伴う回帰検証を追加 |

Editor調査時はlatestがPlay中、Scene dirty=false、Consoleはerror=0/warning=0/log=196、コンパイル中ではない。ユーザーのPlayを止めず、実遷移の再現操作・テストはまだ実施していない。原因はコード順序と保存状態に基づく判断であり、修正前後のフレーム証跡は承認後に取得する。

既存作業差分のフォント、依頼書、AssetOrganization等は本変更に含めない。作業中の外部変更は都度Gitで照合する。

### 4. 技術設計・ライフサイクル

- `GameplayUiReferences` が同一GameObjectの既存CanvasGroupを一度取得して保持し、BG専用の `SetBattleGroundPresentationVisible(bool)` を所有する。新しいserialized field、AddComponent、Find、静的なSceneオブジェクト保持は追加しない。
- BG判定は自分の `gameObject.scene.path == GameSceneNavigation.BattleGroundScenePath` とする。ロード中のactiveSceneやstaticのモード選択に依存させない。一騎SceneではこのAPIを何度呼んでもCanvasGroupに触れない。
- `GameplayUiReferences.Awake` の冒頭でBGのみ `alpha=0 / interactable=false / blocksRaycasts=false`。全GameObjectを有効なまま保ち、Awake/Start/Coroutineの初期化は継続する。
- 開始順は「初期遮断→既存Entryの待機→セッション開始→札配布→theme.Activate→UpdateImmediately→GameplaySessionPresentation.CoinToss入口で表示→既存コイントス」。表示時は同CanvasGroupを `1 / true / true` にする。1回だけでなく連戦のCoinTossでも同じAPIを安全に呼べる。
- 終了順は「結果確認→BG分岐でpresentation.Cancel→theme.Deactivate→既存メニュー復帰要求→finallyの既存Cancel」。一騎の正常終了に新たなCancelを挿入しない。
- `GameplaySessionPresentation.Cancel` は「BG表示遮断→BGのみ既存 `SpecialCardTooltip.Hide(null)` →既存各パネルCancel」の順。Tooltipは別Canvasなので独立して閉じ、ownerも既存APIで解放する。
- `GameSessionFlow.Cancel` 内の既存 `presentation.Cancel→theme.Deactivate` 順序と世代管理を保持する。GameManager.OnDisableもこの経路を使い、入力停止・Coroutine停止・テーマ復元を残す。繰り返しCancelは安全に処理する。
- 未解放の直接起動や配布失敗は表示開始点に到達しないため非表示を保つ。存在しないCanvasGroupを実行中に補完しない。現在のScene構成を検証し、参照欠落時は明示エラーとする。
- セーブ・共有アセットへ新しい状態は保存しない。毎フレームの検索・新規イベント購読・Task・タイマーは追加しない。表示終了時にテーマ復元を省く案は、既存の独立した復元契約を維持するため採用しない。

### 5. 部品・Prefab・Scene構成

既存部品をそのまま再利用する。新しい画面・Prefab・Variant・動的生成は不要であり、Editorでの階層組み替えやイベント再接続は行わない。

```text
Assets/Scenes/battleground.unity
├─ GameCanvas [既存Canvas / CanvasScaler / CanvasGroup / GameplayUiReferences]
│  ├─ GameplayScreen [既存Assets/Prefabs/UI/Game/Gameplay.prefab]
│  └─ OverlayLayer [既存CoinToss / Showdown / MatchResult等]
└─ TooltipCanvas [既存SpecialCardTooltip。遮断時は既存Hide APIを呼ぶ]
```

Gateが変えるのはCanvasGroupの実行中の描画・入力のみ。CanvasScalerの1920×1080、match=0.5、アンカー・ピボット・描画順・参照・UnityEvent・各部品の寿命を維持する。調査した対象PrefabにignoreParentGroups=1の設定はない。実際の描画遮断はフレーム検証でも確認する。

### 6. Inspector設定と保存値保護

| 資産 / Component.Property | 確認した保存値 | 保存後の設計値 | 実行中の所有者・変化 |
| --- | --- | --- | --- |
| battleground.unity / GameCanvas.CanvasGroup.alpha | 1 | 1（維持） | GameplayUiReferences。初期化・終了時0、表示準備後1 |
| 同 / interactable、blocksRaycasts | true、true | true、true（維持） | 同。遮断中false、表示準備後true |
| 同 / ignoreParentGroups | false | false（維持） | 変更しない |
| 同 / GameplayUiReferencesの既存参照 | gameplayScreen、coinTossPanel、matchResultPanel、specialCardTooltip等が接続済み | 維持 | 既存接続だけを利用 |
| 同 / Main Camera.backgroundColor | r=0.19215687,g=0.3019608,b=0.4745098,a=0 | 維持 | Canvas非表示中の既存単色背景 |
| BattleGroundVisualAssets.asset | 背景9ec8f185…、枠ac59b06f…、人物・札が設定済み | 維持 | 既存テーマで適用・復元 |

Awakeの新規処理はBG実行中の可視状態の所有を明示したもので、EditMode/OnValidate/Resetで保存値を補正しない。フィールド改名・削除・型変更・データ移行・Prefab Apply/Revertなし。変更前後のScene/Prefab/SOとmetaのハッシュ、Git差分、EditorのInspectorを照合する。復元は本改訂のコード・テスト差分だけに限定し、ユーザーの既存差分や実行中のPlay状態を巻き戻さない。

### 7. 実装計画

1. 改訂3の明示承認を記録する。実装前のEditor状態・Console・Git差分・資産ハッシュを保存する。
2. GameplayUiReferencesのBG限定表示API、Awake初期遮断を追加する。
3. GameplaySessionPresentationの表示開始・Cancelと、GameSessionFlowのBG正常終了の処理順を接続する。
4. 既存BattleGroundSceneTestsに描画タイミングの回帰検証を追加し、必要ならSessionBoundaryTestsに終了順序の検証を追加する。
5. コンパイル、関連テスト、実Play、資産差分を確認し、本書に結果・未実施・残課題を記録する。受け入れ条件を満たしてからImplementedとする。
6. AGENTS.mdの現行Git規則に従い、設計レビュー・実装・検証の意味のある区切りで本変更のみコミットし、現在の追跡先へpushする。改訂2当時のpush対象外の記録は過去の範囲として保持する。

実装予定ファイルは `Assets/Scripts/UI/Gameplay/GameplayUiReferences.cs`、`Assets/Scripts/UI/Presentation/GameplaySessionPresentation.cs`、`Assets/Scripts/Gameplay/Session/GameSessionFlow.cs`、`Assets/Tests/Editor/BattleGroundSceneTests.cs`、必要な `Assets/Tests/Editor/SessionBoundaryTests.cs`、本設計書。Scene/Prefab/SO/ProjectSettings/Packages/metaは変更予定なし。現在のブランチはfeature/kazutaka、追跡先はorigin/feature/kazutaka。

### 8. 検証計画・受け入れ条件

| ID | 要件 | 方法・操作 | 期待結果 |
| --- | --- | --- | --- |
| TR-T1 | TR1,TR2 | 実SingleロードのBG開始をsceneLoadedから監視し、Canvas描画直前にCanvasGroupと実画像・HUDを検査 | 未準備時は描画・入力不可。可視フレームはBG背景・枠・人物・HUDで初期配置済み。準備後は必ず表示 |
| TR-T2 | TR1,TR4 | 解放済み/未解放の専用Scene直起動、メニュー復帰後の再開始、開始連打 | 通常表示露出なし。新規開始1回、未解放はメニューへ。初戦100/100・連勝0 |
| TR-T3 | TR3,TR4 | 敗北と降参の結果→メニューをロード前から最終BGフレームまで監視 | 通常テーマ復元時はCanvas非表示・入力不可。latestではモード選択を表示、記録保持 |
| TR-T4 | TR2,TR4 | 勝利→次戦、コイントス、札選択、降参取消、開始中/表示中のCancel・GameManager無効化 | 連戦の表示・CPU+15・操作正常。Cancel/無効化では表示遮断と既存テーマ復元、古いルーチンの再表示なし |
| TR-T5 | TR4 | 関連SessionBoundaryTestsと一騎への復帰・開始 | テーマは自身の対象だけを復元。一騎のCanvas制御はUiRootCoordinatorに維持。二重購読・進行変化なし |
| TR-T6 | TR1,TR2,TR3 | 1920×1080と1280×720のGame Viewで開始・終了とTooltip表示後の終了を確認、遷移フレームを記録 | 通常画面の露出とTooltip残留なし。部品配置・入力・画面復帰が正常 |
| TR-T7 | TR5 | コンパイル・Console差分、関連テスト、Scene/Prefab/SO/metaのハッシュとInspector照合 | 新規エラーなし、参照切れなし、保存資産の変更なし |

テストの監視はWaitForRun後だけの確認にせず、最初の描画前から捕捉する。描画コールバックはテストの終了・失敗時に必ず解除する。一時進行Repositoryで検証し、元の進行を維持する。適切な終了境界への結果注入を使った場合は実操作完走と区別して記録する。テストが動的生成したフォント差分は開始時の状態へ戻し、既存フォント変更を保持する。

変更は描画タイミングであり、Profilerによる性能測定、全ロケール、実機、フルWindowsビルドは本改訂の必須検証外。未実施は結果に明記する。関連検証成功後に無関係なテスト追加・反復を行わない。

### 9. リスク・未決事項とレビュー

- 現在のBGテーマ資産が正常に設定されていることを前提とする。CoinToss到達自体は欠落テーマ資産の成功判定にはならないため、TR-T1で実画像を検証する。欠落資産のフォールバック再設計は今回対象外。
- 復帰ロード失敗時は通常表示を再公開せず非表示を保持する。ロード失敗の復旧UI追加は対象外であり、既存エラーを報告する。
- 非表示中は既存カメラの単色背景になる。完全な無暗転切替や最後のフレーム保持を保証する設計ではない。
- Editorは調査時にユーザーのPlayが継続していた。承認前は停止・Scene切替・テスト実行をしない。承認後もdirtyや新しいユーザー差分を確認してから検証する。

- [x] 要件・対象外・受け入れ条件が明確
- [x] 責務、既存部品、Prefab階層、組み立て変更不要の理由が明確
- [x] Inspector保存値を維持する範囲と、実行中に所有する可視状態が明確
- [x] 検証計画・復元方法が明確
- [x] 実装を妨げる仕様上の未決事項なし
- [ ] 改訂3に対するユーザーの明示承認を記録済み

### 10. 実装結果

未着手。承認前の調査・設計書更新のみ。コード・Scene・Prefab・設定は変更していない。

| 項目 | 状況 |
| --- | --- |
| 承認改訂・実装内容・設計との差分 | 改訂3未承認、未着手 |
| Scene/Prefab/Inspector確認 | YAMLの読み取り調査済み。実装後の保存値・参照・Override照合は未実施 |
| TR-T1～TR-T7 | すべて未実施。承認後に実行・記録する |
| 受け入れ条件・残課題 | 未評価。新規修正の効果を確認した実遷移・フレーム証跡はまだない |
| 完了日 | 未完了 |

### 11. 改訂履歴

| 改訂 | 日付 | 変更内容・理由 | 承認への影響 |
| --- | --- | --- | --- |
| 3 | 2026-11-27 JST | 開始待機中の通常初期表示と終了ロード前の通常テーマ復元を調査。既存CanvasGroupによるBG限定の表示・入力遮断、表示開始境界、回帰検証を設計 | In Review。改訂3の明示承認待ち |
