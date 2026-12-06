[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | **Italiano**

# ClickShow++ 2.7.1

Abbellitore di clic del mouse per Windows. Ogni clic sinistro, centrale, destro, X1 e X2 diffonde un'onda colorata proprio accanto al cursore.

![Demo onde](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Tema chiaro">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Tema scuro">
</p>

> Riscrittura moderna di [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (basata su 1.4.1). Grazie all'autore originale. Interfaccia e funzioni completamente riscritte; solo Windows 10/11.

## Rispetto all’originale

Non è solo un restyling. Rispetto a ClickShow 1.4.1, le principali migliorie visibili sono:

- Interfaccia completa Windows 11 Fluent Design / Mica con 10 lingue;
- Colori per pulsante, profili chiaro/scuro, 8 temi e selettore colori Fluent;
- Feedback di pressione/trascinamento, 5 curve di diffusione, durata regolabile e frame rate adattivo;
- Silenzio a schermo intero e per programma, punto del mouse, controlli della tray e avvio automatico;
- Aggiornamenti integrati, import/export, installer/portable e DPI Per-Monitor V2.

## Funzioni

### Onda del clic
- Colore e attivazione indipendenti per i cinque pulsanti (sinistro/centrale/destro/X1/X2), con selettore colori e input esadecimale;
- **8 temi colore predefiniti**: Classico / Notte al neon / Caramella / Oceano / Tramonto / Foresta / Frutti di bosco / Macaron — applicazione con un clic;


- **Durata dell'animazione** regolabile da 200 a 600 ms;
- **Frequenza fotogrammi**: segui automaticamente il monitor attuale o blocca a 30 / 60 / 90 / 120 fps;
- **Feedback pressione**: un anello pulsante segue il cursore durante pressione o trascinamento, poi si espande al rilascio;
- **5 stili di diffusione**: lineare / decelerazione (naturale) / forte decelerazione (acqua) / leggero rimbalzo / elastico;
- Anteprima a doppio sfondo: prova l'effetto su scene chiare e scure all'istante.

### Feedback di scorrimento
- Mostra la direzione accanto al cursore durante lo scorrimento, con regolazione dei punti di partenza su/giù e della corsa comune;
- Include un'anteprima rallentata dell'animazione reale per la messa a punto.

### Profili chiaro e scuro
Le apparenze chiara e scura sono salvate separatamente (dimensione, colori, durata, stile); seguono automaticamente il tema di sistema oppure si fissano su uno.

### Punto del mouse
Indicatore circolare che segue il cursore, con dimensione e colore regolabili e attivazione indipendente.

### Silenzia
- **Nascondi a schermo intero**: nessun effetto quando la finestra in primo piano riempie lo schermo — giochi e video restano puliti;
- **Silenzia per programma**: aggiungi programmi (digita, sfoglia o cattura il primo piano) per nascondere sempre l'effetto mentre sono in primo piano.

### Lingua dell'interfaccia
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Segue la lingua di sistema al primo avvio; modificabile nelle impostazioni.

### Vassoio
- Clic sinistro sull'icona del vassoio per aprire le impostazioni;
- Menu contestuale: apri impostazioni / mostra onde / punto del cursore / esci;
- Onde e punto del cursore si attivano o disattivano subito senza modificare la configurazione.

## Requisiti di sistema

Windows 10 1809+ o Windows 11 (x64). Runtime incluso — **nessuna installazione di .NET necessaria**.

## Installazione

**Scegli la versione**: `ClickShow-Setup-2.7.1.exe` include il runtime .NET (~63 MB) e funziona su qualsiasi Windows 10/11; `ClickShow-Setup-2.7.1-lite.exe` pesa solo ~2.3 MB ma **richiede .NET 8 Desktop Runtime (x64)**, altrimenti l'app non si avvia (il programma di installazione lo rileva e propone il download). In dubbio, usa la completa.

Anche i portatili sono due: `ClickShowPlusPlus-Portable-2.7.1.zip` (completo, ~63 MB) e `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (Lite, ~0,26 MB, stesso requisito).

1. Scarica ClickShow-Setup-2.7.1.exe dalla pagina Releases di questo repository;
2. Esegui la procedura guidata: percorso di installazione personalizzato (la radice di un'unità riceve automaticamente una cartella); scorciatoie opzionali su desktop e menu Start;
3. Se una versione precedente è in esecuzione, il programma di installazione chiederà di chiuderla.

Versione portatile: scarica ClickShowPlusPlus-Portable-2.7.1.zip, estrai ed esegui — senza installazione; le impostazioni vivono in %APPDATA%/ClickShow.

## Aggiornamento dalla 1.x

- Le vecchie impostazioni (`Documenti/ClickShow.setting`) migrano automaticamente al primo avvio in `%APPDATA%/ClickShow/setting.json` — colori e opzioni conservati;
- I profili chiaro e scuro iniziano come copie identiche;
- Reinstallare sopra mantiene tutte le impostazioni e la voce di avvio automatico.

## Compilazione

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Programma di installazione: compila `installer/ClickShow.iss` con [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## Domande frequenti

- **Nessuna onda a schermo intero?** Il "nascondi a schermo intero" sta facendo il suo lavoro — disattivalo nelle impostazioni;
- **"Pausa onda" nel vassoio è grigia?** L'hook del mouse non è stato installato (raro) — riavvia l'applicazione;
- **Voce di avvio automatico rotta dopo la disinstallazione?** Il programma di disinstallazione pulisce automaticamente la voce del registro.

## Cronologia versioni

### 2.7.1 (2026-12)
- Corretta la respirazione dell'anello di pressione che si fermava dopo un solo ciclo;
- Dimensione, tratto e opacità della respirazione unificati tra anteprima ed effetto reale; l'anello torna al 55% iniziale e resta leggermente più spesso;
- Corretto il ridimensionamento dell'anello quando si passa tra monitor con DPI diversi, con nuovi test DPI e respirazione.

### 2.7.0 (2026-12)
- Il runtime in background è separato dalla finestra delle impostazioni: l'avvio silenzioso nella barra delle applicazioni è più rapido e usa meno risorse inattive;
- Onde di clic, anello di pressione, punto del mouse e feedback di scorrimento ora usano superfici native, con un inseguimento più fluido sugli schermi ad alta frequenza;
- Le impostazioni usano salvataggi atomici con backup e il controllo aggiornamenti include timeout, annullamento, scelta dell'edizione e verifica SHA-256;
- Aggiunti test automatici, log diagnostici e gestione globale delle eccezioni per migliorare stabilità e manutenzione.

### 2.6.2 (2026-12)
- Corretta la finestra delle impostazioni completamente bianca introdotta nella 2.6.1;
- L'integrazione tray WinForms/WPF è stata sostituita con un TaskbarIcon WPF dedicato, mantenendo il menu Fluent e migliorando il primo clic destro, le notifiche e il ripristino dopo il riavvio della barra delle applicazioni.

### 2.6.1 (2026-12)
- Corretto l'aggiornamento ripetuto o lo sfarfallio delle icone di notifica quando il feedback della rotella viene attivato sulla barra delle applicazioni o nell'area di notifica;
- Il primo clic destro sull'icona della barra delle applicazioni dopo un avvio silenzioso ora risponde correttamente.

### 2.6.0 (2026-12)
- Aggiunto un colore d'accento personalizzato accanto agli otto preset, applicato subito a tutta l'interfaccia;
- Il colore del feedback della rotella può ora seguire qualsiasi pulsante del mouse o usare un colore personalizzato;
- Il feedback della rotella è attivo per impostazione predefinita nelle nuove installazioni; le configurazioni esistenti mantengono lo stato precedente;
- Tracciamento del puntatore rielaborato per restare fluido durante i movimenti rapidi, senza tremolii, scie o indicatori residui;
- Migliorata la compatibilità di importazione/esportazione e la copertura delle dieci lingue.

### 2.5.0 (2026-12)
- Feedback di direzione della rotella con inizi regolabili, corsa comune e anteprima dell'animazione reale;
- Icone delle app nell'elenco silenzia e indicatori predefiniti sui cursori;
- Barra di scorrimento statica più discreta e migliore adattamento di finestre strette, testi e traduzioni.

### 2.4.0 (2026-12)
- Avvisi proattivi di aggiornamento tramite notifica nell’area di notifica, indicatore nella navigazione e menu dell’area di notifica;
- Otto palette di accento e modalità interfaccia Sistema / Chiaro / Scuro;
- Ombre e stati più coerenti per schede, controlli segmentati, interruttori, campioni e menu, con un unico font di sistema;
- Selettore colore, esportazione con timestamp e ciclo di vita dell’anello di pressione migliorati.

### 2.3.0 (2026-12)
- Feedback di pressione/trascinamento con respiro opzionale e occultamento durante la selezione testo;
- Scelta Automatico / 30 / 60 / 90 / 120 fps con adattamento per monitor;
- Animazioni di anteprima spostate su un livello di composizione isolato;
- Corretti chiusura dalla tray, riapertura dell’istanza singola e perdite di sottoscrizioni.

### 2.2.0 (2026-11)
- Interfaccia impostazioni ricostruita con Fluent Design / Mica di Windows 11 e superficie continua per barra del titolo, navigazione e contenuto.
- Ridisegnati controlli segmentati, interruttori, slider, righe colore, temi predefiniti e menu della barra delle applicazioni.
- Selettore colori riprogettato con tastiera, anteprima trasparenza e validazione chiara.
- Verificati tutti i 10 linguaggi e i layout adattivi, eliminando testi tagliati.
- Supporto DPI Per-Monitor V2 e rendering chiaro/scuro rifinito.

### 2.1.8 (2026-11)
- Angoli arrotondati con bordo da 1 px, coerente con le schede;
- La scheda «Personalizzato» mostra i cinque colori attuali;
- Il pulsante di aggiornamento diventa a colore d'accento solo se c'è una nuova versione.

### 2.1.7 (2026-11)
- Icone del mouse complete con il tasto evidenziato; X1/X2 usano i due tasti laterali sinistri;
- Il punto usa un'icona circolare con il colore attuale;
- La scheda «Personalizzato» mostra i cinque colori attuali in tempo reale;
- Rimossi i pulsanti «Chiudi» ridondanti nelle pagine.

### 2.1.6 (2026-11)
- Barra del titolo disegnata dall'app: pulsanti integrati in alto a destra, ingrandimento senza bordi neri;
- Temi predefiniti come schede con i cinque colori dei tasti;
- Icone del mouse per sinistro, centrale, destro, X1, X2 e il punto;
- Selettore colore rifatto: quadrato SV, tonalità, alfa, HEX/RGB e campioni.

### 2.1.5 (2026-11)
- Ripristinati tutti e otto i temi (Foresta, Frutti di bosco e Macaron erano spariti nella revisione 2.1);
- I campi esadecimali si aggiornano subito dopo la scelta di un tema o di un colore.

### 2.1.4 (2026-11)
- La scheda di aggiornamento segue subito il cambio di lingua dell'interfaccia;
- Il rettangolo di focus tratteggiato è stato sostituito da un contorno arrotondato morbido.

### 2.1.3 (2026-11)
- Corretto l'errore "download non riuscito" dopo il download completo nell'aggiornamento integrato (il file era ancora aperto durante la verifica);
- La barra di avanzamento ora mostra il progresso reale, con percentuale e dimensione su una riga separata;
- Corretta l'analisi della versione nel percorso alternativo di controllo.

### 2.1.2 (2026-11)
- Corretto il ritardo del punto del mouse nei movimenti rapidi;
- Corretto l'arresto anomalo all'apertura del selettore colore; il campo esadecimale non viene più tagliato;
- Nuove icone della barra laterale (aspetto, silenzio, onde, punto); quella del punto mostra il colore attuale in tempo reale.

### 2.1.1 (2026-10)
- Interfaccia completamente riscritta: impostazioni a finestra singola, temi chiaro/scuro che seguono il sistema, 10 lingue dell'interfaccia;
- Rendering dell'onda rifatto: animazione a trasformazione di scala (frequenza frame completa sui display ad alta frequenza), antialiasing vettoriale, durata e stili di diffusione regolabili;
- 8 temi colore predefiniti, profili chiaro e scuro indipendenti;
- Nascondi a schermo intero e silenzia per programma;
- Selettore colori + input esadecimale; pausa dal vassoio; importazione/esportazione delle impostazioni;
- .NET Framework 4.7.2 → .NET 8 (singolo file autonomo), programma di installazione Inno Setup.

### 1.4.1 e precedenti
Vedi le [versioni del progetto originale](https://github.com/cuiliang/clickshow/releases).

## Licenza
Stessa licenza del progetto originale (vedi LICENSE). Grazie a [cuiliang](https://github.com/cuiliang) per il ClickShow originale.
