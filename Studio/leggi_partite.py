"""python3 leggi_partite.py sessioni.sqlite cartella_risultati"""
import csv
import json
import sqlite3
import sys
from collections import defaultdict
from pathlib import Path


def esporta(database, destinazione):
    partite = defaultdict(list)
    with sqlite3.connect(database.resolve().as_uri() + "?mode=ro", uri=True) as db:
        for sid, seq, payload in db.execute("SELECT session, sequence, payload FROM chunks ORDER BY session,sequence"):
            if sid in {"dc7e171975184c048b695f810d21ee67", "5b99834c2e244ed1b0bff49253919c9d"}:  # Collaudo del server pubblico, 22 novembre 2026
                continue
            partite[sid].append((seq, json.loads(payload)["events"]))
    destinazione.mkdir(exist_ok=True, parents=True)
    with (destinazione / "riepilogo.csv").open("w", newline="") as output:
        writer = csv.writer(output)
        writer.writerow(["partita", "ultimo_evento", "secondi_osservati", "sequenza_stanze", "errori_interazione",
                         "ripristini", "prima_officina_s", "segmenti_mancanti"])
        for sid, chunks in partite.items():
            events = [e for _, batch in chunks for e in batch]
            zones = [e for e in events if e["evento"] == "zona"]
            officina = next((e["t"] for e in zones if e["zona"] == "officina"), "")
            writer.writerow([sid, events[-1]["evento"], round(events[-1]["t"], 1),
                             " > ".join(e["zona"] for e in zones),
                             sum(e["evento"] == "interazione_errata" for e in events),
                             sum(e["evento"] == "ripristino" for e in events), officina,
                             chunks[-1][0] + 1 - len(chunks)])
            with (destinazione / (sid + ".csv")).open("w", newline="") as file:
                table = csv.DictWriter(file, fieldnames=list(events[0]))
                table.writeheader()
                table.writerows(events)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    esporta(Path(sys.argv[1]), Path(sys.argv[2]))
