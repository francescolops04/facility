"""Esporta i record ricevuti. Uso: python3 Studio/esporta_studio.py sessioni.sqlite CARTELLA_NUOVA"""
import json
import re
import sqlite3
import sys
from contextlib import closing
from pathlib import Path


def export(database, destination):
    with closing(sqlite3.connect(database.resolve().as_uri() + "?mode=ro", uri=True)) as conn:
        records = []
        for session, sequence, raw in conn.execute(
            "SELECT session, sequence, payload FROM study_chunks ORDER BY session, sequence"
        ):
            packet = json.loads(raw)
            row = json.loads(packet["record"])
            if not re.fullmatch(r"[a-f0-9]{32}", session) or row.get("session") != session:
                raise ValueError("Identificativo di sessione incoerente")
            if packet["kind"] == "trial" and 1 <= sequence <= 8:
                suffix = str(sequence)
            elif packet["kind"] == "survey" and sequence == 9:
                suffix = "questionario"
            elif packet["kind"] == "listening" and 11 <= sequence <= 18:
                suffix = f"ascolto-{sequence - 10}"
            else:
                raise ValueError("Tipo di record o sequenza incoerente")
            records.append((f"{session}-{suffix}.json", row))
    destination.mkdir(parents=True, exist_ok=False)
    for name, row in records:
        (destination / name).write_text(json.dumps(row, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{len(records)} record esportati in {destination}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    export(*map(Path, sys.argv[1:]))
