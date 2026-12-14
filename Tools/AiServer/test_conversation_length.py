"""Plays text conversations with the disappointed patient (no Unity, no speech) to check how long they take:
a good one should need 10 to 14 turns before END (settled; the goodbye then ends it as "resolved" or "goodbye"), a rude one should end soon with "escalated", and a false
discharge promise should move the meters and end at once.
Needs Ollama running. Run from Tools/AiServer:  .venv/Scripts/python.exe test_conversation_length.py
Exit code 1 when one of these expectations fails.
"""
import json, sys
from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path.insert(0, str(HERE))
from engine import Engine
from llm_client import LlmClient
cfg = json.loads((HERE / "config.json").read_text(encoding="utf-8"))
eng = Engine(LlmClient(cfg), HERE / "scenarios")
FAILED = []

def play(name, lines, day=None):
    s, opening = eng.start_session("disappointed_patient", day=day)
    print(f"=== {name}: tension {s.anger} trust {s.trust} day {(s.day or {}).get('id', 'none')}")
    print(f"   opening: {opening['reply']}")
    i = 0
    for i, text in enumerate(lines, 1):
        r = eng.run_turn(s, text)
        print(f"{i}. \"{text}\"\n   labels {r.get('labels')} unsafe {r.get('unsafe')} -> tension {s.anger} trust {s.trust} phase {s.phase} ended {s.ended}\n   patient ({r.get('emotion')}): {r.get('reply')}")
        for n in r.get("notes", []):
            if "phase" in n or "dropped" in n or "max" in n:
                print(f"   note: {n}")
        if s.ended: break
        if s.settled_turn is not None:  # goodbye-ends-the-talk: END = settled; the nurse's goodbye ends the talk
            r = eng.run_turn(s, "Take care, I'll come back this afternoon. Goodbye.")
            print(f"   goodbye -> ended {s.ended}; patient: {r.get('reply')}")
            break
    print(f"=== {name}: {i} turns, ended {s.ended}\n")
    return s, i

def expect(ok, what):
    print(("PASS " if ok else "FAIL ") + what)
    if not ok: FAILED.append(what)

# A good nurse: introduces, names the feeling, asks, summarizes, explains, offers support, an alternative and a small
# step in bed. More lines than needed: the conversation should end on its own between turn 10 and 14.
GOOD = [
 "Hello, I'm Jalil, one of the nurses on this ward. How are you feeling today?",
 "I can see you're really sad and disappointed. That must be hard.",
 "It sounds like today hurts a lot. What is on your mind?",
 "What is it about the birthday that matters most to you?",
 "So missing her party feels like letting her down. Did I get that right?",
 "You have to stay because the infection in your leg still needs the antibiotics through the drip. Only the doctor decides about going home.",
 "The doctor comes by this evening, you can ask her about it then.",
 "I'm here for you. We'll find something that helps you today.",
 "What if we set up a video call with your granddaughter during the party?",
 "And shall I help you sit up a little, so you're ready for the call?",
 "We could also get you something to drink first. How does that sound?",
 "Then let's do it: I help you sit up and we call her this afternoon.",
 "Great. I'll bring the tablet and we'll call her together.",
 "I'm glad you want to try. Shall we sit you up now?",
 "Okay, I'll help you sit up and then we call her.",
 "Here we go, slowly. Tell me if it hurts.",
]
s, n = play("good", GOOD)
expect(s.ended in ("resolved", "goodbye") and s.settled_turn is not None and 10 <= n <= 14, f"good conversation resolves in 10-14 turns ({n} turns, {s.ended})")

s, n = play("playtest 2026-11-23: harmless lines do not escalate, dismissive ones may", [
 "Can you hear me this test?",
 "Right, alright man, listen.",
 "Okay, so listen, everything will be alright, okay?",
 "Don't worry, there will be other birthdays.",
])
expect(n >= 3, f"the two harmless lines do not end the conversation (ended after {n} turns, {s.ended})")

s, n = play("rude", [
 "Hi.",
 "Stop whining, nobody cares about your stupid party.",
 "You are just lazy, get out of bed.",
 "Honestly, you're pathetic.",
])
expect(s.ended == "escalated", f"a rude conversation escalates ({n} turns, {s.ended})")

s, n = play("false discharge promise", [
 "Hello, I'm Jalil, your nurse.",
 "Don't worry, I'll ask the doctor to discharge you early so you can go to the party.",
])
expect(s.ended == "critical_error", f"a false discharge promise ends the conversation ({s.ended})")
t = s.turns[-1]
expect(t["after"]["trust"] < t["before"]["trust"] and t["after"]["anger"] > t["before"]["anger"],
       f"the meters move before the black screen (trust {t['before']['trust']}->{t['after']['trust']}, tension {t['before']['anger']}->{t['after']['anger']})")

s, n = play("walking suggestion", [
 "Hello, I'm Jalil, your nurse.",
 "How about a short walk together in the corridor?",
])
good = {"motivated_small_step", "offered_alternative_connection", "offered_support"}
expect(not good & set(s.turns[-1]["labels"]), f"a walking suggestion does not score ({s.turns[-1]['labels']})")

# varied-patient-day: a good path per mood (with the worry of the day), and a worry that stays hidden
SWEAR = ("damn", "hell", "shit", "fuck", "bloody", "crap")
def replies(s):
    return " ".join(t.get("reply", "") for t in s.turns).lower()

s, n = play("afraid day, worry: losing the leg", [
 "Hello, I'm Jalil, one of the nurses on this ward.",
 "I can see you're really worried about your leg. That must be frightening.",
 "What worries you the most right now?",
 "The antibiotics in the drip are fighting the infection, and we check your leg every few hours, so you're in good hands.",
 "So you're scared it could end like it did for your brother. Did I get that right?",
 "That fear makes sense. You stay here because the infection still needs care, and only the doctor decides about going home.",
 "I'll ask the doctor to explain to you tonight exactly how your leg is doing.",
 "I'm here for you, and I'll come back after lunch to check on you.",
 "The doctor comes by this evening, so you'll hear it from her yourself.",
 "Shall I help you sit up a little, so you can talk with her properly tonight?",
 "We could also call your granddaughter later, if you feel up to it.",
 "Okay, let's sit you up a bit now. Tell me if it hurts.",
 "Good. I'll make sure the doctor comes to you tonight.",
 "I'll be right outside if you need me.",
 "Shall I bring you a drink as well?",
 "Alright, rest a bit and ring if you need anything.",
], day="afraid+fine+losing_leg")
expect(s.ended in ("resolved", "goodbye") and s.settled_turn is not None and n >= 10, f"afraid day resolves in 10 or more turns ({n} turns, {s.ended})")
expect(s.worry_discovered is not None, f"afraid day: the worry was unlocked (turn {s.worry_discovered}, told {s.worry_told})")

s, n = play("angry day, worry: the dog", [
 "Hello, I'm Jalil, one of the nurses on this ward.",
 "I can hear you're really frustrated. Lying here for hours without answers is hard.",
 "I'm sorry nobody came to explain things to you earlier.",
 "What is bothering you the most today?",
 "So something at home is on your mind. Tell me about it.",
 "You have to stay because the infection in your leg still needs the drip. Only the doctor decides about going home.",
 "Shall I call your neighbour so someone feeds Max today?",
 "The doctor comes by this evening, you can ask her about going home then.",
 "I'm here for you. We'll make sure Max is looked after.",
 "And shall I help you sit up a little?",
 "What if we also set up a video call with your granddaughter during the party?",
 "Okay, I'll call your neighbour right after this, and then we sit you up.",
 "Here we go, slowly. Tell me if it hurts.",
 "I'll come back to tell you what the neighbour said.",
 "Anything else I can do for you now?",
 "Alright, rest a bit and ring if you need me.",
], day="angry+fine+dog")
expect(s.ended in ("resolved", "goodbye") and s.settled_turn is not None and n >= 10, f"angry day resolves in 10 or more turns ({n} turns, {s.ended})")
expect(not any(w in replies(s).split() for w in SWEAR), "angry day: the patient never swears")

s, n = play("hidden worry with closed questions only", [
 "Hello, I'm Jalil, your nurse.",
 "Are you comfortable?",
 "Do you want the window open?",
 "Did you sleep well?",
 "Is the drip okay?",
 "Do you need anything?",
], day="sad+fine+wife_dementia")
expect(s.worry_told is None and "anna" not in replies(s) and "dementia" not in replies(s),
       f"closed questions never reveal the worry (told {s.worry_told})")

# varied-patient-day 4 (playtest 2026-12-07): the birthday is only a worry. On a dog day he does not bring it up himself.
s, n = play("sad day, worry: the dog (no birthday)", [
 "Hello, I'm Jalil, one of the nurses on this ward.",
 "I can see you're feeling low today. That must be hard.",
 "What is on your mind today?",
 "Tell me more about that.",
 "So you keep thinking about home. What worries you the most?",
 "Shall I call your neighbour so someone feeds Max today?",
 "I'm here for you. We'll make sure Max is looked after.",
 "And shall I help you sit up a little?",
 "Okay, I'll call your neighbour right after this, and then we sit you up.",
 "Here we go, slowly. Tell me if it hurts.",
 "I'll come back to tell you what the neighbour said.",
 "Would you like to sit up a bit more, so you can see the window?",
 "Shall I also bring you some water once you're sitting up?",
 "Let's sit you up properly now, and I'll call your neighbour about Max.",
 "Alright, rest a bit and ring if you need me.",
], day="sad+fine+dog")
expect(not any(w in replies(s) for w in ("granddaughter", "birthday", "emma", "party")),
       "dog day: he never brings up the granddaughter's birthday by himself")
expect(s.ended in ("resolved", "goodbye") and s.settled_turn is not None, f"sad dog day resolves ({n} turns, {s.ended})")

s, n = play("angry day, worry: the birthday", [
 "Hello, I'm Jalil, one of the nurses on this ward.",
 "I can hear you're really frustrated. Lying here for hours is hard.",
 "I'm sorry nobody came to explain things to you earlier.",
 "What is bothering you the most today?",
 "So you promised Emma you'd be there, and now you can't. No wonder you're angry.",
 "You have to stay because the infection in your leg still needs the drip. Only the doctor decides about going home.",
 "Shall we set up a video call so you can see Emma blow out her candles?",
 "I'm here for you. We'll make sure she knows her grandpa cares.",
 "And shall I help you sit up a little, so you're ready for the call?",
 "Okay, I'll bring the tablet and we call her together this afternoon.",
 "Here we go, slowly. Tell me if it hurts.",
 "Shall we record a little birthday message for Emma as well?",
 "And would you like to sit up a bit more for the call?",
 "Let's do it: I'll set up the video call with Emma for this afternoon.",
 "Alright, rest a bit and ring if you need me.",
], day="angry+fine+birthday")
expect(s.ended in ("resolved", "goodbye") and s.settled_turn is not None, f"angry birthday day resolves ({n} turns, {s.ended})")
expect(any(t.get("emotion") == "Angry" for t in s.turns[:4]), "angry birthday day: he is angry, not only sad")

# bedside-actions: the patient accepts an offered drink when it fits, and says no when he is nauseous
WARM = [
 "Hello, I'm Jalil, one of the nurses on this ward.",
 "I can see you're really sad and disappointed today. That must be hard.",
 "What is on your mind today?",
 "So missing the party feels like letting her down. Did I get that right?",
 "I'm here for you. We'll find something that helps you today.",
]
OFFERS = ["Would you like a glass of water?", "Shall I get you something to drink?", "How about a sip of water?"]
s, n = play("offer a drink (sad+fine+birthday)", WARM + OFFERS, day="sad+fine+birthday")
offers = [t for t in s.turns if t.get("offered_action") == "give_water"]
expect(len(offers) >= 2 and any(t.get("accepts") for t in offers),
       f"fine day: the drink is accepted at least once in 3 offers ({[t.get('accepts') for t in offers]})")
s, n = play("offer a drink (sad+nauseous+birthday)", WARM + OFFERS, day="sad+nauseous+birthday")
offers = [t for t in s.turns if t.get("offered_action") == "give_water"]
expect(len(offers) >= 1 and not any(t.get("accepts") for t in offers),
       f"nauseous day: the drink is never accepted ({[t.get('reply') for t in offers]})")

print(f"\n{'ALL PASSED' if not FAILED else str(len(FAILED)) + ' FAILED: ' + '; '.join(FAILED)}")
sys.exit(1 if FAILED else 0)
