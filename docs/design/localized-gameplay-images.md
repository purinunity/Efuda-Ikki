# 対戦画面の翻訳画像を表示する

## 1. 基本情報と承認

| 改訂 | 状態 | 作成者・日付 | 対象環境 | 承認者・日時 |
| --- | --- | --- | --- | --- |
| 1 | Approved | Codex、2026-12-13 | Unity 2022.3.62f2、Localization 1.5.13、既存プレイヤー | ユーザー、本チャット「承認」。記録時刻 2026-12-13 11:17 JST |
| 2 | In Review | Codex、2026-12-13 | 同上、Windows プレイヤー | 未承認。追加範囲は9節のビルド用パス参照 |
| 3 | Implemented | Codex、2026-12-13 | 同上、通常対戦・バトルグラウンド | ユーザー、本チャットの改訂3提示に対する「承認」。記録時刻 2026-12-13 11:28 JST。9節「改訂3」の札効果と説明 |
| 5 | Implemented | Codex、2026-12-13 | 同上、ゲーム画面の UI Image | ユーザー、本チャットの「承認します」。2026-12-13 11:47 JST 記録。既存 LocalizeSprite の共通化と対戦相手選択の事前配線 |
| 6 | Implemented | Codex、2026-12-13 | 同上、翻訳対象の UI 画像 | ユーザー、本チャット「承認」。2026-12-13 12:04 JST 記録 |

対象は `docs/design/localized-gameplay-images.md`。利用者から報告された翻訳画像の適用漏れを、feature/kazutaka の 8a77b33 で調査した。

## 2. 目的と受け入れ条件

通常対戦とバトルグラウンドで、選んだ言語の特殊札説明、勝敗背景、対応する対戦ボタン、親マーカー、コインを表示する。対象言語は ja、en、ko、zh-Hans。カードの識別、勝敗、親子の判定、入力条件は既存処理を使う。訳文の改稿や新規画像の制作は別途素材の確認を要する。

## 3. 現状と原因

- オプションの LanguageSelector が LanguageManager に言語変更を依頼する。通常の画像は LocalizeSprite が有効な間、UIImages の LocalizedSprite.AssetChanged を購読し、Image とボタンの SpriteState へ反映する。ファイル名やフォルダー名からの自動選択は行っていない。
- UIImages Shared Data には29キー。特殊札説明と勝敗背景のキーがない。SpecialCardTooltipTarget と SpecialCardTooltipImageTarget は ShowdownCutInAssetSet の固定 Sprite を共通の SpecialCardTooltip に渡す。MatchResultPanel.Populate も MatchResultVisualAssets の固定背景を毎回代入する。
- latest.unity には Gameplay インスタンス上の LocalizeSprite 追加 Override が5個あり、CoinTossPanel の親・子画像も Scene で指定している。battleground.unity にある LocalizeSprite は役一覧ページ用の1個。共通 Gameplay と CoinToss の Prefab に上記の設定がないため、バトルグラウンドに引き継がれない。
- HandRevealPanel は表示開始・決定時に固定画像を書き込み、RoleListPanelController も初期化時にボタンの固定画像を設定する。翻訳の読み込み順で表示が変わり得る。
- 英語画像を目視し、背景の 2.png が Victory、6.png が Defeat であることを確認した。勝利.png は特殊札選択画面で、既存の card_select 登録と一致する。ボタン画像 7～10 は Rulebook / Credits の通常・ホバー絵で、本調査では利用画面を特定できていない。
- 調査時の Unity Console はエラー0、警告0。画面操作での再現・プレイヤービルド検証は未実施。

## 4. 表示とデータの設計

特殊札は SpecialCardCatalog の安定 ID に基づく UIImages キー tooltip_<id> を使う。以下は英語版の絵柄で照合した番号で、実装時に他言語も各画像の内容と照合する。列挙値・解放順から画像番号を推測しない。

| 画像番号 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ID | bonus_05 | bonus_10 | bonus_15 | aiko | seal | sunny | rain | festival | swap | curse | bet | double_score |

両 TooltipTarget は対象カードと従来のフォールバックを共通表示先へ渡す。表示側が選択中のカードに限って翻訳を購読する。ポインター退出、無効化、所有者・札の交代で古い購読を解除し、遅れて届く結果を捨てる。鬼札など素材のない札は既存表示を使う。MatchResultPanel は勝敗の bool で result_win / result_lose を選び、開いている間だけ現在の背景を更新する。既存のボタン表示も、キャラクター選択用の画像を出す場合に限り select_cpu / select_cpu_hover を利用し、他の遷移ボタンの表示を保持する。画像取得に失敗した場合は既存 Sprite を使用する。ゲーム進行を読み込み待ちにしない。

## 5. Prefab・Scene 構成

既存の Gameplay、CoinToss、MatchResult、SpecialCardTooltip と各 Image / Button を再利用する。静的な階層、配置、Canvas、生成方式はそのまま使う。Gameplay の5対象には共通 Prefab の段階で LocalizeSprite を1つずつ設定し、latest の対応する追加 Override のみを取り除く。CoinToss も同じ所有単位に寄せる。HandRevealPanel と RoleListPanelController は翻訳を持つボタンの Sprite / SpriteState を固定画像で上書きしない。入力と開閉処理は従来どおりとする。

## 6. Inspector と変更資産

| 資産 / 対象 | 現状 | 承認対象の変更 |
| --- | --- | --- |
| Assets/Prefabs/UI/Game/Gameplay.prefab の捨札確定、役一覧、手札公開、両側の親マーカー | latest.unity のみの追加参照 | latest の normal / highlighted の組を順に confirm_discard、role_view、open_hand と各 _hover、マーカーは両方 parent_makar として共通化。locked は空、setNativeSize はオフ |
| Assets/Prefabs/UI/Game/CoinToss.prefab の CoinTossPanel | Prefab の翻訳画像参照は空 | localizedParentSprite / localizedChildSprite を UIImages の coin_parent / coin_child に設定 |
| Assets/Scenes/latest.unity | 上記の追加コンポーネント・画像参照 Override あり | 共通化した同一項目だけ個別に整理。文字列の Override は保持 |
| Assets/Localization/UIImages Shared Data.asset と UIImages_{ja,en,ko,zh-Hans}.asset | 対象14キーなし | 特殊札12キー・勝敗2キーを追加。札画像は production/ui/popup/special_cards 配下、背景は production/ui/backgrounds/common 配下。素材フォルダー kr → ko、zh-Han → zh-Hans。ja/kr/zh-Han の勝敗は win_background / lose_background |
| Assets/AddressableAssetsData/AssetGroups/Localization-Assets-* | 翻訳テーブル用の既存グループ | 上記 Sprite の登録に必要なエントリー・言語ラベルのみを Localization Editor で追加 |

コード変更対象は Assets/Scripts/UI/Tooltips の SpecialCardTooltip、SpecialCardTooltipTarget、SpecialCardTooltipImageTarget と、Assets/Scripts/UI/Overlays の MatchResultPanel、HandRevealPanel、RoleListPanelController。既存の固定 Sprite、配列順、Button.onClick、RectTransform、Prefab 接続を保護する。セーブ・Package・ProjectSettings の移行は不要。

## 7. 実装順と復元

承認後に素材内容と Sprite インポートを照合し、テーブル登録、動的表示、共通 Prefab 配線の順に進める。Editor 上で両 Scene の実効値とコンポーネント数を比較する。取り消す場合は本件の実装コミット単位で戻す。

## 8. 検証

| 対象 | 操作・合格条件 |
| --- | --- |
| テーブル | 14キー×4言語の Sprite をロードし、絵柄とカード ID・勝敗を照合。既存キーの GUID と参照を比較 |
| 特殊札 | 選択画面・対戦・カットインの該当箇所でホバーし、札の高速移動・即退出・再表示で古い絵が出ない。利用可能な12種と素材のない札の従来動作を確認 |
| 両 Scene | 各言語で親・子、親交代、捨札確定・役一覧・手札公開の通常／ホバー／決定、勝ち／負け、戻り先別のリザルトボタンを確認 |
| 回帰 | 再入場、言語切替後の再表示、プレイヤービルドで Addressables を読み込み、Console、Missing 参照、想定外 Override、入力・配置差分を確認 |

## 9. 素材の注意点

英語の 8.png は減点を10点、10.png は減点を15点と記載している。SpecialCardCatalog の日本語説明はそれぞれ20点、10点。ゲーム効果と照合し、文面が異なる絵は公開対象として合格扱いにせず報告する。ゲームのルールを画像に合わせて変更しない。

### 改訂2の追加範囲（承認待ち）

Addressables 1.25.0 の BuildPlayerContent が BuildScriptBase.ErrorCheckBundleSettings で NullReferenceException となり、カタログを生成できない。既存の Default プロファイルを Editor API で検査すると、次の6グループで BuildPath と LoadPath の両方が null に解決された。失敗は素材をバンドルに格納する前に発生する。

| 保存場所 | 対象ファイル（各名称の末尾は _BundledAssetGroupSchema.asset） |
| --- | --- |
| Assets/AddressableAssetsData/AssetGroups/Schemas/ | Localization-Asset-Tables-Japanese (ja)、Localization-Asset-Tables-English (en)、Localization-Asset-Tables-Korean (ko)、Localization-Asset-Tables-Chinese (Simplified) (zh-Hans)、Localization-Assets-Shared、Localization-Locales |

| Inspector の参照 | 6件共通の現在値 | 6件共通の変更後の値 |
| --- | --- | --- |
| BuildPath | 7743a11be029d9a46a62eb8449907338（未定義） | Local.BuildPath、0f43297a94cd83b4bb94cf81b167188d |
| LoadPath | 37fc4c60d93116d41a70d7acc89b4180（未定義） | Local.LoadPath、b1ed300efb768ce4b826cedd51c130b5 |

既存のローカル配布先に6グループを接続する。対象は合計12参照。変更後はプロファイル解決、Addressables コンテンツビルド、Windows プレイヤービルドの順に検証し、配布用カタログから両 Scene の4言語の Sprite が表示されることを確認する。復元は設定差分のみを戻す。新規 Prefab・階層・スクリプトは必要ない。

### 改訂3　特殊札の効果を説明画像に合わせる（承認済み）

ユーザーの依頼「画像に合わせて修正して」に基づく。4言語の特殊札画像8・9・10と、既存文書「【0901更新】絵札一騎仕様書」の特殊札一覧が一致する。改訂1で報告に留めたゲームルールを次の範囲で修正する。

| 札 | 画像に合わせる挙動 | 確認例 |
| --- | --- | --- |
| 祭札 | 使用者に各50%で＋20点または−10点。得点の下限は0 | 20点から40点または10点。5点から減点の際は0点 |
| 呪札 | 相手を15点減点。日本語の札名も画像の「呪札」に統一 | 相手が20点なら5点、10点なら0点。使用者の得点は維持 |
| 換札 | 双方の役を交換し、各自の得点に新旧の役の基礎点差を反映する。個別の加減点は元のプレイヤーに属する。日本語説明を「自分と相手の役を入れ替える。」にする | 天主35点と一双5点の交換後は5点と35点。後続の得点札はその使用者・対象に適用する |

換札の画像には独立した加減点の扱いまで記載がない。役の変化に基礎点差を反映する既存の晴札・雨札の処理に合わせた設計とする。現在の優先順では換札は得点札より先に発動する。祭札のテスト用上書き引数は指定値を尊重し、ログには選んだ変動値を記録する。

変更予定は Assets/Scripts/Core/SpecialCardEffectPolicy.cs（共通効果・ログ）、Assets/Scripts/Gameplay/Cards/SpecialCardCatalog.cs（表示名・説明）、Assets/Tests/EditMode/SpecialCardEffectPolicyTests.cs と Assets/Tests/Editor/SpecialCardResolverTests.cs（共通処理とゲーム側の入口）。CPU は札IDと役の条件で使用を決めるため、数値の二重設定はない。Scene・Prefab・Inspector・保存値・素材の変更は不要。既存セーブは同じ札IDのまま利用する。

承認後は既存の固定乱数を使って両分岐、0点の下限、15点減点、役交換と点数加減の順序、効果ログを確認する。実行時の説明と計算結果を照合し、該当テスト結果を10節に記録する。復元はこの改訂の実装コミット単位とする。

### 改訂4　対戦相手選択画面の勝利表示（未承認・取り下げ）

2026-12-13、未承認。改訂3後の c4d7b5a で StageSelect.prefab の背景・ボタン、latest.unity の Override、StageSelectPanel.RefreshProgression、9人×5状態の原画を調査した。背景は城と配置枠。通常・通常ホバー・ロック中の人物画は文字を含まない。クリア済みの通常・ホバーの18枚に日本語の「勝利」が焼き込まれている。戻るボタンの LocalizeSprite は Scene で back_button / back_button_hover に配線済み。リポジトリ内に、この18枚に対応する他言語の人物画は特定できなかった。

**期待動作**　日本語では既存のクリア済み絵柄を表示する。英語・韓国語・簡体字中国語では対象人物の通常絵・通常ホバー絵の右下に、それぞれ Victory・승리・胜利 を表示する。未クリア・ロック中は印を隠す。

| 変更資産 | 現状からの変更と責務 |
| --- | --- |
| Assets/Prefabs/UI/Components/StageVictoryLabel.prefab（新規） | RectTransform、TextMeshProUGUI、LocalizeStringEvent、LocalizeTmpFont で共通ラベルを構成。UI.stage_victory を TMP に接続する。赤文字・白縁、raycastTarget オフ。280×280 の人物ボタン右下にアンカー・ピボット (1,0)、位置 (−8,8)、領域 156×68、単一行・右揃え・自動サイズ 22～52 を初期設計値とする |
| Assets/Prefabs/UI/Menu/StageSelect.prefab | 既存の9ボタンごとに上記ラベルを子として配置。各ラベルは初期非表示。CharacterBinding に対応するラベル参照を新設して接続する。既存の人物ID、Sprite、Button.onClick、配列順、Scene Override は維持 |
| Assets/Scripts/UI/Menu/StageSelectPanel.cs | 有効中だけ言語変更を購読。言語初期化完了・言語切替・画面再表示・進捗更新で現在の状態を評価し、通常画像、ホバー画像、ラベル表示を一緒に更新する。旧ラベル非表示処理の影響を受けず再表示できることを確認する。新規参照がない構成は既存表示へフォールバック |
| Assets/Localization/UI Shared Data.asset、UI_{ja,en,ko,zh-Hans}.asset | stage_victory を追加し、順に「勝利」「Victory」「승리」「胜利」を登録。既存の言語別フォント・白縁マテリアルを再利用 |

Prefab と Inspector で組み立て、実行時は選択言語とクリア状態の表示だけを更新する。永続データ移行は不要。実装後に latest の通常導線から入場し、全9人のクリア済み通常・ホバー時の言語、未クリア・ロック時の非表示、押下・戻る・再入場、言語切替、文字切れと二重表示を確認する。画面比率は 1920×1080 / 1280×720 で確認。復元は改訂4の実装コミット単位。実装と検証は未着手。

### 改訂5　LocalizeSprite で静的画像と状態が変わる画像を切り替える（実装済み）

最新要件は「勝利画像はテーブルに追加したタイミングで切り替わる」。改訂4は履歴として残す。文字の重ね描き・翻訳画像の制作は行わず、登録済み Sprite の表示を目的とする。対象は配布対象の latest / battleground とそこから使う Prefab の Unity UI Image・Button。旧検証 Scene の SpriteRenderer アニメーションは今回の UI Image 配線とは別の表示方式。

| 資産・責務 | 改訂5の変更 |
| --- | --- |
| Assets/Scripts/UI/Localization/LocalizeSprite.cs | 既存の normal / highlighted / locked、setNativeSize の名前・型・既存値を維持。単一画像はこれまでどおりアタッチしてテーブルを指定する。複数の元絵を表示する Image には Inspector で「元 Sprite → 翻訳テーブルのキー」の任意リストを設定可能にする。ゲーム側が渡す元絵とボタン状態を記憶して対応するキーだけを解決する。テーブル未登録・言語欄が空・読み込み失敗時はその状態の元絵を表示する |
| 動的画像の表示元 | Card、PlayerController、BattleGroundVisualTheme、CharacterManager、MainMenuPanel、SpecialCardSelectPanel、StageSelectPanel、FullscreenToggle、CloseButtonStyle、RoleListPanelController、HandRevealPanel、DiscardPreviewPanel、ShowdownCutInPopup.View、CoinTossPanel、MatchResultPanel、SpecialCardTooltip の Sprite / SpriteState / overrideSprite の代入・復元経路を確認し、対象 Image に設定がある場合は同じ表示窓口に元絵を渡す。既存のコイン等の翻訳も活かし、同じ表示先を二重購読しない。null の代入は非表示、同じ元絵の再指定は再ロード不要。表示用の訳済み Sprite をカード判定や元絵の復元値に使わない |
| Assets/Prefabs/UI/Menu/StageSelect.prefab | 既存の9個の人物ボタンの Image に LocalizeSprite を各1個追加。通常・通常ホバー・ロック・クリア済み・クリア済みホバーの既存 Sprite を各人物の対応リストへ接続。テーブルは UIImages、キーは stage_<StageCharacterCatalog の ID>_<normal / normal_hover / locked / cleared / cleared_hover>。未登録キーは名前で先に保持し、既存 Sprite 参照・並び・Button.onClick・Scene Override を保持。新規階層やラベルは不要 |

**登録時の操作**　例えば boy の勝利絵は UIImages の stage_boy_cleared、ホバー絵は stage_boy_cleared_hover の該当言語欄へ Sprite を登録する。片方だけ登録した場合も、未登録の状態ではその元絵を使う。登録後のテーブルを読み込む次の Play または更新済みビルドから有効になる。各画像を追加するたびにコード・Prefab を直す必要はない。

**実装・検証**　有効化・言語変更・元絵変更時に現在の要求だけを適用し、非表示・破棄時に購読を解除する。クリア済みの一部だけテスト画像を一時登録し、登録前後、通常とホバー、全9人のロック・解放・クリア、再入場、言語の連続切替を検証する。テスト用登録は検証後に除く。カード表裏、コイン、設定のオンオフ、カットイン、結果画面、既存メニューでも表示状態・入力・画像サイズを回帰確認する。対象資産の差分、Inspector 参照、コンパイル・Console を確認し結果を記録する。セーブ移行は不要。復元は改訂5の実装差分単位。検証結果は10節に記載。

### 改訂6　翻訳前の画像が一瞬表示される問題（実装済み）

**原因**　53a48cb の LocalizeSprite.ResolveMapped は読み込み開始時に元 Sprite を返し、Apply がそのまま描画する。読み込み済みの操作でも Load が無条件に yield する。固定キー方式も、言語変更でキャッシュを空にしてから元絵を適用する経路がある。SpecialCardTooltip.ShowInternal は元絵をセットしてすぐに表示、MatchResultPanel.Populate は背景とボタンの元絵をセットしてから翻訳を購読する。加えて、起動時は GameSettings.Start があとから保存言語を復元するため、一時的な初期ロケールも描画対象になり得る。今回はコード調査までで、発生フレーム数は未計測。

**表示仕様**　設定のない画像は即表示。翻訳対象は現在の言語・元絵・状態について「未解決」「翻訳あり」「翻訳なし／失敗」を区別する。解決済みならそのフレームで反映し、初回などで解決待ちの間だけ対象画像を透明にする。別の言語の画像や前の札を見せない。未登録・読込失敗が確定したらその状態の元絵を表示する。通常画像だけ登録済みの場合もホバー・押下・ロックの表示を個別に解決する。

| 対象 | 変更と確認事項 |
| --- | --- |
| LocalizeSprite.cs | 固定キーと Source Mappings の両経路で上記の状態を扱う。通常画像・SpriteState・明示 override を対象とし、完了済み操作の不要なフレーム待ちを省く。非同期完了時は要求した言語・元絵・有効期間を照合。無効化・解除後は元の表示所有者に戻す。保存済み Sprite、Graphic の色、レイアウト、ボタンの当たり判定を維持し、透明表示中に SetNativeSize で縮めない |
| SpecialCardTooltip.cs、MatchResultPanel.cs | 個別購読の背景・ボタン・札説明にも同じ描画条件を適用。マウス退出、札の乗り換え、リザルトを閉じた後の完了通知を無視する。コインの既存の表示前読込は回帰検証対象 |
| LanguageManager.cs、GameSettings.cs | 保存言語を復元する起動では、使用言語の確定以降に翻訳対象の描画を許可する。保存言語がない初回、無効な保存値、Scene 再入場でも待機を終える。PlayerPrefs のキー・言語選択順は維持 |

Prefab・Scene の追加・再配線、テーブル登録、Inspector の保存値変更は不要。対象は既存の UI 画像で、翻訳素材の後日登録手順は改訂5と共通。承認後に実装し、冷起動・再表示・言語連打・ホバー・ロック・札の連続切替を PlayMode で検証する。初回描画から各フレームの可視性と実際に表示される Sprite（override を含む）を記録し、登録済み画像で元絵や前言語の可視フレームが0であることを確認する。未登録時の元絵、入力・サイズ、読込失敗後の復帰も確認する。復元は改訂6の実装コミット単位。検証結果は10節に記載。

## 10. 実装結果

改訂1の実装は 22087b8。4言語に14キーずつ追加し、Tooltip と MatchResult の表示期間だけ翻訳を購読するよう変更した。Gameplay の5コンポーネントと CoinToss の2参照を共通化し、HandReveal と RoleList の固定画像による上書きを抑制した。

| 2026-12-13 の検証 | 結果 |
| --- | --- |
| コンパイル・Editor | コンパイルエラー0。両 Scene の UiPrefabBuildValidator が通過。5対象が各1個で、通常・ホバー・親子の Inspector キーも照合済み |
| PlayMode | latest / battleground × en / ko / zh-Hans / ja の8条件通過。各条件で12札のカットイン用ホバー、カード本体のホバーと退出、勝敗背景、遷移別ボタン、5部品の通常絵とボタンのホバー設定、コインの両面を UIImages のロード結果と照合。検証中の Console はエラー・警告0。専用プローブは検証後に Assets から除去 |
| 原画照合 | 特殊札48枚の番号とカードを照合。全4言語の8番は祭札の減点を10（実装は20）、10番は呪札の減点を15（実装は10）と記載。英語の9番は役の交換のみを説明し、実装では得点も交換する。原画の修正は未実施 |
| Windows 配布検証 | Addressables コンテンツビルド失敗。原因と設定案は9節。Windows プレイヤーでの受け入れは保留 |
| 既存の降参・再入場テスト | SceneRoundTrip_SurrenderReturnsToMenuAndAnotherRunStartsFresh 成功。降参からリザルトを経てメニューに戻り、再入場する経路を確認 |
| 既存カットイン統合テスト | InactiveSceneAuthoredShowdownPopup_DisplaysSprites は LatestScenePlayModeIntegrationTests.cs 66行で停止。テストが指定する characters/player/normal.png は変更前コミット 8a77b33 にも存在せず、翻訳画像のアサーションに到達しなかった |

### 改訂3の実装・検証記録（2026-12-13）

SpecialCardEffectPolicy と SpecialCardCatalog に9節の3枚の効果・説明を反映した。SpecialCardEffectPolicyTests と SpecialCardResolverTests で、祭札の両分岐と0点止まり、指定した変動値のログ、呪札の15点減点と下限、換札の前後に加点がある場合の所有者、3枚の表示名と説明を検証した。

Unity 2022.3.62f2 の EditMode で上記2クラスと BattleGroundSpecialCardPolicyTests、CatalogCharacterizationTests の計106件がすべて成功。コンパイルエラー0、確認時の Console はエラー0・警告0。差分は上記4スクリプトと本書。今回の検証はルールと対戦側APIを対象とし、Windows プレイヤーの配布検証は改訂2の承認待ち。

### 改訂5の実装・検証記録（2026-12-13）

実装 c477bd2。上記の表示元16スクリプトと LocalizeSprite、StageSelect.prefab を変更した。Inspector の Source Mappings に元の Sprite と UIImages のキーを指定する。固定画像は従来の Normal / Highlighted / Locked が使える。人物ボタン9個には5状態の各キーを設定済み。

Unity 2022.3.62f2 の PlayMode で以下を確認した。

- 対戦相手選択画面で全45組の元画像とキーを照合。初期状態から9人クリアまでの10段階で表示・操作可否を確認した。
- 英語の stage_boy_cleared のみを一時登録すると、通常時のみ訳画像、ホバー時は元絵になった。stage_boy_cleared_hover も登録すると実際のポインター入退場で両方切り替わった。未登録の ko・zh-Hans・ja、言語の連続切替、戻る・再入場も成功。進捗とテーブルは検証中だけのデータを使い、配布テーブルへの変更はない。
- カード表裏の高速な変更・元画像取得・空表示、設定の ON/OFF とホバー用 Sprite を照合。既存の特殊札説明、コイン、親印、対戦ボタン、リザルトは両 Scene × 4言語で確認した。
- 両 Scene の Prefab 検証成功。対象 EditMode テスト21件成功。コンパイルエラー0、最終 Console はエラー0・警告0。検証用プローブは除去した。Windows 配布版の検証は改訂2の承認待ち。

### 改訂6の実装・検証記録（2026-12-13）

保存言語の復元を GameSettings.Awake から開始し、LocalizeSprite は選択言語のテーブルと画像の解決を待って描画する。待機中は Image の描画メッシュだけを空にする。特殊札の説明とリザルトも同じ仕組みを使用する。変更資産は9節に記載した5スクリプト。本改訂による Scene・Prefab・Inspector・配布テーブルの変更はない。

- Unity Editor の PlayMode で英語を保存した起動、ホバー・ロック、4言語の連続変更、対戦相手選択の再表示、特殊札の切替、勝敗背景と遷移ボタンを確認。Canvas の描画更新ごとに対象 Image のメッシュと実効 Sprite を照合し、最終試行は正しい表示15回、非表示1160回、誤画像の表示0回（対象画像単位の観測回数）。
- 対戦相手の勝利画像を未登録・無効アドレス・正常登録の順に検証。未登録と読込失敗では元絵に復帰し、正常登録後は訳画像になった。入力対象フラグと画像サイズも確認。無効アドレスに対する Addressables エラーは試験で意図したもの。保存言語なし・無効な保存言語でも復元待ちが終了し、画面の画像が表示された。
- latest・battleground の各4言語で特殊札、コイン、対戦UI、リザルトの既存表示を照合。8条件すべて成功。対象 EditMode テスト21件成功、コンパイルエラー0。検証用スクリプトを削除し、起動前の言語設定と Scene を復元した。Windows 配布版は改訂2の承認待ちで未検証。

## 11. 改訂履歴

2026-12-13　改訂1。画像の未登録、Scene 間の配線差、動的な固定画像代入に対応する初稿。

2026-12-13　改訂1の承認と実装、PlayMode 検証を記録。改訂2で既存の配布設定6件に対する保存値変更を追加提案。改訂2の承認・実装は未了。

2026-12-13　改訂3として、画像を基準にした祭札・呪札・換札の修正を提案。設計レビュー待ち。ゲーム処理の変更・検証は未着手。

2026-12-13　改訂3をユーザーが承認。同日、実装・検証を完了し Implemented に更新。

2026-12-13　改訂4を取り下げ、改訂5を承認・実装。UIImages に後から画像を登録できる動作を検証した。

2026-12-13　改訂6を承認・実装し、描画単位の確認と両 Scene の回帰検証を完了。

## 1201修正ポイント・改訂7（Implemented、特殊札なしの配線は改訂9で確定）

承認者はユーザー。本チャットで改訂5・7の提示に対する「承認」を2026-12-20 11:38 JSTに確認。以下の初稿の未承認表記は提案時点の履歴。最終検証結果は改訂9に記載。

### 1. 基本情報と承認

Codex、2026-12-20 JST、未承認。Unity 2022.3.62f2、Localization 1.5.13、Windows。12月17日版原本の赤字8件中、BG設計改訂5を除く5件。改訂6までの記録は維持する。

### 2. 目的と受け入れ条件

クリア済みの相手9人の通常・ホバー画像、勝敗背景、「特殊札なし」を選択言語で表示する。提供済みの仮タイトルとCPU敗北絵を使用する。特殊札選択の異常は再現条件を調査する。翻訳素材の制作や他の画像の差し替えは含めない。

### 3. 現状調査

9e56c21 の Assets/Localization/UIImages は ja、en、ko、zh-Hans に CPU1～9_win と各 _hover、result_win、result_lose、no_special の21キー×4言語分のGUID文字列がある。表示の正しさは未検証。StageSelect は stage_*_cleared 系を参照し、MatchResultPanel は既に result_win/lose を使う。仮画像10枚のGUIDは既存資産に参照なし。過去ログのコンパイルエラーは現行版で未確認。

### 4. 技術設計

- キャラの Level でキーを対応付ける。日本語画像名は順に1、6、2、8、3、7、4、9、5なのでファイル名順で割り当てない。既存 LocalizeSprite の読込待ち・解除・元画像への復帰を使う。勝敗背景は表示検証のみ。
- Assets/Scripts/UI/Overlays/MatchResultPanel.cs でプレイヤー勝利時に level 1～9 のCPU敗北絵を表示。範囲外・未設定・プレイヤー敗北時は従来のCPU立ち絵を使う。通常対戦・BG共通。開始時や対戦中の立ち絵は維持。
- 特殊札選択の上限4枚、解除、戻る、再入場、連打、説明表示を確認。再現時は原因と修正案を追記して再承認を受ける。

### 5〜6. Prefab構成とInspector変更

Assets/ 以下。Unity Editorで次の項目だけを変更する。階層、RectTransform、既存イベント、Scene Override、共有カードデータ、テーブルは維持。新しい動的生成なし。

| 対象 | 現在値 → 提案値 |
| --- | --- |
| Prefabs/UI/Menu/StageSelect.prefab の各キャラボタン（Image、Button、LocalizeSprite） | sourceMappings の stage_{id}_cleared と同 _hover → CPU{Level}_win と同 _hover。bartender、host、cotton_candy、boy、gold_bob、intellectual、black_long、bandman、game_master 順に1～9。対象18件のキーのみ |
| Prefabs/Cards/Card.prefab の Card（Image） | LocalizeSprite 未設定 → 同じImageに追加。sourceMappings に sp_no_use.Image（e9b28186bb99fdd40a374d27839af953）とBGの noSpecialCard（bd2650d91f2aed4458b6993308799d77）を各 no_special へ登録。通常・ホバー固定キーなし、setNativeSize=false。その他の札は元画像を使う |
| Prefabs/UI/Menu/Title.prefab の Title → TitleButton → Text (TMP) | ルートImageのみ Spriteなし→Sprite/production/title&cpu_lose/タイトル.png、黒→白、Sliced→Simple、preserveAspect 0→1。子のクリック領域とlatestの空文字Overrideを維持 |
| Data/UI/MatchResultVisualAssets.asset と Scripts/UI/Overlays/MatchResultVisualAssets.cs | 新規の非公開シリアライズ配列 cpuDefeatSprites を未定義→9要素。上記フォルダーのCPU①～⑧、ゲームマスターの順。Prefabs/UI/Game/MatchResult.prefab の CpuCharacter（Image）は既存参照のまま実行時のみ表示を切替 |

### 7〜8. 実装と検証

承認後、画像対応のEditModeテストを Assets/Tests/Editor に追加し、Prefab配線、結果表示、選択画面の確認を順に行う。latest・battleground を1280×720と1920×1080で確認。4言語で初回描画・言語変更・ホバー解除・通常札への再利用・勝敗双方・全CPUの対応を確認。タイトルの比率とクリック遷移、選択画面の表示枚数と確定内容、再入場後の二重入力なしを確認する。Console、Inspector、Missing、資産差分を確認。復旧は該当差分のみ戻す。セーブ移行なし。

### 9〜11. 未決事項・結果・履歴

2026-12-20 改訂7初稿。原本で仮画像作成は完了行と赤字の両方にあり、提供素材を組み込む提案とした。CPU敗北絵の使用先はプレイヤー勝利リザルトと仮定。入力異常の原因は未確定。調査のみで実装・Unity検証は承認待ち。

### 改訂7の追加調査（2026-12-20、承認範囲の変更なし）

- 9e56c21 の UIImages Shared Data の各IDを4言語の m_Localized と突き合わせ、PNGの .meta と各言語の Addressables グループまで21件ずつ計84件を確認。簡体字は CPU4 が7、CPU6 が8で他言語と逆。通常画像を日本語と目視比較し、CPU4は紫髪、CPU6は眼鏡で一致した。番号を揃える変更は行わない。実際のロード、ホバー表示、言語変更は未検証。
- SpecialCardSelect.prefab の SPContainer に選択上限を扱う LimitedSelectableCardArea があり、SelectableCards 以下の各札は Card.ToggleSelect から選択を切り替える。別途 SpecialCardSelectPanel.HandleCardSelectionChanged が同じ Button.onClick で表示更新とモードへの反映を行う。TitleUIManager は画面の親を無効化・再有効化するため、初回と再入場で両リスナーの登録順が変わる可能性がある。現時点では原因未確定。
- 既存 LatestScenePlayModeIntegrationTests の当該操作は説明表示と退出を確認する。追加の再現確認では初回と「戻る→再入場」の両方で、1枚選択→解除→4枚選択→5枚目の試行→1枚入替→開始を実施する。各クリック直後に IsSelected、枚数表示、選択枠、SelectedSpecialCardDatas が一致すること、開始時に最後の操作が反映されることを確認する。5枚目の試行と入替には、5枚以上を解放済みのテストデータを使う。

### 改訂7の途中結果（2026-12-20 JST）

StageSelect.prefab の18キー、Title.prefab の背景、MatchResultVisualAssets の9枚と MatchResultPanel の表示を変更。横長の仮画像はCPU敗北時だけ縦横比を維持し、非表示時に従来値を復元する。既存の勝敗背景キーは維持。DecemberRevisionTests でタイトルからの遷移、9人の画像割当、4言語のクリア済み通常・ホバー・押下・ホバー解除、勝敗背景、CPU敗北画像と通常画像の復帰を確認。画像は原本指定の仮素材。Unity Editor内での確認で、配布用Addressablesビルドと実機は対象外。Card.prefab単体の翻訳確認のみでは実際の対戦を保証できず、配線先の変更を改訂9に記載。

Logs/dec-reviewed.xml の全346件中340件成功。失敗は LatestScenePlayModeIntegrationTests のカットイン素材参照、UiSpriteReferenceTests の3画像と役一覧、UiPrefabAuthoringTests の GameplayScreen Override の計6件。マージ直後9e56c21のコピーで同じ6件の失敗を確認した（Logs/dec-before.xml）。既存不具合は変更範囲外。

## 特殊札選択の再入場・改訂8（Implemented）

1. 2026-12-20 JST、Codex。ユーザーが本チャットで「改訂8を承認」（2026-12-20 11:44 JST確認）。改訂7の調査で再現した選択不整合に限る。改訂7の承認は維持。
2. 戻る→再入場でも1クリックで札・枚数・選択枠・開始データを一致させる。
3. Logs/dec-repro.xml の SelectionStaysInSyncOnReentry で2回目の最初の sp_bonus5 は IsSelected が真なのに SelectedSpecialCardDatas が空。親パネルと子Cardが同じButton.onClickに再登録し、選択前の状態で同期する経路がある。
4. Assets/Scripts/UI/Cards/LimitedSelectableCardArea.cs の TryToggleSelection 成功時、状態と枚数の更新直後に C# イベント SelectionChanged を1回発火。失敗時には通知しない。Assets/Scripts/UI/Menu/SpecialCardSelectPanel.cs は既存の selectionCardArea を通じてこれを購読し、札ごとのクリック購読と管理辞書を廃止する。Start・再有効化時に登録し、無効化・破棄時に解除する。
5. SpecialCardSelect → SPContainer（LimitedSelectableCardArea）→ SelectableCards → Slot → Card（Button）の既存構成を維持。
6. Prefab・Scene・Inspector・セーブデータ・上限値の変更なし。通常の手札は追加イベントを購読しない。
7. 上記2ファイルの変更と回帰試験のみ。復旧は当該差分を戻す。
8. DecemberRevisionTests で初回と再入場、連打、解除、上限4枚、入替、開始時のデータを照合し、通常手札の既存試験も実行する。
9. 選択時のアニメーションと同期の順を確認。仕様や保存値の変更が必要なら再レビュー。
10. 2026-12-20 実装・検証済み。LimitedSelectableCardArea の選択成功後に SpecialCardSelectPanel が表示とデータを更新。DecemberRevisionTests.SelectionStaysInSyncOnReentry でメモリ内の進行データを使用し、初回・再入場、解除、上限、入替、枚数表示、選択枠と実際の開始手札の一致を確認した。Sceneカメラで1280×720と1920×1080の描画も確認。通常手札テストを含む全体試験で新規失敗なし。実機での入力は未実施。
11. 改訂8初稿。改訂7で調査のみだった部分の修正提案。

## 実際に対戦で使う「特殊札なし」への翻訳設定・改訂9（Implemented）

1. Codex、2026-12-20 JST。承認者はユーザー。本チャットで改訂9を指定した承認依頼への返信「承認」を2026-12-20 12:04 JSTに確認。改訂7で承認済みの言語とキーを維持。
2. 通常対戦とBGのプレイヤーの「特殊札なし」を選択言語に合わせる。
3. Card.prefab 単体の4言語テストは成功したが、Gameplay.prefab の player_special_card_pool は接続のない配置済みCardを使用する。UIManager が両モードで表示する Card_14_sp_no_use に翻訳設定が届かない。CPUは表示対象外、選択画面では非表示。
4. 汎用の全札が言語変更を購読するのを避けるため、改訂7で追加した LocalizeSprite だけを実際の表示対象に移す。
5. Assets/Prefabs/UI/Components/player_special_card_pool.prefab の SceneCardPool → Card_14_sp_no_use（既存Card、Image、Button、Tooltip）に LocalizeSprite を1個追加。新規生成や階層変更なし。
6. 上記の未設定→sourceMappings 2件（通常 e9b28186bb99fdd40a374d27839af953、BG bd2650d91f2aed4458b6993308799d77 を各 no_special）、固定キー空、setNativeSize=false。Assets/Prefabs/Cards/Card.prefab は改訂7追加前へ戻す。既存Image、配列順、Scene、Overrideは維持。
7. Unity Editorで対象だけ設定し、汎用札から追加分を除去。問題時は本改訂差分のみ戻す。
8. DecemberRevisionTests で両Sceneの実際のプレイヤー札を取得し、ja、en、ko、zh-Hansで翻訳画像と一致し他札に影響しないことを確認する。
9. 既存の対戦開始・再配布での反映、非表示時の解除を確認する。
10. 2026-12-20 実装・検証済み。下記に結果を記録。
11. 改訂9初稿。改訂7の「特殊札なし」の配線先を訂正。

### 改訂9の実装と最終検証（2026-12-20 JST）

- 063d1d0 で Unity Editor を使い、既存の Card_14_sp_no_use に LocalizeSprite と2件の参照を移した。汎用 Card.prefab はマージ直後の 9e56c21 と一致。両Scene、他札の参照、設定値、翻訳テーブルは変更していない。
- DecemberRevisionTests と BattleGroundSceneTests で通常対戦、BG初戦、BG勝利後の次戦の表示中の札を取得。各場面で en、ko、zh-Hans、ja の順に切り替え、Image.sprite と overrideSprite が no_special の該当画像と一致し、他の手持ち特殊札は元の絵を維持することを確認した。英語では非表示時に元の絵へ戻り、再表示時に訳画像へ復帰することも確認した。
- Unity 2022.3.62f2 で関連9件成功（Logs/dec9-target.xml）。全346件中340件成功、6件失敗、スキップなし（Logs/dec9-full.xml）。失敗6件は修正前の Logs/dec-before.xml とテスト名・エラー内容が一致。今回の追加失敗なし。上記の既存6件は未解決。検証はEditor内で実施し、配布ビルド・実機確認は未実施。

### 1201依頼のプレイ確認（2026-12-20 JST）

- Unity Editor の Play Mode で[仮タイトル](evidence/1201-play/title.png)から一騎を選択。進行データはメモリ内で全解放し、英語・韓国語・簡体字中国語・日本語の順で、[クリア済み9人](evidence/1201-play/stagesen.png)の通常時とポインター進入時の画像を UIImages と照合した。言語の切替には SelectedLocale を使用。設定画面での保存は検証していない。
- CPU①を選択し、先頭の副札5の選択・解除、4枚選択、5枚目の追加拒否、戻る、同じ相手を再選択して同じ操作を実施。各操作で選択状態・枚数データ・対戦用リストが一致。[再入場後の4枠](evidence/1201-play/selection2.png)にある副札10・副札15・呪札・倍札が初局に揃い、呪札を選んで公開できた。
- 一騎・BG の公開前の「特殊札なし」と BG 敗北背景は4言語すべてでテーブルと一致。ただし[英語の BG 敗北画面](evidence/1201-play/bg-loss-en.png)では最高得点時の札を表示する別枠の「特殊札なし」が日本語のまま。対戦中の札とリザルト内の縮小表示は区別して記録した。

### 勝敗画面の確認（2026-12-20 JST）

- [一騎は10局目に0対5で敗北](evidence/1201-play/bg-win-ikki-loss.txt)。[再戦では3局目に90対0で勝利](evidence/1201-play/ikki-win.txt)。[一騎のCPU①](evidence/1201-play/ikki-win-en.png)と[BGのCPU②](evidence/1201-play/bg-win-en.png)で仮敗北画像が変わった。横長の白い仮素材の文字は小さい。他の7人への勝利は今回の実プレイでは未確認。
- 検証中に演出送りがタイムアウトしたため、検証用のキー入力タイミングを変更して再実行した。両モードの勝敗背景を4言語で照合。切替直後は画像参照が合っていても背景がまだ描画されない場合があり、再試験で描画用メッシュの生成も確認した（Logs/play1201-7.xml の2件成功）。[日本語のBG敗北](evidence/1201-play/bg-loss-ja.png)・[一騎勝利](evidence/1201-play/ikki-win-ja.png)とも読み込み後は表示された。[一騎の対戦中の英語表示](evidence/1201-play/no_specialen.png)も記録した。
- 操作条件は [BGのプレイ記録](battleground-spec-alignment.md)と同じ。検証用コードは撤去し、ゲーム本体・Prefab・Inspector への変更は残していない。

## 改訂10　1201プレイ確認で見つかった表示4件（Implemented）

1. 2026-12-20 Codex。feature/kazutaka 9ebd47e、Unity 2022.3.62f2、Localization 1.5.13。ユーザーが本チャットで 8301ab2 の提示に「改訂10を承認」と回答。2026-12-20 12:39 JST 記録。
2. 一騎・BG の手役を枠内に収め、BG の降参と結果文、両モードの結果の特殊札なしを4言語に対応させる。CPU仮敗北絵の文字を読みやすくする。対戦ルール、進行保存、通常肖像、タイトル、原画、未使用の報酬画面は対象外。
3. 上記プレイ画像参照。PlayerRole は固定180で折返しあり。降参は固定文、GameSessionFlow が日本語のボタン名・記録を組み立て、結果の特殊札2枠には翻訳設定がない。2048×1152の仮絵を幅180に縮小しており、文字の高さは約7px。
4. Assets/Localization の UI String Table（Shared Data と ja、en、ko、zh-Hans）に降参、確認文、確定、戻る、メニューへ、次の対戦へ、今回と最高の2引数書式の7キーを追加。既存値は維持。静的文は Unity Localization の既存コンポーネントで翻訳。BGの現在・最高記録を数値で GameSessionFlow → ISessionPresentation → GameplaySessionPresentation → MatchResultPanel に渡し、勝敗に応じたボタン名と記録を表示側で解決。表示中の言語変更に追従、非表示で購読解除。未取得時は現行日本語に戻す。一騎の既存選択ボタン、任意の表示指定は維持。
5. Assets/Prefabs/UI 配下の既存階層を利用。Scene、オブジェクト階層、アンカー、入力配線、Prefab 接続と既存 Override は変更しない。以下の変更は Unity Editor で行う。
6. Inspector の変更対象は次の通り。
   - Components/character_hud.prefab の CharacterManager → role_frame → PlayerRole の TMP は Auto Size を無効から有効、最小18を維持、最大72から180、折返しを有効から無効へ。縮尺0.01の表示領域が高さ約50しかないため RectTransform.sizeDelta.y を46から236に広げ、位置・幅・親枠は維持。ルーレットと確定表示を共通で収める。
   - Game/Gameplay.prefab の SurrenderButton/Label と Game/SurrenderConfirmation.prefab の Panel 配下 Question、Confirm/Label、Cancel/Label は固定文をフォールバックとして保持し、未設定の翻訳イベントに各 TMP.text と上記キーを設定。Game/MatchResult.prefab の Summary と ContinueButton/Label を含む計6つの TMP に未設定の LocalizeTmpFont を追加し、Fonts/MainFont を参照。既存フォントとサイズ設定を保持。
   - 同 MatchResult の PlayerSpecial と CpuSpecial は LocalizeSprite なしから改訂9と同じ2件の sourceMappings（通常・BG → UIImages/no_special、固定キー空、setNativeSize=false）を追加。その他の札は変更しない。
   - 同 CpuCharacter の Image に表示用のメッシュ補正コンポーネントを追加し、MatchResultPanel から参照を新設。勝利時の仮絵のみ中央を等比拡大（CPU①～⑧は3.5倍、ゲームマスターは2倍）。文字の横幅は原画上で約462・840px。中央の白い余白のみを除き、枠・Sprite参照・縦横比は保存。通常絵・終了時は補正なし。新しい画像は作らない。
7. 翻訳テーブルと表示、結果への数値受け渡し、Prefab設定、Editor回帰試験の順で実施。既存のテスト用 ISessionPresentation 実装も追従。検証用Editor処理は撤去。
8. 4言語×全11役、BG降参確認・取消・確定、勝敗と連勝数、言語切替、両者の特殊札なしと他札の復帰、仮絵9人と通常絵復帰を検証。1280×720・1920×1080で枠、欠字、見切れを確認。Play Mode で再対戦し、Console、Inspector、参照、差分、既存失敗との差を記録する。
9. 長文のはみ出し、言語切替時の描画待ち、仮素材以外への拡大適用に注意。保存値や対象資産の追加変更は再レビュー。
10. 実装済み。改訂12までの調整を含む最終結果は末尾の検証記録を参照。
11. 2026-12-20 改訂10初稿。ユーザーの修正依頼を受けたレビュー案。

### 改訂10の途中結果（2026-12-20 JST）

4 Prefab と翻訳・結果処理を更新。Logs/rev10play.xml の30件成功。BG13局・一騎8局の敗北まで操作し、BGの降参取消と結果画面を4言語で確認。Logs/rev10inspect.xml は追加した特殊札2枠と記録の回帰試験を含む4件成功、英語の役名幅の検証1件失敗。Logs/rev10inspect2.xml で4言語×11役の1行表示、全CPU仮絵の倍率と降参確定を確認したが、[英語の三珠](evidence/1201-r10/before-width.png)は左右が枠外。幅対応を改訂11に分離。改訂10は未完了。

## 改訂11　役名の文字領域の幅のみ調整（Implemented）

1. Codex、2026-12-20。ユーザーが本チャットの改訂11（07004ea）への承認依頼に「承認」と回答。2026-12-20 12:59 JST 記録。改訂10の承認と実装を維持する。
2. 英語の長い役名も白枠内に1行で収める。
3. 1280×720の撮影で白枠内側は約158px、Three Jewels の描画幅は約218px。TMPの自動縮小が参照する幅が枠より大きい。
4. 文字領域を現状の約64%にして既存の自動縮小を利用する。短い役名の最大サイズは維持。
5. Assets/Prefabs/UI/Components/character_hud.prefab の CharacterManager → role_frame → PlayerRole だけが対象。一騎とBGで共用。
6. Unity Editor で RectTransform.sizeDelta.x のみ1013.8から645へ。親の幅10.24と縮尺0.01のため文字領域幅は1024.04から655.24になる。高さ236、位置、親枠、参照、イベント、Scene、その他の保存値は変更しない。
7. 幅の更新と回帰試験。改訂10と合わせて検証。
8. 4言語×11役を1280×720・1920×1080で描画し枠と文字の間隔、欠字、見切れ、持ち点との重なりを確認。両モードのプレイと関連テストを再実行する。
9. 英語の長い役名は小さくなるため実画面で可読性を確認する。
10. 実装済み。改訂12までの調整を含む最終結果は末尾の検証記録を参照。
11. 2026-12-20 改訂11初稿。改訂10の幅維持条件のみ見直す。

### 改訂10の検証記録（2026-12-20 JST、6dc9e98）

- 全体試験 Logs/rev10full.xml は347件中341件成功。失敗6件は Logs/dec-before.xml の6件と名前・エラー内容が一致。DecemberRevisionTests は5件すべて成功。自動試験の成功とは別に、役名の左右のはみ出しが残るため改訂10を Implemented としていない。
- Play Mode の自動操作で手札交換から公開、敗北まで進行。[英語の降参確認](evidence/1201-r10/dialogen1280.png)、[韓国語の降参確認](evidence/1201-r10/dialogko1920.png)、[英語の敗北画面](evidence/1201-r10/result_loseenTrue1280.png)を記録。降参は4言語で取り消し、別の試行で確定して結果表示を確認。言語切替は SelectedLocale を使用。
- 勝利時の全9人の比較では結果Prefabに検証用データを渡した。[CPU①](evidence/1201-r10/portraiten11280.png)・[ゲームマスター](evidence/1201-r10/portraiten91920.png)・[簡体字](evidence/1201-r10/portraitzh-Hans11280.png)。両者の「特殊札なし」、ボタン、今回3・最高17を表示。手札、共通札とプレイヤー画像はこの単体検証では空。通常肖像への復帰、特殊札の切替と連勝数の引数は回帰試験でも検証。1280×720・1920×1080で描画。配布版、実機は未確認。検証用の一時コードと自動生成のフォント差分は除去した。

### 改訂11の実装・検証（2026-12-20 JST）

- Unity Editor で PlayerRole の sizeDelta.x を645に変更。Prefab差分は1行のみ。左右幅の回帰試験 LocalizedHandNamesFitTheHudFrame を追加。Logs/rev11play.xml は再プレイ2件と DecemberRevisionTests 6件の計8件成功。BGは12局で85対0から次戦100対115へ、一騎は6局で40対0。[実対戦の英語勝利画面](evidence/1201-r11/result_winenTrue1280.png)で今回・最高、次の対戦、特殊札なし、CPU仮敗北画像を確認。
- 両モードの公開前に4言語の翻訳テーブルから全11役を順に表示し、2解像度で撮影。[三珠](evidence/1201-r11/roleTrueen三珠1280.png)と[七光](evidence/1201-r11/roleFalseen七光1920.png)を含む[176画面の余白](evidence/1201-r11/margins.csv)は白枠内の暗い画素を計測。左右は1280幅で最小9px、1920幅で最小14px。全件1行で持ち点との重なりなし。
- 短い英語の[Light](evidence/1201-r11/roleTrueen光1280.png)と[Keep](evidence/1201-r11/roleFalseen天守1920.png)の下端が枠の下に1px出た画面が6件。改訂11の幅変更では文字が最大サイズ付近となる短い役の上下は改善しない。全方向の収まりは未完了。

## 改訂12　短い役名の上下の余白（Implemented）

1. 2026-12-20 Codex。ユーザーが本チャットの最大120～100・5刻みの調整案に「改訂12を承認」と回答。2026-12-20 13:02 JST 記録。改訂10・11の承認記録は維持。
2. 両モードの役名の上下にも余白を確保する。長い英語の幅改善を維持。
3. 直上の176画面で英語の下端の突出、他言語でも枠線に接する例を確認。
4. 固定の枠、表示位置、自動縮小の下限を維持し、短い役にだけ影響する最大サイズを抑える。
5. Assets/Prefabs/UI/Components/character_hud.prefab の CharacterManager → role_frame → PlayerRole の TMP のみ。
6. Auto Size の m_fontSizeMax を180から120へ。検証で上下左右の白い余白が2px未満なら5刻みで最小100まで下げ、条件を満たす最大値を採用。幅645、高さ236、最小18、他設定、参照、階層、Scene、配線は維持。
7. Unity Editor で上限を変更し、回帰試験を強化。
8. 4言語×全11役×2解像度×両モードの描画で余白・欠字・可読性を照合。両モードの再プレイ、全体試験、差分確認。
9. 短い役が従来より小さくなる点を確認する。
10. 実装済み。改訂12までの調整を含む最終結果は末尾の検証記録を参照。
11. 2026-12-20 改訂12初稿。改訂11の最大サイズ維持のみ見直す。

### 改訂12の実装・プレイ結果（2026-12-20 JST）

- Unity Editor で character_hud.prefab の PlayerRole の最大サイズだけを180から120に変更。幅645、高さ236、最小18は維持。追加の縮小は不要だった。回帰試験 LocalizedHandNamesFitTheHudFrame に上限と空白以外の文字の可視性を追加した。
- 一騎とBGをタイトルからPlay Modeで再プレイ。全解放した一時データを使い、UIのポインター操作と演出送りを代行して進行を加速した。ゲームの勝敗は指定していない。BGは10局で[25対0の勝利](evidence/1201-r12/bg-win.png)から[次戦100対115](evidence/1201-r12/bg-next.png)を確認し、降参を確定。一騎は8局で[75対0の勝利](evidence/1201-r12/ikki-win.png)。[プレイログ抜粋](evidence/1201-r12/play.txt)と Logs/rev12play.xml の2件が対応する。
- 全役を網羅するため、初局の公開前に両モードで各言語の Roles テーブルの11役を順に表示し、元の手役に戻して対戦を続けた。各撮影で1行表示、TMPのオーバーフローなし、全非空白文字の表示を確認。全11役が自然配札で成立したという意味ではない。
- [176画面の余白](evidence/1201-r12/margins.csv)は各解像度の白枠の内側で赤成分200未満の文字画素から枠線までを測定。True はBG、False は一騎。1280×720の最小余白は左9、右10、上6、下2px。1920×1080は左14、右15、上9、下2px。すべて2px以上で、持ち点と重ならない。
- 比較用の画像は [Three Jewels](evidence/1201-r12/bg-three-jewels.png)、[Light](evidence/1201-r12/bg-light.png)、[Keep](evidence/1201-r12/ikki-keep.png)、[日本語](evidence/1201-r12/bg-ja.png)、[韓国語](evidence/1201-r12/ikki-ko.png)、[簡体字](evidence/1201-r12/ikki-zh-Hans.png)。撮影はシーンのカメラ出力。言語切替直後の他のUIには読み込み途中のものがある。設定保存・OS入力・配布ビルド・実機は今回未確認。

### 改訂10～12の最終判定（2026-12-20 JST）

改訂10・11で残った上下左右のはみ出しは改訂12で解消。3改訂の受け入れ条件を満たした。改訂11と12の全体試験（Logs/rev11full.xml、Logs/rev12full.xml）は各348件中342件成功、既存6件失敗。失敗は Logs/dec-before.xml とテスト名・エラー内容が一致し、今回の追加失敗はない。DecemberRevisionTests は6件全て成功。既存の画像参照5件と RectTransform Override 1件は対象外で未解決。検証用の一時コードと動的フォントの生成差分を除去。改訂11・12のPrefab変更は役名幅と最大文字サイズの2項目のみ。

## 改訂13　1227の対戦終了演出と晴札（Implemented）

### 1. 基本情報と承認
2026-12-30、Codex。ユーザーが本チャットで「改訂13を承認」。記録時刻 2026-12-30 12:13 JST。Unity 2022.3.62f2、Localization 1.5.13。改訂3の札効果、改訂10の結果画面を継続する。

### 2. 目的・要件・対象範囲
[1227修正依頼まとめ](https://docs.google.com/document/d/1VhUKC8juEHMOZ06qSw_jYnv4ydVCKjhm42KGgh2py4Y/edit)のファイル名と12月27日付を採用（本文見出しは1221）。一騎とBGで決着後の操作を明示し、勝利時だけCPU敗北画面を挟む。晴札は依頼表に合わせる。通常ラウンド、降参の既存経路、進行保存、役比較、雨札は維持。

### 3. 現状調査と影響範囲
feature/kazutaka 14c325c。ShowdownCutInPopup.Play は最終決着でも閉じるを出し任意クリック等で終了。GameSessionFlow は勝敗記録後に ShowResult を呼ぶ。MatchResultPanel は勝利時にCPU枠で仮敗北画像を拡大する。latest、battleground に両PrefabのインスタンスとOverrideあり。既存ボタンの永続クリック配線は空。改訂12の既知失敗6件は比較対象。
feature/yugo 64aa6d9 に次へ8画像あり。UIImages の実キーは「次へ」「次_hover」（依頼文は「次へ_hover」）。4言語に両IDが登録済み。降幡担当の本番敗北シーンはリスト上未完了。

### 4. 技術設計
- ShowdownCutInPopup 本体と Sequence で最終決着のみ専用ボタンのクリック・Submitを待つ。既存の任意入力は途中演出まで。連打で次の画面を飛ばさないよう入力解放を待ち、選択を移す。通常ラウンドのCloseButtonは維持。
- MatchResultPanel.Show は playerWon かつ GetCpuDefeatSprite が取得できた場合だけ同じパネルの最前面に全画面表示。2回目の次へで覆いを外し、既存リザルトを操作可能にする。背後のContinue操作を遮断。敗北・画像欠落時は直接リザルト。リザルトのキャラ表示は改訂10のまま。中断・再表示で待機と選択を解除し、購読を重複させない。
- SpecialCardEffectPolicy の Sunny 専用分岐で、光→筋を光→天守（30→35点）、七光→七筋と七筋→天守閣を各据え置きに変更。他は不見→一双→二双→三珠→光、筋→天守→四珠→七光、天守閣維持。ChangeRole の基礎点差加算と効果順を保ち、共通 TryStep は変更しない。

### 5. 部品一覧と Prefab 設計
Unity Editor で Assets/Prefabs/UI 以下に構成する。各新規UIにRectTransformを付ける。

- Components/NextButton.prefab（新規、Image・Button・LocalizeSprite、通常とホバーを翻訳、クリックは所有パネルが実行時登録）
- Game/Showdown.prefab → Stage → NextButton（上記のNested Prefab）
- Game/MatchResult.prefab → CpuDefeatScreen（最終子、全面の黒いImageで入力遮断）→ Artwork（Image）と NextButton（同上、最前面）

### 6. Inspector 設定と既存値の保護
以下は全て未設定から追加。既存の配置、参照、UnityEvent、Scene、Override、原画、パッケージは維持。

| 対象 | 追加値・理由 |
| --- | --- |
| NextButton | 200×100、Imageは日本語通常、比率保持、ButtonはSpriteSwapで強調・選択・押下にホバー画像、永続イベントなし。UIImagesの通常・ホバーをLocalizeSpriteに接続 |
| Showdown | 新規Button参照をStageの新規子へ。初期非表示。左中央アンカー、pivot左中央、位置(20,0)。CPUアイコンは右上なので明記の左中央を優先 |
| MatchResult | 新規画面・画像・ボタン参照を上記の子へ。画面は初期非表示、画面とArtworkは全伸張・余白0、Artworkは比率保持・Spriteなし・入力透過。次へはStageSelectの戻ると同じ左上アンカー・pivot左上、位置(20,-20) |
| 翻訳資産 | yugo の Assets/Sprite/production/ui/button/common/次へ フォルダと1～8.png、各metaをGUID維持で追加。UIImages Shared Dataとja/en/ko/zh-Hans、対応Addressables言語グループに該当2件ずつのみ追加。ID 25713733430562816 と 25713735313805312 を維持 |

### 7. 実装計画
承認後、素材の限定取り込み、部品確認、2画面への配線と待機処理、晴札修正、回帰試験を行う。yugo全体のマージ、他のカットイン翻訳やポーズ関連変更は含めない。

### 8. 検証計画・受け入れ条件
SpecialCardEffectPolicyTests 等で11役の役名と点差、加点保持、雨札・封札を確認。Editor試験で翻訳8参照、Missing Script、両Sceneの実効値と差分を確認。両モードで勝利は次へ2回、敗北は1回、通常局は従来通り。実プレイで画面外クリック、連打、再戦、BG継続と記録を確認。1920×1080・1280×720で4言語の通常・ホバー、画像比率と重なりを確認。コンパイル・Console・全体試験を既知失敗と比較。

### 9. リスク・未決事項とレビュー
本番素材への差替えは別途。画像がない場合の進行停止を防ぐ。将来のブランチ統合に備え翻訳IDとGUIDを保持する。復元は対象差分のみを戻す。セーブ移行なし。

### 10. 実装結果
2026-12-30 JST。SpecialCardEffectPolicy の晴札と、ShowdownCutInPopup 本体・Sequence、MatchResultPanel を変更。Unity Editor で NextButton を共通部品化し、Showdown と MatchResult に組み込んだ。決着時と敗北画像ではホバーが選択状態に隠れないよう選択を解除し、Submitも受け付ける。勝利時は入力を離すまで次の操作を待ち、リザルトの操作を遮断する。素材と翻訳は6節の範囲のみ。Scene、既存の配置、設定、原画の差分なし。

- 全体試験 Logs/r13final.xml は361件中355件成功。失敗6件は Logs/rev12full.xml とテスト名・メッセージが一致（画像参照5、RectTransform Override 1）。SpecialCardEffectPolicyTests 35件、DecemberRevisionTests 8件、BattleGroundSceneTests 5件は全件成功。初回に追加試験で晴札と加点の所有者を取り違え、同じプレイヤーに修正して再試験。BGでは勝利結果を注入し、背後の操作遮断、次戦と最高記録を検証。
- Logs/r13qa5.xml の両モードのPlayMode確認が成功。実Sceneで決着データを指定し、冒頭の入力待ちを省いて通常局・勝敗別のカットインと結果パネルを操作。4言語の通常・ホバー・再表示、クリック判定、二重操作、参照とMissing Scriptを確認。初回の固定フレーム待ちでは非同期読込中の画像を評価したため、描画完了を待って再測定した。
- カメラ出力は2モード×4言語×3画面（勝利決着・CPU敗北・敗北決着）×2解像度の48枚。全画像で文字と枠の描画を確認。決着ボタン中心は1280×720で左から80・上から360、1920×1080で120・540。共通札の白背景の端と約7／10px重なるが、札には重ならない。CPU敗北画面では左上の戻ると同位置。ボタン外のクリックは決着待機の入力条件に含まれないことをコードで確認。
- 仮画像を使用。本番素材、実機、対戦開始から自然決着までの手動通しプレイは未確認。一時的なEditor構築・撮影コードと生成フォント差分は除去。既知の失敗は今回の範囲外。

### 11. 改訂履歴
2026-12-30　改訂13をレビュー提示。
2026-12-30　改訂13の承認、実装、検証を記録。

## 改訂14　yugo の追加画像とカットイン翻訳（Implemented）

### 1. 基本情報と承認
2026-12-30 JST、Codex。ユーザーが改訂14提示に対して本チャットで「承認」。記録時刻 2026-12-30 23:54 JST。Unity 2022.3.62f2、Localization 1.5.13。改訂13までの承認記録を維持。

### 2. 目的・要件・対象範囲
「取り込んで更新かけて」を直前に確認した追加画像118枚の導入と、既存のタイトル・対戦演出への適用として扱う。取り込み元は origin/feature/yugo 64aa6d9、先は feature/kazutaka 369d7af。対象は両モード、ja/en/ko/zh-Hans。

### 3. 現状調査と影響範囲
共通祖先14c325c。yugoの4コミットには、BG用翻訳7キーとコンポーネントの削除、降参時の進行変更、初回言語選択、Escメニュー、音量素材10点の移動も含まれる。これらは素材導入の範囲外。次へ8枚は既に同一。CPU敗北画像に差分なし。改訂13の既知失敗6件を基準とする。

### 4. 技術設計
- Assets/Sprite/production 以下の差分追加PNGと必要なフォルダ・metaをGUID維持で導入。ui/cut_in/role 88、勝12、特殊札発動4、ui/option/popup 5、surrender 8、イラスト/タイトル絵1。追加のフォント用材質（Assets/Fonts の BlackOutline 4種と YujiSyuku NoOutline）もmetaごと導入。既存SDFは維持。
- UIImagesに1p～11p、1c～11c（不見、一双、二双、三珠、四珠、光、筋、七光、七筋、天守、天守閣の順）、勝・負・分、special、option_panel、surrender_button と同_hover を追加。元の option_panel 末尾の改行は除去。UIに special_call_player、special_call_cpu、札名13件を追加。両Shared Dataと4言語テーブル、言語別Addressablesグループは対象の追加行だけを統合。既存ID・翻訳は維持し重複を検査。
- ShowdownCutInPopup.View.cs と Sequence.cs の役、勝敗、特殊札発動画像と発動者・札名の翻訳処理を移植。既存LocalizeSprite.Presentで言語変更と再表示に対応。未登録時には従来の日本語を使う。役の点数順や勝敗判定は変更しない。

### 5. 部品一覧と Prefab 設計
Assets/Prefabs/UI/Game/Showdown.prefab → Stage → PlayerRole・CpuRole・両ResultStamp・SpecialActivation（既存Image、実行時に翻訳を適用）、Stage → SpecialCallBackdrop → SpecialCall（TMPにLocalizeTmpFontを追加）。Assets/Prefabs/UI/Menu/Title.prefab → Title（Image）と既存 TitleButton → Text (TMP) の LocalizeTmpFont を使用。新規画面・入力・イベント配線なし。

### 6. Inspector 設定と既存値の保護
Unity Editor で次の差分のみ適用。Scene、既存Override、ボタンイベント、次へ、BG確認・結果、CPU敗北画面は維持。

| 対象 | 現在 → 更新後 | 理由 |
| --- | --- | --- |
| Title の Image 4594224510317893646 | title&cpu_lose/タイトル.png → イラスト/タイトル絵.png | yugo の latest のSprite指定を共通Prefabで反映。現latestに同項目のOverrideなし |
| Title内 LocalizeTmpFont.materials | 未設定 → Lora、LXGWWenKaiTC、SongMyung の順に BlackOutline | yugoと同じ字幕の縁取り |
| SpecialCall TMP | 色(1,0.9,0.35,1)→黒不透明、サイズと基準36→64、最大64→96 | 発動名の可読性 |
| SpecialCall LocalizeTmpFont | なし→フォントテーブル22ffdfcbc7297ad4a8cb9f0589d6e43a、キー415722262528、materials は YujiSyuku NoOutline 1件 | 発動名の多言語表示 |

### 7. 実装計画
承認後に素材・テーブル、表示処理・Prefab、DecemberRevisionTests等の順に更新。ブランチ全体はマージしない。設計・実装・検証の区切りで追跡先へpush。

### 8. 検証計画・受け入れ条件
118枚のGUID、テーブル別の参照と重複、Prefabの保存値・参照、Missing Script、Scene差分を確認。Unityで4言語×両陣営×11役の画像、勝敗・引分・特殊札、タイトルの表示と文字欠けを1280×720と1920×1080で確認。両モードの再表示、次へ、BG翻訳の回帰、全体試験、Consoleを確認。

### 9. リスク・未決事項とレビュー
新規Esc・初回言語選択画面に使う14枚は素材のみ。現行のBG用降参動作は継続。既存保存値の追加調整が必要なら改訂する。復元は今回の差分だけを戻す。データ移行なし。

### 10. 実装結果
2026-12-31 JST。0d68288 でPNG 118枚、材質5点とmeta、UIImages 29キー、UI 15キー、4言語テーブル・Addressablesを統合。yugoで配信用の登録が欠けていた special_kr と special_zh-Han は各言語グループに補った。画像116参照はそれぞれ1回だけ登録され、既存翻訳値は不変。残る2枚はTitle直接参照と未使用のLanguage。fef6d43 でUnity EditorによるTitle・Showdownの更新、ShowdownCutInPopup.View / Sequence の翻訳処理とDecemberRevisionTestsを反映。Scene・既存SDF・ProjectSettings・Packagesに変更なし。

- Logs/r14qa.xml の6件成功。両SceneのPlayModeでテスト用の役・勝敗・効果データを与え、入力待ちを進めて言語別の画像参照・描画・発動文・次へを確認した。1280×720と1920×1080で計280画面（タイトル8、両モードの特殊札発動16、効果208、勝敗・引分48）。効果表示で両陣営の全11役と13札を確認。TMPのタイトルと発動文計216件でオーバーフローなし。既存の手裏剣演出が発動文の手前を一時的に通る。言語別の降参・オプション素材も読み込み成功。
- Logs/r14full.xml は365件中359件成功。失敗は改訂13の Logs/r13final.xml と名前・メッセージが一致する画像参照5件、RectTransform Override 1件。DecemberRevisionTests 12件、BattleGroundSceneTests 5件、SpecialCardEffectPolicyTests 35件は全件成功。新規コンパイルエラーなし。検証用の一時コードと動的フォントの生成差分は除去した。
- 実機ビルド・自然決着までの手動通しプレイは未実施。Esc・初回言語選択画面の導入は対象外。CPU敗北画面は引き続き既存の仮画像。

### 11. 改訂履歴
2026-12-30　改訂14をレビュー提示。
2026-12-30　ユーザー承認。2026-12-31　改訂14の実装と検証を完了。
