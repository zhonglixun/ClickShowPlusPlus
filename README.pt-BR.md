[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | **Português (Brasil)** | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

# ClickShow++ 2.7.1

Embelezador de cliques do mouse para Windows. Cada clique esquerdo, do meio, direito, X1 e X2 expande uma onda colorida junto ao cursor.

![Demonstração](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Tema claro">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Tema escuro">
</p>

> Reescrita moderna do [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (baseada na 1.4.1). Obrigado ao autor original. Interface e funções totalmente reescritas; apenas Windows 10/11.

## Comparado ao original

Não é apenas uma mudança visual. Em relação ao ClickShow 1.4.1, as principais melhorias perceptíveis são:

- Interface completa com Fluent Design / Mica do Windows 11 e 10 idiomas;
- Cores por botão, perfis claro/escuro, 8 temas e seletor de cores Fluent;
- Feedback de pressão/arraste, 5 curvas de difusão, duração ajustável e taxa de quadros adaptativa;
- Silêncio em tela cheia e por programa, ponto do mouse, controles da bandeja e inicialização automática;
- Atualizações integradas, importação/exportação, instalador/portátil e DPI Per-Monitor V2.

## Funções

### Onda do clique
- Cor e liga/desliga independentes para os cinco botões (esquerdo/meio/direito/X1/X2), com seletor de cores e entrada hexadecimal;
- **8 temas de cores predefinidos**: Clássico / Neón noturno / Caramelo / Oceano / Pôr do sol / Floresta / Frutas vermelhas / Macaron — aplicação com um clique;


- **Duração da animação** ajustável de 200 a 600 ms;
- **Taxa de quadros**: seguir automaticamente o monitor atual ou fixar em 30 / 60 / 90 / 120 fps;
- **Feedback de pressão**: um anel pulsante acompanha o cursor ao pressionar ou arrastar e se expande ao soltar;
- **5 estilos de difusão**: linear / desaceleração (natural) / frenagem forte (água) / leve rebote / elástico;
- Pré-visualização com fundo duplo: teste o efeito em cenários claros e escuros na hora.

### Feedback de rolagem
- Mostra a direção ao lado do cursor durante a rolagem, com ajuste dos inícios para cima/baixo e do deslocamento comum;
- Inclui uma prévia em velocidade reduzida da animação real para ajuste.

### Perfis claro e escuro
Os temas claro e escuro são salvos separadamente (tamanho, cores, duração, estilo); seguem automaticamente o tema do sistema ou ficam fixos em um.

### Ponto do mouse
Indicador circular que segue o cursor, com tamanho e cor ajustáveis e ativação independente.

### Silêncio
- **Ocultar em tela cheia**: sem efeitos quando a janela em primeiro plano preenche a tela — jogos e vídeos limpos;
- **Silêncio por programa**: adicione programas (digite, navegue ou capture o primeiro plano) para ocultar o efeito enquanto estiverem ativos.

### Idioma da interface
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Segue o idioma do sistema na primeira execução; alterável nas configurações.

### Bandeja
- Clique esquerdo no ícone da bandeja abre as configurações;
- Menu de contexto: abrir configurações / mostrar ondas / ponto do cursor / sair;
- As ondas e o ponto do cursor alternam na hora sem alterar a configuração.

## Requisitos

Windows 10 1809+ ou Windows 11 (x64). Runtime incluído — **não precisa instalar o .NET**.

## Instalação

**Escolha a versão**: `ClickShow-Setup-2.7.1.exe` inclui o runtime .NET (~63 MB) e funciona em qualquer Windows 10/11; `ClickShow-Setup-2.7.1-lite.exe` tem apenas ~2.3 MB, mas **requer o .NET 8 Desktop Runtime (x64)** — sem ele o aplicativo não inicia (o instalador detecta e oferece o download). Na dúvida, use a completa.

Há também dois portáteis: `ClickShowPlusPlus-Portable-2.7.1.zip` (completo, ~63 MB) e `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (Lite, ~0,26 MB, mesmo requisito).

1. Baixe o ClickShow-Setup-2.7.1.exe na página de Releases deste repositório;
2. Execute o assistente: caminho de instalação personalizado (a raiz de uma unidade recebe uma pasta automaticamente); atalhos opcionais na área de trabalho e no menu iniciar;
3. Se houver uma versão antiga em execução, o instalador pedirá para encerrá-la.

Versão portátil: baixe o ClickShowPlusPlus-Portable-2.7.1.zip, descompacte e execute — sem instalação; as configurações ficam em %APPDATA%/ClickShow.

## Atualizar da 1.x

- Suas configurações antigas (`Documentos/ClickShow.setting`) migram automaticamente na primeira execução para `%APPDATA%/ClickShow/setting.json` — cores e opções preservadas;
- Os perfis claro e escuro começam como cópias idênticas;
- Reinstalar por cima mantém todas as configurações e a entrada de inicialização.

## Compilar

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Instalador: compile `installer/ClickShow.iss` com o [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## Perguntas frequentes

- **Sem onda em tela cheia?** O "ocultar em tela cheia" está fazendo o trabalho dele — desative nas configurações;
- **"Pausar onda" na bandeja está cinza?** O gancho do mouse falhou ao instalar (raro) — reinicie o aplicativo;
- **Entrada de inicialização quebrada após desinstalar?** O desinstalador limpa a entrada do registro automaticamente.

## Histórico

### 2.7.1 (2026-12)
- Corrigida a respiração do anel de pressionar, que parava após apenas um ciclo;
- Tamanho, espessura e opacidade da respiração unificados entre a prévia e o efeito real; o anel voltou à escala inicial de 55% e continua um pouco mais espesso;
- Corrigido o anel que não era redimensionado ao atravessar monitores com DPI diferente, com novos testes de DPI e respiração.

### 2.7.0 (2026-12)
- O runtime em segundo plano foi separado da janela de configurações: a inicialização silenciosa na bandeja é mais rápida e usa menos recursos ociosos;
- Ondas de clique, anel de pressionar, ponto do mouse e feedback de rolagem agora usam superfícies nativas, com acompanhamento mais suave em telas de alta taxa de atualização;
- As configurações usam gravação atômica com backup, e a verificação de atualização ganhou tempo limite, cancelamento, seleção da edição e validação SHA-256;
- Foram adicionados testes automatizados, logs de diagnóstico e tratamento global de exceções para maior estabilidade e manutenção.

### 2.6.2 (2026-12)
- Corrigida a janela de configurações totalmente branca introduzida na 2.6.1;
- A integração de bandeja WinForms/WPF foi substituída por um TaskbarIcon WPF dedicado, mantendo o menu Fluent e melhorando o primeiro clique direito, as notificações e a recuperação após reiniciar a barra de tarefas.

### 2.6.1 (2026-12)
- Corrigido o recarregamento repetido ou piscar dos ícones de notificação ao acionar o feedback da roda sobre a barra de tarefas ou a área de notificação;
- O primeiro clique com o botão direito no ícone da bandeja após uma inicialização silenciosa agora responde corretamente.

### 2.6.0 (2026-12)
- Adicionada uma cor de destaque personalizada ao lado dos oito presets, aplicada imediatamente em toda a interface;
- A cor do feedback da roda agora pode seguir qualquer botão do mouse ou usar uma cor personalizada;
- O feedback da roda vem ativado por padrão em novas instalações; configurações existentes mantêm o estado anterior;
- Rastreamento do ponteiro reformulado para permanecer fluido durante movimentos rápidos, sem tremores, arrasto ou indicadores residuais;
- Melhorada a compatibilidade de importação/exportação e a cobertura dos dez idiomas.

### 2.5.0 (2026-12)
- Feedback de direção da roda com inícios ajustáveis, deslocamento comum e prévia da animação real;
- Ícones de aplicativos na lista de silêncio e marcadores padrão nos controles deslizantes;
- Barra de rolagem estática mais discreta e melhor adaptação de janelas estreitas, textos e traduções.

### 2.4.0 (2026-12)
- Avisos proativos de atualização por notificação da bandeja, indicador na navegação e menu da bandeja;
- Oito paletas de destaque e modos de interface Sistema / Claro / Escuro;
- Sombras e estados mais consistentes em cartões, controles segmentados, interruptores, amostras e menus, com uma fonte de sistema unificada;
- Seletor de cores, exportação de configurações com data e ciclo de vida do anel de pressionar aprimorados.

### 2.3.0 (2026-12)
- Feedback de pressionar/arrastar com respiração opcional e ocultação durante seleção de texto;
- Seleção Automático / 30 / 60 / 90 / 120 fps com adaptação por monitor;
- Animações de pré-visualização movidas para uma camada de composição isolada;
- Corrigidos encerramento pela bandeja, reabertura de instância única e vazamentos de inscrições.

### 2.2.0 (2026-11)
- UI de configurações reconstruída com Fluent Design / Mica do Windows 11 e uma superfície contínua para barra de título, navegação e conteúdo.
- Controles segmentados, interruptores, sliders, linhas de cor, temas predefinidos e menu da bandeja redesenhados.
- Seletor de cores reformulado com teclado, prévia de transparência e validação clara.
- Os 10 idiomas e layouts responsivos foram revisados para eliminar textos cortados.
- Suporte DPI Per-Monitor V2 e refinamento da renderização clara/escura.

### 2.1.8 (2026-11)
- Cantos arredondados com borda de 1 px, alinhados aos cartões;
- O cartão «Personalizado» mostra as cinco cores atuais;
- O botão de atualização fica em destaque apenas quando há versão nova.

### 2.1.7 (2026-11)
- Ícones de mouse completos com o botão correspondente destacado; X1/X2 usam os dois botões laterais esquerdos;
- O ponto usa um ícone circular com a cor atual;
- O cartão «Personalizado» mostra as cinco cores atuais em tempo real;
- Removidos os botões «Fechar» redundantes das páginas.

### 2.1.6 (2026-11)
- Barra de título desenhada pela app: botões da janela no topo direito e maximizar sem bordas pretas;
- Temas predefinidos viram cartões com as cinco cores dos botões;
- Ícones de mouse para esquerdo, meio, direito, X1, X2 e o ponto;
- Seletor de cores refeito: quadrado SV, matiz, alfa, HEX/RGB e amostras.

### 2.1.5 (2026-11)
- Os oito temas predefinidos voltaram (Floresta, Fruta e Macaron ficaram de fora no redesenho 2.1);
- Os campos hexadecimais são atualizados na hora ao escolher um tema ou uma cor.

### 2.1.4 (2026-11)
- O cartão de atualização passa a acompanhar na hora a troca de idioma da interface;
- O retângulo de foco pontilhado foi trocado por um contorno arredondado suave.

### 2.1.3 (2026-11)
- Corrigido o erro "falha no download" após o download completo na atualização integrada (o arquivo ainda estava aberto na verificação);
- A barra de progresso agora mostra o progresso real, com porcentagem e tamanho em uma linha separada;
- Corrigida a leitura de versão no caminho alternativo de verificação.

### 2.1.2 (2026-11)
- Corrigido o atraso do ponto do mouse em movimentos rápidos;
- Corrigido o fechamento inesperado ao abrir o seletor de cores; o campo hexadecimal não corta mais o texto;
- Novos ícones da barra lateral (aparência, silêncio, ondas e ponto); o do ponto mostra a cor atual em tempo real.

### 2.1.1 (2026-10)
- Interface reescrita: configurações em janela única, temas claro/escuro seguindo o sistema, 10 idiomas de interface;
- Renderização da onda refeita: animação por transformação de escala (quadros cheios em telas de alta frequência), antialiasing vetorial, duração e estilo de difusão ajustáveis;
- 8 temas de cores predefinidos, perfis claro e escuro independentes;
- Ocultação em tela cheia e silêncio por programa;
- Seletor de cores + hexadecimal; pausa pela bandeja; importar/exportar configurações;
- .NET Framework 4.7.2 → .NET 8 (arquivo único autocontido), instalador Inno Setup.

### 1.4.1 e anteriores
Veja as [versões do projeto original](https://github.com/cuiliang/clickshow/releases).

## Licença
Mesma licença do projeto original (ver LICENSE). Obrigado a [cuiliang](https://github.com/cuiliang) pelo ClickShow original.
