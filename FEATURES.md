# Meltype-Chimera が上流から変えたもの

このファイルは、Meltype-Chimera が上流の meltype/Meltype から削除・追加・改変した機能とプラットフォーム、作業するときの注意点を記録する。Chimera 側の変更は、作者 `akkun11.open@gmail.com` のコミットで行っている。

Chimera 側の機能・プラットフォーム・挙動を変える PR では、このファイルを同じ PR で更新する。

## 削除したプラットフォーム

- Windows 版: TSF の IME (`native/tip/impl`)、`src/Meltype.Windows`・`Meltype.Windows.Tests`・`Meltype.Windows.DevTools`、インストーラーの `src/Meltype.Setup`・`Meltype.Setup.Core`、設定アプリのインストール・アンインストール・更新の画面 (`SetupWindow`・`RunningWindow`・`WindowsCards`)、Windows の CI ジョブとテスト。Core の Windows 専用コード (`WindowsAppProcesses`・`WindowsStartup`・`WindowsMozcServer`・`WindowsProcessJob`・`WindowsMediaSession`、Mozc の `CallPipe`・`mozc_server.exe`) と、Core・Settings の Windows の分岐。`native/tip/meltype.ico` だけは設定アプリの `ApplicationIcon` として残す。
- macOS 版: `mac/` のビルド・インストールのスクリプト・テスト・IME の本体・`Casks/` の Homebrew Cask。
- NixOS・home-manager のパッケージ (`nix/`)。
- 配布: Flatpak・rpm・deb (apt) のビルドスクリプトとリポジトリー、CI のパッケージ・公開ジョブ、リポジトリー内の pacman パッケージ (`linux/pacman/`・`linux/build-pacman*.sh`)・リポジトリーの配布用スクリプト (`linux/repository-channel.sh`・`linux/published-version.sh`)。Arch Linux は AUR の `meltype-chimera-git` に一本化し、PKGBUILD は AUR 側のリポジトリーにある。
- Web サイト・Worker・ダッシュボード: `web/` のすべて (サイトの配信、報告・トリアージ・タイピングの仕組み、その画像と生成スクリプト)。
- 上流の運営の仕組み: 貢献者ライセンス契約 (`CLA.md`・`cla.yml`・`bots/github/cla*`)、スポンサー・ポリシーのワークフローとボット、`FUNDING.yml`、Issue テンプレート (`.github/ISSUE_TEMPLATE/`)、`SECURITY.md` (Create new issue が塞がるため)、`CLAUDE.md`。上流のコミュニティ・運営の記述 (`README.md`・`CODE_OF_CONDUCT.md`・`docs/dev/DEVELOPMENT.md`)。
- CI: codeql・dependency-review (`vulnerability.yml`)。依存関係は上流のマージで同期する。Windows・macOS のランナーのジョブ。
- Windows 版の配布物の仕組み (`packaging/` のインストーラー・署名・マニフェスト生成)、Windows のコード署名と SignPath の手順 (`docs/SIGNPATH-SETUP.md`)、Windows 版の設計文書 (`docs/dev/TSF_DESIGN.md`)。
- llama.cpp (Zenzai 用のフォーク版) と zenz のモデル (zenz-v3.2-small) の同梱・配布。`native/zenzai/` (ビルドスクリプトとモデルの版)・CI の `linux-zenzai`・bot がリリースの zip から `zenzai/` を取り出す処理も消した。Zenzai は設定で場所を書いたときだけ使う: llama-server の場所 (`ZenzaiServerPath`) が空なら PATH の `llama-server` (見つからなければ Zenzai を使わない)、モデルの場所 (`ZenzaiModelPath`) が空なら Zenzai を使わない。`MELTYPE_ZENZAI_*` は開発の道具 (DevTools) が使う。
- 旧名 (AutoIME・Meltype) からのデータ移行と、旧名 `ibus-engine-meltype` の検出キー (Meltype-Chimera は独立インストール)。

## 追加した機能

- Meltype-Chimera として別の名前: パッケージ名 (`meltype-chimera`・AUR `meltype-chimera-git`)、IBus エンジン `ibus-engine-meltype-chimera`、fcitx5 アドオン `meltype-chimera`、設定アプリ `meltype-chimera-settings`、デスクトップ entry の表示名、Core のデータフォルダー (`Meltype-Chimera`)。上流の Meltype と同時にインストールして共存できる。
- fcitx5: 上流の Meltype アドオンと同じ fcitx5 に両方読まれても落ちないようにした (#48)。InputContext のプロパティを `meltypeChimeraState` に、アドオンの C++ シンボルを hidden に。
- fcitx5: IM の activate・deactivate で実際の開閉 (`imeOpen`) を本体に送る。`deactivate` では `InputContextSwitchInputMethod` だけを同じ入力欄での IM 切替・トリガー閉じとして `imeOpen:false` を送り、ほかのウィンドウへのフォーカス移動 (`InputContextFocusOut`・`InputMethodDeactivated`) では送らない。全 IC が `instance="fcitx5"` の共有セッションを使うため、フォーカス喪失で `imeOpen:false` を送ると日本語/英数が反転し、Alacritty に戻ったとき off になる (#31)。
- fcitx5: IM のアイコンを hicolor アイコンテーマ (`meltype-chimera`) 経由で表示する。
- Zenzai: llama.cpp の special token ID を `--override-kv` で上書きし、GGUF を変更せずに上流の llama.cpp を使う。
- Core: フォーカスが入った・外れた出来事 (`ImeEvent.WithCaret` の `FocusEntered`・`FocusLeft`) に付く `imeOpen` で、入力モードを日本語/英数に反転させない。同じ入力欄で明示的に IM を開閉した、フォーカス遷移を伴わない `imeOpen` だけを同期する (#1/#31)。
- fcitx5: トレイ (StatusNotifierItem) のアイコンを言語モードで変える (日本語はピンクの「あ」、英数は青の「A」)。ラベルを出さないバー (swaybar など) でもモードが分かる。アイコンは `linux/make-icons.py` がロゴと同じ配色と同梱フォント (Zen Maru Gothic Bold) の字形から作り、hicolor に `meltype-chimera-kana`・`meltype-chimera-latin` で置く。
- 設定の「打鍵数・ログ」のキーボード図を JIS 固定から、US 104 配列でも表示する。「打鍵数・ログ」設定の「キーボード図の配列」プルダウン (JIS/US) でユーザーが選び、`KeyCountPage` がその値で JIS/US の `Rows` を切り替える。物理キーボードの配列は OS/xkb に任せて Meltype は自動検出せず、打鍵数の集計 (keycount.json) にも配列は保存しない。

## 改変した機能 (上流との挙動の違い)

- Space: 英字・数字と判定した入力 (と英語の空白の後ろ) の Space は、確定せずに変換コンテキスト (打った文字) を保ったまま半角の空白を足す (#51)。確定は Enter、変換は 変換キー / Shift+Space。空白で区切ったかたまりごとに、キャレットより前の文脈を使って区切る。数字だけの入力も同じ扱い (漢数字や ① の候補は 変換キー / Shift+Space で出す)。
- 変換ウィンドウ・予測変換ウィンドウの固定の操作ガイドを出さない。予測変換ウィンドウの「Tab 予測の候補を選ぶ」と、入力中の「Tab → ... (英字に)」の提案も出さない。出すのは入力内容・変換候補・候補の注記と意味・文脈の案内 (Zenzai・敬語 ON) だけ。
- fcitx5 の変換中の表示: 選んでいる文節は下線を外して強調し、他の文節に下線を引く。preedit の cursor を選んでいる文節の頭に置く (Wayland の text-input-v2 (KWin) でそこが選択範囲としてアプリに渡る。fcitx5-mozc・Hazkey と同じ表示)。
- 変換中に ←/→ で文節を選ぶとき、端で止まらず反対側の文節に移動する (Mozc と同じ)。preedit (変換前) の矢印の入口挙動は上流のまま変えない。
- ローマ字の n を 1 回しか打たなくても、後ろが母音のとき (な・に・ぬ・ね・の・にゃ・にゅ・によ) は、n を「ん」と読む別の読みも比べる (#24)。別の読みは辞書の語の頭に当たるものだけ残し、本来の読みが語になるときは本来の読みを先にして、別の読みは変換の候補に残す (`konya` は 今夜、`shinya` は 深夜、`zenin` は 是認 と 全員)。n で語が終わって母音から次の語が始まる読み (`dengenotose` の でんげん|おとせ = 電源落とせ) も同じ仕組みで、語の後ろに ん を足して別の語にする読み (い|ん・きょうは|ん) は作らない。

## その他注意点

- 上流 Meltype・旧 AutoIME からの移行をしない。パッケージ・エンジン・データフォルダーの名前を上流と分けているので、上流と共存できる。
- 上流のマージで削除したプラットフォーム・機能を復活させない (Windows・macOS・Nix・Web・CLA など)。上流のマージで復活したら再度削除する。マージの決まりは AGENTS.md「アップストリームの追従」。
- 依存関係の更新は上流のマージで同期する。このリポジトリーの Dependency graph が無効で dependency-review が動かないので、`vulnerability.yml` を置かない。
- fcitx5 アドオン・設定アプリの名前を変えるときは、`linux/fcitx5/meltype.cpp` の `MeltypeConfig`・`meltypeDir()`、`linux/fcitx5/meltype-chimera*.conf`、`linux/ibus-engine-meltype-chimera`、`linux/meltype-chimera.xml`、`linux/ibus-setup-meltype-chimera.desktop` を揃える。
- Mozc は同梱する (パッチを当てた `mozc_server` と、Meltype の語を足した `mozc.data`)。llama.cpp と zenz のモデルは同梱しない。Zenzai はモデルの場所 (`ZenzaiModelPath`) を設定したときだけ使う (llama-server の場所が空なら PATH の `llama-server`。上流の v9 の移行はそのまま: 古い設定で OFF のままなら ON にしない)。
- まだ上流のまま残っているもの:
  - IBus component (`linux/meltype-chimera.xml`) のホームページと、Core の報告・更新の URL (`ProjectInfo`) が上流の `meltype/Meltype` のまま。
  - Core に Windows 版の設定・コードの残りがある: `Settings` の Windows IME (TSF) のモード、`AppState` の Meltype IME の検出、`InstallSource` の更新確認の入れ方 (Windows・apt・dnf・Flatpak・Nix・Homebrew)、`NowPlaying` (「なう」の候補) の Windows の実装を消したので常に null。
  - ドキュメントの Releases と Issue のリンク (`README.md`・`docs/LINUX.md`・`docs/TTY.md`・`docs/ANDROID.md`・`CONTRIBUTING.md`) が上流の `meltype/Meltype` のまま。
