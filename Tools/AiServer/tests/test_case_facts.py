"""case-facts-fix: every source of the case tells the same facts (no Ollama needed).

- The reason he stays is the infected knee replacement: Case, Patient file, handover intro, persona and facts name the
  knee; nothing names a wound on the shin or cellulitis (the jargon label names erysipelas; it still detects cellulitis).
- The previous shifts report dinner, never breakfast (night notes and handover lines of every day).
- One age: 51, and he is never "an older man".
- Everyday knee words are not jargon; the nursing terms are.

Run from Tools/AiServer:  .venv/Scripts/python.exe tests/test_case_facts.py
"""
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

from engine import Engine  # noqa: E402

failed = 0


def check(ok: bool, what: str) -> None:
    global failed
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        failed += 1


raw = json.loads((HERE / "scenarios" / "disappointed_patient.json").read_text(encoding="utf-8"))

# 1. The knee everywhere the reason is told
case_text = " ".join(raw["case"]["lines"])
chart_text = " ".join(raw["chart"]["lines"])
persona_text = " ".join(raw["persona"]) if isinstance(raw["persona"], list) else str(raw["persona"])
facts_text = " ".join(f["text"] for f in raw["facts"])
intro_text = " ".join(raw["handover"]["intro"])
# playtest 2026-12-13: the Case page became the Goal page (task, steps, night notes); his facts are on the SBAR sheet
sbar_text = json.dumps(raw["sbar"], ensure_ascii=False)
check("knee" not in case_text.lower() and "A good talk" in case_text, "the Goal page has no patient facts, only the task")
for name, text in [("SBAR sheet", sbar_text), ("Patient file", chart_text), ("persona", persona_text),
                   ("facts", facts_text), ("handover intro", intro_text)]:
    check("knee" in text.lower(), f"the {name} names the knee")

without_jargon = dict(raw)
without_jargon["labels"] = [l for l in raw["labels"] if l.get("name") != "jargon"]
everything = json.dumps(without_jargon, ensure_ascii=False).lower()
check("cellulitis" not in everything, "no source outside the jargon label says cellulitis")
jargon = next(l for l in raw["labels"] if l.get("name") == "jargon")
check("erysipelas" in jargon["description"] and "erysipelas" in jargon["requires_any"] and "cellulitis" not in jargon["description"] + jargon["example"],
      "the jargon label names erysipelas, not cellulitis (cellulitis is only still detected)")
check(not re.search(r"\bshin\b", everything), "no source says shin")
check("leg infection" not in everything, "no source says 'leg infection'")

# 2. Dinner, not breakfast, in what the previous shifts report (every drawn day)
eng = Engine(None, HERE / "scenarios")
days = 0
bad = []
for mood in raw["days"]["moods"]:
    for body in raw["days"]["bodies"]:
        for start in raw["days"]["starts"]:
            meta = eng.meta_for("disappointed_patient", f"{mood}+{body}+random+random+{start}")
            reports = json.dumps([meta.get("case"), meta.get("day"), meta["handover"]["lines"]], ensure_ascii=False)
            days += 1
            if re.search(r"breakfast(?!_)", reports.lower()):  # the room clue breakfast_untouched (the tray) may stay
                bad.append(f"{mood}+{body}+{start}")
check(days > 0 and not bad, f"no breakfast in night notes or handover ({days} days, wrong: {bad[:3]})")

# 3. One age
ages = set(re.findall(r"\b(\d{2}),? (?:lies|admitted|years)|Mr\. X\W+(\d{2})|man of (\d{2})", json.dumps(raw)))
found = {a for t in ages for a in t if a}
check(found == {"51"}, f"one age, 51 (found {sorted(found)})")
check("older man" not in everything, "he is never 'an older man'")

# 4. Jargon: knee words are everyday words, the nursing terms count
jargon = next(l for l in raw["labels"] if l.get("name") == "jargon")
keywords = [k.lower() for k in jargon.get("requires_any", [])]
for word in ["knee", "knee replacement", "prosthesis", "infection", "antibiotics", "drip"]:
    check(word not in keywords, f"'{word}' is not jargon")
for word in ["pji", "arthroplasty", "periprosthetic", "prosthetic joint infection"]:
    check(word in keywords, f"'{word}' is jargon")

print()
print("ALL PASSED" if failed == 0 else f"{failed} FAILED")
sys.exit(1 if failed else 0)
