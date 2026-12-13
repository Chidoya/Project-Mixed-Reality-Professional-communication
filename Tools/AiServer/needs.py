"""patient-needs-debrief: what the patient needs today, whether the student meets it, and his cues.

The needs are data in the scenario ("needs", merged per day by Scenario.with_day: the base needs, the body's needs and
the worry's hidden need with id "worry"). A need:
  {"id", "priority" (1 = most important), "you" (the need in his own words, for the actor), "hidden" (the day's worry),
   "met_by", "partly_by" (conditions), "cue_words", "follow_words" (default: cue_words), "cue_note", "when_met",
   "missed_en", "unmet_en", "better_phrase", "note_en"}
A condition is a dict, or a list of dicts of which one must hold. In a dict all keys must hold:
  labels_any    one of these labels in the student's sentence (labels that landed: not the too-early ones)
  words_any     one of these words or phrases in the student's sentence (whole words, any case)
  events_any    one of these bedside events (gave_water, helped_sit_up, ...)
  feeling_fits  the sentence names a feeling of his mood at that turn ("feelings_by_mood" from the day's moods)

State per need (session.needs, also saved in the transcript):
  {"status": "open" | "hidden" | "partly" | "met", "met_turn", "partly_turn", "evidence" (the student's sentence),
   "named_word", "named_mood", "named_turn", "mood_then" (a feeling the student named that does not fit his mood),
   "cues": [{"turn", "line"}], "followed": [{"turn", "cue_turn"}], "missed": [{"turn", "cue_turn"}]}

A cue is the first open, partly met or hidden need (by priority) whose cue words are in his reply; the student's next
sentence follows it when it uses a follow word, meets or partly meets that need, or asks an open question that shares a
content word with his line. Otherwise the cue is missed (logged in that student turn). A sentence that was off topic,
unsafe or ended the conversation does not judge the cue (drop_cue).

Pure functions on a session-like object (Engine's Session, or replay()'s namespace): scenario, needs, pending_cue,
cue_history, needs_turn, mood_now, worry_discovered, actor_notes, trust.
"""
from __future__ import annotations

import re
from types import SimpleNamespace
from typing import Any, Optional

# Words that carry no content: an open question about the cue must share another word with his line.
STOP_WORDS = {
    "a", "an", "the", "and", "or", "but", "so", "to", "of", "in", "on", "at", "for", "with", "about", "from", "by", "up",
    "is", "are", "was", "were", "be", "been", "am", "do", "does", "did", "have", "has", "had", "can", "could", "will",
    "would", "should", "may", "might", "must", "shall", "i", "i'm", "you", "you're", "he", "she", "it", "it's", "we",
    "they", "me", "my", "your", "his", "her", "its", "our", "their", "this", "that", "these", "those", "what", "who",
    "how", "why", "when", "where", "which", "there", "here", "not", "no", "yes", "just", "really", "very", "so", "too",
    "some", "any", "all", "much", "more", "most", "now", "then", "today", "if", "like", "get", "got", "keep", "go",
    "going", "tell", "said", "say", "think", "know", "feel", "feeling", "nurse", "bit", "little", "thing", "things",
    "something", "anything", "nothing", "don't", "can't", "i'll", "let", "let's", "one", "also", "still", "again"}


def has_word(text: str, word: str) -> bool:
    """Whole-word (or whole-phrase) match, case-insensitive (the same rule as engine._has_word)."""
    return re.search(r"(?<![a-z])" + re.escape(word.lower()) + r"(?![a-z])", (text or "").lower()) is not None


def _content_words(text: str) -> set[str]:
    return {w for w in re.findall(r"[a-z']+", (text or "").lower()) if w not in STOP_WORDS and len(w) > 2}


def definitions(sc) -> dict[str, dict]:
    return {n["id"]: n for n in sc.data.get("needs", [])}


def has_needs(session) -> bool:
    return bool(getattr(session, "needs", None))


def initial_state(sc) -> dict[str, dict[str, Any]]:
    return {n["id"]: {"status": "hidden" if n.get("hidden") else "open", "met_turn": None, "partly_turn": None,
                      "evidence": "", "named_word": "", "named_mood": "", "named_turn": None, "mood_then": "",
                      "cues": [], "followed": [], "missed": []}
            for n in sc.data.get("needs", [])}


def mood_at(session) -> str:
    """His mood now: after a mood shift its target, otherwise the mood of the day ("" without a day)."""
    return session.mood_now or (session.scenario.data.get("day") or {}).get("mood", "")


def named_feeling(sc, text: str, mood: str) -> tuple[str, str, bool]:
    """(word, mood of that word, fits): the feeling the sentence names. A word of his own mood wins; otherwise the first
    feeling word in the sentence. A scenario without feeling words always fits (the label alone decides)."""
    feelings = sc.data.get("feelings_by_mood") or {}
    if not feelings:
        return "", "", True
    found = []
    for m, f in feelings.items():
        for w in f.get("words", []):
            match = re.search(r"(?<![a-z])" + re.escape(w.lower()) + r"(?![a-z])", (text or "").lower())
            if match:
                found.append((match.start(), w, m))
    if not found:
        return "", "", False
    own = sorted(x for x in found if x[2] == mood)
    if own:
        return own[0][1], mood, True
    first = min(found)
    return first[1], first[2], False


def _holds_one(cond: dict, sc, text: str, labels: list[str], events: list[str], mood: str) -> bool:
    if "labels_any" in cond and not any(l in labels for l in cond["labels_any"]):
        return False
    if "words_any" in cond and not any(has_word(text, w) for w in cond["words_any"]):
        return False
    if "events_any" in cond and not any(e in events for e in cond["events_any"]):
        return False
    if cond.get("feeling_fits") and not named_feeling(sc, text, mood)[2]:
        return False
    return bool(cond)


def holds(cond, sc, text: str, labels: list[str], events: list[str], mood: str) -> bool:
    if not cond:
        return False
    return any(_holds_one(c, sc, text, labels, events, mood) for c in (cond if isinstance(cond, list) else [cond]))


def _mark(session, changes: dict, text: str, labels: list[str], events: list[str], turn: int) -> set[str]:
    """Met or partly met needs for one sentence (or one bedside event). Returns every need this sentence met or partly
    met, also when its status does not change (it was already partly met): that still follows a cue of that need."""
    sc = session.scenario
    mood = mood_at(session)
    touched: set[str] = set()
    for nid, n in definitions(sc).items():
        st = session.needs[nid]
        if st["status"] == "met":
            continue
        if holds(n.get("met_by"), sc, text, labels, events, mood):
            st.update(status="met", met_turn=turn, evidence=text)
            changes.setdefault("met", []).append(nid)
            touched.add(nid)
            continue
        if not holds(n.get("partly_by"), sc, text, labels, events, mood):
            continue
        touched.add(nid)
        if st["status"] in ("open", "hidden"):
            st.update(status="partly", partly_turn=turn, evidence=text)
            changes.setdefault("partly", []).append(nid)
        # a feeling the student named that does not fit his mood is remembered (the first one)
        if n.get("met_by") and _needs_feeling(n["met_by"]) and not st["named_word"]:
            word, word_mood, fits = named_feeling(sc, text, mood)
            if word and not fits:
                st.update(named_word=word, named_mood=word_mood, named_turn=turn, mood_then=mood)
                changes["named_word"] = word
    return touched


def _needs_feeling(cond) -> bool:
    return any(c.get("feeling_fits") for c in (cond if isinstance(cond, list) else [cond]))


def update_after_student(session, text: str, labels: list[str], turn: int) -> dict[str, Any]:
    """After the student's sentence (its labels that landed): needs met or partly met, and the follow-up of his last
    cue. Returns what changed ({"met", "partly", "followed", "missed", "named_word"}), also kept in session.needs_turn."""
    changes: dict[str, Any] = {}
    if not has_needs(session):
        return changes
    touched = _mark(session, changes, text, labels, [], turn)
    pending = session.pending_cue
    session.pending_cue = None
    if pending:
        nid = pending["need"]
        n = definitions(session.scenario)[nid]
        follow = n.get("follow_words") or n.get("cue_words", [])
        ok = (any(has_word(text, w) for w in follow)
              or nid in touched
              or ("asked_open_question" in labels and _content_words(text) & _content_words(pending["line"])))
        entry = {"turn": turn, "cue_turn": pending["turn"]}
        session.needs[nid]["followed" if ok else "missed"].append(entry)
        changes["followed" if ok else "missed"] = [nid]
    session.needs_turn = changes
    return changes


def update_after_event(session, name: str, turn: int) -> dict[str, Any]:
    """A bedside event (gave_water, helped_sit_up, ...) can meet a need; it does not judge his last cue."""
    changes: dict[str, Any] = {}
    if has_needs(session):
        _mark(session, changes, "", [], [name], turn)
    return changes


def drop_cue(session) -> None:
    """The student's sentence was off topic, unsafe or ended the conversation: his last cue is not judged."""
    session.pending_cue = None
    session.needs_turn = {}


def cue_in_reply(session, reply: str, turn: int) -> Optional[str]:
    """His reply (or the opening, turn 0): the hidden worry opens once it was discovered, and the first open, partly met
    or hidden need (by priority) whose cue words are in the reply is logged as a cue. Returns that need's id or None."""
    if not has_needs(session):
        return None
    if session.worry_discovered is not None:
        for st in session.needs.values():
            if st["status"] == "hidden":
                st["status"] = "open"
    # playtest 2026-12-14: the need he was asked to show this turn first ("What is wrong with my leg?" is that question,
    # not a pain hint), then by priority
    asked = getattr(session, "asked_need", "")
    defs = sorted(definitions(session.scenario).values(), key=lambda n: (n["id"] != asked, n.get("priority", 9)))
    for n in defs:
        if session.needs[n["id"]]["status"] == "met":
            continue
        if any(has_word(reply, w) for w in n.get("cue_words", [])):
            session.needs[n["id"]]["cues"].append({"turn": turn, "line": reply})
            session.pending_cue = {"need": n["id"], "turn": turn, "line": reply}
            session.cue_history.append(n["id"])
            return n["id"]
    session.cue_history.append(None)
    return None


# ---------------------------------------------------------------- the actor speaks from his needs

def trust_word(sc, trust: int) -> str:
    """How much he trusts the nurse, in words (rules.trust_words: [{"min", "word"}], highest first)."""
    words = sc.rules.get("trust_words") or [{"min": 85, "word": "a lot"}, {"min": 65, "word": "quite a lot"},
                                            {"min": 45, "word": "somewhat"}, {"min": 25, "word": "a little"},
                                            {"min": 0, "word": "not at all"}]
    for w in sorted(words, key=lambda w: -w["min"]):
        if trust >= w["min"]:
            return w["word"]
    return words[-1]["word"]


def open_needs_text(session) -> str:
    """The needs he still has (not the hidden worry: the hint rule covers it), in his own words."""
    defs = definitions(session.scenario)
    lines = [f"- {defs[nid]['you']}" for nid, st in session.needs.items()
             if st["status"] in ("open", "partly") and defs[nid].get("you")]
    if not lines:
        return ""
    return "What you still need from this nurse (never list these out loud):\n" + "\n".join(lines) + "\n"


def this_turn(session) -> tuple[str, str, str]:
    """At most one instruction for this reply: (line, need id, "when_met" | "cue_note"), or ("", "", "").
    A need met by this sentence shows a little; otherwise, when no other note applies, the open need that has been quiet
    the longest (no cue in his last two replies) shows in the reply."""
    if not has_needs(session):
        return "", "", ""
    defs = definitions(session.scenario)
    for nid in (session.needs_turn or {}).get("met", []):
        if defs[nid].get("when_met"):
            return defs[nid]["when_met"], nid, "when_met"
    if session.actor_notes:
        return "", "", ""
    history = session.cue_history
    if len(history) < 2:
        return "", "", ""
    quiet = []
    for i, (nid, st) in enumerate(session.needs.items()):
        n = defs[nid]
        if st["status"] not in ("open", "partly") or not n.get("cue_note") or nid in history[-2:]:
            continue
        since = next((k for k, c in enumerate(reversed(history)) if c == nid), len(history))
        # playtest 2026-12-14: "ask_first" needs (what is wrong with his leg; the pain on a high pain day) come up
        # first, by priority among them; then the quietest need
        quiet.append((-since, 0 if n.get("ask_first") else 1, n.get("priority", 9), i, nid))
    if not quiet:
        return "", "", ""
    nid = min(quiet)[-1]
    return defs[nid]["cue_note"], nid, "cue_note"


def examples_text(session) -> str:
    """Two or three example exchanges for his mood now (days.moods.<mood>.examples, persona.examples by default)."""
    sc = session.scenario
    examples = (sc.data.get("examples_by_mood") or {}).get(mood_at(session)) or sc.data["persona"].get("examples") or []
    if not examples:
        return ""
    lines = [f"- Nurse: \"{e['nurse']}\" You: \"{e['you']}\"" for e in examples[:3]]
    return "How you talk (examples from other moments, never copy them):\n" + "\n".join(lines) + "\n"


# ---------------------------------------------------------------- rebuild from a logged conversation

def new_tracker(sc, mood_now: str = "") -> SimpleNamespace:
    return SimpleNamespace(scenario=sc, needs=initial_state(sc), pending_cue=None, cue_history=[], needs_turn={},
                           mood_now=mood_now, worry_discovered=None, actor_notes=[], trust=0)


def replay(sc, turns: list[dict], opening: str, worry_discovered: Optional[int] = None) -> dict[str, dict]:
    """The needs of a logged conversation (a saved session or a test fixture), turn by turn as the engine does it."""
    t = new_tracker(sc)
    if not t.needs:
        return {}
    cue_in_reply(t, opening, 0)
    for row in turns:
        turn = row["turn"]
        if row.get("kind") == "event":
            update_after_event(t, row.get("event", ""), turn)
            continue
        if row.get("off_topic") or row.get("unsafe") or row.get("critical"):
            drop_cue(t)
        else:
            early = row.get("too_early") or []
            update_after_student(t, row.get("student_text", ""), [l for l in row.get("labels", []) if l not in early],
                                 turn)
        t.mood_now = row.get("mood_now") if row.get("mood_now") not in (None, (sc.data.get("day") or {}).get("mood")) \
            else ""
        t.worry_discovered = worry_discovered if worry_discovered is not None and turn >= worry_discovered else None
        if not (row.get("off_topic") or row.get("unsafe") or row.get("ended")):
            cue_in_reply(t, row.get("reply", ""), turn)
    return t.needs
