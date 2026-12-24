<p align="center">
  <img src="images/logo.png" alt="Meltype" width="360">
</p>

<a name="meltype-for-linux"></a>

# Meltype for Linux

<p align="center"><b>雪解けのように、半角/全角の壁を溶かす日本語入力。</b></p>

<p align="center">
  <a href="https://github.com/meltype/Meltype/releases/latest"><img src="https://img.shields.io/github/v/release/meltype/Meltype?color=5ec4f0" alt="release"></a>
  <img src="https://img.shields.io/badge/Linux-IBus%20%2F%20fcitx5-7a96f0?logo=linux&logoColor=white" alt="IBus / fcitx5">
</p>

<p align="center">
  <a href="https://github.com/meltype/Meltype/releases/latest"><b>ダウンロード</b></a>
  &nbsp;·&nbsp;
  <a href="../README.md">トップの README</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/meltype/Meltype/issues/new/choose">不具合の報告・提案</a>
</p>

Linux 版のインストール・設定・困ったときの説明です。IBus と fcitx5 で動きます。キー操作と、どの環境でも共通の機能は [USAGE.md](USAGE.md) にあります。GUI の無いコンソールで使う端末版は [TTY.md](TTY.md) にあります。

<a name="動く環境"></a>

## 動く環境

- Linux (x86_64 / ARM64)、glibc 2.34 以降、ICU。IBus は Python 3.9 以降と PyGObject も使います (パッケージから入れると依存関係も入ります)
- 入力の仕組みが IBus (GNOME、Ubuntu の標準) か fcitx5 (KDE など) のもの

fcitx5 のアドオンは、Arch Linux のパッケージはリリースした時点の Arch Linux の fcitx5 で作っています。版が大きく違う fcitx5 では動かないことがあります。

GUI の無いコンソールでは、端末版 `meltype-tty` を使います。[TTY.md](TTY.md) を見てください。

<a name="インストール"></a>

## インストール

Arch Linux は AUR (`meltype-chimera-git`) から入れます。ほかのディストリビューションは zip を展開して使います (下の「ほかのディストリビューション」)。

以前の版の zip にあった `install.sh` / `uninstall.sh`（後の `*-legacy.sh`）は廃止しました。今後の zip にはインストール・アンインストール用スクリプトを同梱しません。

<a name="arch-linux"></a>

### Arch Linux

AUR の `meltype-chimera-git` パッケージから入れます。AUR ヘルパーを使う場合:

```bash
yay -S meltype-chimera-git
```

ヘルパーが無い場合は、AUR のリポジトリを clone して `makepkg` でビルド・インストールします:

```bash
git clone https://aur.archlinux.org/meltype-chimera-git.git
cd meltype-chimera-git
makepkg -si
```

ソースから Mozc・本体・fcitx5 アドオンをビルドするため、初回は時間とネットワーク (Mozc の取得と Bazel の依存) が要ります。

IBus と fcitx5、Zenzai (llama.cpp) は optdepends です。使う入力方式 (`ibus` か `fcitx5`) と、Zenzai を使うなら `llama-cpp` を別に入れておきます。

<a name="ほかのディストリビューション"></a>

### ほかのディストリビューション

ほかのディストリビューション向けのパッケージはまだありません。パッケージを作るときは、[Releases](https://github.com/meltype/Meltype/releases/latest) の `Meltype-<version>-linux.zip` (ARM64 は `Meltype-<version>-linux-arm64.zip`) を展開したフォルダーを、同じ版のソースの [linux/stage.sh](../linux/stage.sh) でパッケージの中身として並べます。使い方は `stage.sh` の先頭にあります。zip の fcitx5 のアドオン (`fcitx5/meltype-chimera.so`) は Ubuntu 24.04 の fcitx5 向けなので、そのディストリビューションの fcitx5 に対してビルドし直したものに差し替えます。Arch Linux では AUR の `meltype-chimera-git` が、ソースからビルドして `stage.sh` で配置する例になっています。
ソースからビルドする方法は [linux/README.md](../linux/README.md) にあります。

<a name="ibus-のとき"></a>

### IBus のとき

1. いったんログアウトしてログインし直す
2. 設定 → キーボード → 入力ソース →「+ 入力ソースを追加」→ 日本語 → Meltype-Chimera を追加
3. 画面右上の入力ソースのメニュー (または <kbd>Super</kbd> + <kbd>Space</kbd>) で Meltype-Chimera を選ぶ

<a name="fcitx5-のとき"></a>

### fcitx5 のとき

1. いったんログアウトしてログインし直す (動いている fcitx5 は、起動し直すまで新しい Meltype を読み込みません)
2. fcitx5 の設定 (`fcitx5-configtool`) →「入力メソッド」で Meltype-Chimera を追加する
3. <kbd>Ctrl</kbd> + <kbd>Space</kbd> などで Meltype-Chimera に切り替える

<a name="更新"></a>

## 更新

「Meltype」の設定の「更新」→「今すぐ更新を確認」で、新しい版が出ているか確かめられます。新しい版は、入れたときの方法で入れます。

| 入れ方 | 更新の方法 |
| --- | --- |
| Arch Linux (AUR `meltype-chimera-git`) | AUR ヘルパーで入れ直す (`yay -S meltype-chimera-git`)。git clone したフォルダーなら `git pull` してから `makepkg -si` |
| zip | [Releases](https://github.com/meltype/Meltype/releases/latest) から新しい zip をダウンロードして、展開し直す |

<a name="使い方"></a>

## 使い方

<kbd>半角/全角</kbd> で英数と日本語を切り替えます。<kbd>英数</kbd>・<kbd>無変換</kbd> で英数に、<kbd>ひらがな/カタカナ</kbd>・<kbd>変換</kbd> で日本語になります。切り替えたときは、入力位置の近くに「あ」か「A」を少しの間出します。入力欄に入ったときも出すには、設定 `ModeIndicator` を `OnSwitchAndFocus` にします。

設定は、アプリの一覧の「Meltype-Chimera」か、IBus のパネル・fcitx5 のトレイのメニューの「Meltype の設定…」で変えられます。

かな漢字変換は、同梱の Mozc で行います。Zenzai (llama.cpp の llama-server と zenz-v3.2-small) で、キャレットの前の文を文脈にして変換します (既定で ON。CPU で計算します)。Zenzai は同梱しないので、使うには自分でモデル (zenz-v3.2-small) を用意して `config.json` の `"ZenzaiModelPath"` に書きます (設定の「Zenzai: モデル (GGUF) の場所」)。llama-server は `llama-cpp` のものを PATH から使います (PATH に無ければ `"ZenzaiServerPath"` に書きます)。モデルの場所が空なら Zenzai を使いません。CPU の負荷が気になるときは、設定の「Zenzai を使う」を OFF にしてください。

設定「カッコを打ったら中にカーソルを移動」が ON のとき、`「」`・`（）`・`()`・`“”`・`''` などの空の括弧・引用符を <kbd>Enter</kbd> で確定すると、改行せず括弧の中へ移ります。

ユーザー辞書・学習データも「Meltype」で扱います。Meltype を初めて起動したときは、使い方を出します (「Meltype」の最初のページの「使い方…」でまた開けます)。更新したあとに Meltype が最初に起動したときは、その版のリリースノートを一度だけ出します。あとから見るときは、「Meltype」の最初のページの「リリースノート…」から開けます。自動で出すかは、設定の「更新」→「更新後にリリースノートを表示する」か、リリースノートの画面の「今後表示しない」で変えられます。設定と学習データは `~/.local/share/Meltype-Chimera` にあります。

<a name="困ったとき"></a>

## 困ったとき

IBus でパスワード欄や PIN 欄として通知された欄は、パスワードを表示してもフォーカスが外れるまで変換しません。最初から通常の欄として通知される場合は判別できません。

不具合は、「Meltype」の最初のページの「不具合の報告・提案」から報告できます (Meltype の版と実行環境が入ります)。どのアプリで・何と打って・どうなったか (できればスクリーンショットも) を教えてください。

設定「ファイルにログを書く」を ON にしてから操作し、「Meltype」の「打鍵数・ログ」→「ログ」→「コピー」で、ログも貼り付けてもらえるとさらに助かります。入力した文字は設定「ログに入力した文字を残す」が ON のときだけ残ります。アプリ名なども含まれるので、中身を確認し、見られて困る部分を消してから送ってください。

IBus で動かないときは、端末で次を実行してから操作すると、エラーが表示されます。表示された内容を送ってください (終わるときは <kbd>Ctrl</kbd> + <kbd>C</kbd>)。

```bash
ibus restart
sleep 2
pkill -f ibus-engine-meltype-chimera || true
/opt/meltype-chimera/ibus-engine-meltype-chimera
```

「Meltype」が開かないときは、`~/.local/share/Meltype-Chimera/crash.log` の内容を送ってください。

fcitx5 では、ログアウト・ログイン後も動かなければ、fcitx5 の設定に Meltype が追加されているか、IBus と fcitx5 を同時に使っていないかを確かめてください。

入れた後に入力ソースの一覧に Meltype-Chimera が出てこないときは、いったんログアウトしてログインし直してください。

<a name="アンインストール"></a>

## アンインストール

Arch Linux は `sudo pacman -R meltype-chimera-git` (AUR ヘルパーなら `yay -R meltype-chimera-git`) で外します。zip から入れたときは、展開したフォルダーを消します。設定と学習データ `~/.local/share/Meltype-Chimera` は残るので、要らなければ消してください。
