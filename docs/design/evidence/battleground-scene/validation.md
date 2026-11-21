# バトルグラウンドScene分離・改訂2 検証記録

2026-11-21 JST。NOV13-BG改訂2は、本チャットの設計提示、6項目の追加コミット依頼に続くユーザー「承認」を受領して実装した。改訂1のルールと過去の承認・検証記録を維持する。

## 実装

- `Assets/Scenes/battleground.unity` をUnity Editorで新規保存。GUIDは `87d4df3db6dbed44faf9ed6592e86459`。既存の画面・部品Prefab、カード、設定、見た目を再利用。
- 専用SceneからMenuCanvas / TitleUIManager / GameModeManager / UiRootCoordinatorを除き、GameManagerにBattleGroundSceneEntryを接続。カメラ・AudioListener・EventSystemは各1個。
- GameCanvasのCanvasGroupだけを表示・操作可能に変更し、GameManagerのメニュー参照をnullへ。新Scene内の参照は自身のSceneか共有アセットだけを指す。
- GameSceneNavigationがSingleの非同期ロード、二重要求防止、モード選択メニューへの一度だけの復帰要求を所有。ロード完了時にコールバックを解除。新たな永続Managerやセーブキーは追加していない。
- TitleUIManagerのBG選択で専用Sceneへ移動し、結果終了後はGameEndNavigationServiceからlatestのメニューへ戻る。専用Scene直起動は解放条件を確認し、新規セッションとして開始する。
- 既存のUiRootCoordinatorがGameCanvasを再有効化する前提を除去するため、GameplayUiReferences.Awakeの役一覧初期化を、コントローラーの親GameObject無効化から既存Close APIの呼び出しへ変更。役一覧だけを閉じる。保存値・公開API・責務を変えない、Scene初期化の整合修正。
- UiPrefabBuildValidatorに専用Scene構成、Scene内参照、共有Prefab、各1個のカメラ等、両SceneのBuild Settings登録を検証する分岐を追加。既存latest用検証は維持。
- Build Settingsの無効SampleScene、有効latestの順序を保ち、有効battlegroundを末尾へ追加。

## 保存値保護

- 元の `latest.unity` はScene分離直前とSHA-256完全一致：`F1D330EEA464FDFBDBFF3508E40003239941A8C131B94385D5918CC840C6CC1C`。前回6項目による変更は保持している。
- main-before / main-afterの全プロパティ比較は差分0。
- 新Sceneの複製直後と整理後の比較は543レコード。削除したメニュー等と新Entry以外の保存値差分は、CanvasGroupの3値、GameManagerの2参照だけ。共有Prefab・カード・画像・設定の保存値は保持。[比較データ](property-diff.json)（生成証跡はローカル保存）。
- ユーザーの既存YujiSyuku変更は作業開始時のファイルを退避し、検証が生成した動的グリフだけを退避内容へ戻す。Fallbackフォントも作業開始時に一致するHEAD内容をハッシュ照合して復元する。両フォントの開始時一致を確認し、`final-summary.json` に記録した。元からあるユーザーのフォント差分を維持。

## 実Game View・操作確認

- 1920×1080と1280×720の実Game Viewで専用Sceneの対戦画面を確認。[1920](game-1920.png)、[1280](game-1280.png)（画像はローカル保存）。
- メニューのBG選択メソッドを通してロードし、activeScene=battleground、双方100点・特殊札4枚、CanvasとHUDが有効であることを確認。
- 保存済みButton.onClick経路で降参表示→取消→再表示→確定→結果→メニューを操作。activeScene=latest、モード選択表示・タイトル非表示で復帰。
- 復帰時のカメラ・AudioListener・EventSystem・GameSettingsは各1個。独立した実Play確認のConsoleエラー・警告は0。[実測](live-routing.json)。OSマウスだけの操作とは区別する。
- 一時メモリRepositoryで検証し、元Repository復帰後の進行JSONが開始前と一致。一時1280×720プリセットを削除し、元のGame View選択へ戻した。

## 自動テスト

最終全325件成功、失敗0、skip0。[tests-final.xml](tests-final.xml)、[集計と保存値保護](final-summary.json)。実行UTC 2026-11-21 01:15:56～01:15:59（JST 10:15:56～10:15:59）。

- 新規BattleGroundSceneTestsは、Sceneの自己完結・共有Prefab・Build Settings、メニュー→BG→降参→メニュー→一騎→BG、連打防止、未解放の直起動、解放済み直起動、古い連勝の破棄、勝利後も専用Sceneで次戦に進みCPU115・持ち点63になることを検証する。
- 勝利条件はMatchFlow終了境界へ注入し、その後の実Session/結果/次戦処理を検証。通常対戦を入力から勝利まで完走した試験とは区別する。
- 旧6項目を含む既存321件も実行。Play移行を含むテストは永続的なNUnit XMLで結果を取得する。

## Windowsビルド

StandaloneWindows64、Development、Build Settingsの有効2Sceneを使用。成功、エラー0、警告0、13.4秒。[Build結果](windows-build.json)。

成果物はプロジェクト外の `C:/Users/titan/.codex/visualizations/2026/11/18/01a1ee19-a658-77f2-b319-10fede92a2d1/efuda-ikki-scene-build/EfudaIkki.exe`。生成物はコミット対象外。プレイヤーを起動して全操作を確認したという意味ではなく、実往復の操作確認はEditor Playで行った。

## 試行中に検出した問題

1. Scene整理スクリプトが削除済みGameObjectを配列から再参照して失敗。null確認を追加し、新SceneのGUIDを保って処理を完了。元Sceneは変更なし。
2. Build SettingsのEditor内更新を確認後、永続化に失敗したAPI試行があったため、同じ承認済み3行を設定ファイルへ反映。その他設定は維持。
3. 初回325件中322件成功。専用Sceneで、役一覧初期化が親Canvasを無効化する既存依存を検出。残回数表示の遅延初期化を一時試行したが、根本のClose APIへ修正して遅延初期化変更と暫定テストを除去。
4. 一時326件中324件成功の試行と、その後325件中324件成功の試行を記録。残る勝利注入試験は、EnterPlayModeのドメイン再読み込みでコンパイラー生成のクロージャが復元されないことが原因。Play開始後の別IEnumeratorへ処理を分離。
5. EditMode試験はAsyncOperationを直接yieldできないため、実Sceneロードを開始してisDoneまでnullをyieldする方式へ修正。テストの条件や製品側のScene遷移は弱めていない。

失敗した試行は最終成功に含めない。中間XML・ログ・スクリプト・ハッシュ・画像はローカル証跡として保存している。

## 未実施

配布対象の実機・全ロケール・OSマウスだけでの全対戦完走・Profiler測定・生成Windowsプレイヤーの全操作は未実施。保留背景には変更なし。コミット対象は当チャットの実装・テスト・関連設計と結果だけで、元からあるユーザーのフォント・修正依頼書・AssetOrganization等は含めない。
