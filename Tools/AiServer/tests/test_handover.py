"""shift-handover: fast checks of the night nurse's handover, without Ollama.

    .venv\\Scripts\\python tests\\test_handover.py

Checks, for every mood x body x start of disappointed_patient (worry and person drawn): the handover has 4 to 6 lines,
starts with the intro and ends with the closing, has the mood's and the body's line, tells nothing of the hidden worry
or the person, and is the same day as the clipboard (meta_for gives both). Also: /speak's voice exists and speaks.
"""
from __future__ import annotations

import itertools
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

from engine import Engine  # noqa: E402

FAILED: list[str] = []
SCENARIO = "disappointed_patient"


def check(ok: bool, what: str) -> None:
    if not ok:
        print("FAIL " + what)
        FAILED.append(what)


def secret_words(days: dict) -> list[str]:
    """Words that would give away the hidden worry or the person (they must be discovered in the conversation)."""
    words = {"brother", "dog", "max", "anna", "wife", "dementia", "birthday", "granddaughter", "lose his leg",
             "amputat"}
    for person in days.get("persons", {}):
        words.update(person.replace("_", " ").split())
    words -= {"worker", "driver"}  # too general on their own; "dock" and "bus" stay
    return sorted(words)


def main() -> int:
    engine = Engine(None, HERE / "scenarios")  # no model needed: meta only
    raw = engine.scenario(SCENARIO).raw
    days, handover = raw["days"], raw["handover"]
    secrets = secret_words(days)
    combos = list(itertools.product(days["moods"], days["bodies"], days["starts"], days["worries"]))
    n = 0
    for mood, body, start, worry in combos:
        spec = f"{mood}+{body}+{worry}+random+{start}"
        meta = engine.meta_for(SCENARIO, spec)
        lines = meta["handover"]["lines"]
        what = f"day {meta['day']['id']}"
        check(5 <= len(lines) <= 7, f"{what}: {len(lines)} lines (want 5 to 7)")
        check(lines[:1] == handover["intro"][:1], f"{what}: starts with the intro")
        check(lines[-1:] == handover["closing"][-1:], f"{what}: ends with the closing")
        check(len(lines) > 1 and lines[1].startswith(handover["state_template"].split("{")[0]),
              f"{what}: the second line says how he is today")
        for group, name in (("moods", mood), ("bodies", body)):
            for line in days[group][name].get("handover", []):
                check(line in lines, f"{what}: has the {group} line of {name}")
        # handover-gives-context: one observation of the worry, never the worry itself
        observation = days["worries"][worry]["observation"]
        check(len(lines) > 1 and lines[-2] == observation, f"{what}: the observation of {worry} comes before the closing")
        found = [w for w in days["worries"][worry].get("forbidden_in_observation", []) if w in observation.lower()]
        check(not found, f"{what}: the observation does not tell the worry (found {found})")
        rest = " ".join(l for l in lines if l != observation).lower()
        found = [w for w in secrets if w in rest]
        check(not found, f"{what}: the other lines tell nothing of the worry or person (found {found})")
        check(observation in (meta.get("case") or {}).get("text", ""),
              f"{what}: the night notes on the clipboard have the observation")
        check(meta["handover"]["voice"] == handover["voice"] and meta["handover"]["speaker"], f"{what}: speaker, voice")
        n += 1
    # a scenario without a handover sends an empty one
    other = next((p.stem for p in (HERE / "scenarios").glob("*.json")
                  if not json.loads(p.read_text(encoding="utf-8")).get("handover")), None)
    if other:
        check(engine.meta_for(other, "none")["handover"]["lines"] == [], f"{other}: no handover, empty lines")
    # the voice of /speak
    voice = handover["voice"]
    check((HERE / "models" / "piper" / f"{voice}.onnx").exists(), f"voice {voice} is in models/piper")
    if "--no-tts" not in sys.argv:
        from speech import TextToSpeech
        tts = TextToSpeech(json.loads((HERE / "config.json").read_text(encoding="utf-8")), HERE / "models")
        wav = tts.synthesize(handover["intro"][0], None, voice, {"": handover.get("length_scale", 1.0)})
        check(wav[:4] == b"RIFF" and len(wav) > 20000, "the intro is spoken as a wav")
    print(f"{n} days checked, {len(FAILED)} failed")
    return 1 if FAILED else 0


if __name__ == "__main__":
    sys.exit(main())
