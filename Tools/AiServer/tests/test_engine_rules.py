"""Fast checks of the optional engine rules, without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_engine_rules.py

Checks: every scenario still loads (Liam's ones too) and sends meta; max_labels_per_turn keeps critical and costly
labels first; drop_if_any drops a label (a walk is not a small step); min_turns holds a phase; the defaults (no
max_labels_per_turn, no min_turns) behave as before; a false discharge promise moves the meters before it ends.
"""
from __future__ import annotations

import json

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
    # goodbye-ends-the-talk: the steps of a good talk became the checklist of his needs (meta.checklist)
    items = [i["text"] for i in meta["checklist"]["items"]]
    check(meta["case"]["title"].startswith("GOAL") and "promises" in meta["case"]["text"]
          and "Name the feeling he shows" in items and items[-1] == "Say goodbye",
          f"disappointed_patient has a Goal page with the checklist of his needs ({items})")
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

    # 5. min_turns (optional, the scenarios use none now): B1 with min_turns 2 waits even when the condition is met
    b1 = eng.scenario("disappointed_patient").phase("B1_withdrawn")
    b1["min_turns"] = 2
    s, _ = eng.start_session("disappointed_patient")
    s.anger, s.trust = 40, 60
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see how sad you are.")
    check(s.phase == "B1_withdrawn", f"turn 1: still B1 because of min_turns ({s.phase})")
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "What would help you today?")
    check(s.phase == "B2_opening_up", f"turn 2: B1 -> B2 ({s.phase})")
    del b1["min_turns"]
    s, _ = eng.start_session("disappointed_patient")
    s.anger, s.trust = 40, 60
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see how sad you are.")
    check(s.phase == "B2_opening_up", f"without min_turns: B1 -> B2 in turn 1 when the condition is met ({s.phase})")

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
    reacts_more_checks(eng, llm)
    fewer_wrong_labels_checks(eng, llm)
    debrief_day_checks(eng, llm)
    interrupts_checks(eng, llm)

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
    check(sc.labels["named_emotion"]["tension"] == -10 and dp.labels["named_emotion"]["tension"] == -8,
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
    # handover-gives-context: an observation, never the worry itself; night-note-no-brother (roadmap 43): the brother
    # almost told the worry, so he is no longer in the note
    check("afraid" not in night and "lost his leg" not in text.lower() and "lose" not in night
          and "brother" not in night and "how bad the infection really is" in text
          and "Ask about what he hints at" in [i["text"] for i in meta["checklist"]["items"]]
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
          and s.trust > before[1] and s.anger < before[0],
          f"event: logged, a reaction line, helping him sit up builds trust ({before} -> {(s.anger, s.trust)}, {ev['reply']!r})")
    ev2 = eng.apply_event(s, "helped_sit_up")
    check(ev2["reply"] != ev["reply"], "the reaction is not the same twice in a row")
    from debrief import run_debrief
    import needs as patient_needs
    with_events = run_debrief(llm, s)["total_score"]
    s.turns = [t for t in s.turns if t.get("kind") != "event"]
    s.needs = patient_needs.replay(s.scenario, s.turns, s.scenario.data["opening"]["reply"], s.worry_discovered)
    s.debrief = None
    without = run_debrief(llm, s)["total_score"]
    # patient-needs-debrief (was: "events do not change the debrief score"): helping him sit up meets his need for
    # something to do, so it counts for the small step (item 4)
    check(without < with_events, f"helping him sit up counts as a small step ({without} without the events, "
                                 f"{with_events} with)")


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
    check(chart.get("title") == "PATIENT FILE: ROOM 1A" and "knee replacement" in chart.get("text", ""), "the file names the diagnosis")
    check("antibiotic course started at 7 am" in chart["text"] and "Pain 7/10" in chart["text"], "the file has the treatment and today's status (high pain)")
    check("Pain 2/10" in eng.meta_for("disappointed_patient", "angry+fine+birthday")["chart"]["text"], "a fine day has its own status")
    words = ("dog", "wife", "brother", "granddaughter", "birthday", "baker", "Emma", "Anna", "Max")
    leaks = [w for w in words if w.lower() in chart["text"].lower()]
    check(not leaks, f"the file does not give away the worry or the person ({leaks})")
    check("Pain" not in eng.meta_for("disappointed_patient")["chart"]["text"], "without a day: no status of today")
    sbar_checks(eng)


def sbar_checks(eng: Engine) -> None:
    """patient-sbar-sheet: the file as an SBAR sheet (S, B, A, R) that follows the drawn day."""
    print("\n== SBAR sheet")

    def rows(meta: dict, letter: str) -> dict[str, str]:
        section = next((s for s in meta["sbar"]["sections"] if s["letter"] == letter), {"rows": []})
        return {r["label"]: r["value"] for r in section["rows"]}

    meta = eng.meta_for("disappointed_patient", "sad+high_pain+dog+baker")
    check([s["letter"] for s in meta["sbar"]["sections"]] == ["S", "B", "A", "R"], "four sections S, B, A, R in order")
    check("knee replacement" in rows(meta, "S").get("Diagnosis", "") and "erysipelas" in rows(meta, "S")["Diagnosis"], "S names the diagnosis")
    check("born" not in rows(meta, "S").get("Patient", ""), "S has no date of birth")
    check(rows(meta, "B") == {"Medical history": "hypertension."}, "B holds only the medical history")
    check(rows(meta, "A").get("Mood") == "very down." and "Antibiotics" in rows(meta, "R"), "the mood in A, the antibiotics in R")
    check(rows(meta, "A").get("Pain", "").startswith("7/10") and "Vitals (7 am)" in rows(meta, "A"),
          "a high pain day: pain 7/10 and the vitals in A")
    check("Re-assess the pain" in rows(meta, "R").get("Plan", ""), "the day replaces the plan row, not adds a second one")
    text = json.dumps(meta["sbar"]).lower()
    leaks = [w for w in ("dog", "wife", "brother", "granddaughter", "birthday", "baker", "emma", "anna", "max") if w in text]
    check(not leaks, f"the sheet does not give away the worry or the person ({leaks})")
    bare = eng.meta_for("disappointed_patient")
    check("Pain" not in rows(bare, "A") and "Vitals (7 am)" not in rows(bare, "A"), "without a day: no status of today")
    fall = eng.meta_for("disappointed_patient", "afraid+fine+dog+baker+getting_up")
    check(rows(fall, "A").get("Safety", "").startswith("[x] Fall risk"), "getting up: the fall risk is checked in A")
    check("hard of hearing" in rows(eng.meta_for("disappointed_patient", "sad+fine+dog+farmer"), "A").get("Hearing", ""),
          "a hard-of-hearing person: a Hearing row in A")
    check("GI" in rows(eng.meta_for("disappointed_patient", "sad+nauseous+dog+baker"), "A"), "nauseous: a GI row in A")


def less_scripted_checks(eng: Engine, llm: FakeLlm) -> None:
    """less-scripted-patient: repetition works less, too early does not land, variation, the person of the day."""
    dp = eng.scenario("disappointed_patient")

    # repetition: named_emotion on a sad day -8/+6, then half, then nothing
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker")
    steps = []
    for _ in range(3):
        before = (s.anger, s.trust)
        llm.next_labels = ["named_emotion"]
        r = eng.run_turn(s, "I can see you are sad.")
        steps.append((before[0] - s.anger, s.trust - before[1]))
    check(steps == [(8, 6), (4, 3), (0, 0)], f"named_emotion 3x: full, half, nothing ({steps})")
    check(any("trick" in n for n in s.actor_notes), "third time: the actor may say it feels like a trick")
    before = (s.anger, s.trust)
    llm.next_labels = ["asked_open_question"]
    eng.run_turn(s, "What is on your mind today?")
    check((before[0] - s.anger, s.trust - before[1]) == (6, 6), "another technique still has its full (sad) effect")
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
    # patient-accepts-reason: the first explanation lands at half even when too early; a second one in B1 is too early
    check(not r.get("too_early") and s.anger < before and s.knows_why_turn == 1,
          "angry day: the first explanation in B1 lands a little (he understands)")
    before = s.anger
    llm.next_labels = ["explained_why_staying"]
    r = eng.run_turn(s, "Like I said, the antibiotics need a few more days.")
    check(r.get("too_early") == ["explained_why_staying"] and s.anger == before, "angry day: explaining again in B1 is too early")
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


def interrupts_checks(eng: Engine, llm: FakeLlm) -> None:
    """patient-interrupts: interruptions, his own requests, the video call."""
    from debrief import run_debrief
    import random as _r
    # drawn plans: 0 to 2 interruptions between turn 3 and 8, 2 apart; pain more likely on a high pain day
    sc_day = "sad+high_pain+dog+baker+lying"
    counts, pain = [], 0
    for _ in range(300):
        s, _ = eng.start_session("disappointed_patient", day=sc_day)
        eng.plan_extras(s)
        turns = [i["turn"] for i in s.interruptions]
        counts.append(len(turns))
        pain += any(i["id"] == "pain_peak" for i in s.interruptions)
        assert all(3 <= t <= 8 for t in turns) and all(abs(a - b) >= 2 for a in turns for b in turns if a is not b), turns
    check(set(counts) == {0, 1, 2}, f"0, 1 or 2 interruptions ({sorted(set(counts))})")
    check(pain > 110, f"pain peaks are more likely on a high pain day ({pain}/300, about 89 on a fine day)")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+on_phone")
    for _ in range(50):
        eng.plan_extras(s)
        assert all(i["id"] != "phone_ring" for i in s.interruptions)
    check(True, "no ringing phone when he is already on the phone")
    s, _ = eng.start_session("disappointed_patient", day="sad+nauseous+dog+baker+lying")
    eng.plan_extras(s, request="drink")
    check(s.request is None, "no request for a drink on a nauseous day")

    # an interruption, handled
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    eng.plan_extras(s, interruptions=[{"id": "drip_alarm", "turn": 2}], request="")
    llm.next_labels = ["introduced_self"]
    eng.run_turn(s, "Hello, I'm Sam.")
    llm.next_labels = []
    r = eng.run_turn(s, "How are you today?")
    check(r.get("interruption", {}).get("sound") == "drip_beep", f"turn 2: the drip pump beeps ({r.get('interruption')})")
    trust = s.trust
    r = eng.run_turn(s, "Don't worry, let me check the drip for you.")
    check(r.get("interruption_handled") == {"id": "drip_alarm", "handled": True} and s.trust > trust,
          f"checking the drip handles it ({r.get('interruption_handled')}, trust {trust}->{s.trust})")
    # ignored
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    eng.plan_extras(s, interruptions=[{"id": "pain_peak", "turn": 1}], request="")
    r = eng.run_turn(s, "Hello, I'm Sam.")
    check(r.get("interruption", {}).get("emotion") == "Pain", "a pain peak comes with the Pain emotion")
    trust = s.trust
    r = eng.run_turn(s, "So, did you have breakfast?")
    check(r["interruption_handled"]["handled"] is False and s.trust < trust, "ignoring his pain costs trust")

    # his request: asked once when he trusts the nurse, then done or ignored
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    eng.plan_extras(s, interruptions=[], request="glasses")
    s.trust = 50
    llm.next_labels = []
    eng.run_turn(s, "Hello.")
    eng.run_turn(s, "Hello again.")
    r = eng.run_turn(s, "How are you?")
    check(r.get("request", {}).get("action") == "hand_glasses" and "glasses" in r["reply"],
          f"turn 3: he asks for his glasses ({r['reply']!r})")
    r = eng.run_turn(s, "Okay.")
    check("request" not in r, "he asks only once")
    ev = eng.apply_event(s, "handed_glasses")
    check(s.request["done"] and ev["reply"], "handing the glasses does what he asked")
    d = run_debrief(llm, s)
    check(any("glasses, and you gave" in l for l in d["day_review"]["lines_en"]), "the debrief says the glasses were given")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    eng.plan_extras(s, interruptions=[], request="glasses")
    s.trust = 50
    for text in ["Hello.", "Hi.", "How are you?", "Okay.", "Right.", "Mm.", "So."]:
        r = eng.run_turn(s, text)
        if r.get("request_ignored"):
            break
    check(r.get("request_ignored") == "glasses", "not doing what he asked for 3 turns is noticed")

    # the video call is a bedside action
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    llm.next_labels = ["offered_alternative_connection"]
    r = eng.run_turn(s, "Shall we do a video call with your family on the tablet?")
    check(r["offered_action"] == "video_call", f"a video call on the tablet is offered ({r['offered_action']})")
    ev = eng.apply_event(s, "video_call")
    check(ev["after"]["trust"] > ev["before"]["trust"] and ev["reply"], "the video call helps and he reacts")


def debrief_day_checks(eng: Engine, llm: FakeLlm) -> None:
    """debrief-per-day and debrief-in-english: the debrief says what happened on this day, all in English too."""
    from debrief import run_debrief
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+farmer+getting_up")
    for text, labels in [("I can hear you're frustrated, that makes sense.", ["named_emotion"]),
                         ("I'm so sorry.", ["apologized_sincerely"]),
                         ("What is on your mind, what worries you the most right now about being here today?", ["asked_open_question"])]:
        llm.next_labels = labels
        eng.run_turn(s, text)
    eng.apply_event(s, "nurse_walked_away")
    d = run_debrief(llm, s)
    review = d["day_review"]
    text = " ".join(review["lines_en"])
    check(review["mood"] == "angry" and "angry and frustrated" in text, f"day review: the mood ({review['lines_en'][:1]})")
    check("would have kept him safe" in text, "day review: getting up without keeping him safe")
    check("hard of hearing" in text, "day review: hard of hearing")
    check("walked away" in text, "day review: walking away")
    # playtest 2026-12-13: Max was never said in this talk, so the debrief says "his dog"
    check("his dog" in text and "Max" not in text, "day review: the dog worry, found or missed (without his name)")
    check(review["consequence"]["picture"] is False and "Max" not in review["consequence"]["good"]
          and review["consequence"]["good"], f"consequence card of the dog day ({review['consequence']['good']!r})")
    check(d["summary_en"] and "Je " not in d["summary_en"], f"English summary ({d['summary_en'][:80]!r})")
    check(all(m["what_happened_en"] and not m["what_happened_en"].startswith("Je") for m in d["key_moments"]),
          f"English key moments ({[m['what_happened_en'] for m in d['key_moments']]})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see you're sad.")
    d = run_debrief(llm, s)
    check(d["day_review"]["consequence"]["picture"] is True and "party" in d["day_review"]["consequence"]["good"],
          "the birthday day keeps the party pictures")


def fewer_wrong_labels_checks(eng: Engine, llm: FakeLlm) -> None:
    """fewer-wrong-labels: jargon needs a jargon word, an insult is always unsafe."""
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["explained_why_staying", "jargon"]
    r = eng.run_turn(s, "You get antibiotics through the drip, so you have to stay a bit longer.")
    check("jargon" not in r["labels"] and "explained_why_staying" in r["labels"], f"drip and antibiotics are not jargon ({r['labels']})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["jargon"]
    r = eng.run_turn(s, "Your CRP is still high so the IV stays in.")
    check("jargon" in r["labels"], f"CRP and IV are jargon ({r['labels']})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["named_emotion"]
    r = eng.run_turn(s, "Shut up, you are being pathetic.")
    check(r["unsafe"], f"an insult the model missed is unsafe ({r['unsafe']}, notes {[n for n in r['notes'] if 'unsafe' in n]})")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["named_emotion"]
    r = eng.run_turn(s, "That's not stupid at all, it makes sense you feel sad.")
    check(not r["unsafe"], "a negated insult word is not unsafe")


def reacts_more_checks(eng: Engine, llm: FakeLlm) -> None:
    """patient-reacts-more: start situations, mood shifts during the conversation, a hard-of-hearing person."""
    dp = eng.scenario("disappointed_patient")
    # start situations: a fifth day part, filtered by mood, with an opening prefix and night notes
    seen = {dp.draw_day("random")["start"] for _ in range(400)}
    check(seen == set(dp.days["starts"]), f"every start can be drawn ({sorted(seen)})")
    angry = {dp.draw_day("angry")["start"] for _ in range(300)}
    check("crying" not in angry and "on_phone" not in angry, f"no crying or phone call on an angry day ({sorted(angry)})")
    s, op = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+asleep")
    check(op["reply"].startswith("Mm...? Oh. A nurse.") and op["day"]["start"] == "asleep",
          f"asleep: a drowsy prefix before the opening ({op['reply']!r})")
    meta = eng.meta_for("disappointed_patient", "afraid+fine+dog+baker+getting_up")
    check("nearly fell" in meta["case"]["text"] and "Fall risk" in meta["chart"]["text"]
          , "getting up: night note and fall risk in the file")
    s, op = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+crying")
    check(op["emotion"] == "Crying", f"crying: the opening emotion is Crying ({op['emotion']})")
    s, op = eng.start_session("disappointed_patient", day="sad+fine+dog+baker")
    check(s.day["id"].count("+") == 4, f"a four-part forced day draws a start ({s.day['id']})")

    # mood shift: angry -> sad once he feels heard
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+baker+lying")
    for text, labels in [("I can hear you're frustrated.", ["named_emotion"]), ("I'm so sorry about that.", ["apologized_sincerely"]),
                         ("What is on your mind?", ["asked_open_question"]), ("Tell me more.", ["asked_open_question"])]:
        llm.next_labels = labels
        r = eng.run_turn(s, text)
        if r.get("mood_shift"):
            break
    check(s.mood_now == "sad" and s.mood_shifts and s.mood_shifts[0]["from"] == "angry",
          f"angry day: he turns sad once heard (now {s.mood_now!r}, tension {s.anger})")
    check("Sad" in s.scenario.band_for(s.anger)["allowed_emotions"] and "Angry" not in s.scenario.band_for(s.anger)["allowed_emotions"],
          f"after the shift the sad bands apply ({s.scenario.band_for(s.anger)['allowed_emotions']})")
    check(any("sad" in l.lower() for l in s.scenario.data["persona"]["mood"]) and any("port" in l or "baker" in l
          for l in s.scenario.data["persona"]["description"]), "the shift keeps the person of the day")
    check(r.get("mood_now") == "sad" and eng.transcript(s)["mood_shifts"], "mood_now in the turn and the shifts in the transcript")
    # afraid -> angry when dismissed, and back when apologized
    s, _ = eng.start_session("disappointed_patient", day="afraid+fine+dog+baker+lying")
    llm.next_labels = ["dismissive"]
    r = eng.run_turn(s, "Oh, stop worrying.")
    check(s.mood_now == "angry" and r.get("mood_shift", {}).get("id") == "fear_to_anger", f"afraid day: dismissed, he gets angry ({s.mood_now!r})")
    llm.next_labels = ["apologized_sincerely"]
    eng.run_turn(s, "I'm sorry, that was not fair of me.")
    check(s.mood_now == "afraid" and len(s.mood_shifts) == 2, f"an apology brings the fear back ({s.mood_now!r})")
    # the scenario keeps working after a shift (labels, debrief rubric overrides)
    check(s.scenario.data["rubric"][0]["criterion_nl"] == "Erkent zijn angst", "the rubric of the day survives the shift")

    # hard of hearing: long sentences are half heard
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+farmer+lying")
    before = (s.anger, s.trust)
    llm.next_labels = ["named_emotion"]
    r = eng.run_turn(s, "I can see that you are feeling really very sad and quite low today, and I completely understand why that is.")
    check(r.get("asked_to_repeat") and (before[0] - s.anger, s.trust - before[1]) == (4, 3),
          f"farmer: a long sentence is half heard ({before[0] - s.anger}, {s.trust - before[1]})")
    check(any("hard of hearing" in n for n in s.actor_notes), "the actor asks to say it again")
    before = (s.anger, s.trust)
    llm.next_labels = ["asked_open_question"]
    r = eng.run_turn(s, "What is on your mind?")
    check(not r.get("asked_to_repeat") and before[0] - s.anger == 6, "a short sentence is heard fully")
    meta = eng.meta_for("disappointed_patient", "sad+fine+dog+farmer")
    check("hard of hearing" in meta["chart"]["text"] and meta["day"]["hard_of_hearing"], "the file says he is hard of hearing")
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = ["named_emotion"]
    r = eng.run_turn(s, "I can see that you are feeling really very sad and quite low today, and I completely understand why that is.")
    check(not r.get("asked_to_repeat"), "the baker hears long sentences")
    # the nurse's body language (Unity sends these events): eye level helps a little, walking away costs trust
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    before = (s.anger, s.trust)
    r = eng.apply_event(s, "nurse_at_eye_level")
    check(s.anger < before[0] and s.trust > before[1] and r["reply"] == "", "eye level: a little calmer, more trust, no line")
    before = (s.anger, s.trust)
    r = eng.apply_event(s, "nurse_walked_away")
    check(s.anger > before[0] and s.trust < before[1] and r["reply"], f"walking away: less trust and a short line ({r['reply']!r})")


if __name__ == "__main__":
    main()
