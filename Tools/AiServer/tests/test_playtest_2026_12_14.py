"""Liam's Quest playtest of 2026-12-14 (fixes without Ollama).
    .venv\\Scripts\\python tests\\test_playtest_2026_12_14.py
- "sad" sounded like "sed": the patient's voice (norman, trained on British phonemes) got the American ae; the American
  sounds it never learned become British ones.
- He never asked what is wrong with his leg (the core of the talk): know_why comes first and makes him ask it.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from speech import BRITISH_FOR_AMERICAN, fix_espeak_voice  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402


def main() -> None:
    from piper import PiperVoice
    models = HERE / "models" / "piper"
    norman = PiperVoice.load(str(models / "en_US-norman-medium.onnx"))
    fix_espeak_voice(norman, "en_US-norman-medium")
    sounds = "".join(p for s in norman.phonemize("I'm sad. Max is my dog, that cat is better.") for p in s)
    check(norman.config.espeak_voice == "en-us" and not set(sounds) & set(BRITISH_FOR_AMERICAN),
          f"norman: American words, no sound he never learned ({sounds})")
    check("sˈad" in sounds, "'sad' with the a he knows, not 'sed'")
    if (models / "en_US-ryan-high.onnx").exists():
        ryan = PiperVoice.load(str(models / "en_US-ryan-high.onnx"))
        fix_espeak_voice(ryan, "en_US-ryan-high")
        check("æ" in "".join(ryan.phonemize("sad")[0]), "a voice trained on American sounds keeps them")

    # the illness: after two replies the first need that shows is understanding his illness (roadmap 44: he knows the
    # diagnosis, he asks to understand it)
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    s, _ = eng.start_session("disappointed_patient", nurse_name="Liam", day="sad+fine+birthday+baker+lying")
    s.interruptions_plan = []
    asked_turn = None
    for i, text in enumerate(["Good morning, I'm Liam, your nurse today.", "How did you sleep?",
                              "It's quite sunny outside today.", "Is the room warm enough?"], start=1):
        eng.run_turn(s, text)
        if "This turn: The doctor already told you" in llm.last_system["actor"] and asked_turn is None:
            asked_turn = i
    check(asked_turn is not None and asked_turn <= 3, f"he asks about his illness early (turn {asked_turn})")
    llm.next_labels = ["explained_why_staying"]
    eng.run_turn(s, "Your leg has an infection around the knee, so you need antibiotics through the drip for a few more days.")
    seen = []
    for text in ["Do you have any questions?", "Shall I open the curtain?", "Okay.", "I'm here."]:
        eng.run_turn(s, text)
        seen.append("This turn: The doctor already told you" in llm.last_system["actor"])
    check(not any(seen), "once it is explained he does not ask again")

    # a high pain day: the pain shows first, then he asks about his illness
    s, _ = eng.start_session("disappointed_patient", nurse_name="Liam", day="afraid+high_pain+dog+dock_worker+lying")
    s.interruptions_plan = []
    # his replies say what the note asked (the fake model does not), so the engine sees the cue in his words
    llm.replies = ["Hm.", "My knee hurts so much today.", "Why does this take so long?", "Hm.", "Hm."]
    order = []
    for text in ["Good morning.", "Is the room warm enough?", "It's sunny today.", "Okay.", "I see."]:
        eng.run_turn(s, text)
        actor = llm.last_system["actor"]
        order.append("leg" if "This turn: The doctor already told you" in actor else "pain" if "This turn: Your knee hurts" in actor else "")
    first = [o for o in order if o]
    # roadmap 44: the afraid opening already asks about his illness, so the first note of a high pain day is the pain
    check(first[:1] == ["pain"] and s.needs["know_why"]["cues"] and s.needs["know_why"]["cues"][0]["turn"] == 0,
          f"high pain day: his opening asks about the illness, the first note is the pain ({order})")

    print("ALL PASSED" if not FAILED else f"{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
