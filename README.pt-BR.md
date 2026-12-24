<h1 align="center">ClickShow++ — Efeitos de mouse para Windows</h1>
<p align="center"><strong>Feedback de mouse refinado para Windows: ondas para cinco botões, anéis de pressão, indicadores de rolagem, marcadores do ponteiro e um rastro opcional.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="Demonstração dos efeitos de mouse do ClickShow++ no Windows: ondas de clique, anéis de pressão, indicadores de rolagem e marcadores do ponteiro"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | **Português (Brasil)** | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** destaca com cores cada clique, arraste e rolagem do mouse no Windows. Você continua usando o cursor de sempre.

[Baixar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de versão](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Relatar um problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Veja os efeitos em ação

> Os GIFs foram capturados dos efeitos nativos da versão 3.0.1 em velocidade real e ampliados uniformemente para facilitar a visualização; o fundo e o ponteiro são ilustrativos. O rastro em alta velocidade fica desativado por padrão e só é ativado na própria demonstração.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondas de cores diferentes para cada um dos cinco botões do mouse" width="100%"><br><strong>Cinco botões, cinco cores.</strong> Escolha uma cor para cada botão, alterne todo o conjunto entre “Brilho” e “Clássico” ou comece por uma das oito paletas.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="O anel acompanha o ponteiro durante o arraste e se expande ao soltar o botão" width="100%"><br><strong>Clique, segure e arraste.</strong> O anel acompanha o ponteiro e pulsa suavemente; ao soltar, expande no estilo escolhido. Você pode desativar a respiração ou ocultá-lo ao selecionar texto.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicadores de direção aparecem acima e abaixo do ponteiro ao rolar" width="100%"><br><strong>Indicador de rolagem.</strong> Escolha entre os estilos “Impulso” e “Arco duplo”. Os avisos para cima e para baixo aparecem acima e abaixo do ponteiro, com cor, início e percurso ajustáveis.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Um marcador colorido acompanha o ponteiro" width="100%"><br><strong>Ponteiro em destaque.</strong> Escolha o marcador sólido ou vazado e o efeito de luz separadamente; ajuste cor e tamanho. É possível ocultar os efeitos em tela cheia ou em aplicativos específicos.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Um ponteiro em movimento rápido se transforma em um rastro de luz e volta ao cursor original ao parar" width="100%"><br><strong>Rastro em alta velocidade e transformação do cursor (opcional, desativado por padrão).</strong> Ao mover rápido, o ponteiro se transforma em um rastro de luz; ao parar, o cursor original do Windows volta. Ative e ajuste nas configurações. Os algoritmos de movimento e rastro se inspiram no <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> de lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">Licença MIT e direitos autorais</a></td>
</tr>
</table>

## Deixe do seu jeito

Os perfis claro e escuro acompanham o tema do Windows. Experimente cada efeito na janela de configurações. Ao fechar a janela, o ClickShow++ continua em execução na bandeja do sistema. Para encerrar o aplicativo, clique com o botão direito no ícone da bandeja e selecione Sair.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-pt-BR.png"><img src="docs/demo/settings-light-pt-BR.png" width="100%" alt="Configurações de aparência e prévia dos efeitos do ClickShow++"></picture>

## Instalação

Windows 10 (versão 1809 ou posterior) ou Windows 11 · x64. **Na dúvida, escolha o instalador.** Para usar a versão portátil, extraia o arquivo ZIP e execute o aplicativo. As duas versões compartilham as configurações salvas em `%APPDATA%\ClickShow\setting.json`.

| Versão estável 3.0.1 | Instalador | Portátil |
| --- | --- | --- |
| Completa · .NET incluído | [63,9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1.exe) | [63,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1.zip) |
| Lite · requer o [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1-lite.exe) | [369 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1-lite.zip) |

<details>
<summary>Compilar a partir do código-fonte</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Para criar o instalador, compile `installer/ClickShow.iss` com o Inno Setup.

</details>

Baseado em [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). O ClickShow++ adiciona feedback de pressão prolongada e rolagem, silêncio por aplicativo, perfis claro e escuro, estilos “Clássico” e “Brilho” alternáveis e um rastro opcional de cursor. [MIT](LICENSE).
