<h1 align="center">ClickShow++ — Efeitos de clique e destaque do cursor no Windows</h1>
<p align="center"><strong>Em gravações e apresentações, as ondas mostram onde você clica, o anel acompanha o arraste e as setas indicam a direção da rolagem.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: um anel azul acompanha o ponteiro ao arrastar e se expande ao soltar"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | **Português (Brasil)** | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Baixar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de versão](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Relatar um problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download e instalação

Windows 10 (versão 1809 ou posterior) ou Windows 11, em máquinas x64. **Se é a primeira vez, baixe o instalador da versão completa.** Ele já inclui o .NET. Para usar a versão portátil, extraia o ZIP e execute `ClickShow.exe`. As duas usam `%APPDATA%\ClickShow\setting.json`.

| Versão estável 3.2.0 | Instalador | Portátil |
| --- | --- | --- |
| Completa · .NET incluído | [64,0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · requer o [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Primeiros passos

1. **Abra as configurações.** Se é sua primeira vez no aplicativo, você verá um guia de quatro etapas: Clássico ou Brilho, tema e cor de destaque da interface, tamanho e ritmo das ondas e efeitos opcionais. Você pode pular o guia e usar as configurações recomendadas. Para refazer as escolhas, vá a **Geral → Configuração → Executar o guia novamente**.
2. **Teste as cores.** Em **Aparência**, passe o ponteiro sobre uma das oito paletas para ver as ondas dos cinco botões. Clique para aplicar. Na prévia acima, experimente clicar, arrastar e girar a roda do mouse.
3. **Feche as configurações.** Os efeitos continuam ativos. Clique com o botão direito no ícone do ClickShow++ na bandeja do sistema para reabrir as configurações ou sair.

## Efeitos do mouse em ação

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondas de cores diferentes para cada um dos cinco botões do mouse" width="100%"><br><strong>Cinco botões, cinco cores</strong><br>Defina uma cor para cada botão: esquerdo, central, direito e laterais X1 e X2. Assim, quem assiste sabe qual botão você usou.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="O anel acompanha o ponteiro durante o arraste e se expande ao soltar o botão" width="100%"><br><strong>Pressionar e arrastar</strong><br>Ao arrastar uma janela rapidamente, o anel acompanha o ponteiro mais de perto e se expande onde você solta o botão. Você pode desativar a inércia ou ocultar o anel ao selecionar texto.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicadores de direção aparecem acima e abaixo do ponteiro ao rolar" width="100%"><br><strong>Direção da rolagem</strong><br>Escolha entre “Impulso suave” e “Arco duplo”. Os indicadores para cima e para baixo têm pontos de partida ajustáveis separadamente e percorrem a mesma distância.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Um marcador colorido acompanha o ponteiro" width="100%"><br><strong>Destaque do cursor</strong><br>Escolha um círculo preenchido ou só o contorno. Ajuste o tamanho, a cor e o brilho para destacar o ponteiro no fundo da tela.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Um ponteiro em movimento rápido se transforma em um rastro de luz e volta ao cursor original ao parar" width="100%"><br><strong>Rastro em alta velocidade</strong><br>Movimentos rápidos deixam um rastro de luz. Com “Transformar o ponteiro”, o cursor se mistura ao rastro e volta à forma original quando para.</td>
</tr>
</table>

> Os seis GIFs foram gerados pelo renderizador nativo do ClickShow++ 3.2.0, com trajetórias definidas por scripts e fundos ilustrativos. Para reproduzir o ritmo das ondas dos cinco botões, use tamanho **150**, duração de **550 ms** e **Desacelerar (natural)**. **O rastro vem desativado por padrão.**

## Ajustes do dia a dia

Nas configurações, pressione <kbd>Ctrl+F</kbd> e procure “rolagem”. Selecione um resultado com ↑ ou ↓ e pressione <kbd>Enter</kbd> para ir até a opção, que ficará em destaque por alguns instantes.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-pt-BR.png"><img src="docs/demo/settings-light-pt-BR.png" width="100%" alt="Configurações de aparência e prévia dos efeitos do ClickShow++"></picture>

> A captura mostra o fundo de cor sólida da janela inativa. Em computadores compatíveis com Windows 11 e com os efeitos de transparência ativados, o Mica reflete as cores do papel de parede na janela ativa.

- **Perfis claro e escuro.** Em **Perfis → Seguir o sistema**, selecione **Perfil claro** ou **Perfil escuro** para editar as cores dos botões sem trocar o tema do Windows. O estilo Clássico ou Brilho vale para ambos. Os ajustes das ondas e os efeitos que você liga ou desliga no guia também valem para os dois perfis.
- **Prévia das cores.** As amostras refletem o estilo escolhido. O seletor mantém as cores confirmadas em “Usadas recentemente” até você sair do aplicativo. Nos menus de rolagem e rastro, você pode ver as amostras e usar a cor do botão esquerdo.
- **Restauração parcial.** Clique na marca de valor padrão do controle deslizante para restaurar um valor ou redefina só o cartão alterado. Após importar as configurações ou redefinir tudo, você tem 10 segundos para clicar em **Desfazer**.
- **Botões laterais.** Na ilustração, X2 fica em cima e X1 embaixo. Se as cores das ondas estiverem invertidas, troque X1 e X2. Se o driver remapeou um botão, grave o botão ou o atalho e salve uma regra por aplicativo.
- **Exceções em tela cheia.** Oculte os efeitos em tela cheia, inclusive sem bordas, ou em aplicativos específicos. Para mantê-los durante uma apresentação, adicione o aplicativo à lista de exceções.
- **Notificações da área de trabalho.** Em **Geral**, ative ou desative os avisos de atualizações, botões laterais não atribuídos e erros. Eles não aparecem em tela cheia nem quando o Windows bloqueia notificações. Os avisos dentro das configurações continuam visíveis.

<details>
<summary>Compilar a partir do código-fonte</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Para criar o instalador, compile `installer/ClickShow.iss` com o Inno Setup.

</details>

---

Baseado em [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), sob a [licença MIT](LICENSE). O movimento do rastro e a renderização por campos de distância têm como referência [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licença MIT e direitos autorais de terceiros](ClickShow/THIRD-PARTY-NOTICES.txt)
