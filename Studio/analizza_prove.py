"""Uso: python3 analizza_prove.py CARTELLA_JSON [ALTRA_CARTELLA_JSON ...]
Distanze: soli blocchi completi e riusciti, separati per versione del protocollo.
"""
import csv
import json
import math
import random
import statistics
import sys
from collections import defaultdict
from pathlib import Path

PROTOCOL = "pump-2x2x2-v2"
BASE = (0, 1, 7, 2, 6, 3, 5, 4)
LABELS = (6, 5, 3, 4, 7, 0, 2, 1)
MODES = ("meta-hrtf", "stereo-pan")
OUTCOMES = ("found", "timeout", "interrupted", "audio_error")
HEARD = ("non_risposto", "non_sentito", "sentito_con_difficolta", "sentito_chiaramente")


def integer(value, allowed):
    return type(value) is int and value in allowed


def finite(value, minimum=0):
    return type(value) in (int, float) and math.isfinite(value) and value >= minimum


def metadata(row):
    if "protocol" not in row:
        if any(k in row for k in ("schemaVersion", "condition", "expectedTrials")):
            raise ValueError("Metadati di protocollo incompleti")
        return "legacy-4", 4
    order = row.get("schedule")
    if (row["protocol"] != PROTOCOL or not integer(row.get("schemaVersion"), (2,))
        or not integer(row.get("expectedTrials"), (8,)) or not integer(order, range(8))):
        raise ValueError("Protocollo o ordine sconosciuto")
    sequence = [LABELS[(b + order) % 8] for b in BASE]
    if row.get("assignedOrder") != sequence or any(type(x) is not int for x in row["assignedOrder"]):
        raise ValueError("Ordine assegnato incoerente")
    return PROTOCOL, 8


def validate_trial(row, count):
    if (not integer(row.get("number"), range(1, count + 1))
        or not integer(row.get("targetSide"), (-1, 1))
        or not integer(row.get("firstSide"), (-1, 0, 1))
        or row.get("rendering") not in MODES or row.get("outcome") not in OUTCOMES
        or any(not finite(row.get(k)) for k in ("meters", "seconds"))):
        raise ValueError("Prova non valida")
    if count == 4:
        return
    condition = row.get("condition")
    if not integer(condition, range(8)) or condition != row["assignedOrder"][row["number"] - 1]:
        raise ValueError("Condizione fuori ordine")
    hit = bool(condition & 4)
    side = 1 if condition & 2 else -1
    if (row["rendering"] != MODES[condition & 1] or row["targetSide"] != side
        or type(row.get("distractorPlanned")) is not bool or row["distractorPlanned"] != hit
        or not integer(row.get("pipeSide"), (1 if hit else 0,))
        or row.get("pipeTargetRelation") != ("same" if side == 1 else "opposite") and hit
        or not hit and row.get("pipeTargetRelation") != "none"):
        raise ValueError("Fattori della condizione incoerenti")
    t = row.get("pipeHitSeconds")
    first = row.get("firstSideSeconds")
    if not finite(t, -1) or -1 < t < 0 or not finite(first, -1) or -1 < first < 0:
        raise ValueError("Tempi degli eventi non validi")
    if t > row["seconds"] or first > row["seconds"] or (row["firstSide"] == 0) != (first == -1):
        raise ValueError("Cronologia eventi incoerente")
    before = t >= 0 and first >= 0 and t < first
    if (type(row.get("pipeBeforeFirstSide")) is not bool or row["pipeBeforeFirstSide"] != before
        or not hit and t != -1):
        raise ValueError("Colpo inatteso o cronologia incoerente")
    if t >= 0:
        pos = row.get("pipePosition", {})
        if any(not finite(pos.get(k), -100) or abs(pos[k] - v) > .001 for k, v in (("x", 3.65), ("y", 2.9), ("z", 7.5))):
            raise ValueError("Posizione del colpo incoerente")


def load(cartelle, listening=None):
    trials, surveys, heard, sessions = {}, {}, {}, {}
    for folder in cartelle:
        if not folder.is_dir():
            raise ValueError(f"Cartella assente: {folder}")
        for file in sorted(folder.glob("*.json")):
            row = json.loads(file.read_text(encoding="utf-8"))
            try:
                if not isinstance(row, dict) or not isinstance(row.get("session"), str) or not row["session"].strip():
                    raise ValueError("Sessione mancante")
                session = row["session"]
                if "heardGuide" in row:
                    key = (session, row.get("number"))
                    value = row["heardGuide"]
                    if (not integer(key[1], range(1, 9)) or value not in HEARD[1:]
                        or not integer(row.get("heardOtherSound"), (1, 2, 3))
                        or key in heard and heard[key] != value):
                        raise ValueError("Risposta d'ascolto invalida o discordante")
                    if listening is not None:
                        other = row["heardOtherSound"]
                        if key in listening and listening[key] != other:
                            raise ValueError("Risposta al distrattore discordante")
                        listening[key] = other
                    heard[key] = value
                    continue
                protocol, count = metadata(row)
                signature = (protocol, row.get("schedule") if count == 8 else None)
                if session in sessions and sessions[session] != signature:
                    raise ValueError("Versioni o ordini diversi nella stessa sessione")
                sessions[session] = signature
                if "directionClarity" in row:
                    table, key = surveys, session
                    if any(not integer(row.get(k), range(1, 6)) for k in
                           ("directionClarity", "distanceClarity", "roomDifference", "involvement")):
                        raise ValueError("Questionario non valido")
                else:
                    validate_trial(row, count)
                    table, key = trials, (session, row["number"])
                if key in table and row != table[key]:
                    raise ValueError("Duplicato discordante")
                table[key] = row
            except (ValueError, TypeError, KeyError) as error:
                raise ValueError(f"{file}: {error}") from error
        for file in (folder / "Monitoraggio").glob("*-riepilogo.csv"):
            session = file.name.removesuffix("-riepilogo.csv")
            with file.open(encoding="utf-8", newline="") as handle:
                for row in csv.DictReader(handle):
                    key = (session, int(row["prova"]))
                    value = row["ascolto_dichiarato"]
                    if value not in HEARD or key in heard and heard[key] != value:
                        raise ValueError(f"Risposta ascolto invalida o discordante: {file}")
                    heard[key] = value
    for session, (protocol, _) in sessions.items():
        rows = [r for (s, _), r in trials.items() if s == session]
        keys = [(r["rendering"], r["targetSide"], r.get("distractorPlanned", True)) for r in rows]
        if len(keys) != len(set(keys)):
            raise ValueError(f"Condizioni duplicate nella sessione {session}")
    return trials, surveys, heard, sessions


def score_primary(rows):
    """Difference in correct first choices, paired by side and distractor."""
    valid = {
        (r["rendering"], r["targetSide"], r["distractorPlanned"]): int(r["firstSide"] == r["targetSide"])
        for r in rows if r["outcome"] in ("found", "timeout")
    }
    cells = [(side, hit) for side in (-1, 1) for hit in (False, True)]
    if not all((mode, *cell) in valid for mode in MODES for cell in cells):
        return None
    by_hit = {
        hit: statistics.mean(valid[MODES[0], side, hit] - valid[MODES[1], side, hit] for side in (-1, 1))
        for hit in (False, True)
    }
    distractor = statistics.mean(
        valid[mode, side, True] - valid[mode, side, False] for mode in MODES for side in (-1, 1)
    )
    return statistics.mean(by_hit.values()), distractor, by_hit[True] - by_hit[False], valid


def interval(values, samples=5000):
    if len(values) < 2:
        return None
    rng = random.Random(2026)
    means = sorted(statistics.mean(rng.choices(values, k=len(values))) for _ in range(samples))
    return means[int(.025 * samples)], means[int(.975 * samples) - 1]


def analizza(cartelle, simulati=False):
    trials, surveys, heard, sessions = load(cartelle)
    real = {r["session"] for r in trials.values() if bool(r.get("simulated", False)) == simulati}
    if not real:
        raise ValueError("Nessuna prova compatibile con il tipo di dati richiesto")
    sessions = {key: value for key, value in sessions.items() if key in real}
    trials = {key: value for key, value in trials.items() if key[0] in real}
    writer = csv.writer(sys.stdout)
    writer.writerow(["sessione", "protocollo", "prove_attese", "prove", "trovate", "timeout", "interrotte", "errori_audio",
                     "prime_svolte_corrette", "nessuna_svolta", "questionario", "colpi_prima_svolta", "colpi_senza_precedenza_confermata",
                     "delta_metri_Meta_meno_stereo", "delta_metri_colpo_meno_senza", "interazione_metri",
                     "delta_prima_svolta_Meta_pp", "delta_prima_svolta_colpo_pp", "interazione_prima_svolta_pp"])
    differences = defaultdict(list)
    for session in sorted(sessions):
        protocol, _ = sessions[session]
        count = 8 if protocol == PROTOCOL else 4
        rows = [r for (s, _), r in trials.items() if s == session]
        successful = {(r["rendering"], r["targetSide"], r.get("distractorPlanned", True)): r for r in rows if r["outcome"] == "found"}
        delta = hit_delta = interaction = ""
        if len(successful) == count:
            factors = (False, True) if count == 8 else (True,)
            by_hit = [statistics.mean(successful[MODES[0], side, hit]["meters"] - successful[MODES[1], side, hit]["meters"] for side in (-1, 1)) for hit in factors]
            d = statistics.mean(by_hit)
            differences[protocol].append(d)
            delta = round(d, 3)
            if count == 8:
                hit_delta = round(statistics.mean(successful[mode, side, True]["meters"] - successful[mode, side, False]["meters"] for mode in MODES for side in (-1, 1)), 3)
                interaction = round(by_hit[1] - by_hit[0], 3)
        behavioral = [r for r in rows if r["outcome"] in ("found", "timeout")]
        planned = [r for r in behavioral if r.get("distractorPlanned")]
        before = sum(r["pipeBeforeFirstSide"] for r in planned)
        choice = score_primary(rows) if count == 8 else None
        writer.writerow([session, protocol, count, len(rows), *[sum(r["outcome"] == outcome for r in rows) for outcome in OUTCOMES],
                         sum(r["firstSide"] == r["targetSide"] for r in behavioral), sum(r["firstSide"] == 0 for r in behavioral),
                         int(session in surveys), before if count == 8 else "", len(planned) - before if count == 8 else "", delta, hit_delta, interaction,
                         *([round(x * 100, 2) for x in choice[:3]] if choice else ["", "", ""])])
    print(f"{len(trials)} prove. Distanze complete: soltanto tutte le condizioni con esito found; colpi assenti, tardivi o senza svolta restano segnalati, senza esclusioni automatiche.", file=sys.stderr)
    for protocol in sorted({p for p, _ in sessions.values()}):
        for mode in MODES:
            rows = [r for r in trials.values() if r["rendering"] == mode and sessions[r["session"]][0] == protocol]
            found = [r for r in rows if r["outcome"] == "found"]
            behavioral = [r for r in rows if r["outcome"] in ("found", "timeout")]
            correct = sum(r["firstSide"] == r["targetSide"] for r in behavioral)
            print(f"{protocol} / {mode}: {len(found)} trovate, {sum(r['outcome']=='timeout' for r in rows)} timeout, {correct}/{len(behavioral)} prime svolte corrette"
                  + (f", mediana riuscite {statistics.median(r['seconds'] for r in found):.2f} s" if found else ""), file=sys.stderr)
            for category in (*HEARD, "assente"):
                n = sum(heard.get((r["session"], r["number"]), "assente") == category for r in rows)
                print(f"  ascolto {category}: {n}", file=sys.stderr)
        values = differences[protocol]
        if values:
            print(f"{protocol}: {len(values)} sessioni complete; differenza media Meta meno stereo {statistics.mean(values):.2f} m.", file=sys.stderr)
        if len(values) >= 2:
            rng = random.Random(2026)
            means = sorted(statistics.mean(rng.choices(values, k=len(values))) for _ in range(5000))
            print(f"  Bootstrap esplorativo 95% per sessione [{means[124]:.2f}, {means[4874]:.2f}] m; cautela con piccoli campioni.", file=sys.stderr)


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    try:
        paths = [Path(p).expanduser() for p in sys.argv[1:] if p != "--simulati"]
        analizza(paths, "--simulati" in sys.argv[1:])
    except (ValueError, OSError, KeyError, TypeError) as error:
        sys.exit(f"Analisi interrotta: {error}")
