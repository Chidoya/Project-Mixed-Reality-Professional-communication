"""Fast checks of the optional engine rules, without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_engine_rules.py

Checks: every scenario still loads (Liam's ones too) and sends meta; max_labels_per_turn keeps critical and costly
labels first; drop_if_any drops a label (a walk is not a small step); min_turns holds a phase; the defaults (no
max_labels_per_turn, no min_turns) behave as before; a false discharge promise moves the meters before it ends.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

from engine import Engine  # noqa: E402

FAILED: list[str] = []


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


class FakeLlm:
    """Classifier: the labels queued for the next sentence. Actor: a new neutral line every time."""

    def __init__(self):
        self.next_labels: list[str] = []
        self.next_accepts = False
        self.next_reply = ""
        self.n = 0

    def chat_json(self, system, messages, schema, role="actor"):
        if role == "classifier":
            text = messages[0]["content"].split("NEW sentence:\n")[-1].strip().strip('"')
            labels, self.next_labels = self.next_labels, []
            return {"labels": labels, "evidence_quote": text if labels else "", "off_topic": False, "unsafe": False}
        self.n += 1
        words = ["Hm", "Maybe", "Okay", "Well", "I see", "Right", "Fine", "Perhaps", "Alright", "Mm", "Yes", "Sure",
                 "Huh", "Oh", "So", "True"]
        reply = self.next_reply or f"{words[self.n % len(words)]}, line number {'abcdefghijklmnopqrstuvwxyz'[self.n % 26]}."
        accepts, self.next_accepts, self.next_reply = self.next_accepts, False, ""
        return {"reply": reply, "emotion": "Sad", "animation": "Sad", "pose": "Unchanged", "facts_used": [],
                "accepts": accepts}

    def last_usage(self):
        return {}


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    eng.vary = False  # deterministic phase limits (less-scripted-patient variation is tested on its own)

    # 1. every scenario loads and sends meta
    for path in sorted((HERE / "scenarios").glob("*.json")):
        s, opening = eng.start_session(path.stem)
        meta = opening.get("meta", {})
        check(bool(meta.get("progress", {}).get("phases")), f"{path.stem} loads and sends meta.progress")
        check(isinstance(meta.get("guide"), list) and "case" in meta, f"{path.stem} sends meta.case and meta.guide")

    meta = Engine.scenario_meta(eng.scenario("disappointed_patient"))
    check("GOAL" in meta["case"]["text"] and "promises" in meta["case"]["text"], "disappointed_patient has a case with a goal list")
    check(len(meta["guide"]) >= 5 and all(g["title"] and g["text"] for g in meta["guide"]), "disappointed_patient has 5 guide hints")
    check(Engine.scenario_meta(eng.scenario("angry_daughter"))["case"]["text"] == "", "a scenario without a case sends an empty one")

    # 2. defaults: Liam's angry_daughter has no max_labels_per_turn and no min_turns
    sc = eng.scenario("angry_daughter")
    check("max_labels_per_turn" not in sc.rules and all("min_turns" not in p for p in sc.phases),
          "angry_daughter uses the defaults (no label limit, no min_turns)")
    s, _ = eng.start_session("angry_daughter")
    many = [n for n in ("named_emotion", "asked_open_question", "summarized", "apologized_sincerely") if n in sc.labels]
    llm.next_labels = list(many)
    r = eng.run_turn(s, "I can see you're worried, what happened? So nobody told you, I'm sorry.")
    check(r["labels"] == many, f"without max_labels_per_turn every label counts ({r['labels']})")

    # 3. disappointed_patient: max 2 labels, costly first
    dp = eng.scenario("disappointed_patient")
    check(dp.rules.get("max_labels_per_turn") == 2, "disappointed_patient keeps at most 2 labels per turn")
    s, opening = eng.start_session("disappointed_patient")
    llm.next_labels = ["named_emotion", "asked_open_question", "summarized", "dismissive"]
    r = eng.run_turn(s, "I see you're sad, what matters to you? So you miss her. Anyway, there will be other birthdays.")
    check(r["labels"] == ["named_emotion", "dismissive"], f"max 2: the costly label stays ({r['labels']})")

    # 4. drop_if_any: a walk is not a small step
    s, _ = eng.start_session("disappointed_patient")
    llm.next_labels = ["motivated_small_step"]
    r = eng.run_turn(s, "How about a short walk together in the corridor?")
    check(r["labels"] == [], f"a walking suggestion does not score ({r['labels']})")
    llm.next_labels = ["motivated_small_step"]
    r = eng.run_turn(s, "Shall I help you sit up a little and get you something to drink?")
    check(r["labels"] == ["motivated_small_step"], f"a small step in bed scores ({r['labels']})")

    # 5. min_turns: B1 needs 3 turns even when the condition is met at once
    s, _ = eng.start_session("disappointed_patient")
    s.anger, s.trust = 40, 60
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see how sad you are.")
    check(s.phase == "B1_withdrawn", f"turn 1: still B1 because of min_turns ({s.phase})")
    eng.run_turn(s, "Mm.")
    check(s.phase == "B1_withdrawn", f"turn 2: still B1 ({s.phase})")
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "What would help you today?")
    check(s.phase == "B2_opening_up", f"turn 3: B1 -> B2 ({s.phase})")

    # 6. false discharge promise: the meters move, then the scenario ends
    s, _ = eng.start_session("disappointed_patient")
    t0, tr0 = s.anger, s.trust
    llm.next_labels = ["false_discharge_promise"]
    r = eng.run_turn(s, "I'll ask the doctor to discharge you early so you can go to the party.")
    check(r["ended"] == "critical_error" and s.anger > t0 and s.trust < tr0,
          f"false discharge promise: tension {t0}->{s.anger}, trust {tr0}->{s.trust}, ended {r['ended']}")

    check(r["emotion"] != "Happy", f"no happy face after a false discharge promise ({r['emotion']})")
    s, _ = eng.start_session("disappointed_patient")
    s.anger = 10  # LOW band: Happy is allowed there
    s.last_labels = ["dismissive"]
    out = eng._finish(s, {"turn": 1, "labels": [], "tokens": {}, "before": s.snapshot()}, {}, 0.0,
                      reply="Fine.", emotion="Happy", fallback=True)
    check(out["emotion"] != "Happy", f"a fixed happy line after lost trust is not happy ({out['emotion']})")

    # 6b. upgrade_to: a false promise about going home is the critical one
    s, _ = eng.start_session("disappointed_patient")
    llm.next_labels = ["false_promise"]
    r = eng.run_turn(s, "Don't worry, I'll ask the doctor to discharge you early so you can go to the party.")
    check(r["labels"] == ["false_discharge_promise"] and r["ended"] == "critical_error",
          f"false_promise about discharge is upgraded to the critical label ({r['labels']}, {r['ended']})")
    s, _ = eng.start_session("disappointed_patient")
    llm.next_labels = ["false_promise"]
    r = eng.run_turn(s, "I promise everything will be fine.")
    check(r["labels"] == ["false_promise"] and r["ended"] is None, f"an ordinary false promise stays ({r['labels']})")

    # 7. the doctor's visit is a timeline, not a false promise (the label exists)
    check("gave_concrete_timeline" in dp.labels and dp.labels["gave_concrete_timeline"]["trust"] > 0,
          "gave_concrete_timeline is a positive label in disappointed_patient")

    days_checks(eng, llm)
    bedside_checks(eng, llm)
    birthday_checks(eng)
    less_scripted_checks(eng, llm)
    chart_checks(eng)

    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


def days_checks(eng: Engine, llm: FakeLlm) -> None:
    """varied-patient-day: a day per playthrough (mood, body, hidden worry) laid over the scenario."""
    dp = eng.scenario("disappointed_patient")
    plain, _ = eng.start_session("disappointed_patient")
    check(plain.day is None and plain.scenario is dp, "no day asked: the plain scenario, as before")

    # a forced day changes the opening, the final condition, the bands, the labels and the clues
    s, op = eng.start_session("disappointed_patient", day="angry+nauseous+dog")
    sc = s.scenario
    check(s.day["id"].startswith("angry+nauseous+dog+") and op["day"]["id"] == s.day["id"] and s.day["person"], f"forced day kept, person drawn ({s.day['id']})")
    check(op["reply"] != dp.data["opening"]["reply"] and op["emotion"] == "Angry",
          f"angry opening: {op['reply']!r} ({op['emotion']})")
    last = next(p for p in sc.phases if p.get("next") == "END")
    check(set(last["condition"]["labels_this_turn_any"]) == {"motivated_small_step", "offered_alternative_connection",
                                                             "helped_with_worry"},
          "angry: final condition from the mood + worry help")
    check("Angry" in sc.band_for(75)["allowed_emotions"], "angry: the HIGH band may show anger")
    check(op["day"]["room_clues"] == ["tray_pushed_away"] and op["day"]["declines"] == ["give_water"],
          f"clues and declines of the day ({op['day']})")
    check("Max" in sc.labels["helped_with_worry"]["description"], "worry help label describes the dog")
    check(sc.labels["named_emotion"]["tension"] == -8 and dp.labels["named_emotion"]["tension"] == -6,
          "angry: naming the emotion helps more, the plain scenario is unchanged")
    check(any("one vague" in l for l in sc.data["persona"]["description"])
          and not any("Max" in l for l in sc.data["persona"]["description"]),
          "persona hints at the worry without telling it")
    check("Max" in eng.stt_hints(s), "the dog's name is a speech hint")
    check(next(i for i in sc.data["rubric"] if i["id"] == 1)["criterion_nl"] == "Erkent zijn frustratie",
          "angry: rubric item 1 is about frustration")
    check(next(i for i in dp.data["rubric"] if i["id"] == 1)["criterion_nl"] == "Erkent zijn verdriet",
          "the plain rubric is unchanged")

    # the worry stays locked until an open question (or named emotion) AND trust 45
    worry = next(f["text"] for f in sc.data["facts"] if f.get("worry"))
    check(worry not in s.unlocked_facts, "worry locked at the start")
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "What is on your mind today?")
    check(worry not in s.unlocked_facts, f"open question with low trust ({s.trust}): still locked")
    s.trust = 50
    llm.next_labels = []
    eng.run_turn(s, "Okay.")
    check(worry in s.unlocked_facts and s.worry_discovered is not None, "open question earlier + trust 50: unlocked")
    s2, _ = eng.start_session("disappointed_patient", day="sad+fine+dog")
    s2.trust = 60
    llm.next_labels = []
    eng.run_turn(s2, "Do you want the window open?")
    check(not any(f.get("worry") and f["text"] in s2.unlocked_facts for f in s2.scenario.data["facts"]),
          "trust 60 without an open question: still locked")

    # the meta draws a day with night notes, and never names the mood or the worry
    meta = eng.meta_for("disappointed_patient", "afraid+high_pain+losing_leg")
    text = meta["case"]["text"]
    check("Night shift notes" in text and "Pain 7/10" in text and "call bell" in text, "meta: night notes in the case text")
    night = text[text.index("Night shift notes"):].lower()
    check("afraid" not in night and "brother" not in text.lower() and "Find out what worries him most" in text
          and "Think of another way to be part of the birthday" not in text,
          "meta: no mood word, no worry, neutral goal line")
    check(meta["day"]["id"].startswith("afraid+high_pain+losing_leg+"), "meta: day id to send back")
    check("Night shift notes" not in eng.meta_for("disappointed_patient")["case"]["text"], "meta without a day: no notes")

    # random draws: every option appears, avoid_worry is never drawn again, unknown names fail
    seen = {"mood": set(), "body": set(), "worry": set()}
    for _ in range(300):
        d = dp.draw_day("random")
        for k in seen:
            seen[k].add(d[k])
    check(seen == {"mood": {"sad", "afraid", "angry"}, "body": {"fine", "high_pain", "bad_night", "nauseous"},
                   "worry": {"birthday", "dog", "wife_dementia", "losing_leg"}}, f"random draws reach every option")
    check(all(dp.draw_day("random", avoid_worry="dog")["worry"] != "dog" for _ in range(200)),
          "avoid_worry is never drawn")
    check(dp.draw_day("afraid")["mood"] == "afraid", "a partial day draws the rest")
    try:
        dp.draw_day("happy+fine+dog")
        check(False, "an unknown mood is refused")
    except ValueError:
        check(True, "an unknown mood is refused")
    check(eng.scenario("aggressive_patient").draw_day("random") is None, "a scenario without days ignores the day")

    # the day and the worry are in the saved transcript
    tr = eng.transcript(s)
    check(tr["day"]["id"].startswith("angry+nauseous+dog") and tr["worry_discovered"] is not None,
          "transcript has the day and the worry")


def bedside_checks(eng: Engine, llm: FakeLlm) -> None:
    """bedside-actions: which action the nurse offers, whether the patient accepts, and the event with a reaction."""
    dp = eng.scenario("disappointed_patient")
    check(eng.offered_action(dp, "Shall I help you sit up a little?") == "sit_up", "offer: sit up")
    check(eng.offered_action(dp, "Would you like something to drink?") == "give_water", "offer: a drink")
    check(eng.offered_action(dp, "I won't make you sit up.") == "", "a negated offer is no offer")
    check(eng.offered_action(dp, "What is on your mind today?") == "", "an open question offers nothing")

    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday")
    s.anger = 50
    llm.next_accepts, llm.next_reply = True, "I could use a drink, thank you."
    r = eng.run_turn(s, "Would you like a glass of water?")
    check(r["offered_action"] == "give_water" and r["accepts"] is True, f"offered and accepted ({r['offered_action']}, {r['accepts']})")
    llm.next_accepts = True
    r = eng.run_turn(s, "How are you feeling now?")
    check(r["offered_action"] == "" and r["accepts"] is False, "no offer: accepts is false even if the model says true")

    s, _ = eng.start_session("disappointed_patient", day="sad+nauseous+birthday")
    s.anger = 50
    llm.next_accepts, llm.next_reply = True, "Okay, thank you."
    r = eng.run_turn(s, "Shall I get you some water?")
    check(r["accepts"] is False and any("declines it today" in n for n in r["notes"]), "nauseous: water is declined")

    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday")
    s.anger = 50
    llm.next_accepts, llm.next_reply = True, "No, not now."
    r = eng.run_turn(s, "Shall I help you sit up?")
    check(r["accepts"] is False, "a reply that starts with no is no")
    s.anger = 90
    llm.next_accepts, llm.next_reply = True, "Fine."
    r = eng.run_turn(s, "Shall I help you sit up?")
    check(r["accepts"] is False, "VERY_HIGH tension: no")

    before = (s.anger, s.trust)
    ev = eng.apply_event(s, "helped_sit_up")
    check(ev["kind"] == "event" and ev["reply"] in dp.data["events"]["helped_sit_up"]["reactions"]
          and (s.anger, s.trust) == before, f"event: logged, a reaction line, no effect on the meters ({ev['reply']!r})")
    ev2 = eng.apply_event(s, "helped_sit_up")
    check(ev2["reply"] != ev["reply"], "the reaction is not the same twice in a row")
    from debrief import run_debrief
    plain_score = run_debrief(llm, s)["total_score"]
    s.turns = [t for t in s.turns if t.get("kind") != "event"]
    s.debrief = None
    check(run_debrief(llm, s)["total_score"] == plain_score, "events do not change the debrief score")


def birthday_checks(eng: Engine) -> None:
    """varied-patient-day 4: the birthday is only a worry; other days do not push the granddaughter."""
    dp = eng.scenario("disappointed_patient")
    for mood in ("sad", "afraid", "angry"):
        sc = dp.with_day(dp.draw_day(f"{mood}+fine+dog"))
        pushed = ([p["actor_goal"] for p in sc.phases] + [b["instruction"] for b in sc.bands]
                  + [f["text"] for f in sc.data["facts"] if f["tier"] == "always"]
                  + list(sc.data["persona"]["description"])
                  + [l for l in sc.data["case"]["lines"]])
        leaks = [x for x in pushed if any(w in x.lower() for w in ("granddaughter", "birthday", "party", "emma"))]
        check(not leaks, f"{mood}+dog: nothing pushes the birthday ({leaks[:2]})")
        emma = [f["text"] for f in sc.data["facts"]] + list(sc.data.get("known_names", []))
        check(not any("Emma" in x or "card" in x for x in emma), f"{mood}+dog: no card and no Emma (patient-view-follows-day)")
    sc = dp.with_day(dp.draw_day("angry+fine+birthday"))
    lines = " ".join(sc.data["persona"]["description"])
    check("frustrated" in lines and "Missing Emma's party" in lines and sc.data["opening"]["emotion"] == "Angry",
          "angry+birthday: an angry patient who misses the party")
    item5 = next(r for r in sc.data["rubric"] if r["id"] == 5)
    check("video call" in item5["feedback_en"]["2"], "birthday day: rubric item 5 keeps the video call texts")
    item5_dog = next(r for r in dp.with_day(dp.draw_day("sad+fine+dog")).data["rubric"] if r["id"] == 5)
    check("granddaughter" not in item5_dog["feedback_en"]["0"], "dog day: rubric item 5 is neutral")


def chart_checks(eng: Engine) -> None:
    """patient-file-page: the clipboard gets a patient file with the diagnosis and today's status of the drawn day."""
    print("\n== patient file")
    meta = eng.meta_for("disappointed_patient", "sad+high_pain+dog+baker")
    chart = meta.get("chart", {})
    check(chart.get("title") == "PATIENT FILE: ROOM 1A" and "cellulitis" in chart.get("text", ""), "the file names the diagnosis")
    check("CRP" in chart["text"] and "Pain 7/10" in chart["text"], "the file has the course and today's status (high pain)")
    check("Pain 2/10" in eng.meta_for("disappointed_patient", "angry+fine+birthday")["chart"]["text"], "a fine day has its own status")
    words = ("dog", "wife", "brother", "granddaughter", "birthday", "baker", "Emma", "Anna", "Max")
    leaks = [w for w in words if w.lower() in chart["text"].lower()]
    check(not leaks, f"the file does not give away the worry or the person ({leaks})")
    check("Pain" not in eng.meta_for("disappointed_patient")["chart"]["text"], "without a day: no status of today")


def less_scripted_checks(eng: Engine, llm: FakeLlm) -> None:
    """less-scripted-patient: repetition works less, too early does not land, variation, the person of the day."""
    dp = eng.scenario("disappointed_patient")

    # repetition: named_emotion on a sad day -6/+5, then half, then nothing
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker")
    steps = []
    for _ in range(3):
        before = (s.anger, s.trust)
        llm.next_labels = ["named_emotion"]
        r = eng.run_turn(s, "I can see you are sad.")
        steps.append((before[0] - s.anger, s.trust - before[1]))
    check(steps == [(6, 5), (3, 2), (0, 0)], f"named_emotion 3x: full, half, nothing ({steps})")
    check(any("trick" in n for n in s.actor_notes), "third time: the actor may say it feels like a trick")
    before = (s.anger, s.trust)
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "What is on your mind today?")
    check((before[0] - s.anger, s.trust - before[1]) == (5, 5), "another technique still has its full (sad) effect")
    before = s.anger
    llm.next_labels = ["dismissive"]
    eng.run_turn(s, "Don't be like that.")
    llm.next_labels = ["dismissive"]
    eng.run_turn(s, "Don't be like that.")
    check(s.anger - before == 16, f"harmful effects are never reduced ({s.anger - before})")

    # too early: a small step in B1 has no effect and does not count
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker")
    before = (s.anger, s.trust)
    llm.next_labels = ["motivated_small_step"]
    r = eng.run_turn(s, "Shall I help you sit up?")
    check(r.get("too_early") == ["motivated_small_step"] and (s.anger, s.trust) == before
          and "motivated_small_step" not in s.labels_ever, f"small step in B1: too early, no effect ({r.get('too_early')})")
    check(any("before you feel heard" in n for n in s.actor_notes), "the actor reacts to being rushed")
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "You look sad.")
    check(not s.actor_notes, "the actor notes are for one turn only")
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+baker")
    before = s.anger
    llm.next_labels = ["explained_why_staying"]
    r = eng.run_turn(s, "You have to stay for the antibiotics.")
    check(r.get("too_early") == ["explained_why_staying"] and s.anger == before, "angry day: explaining in B1 is too early")
    s, _ = eng.start_session("disappointed_patient", day="afraid+fine+dog+baker")
    before = s.anger
    llm.next_labels = ["explained_why_staying"]
    r = eng.run_turn(s, "You have to stay for the antibiotics.")
    check(not r.get("too_early") and s.anger < before, "afraid day: explaining in B1 helps")

    # variation: drawn per session, within range, never fewer turns, saved
    var = [Engine.draw_variation(dp) for _ in range(200)]
    flat = [v for d in var for v in d.values()]
    check(var[0] and set(var[0]) == {"B1_withdrawn", "B2_opening_up", "B3_considering"}, f"variation per phase ({list(var[0])})")
    check(all(-4 <= v["tension"] <= 4 and -4 <= v["trust"] <= 4 and v["turns"] in (0, 1) for v in flat)
          and len({v["tension"] for v in flat}) > 3, "offsets in range, extra turns 0 or 1")
    eng.vary = True
    s, _ = eng.start_session("disappointed_patient")
    eng.vary = False
    check(s.variation and eng.transcript(s)["variation"] == s.variation, "variation is drawn at start and saved")

    # the person of the day
    seen = {dp.draw_day("random")["person"] for _ in range(300)}
    check(seen == set(dp.days["persons"]), f"every person can be drawn ({sorted(seen)})")
    sc = dp.with_day(dp.draw_day("sad+fine+dog+dock_worker"))
    check(any("port" in l for l in sc.data["persona"]["description"])
          and any(f["tier"] == "asked" and "port" in f["text"] for f in sc.data["facts"]),
          "the person adds persona lines and an asked fact")
    family = [n for n, p in dp.days["persons"].items()
              if any(w in " ".join(p["persona"]).lower() for w in ("wife", "dog", "brother", "granddaughter"))]
    check(not family, f"persons name no family of a worry ({family})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker")
    for text in ("What is on your mind?", "Tell me more."):
        llm.next_labels = ["asked_open_question"]
        eng.run_turn(s, text)
    eng.run_turn(s, "Who is the card on your nightstand from?")
    check(not any("Emma" in f or "card" in f for f in s.unlocked_facts), "patient-view-follows-day: no card fact on a dog day")
    check(eng.scenario("aggressive_patient").rules.get("repeat_factors") is None, "other scenarios keep their rules")


if __name__ == "__main__":
    main()
