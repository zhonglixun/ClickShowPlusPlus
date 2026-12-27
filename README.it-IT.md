<h1 align="center">ClickShow++ — Effetti dei clic e puntatore in evidenza su Windows</h1>
<p align="center"><strong>Durante una registrazione o una presentazione, le onde indicano dove fai clic, l’anello segue il trascinamento e le frecce mostrano la direzione di scorrimento.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: un anello blu segue il trascinamento e si espande al rilascio"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | **Italiano**

[Scarica per Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Note di rilascio](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Segnala un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download e installazione

Windows 10 (versione 1809 o successiva) o Windows 11 su PC x64. **Per iniziare, scegli il programma di installazione della versione completa.** Include già .NET. Per la versione portatile, estrai lo ZIP e avvia `ClickShow.exe`. Entrambe usano `%APPDATA%\ClickShow\setting.json`.

| Versione stabile 3.2.0 | Programma di installazione | Portatile |
| --- | --- | --- |
| Completa · .NET incluso | [64,0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · richiede [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Primi passi

1. **Apri le impostazioni.** Se è la prima volta che usi l’app, vedrai una guida in quattro passaggi: Classico o Bagliore, tema e colore principale dell’interfaccia, dimensione e ritmo delle onde, effetti facoltativi. Puoi saltarla e usare le impostazioni consigliate. Per ripeterla, vai in **Generale → Configurazione → Esegui di nuovo la guida**.
2. **Prova i colori.** In **Aspetto**, passa il puntatore su una delle otto combinazioni di colori per vedere le onde dei cinque pulsanti. Fai clic per applicarla. Nell’anteprima in alto prova a fare clic, trascinare e girare la rotellina.
3. **Chiudi le impostazioni.** Gli effetti restano attivi. Fai clic con il pulsante destro sull’icona di ClickShow++ nell’area di notifica per riaprire le impostazioni o uscire.

## Gli effetti del mouse in azione

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Onde di colori diversi per i cinque pulsanti del mouse" width="100%"><br><strong>Cinque pulsanti, cinque colori</strong><br>Assegna un colore diverso ai pulsanti sinistro, centrale, destro e laterali X1 e X2. Chi guarda capisce subito quale hai premuto.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="L’anello segue il puntatore durante il trascinamento e si allarga al rilascio" width="100%"><br><strong>Pressione e trascinamento</strong><br>Quando trascini rapidamente una finestra, l’anello segue più da vicino il puntatore e si allarga dove rilasci il pulsante. Puoi disattivare l’inerzia o nascondere l’anello mentre selezioni il testo.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicatori direzionali che compaiono sopra e sotto il puntatore durante lo scorrimento" width="100%"><br><strong>Direzione di scorrimento</strong><br>Scegli «Spinta lieve» o «Doppio arco». Puoi regolare separatamente i punti di partenza delle frecce verso l’alto e verso il basso. La distanza percorsa è comune.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un indicatore colorato segue il puntatore" width="100%"><br><strong>Puntatore in evidenza</strong><br>Scegli un cerchio pieno o solo il contorno. Regola dimensioni, colore e bagliore per far risaltare il puntatore sullo sfondo.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntatore mosso rapidamente si fonde in una scia luminosa e torna il cursore originale quando si ferma" width="100%"><br><strong>Scia ad alta velocità</strong><br>I movimenti rapidi lasciano una scia luminosa. Se attivi la trasformazione del puntatore, il cursore si fonde con la scia e riprende la sua forma quando si ferma.</td>
</tr>
</table>

> Le sei GIF sono generate dal motore di rendering nativo di ClickShow++ 3.2.0 con traiettorie definite da script e sfondi illustrativi. Per le onde dei cinque pulsanti: dimensione **150**, durata **550 ms**, **Decelerazione (naturale)**. **La scia è disattivata per impostazione predefinita.**

## Impostazioni utili

Nelle impostazioni, premi <kbd>Ctrl+F</kbd> e cerca «scorrimento». Seleziona un risultato con ↑ o ↓ e premi <kbd>Invio</kbd> per raggiungere l’opzione, che viene evidenziata per qualche istante.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-it-IT.png"><img src="docs/demo/settings-light-it-IT.png" width="100%" alt="Impostazioni dell’aspetto degli effetti del mouse in ClickShow++"></picture>

> La schermata mostra lo sfondo a tinta unita della finestra inattiva. Sui PC Windows 11 compatibili con gli effetti di trasparenza attivi, Mica riprende i colori dello sfondo del desktop nella finestra attiva.

- **Profilo chiaro e scuro.** In **Profili → Segui il sistema**, scegli **Profilo chiaro** o **Profilo scuro** per modificare i colori dei pulsanti senza cambiare il tema di Windows. Lo stile Classico o Bagliore è comune a entrambi i profili. Anche le modifiche apportate nella guida alle onde e agli interruttori degli effetti valgono per entrambi.
- **Anteprima dei colori.** I campioni riflettono lo stile scelto. Il selettore conserva i colori confermati in «Usati di recente» fino alla chiusura dell’app. Nei menu di scorrimento e scia puoi vedere i campioni e usare il colore del pulsante sinistro.
- **Ripristino mirato.** Fai clic sul segno del valore predefinito di un cursore per ripristinare un valore, oppure ripristina una sola scheda. Dopo un’importazione o un ripristino completo hai 10 secondi per fare clic su **Annulla**.
- **Pulsanti laterali.** Nel disegno X2 è in alto e X1 in basso. Se i colori delle onde sono invertiti, scambia X1 e X2. Se il driver ha riassegnato un pulsante, registra il pulsante o la combinazione di tasti e salva una regola per l’app.
- **Eccezioni a schermo intero.** Puoi nascondere gli effetti a schermo intero, anche senza bordi, o nelle app selezionate. Per mantenerli visibili durante una presentazione, aggiungi l’app alle eccezioni.
- **Notifiche desktop.** In **Generale** puoi attivare o disattivare gli avvisi per aggiornamenti, pulsanti laterali non assegnati ed errori. Non compaiono a schermo intero o quando Windows blocca le notifiche. I messaggi nelle impostazioni restano visibili.

<details>
<summary>Compilare dal codice sorgente</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Compila `installer/ClickShow.iss` con Inno Setup per creare il programma di installazione.

</details>

---

Basato su [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), con [licenza MIT](LICENSE). Il movimento della scia e il rendering tramite campi di distanza si ispirano a [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licenza MIT e diritti d’autore di terze parti](ClickShow/THIRD-PARTY-NOTICES.txt)
