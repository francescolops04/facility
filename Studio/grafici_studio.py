"""Uso: python3 Studio/grafici_studio.py DATI MAPPA CARTELLA_GRAFICI [--simulati]"""
import argparse
import csv
import json
import statistics
import sys
from collections import Counter, defaultdict
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import PatchCollection
from matplotlib.patches import Rectangle

from analizza_prove import MODES, PROTOCOL, interval, load, score_primary


COLORS = {MODES[0]: "#176b7e", MODES[1]: "#9d4c22"}
LABELS = {MODES[0]: "Meta XR", MODES[1]: "Panning stereo"}


def save(fig, destination, name):
    for extension in ("pdf", "svg"):
        fig.savefig(destination / f"{name}.{extension}", bbox_inches="tight")
    plt.close(fig)


def maps(rows, layout, destination, caption):
    fig, axes = plt.subplots(2, 2, sharex=True, sharey=True, figsize=(7.8, 8.6), layout="constrained")
    size = layout["cellSize"]
    for row_index, mode in enumerate(MODES):
        for column, hit in enumerate((False, True)):
            ax = axes[row_index, column]
            walls = [Rectangle((p["x"]-size/2, p["y"]-size/2), size, size) for p in layout["walls"]]
            ax.add_collection(PatchCollection(walls, facecolor="#e1e6e9", edgecolor="none"))
            selected = [r for r in rows if r["rendering"] == mode and r["distractorPlanned"] == hit]
            for trial in selected:
                points = trial["trajectory"]
                ax.plot([p["x"] for p in points], [p["z"] for p in points],
                        color=COLORS[mode], alpha=.24, linewidth=1)
                first = trial["firstSideSeconds"]
                if first >= 0:
                    p = min(points, key=lambda p: abs(p["seconds"] - first))
                    ax.scatter(p["x"], p["z"], s=10, color=COLORS[mode], alpha=.55)
            start, left, right, pipe = (layout[k] for k in ("start", "leftTarget", "rightTarget", "pipe"))
            ax.scatter(start["x"], start["y"], marker="s", color="#435061", s=32, label="Partenza")
            ax.scatter([left["x"], right["x"]], [left["y"], right["y"]], marker="^", color="#263b4a", s=38, label="Quadri")
            if hit:
                ax.scatter(pipe["x"], pipe["y"], marker="*", color="#aa7d19", s=64, label="Tubatura")
            ax.set_aspect("equal")
            ax.set_xlim(layout["left"], layout["right"])
            ax.set_ylim(layout["bottom"], layout["top"])
            ax.set_title(f"{LABELS[mode]} | {'Colpo' if hit else 'Senza colpo'} · n={len(selected)}", fontsize=10)
            ax.set_xlabel("X (m)")
            ax.set_ylabel("Z (m)")
    axes[0, 1].legend(loc="lower right", fontsize=7, frameon=False)
    fig.suptitle("Percorsi di ricerca e prima scelta\n" + caption)
    save(fig, destination, "01_traiettorie")


def choices(scores, destination, caption):
    fig, ax = plt.subplots(figsize=(6, 4), layout="constrained")
    for score in scores:
        valid = score[3]
        rates = [100 * statistics.mean(v for key, v in valid.items() if key[0] == mode) for mode in MODES]
        ax.plot((0, 1), rates, marker="o", alpha=.35, color="#526978", linewidth=1.3)
    ax.set_xticks((0, 1), [LABELS[m] for m in MODES])
    ax.set_ylabel("Prime scelte corrette (%)")
    ax.set_ylim(-5, 105)
    ax.grid(axis="y", alpha=.2)
    ax.set_title(f"Confronto per partecipante · n={len(scores)}\n{caption}")
    save(fig, destination, "02_confronto_appaiato")


def effects(scores, destination, caption):
    fig, ax = plt.subplots(figsize=(7, 3.8), layout="constrained")
    labels = ["Meta XR – stereo", "Colpo – assenza di colpo", "Interazione renderer × colpo"]
    ax.axvline(0, linewidth=.9, color="#888888")
    for i, label in enumerate(labels):
        values = [score[i] * 100 for score in scores]
        ax.scatter(values, [i] * len(values), color="#667885", alpha=.3, s=22)
        mean = statistics.mean(values)
        bounds = interval(values)
        if bounds:
            ax.hlines(i, *bounds, linewidth=2, color="#176b7e")
        ax.scatter(mean, i, color="#176b7e", marker="D", s=45, zorder=3)
    ax.set_yticks(range(3), labels)
    ax.invert_yaxis()
    ax.set_xlabel("Differenza nella prima scelta corretta (punti percentuali)")
    ax.set_title("Effetti per partecipante e stima aggregata\n" + caption)
    save(fig, destination, "03_effetti")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("data", type=Path)
    parser.add_argument("map", type=Path)
    parser.add_argument("destination", type=Path)
    parser.add_argument("--simulati", action="store_true", help="Usa solo i dati dei collaudi Unity")
    args = parser.parse_args()
    listening = {}
    trials, surveys, heard, _ = load([args.data], listening)
    sessions = defaultdict(list)
    for row in trials.values():
        if row.get("protocol") == PROTOCOL and row.get("simulated") is args.simulati:
            sessions[row["session"]].append(row)
    rows = [r for group in sessions.values() for r in group]
    if not rows:
        sys.exit("Nessuna prova compatibile. Le prove simulate richiedono --simulati.")
    versions = {row["build"] for row in rows}
    if len(versions) != 1:
        sys.exit("Separare i dati per versione prima di generare le figure.")
    layout = json.loads(args.map.read_text(encoding="utf-8"))
    keep = [r for r in rows if r["outcome"] in ("found", "timeout")]
    scores = [score for group in sessions.values() if (score := score_primary(group)) is not None]
    args.destination.mkdir(parents=True, exist_ok=False)
    caption = "Collaudo simulato · posizioni forzate" if args.simulati else f"Facility {next(iter(versions))}"
    maps(keep, layout, args.destination, caption)
    if scores:
        choices(scores, args.destination, caption)
        effects(scores, args.destination, caption)
    with (args.destination / "copertura.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(["sessione", "prove", "riuscite", "timeout", "interrotte", "errori_audio",
                         "risposte_ascolto", "questionario", "blocco_primario_completo"])
        for session, group in sorted(sessions.items()):
            counts = Counter(r["outcome"] for r in group)
            writer.writerow([session, len(group), *[counts[k] for k in ("found", "timeout", "interrupted", "audio_error")],
                             sum((session, r["number"]) in heard for r in group),
                             int(session in surveys), int(score_primary(group) is not None)])
    with (args.destination / "stime.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(["contrasto", "partecipanti", "differenza_pp", "ic95_inf_pp", "ic95_sup_pp"])
        if scores:
            for index, name in enumerate(("Meta meno stereo", "Colpo meno assenza", "Interazione")):
                values = [score[index] * 100 for score in scores]
                bounds = interval(values)
                writer.writerow([name, len(values), round(statistics.mean(values), 2),
                                 *([round(v, 2) for v in bounds] if bounds else ["", ""])])
    with (args.destination / "ascolto.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(["renderer", "colpo_previsto", "lato_pompa", "prove_valutabili", "colpo_prima_svolta",
                         "altro_suono_no", "altro_suono_incerto", "altro_suono_si", "risposta_mancante"])
        for mode in MODES:
            for hit in (False, True):
                for side in (-1, 1):
                    group = [r for r in keep if (r["rendering"], r["distractorPlanned"], r["targetSide"]) == (mode, hit, side)]
                    answers = Counter(listening.get((r["session"], r["number"])) for r in group)
                    writer.writerow([mode, int(hit), side, len(group), sum(r["pipeBeforeFirstSide"] for r in group),
                                     answers[1], answers[2], answers[3], answers[None]])
    print(f"{len(sessions)} sessioni, {len(scores)} blocchi utilizzabili per il confronto appaiato.")


if __name__ == "__main__":
    main()
