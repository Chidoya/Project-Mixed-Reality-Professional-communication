"""Checks of change knows-diagnosis-wants-explanation (roadmap 44), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_knows_diagnosis.py

Playtest 2026-12-14: he acted as if nobody told him anything. The doctor already told him the diagnosis; he wants to
understand it. An honest answer meets the need; first asking what he knows partly meets it.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

DAYS = ["sad+fine+dog+baker+lying", "afraid+fine+dog+baker+lying", "angry+fine+dog+baker+lying"]


def data_checks() -> None:
    raw = json.loads((HERE / "scenarios" / "disappointed_patient.json").read_text(encoding="utf-8"))
    moods = raw["days"]["moods"]
    for mood, m in moods.items():
        lines = [m.get("opening", {}).get("reply", "")] + [e["you"] for e in m.get("examples", [])] + m.get("persona", [])
        check(not any("nobody tells" in l.lower() or "nobody explains" in l.lower() for l in lines),
              f"{mood}: no 'nobody tells/explains' in opening, examples or persona")
    need = next(n for n in raw["needs"] if n["id"] == "know_why")
    check("never ask what is wrong" in need["cue_note"].lower(), "the know_why hint forbids asking what is wrong")
    check("asked_what_he_knows" in need["partly_by"]["labels_any"], "asking what he knows partly meets it")
    check(need["note_en"] == "Help him understand his illness", "checklist line")
    check(any(l["name"] == "asked_what_he_knows" for l in raw["labels"]), "the new label exists")
    check("doctor told me" in raw["facts"][0]["text"], "his first fact says the doctor told him")


def turn(eng: Engine, llm: FakeLlm, day: str, text: str, labels):
    s, _ = eng.start_session("disappointed_patient", day=day, nurse_name="Sam")
    llm.next_off_topic, llm.next_unsafe, llm.next_labels = False, False, list(labels)
    eng.run_turn(s, text)
    return s.needs["know_why"]["status"]


def main() -> None:
    data_checks()
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    for day in DAYS:
        st = turn(eng, llm, day, "What did the doctor tell you about your knee?", ["asked_what_he_knows"])
        check(st == "partly", f"{day}: asking what he knows = partly ({st})")
        st = turn(eng, llm, day, "The antibiotics need a few days through the drip to get the infection under control.",
                  ["explained_why_staying"])
        check(st == "met", f"{day}: an honest explanation = met ({st})")
    texts = [i["text"] for i in eng.meta_for("disappointed_patient", DAYS[0])["checklist"]["items"]]
    check("Help him understand his illness" in texts, f"the Goal page checklist ({texts})")
    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
