# テキスト入力の開始と終了

アプリがテキスト入力を始めた・終えたことを Meltype がどの事実で知り、入力モードをどうするか。
目標は、テキスト入力が始まったら利用者が切り替えなくても日本語で打て、終わったらキーをそのままアプリに通すこと。
対象は、ゲームのチャット欄・vim の挿入モードのように、同じ入力欄 (ウィンドウ) の中でキーが操作になったり文字になったりする場面。
利用者の説明は [USAGE.md](../USAGE.md)。

## 場面ごとの今の動き

| 場面 | OS・フロントエンド | 開始を知る事実 | 今の動き |
| --- | --- | --- | --- |
| ゲーム | Linux・IBus・fcitx5 | IBus の `focus_in`・fcitx5 の有効化 (下の「Linux」の L1〜L3)。ゲームとは分からない。Wine で動く Windows のゲームは届かない (L7) | ゲームと判定しないので、前のモードのまま |
| ターミナルの vim | すべて | なし | ターミナルなのでコードの行 ([CODE_INPUT.md](CODE_INPUT.md))。英数で通し、利用者が日本語に切り替える。アプリに通した Esc で英数に戻す |
| 入力欄にフォーカスが入った | すべて | 入力欄に入ったこと | 前のモードのまま |

## 入力欄の開閉が Meltype に届く経路

OS ごとに 2 つの表に分ける。経路の表は、アプリが呼ぶ API が何を中継して Meltype にどの形で届くか。クライアントの表は、アプリ・フレームワークがどの経路を使うか。
クライアントの表の根拠は、断りがなければソースを読んで確かめたもの。「実測」は実機で計測したもの。「未確認」は文書・ソースで分からず、実機で計測していないもの。

### Linux

| 経路 | アプリが呼ぶ API | 中継 | Meltype に届く形 | Meltype の対応 |
| --- | --- | --- | --- | --- |
| L1 text-input-v3 | Wayland の `zwp_text_input_v3` の `enable`・`disable`・`set_content_type` | compositor。GNOME Shell は IBus のクライアントになる (fcitx5 には `ibusfrontend` 経由)。sway は text-input-v3 の `enable`・`disable` を input-method-v2 の `activate`・`deactivate` として送る (`sway/input/text_input.c`)。実測 (2026-12-08、sway 1.11・fcitx5 5.1.23、winit 0.30.13 の `set_ime_allowed`): `enable` から 1 ms 以内に input-method-v2 の `activate`・`content_type`・`done` が届き、fcitx5 はキーボードを grab して `activateInputMethod` する。`disable` では `deactivate`・`done` が届き、fcitx5 は grab を release して `deactivateInputMethod` (`event_type=4100`) する。KWin は text-input-v2・v3 のどちらかが有効なら input-method-v1 の `activate`、無効なら `deactivate` を送り、content type も送る (`src/inputmethod.cpp`)。実測 (2026-12-08、KWin 6.8.3・IBus 1.5.34 の `ibus-ui-gtk3 --enable-wayland-im`、winit 0.30.13 の `set_ime_allowed`): `enable` のたびに IBus に新しい入力コンテキスト (クライアント名 `wayland`) が作られて `FocusIn`・`ContentType` が届き、`disable` で `FocusOut`・`Destroy` が届く。fcitx5 の waylandim は、input-method-v1・v2 の `deactivate` で入力コンテキストを focus out し、purpose が password なら `CapabilityFlag::Password` を立てる (`waylandimserver.cpp`・`waylandimserverv2.cpp`) | IBus: `focus_in`・`focus_out`・`set_content_type`。fcitx5: `activate`・`deactivate` (下の実測) | IBus: `focus_in` を入力欄に入ったこと、`focus_out` を離れたこととして送る。content purpose の terminal・password・pin を読む。fcitx5: `activate` を入力欄に入ったこと、`deactivate` を離れたこととして送る |
| L2 XIM | `XSetICFocus`・`XUnsetICFocus` | XIM サーバー (`ibus-x11`・fcitx5 の xim frontend) | IC のフォーカス。入力欄かどうかを表す属性はない (fcitx5 `src/frontend/xim/xim.cpp`) | L1 と同じ |
| L3 IM モジュール | GTK の `GtkIMContext`・Qt の IM のフォーカス | IBus・fcitx5 の D-Bus | L1 と同じ | L1 と同じ |
| L4 キーを IM に渡さない | | | 何も届かない | |
| L5 外のプロセスが入力メソッドを切り替える | fcitx5 の D-Bus `org.fcitx.Fcitx.Controller1` の `Activate`・`Deactivate` (`fcitx5-remote -o`・`-c`)、`ibus engine <name>` | fcitx5・IBus | 入力メソッドの切り替え (Meltype ↔ `keyboard-us` など) | Meltype のモードは前のまま (下の実測) |
| L6 AT-SPI のフォーカス | ツールキットが AT-SPI の `object:state-changed:focused`・`ATSPI_STATE_EDITABLE`・role (`ENTRY`・`TEXT`・`PASSWORD_TEXT`・`TERMINAL`) を出す | AT-SPI (D-Bus)。GTK3・GTK4 は既定で出す (`NO_AT_BRIDGE=1`・`GTK_A11Y=none` で止まる)。Qt は `QT_LINUX_ACCESSIBILITY_ALWAYS_ON` かスクリーンリーダーなどで有効なときだけ。Chromium・Firefox は `GNOME_ACCESSIBILITY` などの環境変数・`org.a11y.Status` の `IsEnabled`・gsettings `toolkit-accessibility` で有効なときだけ (`atk_util_auralinux.cc`・`accessible/atk/Platform.cpp`)。実測 (2026-12-08、GNOME Shell 50・Brave 157 (Chromium) を Wayland で起動、支援技術なし): 既定ではアプリが AT-SPI に登録されない。`ACCESSIBILITY_ENABLED=1` だけではアプリとウィンドウは出るが、ページの要素は出ず、フォーカスのイベントも来ない。`--force-renderer-accessibility` だけでも登録されない。両方を付けるとページの要素が出て、フォーカスが移るたびに `object:state-changed:focused` が来る (テキストの欄は `entry`、パスワードの欄は `password text`、contenteditable は `section`。どれも `EDITABLE`。ボタンは `button`) | 届かない (IBus・fcitx5 は AT-SPI を読まない。GNOME Shell の `focusCaretTracker.js` は拡大鏡にだけ使う) | 使わない |
| L7 Wine の IMM | Windows のアプリが `ImmAssociateContext(hwnd, NULL)`・`ImmSetOpenStatus` を呼ぶ | Wine の `winex11.drv`・`winewayland.drv` | `ImmAssociateContext(hwnd, NULL)` は X11・Wayland に何も送らない。`XSetICFocus`・`XUnsetICFocus` は X11 の FocusIn・FocusOut のときだけ (`xim.c` の `xim_set_focus`)。`ImmSetOpenStatus` は winex11 で XIC の `XNPreeditState` (閉では `XmbResetIC` も)。ibus-x11 は `XNPreeditState` を読まず (`client/x11/main.c`)、fcitx5 の xim frontend にも処理が見つからない。winewayland は `NotifyIMEStatus` を実装しない。実測 (2026-12-08、GNOME Shell 50・IBus。2 つを 4 秒ごとに呼ぶテストアプリで、IBus の `InputContext` への呼び出しを `dbus-monitor` で記録した): Wine 11.21 (Staging) の winex11 と Proton Experimental (11.0-20261123b) では、外す・結び付けるのどちらでも何も届かない。開は ibus-x11 から `SetCursorLocation`、閉は `SetCursorLocation`・`Reset` として届き、`FocusIn`・`FocusOut` はウィンドウを開いたときと閉じたときだけ。Wine の winewayland (`DISPLAY` なし) では、どちらでも何も届かない。Proton で `PROTON_ENABLE_WAYLAND=1` にしても、ibus-x11 の入力コンテキストが作られ、届くものは winex11 と同じだった。XIM を使うには、Wine を起動する環境に `XMODIFIERS=@im=ibus` が要る | |

text-input-v3 の `enable` はフォーカスのある入力欄が変わるたび、`disable` は入力フォーカスがなくなったときに送る。content purpose に「日本語を入力する」を表す値はない (normal・alpha・digits・password・pin・terminal など。`text-input-unstable-v3.xml`)。

| クライアント | X11 | Wayland | 根拠 |
| --- | --- | --- | --- |
| SDL3 (`SDL_StopTextInput`) | L4 | L1 | `SDL_x11events.c`: 止めている間はキーを XIM に渡さず、XIM のフォーカスは変えない。`SDL_waylandkeyboard.c` |
| Minecraft 26.4-pre-2 (SDL3) | | L1 | 実測 (下の「実測」の「Linux」) |
| Godot (`window_set_ime_active`) | L2 | L1 | `display_server_x11.cpp`・`wayland_thread.cpp` |
| winit (`set_ime_allowed`) | XIC を別の input style で作り直す。実測 (2026-12-08、winit 0.30.13、GNOME Shell 50・IBus): `set_ime_allowed` を呼んだ直後には何も届かない。1.3〜1.6 秒後に、それまでの呼び出しの分の入力コンテキストの `Destroy`・`CreateInputContext`・`SetCapabilities` がまとめて届き、新しい入力コンテキストには `FocusIn` が来ない | L1。実測: `true` で GNOME Shell の入力コンテキストに `SetCapabilities`・`FocusIn` (1 ms 以内)、`false` で `Reset`・`FocusOut` | `winit-x11/src/ime/context.rs`・`winit-wayland/src/seat/text_input/mod.rs` |
| LWJGL 版 GLFW (`GLFW_IME`) | L2 (over-the-spot では何もしない) | なし | `x11_window.c`・`wl_window.c` |
| 本家 GLFW | L2 をウィンドウのフォーカスでだけ | なし (text-input-v3 を実装していない。IME の API の PR glfw/glfw#2130 は 2022 年から open) | |
| foot (1.6.0〜) | | L1 (端末の中のアプリが出す 737769。下の「端末」) | `ime.c` |
| kitty | | L1 をウィンドウのフォーカスでだけ | `glfw/wl_text_input.c` |
| Ghostty (GTK) | L3 をウィジェットのフォーカスでだけ。purpose は `terminal` で固定 | L3 と同じ | `surface.zig` の `updateFocus`・`surface.blp` (`3e18912`) |
| fcitx.vim・fcitx5.nvim・fcitx.nvim | L5 (fcitx5) | L5 (fcitx5) | fcitx.vim は ON・OFF をバッファごとに覚える |
| im-select.nvim (Linux) | L5 | L5 | |
| VSCodeVim `vim.autoSwitchInputMethod` | 利用者が設定した外部コマンド (L5 など) | 同じ | 挿入モードを出るときに今の IM を記録して既定の IM にし、入るときに戻す。どの OS でも同じ |
| Helix | L5 を `[keys]` の `:sh` から | L5・L1 (foot) を `[keys]` の `:sh` から | 下の「Helix」 |
| Chromium | L3 (`TEXT_INPUT_TYPE_NONE` で `gtk_im_context_focus_out`。パスワードの欄は focus in するが、キーは `GtkIMContextSimple` に回し IM に渡さない) | L1 (`NONE` で `disable`。パスワードの欄は purpose password、一度パスワードだった欄は hint `HIDDEN_TEXT`・`SENSITIVE_DATA` も) | `ui/gtk/input_method_context_impl_gtk.cc`・`ui/ozone/platform/wayland/host/wayland_input_method_context.cc`・`zwp_text_input_v3.cc` |
| Firefox | L3 (編集できない要素へ移ると `gtk_im_context_focus_out`。パスワードの欄は purpose password で IM に渡す。`intl.ime.use_simple_context_on_password_field` の既定は false) | L3 と同じ | `widget/gtk/IMContextWrapper.cpp` |
| Wine (winex11) | L7。XIM のフォーカスはウィンドウのフォーカスでだけ変わり、キーはいつも XIM に渡す (`event.c` の `XFilterEvent`) | | |
| Wine (winewayland) | | L7。キーボードフォーカスを得ると `enable`、失うと `disable`。content type は normal で固定 (`wayland_text_input.c`) | |
| Unity 2019.4 | L4 (テキストの欄でも) | 接続しない (X11 だけ) | `Input.imeCompositionMode` の既定 (Auto) は「テキストの欄を選んだときだけ IME の入力を有効にする」。Linux のプレイヤーの実装は非公開。プレイヤー (`UnityPlayer.so`) は SDL2 の X11 を同梱し、Wayland の関数を含まない。実測 (2026-12-08、Unity 2019.4.41f2 の Kingdoms and Castles、GNOME Shell 50・IBus、`XMODIFIERS=@im=ibus`): ゲームの名前の欄に打ったキーは英字のまま入り、打っている間、IBus にはどのクライアントからも `FocusIn`・`ProcessKeyEvent` が届かない。新しい版のプレイヤーは未確認 |
| Unreal (UE5) | 未確認 | 未確認 | Steam Deck で UE 5.7 のゲームが画面キーボードを常に出し、`SDL_ENABLE_SCREEN_KEYBOARD=0` で止めたという報告がある (Unreal Engine フォーラム) |

### 端末

端末の中のアプリ (vim・Helix) は OS の API を呼べないので、端末のアプリ (foot・Ghostty など) が上の OS の経路に中継する。Meltype の TUI 版 (`tui/meltype-tty`) はこの文書の対象外。

| 経路 | アプリが出すもの | 端末が OS に送るもの |
| --- | --- | --- |
| T1 737769 | 独自の DECSET `CSI ? 737769 h`・`l` | foot: text-input-v3 の `enable` (purpose は terminal)・`disable` (L1)。DECRQM・XTSAVE・XTRESTORE にも対応する (`doc/foot-ctlseqs.7.scd`・`csi.c`)。CHANGELOG に用途として vim の挿入モードの出入りが書かれている。ほかの端末で実装したものは見つからなかった |
| T2 カーソルの形 | DECSCUSR | 送る端末は見つからなかった |

| 端末を挟むもの | T1 | 根拠 |
| --- | --- | --- |
| tmux | 知らない private mode を捨てる。`set -g allow-passthrough on` にして `\ePtmux;\e\e[?737769h\e\\` と包めば届く (tmux 3.8 で実測、2026-12-04)。ペインやウィンドウを切り替えても出し直さない (推測) | `input.c` の `input_csi_dispatch_sm_private` |

| クライアント | 経路 | 根拠 |
| --- | --- | --- |
| Neovim | T2 (既定の `guicursor` で、挿入は `ver25`、ノーマル・ビジュアル・コマンドラインは `block`) | |
| Vim | T2 (`t_SI`・`t_EI` を設定したときだけ) | |
| Helix | T1 (`[keys]` の `:sh printf '\033[?737769h' > /dev/tty`。Helix 25.07.1 で実測、2026-12-04)。T2 (`[editor.cursor-shape]` を設定したときだけ。既定はモードによらず `block`) | |

T2 は、`block` ではノーマルとコマンドライン (`/` の検索など、日本語を打つ場面) を区別できない。Esc から `ttimeoutlen` だけ遅れて届く (defaults.vim の Vim で 126 ms。wchoco/herdr-plugins#43・#48 の計測)。

## 実測

### Linux

fcitx5 では、ほかのウィンドウへのフォーカス移動で IM が deactivate するときに、`InputContextFocusOut` (0x4) ではなく `InputMethodDeactivatedEvent` (0xC) が届き、その時点で IC が `hasFocus()==true` のままの場合もある。fcitx5-mozc の `MozcState::FocusOut` が `InputContextSwitchInputMethod` (0xA) を SUBMIT、それ以外を REVERT と扱うのと同じく、Meltype の fcitx5 アドオンは `deactivate` で `event.type() == InputContextSwitchInputMethod` だけを同じ入力欄での明示的な IM 開閉とし、それ以外 (`InputContextFocusOut`・`InputMethodDeactivated`) をフォーカス移動として扱う。フォーカス移動では `imeOpen:false` を送らない。どの IC も `instance="fcitx5"` の共有セッションを使うため、フォーカス喪失の deactivate で `imeOpen:false` を送ると本体の日本語/英数が反転し、Alacritty に戻ったとき IME が off のままになる (#31)。同じ入力欄で IM を切り替えた・トリガーで閉じた (`InputContextSwitchInputMethod`) 場合は `imeOpen:false` を送って開閉を同期する。本体側でも、フォーカスが入った・外れた出来事 (`ImeEvent.WithCaret` の `FocusEntered`・`FocusLeft`) に付く `imeOpen` は `SessionCore.ApplyFacts` が同期しない。

Minecraft 26.4-pre-2 (SDL3 の Wayland) を GNOME Shell 50.6・IBus 1.5.34 で実測した (2026-12)。IBus のエンジンが受け取ったもの:

| 操作 | エンジンが受け取ったもの |
| --- | --- |
| ゲーム中 (メニュー・移動) | 何も届かない。キーもエンジンを通らない |
| T でチャット欄を開く | `focus_out` → `focus_in`・`set_capabilities(9)`・`set_content_type(0, 69)`。以降のキーが届き、Meltype で日本語を打てる |
| 送信・Esc で閉じる | `reset`・`set_content_type(0, 0)`・`focus_out` → `focus_in`・`set_capabilities(41)` |

閉じたときも `focus_in` が来るので、`focus_out` だけでは閉じたと分からない。閉じた後の入力コンテキスト (capabilities 41 = SURROUNDING_TEXT あり) が何のものかは未確認。`focus_in_id` は呼ばれず、クライアント名は分からない。

同じ環境で、IBus の代わりに fcitx5 5.1.23 を `ibusfrontend` 経由で GNOME Shell につないで実測した。ゲーム中はキーが fcitx5 に届かない。チャット欄を開くと `activateInputMethod` で Meltype が有効になり、キーを Meltype が処理する。送信・Esc で閉じると `deactivateInputMethod event_type=4100` が来て、IBus と違い、続く有効化は来ない。チャット欄の入力コンテキストのプログラム名は `gnome-shell` で、ゲームとは分からない。

L5 は、fcitx5 5.1.23 の dbusfrontend で入力コンテキストを作って実測した (2026-12-04)。`Controller1.Activate` は、直近にフォーカスがあった入力コンテキスト (端末の vim なら端末の入力コンテキスト) を有効にする (`Instance::activate`)。

| 操作 | 結果 |
| --- | --- |
| `Activate` | 入力メソッドが Meltype になり、`ka` が「か」になる |
| 無変換で英数にしてから `Deactivate` → `Activate` | Meltype に戻り、英数のまま (`ka` はアプリに通る) |
| 英数のまま `FocusOut` → `FocusIn`・`Reset`・Meltype のときの `Activate` | 英数のまま |

fcitx.vim を使えば、ノーマルモードでは `keyboard-us` がキーを通し、挿入モードでは Meltype が前のモードで受け持つ。
<kbd>半角/全角</kbd> (`Zenkaku_Hankaku`) は fcitx5 の既定のトリガーキーなので、Meltype の英数・日本語の切り替えでなく fcitx5 の入力メソッドの切り替えになる。

## Helix

- 25.07 にはモードが変わったときに処理を実行する仕組みがない。Steel のプラグインシステム (helix-editor/helix#8675) は未マージで、それを使う fcitx5 のプラグイン (`helix-fcitx-focus`、Discussion #15773) はこの PR でビルドした Helix でだけ動く。
- 要望 helix-editor/helix#5086「IME control」が 2022-12 から open。メンテナー (pickfire) は、fcitx 以外 (IBus など) と共通のプロトコルがないとコメントした。
- 回避策は、`[keys.insert]` の `esc` と `[keys.normal]` の `i`・`a`・`o` などに、`:sh` で `macism`・`fcitx5-remote`・`busctl` (fcitx5-rime の D-Bus) を割り当てる方式 (#5086・Discussion #8797・#14937)。
- `:sh` の子プロセスは標準入力が tty でないが、制御端末の `/dev/tty` には書ける。

Vim の `'imactivatefunc'`・`'imstatusfunc'` は Neovim で削除された。skkeleton は Vim の中で動く SKK で、OS の IME を使わない。

## 他の IME の自動切り替え

| IME | 機能 | 出典 |
| --- | --- | --- |
| Mozc (IBus) | purpose が `PASSWORD`・`PIN` なら無効 | `src/unix/ibus/property_handler.cc` |
| fcitx5 | 状態を共有する範囲 (`ShareInputState`: しない・全体・アプリごと)、フォーカスが入ったら状態を戻す (`resetStateWhenFocusIn`)、`ActiveByDefault`。Wayland の input-method-v2 は compositor ごとに 1 つの入力コンテキストなので、wlroots・Plasma・COSMIC の app monitor でアプリを判別して、アプリごとの仮想の入力コンテキストを作る | `src/lib/fcitx/globalconfig.cpp`・`src/frontend/virtualinputcontext/`・`src/frontend/waylandim/*appmonitor.cpp` |
| ATOK | 一次ソースが見つからなかった | |
