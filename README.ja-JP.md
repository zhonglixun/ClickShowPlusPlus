<h1 align="center">ClickShow++ — Windows のクリックエフェクト</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++：ドラッグに合わせて青いリングが移動し、ボタンを離すと波紋が広がります"></p>

[简体中文](README.md) | [English](README.en-US.md) | **日本語** | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Windows x64 版をダウンロード](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [リリースノート](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [不具合を報告](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## ダウンロードとインストール

**迷ったらフル版のインストーラーを選んでください。** .NET が同梱されています。すでに [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) が入っている場合は、同じ機能で容量の小さい Lite 版を選べます。

| 3.4.0 · Windows x64 | インストーラー版 (.exe) | ポータブル版 (.zip) |
| --- | :---: | :---: |
| フル版 · .NET 同梱 | **[64.1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite 版 · .NET なし | [2.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **Lite 版のインストーラー**はランタイムの有無を確認します。見つからない場合は「はい」でダウンロードページを開き、ランタイムをインストールしてからもう一度実行してください。
- **ポータブル版**は ZIP を展開して `ClickShow.exe` を実行します。設定ファイルはインストーラー版と共通です：`%APPDATA%\ClickShow\setting.json`。

Windows 10（バージョン 1809 以降）と Windows 11 の x64 版に対応しています。

## 最初に試すこと

1. **好みの効果を選ぶ。** 初回は 4 ステップで、クラシックかグロー、画面の配色、波紋の大きさと速さ、追加エフェクトを選びます。設定し直すときは「全般 → 設定ファイル → セットアップガイドをもう一度」を開いてください。
2. **配色を試す。** 「外観」で 8 種類のプリセットにポインターを合わせると、5 ボタン分の波紋をプレビューできます。クリックで適用し、上部のプレビュー欄でクリック、ドラッグ、スクロールを試してみてください。
3. **設定画面を閉じる。** エフェクトはそのまま続きます。設定を開き直すときや終了するときは、通知領域の ClickShow++ アイコンを右クリックします。

> [!TIP]
> 推奨設定で始めることもできますが、一度ガイドを試してみてください。波紋の初期サイズ **150** は元の ClickShow から引き継いだ値です。まずは大きさと速さを好みに合わせ、細かい調整はあとからでもできます。

## マウス操作とエフェクト

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="マウスの 5 つのボタンに対応する色違いの波紋" width="100%"><br><strong>5 ボタンの波紋</strong><br>左・中央・右ボタンとサイドボタン X1・X2 に別々の色を指定できます。どのボタンを押したかが色でわかります。</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="ドラッグ中にポインターを追い、ボタンを離すと広がるリング" width="100%"><br><strong>長押しとドラッグ</strong><br>ウィンドウを素早くドラッグしてもリングがポインターに追従し、ボタンを離した位置から広がります。移動の慣性をオフにしたり、文字の選択中にリングを隠したりできます。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="スクロール方向に応じてポインターの上下に現れる方向表示" width="100%"><br><strong>スクロールの方向</strong><br>「軽い押し出し」と「二重の弧」の 2 種類。上向きと下向きで開始位置を別々に調整でき、移動距離は共通です。</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="ポインターに合わせて移動する色付きマーカー" width="100%"><br><strong>カーソルの強調表示</strong><br>塗りつぶしの円か輪郭だけのリングを選び、背景に合わせて色や大きさ、光り方を調整できます。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="銀白色の光がポインターに集まり、しばらく追いかけてから外へ広がる様子" width="100%"><br><strong>ポインターライト（初期設定ではオフ）</strong><br>「シーン」でオンにして左 Ctrl を 2 回押すと、銀白色の光の輪がポインターに集まり、動きに合わせてついてきます。6 秒間静止するかクリックすると、輪が広がって消えます。</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="追いつく光 · 収束と開花 · 弾むレンズ" width="100%"><br><strong>ダブルクリックの波紋（初期設定ではオフ）</strong><br>「外観 → クリック波紋」で 2 回目のクリックの効果を選べます。左から「追いつく光」「収束と開花」「弾むレンズ」です。</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="素早く動かしたポインターが光の軌跡に溶け込み、止まると元のカーソルに戻る" width="100%"><br><strong>高速移動時の軌跡（初期設定ではオフ）</strong><br>素早く動かすと光の軌跡が残ります。「カーソルの変形」をオンにすると、カーソルが軌跡に溶け込み、止めると元の形に戻ります。</td>
</tr>
</table>

> GIF と同じクリックのリズムを試すには、「グロー」で波紋のサイズを **150**、時間を **550 ミリ秒**、広がり方を「減速（ナチュラル）」に設定します。
>
> GIF はスクリプトで指定したマウス操作を ClickShow++ で描画したものです。軌跡と背景は一例です。

大画面で見つけにくいときは「画面全体を暗くする」（初期設定ではオフ）をお試しください。ポインターのある画面だけが暗くなり、輪の内側はそのままです。

「ポインターライト」は、右 Ctrl を 2 回押す、マウスを振る、独自のショートカットを使う方法にも変更できます。4 つの起動方法は [Microsoft PowerToys の「マウスの検索」](https://learn.microsoft.com/ja-jp/windows/powertoys/mouse-utilities#find-my-mouse) を参考にしました。

> [!WARNING]
> PowerToys と同じ操作にすると、両方の光の輪が同時に表示されることがあります。別の操作を割り当てるか、ポインターを探す機能を片方だけで有効にしてください。

## よく使う設定

設定画面で <kbd>Ctrl+F</kbd> または <kbd>/</kbd> を押すと検索できます。結果を選ぶと該当する設定に移動し、一時的に強調表示されます。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ja-JP.png">
  <img src="docs/demo/settings-light-ja-JP.png" width="100%" alt="ClickShow++ の外観設定とエフェクトのプレビュー">
</picture>

> 画像は非アクティブ時の単色の背景です。対応する Windows 11 環境で透明効果をオンにすると、ウィンドウがアクティブなときに Mica がデスクトップの壁紙の色を背景に反映します。

- **操作を見せる。** 初期設定では <kbd>Ctrl+Alt+2</kbd> で「プレゼンモード」を切り替えます。押したボタン、ダブルクリック、ドラッグ、スクロール方向がポインターのそばに表示され、もう一度押すと元の外観に戻ります。
- **自分の画面にだけエフェクトを表示。** 「シーン」で「スクリーンショットや画面録画にエフェクトを表示」をオフにすると、画面上には表示したまま、対応アプリの撮影結果からエフェクトを除外できます。Windows 10 バージョン 2004 以降が必要です。
- **一時停止する。** 初期設定では <kbd>Ctrl+Alt+1</kbd> で「全エフェクト」を切り替えます。自動で再開するには「シーン → 一時サイレント」で 10 分か 30 分を選びます。
- **発表用の画面だけに表示する。** 複数の画面を使う場合は「シーン → エフェクトを表示する画面」で選択できます。アプリごとに外観を保存することもできます。
- **ドットが邪魔になるときは。** 「ドットの自動表示」をオンにすると、移動中だけ現れ、止まると消え、クリック時は波紋に切り替わります。
- **ライトとダーク。** 「プロファイル → システムに合わせる」では、Windows のテーマを変えずに「ライト設定」と「ダーク設定」のボタン色を個別に編集できます。クラシック／グローは全体で共通です。ガイドで変更した波紋の設定と追加エフェクトのオン・オフは両方に反映されます。
- **色のプレビュー。** 色見本はスタイルに応じて変わります。確定した色はアプリ終了まで「最近使った色」から選べます。スクロールと軌跡のメニューでも色を確認でき、左ボタンの色に連動させられます。
- **一部だけ元に戻す。** スライダーの既定値マークで 1 項目だけ、カードの操作でそのカードだけをリセットできます。設定のインポートや全体のリセット後は、10 秒以内なら「元に戻す」を選べます。
- **サイドボタン。** 図では上が X2、下が X1 です。波紋の色が逆なら X1 と X2 を入れ替えます。ドライバーで割り当てを変えた場合は、実際のボタンやキーの組み合わせを記録し、アプリ別にルールを保存できます。
- **全画面でも表示するには。** 全画面、ボーダーレス全画面、指定アプリでエフェクトを非表示にできます。プレゼン用アプリは例外に登録すれば、全画面でも表示されます。
- **デスクトップ通知。** 更新、未割り当てのサイドボタン、エラーの通知は「全般」で切り替えます。全画面時や Windows が通知を制限している間は表示されません。設定画面内のメッセージは引き続き表示されます。
- **動作が重いときは診断レポートを出力。** 「全般 → トラブルシューティング」で「詳細診断」をオンにし、問題を再現してからレポートを出力します。記録は最長 5 分で終了します。レポートは端末内に保存され、自動送信されません。

<details>
<summary>ソースからビルドする</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

テストが通ると、通常版と Lite 版のインストーラー、ポータブル ZIP、チェックサムが `release-assets/windows-*/packages/` に出力されます。署名や公開は行いません。

</details>

---

[プライバシー](docs/privacy.md#english) (English / 中文)

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) を基に開発し、[MIT ライセンス](LICENSE) を継承しています。彗星の軌跡の動きと距離場による描画は [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor) を参考にしました。[サードパーティの MIT ライセンスと著作権表示](ClickShow/THIRD-PARTY-NOTICES.txt)
