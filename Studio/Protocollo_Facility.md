# Facility · Stato del progetto e protocollo di valutazione

> Nota versione 0.3.0: il documento seguente descrive il protocollo della 0.2.0. La nuova interfaccia del gioco non espone più la scorciatoia T. Il codice e i collaudi tecnici sono conservati per lo sviluppo; per una raccolta manuale usare una build di ricerca dedicata e congelata. La 0.2.0 precedente resta disponibile nella cartella Aggiornamento_2026-11-22.

## Che cosa presentiamo all’esame?

Una persona esplora un impianto industriale in cuffia e ripristina tre dispositivi seguendone i segnali. La partita completa dimostra come suono, movimento e stato della scena interagiscano. Una modalità separata, avviata con T, ripete un singolo compito in condizioni controllate. Questa separazione consente di mostrare il gioco completo e di formulare una conclusione verificabile su un suo meccanismo preciso.

## Che cosa è cambiato e come si collega al corso?

| Ambito | Dal primo prototipo alla versione attuale | Concetto che possiamo spiegare o dimostrare |
|---|---|---|
| Navigazione | Dai tre reparti progressivi al percorso ad anello attraverso officina e ventilazione, con un vero bivio nella sala pompe | Localizzare una sorgente ha una conseguenza osservabile sulla scelta del percorso |
| Movimento e passi | Otto varianti mescolate senza ripetizione immediata, ora con corsa attivabile, impatti più marcati e strati diversi su griglia e lamiera | Shuffling, variazione del pitch, cadenza dipendente dalla distanza percorsa e layering |
| Ambiente | Due strati ambientali legati all’avanzamento, più ventola, pompe e generatore che cambiano movimento, illuminazione e suono dopo il ripristino | Loop, eventi, parametri e sincronizzazione audiovisiva |
| Ostacoli | Controllo della linea diretta, filtro e attenuazione FMOD; serranda delle pompe socchiudibile | Un modello semplificato di occlusione e la transizione fra due stati |
| Acustica | Spazializzazione Meta XR dei segnali e riverbero parametrico FMOD diverso tra corridoio e sala pompe | Direzione, distanza, suono diretto, componente riverberata |
| Distrazione | Colpo occasionale lungo la tubatura; nella prova, presenza/assenza controllata, stesso campione, sezione, guadagno e soglia spaziale | Variabilità nella partita e controllo dello stimolo nell’esperimento |
| Valutazione | Otto ricerche per persona, traiettorie, esiti, tempi, prima svolta e questionario | Misure comportamentali e soggettive, confronto entro partecipante |

Le lezioni locali del 2 e 7 ottobre 2026 sostengono la parte su campioni e middleware. Il materiale locale del 19 novembre 2025 sostiene il collegamento con l’auralizzazione. La bozza al docente prospettava Meta XR Reflections e un modello shoebox. La build attuale usa il processore parametrico FMOD per le stanze. La scelta casuale dei colpi lungo il tubo è implementata in Unity, la riproduzione spaziale in FMOD. Annotare questi dettagli nella relazione. Per eventuali affermazioni su registrazioni originali, durate diverse dei loop o crossfade, controllare i singoli asset e riportarne provenienza e impostazioni. Il docente ha suggerito la validazione con utenti; il confronto A/B è una scelta degli autori.

## Che cosa sappiamo già?

I rapporti ricevuti con la consegna, conservati in Archivio_ripresa/rapporti-ricevuti, registrano 64 controlli del livello, 24 dell’audio e quattro ricerche simulate. L’aggiornamento successivo della corsa con Spazio ha un controllo specifico dell’input. La navigabilità dell’anello e l’intero percorso di ripristino sono stati verificati nell’Editor. È disponibile una build Mac Apple Silicon; serve ancora il collaudo sul secondo Mac e con persone che non conoscano la mappa.

Alla posizione iniziale i livelli RMS delle due condizioni differiscono di 0,13 dB a sinistra e 0,09 dB a destra nel rapporto conservato. Il segno della differenza sinistra-destra è coerente con il lato della pompa in entrambe le condizioni. Lo stereo produce una separazione di livello più marcata in quel punto. Intensità RMS e lateralità tecnica non predicono da sole la prestazione umana. Con lo stesso impulso, l’energia tardiva normalizzata tra 80 e 500 ms è 12,02 dB più alta nel processore della sala pompe. Questa è una misura dei due preset, distinta da una misura del tempo di riverberazione o da un giudizio percettivo.

## Qual è la domanda principale?

**RQ1. Con cuffie stereo, nella sala pompe di Facility, cambia la distanza percorsa per raggiungere il dispositivo nascosto usando Meta XR binaurale invece della panoramica stereo?**

Prima dei dati, l’ipotesi progettuale è un percorso più corto con Meta XR. Si raccolgono e si riportano anche effetti nulli o di segno opposto. La misura primaria sono i metri effettivamente percorsi: il software li registra a ogni aggiornamento e salva anche la traiettoria planare a circa 10 Hz. La stessa persona affronta entrambi i lati in entrambe le modalità. Il confronto per lato compensa possibili asimmetrie della scena. La distanza minima navigabile è superflua per questa misura appaiata e attualmente non viene registrata.

**RQ2, secondaria. Cambiano prima svolta corretta, successo entro 90 secondi e tempo di raggiungimento?** Il tempo comprende anche mira e interazione. La prima svolta indica il primo attraversamento della soglia nel ramo, non il primo movimento della testa. I tentativi falliti di E sono un indizio di difficoltà d’interazione. Non sommare queste variabili in un punteggio arbitrario.

**Domanda descrittiva. Come viene percepita l’esperienza complessiva?** Il questionario finale registra su scala 1–5 chiarezza della direzione, chiarezza della distanza, cambiamento acustico e coinvolgimento. Riportare conteggi per categoria e mediana di ciascuna domanda. Non attribuire la valutazione finale a una singola modalità. Se interessa una preferenza A/B, definire prima del reclutamento una domanda dopo ciascuna prova e aggiornare il protocollo.

## Protocollo aggiornato il 22 novembre 2026

La modalità T usa ora otto combinazioni entro partecipante: rendering (Meta XR / stereo), presenza del colpo (sì / no), lato del bersaglio (sinistra / destra). Ogni combinazione appare una volta. Otto ordini ruotano sul singolo Mac, con un contatore separato dalla versione precedente. Attraverso un ciclo di otto sessioni ogni condizione occupa ogni posizione una volta e ogni coppia ordinata di condizioni compare una volta in successione. Non ci sono più di due bersagli consecutivi dallo stesso lato. Questo riduce i blocchi prevedibili; apprendimento della mappa e affaticamento restano possibili. Due Mac richiedono coordinamento degli ordini, oppure una sola postazione per tutta la raccolta.

Il colpo rimane dalla tubatura destra, sezione 1: X=3,65, Y=2,9, Z=7,5. Nelle quattro condizioni con colpo si attiva al primo aggiornamento in cui il giocatore supera Z=5,5, prima della soglia del bivio a Z=7,3. Nelle altre quattro non viene riprodotto. La soglia spaziale sostituisce i tre secondi fissi della vecchia versione. Sezione, campione e guadagno sono identici fra renderer. La relazione colpo/bersaglio è concorde a destra e opposta a sinistra: riportare i risultati per lato, senza interpretare un effetto generale del distrattore come indipendente dalla sua posizione.

Ogni JSON e il questionario dichiarano protocollo `pump-2x2x2-v2`, versione 2, numero atteso di prove e ordine assegnato. I JSON delle ricerche aggiungono condizione, presenza prevista, lato e relazione del colpo, istante della prima svolta e indicatore `pipeBeforeFirstSide`. Quest'ultimo segnala se il colpo è stato effettivamente riprodotto prima della scelta; non dimostra che sia stato udito. I dati vecchi senza versione restano leggibili come `legacy-4` e vengono analizzati separatamente. Non si combinano le due versioni nel medesimo effetto medio.

Restano necessari il collaudo sul secondo Mac e un pilota in cuffia. I file di prova automatica sono sintetici e non costituiscono risultati con partecipanti. PDF, DOCX e ZIP ricevuti descrivono la versione precedente e sono conservati come documentazione storica. La modalità T continua a salvare soltanto in locale: l'invio remoto della partita normale è un flusso distinto.

## Come si svolge la raccolta?

1. **Collaudo con i due autori.** Aprire lo ZIP su entrambi i Mac. Verificare canali L/R delle cuffie, assenza di doppia spazializzazione di sistema, comandi, apertura/chiusura del gioco, tre ripristini, ingresso attraverso l’officina, sprint, pavimenti, serranda e riavvio. Nella prova verificare otto JSON più il questionario e fare una sessione interrotta. Per l’occlusione confrontare una registrazione dello stesso segnale con linea libera e con ostacolo, a posizione e guadagno fissati. Ripetere vicino/lontano per l’attenuazione. Conservare versione della build, cuffie, dispositivo e impostazioni. 
2. **Pilota con 3–4 persone nuove**, numero operativo suggerito. Usare la stessa postazione e un volume confortevole fissato prima di T. Insegnare WASD, mouse ed E fuori dalla sala pompe. Istruzione identica per tutti: «Trova il quadro che emette il suono e attivalo con E». Verificare dal punto di vista del giocatore che il bersaglio non sia visivamente distinguibile prima della scelta, che i livelli siano udibili e che il ricercatore non suggerisca la direzione. Separare i dati del pilota da quelli definitivi.
3. **Congelare build, metrica e regole.** Se il pilota suggerisce modifiche a volume, lati o UI, applicarle e ripetere il controllo prima del campione principale. Definire il numero di partecipanti prima della raccolta. Per uno studio confermativo serve un dimensionamento basato sulla minima differenza utile in metri e sulla variabilità delle differenze appaiate. Con pochi volontari presentare il lavoro come studio esplorativo, motivando la numerosità e mostrando l’incertezza.
4. **Una sessione anonima per partecipante.** Consenso alla raccolta di traiettoria e risposte, facoltà di interrompere, nessun nome nei file. Annotare separatamente sessioni di tutorial, ripetizioni, problemi tecnici, esperienza con giochi in prima persona e familiarità con cuffie/spazializzazione se raccolte. I file possono essere anonimizzati per analisi utilizzando l’ID casuale già generato dal gioco.
5. **Usabilità del gioco completo.** Dopo T far giocare liberamente e annotare scoperta dell’officina, uso spontaneo dell’ascolto alla porta, punti di blocco e comprensione dei ripristini. Tenere queste osservazioni distinte dal confronto controllato. Svolgerle dopo T evita di insegnare prima il bivio.

## Come calcoliamo e interpretiamo i risultati?

Per ciascun partecipante con otto successi calcolare i metri Meta meno stereo a parità di lato e presenza del colpo, poi la media dei quattro contrasti. La media tra persone stima la differenza nel sottogruppo che riesce in tutte le otto condizioni. Per la vecchia versione il contrasto usa soltanto i due lati e viene riportato separatamente. Mostrare i valori individuali, il numero di persone incluse e la dispersione. L’unità indipendente è il partecipante; otto prove della stessa persona non equivalgono a otto partecipanti.

Riportare sempre per modalità successi, timeout, interruzioni e guasti. Una persona che si ferma presto può percorrere pochi metri senza aver raggiunto il bersaglio. L’analisi primaria sulle sessioni complete seleziona i partecipanti che riescono in tutte le prove: se molti vengono esclusi o i timeout si concentrano in una condizione, dare priorità alla descrizione di successo e fallimenti e ridimensionare l’interpretazione della distanza. Riportare i tempi delle riuscite con il relativo denominatore; analizzare separatamente le prove censurate a 90 s se il tempo diventa l’esito principale. Per le traiettorie usare la stessa scala e rappresentare anche il bersaglio e il punto di partenza.

Come esiti secondari esplorativi lo script calcola la differenza di metri con colpo meno senza colpo, mediata per renderer e lato, e l’interazione: (Meta meno stereo con colpo) meno (Meta meno stereo senza colpo). Questi contrasti richiedono otto ricerche riuscite. Segnala inoltre colpi previsti tardivi, assenti o senza una prima svolta registrata: decidere le eventuali esclusioni dopo il pilota e prima dei dati definitivi, senza selezionare a posteriori il risultato favorevole.

Lo script incluso accetta una o più cartelle di JSON, riconosce duplicati identici e interrompe l’analisi per duplicati discordanti. Assume una sessione per partecipante; selezionare le sessioni ammissibili prima di eseguirlo. Produce un CSV per sessione e un riepilogo descrittivo. L’intervallo bootstrap esplorativo ricampiona persone/sessioni complete. Con pochissimi partecipanti può essere instabile. Le risposte soggettive e le traiettorie rimangono nei JSON originali.

```sh
python3 Studio/analizza_prove.py "$HOME/Library/Application Support/DefaultCompany/horror-audio/ProvePompa" > risultati.csv
```

Un valore negativo è compatibile con percorsi più brevi con Meta in questa sala; uno positivo con percorsi più brevi in stereo. Un intervallo ampio o che include zero lascia aperte diverse spiegazioni. Per affermare equivalenza occorrerebbero un margine stabilito prima e un’analisi dedicata. È possibile che entrambe le modalità bastino per distinguere destra e sinistra, lasciando poco margine di miglioramento. La prova riguarda due bersagli laterali, HRTF generica, cuffie e una mappa. Non consente conclusioni su localizzazione verticale, errori fronte/retro, vantaggi universali del binaurale o superiorità dell’intero gioco horror.

## Fonti e relazione

Il compito di raggiungimento e le misure di distanza e tempo si ispirano a Geronazzo, Avanzini e Fontana. Il loro apparato comprendeva un modello acustico tubolare e condizioni con HRTF personalizzate. Facility riprende la metodologia del bersaglio sonoro in un’altra scena e con altri renderer. [Articolo originale](https://avanzini.di.unimi.it/downloads/publications/geronazzo_jmui16.pdf)

Le slide locali sulle modalità d’esame indicano report scientifico in formato IEEE A4, otto pagine, e discussione orale. Struttura proposta: problema e RQ; corso e ricerca precedente; implementazione; protocollo e criteri di analisi; misure tecniche; risultati utenti; discussione dei limiti. I risultati utenti restano aperti fino alla raccolta.

## Come osservare una sessione

Avviare Monitoraggio.command sul Mac che esegue il gioco e poi la prova con T. Tenere il monitor fuori dalla vista del partecipante: contiene l'esito della svolta e i CSV indicano il lato attivo e la condizione. Prima di cominciare spiegare che vengono salvati posizione, orientamento virtuale, interazioni e risposte. Controllare sul Mac le cuffie selezionate, l’ascolto a sinistra e a destra e il volume confortevole. Il monitor non usa il microfono.

La sottocartella Monitoraggio contiene due CSV per sessione. La cronologia cresce durante la prova e comprende evento, orario UTC, secondi attivi, metri, posizione X/Z, rotazione orizzontale della visuale, occlusione della pompa e due valori RMS. I campioni sono acquisiti a circa 10 Hz. RMS indica il livello digitale del solo segnale guida all’uscita del suo gruppo FMOD, in dBFS; celle vuote significano misura indisponibile e −140 è il limite inferiore di registrazione. Una pausa del segnale intermittente può produrre un valore basso. Il massimo nel riepilogo è il maggiore RMS campionato sui due canali, non una misura in dB SPL all’orecchio.

Dopo ogni ricerca completata o scaduta il partecipante risponde alla domanda di udibilità (1 per niente, 2 con difficoltà, 3 chiaramente). La risposta viene registrata prima di passare oltre; un’uscita normale senza risposta conserva non_risposto. Il riepilogo distingue risposta, lato scelto, esito, durata e metri. La cronologia permette di ricostruire anche una sessione troncata: in caso di chiusura forzata la riga finale può mancare. Per la relazione mostrare per condizione il numero di risposte in ciascuna categoria e le risposte mancanti. Confrontare l’udibilità con la prima svolta: percepire un segnale e capirne la direzione sono due risultati distinti. Le sessioni precedenti all'introduzione del monitoraggio conservano i JSON senza questi nuovi campi.

Le colonne aggiunte ai CSV sono condizione, colpo previsto e lato del colpo. Le colonne iniziali restano compatibili con Monitoraggio.command. Per la regressione dell’analisi: `python3 -m unittest discover -s Studio/tests -v`.
