<h1 align="center">ClickShow++ — Windows マウスエフェクト・視覚フィードバック</h1>
<p align="center"><strong>クリックの波紋、長押しリング、スクロール表示、ポインターの目印、任意のコメットトレイルを備えた Windows 向けマウスフィードバック。</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ の Windows マウスエフェクト（クリックの波紋、長押しリング、スクロール表示、ポインターマーカー）のデモ"></p>

[简体中文](README.md) | [English](README.en-US.md) | **日本語** | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** は、Windows でのクリック、ドラッグ、スクロールを色でわかりやすく示します。カーソルはいつものままです。

[Windows x64 版をダウンロード](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [リリースノート](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [不具合を報告](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## 動きを見てみる

> 動画は 3.0.1 のネイティブエフェクトを実際の速度でキャプチャし、見やすさのため均等に拡大したものです。背景とポインターはイメージです。高速移動時の軌跡は既定でオフで、軌跡のデモでのみ有効にしています。

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="マウスの 5 つのボタンに対応する色違いの波紋" width="100%"><br><strong>5 つのボタンに 5 つの色。</strong> ボタンごとに色を設定し、セット全体を「グロー」と「クラシック」で切り替えたり、8 種類のパレットから始めたりできます。</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="ドラッグ中にポインターを追い、ボタンを離すと広がるリング" width="100%"><br><strong>押し続けてドラッグ。</strong> リングはポインターを追ってやわらかく明滅し、離すと選択したスタイルで広がります。呼吸アニメーションをオフにしたり、文字選択中は表示しない設定も可能です。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="スクロール方向に応じてポインターの上下に現れる方向表示" width="100%"><br><strong>スクロール方向の表示。</strong> 控えめな「プッシュ」と「ダブルアーク」の 2 スタイル。上方向はポインターの上、下方向は下に表示され、色・開始位置・移動距離を調整できます。</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="ポインターに合わせて移動する色付きマーカー" width="100%"><br><strong>ポインターを見やすく。</strong> 塗りつぶし／輪郭と光の効果を個別に選び、色とサイズを調整できます。全画面表示中や指定したアプリでは非表示にできます。</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="素早く動かしたポインターが光の軌跡に溶け込み、止まると元のカーソルに戻る" width="100%"><br><strong>高速移動時の軌跡とカーソル変形（任意、既定ではオフ）。</strong> 素早く動かすとポインターが光の軌跡に溶け込み、止まると Windows の元のカーソルに戻ります。設定でオンにして調整できます。軌跡と変形のアルゴリズムは lyfiiu さんの <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> を参考にしました。<a href="ClickShow/THIRD-PARTY-NOTICES.txt">MIT ライセンスと著作権表示</a></td>
</tr>
</table>

## 自分好みにカスタマイズ

Windows のテーマに合わせて、ライトとダークのプロファイルが切り替わります。各エフェクトは設定画面で試せます。設定画面を閉じても ClickShow++ は通知領域に常駐します。終了するには、通知領域のアイコンを右クリックして「終了」を選びます。

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ja-JP.png"><img src="docs/demo/settings-light-ja-JP.png" width="100%" alt="ClickShow++ の外観設定とエフェクトのプレビュー"></picture>

## インストール

Windows 10 バージョン 1809 以降または Windows 11（x64）に対応しています。**迷ったらインストーラー版を選んでください。** ポータブル版は ZIP ファイルを展開するだけで使えます。どちらも `%APPDATA%\ClickShow\setting.json` の設定を共有します。

| 公開版 3.1.0 | インストーラー版 | ポータブル版 |
| --- | --- | --- |
| フル版 · .NET 同梱 | [63.9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0.zip) |
| Lite 版 · [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) が必要 | [2.3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0-lite.exe) | [403 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0-lite.zip) |

<details>
<summary>ソースからビルドする</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

インストーラーを作成するには、Inno Setup で `installer/ClickShow.iss` をコンパイルします。

</details>

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) をベースに、ClickShow++ は長押し・スクロールのフィードバック、アプリ別の非表示、ライト／ダークの 2 プロファイル、切り替え可能な「クラシック／グロー」、任意のカーソル軌跡を追加しました。 [MIT](LICENSE)。
