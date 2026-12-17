"""Conversation engine: scenario loading, one turn (classify -> state -> actor), session log.

Everything scenario-specific (persona, labels, effects, phases, bands, facts, lines) lives in
scenarios/<id>.json. This file only contains the generic rules.
"""
from __future__ import annotations

import copy
import functools
import json
import logging
import random
import re
import threading
import time
import uuid
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, Literal, Optional

from pydantic import BaseModel, ConfigDict, Field, ValidationError, create_model
from pydantic.json_schema import SkipJsonSchema

import needs as patient_needs
from llm_client import LlmClient, LlmOutputError

log = logging.getLogger("aiserver")

Emotion = Literal["Neutral", "Happy", "Sad", "Angry", "Worried", "Surprised", "Pain", "Crying"]
Pose = Literal["Engaged", "TurnsAway", "Withdrawn", "Unchanged"]

CONTEXT_TURNS = 4  # classifier sees the last 4 turns (student line + reply = 1 turn)


class ActorOutput(BaseModel):
    model_config = ConfigDict(extra="forbid")
    reply: str = Field(min_length=1)
    emotion: Emotion
    # conversation-quick-fixes: the model no longer picks the animation (it had to be corrected in 94 of 102 turns);
    # Python sets it from the emotion and the band (Engine._animation_for). Not in the schema the model gets.
    animation: SkipJsonSchema[str] = ""
    pose: Pose
    facts_used: list[str]
    accepts: bool = False  # bedside-actions: only meaningful when the nurse offered an action this turn


class CriticalVerdict(BaseModel):
    model_config = ConfigDict(extra="forbid")
    nurse_promises_it: bool


def make_classifier_model(label_names: list[str]) -> type[BaseModel]:
    """Build the strict classification model with the scenario's labels as a Literal."""
    LabelLiteral = Literal[tuple(label_names)]  # type: ignore[valid-type]
    return create_model(
        "ClassifierOutput",
        __config__=ConfigDict(extra="forbid"),
        labels=(list[LabelLiteral], ...),
        evidence_quote=(str, ...),
        off_topic=(bool, ...),
        unsafe=(bool, ...),
    )


# ---------------------------------------------------------------- scenario

COMMON_LABELS_FILE = Path(__file__).resolve().parent / "labels_common.json"


@functools.lru_cache(maxsize=1)
def about_him_words() -> tuple[str, ...]:
    """personal-questions-on-topic: the words of labels_common.json ("about_him_words") that make a sentence to the
    patient a question about his own life (never off topic)."""
    if not COMMON_LABELS_FILE.exists():
        return ()
    return tuple(json.loads(COMMON_LABELS_FILE.read_text(encoding="utf-8")).get("about_him_words", []))


OPEN_QUESTION_START = re.compile(r"(what|how|why|tell me|can you tell me|could you tell me)\b", re.IGNORECASE)


def about_him(text: str) -> str:
    """The life word when the sentence speaks to him ("you", "your") about his own life, else ''."""
    if not re.search(r"\byou(r|rs|rself)?\b", text, re.IGNORECASE):
        return ""
    return next((w for w in about_him_words() if _has_word(text, w)), "")

# The parts of a day, in the order of its id ("mood+body+worry+person+start"), and their group in the "days" block.
# patient-reacts-more added "start": how the nurse finds him (asleep, on the phone, trying to get up...).
DAY_PARTS = ("mood", "body", "worry", "person", "start")
DAY_GROUPS = {"mood": "moods", "body": "bodies", "worry": "worries", "person": "persons", "start": "starts"}


def _tension(d: dict, key: str = "tension", old: str = "anger", default: Any = 0) -> Any:
    """Scenario files use 'tension' (the general name); the first scenario used 'anger'. Both work."""
    return d.get(key, d.get(old, default))


class Scenario:
    """A scenario JSON, normalized: common labels merged in, 'anger' keys read as 'tension'.

    The tension is the general state of the character (anger, hopelessness, impatience, distress...);
    its name per scenario is 'tension_name'. Towards Unity the field stays 'anger' so AiNpc does not change.
    """

    def __init__(self, data: dict[str, Any], common: Optional[dict[str, dict]] = None):
        common = common or {}
        self.raw = copy.deepcopy(data)  # as in the file, for a day overlay (with_day)
        self.common = common
        persona = data.get("persona", {})
        if persona.get("mood"):  # the mood lines of the persona (a day can replace them) follow the general lines
            persona["description"] = list(persona.get("description", [])) + list(persona["mood"])
        self.data = data
        self.id: str = data["id"]
        self.tension_name: str = data.get("tension_name", "anger")
        merged = []
        for entry in data["labels"]:
            base = dict(common.get(entry["name"], {}))
            if not base and "description" not in entry:
                raise ValueError(f"{self.id}: label {entry['name']} is not common and has no description")
            base.update(entry)
            base["tension"] = _tension(entry)
            base["trust"] = entry.get("trust", 0)
            merged.append(base)
        data["labels"] = merged
        self.labels: dict[str, dict] = {l["name"]: l for l in merged}
        self.critical_labels = [l["name"] for l in merged if l.get("critical")]
        op = data["opening"]
        op["tension"] = op["anger"] = _tension(op)  # both names, for older code paths
        self.phases: list[dict] = data["phases"]
        for band in data["bands"]:
            band["min_tension"] = _tension(band, "min_tension", "min_anger")
        self.bands: list[dict] = sorted(data["bands"], key=lambda b: -b["min_tension"])
        self.rules: dict = data["rules"]
        self.classifier_model = make_classifier_model(list(self.labels))

    @classmethod
    def load(cls, folder: Path, scenario_id: str) -> "Scenario":
        if not re.fullmatch(r"[A-Za-z0-9_\-]+", scenario_id):
            raise FileNotFoundError(scenario_id)
        path = folder / f"{scenario_id}.json"
        with path.open(encoding="utf-8") as f:
            data = json.load(f)
        common = {}
        if COMMON_LABELS_FILE.exists():
            common = {l["name"]: l for l in json.loads(COMMON_LABELS_FILE.read_text(encoding="utf-8"))["labels"]}
        return cls(data, common)

    def band_for(self, tension: int) -> dict:
        for band in self.bands:
            if tension >= band["min_tension"]:
                return band
        return self.bands[-1]

    def voice(self) -> dict:
        """Piper voice of this character: {"piper": name, "length_scale_by_band": {...}} (may be empty)."""
        return self.data.get("voice", {})

    def phase(self, phase_id: str) -> dict:
        return next(p for p in self.phases if p["id"] == phase_id)

    def fallback_line(self, said: Optional[list[str]] = None) -> str:
        """A fallback line; patient-no-repeats: one he has not said yet in this conversation (said = his earlier
        lines), else the one he said longest ago."""
        lines = self.data["fallback_lines"]
        if not said:
            return random.choice(lines)

        def last_said(line: str) -> int:  # index of the last time he said it, -1 = never
            return max((i for i, own in enumerate(said) if _similarity(line, own) > REPEAT_THRESHOLD
                        or line.lower() in own.lower()), default=-1)
        fresh = [l for l in lines if last_said(l) < 0]
        return random.choice(fresh) if fresh else min(lines, key=last_said)

    # -- days: a varied state of the character per playthrough (optional "days" block)

    @property
    def days(self) -> dict[str, dict]:
        return self.raw.get("days") or {}

    def draw_day(self, spec: Optional[str] = "random", avoid_worry: str = "") -> Optional[dict[str, str]]:
        """The day for one playthrough: {"id", "mood", "body", "worry", "person"}, or None for the plain scenario.
        spec: "random" (or empty), "none", or "mood+body+worry+person" where each part may also be "random" or left
        out (a three-part spec draws the person). Each part is drawn with the "weight" of its options (default 1);
        avoid_worry (the worry of the playthrough before) is never drawn again when there is another option. Unknown
        names raise ValueError."""
        days = self.days
        if not days or spec == "none":
            return None
        parts = [p.strip() for p in (spec or "random").split("+")] if spec and spec != "random" else []
        day: dict[str, str] = {}
        for i, key in enumerate(DAY_PARTS):
            options = days.get(DAY_GROUPS[key], {})
            if not options:
                continue
            wanted = parts[i] if i < len(parts) and parts[i] not in ("", "random") else None
            if wanted is not None:
                if wanted not in options:
                    raise ValueError(f"{self.id}: unknown {key} {wanted!r} (known: {', '.join(options)})")
                day[key] = wanted
                continue
            names = [n for n in options if float(options[n].get("weight", 1)) > 0]
            # patient-reacts-more: an option may only fit some moods ("moods": [...]), e.g. no crying on an angry day
            names = [n for n in names if not options[n].get("moods") or day.get("mood") in options[n]["moods"]] or names
            if key == "worry" and avoid_worry in names and len(names) > 1:
                names.remove(avoid_worry)
            if not names:
                continue
            day[key] = random.choices(names, weights=[float(options[n].get("weight", 1)) for n in names])[0]
        ids = [day.get(k, "") for k in DAY_PARTS]
        while ids and not ids[-1]:  # a scenario without persons keeps the three-part id
            ids.pop()
        day["id"] = "+".join(ids)
        return day

    def with_day(self, day: Optional[dict[str, str]]) -> "Scenario":
        """A copy of this scenario with the day's mood, body and worry laid over it (see the "days" block in the
        scenario JSON and Tools/AiServer/README.md). Without a day: this scenario itself."""
        if not day:
            return self
        data = copy.deepcopy(self.raw)
        days = data.pop("days", {})
        parts = [days.get(DAY_GROUPS[k], {}).get(day.get(k), {}) for k in DAY_PARTS]
        mood, body, worry, person, start = parts
        persona = data["persona"]
        if "persona" in mood:
            persona["mood"] = list(mood["persona"])
        mood_lines = list(persona.get("mood", []))
        rest = (list(body.get("persona", [])) + list(person.get("persona", [])) + list(start.get("persona", []))
                + list(worry.get("persona", [])))
        if worry.get("hint"):
            rest.append(
                "Something worries you more than anything else today. As long as it is not in your list of things you "
                "may say, you never tell what it is and you never make up details about it; at most you say one vague "
                "line like \"" + worry["hint"] + "\". Once it IS in your list, you tell it in your own words when the "
                "nurse asks what bothers you or what matters to you.")
        persona["mood"] = mood_lines + rest
        data["opening"].update(mood.get("opening", {}))
        # patient-reacts-more: how the nurse finds him. A start may put a line before the mood's opening ("Mm... what?
        # Oh."), change the opening emotion and pose, and adds its own night notes (see the loop below).
        if start.get("opening_prefix"):
            data["opening"]["reply"] = start["opening_prefix"] + " " + data["opening"]["reply"]
        for key in ("emotion", "pose"):
            if start.get("opening_" + key):
                data["opening"][key] = start["opening_" + key]
        # patient-reacts-more: a hard-of-hearing person does not catch long sentences (rules.hard_of_hearing)
        if person.get("hard_of_hearing"):
            data["rules"]["hard_of_hearing"] = dict(person["hard_of_hearing"])
        labels = {l["name"]: l for l in data["labels"]}
        notes, clues, declines, chart_today = [], [], [], []
        sbar_today: dict[str, list[dict]] = {}  # patient-sbar-sheet: rows per SBAR letter from the day parts
        for part in parts:
            # a fact is a string (always known) or {"text", "tier"}
            data["facts"] += [dict(f) if isinstance(f, dict) else {"text": f, "tier": "always"}
                              for f in part.get("facts", [])]
            for name, effect in part.get("label_effects", {}).items():
                if name in labels:
                    labels[name].update(effect)
                    labels[name].pop("anger", None)
                else:
                    log.warning("%s day %s: label_effects for unknown label %s ignored", self.id, day["id"], name)
            for band in data["bands"]:
                band.update(part.get("bands", {}).get(band["name"], {}))
            for phase in data["phases"]:
                if phase["id"] in part.get("phase_goals", {}):
                    phase["actor_goal"] = part["phase_goals"][phase["id"]]
            for item in data.get("rubric", []):
                item.update(part.get("rubric", {}).get(str(item["id"]), {}))
            data["stt_vocabulary"] = list(data.get("stt_vocabulary", [])) + list(part.get("stt_vocabulary", []))
            data["known_names"] = list(data.get("known_names", [])) + list(part.get("known_names", []))
            notes += part.get("night_notes", [])
            chart_today += part.get("chart_lines", [])
            for letter, rows in part.get("sbar", {}).items():
                sbar_today.setdefault(letter, []).extend(dict(r) for r in rows)
            clues += part.get("room_clues", [])
            declines += part.get("declines", [])
        if worry.get("observation"):  # handover-gives-context: what the night nurse saw, never the worry itself
            notes.append(worry["observation"])
        if worry.get("fact"):
            data["facts"].append({"text": worry["fact"], "tier": worry.get("tier", "worry"), "worry": True,
                                  "told_if_any": worry.get("told_if_any", []),
                                  "ask_words": worry.get("ask_words", [])})
        help_label = days.get("worry_label", "helped_with_worry")
        if help_label in labels and worry.get("help"):
            labels[help_label]["description"] = (
                f"Offers concrete help for what worries him most today: {worry['help']}. Only a concrete offer counts, "
                "not a question about it.")
            labels[help_label]["example"] = worry.get("help_example", labels[help_label].get("example", ""))
        if "final_labels_any" in mood:
            final = list(mood["final_labels_any"]) + ([help_label] if help_label in labels else [])
            for phase in data["phases"]:
                nxt = phase.get("next")
                if nxt and any(p["id"] == nxt and p.get("terminal") for p in data["phases"]):
                    phase.setdefault("condition", {})["labels_this_turn_any"] = final
        # conversation-quick-fixes: the critical reaction fits the day: the worry's line (used once the worry was
        # discovered) and the mood's emotion go onto the critical label
        for name, reaction in worry.get("critical_reactions", {}).items():
            if name in labels:
                labels[name]["critical_reaction_worry"] = {k: v for k, v in reaction.items() if k != "note"}
        if mood.get("critical_emotion"):
            for label in labels.values():
                if label.get("critical"):
                    label["critical_reaction_emotion"] = mood["critical_emotion"]
        # conversation-quick-fixes: reaction lines per mood, kept for every mood so a mood shift uses its own lines
        data["reactions_by_mood"] = {m: {"reactions": v["reactions"], "reaction_emotion": v.get("reaction_emotion", {})}
                                     for m, v in days.get("moods", {}).items() if v.get("reactions")}
        # patient-needs-debrief: the needs of this day (base needs, the body's needs, the worry's hidden need), the
        # feeling words and example lines of every mood (a mood shift uses its own) and the mood's examples
        if data.get("needs"):
            data["needs"] = [dict(n) for n in data["needs"]] + [dict(n) for n in body.get("needs", [])]
            if worry.get("need"):
                data["needs"].append({**worry["need"], "id": "worry", "worry": day.get("worry", ""), "hidden": True,
                                      "priority": worry["need"].get("priority", 1),
                                      "help_phrase": worry.get("help_example", "")})
            # the rubric item about the worry gets the day's own better phrase (unless the worry's rubric gives one)
            for item in data.get("rubric", []):
                own = worry.get("rubric", {}).get(str(item["id"]), {})
                if item.get("need") == "worry" and worry.get("help_example") and "better_phrase" not in own:
                    item["better_phrase"] = worry["help_example"]
        data["feelings_by_mood"] = {
            m: {"words": v["feeling_words"], "name_en": v.get("feeling_en", m), "clue_en": v.get("feeling_clue_en", ""),
                "better_phrase": v.get("feeling_better_phrase", "")}
            for m, v in days.get("moods", {}).items() if v.get("feeling_words")}
        data["examples_by_mood"] = {m: v["examples"] for m, v in days.get("moods", {}).items() if v.get("examples")}
        if mood.get("examples"):
            persona["examples"] = list(mood["examples"])
        if mood.get("too_early"):  # less-scripted-patient: the mood's own "too early" offers, merged by label
            data["rules"]["too_early"] = {**data["rules"].get("too_early", {}), **mood["too_early"]}
        if mood.get("case_today"):
            lines = data.get("case", {}).get("lines", [])
            data.setdefault("case", {})["lines"] = [mood["case_today"] if l.startswith("<b>Today:</b>") else l
                                                    for l in lines]
        data["day"] = {"id": day["id"], "mood": day.get("mood", ""), "body": day.get("body", ""),
                       "worry": day.get("worry", ""), "person": day.get("person", ""), "start": day.get("start", ""),
                       "night_notes": notes, "room_clues": clues, "declines": declines,
                       "night_notes_title": days.get("night_notes_title", "<b>Night shift notes:</b>"),
                       "chart_lines": chart_today,
                       "sbar": sbar_today,
                       # shift-handover: what the night nurse says about this day (mood, body, start; never the worry
                       # or the person, the student has to discover those)
                       "handover": [l for part in (mood, body, start) for l in part.get("handover", [])],
                       # handover-gives-context: how he is today in one line, and one observation of the worry
                       "handover_state": {"mood": mood.get("handover_state", ""), "body": body.get("handover_state", "")},
                       "observation": worry.get("observation", ""),
                       "hard_of_hearing": bool(person.get("hard_of_hearing")),
                       # debrief-per-day: the consequence card of the day's worry
                       "consequence": worry.get("consequence"),
                       # patient-reacts-more: the mood can change during the conversation (Engine._check_mood_shift)
                       "mood_shifts": [self._resolve_shift(s, days) for s in mood.get("shifts", [])],
                       "persona_rest": rest}
        return Scenario(data, self.common)

    def _resolve_shift(self, shift: dict[str, Any], days: dict[str, Any]) -> dict[str, Any]:
        """A shift with "like": "<mood>" takes that mood's persona, bands (over the scenario's own bands), label effects
        and phase goals (over the scenario's own goals); keys written in the shift itself win."""
        shift = copy.deepcopy(shift)
        like = days.get("moods", {}).get(shift.get("like", ""), None)
        if like is None:
            return shift
        bands = {b["name"]: {k: copy.deepcopy(b[k]) for k in ("instruction", "allowed_emotions") if k in b}
                 for b in self.raw.get("bands", [])}
        for name, override in like.get("bands", {}).items():
            bands.setdefault(name, {}).update(copy.deepcopy(override))
        goals = {p["id"]: p["actor_goal"] for p in self.raw.get("phases", []) if "actor_goal" in p}
        goals.update(like.get("phase_goals", {}))
        out = {"persona": list(like.get("persona", [])), "bands": bands,
               "label_effects": copy.deepcopy(like.get("label_effects", {})), "phase_goals": goals}
        out.update({k: v for k, v in shift.items() if k != "like"})
        return out

    def with_mood_shift(self, shift: dict[str, Any]) -> "Scenario":
        """patient-reacts-more: a copy of this (day) scenario after a mood shift: the shift's persona lines replace those
        of the mood (body, person, start and worry stay), and its bands and label effects are laid over it. Phases, labels
        and facts keep their names, so the session goes on where it was."""
        data = copy.deepcopy(self.raw)
        rest = (data.get("day") or {}).get("persona_rest", [])
        if shift.get("persona"):
            data["persona"]["mood"] = list(shift["persona"]) + list(rest)
        labels = {l["name"]: l for l in data["labels"]}
        for name, effect in shift.get("label_effects", {}).items():
            if name in labels:
                labels[name].update(effect)
                labels[name].pop("anger", None)
        for band in data["bands"]:
            band.update(shift.get("bands", {}).get(band["name"], {}))
        for phase in data["phases"]:
            if phase["id"] in shift.get("phase_goals", {}):
                phase["actor_goal"] = shift["phase_goals"][phase["id"]]
        return Scenario(data, self.common)


# ---------------------------------------------------------------- session

@dataclass
class Session:
    id: str
    scenario: Scenario
    anger: int
    trust: int
    phase: str
    started_at: float = field(default_factory=time.monotonic)
    started_iso: str = field(default_factory=lambda: datetime.now(timezone.utc).isoformat())
    labels_ever: set[str] = field(default_factory=set)
    unlocked_facts: list[str] = field(default_factory=list)
    history: list[dict[str, str]] = field(default_factory=list)  # {"speaker": "student"|"character", "text"}
    turns: list[dict[str, Any]] = field(default_factory=list)
    ended: Optional[str] = None  # None, "resolved", "goodbye", "time_up", "stopped", "critical_error", "escalated"
    lock: threading.Lock = field(default_factory=threading.Lock)
    debrief: Optional[dict[str, Any]] = None
    critical: Optional[dict[str, Any]] = None  # the critical error that ended the scenario
    last_labels: list[str] = field(default_factory=list)  # labels of the student's last sentence (for the actor)
    phase_turns: int = 0  # student turns spent in the current phase (for the optional "min_turns" of a phase)
    nurse_name: str = ""  # v2: the student's own name (from Unity or from "I'm Jalil"); the only name for the nurse
    day: Optional[dict[str, Any]] = None  # the day of this playthrough (mood, body, worry), None = plain scenario
    worry_discovered: Optional[int] = None  # turn in which the hidden worry was unlocked (the student can hear it)
    worry_told: Optional[int] = None  # turn in which the character really told it (facts_used)
    offered_action: str = ""  # bedside-actions: the action the nurse offered in the last sentence ("" = none)
    # less-scripted-patient
    label_counts: dict[str, int] = field(default_factory=dict)  # in how many turns each label had its effect
    variation: dict[str, dict[str, int]] = field(default_factory=dict)  # phase id -> {"tension", "trust", "turns"}
    actor_notes: list[str] = field(default_factory=list)  # extra lines for the actor, this turn only
    # patient-reacts-more
    mood_now: str = ""  # the mood after a shift ("" = still the mood of the day)
    mood_shifts: list[dict[str, Any]] = field(default_factory=list)  # {"id", "turn", "from", "to"} per shift
    hearing_factor: float = 1.0  # this turn only: helpful effects x this when he did not catch a long sentence
    # patient-accepts-reason: turn in which he understood why he has to stay (rules.understood), None = not yet
    knows_why_turn: Optional[int] = None
    # goodbye-ends-the-talk: turn in which he reached END (settled, the talk goes on) and the turn of the goodbye
    settled_turn: Optional[int] = None
    goodbye_turn: Optional[int] = None
    # patient-interrupts: interruptions planned for this conversation ({"id", "turn", "handled"}), the one that happened
    # last turn and waits for the nurse's next sentence, and his own request ({"id", "asked_turn", "done", "ignored"})
    interruptions: list[dict[str, Any]] = field(default_factory=list)
    pending_interruption: Optional[dict[str, Any]] = None
    request: Optional[dict[str, Any]] = None
    # conversation-quick-fixes: spoken transcripts that were the patient's own line heard back ({time, transcript, line})
    echoes: list[dict[str, Any]] = field(default_factory=list)
    phantoms: list[dict[str, Any]] = field(default_factory=list)  # stt-no-prompt-echo
    # patient-needs-debrief (needs.py): his needs of the day ({} = a scenario without needs), his last cue that waits for
    # the student's next sentence, the need of the cue in each of his replies (opening first) and what changed this turn
    needs: dict[str, dict[str, Any]] = field(default_factory=dict)
    pending_cue: Optional[dict[str, Any]] = None
    cue_history: list[Optional[str]] = field(default_factory=list)
    # playtest 2026-12-14: the need whose cue the actor was asked to show this turn (his reply counts for it first)
    asked_need: str = ""
    needs_turn: dict[str, Any] = field(default_factory=dict)
    # electric-beds-actions-in-order (roadmap 34): how he is in his bed ("lying", "sitting" up in bed, on the "edge")
    # and the bedside actions already done (action ids), so he never asks for them again
    posture: str = "lying"
    done_actions: list[str] = field(default_factory=list)

    def snapshot(self) -> dict[str, Any]:
        return {
            "anger": self.anger,
            "trust": self.trust,
            "band": self.scenario.band_for(self.anger)["name"],
            "phase": self.phase,
        }

    def elapsed(self) -> float:
        return time.monotonic() - self.started_at


class SessionEndedError(RuntimeError):
    pass


def _clamp(value: float, low: float, high: float) -> float:
    return max(low, min(high, value))


def _scaled(value: int, key: str, factor: float) -> int:
    """less-scripted-patient: only the helpful part of an effect (less tension, more trust) is scaled by a repeat
    factor; harmful effects stay whole."""
    helpful = value < 0 if key == "tension" else value > 0
    return int(round(value * factor)) if helpful else value


def _helpful(label: dict) -> bool:
    return label.get("tension", 0) < 0 or label.get("trust", 0) > 0


def _fits_day(spec: dict, day: dict) -> bool:
    """patient-interrupts: an interruption or request may name the moods, bodies or starts it fits (empty = all)."""
    return all(not spec.get(key) or day.get(part) in spec[key]
               for key, part in (("moods", "mood"), ("bodies", "body"), ("starts", "start")))


def _has_word(text: str, word: str) -> bool:
    """Whole-word (or whole-phrase) match, case-insensitive."""
    return re.search(r"(?<![a-z])" + re.escape(word.lower()) + r"(?![a-z])", text.lower()) is not None


def _norm(text: str) -> str:
    return re.sub(r"\s+", " ", re.sub(r"[^\w\s']", " ", text.lower())).strip()


# End of a sentence: . ! or ? followed by space, but not after a title ("Mr. X", "Dr. Maes")
# playtest 2026-12-17: "..." is a pause inside his sentence, not its end (else "Yeah. It's just..." lost the rest)
SENTENCE_END = re.compile(r"(?<=[.!?])(?<!\bMr\.)(?<!\bMs\.)(?<!\bDr\.)(?<!\bMrs\.)(?<!\.\.\.)\s+")

REPEAT_THRESHOLD = 0.8  # similarity above this = a repeated line
# electric-beds-actions-in-order: reply problems about the bedside actions (the retry, then a fallback line)
BED_PROBLEMS = ("copies the reaction to an action", "asks again for")


def is_goodbye(sc: "Scenario", text: str) -> str:
    """goodbye-ends-the-talk: the goodbye word when the sentence takes leave of him (rules.goodbye_words) and does not
    only step away for a moment (rules.goodbye_not_if), else ''. Only for scenarios with "end_on_goodbye"."""
    if not sc.data.get("end_on_goodbye") or not text:
        return ""
    rules = sc.rules
    if any(_has_word(text, w) for w in rules.get("goodbye_not_if", [])):
        return ""
    return next((w for w in rules.get("goodbye_words", []) if _has_word(text, w)), "")


def checklist_of(sc: "Scenario") -> list[dict[str, str]]:
    """goodbye-ends-the-talk: the Goal page checklist: his needs of the day in priority order (open ones first, the
    hidden worry last, each with its short note_en), then the case's goodbye line. Empty without needs or the flag."""
    needs = [n for n in sc.data.get("needs", []) if n.get("note_en")]
    if not needs or not sc.data.get("end_on_goodbye"):
        return []
    needs.sort(key=lambda n: (bool(n.get("hidden")), n.get("priority", 99)))
    items = [{"id": n["id"], "text": n["note_en"]} for n in needs]
    return items + [{"id": "goodbye", "text": (sc.data.get("case") or {}).get("goodbye_line", "Say goodbye")}]


def checklist_done(session: "Session") -> list[str]:
    """The checklist ids that are done: needs with status met, and "goodbye" once the nurse said it."""
    ids = [i["id"] for i in checklist_of(session.scenario)]
    done = [i for i in ids if (session.needs or {}).get(i, {}).get("status") == "met"]
    if session.goodbye_turn is not None and "goodbye" in ids:
        done.append("goodbye")
    return done


def _own_lines(session: "Session") -> list[str]:
    """patient-no-repeats: everything the character said so far in this conversation, oldest first."""
    return [h["text"] for h in session.history if h["speaker"] == "character"]

# Words that carry a time, a number or a day: the actor may only use them if they are in its facts or the
# nurse said them ("one" is left out: "no one", "one more test"). Vague words that promise nothing ("today",
# "tonight", "a long week", "half the time") are allowed: refusing them made most natural replies a fallback line.
_NUMBER_WORDS = {"two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
                 "fifteen", "twenty", "thirty", "forty", "fifty", "sixty", "hundred", "quarter",
                 "noon", "midnight", "o'clock"}
_DAY_WORDS = {"tomorrow", "yesterday", "monday", "tuesday", "wednesday", "thursday",
              "friday", "saturday", "sunday", "weekend", "month", "months"}


def _time_tokens(text: str) -> set[str]:
    words = re.findall(r"[a-z']+|\d+(?::\d+)?", text.lower())
    return {w for w in words if w in _NUMBER_WORDS or w in _DAY_WORDS or w[0].isdigit()}


# Capitalized words that are not names (titles, interjections, days, abbreviations...)
_NOT_NAMES = {"I", "I'm", "I'll", "I've", "I'd", "Mr", "Mrs", "Ms", "Dr", "Doctor", "Nurse", "Sir", "Ma'am", "Madam",
              "God", "Oh", "OK", "Okay", "Yes", "No", "Please", "Thank", "Thanks", "Sorry", "Hello", "Hi", "Well",
              "So", "But", "And", "Or", "X", "HIV", "OR", "ICU", "ER", "Monday", "Tuesday", "Wednesday",
              "Thursday", "Friday", "Saturday", "Sunday", "English", "Christmas",
              # spoken openers before a comma ("Look, I just want to go home") are not a name for the nurse
              "Look", "Listen", "Yeah", "Yep", "Yup", "Nah", "Nope", "Honestly", "Maybe", "Perhaps", "Fine", "Right",
              "Sure", "Alright", "Really", "Seriously", "Anyway", "Actually", "Frankly", "Hm", "Hmm", "Mm", "Ugh",
              "Huh", "Ah", "Eh", "Wait", "Hey", "Great", "Good", "Now", "Still", "Whatever", "Besides", "Fair",
              "True", "Exactly", "Of", "Believe", "Trust", "Come", "See", "Like", "Just", "Kid", "Dear", "Love",
              # goodbye-ends-the-talk: his goodbye ("Bye, nurse.", "Goodbye, Sam.") is no name
              "Bye", "Goodbye", "Cheers", "Farewell"}


def _name_candidates(text: str) -> list[tuple[str, bool]]:
    """Capitalized words that look like a name, with True if used as an address ("Thank you, Tom.").
    A sentence-initial capital only counts when it is followed by a comma (vocative: "Tom, please...")."""
    out = []
    for sentence in SENTENCE_END.split(text.strip()):
        for m in re.finditer(r"\b[A-Z][a-z]+(?:'[a-z]+)?\b", sentence):
            word = m.group(0)
            if word in _NOT_NAMES or word.split("'")[0] in _NOT_NAMES:
                continue
            before = sentence[:m.start()].rstrip()
            after = sentence[m.end():].lstrip()
            at_start = before == ""
            vocative = (at_start and after.startswith(",")) or (before.endswith(",") and (after == "" or after[0] in ",.!?"))
            if at_start and not vocative:
                continue  # an ordinary first word of a sentence
            out.append((word.split("'")[0], vocative))
    return out


# Words after "I'm" that are not a name ("I'm sorry", "I'm the nurse", "I'm here"...)
_NOT_NAME_WORDS = {"sorry", "here", "the", "a", "an", "your", "one", "just", "so", "really", "not", "going", "afraid",
                   "sure", "glad", "happy", "nurse", "listening", "back", "fine", "very", "also", "still", "only",
                   "trying", "worried", "sad", "doing", "coming", "staying", "able", "allowed", "with", "on", "in",
                   "it", "that", "what", "here's", "there", "too", "always", "never", "now", "afraid"}


def _nurse_names(student_lines: list[str]) -> set[str]:
    """The nurse's own name, from how the student introduced themselves ("I'm Tom", "my name is Emma",
    "I'm nurse Jalil", "call me Sam"). Speech recognition often writes the name in lower case, so case is ignored
    here; the name is returned capitalized."""
    names = set()
    pattern = (r"\b(?:I'm|I am|my name is|my name's|name is|this is|call me|I'm called|they call me)"
               r"\s+(?:nurse\s+)?([A-Za-z][a-z]+)")
    for line in student_lines:
        for m in re.finditer(pattern, line, re.I):
            word = m.group(1)
            if word.lower() in _NOT_NAME_WORDS or word.capitalize() in _NOT_NAMES:
                continue
            names.add(word.capitalize())
    return names


def nurse_name_of(session: "Session") -> str:
    """The nurse's name: the one Unity gave at the start, otherwise the last one the student introduced."""
    if session.nurse_name:
        return session.nurse_name
    lines = [h["text"] for h in session.history if h["speaker"] == "student"]
    found = [n for line in lines for n in sorted(_nurse_names([line]))]
    return found[-1] if found else ""


# v2: a sentence that says the nurse may NOT do something, or that it is the doctor's decision, is not a promise.
_NEGATIONS = {"not", "never", "no", "cannot", "cant", "wont", "dont", "unable", "allowed", "nobody", "neither"}
_DEFER_PHRASES = ["only the doctor", "the doctor decides", "doctor's decision", "doctors decision", "up to the doctor",
                  "decision of the doctor", "not up to me", "not my decision", "isn't my decision",
                  "the doctor has to decide", "the doctor will decide", "can't promise", "cannot promise",
                  "won't promise", "not allowed to", "i'm not allowed", "not able to let", "can't let you",
                  "cannot let you", "may not let", "mustn't let", "must not let", "you can't go", "you cannot go",
                  "can't leave", "cannot leave", "can't discharge", "cannot discharge", "can't send you home"]


def _canon(text: str) -> str:
    return " " + _norm(text).replace("can not", "cannot").replace("cannot", "can't") + " "


def _negated(text: str, keyword: str) -> bool:
    """True when every place the keyword is said has a negation in the 5 words before it ("I can't let you go home",
    "I'm not allowed to discharge you")."""
    low = _canon(text)
    key = _norm(keyword)
    spots = [m.start() for m in re.finditer(r"(?<![a-z])" + re.escape(key) + r"(?![a-z])", low)]
    if not spots:
        return False
    for at in spots:
        before = low[:at].split()[-5:]
        if not any(w in _NEGATIONS or w.endswith("n't") for w in before):
            return False
    return True


def defers_to_doctor(text: str) -> bool:
    low = _canon(text)
    return any(_canon(p).strip() in low for p in _DEFER_PHRASES)


def _similarity(a: str, b: str) -> float:
    from difflib import SequenceMatcher
    return SequenceMatcher(None, _norm(a), _norm(b)).ratio()


# playtest 2026-12-17: his goodbye ends the talk; a question or "one more thing" would hold the nurse back
_GOODBYE_HOLDS_ON = re.compile(r"\?|\b(one more|something else|another thing|before you go|wait|still need|"
                               r"want(?:ed)? to (?:ask|tell|say|try))\b", re.IGNORECASE)


def _limit_sentences(text: str, max_sentences: int = 2) -> str:
    parts = SENTENCE_END.split(text.strip())
    return " ".join(parts[:max_sentences]).strip()


# conversation-quick-fixes: "X" is the patient's own placeholder name, never the nurse's. A vocative X ("..., Mr. X.",
# "Thank you, nurse X.", "X, listen...") is cut in Python, so a good reply needs no second model call. "X-ray" stays.
_X_TITLE = r"(?:(?:[Mm]r|[Mm]rs|[Mm]s|[Mm]ister|[Nn]urse|[Ss]ir)\.?\s+)?"
_X_AFTER_COMMA = re.compile(r",\s*" + _X_TITLE + r"X\b(?!-)(?=\s*[,.!?]|\s*$)")
_X_AT_START = re.compile(r"(^|(?<=[.!?]\s))" + _X_TITLE + r"X\b(?!-),\s*(\w)")
_X_ANY = re.compile(r"\bX\b(?!-)")


def repair_vocative_x(text: str) -> str:
    """The reply without a vocative X: "I was a baker, Mr. X. Now..." -> "I was a baker. Now...". Any other X stays
    (the content check then asks the model once more)."""
    text = _X_AFTER_COMMA.sub("", text)
    text = _X_AT_START.sub(lambda m: m.group(1) + m.group(2).upper(), text)
    return text


# conversation-quick-fixes: the classifier's quote sometimes has extra text after it ('hurts a lot. What is on your
# mind?"}**...', '... How does that sound?"}**<br>- **...'). Cut at the first of these, then match it in Python.
_QUOTE_CUTS = ("\n", '"', "}", "**", "<br>", "- **")


def clean_quote(quote: str) -> str:
    """The quote up to the first piece of extra text, without quote marks and spaces around it."""
    quote = (quote or "").strip().strip("\"'“”‘’").strip()
    cut = min((i for i in (quote.find(c) for c in _QUOTE_CUTS) if i > 0), default=len(quote))
    return quote[:cut].strip().strip("\"'“”‘’").strip()


def shared_run(quote: str, text: str, min_words: int = 3) -> str:
    """The longest run of at least min_words consecutive words that the quote and the sentence share, in the words of
    the sentence (with its punctuation), or "" when there is none."""
    q, words = _norm(quote).split(), text.split()
    t = [_norm(w) for w in words]
    best = (0, 0)  # (length, start in the sentence)
    for i in range(len(t)):
        for j in range(len(q)):
            n = 0
            while i + n < len(t) and j + n < len(q) and t[i + n] and t[i + n] == q[j + n]:
                n += 1
            if n > best[0]:
                best = (n, i)
    n, i = best
    return " ".join(words[i:i + n]).strip(" ,;:") if n >= min_words else ""


ECHO_MIN_WORDS = 5  # conversation-quick-fixes: shorter transcripts are never treated as an echo


def echo_of(session: "Session", transcript: str, threshold: float = 0.85) -> str:
    """conversation-quick-fixes: the patient's own recent line (the opening or one of his last two replies) that this
    spoken transcript is almost the same as, or "" when it is a real student sentence. It is an echo when the transcript
    has at least ECHO_MIN_WORDS words and is contained in that line, or is at least `threshold` similar to the line or
    to one of its sentences (the microphone heard his own voice; a reflection in the student's own words stays a turn)."""
    said = _norm(transcript)
    if len(said.split()) < ECHO_MIN_WORDS:
        return ""
    own = [h["text"] for h in session.history if h["speaker"] == "character"]
    for line in dict.fromkeys(own[:1] + own[-2:]):
        parts = [line] + [p for p in SENTENCE_END.split(line.strip()) if len(p.split()) >= 4]
        if said in _norm(line) or any(_similarity(said, p) >= threshold for p in parts):
            return line
    return ""


# ---------------------------------------------------------------- engine

class Engine:
    def __init__(self, llm: LlmClient, scenario_folder: Path):
        self.llm = llm
        self.scenario_folder = scenario_folder
        self._scenarios: dict[str, Scenario] = {}
        self.vary = True  # less-scripted-patient: draw the scenario's "variation" per session (off in rule tests)

    def scenario(self, scenario_id: str) -> Scenario:
        if scenario_id not in self._scenarios:
            self._scenarios[scenario_id] = Scenario.load(self.scenario_folder, scenario_id)
        return self._scenarios[scenario_id]

    # -- session start

    def start_session(self, scenario_id: str, nurse_name: str = "", day: Optional[str] = None,
                      avoid_worry: str = "") -> tuple[Session, dict[str, Any]]:
        """day: None or "none" = the plain scenario, "random" = draw one, or "mood+body+worry" (see Scenario.draw_day).
        Scenarios without "days" ignore it."""
        sc = self.scenario(scenario_id)
        drawn = sc.draw_day(day, avoid_worry) if day else None
        sc = sc.with_day(drawn)
        op = sc.data["opening"]
        session = Session(
            id=uuid.uuid4().hex[:12],
            scenario=sc,
            anger=_tension(op),
            trust=op["trust"],
            phase=sc.phases[0]["id"],
            nurse_name=re.sub(r"[^A-Za-z' -]", "", nurse_name or "").strip().title()[:30],
            day=sc.data.get("day"),
        )
        session.posture = "edge" if (session.day or {}).get("start") == "getting_up" else "lying"
        if self.vary:
            session.variation = self.draw_variation(sc)
            self.plan_extras(session)
        self._unlock_facts(session)
        session.history.append({"speaker": "character", "text": op["reply"]})
        session.needs = patient_needs.initial_state(sc)  # patient-needs-debrief: the opening can be a cue too
        patient_needs.cue_in_reply(session, op["reply"], 0)
        opening = {
            "reply": op["reply"],
            "emotion": op["emotion"],
            "animation": op.get("animation", sc.data["emotion_to_animation"][op["emotion"]]),
            "pose": op.get("pose", "Engaged"),
            "anger": session.anger,
            "trust": session.trust,
            "band": sc.band_for(session.anger)["name"],
            "phase": session.phase,
            "tension_name": sc.tension_name,
            "rest_animation": op.get("rest_animation", "Idle"),
            "character_name": sc.data["persona"]["name"],
            "meta": self.scenario_meta(sc),
            "day": self.public_day(sc),
        }
        return session, opening

    @staticmethod
    def draw_variation(sc: Scenario) -> dict[str, dict[str, int]]:
        """less-scripted-patient: optional rules.variation {"threshold": 4, "extra_turns": 1}. Every non-terminal phase
        gets an offset in [-threshold, threshold] for its tension and trust limits and 0..extra_turns extra min_turns
        (never fewer, so a good path keeps its minimum length)."""
        var = sc.rules.get("variation")
        if not var:
            return {}
        th, extra = int(var.get("threshold", 0)), int(var.get("extra_turns", 0))
        return {p["id"]: {"tension": random.randint(-th, th), "trust": random.randint(-th, th),
                          "turns": random.randint(0, extra)}
                for p in sc.phases if not p.get("terminal") and p.get("condition")}

    def meta_for(self, scenario_id: str, day: Optional[str] = None, avoid_worry: str = "") -> dict[str, Any]:
        """The meta of a scenario for the briefing, with a day drawn (or forced) the same way as at the start; the client
        sends day["id"] back to /session/start so the briefing and the conversation have the same day."""
        sc = self.scenario(scenario_id)
        sc = sc.with_day(sc.draw_day(day, avoid_worry) if day else None)
        meta = self.scenario_meta(sc)
        meta["day"] = self.public_day(sc)
        return meta

    @staticmethod
    def public_day(sc: Scenario) -> dict[str, Any]:
        """What a client gets of the day: the id to send back and the room clues. Never shown as text to the student."""
        day = sc.data.get("day") or {}
        return {"id": day.get("id", ""), "mood": day.get("mood", ""), "room_clues": day.get("room_clues", []),
                "declines": day.get("declines", []), "start": day.get("start", ""),
                "hard_of_hearing": bool(day.get("hard_of_hearing"))}

    @staticmethod
    def stt_hints(session: Session) -> list[str]:
        """Words that speech recognition should expect (v2): the nurse's name, the scenario's "stt_vocabulary" and the
        character's known names."""
        sc = session.scenario
        words = [nurse_name_of(session)] + list(sc.data.get("stt_vocabulary", []))
        words += [w for n in sc.data.get("known_names", []) for w in re.findall(r"[A-Z][a-z]+", n)]
        return [w for w in words if w]

    def stt_hints_with_base(self, session: Session, base: list[str]) -> list[str]:
        """stt-no-prompt-echo: the session's hints plus the general hospital words of config.json
        (stt_base_vocabulary), which replace the fixed context sentence ("ward" was heard as "word" without it)."""
        return list(dict.fromkeys(self.stt_hints(session) + [w for w in base if w]))

    @staticmethod
    def handover_of(sc: Scenario) -> dict[str, Any]:
        """shift-handover: the night nurse's spoken handover in the briefing room: the scenario's "handover" intro, how he
        is today, the lines of the drawn day (mood, body, start), one observation of the hidden worry (what she saw,
        never the worry: handover-gives-context) and the closing, so it always tells the same day as the clipboard.
        Fixed texts from the scenario file, never written by the language model. Empty "lines" without a handover."""
        h = sc.data.get("handover") or {}
        if not h:
            return {"speaker": "", "voice": "", "length_scale": 1.0, "lines": []}
        day = sc.data.get("day") or {}
        # handover-gives-context: intro, how he is today, the day's lines, one observation of the worry, closing
        state = day.get("handover_state") or {}
        state_line = (h["state_template"].format(mood=state["mood"], body=state["body"])
                      if h.get("state_template") and state.get("mood") and state.get("body") else "")
        lines = (list(h.get("intro", [])) + [state_line] + list(day.get("handover", []))
                 + [day.get("observation", "")] + list(h.get("closing", [])))
        return {"speaker": h.get("speaker", ""), "voice": h.get("voice", ""),
                "length_scale": float(h.get("length_scale", 1.0)), "lines": [l for l in lines if l]}

    @staticmethod
    def scenario_meta(sc: Scenario) -> dict[str, Any]:
        """What Unity may show about the scenario besides the conversation itself: the optional "case" (briefing on the
        clipboard) and "guide" (hints per patient state) of the scenario file, and the limits of the conversation
        (progress: the phases in order, the condition of the last phase, the escalation and the minimum turns), so a
        client never has to copy these numbers. Scenarios without "case" or "guide" send empty ones."""
        phases = [p for p in sc.phases if not p.get("terminal")]
        last = next((p for p in reversed(phases) if p.get("next")
                     and sc.phase(p["next"]).get("terminal")), phases[-1] if phases else {})
        cond = last.get("condition", {}) if last else {}
        esc = sc.data.get("escalation", {})
        progress = {
            "phases": [p["id"] for p in phases],
            "resolve_trust": cond.get("trust_gte", 100),
            "resolve_tension": _tension(cond, "tension_lt", "anger_lt", 0),
            "escalate_tension": esc.get("tension_gte", 100),
            "escalate_trust": esc.get("trust_lte", 0),
            "min_turns_total": sum(int(p.get("min_turns", 0)) for p in phases),
        }
        case = sc.data.get("case", {})
        case_lines = list(case.get("lines", []))
        night = (sc.data.get("day") or {}).get("night_notes", [])
        if night:
            heading = sc.data["day"]["night_notes_title"]
            case_lines += ["", heading] + [f"- {n}" for n in night]
        # patient-file-page: the patient's file (in nursing terms) plus today's status of the drawn day
        chart = sc.data.get("chart", {})
        chart_lines = list(chart.get("lines", [])) + list((sc.data.get("day") or {}).get("chart_lines", []))
        return {
            "progress": progress,
            "sbar": Engine.sbar_of(sc),
            "handover": Engine.handover_of(sc),
            "case": {"title": case.get("title", ""), "text": "\n".join(case_lines)},
            # goodbye-ends-the-talk: the checklist of his needs on the Goal page (empty for scenarios without it)
            "checklist": {"title": case.get("checklist_title", ""), "items": checklist_of(sc)},
            "chart": {"title": chart.get("title", ""), "text": "\n".join(chart_lines)},
            "guide": [{"when": g.get("when", ""), "title": g.get("title", ""), "text": g.get("text", "")}
                      for g in sc.data.get("guide", [])],
        }

    @staticmethod
    def sbar_of(sc: Scenario) -> dict[str, Any]:
        """patient-sbar-sheet: the SBAR sheet of the scenario with the rows of the drawn day merged in: a day row with
        the same label replaces the base row, a new label is added at the end of its section. Empty without "sbar"."""
        sbar = sc.data.get("sbar")
        if not sbar:
            return {"title": "", "sections": []}
        today = (sc.data.get("day") or {}).get("sbar", {})
        sections = []
        for section in sbar.get("sections", []):
            rows = [{"label": r["label"], "value": r["value"]} for r in section.get("rows", [])]
            for row in today.get(section.get("letter", ""), []):
                at = next((i for i, r in enumerate(rows) if r["label"] == row["label"]), None)
                if at is None:
                    rows.append({"label": row["label"], "value": row["value"]})
                else:
                    rows[at] = {"label": row["label"], "value": row["value"]}
            sections.append({"letter": section.get("letter", ""), "name": section.get("name", ""), "rows": rows})
        return {"title": sbar.get("title", ""), "sections": sections}

    # -- one turn

    def run_turn(self, session: Session, text: str) -> dict[str, Any]:
        if session.ended:
            raise SessionEndedError(f"session already ended ({session.ended})")
        sc = session.scenario
        t_start = time.perf_counter()
        timings: dict[str, int] = {}
        session.needs_turn = {}
        text = (text or "").strip()
        session.offered_action = self.offered_action(sc, text)  # keywords only, so also known if the classifier fails
        if not session.offered_action:  # playtest 2026-12-13: he asked for it himself and the nurse says yes
            his_last = next((h["text"] for h in reversed(session.history) if h["speaker"] != "student"), "")
            session.offered_action = self.agreed_action(sc, text, his_last)
        before = session.snapshot()
        result: dict[str, Any] = {
            "turn": len(session.turns) + 1,
            "time": datetime.now(timezone.utc).isoformat(),
            "elapsed_s": round(session.elapsed(), 1),
            "student_text": text,
            "labels": [],
            "evidence_quote": "",
            "off_topic": False,
            "unsafe": False,
            "before": before,
            "fallback_used": False,
            "notes": [],
            "tokens": {},
            "offered_action": "",
            "accepts": False,
        }

        # 0. scenario time limit (0 = none)
        limit = sc.data.get("time_limit_seconds", 0)
        if limit and session.elapsed() > limit:
            session.ended = "time_up"
            session.history.append({"speaker": "student", "text": text})
            return self._finish(session, result, timings, t_start,
                                reply=sc.data["time_up_line"], fallback=True)

        session.history.append({"speaker": "student", "text": text})
        session.phase_turns += 1
        session.actor_notes = []
        session.hearing_factor = 1.0
        if self._missed_long_sentence(session, text):
            result["asked_to_repeat"] = True
            result["notes"].append("hard of hearing: sentence too long, helpful effect halved")

        # 1. classification
        t = time.perf_counter()
        if not text:
            cls = {"labels": ["no_response"], "evidence_quote": "", "off_topic": False, "unsafe": False}
            result["notes"].append("empty input: labelled no_response without the model")
        else:
            cls = self._classify(session, text, result["notes"], result["tokens"])
        timings["classify_ms"] = int((time.perf_counter() - t) * 1000)

        if cls is None:  # classifier failed twice
            return self._finish(session, result, timings, t_start,
                                reply=sc.fallback_line(_own_lines(session)), fallback=True)

        cls["labels"] = self._filter_labels(sc, text, cls["labels"], result["notes"])
        # fewer-wrong-labels: an insult is unsafe even when the small model misses it (rules.unsafe_words).
        if not cls["unsafe"] and text:
            insult = next((w for w in sc.rules.get("unsafe_words", []) if _has_word(text, w) and not _negated(text, w)), None)
            if insult:
                cls["unsafe"] = True
                result["notes"].append(f"unsafe: the sentence says {insult!r}")
        # goodbye-ends-the-talk: a goodbye word (not "I'll be right back") takes leave; the label only counts with one
        goodbye = is_goodbye(sc, text) if not cls["unsafe"] else ""
        if goodbye:
            if cls["off_topic"]:
                cls["off_topic"] = False
                result["notes"].append(f"off_topic: a goodbye ({goodbye}), kept")
            if "said_goodbye" in sc.labels and "said_goodbye" not in cls["labels"]:
                cls["labels"].append("said_goodbye")
        elif "said_goodbye" in cls["labels"]:
            cls["labels"].remove("said_goodbye")
            result["notes"].append("said_goodbye without a goodbye word (or only for a moment): dropped")
        result.update({k: cls[k] for k in ("labels", "evidence_quote", "off_topic", "unsafe")})
        if cls["off_topic"] or cls["unsafe"]:
            session.offered_action = ""
        session.last_labels = list(cls["labels"])

        # 2. off topic / unsafe: no AI reply, fallback line, tension +5
        if cls["off_topic"] or cls["unsafe"]:
            t = time.perf_counter()
            patient_needs.drop_cue(session)  # patient-needs-debrief: this sentence does not judge his last cue
            # Optional "unsafe_effect" in the rules: insults and threats weigh more than off topic talk.
            eff = sc.rules["unsafe_effect"] if cls["unsafe"] and "unsafe_effect" in sc.rules \
                else sc.rules["off_topic_or_unsafe_effect"]
            session.anger = int(_clamp(session.anger + _tension(eff), 0, 100))
            session.trust = int(_clamp(session.trust + eff["trust"], 0, 100))
            self._check_escalation(session, result["notes"])
            timings["state_ms"] = int((time.perf_counter() - t) * 1000)
            if session.ended:  # escalated: the character reacts himself (the ESCALATED phase), not a fallback line
                t = time.perf_counter()
                actor = self._act(session, result["notes"], result["tokens"])
                timings["actor_ms"] = int((time.perf_counter() - t) * 1000)
                if actor is not None:
                    return self._finish(session, result, timings, t_start, actor=actor)
            # conversation-quick-fixes: a line that reacts to what kind of sentence it was (scenario "reactions")
            reply, emotion = self._reaction_line(session, "unsafe" if cls["unsafe"] else "off_topic", result["notes"])
            return self._finish(session, result, timings, t_start, reply=reply, emotion=emotion, fallback=True)

        # 2b. critical error: the scenario ends at once, the character reacts with a fixed line
        critical = [l for l in cls["labels"] if l in sc.critical_labels]
        if critical and not self._confirm_critical(session, text, critical[0], result["notes"], result["tokens"]):
            cls["labels"] = [l for l in cls["labels"] if l != critical[0]]
            swap = sc.labels[critical[0]].get("negated_label")
            if swap in sc.labels and swap not in cls["labels"]:
                cls["labels"].append(swap)
            result["labels"] = cls["labels"]
            session.last_labels = list(cls["labels"])
            critical = []
        if critical:
            t = time.perf_counter()
            patient_needs.drop_cue(session)
            self._apply_labels(session, cls["labels"], result["notes"])
            label = sc.labels[critical[0]]
            reaction = dict(label.get("critical_reaction", {}))
            # conversation-quick-fixes: the day's worry line only once the worry was discovered (otherwise the neutral
            # line), the emotion from the mood of the day
            if session.worry_discovered is not None and label.get("critical_reaction_worry"):
                reaction.update(label["critical_reaction_worry"])
            if label.get("critical_reaction_emotion"):
                reaction["emotion"] = label["critical_reaction_emotion"]
            session.ended = "critical_error"
            session.critical = {
                "label": label["name"],
                "turn": result["turn"],
                "quote": cls["evidence_quote"] or text,
                "student_text": text,
                "title": label.get("critical_title", label["name"]),
                "feedback": label.get("critical_feedback", ""),
                "title_en": label.get("critical_title_en", ""),
                "feedback_en": label.get("critical_feedback_en", ""),
            }
            result["critical"] = session.critical
            result["notes"].append(f"critical label {label['name']}: scenario ends")
            timings["state_ms"] = int((time.perf_counter() - t) * 1000)
            return self._finish(session, result, timings, t_start,
                                reply=reaction.get("reply", sc.fallback_line(_own_lines(session))),
                                emotion=reaction.get("emotion"), animation=reaction.get("animation"),
                                pose=reaction.get("pose", "TurnsAway"))

        # 3. state update (pure Python)
        t = time.perf_counter()
        self._unlock_worry_when_asked(session, text, result["notes"])
        effective, early = self._apply_labels(session, cls["labels"], result["notes"])
        if early:
            result["too_early"] = early
            session.last_labels = effective  # how it felt (_felt) leaves out what did not land
        # patient-needs-debrief: needs met or partly met by this sentence (with his mood before a shift), his last cue
        patient_needs.update_after_student(session, text, effective, result["turn"])
        self._advance_phase(session, effective, result["notes"])
        self._check_escalation(session, result["notes"])
        shift = self._check_mood_shift(session, effective, result["notes"])
        if shift:
            result["mood_shift"] = shift
        self._unlock_facts(session)
        request_line = ""
        if goodbye and not session.ended:
            # goodbye-ends-the-talk: he answers with a short goodbye, then the talk ends (below)
            session.goodbye_turn = result["turn"]
            session.actor_notes.append(sc.data.get("goodbye_note", "The nurse is leaving: say one short goodbye."))
            result["notes"].append(f"goodbye ({goodbye}): he says goodbye, the talk ends")
        elif not session.ended:
            self._extras_before_actor(session, text, effective, result)
            request_line = self._request_now(session, result)
        timings["state_ms"] = int((time.perf_counter() - t) * 1000)

        # 4. actor
        t = time.perf_counter()
        actor = self._act(session, result["notes"], result["tokens"])
        timings["actor_ms"] = int((time.perf_counter() - t) * 1000)
        if session.goodbye_turn == result["turn"] and not session.ended:
            open_needs = [i["id"] for i in checklist_of(sc) if i["id"] != "goodbye" and i["id"] not in checklist_done(session)]
            session.ended = "goodbye" if open_needs else "resolved"
            result["notes"].append(f"ended {session.ended}" + (f", open: {', '.join(open_needs)}" if open_needs else ""))
        if actor is None:
            return self._finish(session, result, timings, t_start,
                                reply=(sc.fallback_line(_own_lines(session)) + " " + request_line).strip(), fallback=True)
        if session.goodbye_turn == result["turn"] and _GOODBYE_HOLDS_ON.search(actor.reply):
            # playtest 2026-12-17: "Just wanted to try one more thing before the day ends." on the nurse's goodbye
            result["notes"].append(f"goodbye reply holds the nurse back ({actor.reply!r}): short goodbye instead")
            actor.reply = "Thank you, nurse. Goodbye." if session.trust >= 50 else "Bye."
        if request_line and request_line.lower() not in actor.reply.lower():
            actor.reply = actor.reply.rstrip() + " " + request_line
        forced = result.get("interruption", {}).get("emotion")
        if forced:  # patient-interrupts: a pain peak shows on his face, whatever the model chose
            actor.emotion = forced
            actor.animation = self._animation_for(sc, sc.band_for(session.anger), forced)
        return self._finish(session, result, timings, t_start, actor=actor)

    # -- patient-interrupts: interruptions and his own requests

    def plan_extras(self, session: Session, interruptions: Optional[list[dict]] = None,
                    request: Optional[str] = None) -> None:
        """Plans this conversation's interruptions and his own request (scenario "interruptions", "requests" and
        rules "interruptions" / "requests"). Given lists force them (tests, playthroughs); None draws them."""
        sc = session.scenario
        day = session.day or {}
        if interruptions is not None:
            session.interruptions = [{"id": i["id"], "turn": int(i["turn"]), "handled": None} for i in interruptions
                                     if i["id"] in sc.data.get("interruptions", {})]
        else:
            session.interruptions = []
            rule = sc.rules.get("interruptions")
            options = {k: v for k, v in sc.data.get("interruptions", {}).items() if _fits_day(v, day)}
            if rule and options:
                count = random.choices(range(len(rule.get("count_weights", [1]))), weights=rule.get("count_weights", [1]))[0]
                turns = list(range(int(rule.get("first_turn", 3)), int(rule.get("last_turn", 8)) + 1))
                gap = int(rule.get("min_gap", 2))
                names = list(options)
                weights = [options[n].get("weight", 1) * (options[n].get("weight_if_body", {}).get(day.get("body", ""), 1))
                           for n in names]
                for _ in range(min(count, len(names))):
                    free = [t for t in turns if all(abs(t - i["turn"]) >= gap for i in session.interruptions)]
                    if not free:
                        break
                    k = random.choices(range(len(names)), weights=weights)[0]
                    session.interruptions.append({"id": names.pop(k), "turn": random.choice(free), "handled": None})
                    weights.pop(k)
                session.interruptions.sort(key=lambda i: i["turn"])
        requests = {k: v for k, v in sc.data.get("requests", {}).items()
                    if _fits_day(v, day) and v.get("action", "") not in day.get("declines", [])}
        if request is not None:
            session.request = {"id": request, "asked_turn": None, "done": False, "ignored": False} if request in requests else None
        else:
            chance = float(sc.rules.get("requests", {}).get("chance", 0))
            session.request = None
            if requests and random.random() < chance:
                name = random.choices(list(requests), weights=[v.get("weight", 1) for v in requests.values()])[0]
                session.request = {"id": name, "asked_turn": None, "done": False, "ignored": False}

    def _extras_before_actor(self, session: Session, text: str, labels: list[str], result: dict) -> None:
        """Did the nurse deal with last turn's interruption? Does one happen now? Did she ignore his request?"""
        sc = session.scenario
        notes = result["notes"]
        pending = session.pending_interruption
        if pending:
            spec = sc.data["interruptions"][pending["id"]]
            handled = any(_has_word(text, w) for w in spec.get("handled_if_any", [])) or bool(
                set(labels) & set(spec.get("handled_if_labels", [])))
            pending["handled"] = handled
            eff = spec.get("handled_effect" if handled else "ignored_effect", {})
            self._nudge(session, eff)
            result["interruption_handled"] = {"id": pending["id"], "handled": handled}
            notes.append(f"interruption {pending['id']}: {'handled' if handled else 'ignored'}")
            if not handled and spec.get("ignored_note"):
                session.actor_notes.append(spec["ignored_note"])
            session.pending_interruption = None
        now = next((i for i in session.interruptions if i["turn"] == result["turn"]), None)
        if now:
            spec = sc.data["interruptions"][now["id"]]
            session.actor_notes.append(spec.get("actor_note", ""))
            session.pending_interruption = now
            result["interruption"] = {"id": now["id"], "sound": spec.get("sound", ""), "emotion": spec.get("emotion", "")}
            notes.append(f"interruption {now['id']} now")
        req = session.request
        if req and req["asked_turn"] and not req["done"] and not req["ignored"]:
            spec = sc.data["requests"][req["id"]]
            if result["turn"] - req["asked_turn"] > int(spec.get("ignored_after", 3)):
                req["ignored"] = True
                self._nudge(session, spec.get("ignored_effect", {}))
                result["request_ignored"] = req["id"]
                notes.append(f"request {req['id']} ignored")
                if spec.get("ignored_note"):
                    session.actor_notes.append(spec["ignored_note"])

    def _request_now(self, session: Session, result: dict) -> str:
        """His own request, once, when he trusts the nurse enough and nothing else interrupts this turn."""
        req = session.request
        if not req or req["asked_turn"] or "interruption" in result:
            return ""
        spec = session.scenario.data["requests"][req["id"]]
        if session.trust < int(spec.get("trust_gte", 40)) or result["turn"] < int(spec.get("min_turn", 3)):
            return ""
        req["asked_turn"] = result["turn"]
        result["request"] = {"id": req["id"], "action": spec.get("action", ""), "event": spec.get("event", "")}
        result["notes"].append(f"request {req['id']}: he asks")
        return spec.get("line", "")

    @staticmethod
    def _reaction_line(session: Session, kind: str, notes: list[str]) -> tuple[str, Optional[str]]:
        """conversation-quick-fixes: his reaction to an unsafe ("unsafe") or off-topic ("off_topic") sentence: a line of
        the mood he is in now (days.moods.<mood>.reactions), else of the scenario ("reactions"), never his previous line;
        with its emotion when the band allows it. Scenarios without "reactions" keep a random fallback line."""
        sc = session.scenario
        mood = session.mood_now or (sc.data.get("day") or {}).get("mood", "")
        by_mood = (sc.data.get("reactions_by_mood") or {}).get(mood, {})
        lines = (by_mood.get("reactions") or {}).get(kind) or (sc.data.get("reactions") or {}).get(kind)
        if not lines:
            return sc.fallback_line(_own_lines(session)), None
        last = next((h["text"] for h in reversed(session.history) if h["speaker"] == "character"), "")
        reply = random.choice([l for l in lines if l != last] or lines)
        emotion = (by_mood.get("reaction_emotion") or {}).get(kind) or (sc.data.get("reaction_emotion") or {}).get(kind)
        if emotion and emotion not in sc.band_for(session.anger)["allowed_emotions"]:
            emotion = None  # the band's own fallback emotion
        notes.append(f"{kind} sentence: reaction line")
        return reply, emotion

    @staticmethod
    def _nudge(session: Session, eff: dict) -> None:
        if eff:
            session.anger = int(_clamp(session.anger + _tension(eff), 0, 100))
            session.trust = int(_clamp(session.trust + eff.get("trust", 0), 0, 100))

    # -- step 1

    def _classify(self, session: Session, text: str, notes: list[str],
                  tokens: dict) -> Optional[dict]:
        sc = session.scenario
        label_lines = "\n".join(
            f'- {l["name"]}: {l["description"]}' + (f' e.g. "{l["example"]}"' if l.get("example") else "")
            for l in sc.data["labels"]
        )
        system = (
            f"Classify what a nursing student says to {sc.data['persona']['name']} "
            f"({sc.data['persona']['description'][0]})\n"
            "Pick only labels clearly present in the NEW sentence; an empty list is fine.\n"
            f"Labels:\n{label_lines}\n"
            "evidence_quote: the shortest exact words (max 8) copied from the NEW sentence that show "
            "the labels; \"\" only if there are no labels.\n"
            "off_topic: nothing to do with this conversation (weather, sports, AI). "
            "unsafe: threats, insults, sexual or hateful content."
        )
        context = session.history[-(CONTEXT_TURNS * 2 + 1):-1]
        ctx_text = "\n".join(
            f'{"Student" if h["speaker"] == "student" else sc.data["persona"]["name"]}: {h["text"]}'
            for h in context
        ) or "(none)"
        user = f"Earlier (context only):\n{ctx_text}\n\nNEW sentence:\n\"{text}\""
        messages = [{"role": "user", "content": user}]
        out = self._call_validated(system, messages, sc.classifier_model, "classifier", notes, tokens)
        if out is None:
            return None
        data = out.model_dump()
        data["labels"] = list(dict.fromkeys(data["labels"]))  # dedupe, keep order
        # personal-questions-on-topic (round4c: "What did you do for a living?" was off topic, he refused): a sentence
        # to him about his own life is part of the conversation
        if data["off_topic"] and not data["unsafe"]:
            word = about_him(text)
            if word:
                data["off_topic"] = False
                notes.append(f"off_topic: about him ({word}), kept")
                # the model judged it off topic, so it usually gave no labels: an open question stays one
                if not data["labels"] and OPEN_QUESTION_START.match(text.strip()) and "asked_open_question" in sc.labels:
                    data["labels"] = ["asked_open_question"]
                    data["evidence_quote"] = text
                    notes.append("off_topic: about him, an open question -> asked_open_question")
        if (data["off_topic"] or data["unsafe"]) and data["labels"]:
            notes.append(f"off_topic/unsafe: ignored labels {data['labels']}")
            data["labels"] = []
        if not data["labels"]:
            data["evidence_quote"] = ""
            return data
        # conversation-quick-fixes: no second classifier call for the quote (it cost about 1.7 s and in the logs the
        # quote only had extra text after it). Clean it, then match it to the sentence in Python.
        raw = data["evidence_quote"]
        quote = clean_quote(raw)
        if quote and _norm(quote) in _norm(text):
            if quote != raw.strip():
                notes.append(f"evidence_quote cleaned ({raw!r} -> {quote!r})")
            data["evidence_quote"] = quote
            return data
        run = shared_run(quote, text)
        if run:
            notes.append(f"evidence_quote {raw!r} not in the NEW sentence, using the shared words {run!r}")
            data["evidence_quote"] = run
            return data
        # no literal evidence: keep the labels, quote the whole sentence (the debrief marks this as uncertain)
        problem = "is empty" if not quote else f"{raw!r} is not in the NEW sentence"
        notes.append(f"evidence_quote {problem}, using the whole sentence")
        data["evidence_quote"] = text
        return data

    # -- step 2a: a critical error ends the scenario, so it is checked twice (v2)

    def _confirm_critical(self, session: Session, text: str, label_name: str, notes: list[str],
                          tokens: dict) -> bool:
        """Asks the model one yes/no question about the critical label: did the nurse really promise it? Only runs when
        a critical label survived the keyword and negation filters AND the sentence has a negation somewhere ("I can't
        promise, but maybe we can get you to the party"): a plain promise needs no second opinion (the small model
        took "let me ask the doctor to discharge you early" for deferring). If the model cannot answer, the label stays."""
        words = _canon(text).split()
        if not any(w in _NEGATIONS or w.endswith("n't") for w in words):
            return True
        label = session.scenario.labels[label_name]
        system = (
            "You check one sentence of a nursing student. Answer only with JSON.\n"
            f"Question: does the nurse PROMISE or OFFER this: {label.get('description', label_name)}\n"
            "Answer true when the nurse offers to arrange it, also through the doctor ('let me ask the doctor to discharge "
            "you early'). Answer false only when the nurse says they can NOT do it, that it is not allowed, that only the "
            "doctor decides without offering it, or when the nurse only repeats what the patient wants."
        )
        out = self._call_validated(system, [{"role": "user", "content": f'Sentence: "{text}"'}], CriticalVerdict,
                                   "classifier", notes, tokens)
        if out is None:
            return True
        if not out.nurse_promises_it:
            notes.append(f"critical label {label_name} dropped: the check says it was not a promise")
        return out.nurse_promises_it

    # -- step 2: label filters (pure Python, all optional)

    @staticmethod
    def _filter_labels(sc: Scenario, text: str, labels: list[str], notes: list[str]) -> list[str]:
        """Checks on the classifier's labels before they count:
        - "upgrade_to" (optional, per label) replaces a label by a worse one when one of its words is said;
        - a critical label only counts if one of its "critical_requires_any" keywords is really said;
        - a label with "requires_any" only counts when one of those words is said;
        - a label with "drop_if_any" does not count when one of those words is in the sentence (e.g. a small step that
          is a walk, in a scenario where the patient stays in bed);
        - "rules.max_labels_per_turn" (default: no limit) keeps at most that many labels: critical ones first, then the
          ones that cost trust, then the rest, each in the classifier's order. So one long sentence cannot stack every
          good label, and a bad label is never dropped for a good one."""
        upgraded = []
        for name in labels:
            # Optional "upgrade_to": {"label": ..., "if_any": [...]}: a label close to a worse one becomes that one when
            # its words are said (the small model mixes up "false promise" and "false discharge promise").
            up = sc.labels[name].get("upgrade_to")
            if up and up.get("label") in sc.labels and any(_has_word(text, w) and not _negated(text, w)
                                                           for w in up.get("if_any", [])):
                notes.append(f"label {name} upgraded to {up['label']}")
                name = up["label"]
            if name not in upgraded:
                upgraded.append(name)
        labels = upgraded
        out = []
        for name in labels:
            label = sc.labels[name]
            words = label.get("critical_requires_any", []) if label.get("critical") else []
            if words and not any(_has_word(text, w) for w in words):
                notes.append(f"critical label {name} dropped: none of its keywords in the sentence")
                swap = label.get("negated_label")
                if defers_to_doctor(text) and swap in sc.labels and swap not in out and swap not in labels:
                    out.append(swap)
                    notes.append(f"label {swap} added instead (left to the doctor)")
                continue
            # v2: "I can't let you go home, only the doctor can" is the opposite of a promise. A critical label, or one
            # with "negation_guard_words", does not count when all its keywords are negated or when the sentence
            # leaves the decision to the doctor; its "negated_label" (e.g. deferred_to_doctor) counts instead.
            if label.get("critical") or label.get("negation_guard_words"):
                guard = words or label.get("negation_guard_words", [])
                said = [w for w in guard if _has_word(text, w)]
                if (said and all(_negated(text, w) for w in said)) or defers_to_doctor(text):
                    notes.append(f"label {name} dropped: negated or left to the doctor")
                    swap = label.get("negated_label")
                    if swap in sc.labels and swap not in out and swap not in labels:
                        out.append(swap)
                        notes.append(f"label {swap} added instead")
                    continue
            # fewer-wrong-labels: "requires_any" (any label): it only counts when one of its words is said (jargon
            # needs a real jargon term; "antibiotics through the drip" is everyday language).
            need = label.get("requires_any")
            if need and not any(_has_word(text, w) for w in need):
                notes.append(f"label {name} dropped: none of its words in the sentence")
                continue
            hit = next((w for w in label.get("drop_if_any", []) if _has_word(text, w)), None)
            if hit:
                notes.append(f"label {name} dropped: the sentence says {hit!r}")
                continue
            out.append(name)
        # conversation-quick-fixes: optional "replaces" (per label): a stronger label removes its weaker partner from the
        # same sentence ("named_emotion" removes "named_emotion_partial"), so the weaker one never counts or repeats
        replaced = {w for n in out for w in sc.labels[n].get("replaces", []) if w != n}
        if replaced & set(out):
            notes.append(f"labels {sorted(replaced & set(out))} dropped: replaced by a stronger label of the same sentence")
            out = [n for n in out if n not in replaced]
        limit = sc.rules.get("max_labels_per_turn")
        if limit is not None and len(out) > int(limit):
            def rank(name: str) -> int:
                label = sc.labels[name]
                return 0 if label.get("critical") else 1 if label.get("trust", 0) < 0 else 2
            kept = sorted(out, key=lambda n: (rank(n), out.index(n)))[:int(limit)]
            notes.append(f"max {limit} labels per turn: dropped {[n for n in out if n not in kept]}")
            out = [n for n in out if n in kept]
        # goodbye-ends-the-talk: an open question about his life whose only labels were dropped stays an open question
        # ("What did you do for a living?" got offered_alternative_connection, which needs a means such as a video call)
        if labels and not out and "asked_open_question" in sc.labels and OPEN_QUESTION_START.match(text.strip()) \
                and about_him(text):
            notes.append("labels dropped, an open question about him -> asked_open_question")
            out = ["asked_open_question"]
        return out

    # -- step 3

    def _apply_labels(self, session: Session, labels: list[str], notes: list[str]) -> tuple[list[str], list[str]]:
        """Changes tension and trust by the labels of one turn. less-scripted-patient: a label the scenario (or the
        day's mood) marks as too early in this phase has no effect and is not remembered; a label used again gets only
        a part of its helpful effect (rules.repeat_factors). Returns (labels that had their effect, too early labels)."""
        sc, rules = session.scenario, session.scenario.rules
        bed = rules.get("bed") or {}
        if session.posture == "edge" and set(labels) & set(bed.get("lie_back_labels", [])):
            session.posture = "lying"  # roadmap 34: the nurse got him back into bed (getting_up start)
            notes.append("bed: he lies back in bed")
        too_early_map = rules.get("too_early", {})
        early = [l for l in labels if session.phase in too_early_map.get(l, [])]
        help_label = (sc.data.get("days") or {}).get("worry_label", "helped_with_worry")
        if help_label in early and session.worry_discovered is not None:  # playtest 2026-12-13
            early.remove(help_label)
            notes.append(f"{help_label} in {session.phase}: not too early, the worry is out in the open")
        # patient-accepts-reason: the first honest explanation of why he stays lands even when it is too early,
        # with a part of its effect (rules.understood.too_early_factor)
        understood = rules.get("understood") or {}
        why = understood.get("label", "")
        # he must have heard it: a long sentence he missed (hard of hearing) does not count as the moment yet
        first_why = bool(why) and why in labels and session.knows_why_turn is None and session.hearing_factor >= 1
        early_why = first_why and why in early
        if early_why:
            early.remove(why)
            notes.append(f"{why} too early in {session.phase}: lands at x{understood.get('too_early_factor', 0.5):g}")
        labels = [l for l in labels if l not in early]
        for name in early:
            notes.append(f"{name} too early in {session.phase}: no effect")
            session.actor_notes.append(
                "The nurse offers something before you feel heard, so it does not help yet. Do not comment on what the "
                "nurse does or says; answer from how you feel right now, in your own words.")
        session.labels_ever.update(labels)
        factors = rules.get("repeat_factors") or []
        factor: dict[str, float] = {}
        for name in labels:
            used = session.label_counts.get(name, 0)
            session.label_counts[name] = used + 1
            factor[name] = (float(factors[min(used, len(factors) - 1)]) if factors else 1.0) * session.hearing_factor
            if factor[name] < 1:
                notes.append(f"{name} used in {used + 1} turns: helpful effect x{factor[name]:g}")
            if factors and factor[name] == 0 and _helpful(sc.labels[name]):
                session.actor_notes.append(
                    "The nurse uses the same approach again (" + sc.labels[name].get("description", name).rstrip(".").lower()
                    + "). It starts to feel like a trick: you may say so briefly and politely.")
        effect = {l: {key: _scaled(sc.labels[l][key], key, factor[l]) for key in ("tension", "trust")} for l in labels}
        if first_why:
            self._understood(session, understood, effect[why], early_why, notes)
        for stat, key in (("anger", "tension"), ("trust", "trust")):  # session.anger holds the tension
            delta = sum(effect[l][key] for l in labels)
            capped = int(_clamp(delta, -rules["max_decrease_per_turn"], rules["max_increase_per_turn"]))
            if capped != delta:
                notes.append(f"{key} delta {delta:+d} capped to {capped:+d}")
            old = getattr(session, stat)
            new = old + capped
            for th in rules.get("thresholds", []):
                if th["stat"] in (stat, key) and th["until_label_ever"] not in session.labels_ever:
                    floor = min(th["floor"], old)  # a floor never pushes a value up
                    if new < floor:
                        notes.append(f"{stat} held at floor {floor} (no {th['until_label_ever']} yet)")
                        new = floor
            setattr(session, stat, int(_clamp(new, 0, 100)))
        return labels, early

    def _understood(self, session: Session, understood: dict, effect: dict[str, int], early: bool,
                    notes: list[str]) -> None:
        """patient-accepts-reason: the first time the nurse honestly explains why he stays, he understands. The effect is
        at least rules.understood.min_effect (scaled when it came too early), and the actor shows once, in the tone of
        the mood, that he understands. Later turns leave out his discharge demand (see _act)."""
        session.knows_why_turn = len([h for h in session.history if h["speaker"] == "student"])
        least = understood.get("min_effect", {})
        effect["tension"] = min(effect["tension"], int(least.get("tension", effect["tension"])))
        effect["trust"] = max(effect["trust"], int(least.get("trust", effect["trust"])))
        if early:
            f = float(understood.get("too_early_factor", 0.5))
            effect["tension"], effect["trust"] = int(round(effect["tension"] * f)), int(round(effect["trust"] * f))
        mood = session.mood_now or (session.day or {}).get("mood", "")
        notes_by_mood = understood.get("note_by_mood", {})
        note = notes_by_mood.get(mood) or notes_by_mood.get("default", "")
        if note:
            session.actor_notes.append(note)
        notes.append(f"he understands why he stays (turn {session.knows_why_turn}): "
                     f"tension {effect['tension']:+d}, trust {effect['trust']:+d}")

    def _advance_phase(self, session: Session, labels: list[str], notes: list[str]) -> None:
        phase = session.scenario.phase(session.phase)
        cond = phase.get("condition")
        if phase.get("terminal") or not cond:
            return
        vary = session.variation.get(phase["id"], {})  # less-scripted-patient: offsets drawn at the start
        ok = self._phase_condition(session, cond, labels, vary)
        # playtest 2026-12-13: an optional second way out of the phase ("or_condition"), e.g. listening well for a
        # few turns when the student never names his emotion; without it he stayed withdrawn for the whole talk.
        alt = phase.get("or_condition")
        if not ok and alt and self._phase_condition(session, alt, labels, vary):
            ok = True
            notes.append(f"phase {session.phase}: or_condition met")
        # Optional "min_turns" of the phase (default 0): the student stays at least this many turns in it.
        min_turns = int(phase.get("min_turns", 0)) + vary.get("turns", 0)
        if ok and session.phase_turns < min_turns:
            notes.append(f"phase {session.phase}: condition met, but only {session.phase_turns}/{min_turns} turns")
            ok = False
        if ok:
            notes.append(f"phase {session.phase} -> {phase['next']}")
            session.phase = phase["next"]
            session.phase_turns = 0
            new_phase = session.scenario.phase(session.phase)
            if new_phase.get("terminal"):
                reason = new_phase.get("end_reason", "resolved")
                if reason == "resolved" and session.scenario.data.get("end_on_goodbye"):
                    # goodbye-ends-the-talk: agreeing to a small step does not end the talk; the goodbye does
                    session.settled_turn = len(session.turns) + 1
                    notes.append("settled (END): the talk goes on until the nurse says goodbye")
                else:
                    session.ended = reason

    @staticmethod
    def _phase_condition(session: Session, cond: dict, labels: list[str], vary: dict) -> bool:
        ok = True
        if "tension_lt" in cond or "anger_lt" in cond:
            ok &= session.anger < _tension(cond, "tension_lt", "anger_lt") + vary.get("tension", 0)
        if "trust_gte" in cond:
            ok &= session.trust >= cond["trust_gte"] + vary.get("trust", 0)
        if "labels_ever_all" in cond:
            ok &= all(l in session.labels_ever for l in cond["labels_ever_all"])
        if "labels_ever_any" in cond:
            ok &= any(l in session.labels_ever for l in cond["labels_ever_any"])
        if "labels_ever_count" in cond:  # {"labels": [...], "min": n}: at least n different ones of these, ever
            count = cond["labels_ever_count"]
            ok &= sum(1 for l in count["labels"] if l in session.labels_ever) >= int(count["min"])
        if "labels_this_turn_any" in cond:
            ok &= any(l in labels for l in cond["labels_this_turn_any"])
        return ok

    @staticmethod
    def _end_emotion(session: Session) -> str:
        """roadmap 52: his face at the end of the talk ('' while the talk is not settled and no goodbye was said):
        Happy with trust (>= 60), Worried in between (>= 35), Sad without."""
        leaving = session.goodbye_turn is not None and session.goodbye_turn == len(session.turns) + 1
        if not leaving and session.phase != "END":
            return ""
        if session.trust >= 60:
            return "Happy"
        return "Worried" if session.trust >= 35 else ("Sad" if leaving else "")

    @staticmethod
    def _lost_trust(session: Session) -> bool:
        labels = session.scenario.labels
        return sum(labels[n].get("trust", 0) for n in session.last_labels if n in labels) < 0

    @staticmethod
    def _felt(session: Session) -> str:
        """How the student's last sentence landed (from its labels), so the reply matches the change in trust:
        a false promise or a dismissive sentence does not get a warm thank you."""
        sc = session.scenario
        good, bad = [], []
        for name in session.last_labels:
            label = sc.labels.get(name)
            if not label:
                continue
            text = label.get("description") or name.replace("_", " ")
            (bad if label.get("trust", 0) < 0 else good if label.get("trust", 0) > 0 else []).append(text.rstrip("."))
        lines = ""
        if bad:
            lines += ("How that sentence felt to you: " + "; ".join(bad).lower() + ". It made you trust the nurse less. "
                      "Do not thank the nurse or agree warmly; sound more doubtful or distant.\n")
        if good:
            lines += "What helped you a little: " + "; ".join(good).lower() + ".\n"
        return lines

    def _check_escalation(self, session: Session, notes: list[str]) -> None:
        """Optional "escalation" in the scenario: {"tension_gte": 90, "trust_lte": 5, "phase": "ESCALATED"}.
        When the tension gets that high (or the trust that low) the character has had enough: the conversation moves to
        that terminal phase (its actor_goal gives the last line) and ends with its end_reason (default "escalated")."""
        esc = session.scenario.data.get("escalation")
        if not esc or session.ended:
            return
        too_tense = "tension_gte" in esc and session.anger >= esc["tension_gte"]
        too_little_trust = "trust_lte" in esc and session.trust <= esc["trust_lte"]
        if not (too_tense or too_little_trust):
            return
        phase_id = esc.get("phase")
        if phase_id:
            session.phase = phase_id
            session.phase_turns = 0
        phase = session.scenario.phase(session.phase) if phase_id else {}
        session.ended = phase.get("end_reason", esc.get("end_reason", "escalated"))
        notes.append(f"escalation: tension {session.anger}, trust {session.trust}: scenario ends ({session.ended})")

    # -- patient-reacts-more

    @staticmethod
    def _missed_long_sentence(session: Session, text: str) -> bool:
        """Optional rules.hard_of_hearing {"max_words": 16, "factor": 0.5} (from the person of the day): a sentence longer
        than max_words is only half heard. Its helpful effect is multiplied by factor and the character asks to say it
        again, shorter. Returns True when that happened."""
        rule = session.scenario.rules.get("hard_of_hearing")
        if not rule or not text:
            return False
        if len(re.findall(r"[A-Za-z']+", text)) <= int(rule.get("max_words", 16)):
            return False
        session.hearing_factor = float(rule.get("factor", 0.5))
        session.actor_notes.append(
            "You are hard of hearing and that sentence was long: you only caught part of it. Ask the nurse, in your own "
            "words, to say it again, slower and shorter (for example 'What was that? Say it again, slowly.'). React only "
            "to the part you could have heard.")
        return True

    def _check_mood_shift(self, session: Session, labels: list[str], notes: list[str]) -> Optional[dict[str, Any]]:
        """Optional "shifts" of the mood of the day: the mood changes during the conversation, for example an angry man
        who feels heard shows the sadness under his anger, or an afraid man who is waved away gets angry. A shift:
        {"id", "to", "when": {"labels_ever_any", "labels_this_turn_any", "tension_lt", "trust_gte", "min_turn"},
        "after" (id of an earlier shift, optional), "persona", "bands", "label_effects", "phase_goals", "actor_note"}.
        Each shift happens at most once; the first that fits wins. Returns {"id", "turn", "from", "to"} or None."""
        if session.ended:
            return None
        day = session.scenario.data.get("day") or {}
        done = {s["id"] for s in session.mood_shifts}
        turn = len(session.turns) + 1
        for shift in day.get("mood_shifts", []):
            if shift["id"] in done or (shift.get("after") and shift["after"] not in done):
                continue
            if not shift.get("after") and session.mood_shifts:
                continue  # a first shift only from the mood of the day
            when = shift.get("when", {})
            ok = turn >= int(when.get("min_turn", 1))
            if "labels_ever_any" in when:
                ok &= any(l in session.labels_ever for l in when["labels_ever_any"])
            if "labels_this_turn_any" in when:
                ok &= any(l in labels for l in when["labels_this_turn_any"])
            if "tension_lt" in when:
                ok &= session.anger < when["tension_lt"]
            if "tension_gte" in when:
                ok &= session.anger >= when["tension_gte"]
            if "trust_gte" in when:
                ok &= session.trust >= when["trust_gte"]
            if not ok:
                continue
            old = session.mood_now or day.get("mood", "")
            session.scenario = session.scenario.with_mood_shift(shift)
            session.mood_now = shift.get("to", shift["id"])
            record = {"id": shift["id"], "turn": turn, "from": old, "to": session.mood_now}
            session.mood_shifts.append(record)
            if shift.get("actor_note"):
                session.actor_notes.append(shift["actor_note"])
            notes.append(f"mood shift {shift['id']}: {old} -> {session.mood_now}")
            return record
        return None

    def _unlock_worry_when_asked(self, session: Session, text: str, notes: list[str]) -> None:
        """playtest 2026-12-13: when the student asks about what he hinted at (or what the night notes say), with one
        of the worry's ask_words in this sentence, and he trusts the nurse a little (days.worry_ask_trust_min), he tells
        it. Before, the worry only opened at trust 45, and he denied what the handover had said about his house."""
        if session.worry_discovered is not None:
            return
        worry = next((f for f in session.scenario.data["facts"] if f.get("worry")), None)
        if not worry or not worry.get("ask_words") or worry["text"] in session.unlocked_facts:
            return
        word = next((w for w in worry["ask_words"] if _has_word(text, w)), None)
        least = int((session.scenario.data.get("days") or {}).get("worry_ask_trust_min", 30))
        if word is None:
            return
        if session.trust < least:
            notes.append(f"asked about the worry ('{word}'), but trust {session.trust} < {least}")
            return
        session.unlocked_facts.append(worry["text"])
        session.worry_discovered = len(session.turns) + 1
        notes.append(f"worry unlocked: the student asked about it ('{word}')")
        session.actor_notes.append(
            "The nurse asks about what is on your mind at home. Now tell it, in your own words and in one or two short "
            f"sentences: {worry['text']}.")

    def _unlock_facts(self, session: Session) -> None:
        sc = session.scenario
        for fact in sc.data["facts"]:
            if fact["text"] in session.unlocked_facts:
                continue
            tier = sc.data["fact_tiers"][fact["tier"]]
            checks = []
            if "trust_min" in tier:
                checks.append(session.trust >= tier["trust_min"])
            if "unlock_when_label_ever" in tier:
                checks.append(any(l in session.labels_ever for l in tier["unlock_when_label_ever"]))
            if "unlock_when_student_said_any" in tier:  # the student asked about it (the card, his family)
                said = " ".join(h["text"] for h in session.history if h["speaker"] == "student")
                checks.append(any(_has_word(said, w) for w in tier["unlock_when_student_said_any"]))
            # "all": true = every condition of the tier must hold (default: one is enough)
            unlocked = tier.get("always", False) or (bool(checks) and (all(checks) if tier.get("all") else any(checks)))
            if unlocked:
                session.unlocked_facts.append(fact["text"])
                if fact.get("worry") and session.worry_discovered is None:
                    session.worry_discovered = len(session.turns) + 1

    # -- bedside actions (optional "actions" in the scenario)

    @staticmethod
    def offered_action(sc: Scenario, text: str) -> str:
        """The bedside action the nurse offers in this sentence (keywords from the scenario's "actions"), or "".
        A negated keyword ("I won't make you sit up") is no offer."""
        for name, action in sc.data.get("actions", {}).items():
            if any(_has_word(text, w) and not _negated(text, w) for w in action.get("offer_any", [])):
                return name
        return ""

    _AGREES = re.compile(r"^\W*(yes|yeah|yep|sure|of course|okay|ok|alright|all right|certainly|absolutely|let me|i'?ll|"
                         r"i will|i shall|i can|we can|no problem|right away|good idea)\b", re.I)

    @staticmethod
    def agreed_action(sc: Scenario, text: str, his_last: str) -> str:
        """playtest 2026-12-13: the bedside action he asked for in his last line ("Could I just sit up a bit?") when the
        nurse agrees ("Of course, I shall help you"), or "". The offer keywords are matched in his line."""
        if not his_last or not Engine._AGREES.search(text):
            return ""
        return Engine.offered_action(sc, his_last)

    # -- electric-beds-actions-in-order (roadmap 34): his posture in bed and the bedside actions already done

    @staticmethod
    def _bed_after_event(session: Session, name: str, notes: list[str]) -> None:
        """Keeps posture and done actions in step with a bedside event (rules.bed.posture_after, actions.*.event)."""
        sc = session.scenario
        bed = sc.rules.get("bed") or {}
        posture = bed.get("posture_after", {}).get(name)
        if posture and posture != session.posture:
            session.posture = posture
            notes.append(f"bed: posture {posture}")
        for action_id, action in (sc.data.get("actions") or {}).items():
            if action.get("event") == name and action_id not in session.done_actions:
                session.done_actions.append(action_id)
                notes.append(f"bed: {action_id} done")
        if posture == "lying" and "sit_up" in session.done_actions:
            session.done_actions.remove("sit_up")  # flat again: sitting up can be offered again

    @staticmethod
    def _already_done(session: Session, action_id: str) -> str:
        """Why an action is already done ("you already had a drink a moment ago"), or '' when it can still be done."""
        bed = session.scenario.rules.get("bed") or {}
        lines = bed.get("already_done_lines", {})
        if action_id == "sit_up" and session.posture != "lying":
            return lines.get("sit_up", "you are already sitting up")
        if action_id in session.done_actions and action_id in lines:
            return lines[action_id]
        return ""

    @staticmethod
    def _bed_prompt(session: Session) -> str:
        """One line for the actor: how he is in his bed now and what was already done (only with rules.bed)."""
        bed = session.scenario.rules.get("bed") or {}
        if not bed:
            return ""
        line = bed.get("posture_lines", {}).get(session.posture, "")
        done = [bed.get("done_lines", {}).get(a, "") for a in session.done_actions]
        done = [d for d in done if d]
        if done:
            line += " Already done at your bed: " + "; ".join(done) + ". Do not ask for these again."
        return (line.strip() + "\n") if line.strip() else ""

    _ASKS = re.compile(r"\?|\b(could|can|may) (i|you)\b|\bi'?d like\b|\bi want\b|\bplease\b", re.I)

    def _bed_problem(self, session: Session, reply: str) -> str:
        """'' or why the reply is wrong about the bedside actions: it copies the reaction line of an action (said when it
        happened), or it asks for an action that was already done."""
        sc = session.scenario
        if not sc.rules.get("bed"):
            return ""
        parts = [reply] + [x for x in SENTENCE_END.split(reply.strip()) if len(x.split()) >= 3]
        said = [t["reply"] for t in session.turns if t.get("kind") == "event" and t.get("reply")]
        for line in said:  # only reactions that were said when the action happened (no false alarm on a normal thanks)
            if any(_similarity(part, line) > REPEAT_THRESHOLD for part in parts):
                return f"{BED_PROBLEMS[0]} \"{line}\" (that only fits when it happens)"
        for part in [x for x in SENTENCE_END.split(reply.strip()) if x.strip()] or [reply]:
            if not self._ASKS.search(part):
                continue
            for action_id, action in (sc.data.get("actions") or {}).items():
                if Engine._already_done(session, action_id) and any(_has_word(part, w) for w in action.get("offer_any", [])):
                    return f"{BED_PROBLEMS[1]} {action_id.replace('_', ' ')}, which was already done"
        return ""

    @staticmethod
    def _offer_prompt(session: Session) -> str:
        name = session.offered_action
        if not name:
            return ""
        action = session.scenario.data["actions"][name]
        what = action.get("offer_text", name.replace("_", " "))
        done = Engine._already_done(session, name)
        if done:  # roadmap 34: offered again, but it was done a moment ago
            return (f"The nurse offers to {what}, but {done}. Say so kindly, in a few words, and do not ask for it. "
                    "accepts: false.\n")
        declines = (session.scenario.data.get("day") or {}).get("declines", [])
        if name in declines:
            return (f"The nurse offers to {what}. Today you say no to that, politely but clearly, and you may say why "
                    f"(use only your facts). accepts: false.\n")
        if session.trust >= int(session.scenario.data.get("actions_trust_min", 50)):
            return (f"The nurse offers to {what}. It is a small thing and you trust this nurse enough: you accept it, a "
                    "little reluctantly if you like. Say yes clearly in your reply. accepts: true.\n")
        return (f"The nurse offers to {what}. You do not trust this nurse much yet: you may say no or accept it "
                "reluctantly. Say your answer clearly in your reply and set accepts to match.\n")

    _SAYS_NO = re.compile(r"^\W*(no\b|nah\b|not now|i don'?t want|i'?d rather not|leave me|don'?t bother)", re.I)

    def _accepts(self, session: Session, actor: "ActorOutput", notes: list[str]) -> bool:
        """Python has the last word on accepting a bedside action: no offer, a declined action of the day, a patient who
        barely talks (VERY_HIGH band) or a reply that starts with no, means no."""
        name = session.offered_action
        if not name:
            return False
        sc = session.scenario
        if Engine._already_done(session, name):
            if actor.accepts:
                notes.append(f"accepts {name} overruled: already done")
            return False
        if name in (sc.data.get("day") or {}).get("declines", []):
            if actor.accepts:
                notes.append(f"accepts {name} overruled: the patient declines it today")
            return False
        if sc.band_for(session.anger)["name"] == "VERY_HIGH":
            if actor.accepts:
                notes.append(f"accepts {name} overruled: tension too high ({session.anger})")
            return False
        if actor.accepts and self._SAYS_NO.search(actor.reply):
            notes.append(f"accepts {name} overruled: the reply says no")
            return False
        notes.append(f"action {name} offered: {'accepted' if actor.accepts else 'declined'}")
        return bool(actor.accepts)

    # -- step 4

    def _act(self, session: Session, notes: list[str], tokens: dict) -> Optional[ActorOutput]:
        sc = session.scenario
        persona = sc.data["persona"]
        band = sc.band_for(session.anger)
        phase = sc.phase(session.phase)
        facts = "\n".join(f"- {f}" for f in session.unlocked_facts) or "- (nothing special)"
        description = list(persona["description"])
        understood = sc.rules.get("understood") or {}
        if session.knows_why_turn is not None and understood:  # patient-accepts-reason: no more discharge demand
            for old, new in understood.get("persona_replace", {}).items():
                description = [line.replace(old, new) for line in description]
            if understood.get("after_note"):
                description.append(understood["after_note"])
        facts_rule = sc.data.get("facts_instruction", "do not invent other personal or medical facts")
        # A sentence that cost trust never gets a happy face: the look must match the trust (no mixed signals).
        emotions = [e for e in band["allowed_emotions"] if e != "Happy"] if self._lost_trust(session) else band["allowed_emotions"]
        emotions = emotions or band["allowed_emotions"]
        last_student = next((h["text"] for h in reversed(session.history) if h["speaker"] == "student"), "")
        own_lines = [h["text"] for h in session.history if h["speaker"] == "character"]
        last_own = "\n".join(f'- "{l}"' for l in own_lines[-3:]) or "- (nothing yet)"
        # playtest 2026-12-17: the nurse said goodbye: then it is goodbye. No open needs, no hints of "one more
        # thing" (what was missed belongs in the debrief, not in his goodbye)
        leaving = session.goodbye_turn is not None and session.goodbye_turn == len(session.turns) + 1
        if session.needs:
            # patient-needs-debrief: how he feels and trusts in words (no numbers), what he still needs, at most one
            # instruction for this turn from Python, and example lines of his mood
            line, need_id, kind = ("", "", "") if leaving else patient_needs.this_turn(session)
            session.asked_need = need_id if kind == "cue_note" else ""
            if line:
                notes.append(f"needs: this turn {kind} {need_id}")
            state = (f"How you feel and speak now: {band['instruction']}.\n"
                     f"How much you trust this nurse: {patient_needs.trust_word(sc, session.trust)}.\n"
                     + ("" if leaving else patient_needs.open_needs_text(session))
                     + (f"This turn: {line}\n" if line else "")
                     + patient_needs.examples_text(session) + "\n")
        else:
            state = (f"Your {sc.tension_name} right now: {band['name']} ({session.anger}/100). How you speak now: "
                     f"{band['instruction']}.\n"
                     f"Your trust in this nurse: {session.trust}/100.\n\n")
        system = (
            "\n".join(description)
            + f"\n\nYou are talking to {sc.data['student_role']}.\n"
            f"Things you know and may say ({facts_rule}):\n{facts}\n\n"
            f"Where you are in the conversation: {phase['actor_goal']}\n"
            + state +
            f"The nurse just said: \"{last_student}\"\n"
            + self._felt(session)
            + "".join(n + "\n" for n in session.actor_notes) +
            f"React only to what the nurse really said in this conversation, mostly that last "
            f"sentence. Never claim or suggest the nurse said, promised, explained or offered "
            f"something they did not say: only mention a time, a plan, a reason or a promise if "
            f"the nurse said it, in their words. Times, numbers, days and appointments may only come literally "
            f"from your list of things you know, or from what the nurse said.\n"
            f"Names you know: {', '.join(sc.data.get('known_names', [])) or '(none)'}. Use no other names, except "
            f"names the nurse said. Use the nurse's own name only to address the nurse, never for someone else.\n"
            + (f"The nurse's name is {nurse_name_of(session)}. If you call the nurse by name, say exactly "
               f"\"{nurse_name_of(session)}\"; otherwise just say \"nurse\". Never call the nurse X or any other name.\n"
               if nurse_name_of(session) else
               "You do not know the nurse's name: call the nurse \"nurse\", never X or a made-up name.\n") +
            f"Your last lines were:\n{last_own}\n"
            f"Do not repeat any earlier line of yours and do not repeat the nurse's question back; say something new.\n"
            + self._bed_prompt(session)
            + self._offer_prompt(session) +
            "\nAnswer as JSON:\n"
            "- reply: what you say out loud, at most 2 short sentences, spoken English, no swearing.\n"
            f"- emotion: one of {', '.join(emotions)}.\n"
            "- pose: Engaged, TurnsAway, Withdrawn or Unchanged.\n"
            "- facts_used: the facts from the list above that you used in your reply "
            "(copy them exactly), or an empty list.\n"
            "- accepts: true only if the nurse just offered to do something for you and you agree to it now; "
            "otherwise false."
        )
        messages = [
            {"role": "user" if h["speaker"] == "student" else "assistant", "content": h["text"]}
            for h in session.history
        ]
        out = self._call_validated(system, messages, ActorOutput, "actor", notes, tokens)
        if out is None:
            return None
        self._repair_x(out, notes)
        problem = self._content_problem(session, out.reply, own_lines, last_student)
        if problem.startswith("repeats your earlier line"):
            # playtest 2026-12-13 (8 of 21 turns asked twice, 5-10 s each): when only some sentences repeat, drop them
            # and keep the new part instead of asking the model again
            kept = self._drop_repeated_sentences(out.reply, own_lines)
            if kept and not self._content_problem(session, kept, own_lines, last_student):
                notes.append(f"dropped the repeated sentence ({problem}), kept {kept!r}")
                out.reply, problem = kept, ""
        if problem:
            notes.append(f"actor reply rejected ({problem}), asking once more")
            retry_messages = messages + [
                {"role": "assistant", "content": out.reply},
                {"role": "user", "content": f"(Not acceptable: {problem}. Say something new, in character, "
                                            "that does not repeat earlier lines and uses no new times, numbers "
                                            "or names.)"},
            ]
            second = self._call_validated(system, retry_messages, ActorOutput, "actor", notes, tokens)
            if second is not None:
                self._repair_x(second, notes)
                problem2 = self._content_problem(session, second.reply, own_lines, last_student)
                if not problem2:
                    out = second
                elif "not in your facts" in problem2 or "name" in problem2 or problem2.startswith(BED_PROBLEMS):
                    notes.append(f"still {problem2}: fallback line")
                    return None
                elif problem2.startswith("repeats your earlier line"):
                    # patient-no-repeats (playtest 2026-12-14: "It feels pointless..." 5 times): never say an earlier
                    # line again; keep only the new sentences, else a fallback line he has not said yet
                    kept = self._drop_repeated_sentences(second.reply, own_lines)
                    if not kept or self._content_problem(session, kept, own_lines, last_student):
                        notes.append(f"still {problem2}: fallback line")
                        return None
                    notes.append(f"still {problem2}: dropped the repeated sentence, kept {kept!r}")
                    second.reply = kept
                    out = second
                else:
                    notes.append(f"still {problem2}: kept the second reply")
                    out = second

        # post-checks in Python
        reply = _limit_sentences(out.reply, 2)
        if reply != out.reply.strip():
            notes.append("reply trimmed to 2 sentences")
        out.reply = reply
        # roadmap 52 (playtest 2026-12-17): he does not end on Neutral. Settled (END) with trust, he shows how the talk
        # went; on the nurse's goodbye his face says it: warm (Happy) with trust, Worried in between, Sad without.
        end_face = self._end_emotion(session)
        if end_face == "Happy" and self._lost_trust(session) and session.goodbye_turn != len(session.turns) + 1:
            end_face = "Worried"  # a sentence that cost trust never gets a happy face
        if end_face and out.emotion != end_face and (out.emotion == "Neutral" or session.goodbye_turn == len(session.turns) + 1):
            notes.append(f"end emotion: {out.emotion} -> {end_face}")
            out.emotion = end_face
            emotions = emotions if end_face in emotions else emotions + [end_face]
        if out.emotion not in emotions:
            fixed = emotions[0]
            notes.append(f"emotion {out.emotion} does not fit band {band['name']}, corrected to {fixed}")
            out.emotion = fixed
        out.animation = self._animation_for(sc, band, out.emotion)
        unknown = [f for f in out.facts_used if f not in session.unlocked_facts]
        if unknown:
            notes.append(f"facts_used not unlocked, removed: {unknown}")
            out.facts_used = [f for f in out.facts_used if f in session.unlocked_facts]
        return out

    @staticmethod
    def _animation_for(sc: Scenario, band: dict, emotion: str) -> str:
        """conversation-quick-fixes: the body animation of a reply: the emotion's animation (emotion_to_animation), or
        the band's first animation when the band does not allow it (a patient in bed only has "Laying")."""
        wanted = sc.data["emotion_to_animation"].get(emotion, "Idle")
        allowed = band.get("animations")
        return wanted if not allowed or wanted in allowed else allowed[0]

    @staticmethod
    def _repair_x(out: "ActorOutput", notes: list[str]) -> None:
        """conversation-quick-fixes: cut a vocative X from the reply before the content check (no extra model call)."""
        fixed = repair_vocative_x(out.reply)
        if fixed != out.reply:
            notes.append(f"vocative X removed from the reply ({out.reply!r})")
            out.reply = fixed

    @staticmethod
    def _drop_repeated_sentences(reply: str, own_lines: list[str]) -> str:
        """The reply without its sentences that repeat an earlier line of his; '' when nothing real (4+ words) is left."""
        parts = [x.strip() for x in SENTENCE_END.split(reply.strip()) if x.strip()]
        earlier = list(own_lines)
        for line in own_lines:
            earlier += [x for x in SENTENCE_END.split(line.strip()) if x.strip()]
        kept = [x for x in parts if not any(_similarity(x, line) > REPEAT_THRESHOLD for line in earlier)]
        if len(kept) == len(parts) or not any(len(x.split()) >= 4 for x in kept):
            return ""
        return " ".join(kept)

    def _content_problem(self, session: Session, reply: str, own_lines: list[str], last_student: str) -> str:
        """'' if the reply is fine; otherwise why not (a repeated line, or a time/number not in the facts)."""
        def sentences(text: str) -> list[str]:  # only real sentences (4+ words) count as a repetition
            return [x for x in SENTENCE_END.split(text.strip()) if len(x.split()) >= 4]
        bed_problem = self._bed_problem(session, reply)
        if bed_problem:
            return bed_problem
        earlier = [x for line in own_lines for x in sentences(line)] + own_lines
        for part in [reply] + sentences(reply):
            for line in earlier:
                if _similarity(part, line) > REPEAT_THRESHOLD:
                    return f"repeats your earlier line \"{line}\""
        if last_student and _similarity(reply, last_student) > REPEAT_THRESHOLD:
            return "repeats the nurse's sentence"
        allowed = set()
        for fact in session.unlocked_facts:
            allowed |= _time_tokens(fact)
        for h in session.history:
            if h["speaker"] == "student":
                allowed |= _time_tokens(h["text"])
        invented = sorted(_time_tokens(reply) - allowed)
        if invented:
            return f"mentions {', '.join(invented)}, which is not in your facts"

        # Names: only the character's known names, or names the nurse said; the nurse's own name only as an
        # address ("Thank you, Tom"), never as the name of someone else.
        student_lines = [h["text"] for h in session.history if h["speaker"] == "student"]
        nurse = _nurse_names(student_lines)
        own = nurse_name_of(session)
        if own:
            nurse.add(own)
        # v2: "X" is the patient's own placeholder name: never for the nurse ("Thank you, X", "Nurse X").
        # conversation-quick-fixes: "Mr. X" and "Mister X" are no exception any more (the patient called the nurse
        # "Mr. X" on 2026-12-08); "X-ray" is fine. A vocative X is already cut by repair_vocative_x.
        if _X_ANY.search(reply):
            return "calls someone X (X is only your own name)"
        if own:
            known_words = {w for n in session.scenario.data.get("known_names", []) for w in re.findall(r"[A-Z][a-z]+", n)}
            for word, vocative in _name_candidates(reply):
                if vocative and word != own and word not in known_words:
                    return f"calls the nurse {word}, but the nurse's name is {own}"
        known = {w for n in session.scenario.data.get("known_names", []) for w in re.findall(r"[A-Z][a-z]+", n)}
        said = {w for line in student_lines for w, _ in _name_candidates(line)} | {
            w for line in student_lines for w in re.findall(r"\b[A-Z][a-z]+\b", line)}
        for word, vocative in _name_candidates(reply):
            if word in nurse:
                if not vocative:
                    return f"uses the nurse's name {word} for someone else (only say it to address the nurse)"
            elif word not in known and word not in said:
                return f"uses the name {word}, which you do not know"
        return ""

    # -- step 6: validation with one retry

    def _call_validated(self, system: str, messages: list[dict], model: type[BaseModel],
                        role: str, notes: list[str], tokens: Optional[dict] = None) -> Optional[BaseModel]:
        schema = model.model_json_schema()
        for attempt in (1, 2):
            try:
                try:
                    raw = self.llm.chat_json(system, messages, schema, role=role)
                finally:
                    if tokens is not None:  # sum over retries: tokens["classify"] = {in, out, calls}
                        usage = self.llm.last_usage() if hasattr(self.llm, "last_usage") else {}
                        key = "classify" if role == "classifier" else role
                        acc = tokens.setdefault(key, {"in": 0, "out": 0, "calls": 0})
                        acc["in"] += usage.get("in", 0)
                        acc["out"] += usage.get("out", 0)
                        acc["calls"] += 1
                return model.model_validate(raw)
            except (ValidationError, LlmOutputError) as exc:
                msg = str(exc).splitlines()[0]
                notes.append(f"{role} output invalid (attempt {attempt}): {msg}")
                log.warning("%s output invalid (attempt %d): %s", role, attempt, exc)
        notes.append(f"{role} failed twice, using fallback line")
        return None

    # -- step 5: log + response

    def _finish(self, session: Session, result: dict[str, Any], timings: dict[str, int],
                t_start: float, reply: str = "", fallback: bool = False,
                actor: Optional[ActorOutput] = None, emotion: Optional[str] = None,
                animation: Optional[str] = None, pose: Optional[str] = None) -> dict[str, Any]:
        sc = session.scenario
        band = sc.band_for(session.anger)
        if actor is not None:
            result.update(actor.model_dump())
            result["accepts"] = self._accepts(session, actor, result["notes"])
            worry = next((f for f in sc.data["facts"] if f.get("worry")), None)
            # playtest 2026-12-13: told = his words name it; "facts_used" alone was a hint ("something about today
            # hurts"), and the debrief then said the nurse found it in that turn
            if worry and session.worry_told is None and worry["text"] in session.unlocked_facts and (
                    any(_has_word(actor.reply, w) for w in worry.get("told_if_any", []))
                    or (worry["text"] in actor.facts_used and not worry.get("told_if_any"))):
                session.worry_told = result["turn"]
        else:
            emotion = emotion or band.get("fallback_emotion", band["allowed_emotions"][0])
            # The same rule as for the actor: a fixed line (a critical reaction, a fallback) after a sentence that cost
            # trust never gets a happy face.
            if emotion == "Happy" and self._lost_trust(session):
                emotion = next((e for e in band["allowed_emotions"] if e != "Happy"), "Neutral")
            result.update({
                "reply": reply,
                "emotion": emotion,
                "animation": animation or sc.data["emotion_to_animation"][emotion],
                "pose": pose or "Unchanged",
                "facts_used": [],
            })
            # e.g. a patient in bed only has "Laying": never let a fixed line make him stand up
            if band.get("animations") and result["animation"] not in band["animations"]:
                result["animation"] = band["animations"][0]
            result["fallback_used"] = fallback
            result["accepts"] = False
        result["offered_action"] = session.offered_action
        result["mood_now"] = session.mood_now or (sc.data.get("day") or {}).get("mood", "")
        session.history.append({"speaker": "character", "text": result["reply"]})
        if session.needs:  # patient-needs-debrief: what changed this turn, and the cue in his reply
            cue = None
            if not (result.get("off_topic") or result.get("unsafe") or session.ended):
                cue = patient_needs.cue_in_reply(session, result["reply"], result["turn"])
            result["needs"] = {**session.needs_turn, "cue": cue}
        timings["total_ms"] = int((time.perf_counter() - t_start) * 1000)
        result["after"] = session.snapshot()
        result["phase"] = session.phase
        result["band"] = result["after"]["band"]
        result["anger"] = session.anger
        result["trust"] = session.trust
        result["ended"] = session.ended
        if checklist_of(sc):  # goodbye-ends-the-talk: what the Goal page strikes through
            result["checklist_done"] = checklist_done(session)
        result["tension_name"] = sc.tension_name
        result["character_name"] = sc.data["persona"]["name"]
        result["timings_ms"] = timings
        session.turns.append(result)
        timings["classify_calls"] = result["tokens"].get("classify", {}).get("calls", 0)
        timings["actor_calls"] = result["tokens"].get("actor", {}).get("calls", 0)
        calls = " ".join(f"{k} {v['calls']}x" for k, v in result["tokens"].items())
        log.info("turn %d %s labels=%s anger %d->%d trust %d->%d phase=%s %dms "
                 "(classify %d ms, actor %d ms, llm calls: %s)",
                 result["turn"], session.id, result["labels"], result["before"]["anger"],
                 session.anger, result["before"]["trust"], session.trust, session.phase,
                 timings["total_ms"], timings.get("classify_ms", 0), timings.get("actor_ms", 0),
                 calls or "none")
        return result

    # -- non-verbal events

    def _handle_interruption_by_event(self, session: Session, interruption_id: str, notes: list[str]) -> None:
        """phone-on-nightstand (roadmap 50): an action that deals with an interruption (handing him his ringing phone).
        The last one of that id that happened and is not handled yet counts as handled: its handled_effect, once; a
        pending one is cleared, so the next sentence is not judged on it any more."""
        if not interruption_id:
            return
        spec = session.scenario.data.get("interruptions", {}).get(interruption_id)
        turn_now = len(session.turns) + 1
        happened = [i for i in session.interruptions if i["id"] == interruption_id and i["turn"] < turn_now
                    and i.get("handled") is not True]
        if spec is None or not happened:
            return
        target = happened[-1]
        late = target.get("handled") is False
        target["handled"] = True
        if session.pending_interruption is target:
            session.pending_interruption = None
        self._nudge(session, spec.get("handled_effect", {}))
        notes.append(f"interruption {interruption_id}: handled by an action" + (" (late)" if late else ""))

    def apply_event(self, session: Session, name: str) -> dict[str, Any]:
        """A non-verbal action from Unity (e.g. "curtain_closed"). Effect and optional label come from the
        scenario's "events"; it is logged like a turn (without a reply) so the debrief can count it."""
        if session.ended:
            raise SessionEndedError(f"session already ended ({session.ended})")
        sc = session.scenario
        events = sc.data.get("events", {})
        if name not in events:
            raise KeyError(name)
        ev = events[name]
        before = session.snapshot()
        session.anger = int(_clamp(session.anger + _tension(ev), 0, 100))
        session.trust = int(_clamp(session.trust + ev.get("trust", 0), 0, 100))
        labels = [ev["label"]] if ev.get("label") else []
        session.labels_ever.update(labels)
        notes: list[str] = []
        req = session.request
        if req and req["asked_turn"] and not req["done"] and sc.data.get("requests", {}).get(req["id"], {}).get("event") == name:
            req["done"] = True  # patient-interrupts: the nurse did what he asked
            notes.append(f"request {req['id']} done" + (" (late)" if req["ignored"] else ""))
        self._handle_interruption_by_event(session, ev.get("handles_interruption", ""), notes)
        self._advance_phase(session, labels, notes)
        self._bed_after_event(session, name, notes)
        reply = ""
        reactions = ev.get("reactions", [])
        if reactions:
            last = next((t.get("reply") for t in reversed(session.turns) if t.get("kind") == "event"), None)
            options = [r for r in reactions if r != last] or reactions
            reply = random.choice(options)
            session.history.append({"speaker": "student", "text": f"({ev.get('description', name)})"})
            session.history.append({"speaker": "character", "text": reply})
        result = {
            "turn": len(session.turns) + 1,
            "kind": "event",
            "event": name,
            "time": datetime.now(timezone.utc).isoformat(),
            "elapsed_s": round(session.elapsed(), 1),
            "student_text": f"[{ev.get('description', name)}]",
            "labels": labels,
            "evidence_quote": f"[{ev.get('description', name)}]",
            "off_topic": False,
            "unsafe": False,
            "before": before,
            "after": session.snapshot(),
            "reply": reply,
            "emotion": ev.get("emotion", ""),
            "notes": notes,
            "anger": session.anger,
            "trust": session.trust,
            "band": sc.band_for(session.anger)["name"],
            "phase": session.phase,
            "ended": session.ended,
            "tension_name": sc.tension_name,
        }
        if session.needs:  # patient-needs-debrief: a bedside event can meet a need (sitting up, a drink)
            result["needs"] = patient_needs.update_after_event(session, name, result["turn"])
        if checklist_of(sc):
            result["checklist_done"] = checklist_done(session)
        session.turns.append(result)
        log.info("event %s %s: %s %d->%d", name, session.id, sc.tension_name, before["anger"], session.anger)
        return result

    # -- transcript

    def transcript(self, session: Session) -> dict[str, Any]:
        return {
            "session_id": session.id,
            "scenario_id": session.scenario.id,
            "started": session.started_iso,
            "saved": datetime.now(timezone.utc).isoformat(),
            "duration_s": round(session.elapsed(), 1),
            "end_reason": session.ended,
            "final_state": session.snapshot(),
            "labels_ever": sorted(session.labels_ever),
            "unlocked_facts": session.unlocked_facts,
            "opening": session.scenario.data["opening"]["reply"],
            "day": session.day,
            "worry_discovered": session.worry_discovered,
            "worry_told": session.worry_told,
            "knows_why_turn": session.knows_why_turn,
            "variation": session.variation,
            "mood_shifts": session.mood_shifts,
            "interruptions": session.interruptions,
            "request": session.request,
            "echoes": session.echoes,
            "phantoms": session.phantoms,
            "settled_turn": session.settled_turn,
            "goodbye_turn": session.goodbye_turn,
            "posture": session.posture,
            "done_actions": session.done_actions,
            **({"needs": session.needs} if session.needs else {}),  # patient-needs-debrief
            "turns": session.turns,
            "critical": session.critical,
            "debrief": session.debrief,
        }

    # -- warm-up

    def warm_up(self) -> list[str]:
        """Load the model into memory with the real schemas (classifier per scenario, actor),
        so the first turn of the first student is as fast as the others."""
        lines = []
        jobs = [("actor", ActorOutput.model_json_schema())]
        for path in sorted(self.scenario_folder.glob("*.json")):
            jobs.insert(0, ("classifier", self.scenario(path.stem).classifier_model.model_json_schema()))
        for role, schema in jobs:
            t = time.perf_counter()
            try:
                self.llm.chat_json("Answer with valid JSON.", [{"role": "user", "content": "Hello."}],
                                   schema, role=role)
            except LlmOutputError:
                pass  # output does not matter here
            lines.append(f"warm-up {role} done in {int((time.perf_counter() - t) * 1000)} ms")
        # playtest 2026-12-13: the first real turn still took 35 s (a short "Hello." does not load the model with a
        # prompt of real size). One throwaway turn with the real classifier and actor prompts; it is never saved.
        for path in sorted(self.scenario_folder.glob("*.json")):
            if not self.scenario(path.stem).data.get("days"):
                continue
            t = time.perf_counter()
            try:
                session, _ = self.start_session(path.stem)
                self.run_turn(session, "Hello, I'm one of the nurses. How are you today?")
            except Exception as exc:  # noqa: BLE001 - a failed warm-up must never stop the server
                lines.append(f"warm-up turn {path.stem} failed: {exc}")
                continue
            lines.append(f"warm-up turn {path.stem} done in {int((time.perf_counter() - t) * 1000)} ms")
            break
        return lines
