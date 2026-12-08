# Raccolta delle partite distribuite

Il gioco Mac presenta una scelta all'avvio. Con «Partecipa e gioca» registra la partita normale e invia automaticamente i blocchi al raccoglitore via HTTPS. «Gioca senza condividere» avvia il livello senza avviare il registratore remoto. La scelta vale per il processo aperto. Un riavvio del livello genera un ID di partita nuovo. La voce Listening study apre il protocollo controllato e offre invio o salvataggio locale. I due flussi sono distinti nel database. I record già in coda ripartono alla prossima apertura del gioco.

Il campionamento nominale è 4 Hz durante il gioco attivo. Si registrano coordinate X/Z, orientamento orizzontale, spostamento laterale e longitudinale rispetto al personaggio, corsa, zona, fase, posizione e distanza del dispositivo attivo, occlusione e RMS digitale lineare dei due canali quando la lettura del mixer è disponibile. Gli eventi identificano avvio, cambio di stanza, porta azionata dal giocatore, tentativo fallito, ripristino, pausa, ripresa e uscita. La coda locale in PartiteDaInviare viene scritta a intervalli di circa tre secondi e sugli eventi. I blocchi vengono eliminati dopo conferma del server. Se si chiude subito il gioco, gli ultimi blocchi possono essere inviati al successivo avvio con partecipazione. Una chiusura forzata può perdere i campioni ancora in memoria. Non sono registrati voce, video o tasti digitati. Gli eventuali log di accesso HTTP del provider sono distinti dai dati di gioco.

## Ricezione Hostinger

La build punta a https://gainful-snow-crane-95.hostingersite.com/facility/raccogli.php. Pubblicato e collaudato il 22 novembre 2026 in public_html/facility. Il pacchetto Mac Apple Silicon è disponibile su https://gainful-snow-crane-95.hostingersite.com/facility/HorrorAudio-Mac.zip. L’esportatore esclude la sessione sintetica del collaudo online. Richiesti PHP con PDO SQLite e una directory scrivibile accanto a public_html. Il database facility-private/sessioni.sqlite è fuori dal sito pubblico. L'endpoint pubblico è di sola ingestione, limita la dimensione del pacchetto e conferma i duplicati identici senza contarli due volte. I client possono essere imitati: per uno studio a invito gestire gli inviti e i limiti di traffico prima della diffusione pubblica.

## Lettura

Dal file manager amministrativo scaricare una copia a raccolta ferma di facility-private/sessioni.sqlite. Eseguire:

```sh
python3 Studio/leggi_partite.py sessioni.sqlite risultati
```

Il riepilogo contiene un percorso fra le stanze per partita, ripristini, errori, tempo del primo ingresso nell'officina e ultimo evento ricevuto. Un ultimo campione o una pausa indica una traccia potenzialmente incompleta. L'assenza di buchi tra i segmenti ricevuti non prova che sia arrivata la coda finale. I CSV individuali consentono mappe dei percorsi e confronti temporali. Per interpretare il canale RMS controllare misuraAudio; con valore falso l'ampiezza non è disponibile. L'orientamento è quello della camera, non eye tracking.


## Dati dello studio

Il formato 2 usa la tabella separata `study_chunks` nello stesso database privato. Per ciascun identificativo usa sequenze da 1 a 8 per le prove, 9 per il questionario e da 11 a 18 per le risposte d'ascolto. La coda conserva i blocchi in caso di rete assente ed elimina un file solo quando la ricevuta corrisponde. I rifiuti permanenti restano nella sottocartella Rifiutati e i dati originali rimangono in ProvePompa.

Usare `esporta_studio.py` sulla copia privata del database. Confrontare il CSV di copertura con il numero di sessioni previste prima di analizzare i dati. I file ricevuti non sono accessibili dal sito pubblico. Per i test conservare gli identificativi a parte e usare un database locale.
