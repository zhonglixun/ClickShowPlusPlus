<h1 align="center">ClickShow++ — Efeitos de clique para Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: um anel azul acompanha o ponteiro ao arrastar e se expande ao soltar"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | **Português (Brasil)** | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Baixar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de versão](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Relatar um problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download e instalação

**Não sabe qual arquivo baixar? Escolha o instalador da versão completa.** Ele já inclui o .NET. Se você tem o [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) instalado, a versão Lite ocupa menos espaço e oferece as mesmas funções.

| 3.4.0 · Windows x64 | Instalador (.exe) | Portátil (.zip) |
| --- | :---: | :---: |
| Completa · .NET incluído | **[64,1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63,6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · sem .NET | [2,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **O instalador da versão Lite** verifica se o runtime está instalado. Se não encontrar, clique em **Sim** para abrir a página de download. Instale o runtime e execute o instalador da versão Lite novamente.
- **Versão portátil:** extraia o ZIP e execute `ClickShow.exe`. As versões instalada e portátil usam o mesmo arquivo de configuração: `%APPDATA%\ClickShow\setting.json`.

Windows 10 (versão 1809 ou posterior) ou Windows 11, em máquinas x64.

## Primeiros passos

1. **Escolha os efeitos.** Na primeira vez, o guia tem quatro etapas: estilo (Clássico ou Brilho), cores da interface, tamanho e ritmo das ondas e efeitos opcionais. Para refazer as escolhas, vá a **Geral → Configuração → Executar o guia novamente**.
2. **Teste as cores.** Em **Aparência**, passe o ponteiro sobre uma das oito paletas para ver as ondas dos cinco botões. Clique para aplicar. Na prévia acima, experimente clicar, arrastar e girar a roda do mouse.
3. **Feche as configurações.** Os efeitos continuam ativos. Clique com o botão direito no ícone do ClickShow++ na bandeja do sistema para reabrir as configurações ou sair.

> [!TIP]
> Você pode pular o guia e usar as configurações recomendadas, mas sugiro experimentá-lo pelo menos uma vez. O tamanho padrão das ondas, **150**, vem do ClickShow original. Escolha primeiro o tamanho e a velocidade que mais agradam a você. Os detalhes podem ficar para depois.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="Um anel prateado se fecha em torno do ponteiro, acompanha o movimento por um instante e se expande" width="100%"><br><strong>Destaque do ponteiro (desativado por padrão)</strong><br>Ative o recurso em “Cenas” e pressione duas vezes o Ctrl esquerdo. Um anel prateado acompanha o ponteiro. Ao clicar ou deixar o mouse parado por 6 segundos, o anel se expande e desaparece.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Fusão · Floração · Lente" width="100%"><br><strong>Eco do clique duplo (desativado por padrão)</strong><br>Escolha o efeito do segundo clique em “Aparência → Onda do clique”. Da esquerda para a direita: Fusão, Floração e Lente.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Um ponteiro em movimento rápido se transforma em um rastro de luz e volta ao cursor original ao parar" width="100%"><br><strong>Rastro em alta velocidade (desativado por padrão)</strong><br>Movimentos rápidos deixam um rastro de luz. Com “Transformar o ponteiro”, o cursor se mistura ao rastro e volta à forma original quando para.</td>
</tr>
</table>

> Para reproduzir o ritmo dos cliques da demonstração, escolha **Brilho**, tamanho **150**, duração de **550 ms** e **Desacelerar (natural)**.
>
> O ClickShow++ gerou os GIFs com movimentos e cliques programados. As trajetórias e os fundos são ilustrativos.

Em telas grandes, experimente “Escurecer a tela inteira” (desativado por padrão). Só a tela em que está o ponteiro escurece, exceto dentro do anel.

Para ativar o destaque do ponteiro, você também pode pressionar duas vezes o Ctrl direito, sacudir o mouse ou definir um atalho. As quatro opções foram inspiradas no [Find My Mouse do Microsoft PowerToys](https://learn.microsoft.com/pt-br/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> Se o PowerToys usar o mesmo gesto, os dois anéis poderão aparecer ao mesmo tempo. Escolha gestos diferentes ou ative a localização do ponteiro em apenas um dos aplicativos.

## Ajustes do dia a dia

Nas configurações, pesquise com <kbd>Ctrl+F</kbd> ou <kbd>/</kbd>. Selecione um resultado para ir à opção correspondente, que ficará em destaque por alguns instantes.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-pt-BR.png">
  <img src="docs/demo/settings-light-pt-BR.png" width="100%" alt="Configurações de aparência e prévia dos efeitos do ClickShow++">
</picture>

> A captura mostra o fundo de cor sólida da janela inativa. Em computadores compatíveis com Windows 11 e com os efeitos de transparência ativados, o Mica reflete as cores do papel de parede na janela ativa.

- **Mostre suas ações.** Por padrão, <kbd>Ctrl+Alt+2</kbd> ativa o **Modo de apresentação**. O botão pressionado, os cliques duplos, os arrastos e a direção de rolagem aparecem ao lado do ponteiro. Use o atalho de novo para voltar ao visual habitual.
- **Veja os efeitos sem incluí-los na gravação.** Em “Cenas”, desative “Mostrar efeitos em capturas e gravações de tela”. Você ainda verá os efeitos, mas os aplicativos compatíveis não vão capturá-los. Requer Windows 10, versão 2004 ou posterior.
- **Pause os efeitos.** Por padrão, <kbd>Ctrl+Alt+1</kbd> liga e desliga todos os efeitos. Para que voltem automaticamente, escolha 10 ou 30 minutos em **Cenas → Silêncio temporário**.
- **Só na tela da apresentação.** Se você usa vários monitores, selecione os que quiser em **Cenas → Monitores com efeitos**. Também dá para salvar um visual diferente para cada aplicativo.
- **Um marcador mais discreto.** O **Ponto adaptativo** aparece quando você move o mouse, desaparece aos poucos quando ele para e dá lugar à onda quando você clica.
- **Perfis claro e escuro.** Em **Perfis → Seguir o sistema**, selecione **Perfil claro** ou **Perfil escuro** para editar as cores dos botões sem trocar o tema do Windows. O estilo Clássico ou Brilho vale para ambos. Os ajustes das ondas e os efeitos que você liga ou desliga no guia também valem para os dois perfis.
- **Prévia das cores.** As amostras refletem o estilo escolhido. O seletor mantém as cores confirmadas em “Usadas recentemente” até você sair do aplicativo. Nos menus de rolagem e rastro, você pode ver as amostras e usar a cor do botão esquerdo.
- **Restauração parcial.** Clique na marca de valor padrão do controle deslizante para restaurar um valor ou redefina só o cartão alterado. Após importar as configurações ou redefinir tudo, você tem 10 segundos para clicar em **Desfazer**.
- **Botões laterais.** Na ilustração, X2 fica em cima e X1 embaixo. Se as cores das ondas estiverem invertidas, troque X1 e X2. Se o driver remapeou um botão, grave o botão ou o atalho e salve uma regra por aplicativo.
- **Exceções em tela cheia.** Oculte os efeitos em tela cheia, inclusive sem bordas, ou em aplicativos específicos. Para mantê-los durante uma apresentação, adicione o aplicativo à lista de exceções.
- **Notificações da área de trabalho.** Em **Geral**, ative ou desative os avisos de atualizações, botões laterais não atribuídos e erros. Eles não aparecem em tela cheia nem quando o Windows bloqueia notificações. Os avisos dentro das configurações continuam visíveis.
- **Investigue a lentidão.** Em “Geral → Diagnóstico”, ative “Diagnóstico detalhado”, reproduza o problema e exporte o relatório. A coleta dura no máximo 5 minutos. O relatório fica no seu dispositivo e não é enviado automaticamente.

<details>
<summary>Compilar a partir do código-fonte</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

Após a aprovação nos testes, os instaladores, os arquivos ZIP portáteis e as somas de verificação das versões completa e Lite ficam em `release-assets/windows-*/packages/`. O comando não assina nem publica arquivos.

</details>

---

[Privacidade](docs/privacy.md#english) (English / 中文)

Baseado em [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), sob a [licença MIT](LICENSE). O movimento do rastro e a renderização por campos de distância têm como referência [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licença MIT e direitos autorais de terceiros](ClickShow/THIRD-PARTY-NOTICES.txt)
