<h1 align="center">ClickShow++ — Windows のクリックエフェクトとマウスカーソルの強調表示</h1>
<p align="center"><strong>クリックした場所は波紋で、ドラッグ中の動きはリングで、スクロールの方向は矢印で。画面録画やオンライン授業でマウス操作を見やすくします。</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++：ドラッグに合わせて青いリングが移動し、ボタンを離すと波紋が広がります"></p>

[简体中文](README.md) | [English](README.en-US.md) | **日本語** | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Windows x64 版をダウンロード](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [リリースノート](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [不具合を報告](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## ダウンロードとインストール

Windows 10 バージョン 1809 以降、Windows 11（x64）に対応。**初めてなら .NET 同梱のフル版インストーラーがおすすめです。** ポータブル版は ZIP を展開して `ClickShow.exe` を起動します。設定はどちらも `%APPDATA%\ClickShow\setting.json` に保存されます。

| 公開版 3.2.0 | インストーラー版 | ポータブル版 |
| --- | --- | --- |
| フル版 · .NET 同梱 | [64.0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite 版 · [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) が必要 | [2.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## 最初に試すこと

1. **設定を開く。** 新規ユーザーには 4 ステップのガイドが表示されます。クラシックかグローを選び、テーマとアクセントカラー、波紋の大きさや広がり方、追加エフェクトを設定します。スキップすると推奨設定で始められます。「全般 → 設定ファイル → セットアップガイドをもう一度」からやり直せます。
2. **配色を試す。** 「外観」で 8 種類のプリセットにポインターを合わせると、5 ボタン分の波紋をプレビューできます。クリックで適用し、上部のプレビュー欄でクリック、ドラッグ、スクロールを試してみてください。
3. **設定画面を閉じる。** エフェクトはそのまま続きます。設定を開き直すときや終了するときは、通知領域の ClickShow++ アイコンを右クリックします。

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
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="素早く動かしたポインターが光の軌跡に溶け込み、止まると元のカーソルに戻る" width="100%"><br><strong>高速移動時の軌跡</strong><br>素早く動かすと光の軌跡が残ります。「カーソルの変形」をオンにすると、カーソルが軌跡に溶け込み、止めると元の形に戻ります。</td>
</tr>
</table>

> 6 点の GIF は、スクリプトで指定した軌道を ClickShow++ 3.2.0 のネイティブレンダラーで描画したものです。背景は説明用です。5 ボタンの波紋を試すには、サイズを **150**、時間を **550 ミリ秒**、広がり方を「減速（ナチュラル）」に設定します。**高速移動時の軌跡は既定でオフです。**

## よく使う設定

設定画面で <kbd>Ctrl+F</kbd> を押し、「スクロール」と入力します。↑ ↓ で候補を選び、<kbd>Enter</kbd> を押すと、該当項目に移動して一時的に強調表示されます。

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ja-JP.png"><img src="docs/demo/settings-light-ja-JP.png" width="100%" alt="ClickShow++ の外観設定とエフェクトのプレビュー"></picture>

> 画像は非アクティブ時の単色の背景です。対応する Windows 11 環境で透明効果をオンにすると、ウィンドウがアクティブなときに Mica がデスクトップの壁紙の色を背景に反映します。

- **ライトとダーク。** 「プロファイル → システムに合わせる」では、Windows のテーマを変えずに「ライト設定」と「ダーク設定」のボタン色を個別に編集できます。クラシック／グローは全体で共通です。ガイドで変更した波紋の設定と追加エフェクトのオン・オフは両方に反映されます。
- **色のプレビュー。** 色見本はスタイルに応じて変わります。確定した色はアプリ終了まで「最近使った色」から選べます。スクロールと軌跡のメニューでも色を確認でき、左ボタンの色に連動させられます。
- **一部だけ元に戻す。** スライダーの既定値マークで 1 項目だけ、カードの操作でそのカードだけをリセットできます。設定のインポートや全体のリセット後は、10 秒以内なら「元に戻す」を選べます。
- **サイドボタン。** 図では上が X2、下が X1 です。波紋の色が逆なら X1 と X2 を入れ替えます。ドライバーで割り当てを変えた場合は、実際のボタンやキーの組み合わせを記録し、アプリ別にルールを保存できます。
- **全画面でも表示するには。** 全画面、ボーダーレス全画面、指定アプリでエフェクトを非表示にできます。プレゼン用アプリは例外に登録すれば、全画面でも表示されます。
- **デスクトップ通知。** 更新、未割り当てのサイドボタン、エラーの通知は「全般」で切り替えます。全画面時や Windows が通知を制限している間は表示されません。設定画面内のメッセージは引き続き表示されます。

<details>
<summary>ソースからビルドする</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

インストーラーを作成するには、Inno Setup で `installer/ClickShow.iss` をコンパイルします。

</details>

---

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) を基に開発し、[MIT ライセンス](LICENSE) を継承しています。彗星の軌跡の動きと距離場による描画は [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor) を参考にしました。[サードパーティの MIT ライセンスと著作権表示](ClickShow/THIRD-PARTY-NOTICES.txt)
