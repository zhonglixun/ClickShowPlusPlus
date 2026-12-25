<h1 align="center">ClickShow++ — Effetti del mouse per Windows</h1>
<p align="center"><strong>Feedback visivo curato per il mouse su Windows: onde per cinque pulsanti, anelli di pressione, indicatori di scorrimento, marcatori del puntatore e una scia opzionale.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="Demo degli effetti del mouse per Windows di ClickShow++: onde dei clic, anelli di pressione, indicatori di scorrimento e marcatori del puntatore"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | **Italiano**

**ClickShow++** aggiunge un tocco di colore ai clic, ai trascinamenti e allo scorrimento su Windows. Il puntatore rimane quello di sempre.

[Scarica per Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Note di rilascio](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Segnala un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Gli effetti in azione

> Le GIF sono state catturate dagli effetti nativi della versione 3.0.1 a velocità reale e ingrandite in modo uniforme per la leggibilità; sfondo e puntatore sono illustrativi. La scia ad alta velocità è disattivata per impostazione predefinita e si accende solo nella sua dimostrazione.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Onde di colori diversi per i cinque pulsanti del mouse" width="100%"><br><strong>Cinque pulsanti, cinque colori.</strong> Scegli un colore per ogni pulsante, passa l’intero set tra «Bagliore» e «Classico» oppure parti da una delle otto palette.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="L’anello segue il puntatore durante il trascinamento e si allarga al rilascio" width="100%"><br><strong>Tieni premuto e trascina.</strong> L’anello segue il puntatore e pulsa dolcemente, poi si apre con lo stile scelto al rilascio. Puoi disattivare il respiro o nasconderlo durante la selezione del testo.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicatori direzionali che compaiono sopra e sotto il puntatore durante lo scorrimento" width="100%"><br><strong>Direzione di scorrimento.</strong> Scegli lo stile sobrio «Spinta» o «Doppio arco». Gli avvisi su e giù compaiono sopra e sotto il puntatore, con colore, partenza e percorso regolabili.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un indicatore colorato segue il puntatore" width="100%"><br><strong>Tieni d’occhio il puntatore.</strong> Scegli separatamente il marcatore pieno o vuoto e l’effetto luminoso, poi regola colore e dimensione. Puoi nascondere gli effetti a schermo intero o nelle app selezionate.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntatore mosso rapidamente si fonde in una scia luminosa e torna il cursore originale quando si ferma" width="100%"><br><strong>Scia ad alta velocità e trasformazione del cursore (opzionale, disattivata per impostazione predefinita).</strong> Muovendo il mouse rapidamente, il puntatore si fonde in una scia di luce; fermandoti, ricompare il cursore originale di Windows. Attivala e regolala nelle impostazioni. Gli algoritmi di movimento e scia si ispirano a <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> di lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">Licenza MIT e copyright</a></td>
</tr>
</table>

## Personalizza gli effetti

Il profilo chiaro e quello scuro si alternano in base al tema di Windows. Prova ogni effetto direttamente nelle impostazioni. Quando chiudi la finestra, ClickShow++ rimane attivo nell’area di notifica. Per uscire, fai clic con il pulsante destro sull’icona e scegli «Esci».

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-it-IT.png"><img src="docs/demo/settings-light-it-IT.png" width="100%" alt="Impostazioni dell’aspetto degli effetti del mouse in ClickShow++"></picture>

## Installazione

Windows 10 dalla versione 1809 in poi o Windows 11 · x64. **Se hai dubbi, scegli il programma di installazione.** Per la versione portatile, estrai l’archivio e avvia l’app. Entrambe le versioni condividono il file di configurazione `%APPDATA%\ClickShow\setting.json`.

| Versione stabile 3.1.0 | Programma di installazione | Portatile |
| --- | --- | --- |
| Completa · .NET incluso | [63,9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0.exe) | [63,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0.zip) |
| Lite · richiede [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0-lite.exe) | [403 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0-lite.zip) |

<details>
<summary>Compilare dal codice sorgente</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Compila `installer/ClickShow.iss` con Inno Setup per creare il programma di installazione.

</details>

Basato su [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ aggiunge feedback di pressione prolungata e scorrimento, silenziamento per app, profili chiaro e scuro, effetti «Classico» e «Bagliore» intercambiabili e una scia opzionale del cursore. [MIT](LICENSE).
