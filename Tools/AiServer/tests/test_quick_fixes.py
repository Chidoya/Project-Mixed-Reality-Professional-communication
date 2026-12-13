"""Fast checks of change conversation-quick-fixes, without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_quick_fixes.py

Checks: the echo guard (the patient's own line heard back is no turn), no "X" for the nurse (a vocative X is cut in
Python), the critical reaction per day, reaction lines for insults and off-topic talk, the animation from the emotion,
"replaces" between labels of one sentence, and the quote clean-up without a second classifier call.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

from engine import ActorOutput, Engine, echo_of, repair_vocative_x  # noqa: E402

FAILED: list[str] = []


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


class FakeLlm:
    """Classifier: the labels (and optional quote, off_topic, unsafe) queued for the next sentence. Actor: the queued
    replies in order, otherwise a new neutral line. Counts the calls per role and keeps the last system prompt."""

    def __init__(self):
        self.next_labels: list[str] = []
        self.next_quote: str | None = None
        self.next_off_topic = False
        self.next_unsafe = False
        self.replies: list[str] = []
        self.emotion = "Sad"
        self.calls = {"classifier": 0, "actor": 0}
        self.last_system = {"classifier": "", "actor": ""}
        self.n = 0

    def chat_json(self, system, messages, schema, role="actor"):
        self.calls[role] = self.calls.get(role, 0) + 1
        self.last_system[role] = system
        if role == "classifier":
            if "nurse_promises_it" in schema.get("properties", {}):
                return {"nurse_promises_it": True}
            text = messages[0]["content"].split("NEW sentence:\n")[-1].strip().strip('"')
            labels, self.next_labels = self.next_labels, []
            quote = self.next_quote if self.next_quote is not None else (text if labels else "")
            self.next_quote = None
            out = {"labels": labels, "evidence_quote": quote, "off_topic": self.next_off_topic,
                   "unsafe": self.next_unsafe}
            self.next_off_topic = self.next_unsafe = False
            return out
        self.n += 1
        words = ["Hm", "Maybe", "Okay", "Well", "I see", "Right", "Fine", "Perhaps", "Alright", "Mm", "Yes", "Sure"]
        reply = self.replies.pop(0) if self.replies else \
            f"{words[self.n % len(words)]}, line number {'abcdefghijklmnopqrstuvwxyz'[self.n % 26]}."
        out = {"reply": reply, "emotion": self.emotion, "pose": "Unchanged", "facts_used": [], "accepts": False}
        if "animation" in schema.get("properties", {}):
            out["animation"] = "Sad"
        return out

    def last_usage(self):
        return {}


def echo_checks(eng: Engine, llm: FakeLlm) -> None:
    """Echo guard: the opening heard back is an echo, a reflection in the student's own words is not."""
    s, op = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    opening = op["reply"]
    check(echo_of(s, opening) == opening, f"the opening line itself is an echo ({opening!r})")
    check(bool(echo_of(s, "What's the point, I just want to stay in bed and go home")) or "point" not in opening.lower(),
          "the opening without punctuation (as Whisper writes it) is an echo")
    check(echo_of(s, "You just want to go home, and today feels pointless?") == "",
          "a reflection in the student's own words is not an echo")
    check(echo_of(s, "Go home") == "", "a short transcript (under 5 words) is never an echo")
    llm.replies = ["Morning. Nobody tells me anything in this place."]
    eng.run_turn(s, "Good morning, I'm Jalil, your nurse today.")
    reply = s.history[-1]["text"]
    turns, history = len(s.turns), len(s.history)
    check(echo_of(s, "nobody tells me anything in this place") == reply, f"his last reply heard back is an echo ({reply!r})")
    check(len(s.turns) == turns and len(s.history) == history and not s.echoes,
          "echo_of itself changes nothing in the session")
    check("echoes" in eng.transcript(s), "the saved transcript has an echoes list")
    server_echo_checks(eng)


class FakeStt:
    """Stands in for Whisper in /turn/audio: returns the queued transcript."""

    def __init__(self):
        self.transcript = ""

    def transcribe_detailed(self, wav_bytes, hints=None):
        return self.transcript, 0.0


def server_echo_checks(eng: Engine) -> None:
    """/turn/audio with a fake Whisper: an echo returns {"echo": true}, logs it in session.echoes, and adds no turn."""
    from fastapi.testclient import TestClient
    import server
    server.engine = eng
    server.stt = FakeStt()
    s, op = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    server.sessions[s.id] = s
    client = TestClient(server.app)  # without "with": the lifespan (Whisper, Piper, warm-up) does not run
    server.stt.transcript = "What's the point, I just want to stay in bed and go home"
    r = client.post("/turn/audio", data={"session_id": s.id}, files={"audio": ("a.wav", b"RIFF", "audio/wav")}).json()
    check(r.get("echo") is True and not s.turns and len(s.echoes) == 1 and s.echoes[0]["line"] == op["reply"],
          f"/turn/audio: the opening heard back is an echo, no turn, logged in session.echoes ({r})")
    check(s.anger == op["anger"] and s.trust == op["trust"], "an echo changes neither tension nor trust")


def x_checks(eng: Engine, llm: FakeLlm) -> None:
    """Never "X" for the nurse: a vocative X is cut in Python, any other X is rejected; X-ray stays."""
    check(repair_vocative_x("I was a baker, Mr. X. Now I can't do anything.") == "I was a baker. Now I can't do anything.",
          "'I was a baker, Mr. X. Now...' loses the Mr. X")
    check(repair_vocative_x("Thank you, nurse X.") == "Thank you.", "'Thank you, nurse X.' loses the X")
    check(repair_vocative_x("X, I just want to go home.") == "I just want to go home.", "a leading vocative X is cut")
    check(repair_vocative_x("I was a baker, Mister X, and now I lie here.") == "I was a baker, and now I lie here.",
          "a vocative X in the middle is cut")
    check(repair_vocative_x("They took an X-ray of my knee.") == "They took an X-ray of my knee.", "X-ray stays unchanged")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying", nurse_name="Jalil")
    check(eng._content_problem(s, "They took an X-ray of my knee.", [], "hello") == "", "an X-ray passes the check")
    check(eng._content_problem(s, "Mr. X told me to wait.", [], "hello") != "", "'Mr. X told me' is still rejected")
    calls = llm.calls["actor"]
    llm.replies = ["I was a baker, Mr. X. Now I can't do anything."]
    r = eng.run_turn(s, "What did you do for work?")
    check(r["reply"] == "I was a baker. Now I can't do anything." and llm.calls["actor"] == calls + 1,
          f"the actor's 'Mr. X' is repaired without a second model call ({r['reply']!r})")


def critical_checks(eng: Engine, llm: FakeLlm) -> None:
    """The reaction to a false discharge promise fits the day: neutral before the worry is known, the worry's line after,
    the emotion of the mood."""
    promise = "Don't worry, I'll ask the doctor to discharge you early so you can go home."
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, promise)
    low = r["reply"].lower()
    check(r["ended"] == "critical_error" and "party" not in low and "max" not in low,
          f"dog day, worry not discovered: neutral line without party or Max ({r['reply']!r})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    s.worry_discovered = 1
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, promise)
    check("Max" in r["reply"] and "party" not in r["reply"].lower(), f"dog day, worry discovered: the dog line ({r['reply']!r})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    s.worry_discovered = 1
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, promise)
    check("party" in r["reply"].lower(), f"birthday day, worry discovered: the party line ({r['reply']!r})")
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+baker+lying")
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, promise)
    check(r["emotion"] == "Angry", f"angry day: the critical reaction is Angry ({r['emotion']})")
    s, _ = eng.start_session("disappointed_patient", day="none")
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, promise)
    check(r["reply"] == "Home? Can you even promise me that?" and r["emotion"] == "Sad",
          f"without a day: the neutral default line ({r['reply']!r}, {r['emotion']})")
    # a scenario whose critical label has no day data keeps its own reaction
    for sid in ("angry_daughter", "doctor_and_family", "poor_prognosis", "aggressive_patient"):
        sc = eng.scenario(sid)
        crit = [sc.labels[n] for n in sc.critical_labels]
        check(all("critical_reaction_worry" not in c and "critical_reaction_emotion" not in c for c in crit),
              f"{sid}: critical labels unchanged (no day reaction data)")


def reaction_checks(eng: Engine, llm: FakeLlm) -> None:
    """An insult or off-topic talk gets a reaction line of the mood, never twice the same in a row."""
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    sad = eng.scenario("disappointed_patient").days["moods"]["sad"]["reactions"]
    s.anger, s.trust = 20, 60  # far below the escalation limit (escalation keeps the actor path)
    llm.next_unsafe = True
    r1 = eng.run_turn(s, "You are pathetic.")
    llm.next_unsafe = True
    r2 = eng.run_turn(s, "Seriously, you are pathetic.")
    check(r1["reply"] in sad["unsafe"] and r2["reply"] in sad["unsafe"] and r1["reply"] != r2["reply"],
          f"two insults in a row: two different unsafe lines of the sad mood ({r1['reply']!r}, {r2['reply']!r})")
    check(r1["fallback_used"] and r1["unsafe"], "an insult still counts as unsafe with a fixed line")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    s.anger, s.trust = 20, 60
    t0 = s.anger
    llm.next_off_topic = True
    r = eng.run_turn(s, "Did you see the football match last night?")
    check(r["reply"] in sad["off_topic"] and s.anger > t0, f"off-topic: an off-topic line, tension rises ({r['reply']!r}, {t0}->{s.anger})")
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+baker+lying")
    s.anger, s.trust = 20, 60
    llm.next_unsafe = True
    r = eng.run_turn(s, "Shut up.")
    angry = eng.scenario("disappointed_patient").days["moods"]["angry"]["reactions"]["unsafe"]
    check(r["reply"] in angry, f"angry day: an angry unsafe line ({r['reply']!r}, {r['emotion']})")
    s, _ = eng.start_session("angry_daughter")
    fallback = eng.scenario("angry_daughter").data["fallback_lines"]
    llm.next_off_topic = True
    r = eng.run_turn(s, "Nice weather today, right?")
    check(r["reply"] in fallback, f"angry_daughter (no reactions) keeps its fallback lines ({r['reply']!r})")


def animation_checks(eng: Engine, llm: FakeLlm) -> None:
    """The model no longer picks the animation: Python sets it from the emotion and the band, without correction notes."""
    schema = ActorOutput.model_json_schema()
    check("animation" not in schema.get("properties", {}) and "animation" not in schema.get("required", []),
          "the actor schema has no animation field")
    check("animation" not in ActorOutput.model_json_schema().get("properties", {}) and ActorOutput.model_validate(
        {"reply": "Hm.", "emotion": "Sad", "pose": "Unchanged", "facts_used": []}).animation == "",
          "a reply without animation validates")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.emotion = "Sad"
    r = eng.run_turn(s, "How are you feeling this morning?")
    check(r["animation"] == "Laying", f"a patient in bed gets Laying ({r['animation']})")
    check(not any("animation" in n and "does not fit" in n for n in r["notes"]), f"no animation correction note ({r['notes']})")
    check("animation" not in llm.last_system["actor"].lower().split("answer as json")[-1],
          "the actor prompt no longer asks for an animation")


def replaces_checks(eng: Engine, llm: FakeLlm) -> None:
    """A stronger label of the same sentence replaces its weaker partner (scenario data "replaces")."""
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["named_emotion", "named_emotion_partial"]
    r = eng.run_turn(s, "I can see you're really sad and disappointed. That must be hard.")
    check(r["labels"] == ["named_emotion"], f"named_emotion replaces named_emotion_partial ({r['labels']})")
    check("named_emotion_partial" not in s.label_counts and s.label_counts.get("named_emotion") == 1,
          f"the weaker label is not counted ({s.label_counts})")
    llm.next_labels = ["offered_support", "motivated_small_step"]
    r = eng.run_turn(s, "Shall I help you sit up a little?")
    check(r["labels"] == ["motivated_small_step"], f"a concrete small step replaces generic offered_support ({r['labels']})")
    llm.next_labels = ["named_emotion_partial"]
    r = eng.run_turn(s, "This must be a lot for you.")
    check(r["labels"] == ["named_emotion_partial"], f"alone, the weaker label still counts ({r['labels']})")


def quote_checks(eng: Engine, llm: FakeLlm) -> None:
    """The classifier's quote is cleaned and matched in Python, with one classifier call per sentence."""
    cases = [
        ("It sounds like today hurts a lot. What is on your mind?",
         'hurts a lot. What is on your mind?"}**\n- **labels**: asked_open_question',
         "hurts a lot. What is on your mind?"),
        ("Let me get you something to drink first. How does that sound?",
         'get you something to drink first. How does that sound?"}**<br>- **off_topic**: false',
         "get you something to drink first. How does that sound?"),
    ]
    for text, raw, want in cases:
        s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
        calls = llm.calls["classifier"]
        llm.next_labels, llm.next_quote = ["asked_open_question"], raw
        r = eng.run_turn(s, text)
        check(r["evidence_quote"] == want and llm.calls["classifier"] == calls + 1,
              f"quote with trailing markdown is cleaned, one classifier call ({r['evidence_quote']!r}, "
              f"{llm.calls['classifier'] - calls} calls)")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels, llm.next_quote = ["asked_open_question"], "what is really on your mind today"
    r = eng.run_turn(s, "Tell me, what is on your mind today?")
    check(r["evidence_quote"] == "on your mind today?",  # "on your mind today" (4 words) beats "what is" (2)
          f"a paraphrased quote becomes the longest shared run of words ({r['evidence_quote']!r})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels, llm.next_quote = ["asked_open_question"], "something completely different"
    r = eng.run_turn(s, "How are you doing?")
    check(r["evidence_quote"] == "How are you doing?" and any("using the whole sentence" in n for n in r["notes"]),
          "no shared words: the whole sentence, marked as uncertain")


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    eng.vary = False

    echo_checks(eng, llm)
    x_checks(eng, llm)
    critical_checks(eng, llm)
    reaction_checks(eng, llm)
    animation_checks(eng, llm)
    replaces_checks(eng, llm)
    quote_checks(eng, llm)

    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
