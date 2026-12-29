<h1 align="center">ClickShow++ — Effetti del clic per Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: un anello blu segue il trascinamento e si espande al rilascio"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | **Italiano**

[Scarica per Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Note di rilascio](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Segnala un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download e installazione

**Non sai quale file scegliere? Scarica il programma di installazione della versione completa.** Include già .NET. Se hai già installato [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0), Lite occupa meno spazio e offre le stesse funzioni.

| 3.4.0 · Windows x64 | Installer (.exe) | Portatile (.zip) |
| --- | :---: | :---: |
| Completa · .NET incluso | **[64,1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63,6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · senza .NET | [2,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **Il programma di installazione di Lite** verifica la presenza del runtime. Se non lo trova, fai clic su **Sì** per aprire la pagina di download. Installa il runtime e avvia di nuovo il programma di installazione di Lite.
- **Versione portatile:** estrai lo ZIP ed esegui `ClickShow.exe`. La versione installata e quella portatile usano lo stesso file di configurazione: `%APPDATA%\ClickShow\setting.json`.

Windows 10 (versione 1809 o successiva) o Windows 11 su PC x64.

## Primi passi

1. **Scegli gli effetti.** La guida iniziale propone quattro passaggi: stile (Classico o Bagliore), colori dell’interfaccia, dimensione e ritmo delle onde ed effetti facoltativi. Per ripeterla vai in **Generale → Configurazione → Esegui di nuovo la guida**.
2. **Prova i colori.** In **Aspetto**, passa il puntatore su una delle otto combinazioni di colori per vedere le onde dei cinque pulsanti. Fai clic per applicarla. Nell’anteprima in alto prova a fare clic, trascinare e girare la rotellina.
3. **Chiudi le impostazioni.** Gli effetti restano attivi. Fai clic con il pulsante destro sull’icona di ClickShow++ nell’area di notifica per riaprire le impostazioni o uscire.

> [!TIP]
> Anche se puoi saltare la guida e usare le impostazioni consigliate, ti suggerisco di provarla. La dimensione predefinita di **150** per le onde viene dal ClickShow originale. Scegli prima dimensione e velocità in base ai tuoi gusti. Potrai regolare il resto in seguito.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="Un anello argentato si stringe attorno al puntatore, lo segue brevemente e si allarga" width="100%"><br><strong>Alone luminoso (disattivato per impostazione predefinita)</strong><br>Attivalo in «Scene» e premi due volte il tasto Ctrl sinistro. Un anello argentato segue il puntatore. Se fai clic o tieni fermo il mouse per 6 secondi, l’anello si allarga e svanisce.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Fusione · Fioritura · Lente" width="100%"><br><strong>Eco del doppio clic (disattivata per impostazione predefinita)</strong><br>Scegli l’effetto del secondo clic in «Aspetto → Onda del clic». Da sinistra a destra: Fusione, Fioritura e Lente.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntatore mosso rapidamente si fonde in una scia luminosa e torna il cursore originale quando si ferma" width="100%"><br><strong>Scia ad alta velocità (disattivata per impostazione predefinita)</strong><br>I movimenti rapidi lasciano una scia luminosa. Se attivi la trasformazione del puntatore, il cursore si fonde con la scia e riprende la sua forma quando si ferma.</td>
</tr>
</table>

> Per ottenere il ritmo dei clic della demo scegli **Bagliore**, dimensione **150**, durata **550 ms** e **Decelerazione (naturale)**.
>
> ClickShow++ ha generato le GIF con movimenti e clic programmati. Le traiettorie e gli sfondi sono solo esempi.

Sugli schermi grandi prova «Oscura tutto lo schermo» (disattivato per impostazione predefinita). Si oscura solo lo schermo con il puntatore, tranne l’area dentro l’alone.

Per attivare l’alone luminoso puoi anche premere due volte il tasto Ctrl destro, scuotere il mouse o impostare una scorciatoia. Le quattro modalità si ispirano a [Find My Mouse di Microsoft PowerToys](https://learn.microsoft.com/it-it/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> Se PowerToys usa lo stesso gesto, i due anelli possono comparire insieme. Scegli gesti diversi o attiva la ricerca del puntatore in una sola app.

## Impostazioni utili

Cerca nelle impostazioni con <kbd>Ctrl+F</kbd> o <kbd>/</kbd>. Seleziona un risultato per passare alla voce corrispondente, che viene evidenziata per un istante.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-it-IT.png">
  <img src="docs/demo/settings-light-it-IT.png" width="100%" alt="Impostazioni dell’aspetto degli effetti del mouse in ClickShow++">
</picture>

> La schermata mostra lo sfondo a tinta unita della finestra inattiva. Sui PC Windows 11 compatibili con gli effetti di trasparenza attivi, Mica riprende i colori dello sfondo del desktop nella finestra attiva.

- **Mostra le tue azioni.** La scorciatoia predefinita <kbd>Ctrl+Alt+2</kbd> attiva la **Modalità presentazione**. Accanto al puntatore compaiono il pulsante premuto, i doppi clic, i trascinamenti e la direzione di scorrimento. Premi di nuovo la combinazione per ripristinare l’aspetto abituale.
- **Mostra gli effetti solo a te.** In «Scene», disattiva «Mostra gli effetti nelle schermate e nelle registrazioni dello schermo». Vedrai ancora gli effetti, ma le app compatibili non li acquisiranno. Serve Windows 10 versione 2004 o successiva.
- **Sospendi gli effetti.** Per impostazione predefinita, <kbd>Ctrl+Alt+1</kbd> attiva e disattiva tutti gli effetti. Per riattivarli automaticamente, scegli 10 o 30 minuti in **Scene → Silenzio temporaneo**.
- **Solo sullo schermo della presentazione.** Se usi più schermi, selezionali in **Scene → Schermi con effetti**. Puoi anche salvare un aspetto diverso per ogni app.
- **Un indicatore discreto.** Il **Punto adattivo** compare quando muovi il mouse, sfuma quando ti fermi e lascia spazio all’onda quando fai clic.
- **Profilo chiaro e scuro.** In **Profili → Segui il sistema**, scegli **Profilo chiaro** o **Profilo scuro** per modificare i colori dei pulsanti senza cambiare il tema di Windows. Lo stile Classico o Bagliore è comune a entrambi i profili. Anche le modifiche apportate nella guida alle onde e agli interruttori degli effetti valgono per entrambi.
- **Anteprima dei colori.** I campioni riflettono lo stile scelto. Il selettore conserva i colori confermati in «Usati di recente» fino alla chiusura dell’app. Nei menu di scorrimento e scia puoi vedere i campioni e usare il colore del pulsante sinistro.
- **Ripristino mirato.** Fai clic sul segno del valore predefinito di un cursore per ripristinare un valore, oppure ripristina una sola scheda. Dopo un’importazione o un ripristino completo hai 10 secondi per fare clic su **Annulla**.
- **Pulsanti laterali.** Nel disegno X2 è in alto e X1 in basso. Se i colori delle onde sono invertiti, scambia X1 e X2. Se il driver ha riassegnato un pulsante, registra il pulsante o la combinazione di tasti e salva una regola per l’app.
- **Eccezioni a schermo intero.** Puoi nascondere gli effetti a schermo intero, anche senza bordi, o nelle app selezionate. Per mantenerli visibili durante una presentazione, aggiungi l’app alle eccezioni.
- **Notifiche desktop.** In **Generale** puoi attivare o disattivare gli avvisi per aggiornamenti, pulsanti laterali non assegnati ed errori. Non compaiono a schermo intero o quando Windows blocca le notifiche. I messaggi nelle impostazioni restano visibili.
- **Individua la causa dei rallentamenti.** In «Generale → Diagnostica», attiva «Diagnostica dettagliata», riproduci il problema ed esporta il rapporto. La raccolta dura al massimo 5 minuti. Il rapporto resta sul dispositivo e non viene inviato automaticamente.

<details>
<summary>Compilare dal codice sorgente</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

Se i test vengono superati, troverai gli installer, gli ZIP portabili e le somme di controllo delle versioni completa e Lite in `release-assets/windows-*/packages/`. Il comando non firma né pubblica i file.

</details>

---

[Privacy](docs/privacy.md#english) (English / 中文)

Basato su [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), con [licenza MIT](LICENSE). Il movimento della scia e il rendering tramite campi di distanza si ispirano a [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licenza MIT e diritti d’autore di terze parti](ClickShow/THIRD-PARTY-NOTICES.txt)
