# Meltype の文書

使い方・インストールと開発の文書の入口です。文書は main の実装に合わせて更新します。公開済みの版の変更点は [リリースノート](release-notes/) を参照してください。

## 使う

| 目的・環境 | 文書 |
| --- | --- |
| デスクトップ版のキー操作・判定・変換・辞書・学習 | [共通の使い方](USAGE.md) |
| Linux: IBus / fcitx5 | [Linux](LINUX.md) |
| Linux: GUI のない端末・pty | [TTY](TTY.md) |
| Android: QWERTY ソフトウェアキーボード | [Android](ANDROID.md) |

Android はプレビュー版です。Android の APK は、デスクトップ版とは別の `android-v<版>` のプレリリースで配布します。

## 開発・配布する

| 目的 | 文書 |
| --- | --- |
| 構成・ビルド・テスト | [開発](dev/DEVELOPMENT.md) |
| コードエディター・ターミナルの入力 | [コード入力の設計](dev/CODE_INPUT.md) |
| テキスト入力の開始・終了で入力モードを変える判定 | [テキスト入力の開始と終了](dev/TEXT_ENTRY.md) |
| 画面・画像の色 | [見た目の色](dev/VISUAL_DESIGN.md) |
| Linux のビルド・パッケージ | [linux/README.md](../linux/README.md) |
| TTY 版のビルド | [tui/README.md](../tui/README.md) |
| Android の実装・ビルド | [android/README.md](../android/README.md) |
| Android の署名・公開 | [Android の署名と配布](../android/docs/SIGNING-DISTRIBUTION.md) |
| Mozc (mozc_server)・辞書 (Mozc-UT の辞書を含む) の組み込み | [native/mozc/README.md](../native/mozc/README.md) |
| 性能計測 | [src/Meltype.Core.DevTools/PERFORMANCE.md](../src/Meltype.Core.DevTools/PERFORMANCE.md) |
| ブラウザーでの実 IME テスト | [linux/ime-tests/README.md](../linux/ime-tests/README.md) |
| リリース手順 (配布物・リリースノート) | [リリース手順](dev/RELEASE.md) |
| 貢献・PR・bot の使い方 | [CONTRIBUTING.md](../CONTRIBUTING.md) |

## 文書を更新するとき

挙動の根拠は [設定の定義](../src/Meltype.Core/Config/Settings.cs)・[共通の入力プロトコル](../src/Meltype.Core/Ime/ImeProtocol.cs)・各 OS の実装です。配布物と CI は [ワークフロー](../.github/workflows/) を確認してください。

構造や処理順序の図は Mermaid、OS ごとの対応や操作の比較は表で記述します。確認方法は [開発文書](dev/DEVELOPMENT.md#変更後の確認) にあります。

過去のリリースノートと実測値は、その版・計測環境の記録として扱います。最新仕様に合わせるために、過去の記録の意味を書き換えないでください。
