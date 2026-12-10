"""patient-accepts-reason: he understands why he stays, once (no Ollama needed, a fake model).

- The first honest explanation (explained_why_staying) sets knows_why_turn and gives the actor one note in the tone of
  the mood; a second explanation does not repeat the note.
- Too early (angry, first phase) still lands, at half the effect; the minimum effect applies to the first explanation.
- After it the actor prompt leaves out the discharge demand and says not to ask to go home again.
- The day review of the debrief names the moment.

Run from Tools/AiServer:  .venv/Scripts/python.exe tests/test_understood.py
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "tests"))

from engine import Engine  # noqa: E402
import debrief  # noqa: E402

FAILED: list[str] = []


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


class FakeLlm:
    """Classifier: the labels queued for the next sentence. Actor: a neutral line; remembers the actor prompt."""

    def __init__(self):
        self.next_labels: list[str] = []
        self.system = ""
        self.n = 0

    def chat_json(self, system, messages, schema, role="actor"):
        if role == "classifier":
            text = messages[0]["content"].split("NEW sentence:\n")[-1].strip().strip('"')
            labels, self.next_labels = self.next_labels, []
            return {"labels": labels, "evidence_quote": text if labels else "", "off_topic": False, "unsafe": False}
        self.system = system
        self.n += 1
        return {"reply": f"Mm, line {self.n}.", "emotion": "Sad", "animation": "Sad", "pose": "Unchanged",
                "facts_used": [], "accepts": False}

    def last_usage(self):
        return {}


WHY = "The infection around your new knee still needs the antibiotics through the drip, that's why you stay."


def main() -> int:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    eng.vary = False
    rules = eng.scenario("disappointed_patient").raw["rules"]["understood"]

    # 1. angry day, first phase: too early, still lands at half
    s, _ = eng.start_session("disappointed_patient", "Sam", day="angry+fine+dog+baker+lying")
    check(s.phase == "B1_withdrawn", f"starts in the first phase ({s.phase})")
    before = (s.anger, s.trust)
    llm.next_labels = ["explained_why_staying"]
    r = eng.run_turn(s, WHY)
    check(s.knows_why_turn == 1, f"knows why in turn 1 ({s.knows_why_turn})")
    check(s.anger < before[0] and s.trust > before[1],
          f"too early still lands: tension {before[0]}->{s.anger}, trust {before[1]}->{s.trust}")
    check(before[0] - s.anger <= abs(rules["min_effect"]["tension"]), "too early lands at most half of the minimum")
    check("Grudgingly" in llm.system, "the actor gets the angry note (grudgingly)")
    check("you have to stay, you are stuck in this bed" not in llm.system and "Do not ask again when you can go home" in llm.system,
          "the discharge demand is gone from the prompt")
    check(any("understands why he stays" in n for n in r["notes"]), "the turn notes say he understood")

    # 2. explained again: no second note, the turn stays
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, "Again: it's the infection in your knee, it needs a few more days.")
    check(s.knows_why_turn == 1, "the moment stays in turn 1")
    check("Grudgingly" not in llm.system, "no second acknowledgment note")
    llm.next_labels = []
    eng.run_turn(s, "How was your night?")
    check("Do not ask again when you can go home" in llm.system, "later turns still leave out the demand")

    # 3. sad day, later phase: at least the minimum effect
    s, _ = eng.start_session("disappointed_patient", "Sam", day="sad+fine+dog+baker+lying")
    s.phase = "B2_opening_up"
    before = s.anger
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, WHY)
    check(before - s.anger >= abs(rules["min_effect"]["tension"]), f"sad, B2: tension -{before - s.anger} (min 4)")
    check("quietly" in llm.system, "the actor gets the sad note")

    # 4. no explanation, no change
    s, _ = eng.start_session("disappointed_patient", "Sam", day="afraid+fine+dog+baker+lying")
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "How are you feeling today?")
    check(s.knows_why_turn is None, "without an explanation he does not know why")
    check("Do not ask again when you can go home" not in llm.system, "and the prompt keeps his wish to go home")

    # 5. hard of hearing: a long explanation he only half heard is not the moment yet; a short one is
    s, _ = eng.start_session("disappointed_patient", "Sam", day="sad+fine+dog+dock_worker+lying")
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, WHY + " We check it every few hours and the doctor comes by tonight to look at it with you.")
    check(s.knows_why_turn is None, "a long explanation he did not hear well is not the moment")
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, "Your knee is infected. The drip needs a few more days.")
    check(s.knows_why_turn == 2, f"said again, short: he understands ({s.knows_why_turn})")

    # 6. the debrief names it
    s, _ = eng.start_session("disappointed_patient", "Sam", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, WHY)
    review = debrief.day_review(s, s.scenario) or {}
    check(any("understood why he has to stay" in l for l in review.get("lines_en", [])),
          "the day review says he understood why he has to stay")

    print()
    print("ALL PASSED" if not FAILED else f"{len(FAILED)} FAILED")
    return 1 if FAILED else 0


if __name__ == "__main__":
    sys.exit(main())
