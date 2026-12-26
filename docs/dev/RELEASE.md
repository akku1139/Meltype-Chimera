# リリースの手順

デスクトップ・TTY は `v<版>`、Android は `android-v<版>` と別に公開します。配布物の作り方は [release.yml](../../.github/workflows/release.yml) と [android-release.yml](../../.github/workflows/android-release.yml) が基準です。

```mermaid
flowchart TD
    desktop["v タグ / bot のリリースコマンド"] --> builds["Linux・TTY のビルド"]
    builds --> passed{"全ビルドが成功したか"}
    passed -->|成功| publish["GitHub Release に配布物を公開"]
    passed -->|失敗| stop["公開を止める"]
    android["Android: main で手動実行"] --> apk["APK のテスト・署名・検証"]
    apk --> preview["android-v タグのプレリリース"]
```

Arch Linux 向けのパッケージは、このリポジトリーではなく AUR の `meltype-chimera-git` にあります。ソースからビルドして main の最新を追従するので、版を上げる作業は要りません。

## 版を出す

1. 版を上げる
   - `src/Directory.Build.props` の `<Version>`
   - 通貨の換算に使うレートを作り直す: `node tools/make-exchange-rates.ts` (欧州中央銀行の参照レートを `dictionaries/special/exchange-rates.generated.txt` に書く。通貨換算の候補で使い、利用時にはレートを取りに行かない)
   - 上場会社の証券コードの表を作り直す: `node tools/make-stock-codes.ts` (金融庁 EDINET のコードリストから `dictionaries/special/stock-codes.generated.txt` を書く。証券コード (5253) から社名 (カバー(株)) を出す候補で使う)
   - `docs/release-notes/<版>.md` にリリースノートを書く (その版で変わった点だけを書く)。書き方と画像の作り方は下の「リリースノートの形式」。設定アプリに埋め込み、設定の「Meltype」のページで見られる。更新したあとの初めての起動では (初めて入れたときは、使い方を出すので出さない)、入力している Meltype (IBus・fcitx5) が設定アプリで見せる。GitHub のリリースの本文にも同じものを使う。タグのビルドでは、このファイルが無ければ設定アプリのビルドが止まる
   - 前の版の後にマージした PR の本文から、「先に読んでほしいこと」の下書きを集めて反映する。下書きが無くても、機能・設定・操作の削除と既定の動きの変更は差分で確かめて書く
2. コミットして main に入れ、タグを付けて push する (例: `git tag v1.7.2 && git push origin v1.7.2`。準備した版に置き換える)
3. 配布物は下の表のとおりです。タグの push で `.github/workflows/release.yml` が動き、Linux (linux.yml)・端末版 (tui.yml) の配布物を作って、全部できたらリリースに付ける。どれかが失敗したら、どの配布物も付けない
4. リリースのページの本文が `docs/release-notes/<版>.md` と同じか確かめる (bot を使うと、そのファイルを本文にした下書きまで自動で作ります。下の「bot でリリースする」)。リリースのページだけ書き直すと、アプリで見せる本文と食い違うので、直すときはファイルも直す

### リリースノートの形式

`docs/release-notes/<版>.md` は次の形で書きます (例: [1.9.0-pre.1](../release-notes/1.9.0-pre.1.md))。

```markdown
<p align="center"><img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/logo.png" alt="Meltype" width="480"></p>

<p align="center"><img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/headings/release-notes/title-<版>.svg" alt="Meltype v<版>" width="520"></p>

v1.9.0 をひとあし先に試せるプレビュー版です。**この版でいちばん伝えたいこと**。

## <img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/headings/release-notes/important.svg" alt="先に読んでほしいこと" width="480">

- **更新すると困る人がいる変更**。どうすればよいかも書く (#1234)。

## <img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/headings/release-notes/new.svg" alt="新しい機能" width="480">

### 入力・変換

- <img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/tags/linux.svg" alt="Linux:" height="24" align="top"> できるようになったこと (#1234, #1235)。

## <img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/headings/release-notes/changed.svg" alt="変わったこと" width="480">

## <img src="https://raw.githubusercontent.com/meltype/Meltype/main/docs/images/headings/release-notes/fixed.svg" alt="不具合の修正" width="480">
```

- **範囲**: プレリリースには直前の版からの変更だけを書き、2 回目からは、どの版からの変更かを冒頭に書く。
- **節**: 上の 4 つをこの順に置き、書くことの無い節は省く。「新しい機能」が多いときは `###` で分ける (入力・変換・環境ごとなど)。
- **項目**: 1 項目に 1 つの変更を、利用者から見て何が変わるかで書き、末尾に PR か Issue の番号を `(#1234)` で付ける。大事な変更だけを太字にし、節の上のほうに置く。
- **載せないもの**: 利用者から見て変わらない変更 (内部の整理・テスト・CI・開発者向けの文書など) と、前の版のあとに足して、出す前に無くしたもの。
- **環境のタグ**: 一部の環境だけの変更には、項目の頭にタグの画像を 1 つ置く。すべての環境で変わるものには付けない。`alt` は末尾に `:` を付ける。

| 画像 (`docs/images/tags/`) | `alt` |
| --- | --- |
| `linux.svg` | `Linux:` |
| `android.svg` | `Android:` |
| `tty.svg` | `端末版:` |

書いたら、リポジトリーのいちばん上のフォルダーで `python3 docs/images/make-headings.py docs/release-notes/<版>.md` を実行し、版の画像と、まだ無い見出し・タグの画像を作ります (フォントの用意はスクリプトの先頭のコメントを参照)。画像は main の URL で書くので、main に入るまで GitHub では表示されません。設定アプリでは、`<p …>` の行を捨て、見出しの画像は文字に、タグの画像は色の付いたタグにして出します。タグの種類を足すときは、色を [Meltype カラーパレット](VISUAL_DESIGN.md#meltype-カラーパレット) から選び、`make-headings.py` の `TAG_COLORS`、設定アプリの `ReleaseNotesMarkdown.OsTag` と `ReleaseNotesWindow.Tag` に足します。

### 配布物

`<版>` はリリースタグから `v` を除いた版です。

| 環境・形式 | ファイル名 | 用途 |
| --- | --- | --- |
| Linux x86_64 / ARM64 | `Meltype-<版>-linux.zip` / `Meltype-<版>-linux-arm64.zip` | ビルド済みのフォルダー (IBus・fcitx5 のエンジンと設定アプリ) |
| TTY x86_64 / ARM64 | `Meltype-<版>-tty-linux.zip` / `Meltype-<版>-tty-linux-arm64.zip` | pty で使う端末版 |

AUR の `meltype-chimera-git` は、このリポジトリーの main からソースを取ってビルドします (リリースの配布物は使いません)。

### bot でリリースする

版を上げて main に入れたあと、Issue か Pull Request のコメントの 1 行目に、管理者 (admin / maintain) が次のように書きます。

- `/release 1.2.3` … 通常の版
- `/pre-release 1.2.3-pre.1`・`/pre-release 1.2.3-rc.1` … プレリリース (リリース候補は `rc`)

bot は、main の `src/Directory.Build.props` が指定した版と合っているかを確かめ (版の上げ忘れを防ぐため、合っていなければ止めます)、`docs/release-notes/<版>.md` があるかを確かめ (無ければ止めます)、タグ `v1.2.3` とリリースの下書き (本文はそのファイル) を作って、そのタグで release.yml を始めます。ビルドが終わると、release.yml が下書きに配布物を付けて公開します。

### テスト版の配布物を作る

Actions の画面で release.yml をブランチに対して手で実行 (Run workflow) すると、Linux・TTY のテスト版の配布物を実行結果の Artifacts に置きます (リリースには付けません)。1 つの環境だけなら、linux.yml・tui.yml を手で実行します。

### Android のプレビューを出す

[Android preview release](../../.github/workflows/android-release.yml) を `main` で手動実行し、版を `0.1.0-preview.1` の形式で指定します。署名付きの `Meltype.apk` を `android-v<版>` の Pre-release に公開します。署名用の Secrets と更新時の注意点は [Android の署名・配布手順](../../android/docs/SIGNING-DISTRIBUTION.md) を参照してください。

## 同梱の .NET の更新

配布物の .NET の版は、どこにも固定していません。ビルドのたびに setup-dotnet (`11.0.x`) がその時の最新の SDK とランタイムを入れ、Linux・TTY は NativeAOT で組み込みます。
なので、.NET に新しいパッチ (セキュリティの修正など) が出たら、コードを変えずに版を上げてリリースし直せば済みます。

.NET のメジャー版を上げる (net11.0 → net12.0) ときは、`*.csproj` の `TargetFramework` と、ワークフローの `dotnet-version`、`linux/build-cli.sh` の `--channel` を手で変えます。
