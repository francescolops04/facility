# Studio di ascolto nella sala pompe

## Domanda e disegno

La prima scelta al bivio è più spesso corretta con Meta XR binaurale o con panning stereo? L'ipotesi progettuale è un vantaggio del binaurale. L'effetto del colpo di tubatura è secondario. L'interazione tra renderer e colpo è esplorativa.

Ogni persona affronta otto prove. Ciascuna combinazione di renderer, lato della pompa e presenza del colpo appare una volta. Distribuire gli ordini numerati 1–8 tra partecipanti, anche quando si usano più Mac. In ogni blocco di otto persone assegnare ciascun ordine una volta. Associare a ogni invito un solo codice di completamento, mostrato a fine sessione (i primi otto caratteri dell’ID nei JSON), senza dati personali. Se lo stesso invito produce più codici, applicare la regola di ripetizione fissata prima della raccolta. Separare pilota e raccolta finale.

I due quadri hanno lo stesso aspetto. L'emettitore inattivo è silenzioso, il pannello nel ramo corretto accetta E e le valvole della campagna sono disattivate. Il colpo proviene dalla tubatura destra e parte quando il giocatore supera Z=5,5 m. La prima scelta è il primo attraversamento di Z=7,3 m con |X| maggiore di 1,75 m. Il colpo è dallo stesso lato del bersaglio a destra e dal lato opposto a sinistra. Il confronto riguarda questa posizione del distrattore.

## Procedura per il pilota

1. Prima della prova controllare i canali L/R, usare cuffie stereo, disattivare la spazializzazione di sistema e fissare un volume confortevole. Annotare modello di cuffie e versione della build a parte.
2. Dal menu aprire **Listening study** e inserire l'ordine assegnato. Il partecipante può scegliere invio o salvataggio locale. La pratica presenta il compito senza annotarlo tra le otto prove.
3. Istruzione comune: «Segui il segnale della pompa e premi E rivolto verso il quadro che lo emette». La prova termina con l'interazione corretta o a 90 secondi di gioco attivo. Dopo ciascuna prova si registrano udibilità della guida e altri suoni percepiti. Il questionario finale riguarda l'intera sessione.
4. Verificare che gli indizi visivi prima del bivio siano equivalenti, che la guida si senta in entrambi i renderer e che il colpo avvenga prima della svolta nelle prove in cui si intende produrlo. Controllare avanzamento, ritiro e riavvio a rete assente. Una sessione completa produce otto traiettorie, otto risposte d'ascolto e un questionario.
5. Congelare build e procedura dopo il pilota. Fissare prima del reclutamento numerosità e criterio di arresto. Per uno studio confermativo, dimensionare sui punti percentuali che sarebbe utile distinguere e sulla variabilità tra persone; con un campione piccolo, dichiarare il carattere esplorativo.

Nella verifica tecnica Unity misura il livello RMS combinato dei canali alla partenza e al bivio con uguale posizione nei due renderer. È una misura digitale, da affiancare a un ascolto in cuffia. Il gioco salva l'orientamento della visuale, la traiettoria e gli istanti di svolta e del colpo. L'istante di riproduzione non misura l'udibilità.

## Analisi e riproducibilità

La misura primaria vale 1 alla prima scelta corretta e 0 per prima scelta errata o nessuna svolta entro il limite. Un timeout con prima svolta già corretta mantiene valore 1. I guasti audio e le interruzioni sono riportati separatamente. Per ogni persona con tutte le otto condizioni valutabili, calcolare la differenza Meta meno stereo in punti percentuali, appaiata per lato e colpo. Stimare l'incertezza ricampionando partecipanti interi e riportare quanti entrano nel confronto. Se molti blocchi sono incompleti o concentrati in una modalità, mostrare la copertura e limitare l'interpretazione. Eventuali controlli su lato e ordine esplorano l'apprendimento e l'asimmetria della scena.

Per distanza, tempo e successo riportare denominatori ed esiti. La distanza dei soli successi è un risultato secondario con selezione esplicita. Per il colpo confrontare le condizioni assegnate. Riportare a parte colpi assenti, tardivi e non uditi. Non scartare prove a posteriori sulla base della scelta del giocatore.

```sh
python3 -m pip install -r Studio/requirements.txt
python3 Studio/esporta_studio.py sessioni.sqlite dati_studio
python3 Studio/analizza_prove.py dati_studio > risultati.csv
python3 Studio/grafici_studio.py dati_studio Automation/pump-map.json figure
```

La mappa in metri è generata dal collaudo Unity sulla scena in uso. Conservare la mappa della build congelata insieme ai dati. I PDF e gli SVG mostrano percorsi, confronto per partecipante ed effetti con intervalli, quando la numerosità lo consente. Copertura ed effetti sono disponibili in CSV. Usare l'opzione `--simulati` solo per il collaudo del generatore di figure.

## Relazione con il corso e i lavori precedenti

La sala pompe isola la localizzazione di una guida nel paesaggio sonoro di Facility. La campagna dimostra anche occlusione, riverbero, shuffling, layering e looping, senza attribuire loro un effetto sperimentale che questo disegno non misura.

Il compito di ricerca e la registrazione delle traiettorie si rifanno ai metodi di [Geronazzo, Avanzini e Fontana](https://avanzini.di.unimi.it/downloads/publications/geronazzo_jmui16.pdf) e al lavoro sui [riferimenti sonori](https://avanzini.di.unimi.it/downloads/publications/geronazzo_ijhcs16.pdf). La prima scelta in presenza di un distrattore industriale è il contributo specifico di Facility.
