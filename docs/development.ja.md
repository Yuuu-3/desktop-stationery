[デスク文具に戻る](../README.ja.md)

# 実行・ビルド・テスト

## 配布版を使う場合

Windows 11 と .NET Framework 4.8 の環境で動作を確認しています。配布用 ZIP は `DesktopStationery-0.1.0-beta.3-Windows.zip` です。GitHub の「Source code」は開発用です。

1. ZIP を書き込み可能なフォルダーにすべて展開します。`DesktopStationery.exe`、`QuickStart.txt`、`assets`、`locales` が同じ階層にあることを確認します。
2. `DesktopStationery.exe` を起動します。ベータ版の実行ファイルにはコード署名がありません。配布元とファイル名をご確認ください。
3. 設定にはタスクバーの通知領域にある付箋アイコンを使います。「すべての付箋を表示」で隠した紙を、「伝票差しを見る」で台座を呼び戻せます。アイコンをダブルクリックすると無地の紙を一枚追加できます。

配布ファイルを照合するには、ダウンロード先で次のコマンドを実行し、表示されるハッシュ値と同じリリースの `SHA256SUMS.txt` を比較します。

```powershell
Get-FileHash -Algorithm SHA256 .\DesktopStationery-0.1.0-beta.3-Windows.zip
```

### 更新と移行

- 自動起動を使っている場合は「Windows へのサインイン時に起動」をオフにしてから「付箋を残して終了」を選びます。保存に失敗した場合は、変更を破棄する前に保存先を確認してください。
- `%LOCALAPPDATA%\DesktopStationery\Preview` をフォルダーごと別の場所にコピーします。`notes.xml` に付箋と設定が入り、`notes.xml.bak` に前回の保存内容が残ります。これらのファイルは公開しないでください。
- 新しい ZIP は別のフォルダーに展開します。同じ保存先を使うベータ版同士では、起動時に既存の内容を読み込みます。必要に応じて自動起動を再設定します。
- 保存先の異なる旧版から移すときは、旧版を閉じ、通知領域の「旧バージョンの付箋を読み込む…」で旧版の `notes.xml` を一度だけ指定します。読み込みは追加方式です。内容や位置が異なると別の付箋として追加される場合があります。
- アプリを削除するときは自動起動をオフにし、終了してから展開先のフォルダーを削除します。付箋のデータは別の場所に残ります。

## ソースからビルドする場合

Windows のデスクトップ環境と .NET Framework 4.8、Windows PowerShell 5.1 または PowerShell 7 を使います。リポジトリのルートで以下を順番に実行します。ビルドスクリプトはローカルの .NET Framework の C# コンパイラを使います。外部パッケージの取得はありません。

```powershell
.\build.ps1
.\tests\run.ps1
.\package.ps1
```

| コマンド | 出力と役割 |
| --- | --- |
| [build.ps1](../build.ps1) | `bin\Release\DesktopStationery.exe` と紙の画像、言語ファイルを出力 |
| [tests/run.ps1](../tests/run.ps1) | テスト用に再ビルドし、`bin\Test\runs` 以下に専用データを作成。実行中に一時的なウィンドウが表示されることがあります |
| [package.ps1](../package.ps1) | 直近の Release ビルドを使って `bin\packages` に Windows 用 ZIP を作成。変更後は先に `build.ps1` を再実行 |

Visual Studio で開く場合は .NET Framework 4.8 Developer Pack を用意し、[DesktopStationery.csproj](../src/DesktopStationery.csproj) を開きます。通常版を起動すると配布版と同じ保存先を使います。自動テストには必ず専用スクリプトを使ってください。

## コードの見どころ

| 関心事 | 主なファイル |
| --- | --- |
| WPF の付箋、書式、右クリック | [PaperWindow.cs](../src/PaperWindow.cs) · [PaperMenu.cs](../src/PaperMenu.cs) |
| ウィンドウ管理、Windows Forms の通知領域アイコン | [TextureNotes.cs](../src/TextureNotes.cs) |
| 紙のテクスチャと罫線の配置 | [SkinImage.cs](../src/SkinImage.cs) · [NoteLayout.cs](../src/NoteLayout.cs) |
| 保管・取り出し、紙の配置と重なり | [Rack.cs](../src/Rack.cs) · [SpreadLayout.cs](../src/SpreadLayout.cs) · [SpreadScene.cs](../src/SpreadScene.cs) |
| 紙飛行機の折り方と軌道 | [Flight.cs](../src/Flight.cs) |
| XML と RTF の保存、復旧、旧版の読み込み | [Storage.cs](../src/Storage.cs) |
| メニューと初回サンプルの翻訳 | [Localization.cs](../src/Localization.cs) · [日本語の文言](../locales/ja.json) |

画像ファイル名は既存の保存データにある用紙 ID と対応しています。表示名を変更するときは `locales` 内の JSON を編集します。

## テストの範囲

中断、Windows 終了時の保存処理、再起動、罫線紙、回帰テストの 5 段階を順番に実行します。最後に `PASS` と表示されることを確認します。

- [保存と復旧](../tests/DayOne.cs)　一定時間の入力、進行中の保存、書き込み失敗、バックアップ復旧、旧版の読み込み、言語の切り替え。
- [罫線紙](../tests/Ruled.cs)　左右の欄、文字の幅、用紙を切り替えてからの再表示、各言語の初回表示。
- [デスクトップの操作](../tests/LegacyChecks.cs)　書式、透明ロック、削除時の紙飛行機と右クリックメニュー。
- [伝票差し](../tests/Review.cs)　架空の付箋 15 枚を使ったページ切り替え、拡大、ドラッグのキャンセル、取り出しと針穴の保持。

終了時のテストは、アプリの保存処理を呼び出し、テスト用プロセスを終了して再び開きます。Windows 自体のシャットダウンや突然の停電は実行しません。日本語入力での操作感、実際のサインイン時の動作、複数モニターでの見え方は手動確認の対象です。
