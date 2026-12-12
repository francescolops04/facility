# Studio di ascolto nella sala pompe

Build delle sessioni analizzate nella relazione: **Facility 0.9.6**. Il primo collaudo del protocollo usava la 0.9.5.

## Domanda e disegno

**Domanda principale.** A parità di compito e con livelli della guida comparabili, Meta XR aumenta la probabilità di scegliere il ramo giusto al primo tentativo rispetto al panning stereo?

**Ipotesi.** Il binaurale può offrire indizi direzionali oltre alla semplice differenza di livello tra i due canali, quindi ci aspettiamo una quota maggiore di scelte corrette. Anche il panning potrebbe già bastare per il bivio destra/sinistra. La prova verifica il vantaggio pratico nella scena in uso.

**Domanda secondaria.** La probabilità di scelta corretta cambia quando, prima del bivio, un colpo della tubatura compete con il segnale guida? L'interazione tra renderer e colpo è esplorativa. Il compito misura l'effetto sul comportamento. L'eventuale effetto non consente da solo di distinguere mascheramento acustico, spostamento dell'attenzione o altre strategie.

**Tesi progettuale.** In Facility l'audio dà un'informazione utile a prendere una decisione di navigazione. L'esperimento valuta se e in quali condizioni la modalità di resa di quella informazione cambia la scelta. Le due condizioni contengono entrambe la guida, quindi il confronto non stima l'effetto di avere audio rispetto al silenzio.

Ogni persona affronta otto prove. Ciascuna combinazione di renderer, lato della pompa e presenza del colpo appare una volta. Distribuire gli ordini numerati 1–8 tra partecipanti, anche quando si usano più Mac. In ogni blocco di otto persone assegnare ciascun ordine una volta. Associare a ogni invito un solo codice di completamento, mostrato a fine sessione (i primi otto caratteri dell’ID nei JSON), senza dati personali. Se lo stesso invito produce più codici, applicare la regola di ripetizione fissata prima della raccolta. Separare pilota e raccolta finale.

I due quadri hanno lo stesso aspetto. L'emettitore inattivo è silenzioso, il pannello nel ramo corretto accetta E e le valvole della campagna sono disattivate. Il colpo proviene dalla tubatura destra e parte quando il giocatore supera Z=5,5 m. La prima scelta è il primo ingresso registrato a Z almeno 7,3 m con |X| maggiore di 1,75 m. Il colpo è dallo stesso lato del bersaglio a destra e dal lato opposto a sinistra. Il confronto riguarda questa posizione del distrattore.

## Procedura per il pilota

1. Fare una prova completa tra autori sui due Mac, quindi un pilota con **3–4 persone nuove**. Per la raccolta supervisionata privilegiare una postazione e le stesse cuffie. Se si usano entrambi i Mac, distribuire gli ordini e registrare quale postazione è stata usata. Prima della prova controllare i canali L/R, usare cuffie stereo, disattivare la spazializzazione di sistema e fissare un volume confortevole. Annotare modello di cuffie e versione della build a parte.
2. Dal menu aprire **Listening study** e inserire l'ordine assegnato. Per il pilota usare **Start practice and save locally**. Per una sessione di raccolta autorizzata, usare **Share and start practice** quando il raccoglitore è disponibile. La pratica presenta il compito senza annotarlo tra le otto prove.
3. Istruzione comune: «Segui il segnale della pompa e premi E rivolto verso il quadro che lo emette». La prova termina con l'interazione corretta o a 90 secondi di gioco attivo. Dopo ciascuna prova si registrano udibilità della guida e altri suoni percepiti. Il questionario finale riguarda l’intera sessione. L’organizzatore legge la stessa istruzione, resta fuori dal campo visivo mentre si gioca ed evita suggerimenti su lato, colpo e renderer. Fare provare la campagna soltanto dopo le ricerche controllate.
4. Verificare che gli indizi visivi prima del bivio siano equivalenti, che la guida si senta in entrambi i renderer e che il colpo avvenga prima della svolta nelle prove in cui si intende produrlo. Controllare avanzamento, ritiro e riavvio a rete assente. Una sessione completa produce otto traiettorie, otto risposte d'ascolto e un questionario.
5. Congelare build e procedura dopo il pilota. Fissare prima del reclutamento numerosità e criterio di arresto. Per uno studio confermativo, dimensionare sui punti percentuali che sarebbe utile distinguere e sulla variabilità tra persone; con un campione piccolo, dichiarare il carattere esplorativo.

Nella verifica tecnica Unity misura il livello RMS combinato dei canali alla partenza e al bivio con uguale posizione nei due renderer. È una misura digitale, da affiancare a un ascolto in cuffia. Il gioco salva l'orientamento della visuale, la traiettoria e gli istanti di svolta e del colpo. L'istante di riproduzione non misura l'udibilità.

## Passaggio dal pilota alla raccolta

- Verificare che ogni partecipante sappia avviare la pratica e interagire con E, che entrambi i rami siano percorribili e che i file siano recuperabili tramite il codice mostrato alla fine.
- Leggere i casi di prima svolta errata o assente, controllare che il colpo avvenga prima della svolta nelle prove previste e annotare i casi in cui non viene udito. Se quasi tutti scelgono sempre correttamente con entrambi i renderer, il bivio ha poco margine per distinguere le modalità. Decidere ogni modifica prima di raccogliere i dati definitivi e rifare il pilota se si modificano gli stimoli.
- Stabilire prima della raccolta quanti partecipanti completano il campione, quale differenza sarebbe rilevante e come trattare guasti e ripetizioni. Come piano esplorativo pratico, **due o tre blocchi da otto persone** consentono di distribuire gli ordini in modo bilanciato. La numerosità è operativa, non una garanzia di potenza. Per un'analisi confermativa motivare il numero in base alla differenza minima d'interesse e alla variabilità.
- Tenere un solo blocco per invito. Una sessione iniziata e persa per guasto resta nel registro. Ripetere solo se il problema tecnico è documentato e conservare entrambe le sessioni con la decisione di inclusione. Un risultato povero, un colpo non udito o un timeout non sono motivi di ripetizione.

## Analisi e riproducibilità

La misura primaria vale 1 alla prima scelta corretta e 0 per prima scelta errata o nessuna svolta entro il limite. Un timeout con prima svolta già corretta mantiene valore 1. I guasti audio e le interruzioni sono riportati separatamente. Per ogni persona con tutte le otto condizioni valutabili, calcolare la differenza Meta meno stereo in punti percentuali, appaiata per lato e colpo. Stimare l'incertezza ricampionando partecipanti interi e riportare quanti entrano nel confronto. Se molti blocchi sono incompleti o concentrati in una modalità, mostrare la copertura e limitare l'interpretazione. Eventuali controlli su lato e ordine esplorano l'apprendimento e l'asimmetria della scena.

Per distanza, tempo e successo riportare denominatori ed esiti. La distanza dei soli successi è un risultato secondario con selezione esplicita. Per il colpo confrontare le condizioni assegnate. Riportare a parte colpi assenti, tardivi e non uditi. Non scartare prove a posteriori sulla base della scelta del giocatore.

```sh
python3 -m venv .venv-studio
.venv-studio/bin/python -m pip install -r Studio/requirements.txt
.venv-studio/bin/python Studio/analizza_prove.py dati_studio > risultati.csv
.venv-studio/bin/python Studio/grafici_studio.py dati_studio Studio/mappe/pompe-0.9.5.json figure
```

Su macOS i file locali sono in `~/Library/Application Support/DefaultCompany/horror-audio/ProvePompa`. Copiare nella cartella `dati_studio` solo i file degli ID selezionati, preservando la sottocartella `Monitoraggio` se presente. Per la raccolta remota usare `.venv-studio/bin/python Studio/esporta_studio.py sessioni.sqlite dati_studio` al posto della copia manuale.

I risultati si leggono a tre livelli:

1. **Copertura e qualità.** Contare invitati, sessioni avviate, blocchi completi, timeout, guasti e questionari mancanti. Indicare il denominatore per ogni figura.
2. **Stima primaria.** Un valore positivo in `stime.csv` favorisce Meta XR nella sala pompe. Mostrare differenza appaiata in punti percentuali, intervallo bootstrap al 95% e singole persone. Per esempio, +12 punti significa 12 prime scelte corrette in più su 100 prove confrontabili, in media. L'intervallo esprime l'incertezza della stima, e con pochi partecipanti va letto con cautela.
3. **Discussione.** Un intervallo ampio o che comprende zero lascia incertezza sulla direzione dell'effetto. Un risultato vicino a zero con intervallo ampio non dimostra equivalenza. Discutere separatamente ruolo del distrattore, apprendimento del bivio, limite della HRTF generica e validità limitata allo scenario. Le traiettorie aiutano a spiegare dove avvengono le correzioni.

La mappa in metri è stata generata dal collaudo Unity. La copia inclusa corrisponde alla geometria della 0.9.5. Conservare la mappa della build congelata insieme ai dati. I PDF e gli SVG mostrano percorsi, confronto per partecipante ed effetti con intervalli, quando la numerosità lo consente. Copertura ed effetti sono disponibili in CSV. Usare l'opzione `--simulati` solo per il collaudo del generatore di figure.

## Relazione con il corso e i lavori precedenti

La sala pompe isola la localizzazione di una guida nel paesaggio sonoro di Facility. La campagna dimostra anche occlusione, riverbero, shuffling, layering e looping, senza attribuire loro un effetto sperimentale che questo disegno non misura.

Il compito di ricerca e la registrazione delle traiettorie si rifanno ai metodi di [Geronazzo, Avanzini e Fontana](https://avanzini.di.unimi.it/downloads/publications/geronazzo_jmui16.pdf) e al lavoro sui [riferimenti sonori](https://avanzini.di.unimi.it/downloads/publications/geronazzo_ijhcs16.pdf). La prima scelta in presenza di un distrattore industriale è il contributo specifico di Facility.
