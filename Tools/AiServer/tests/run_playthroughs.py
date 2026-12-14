"""Plays scripted conversations (playthroughs) with the real model and checks what a tester would check by hand.

    .venv\\Scripts\\python tests\\run_playthroughs.py                 all playthroughs in tests/playthroughs.json
    .venv\\Scripts\\python tests\\run_playthroughs.py --only round1   only playthroughs whose name contains "round1"
    .venv\\Scripts\\python tests\\run_playthroughs.py --repeat 3      every playthrough 3 times (the model is not fixed)
    .venv\\Scripts\\python tests\\run_playthroughs.py --report out.md also write a readable report (Markdown)
    .venv\\Scripts\\python tests\\run_playthroughs.py --offline       a fake model, only checks that the file is valid
    .venv\\Scripts\\python tests\\run_playthroughs.py --save          also save each session in sessions/ (tools/session_report.py)

Needs Ollama (the models of config.json). The playthroughs are data (tests/playthroughs.json), so a non-programmer can
add one: a forced day, the student's lines, optional events (bedside actions) and the expectations. Every expectation
is listed in EXPECTATIONS below. A playthrough passes when all its expectations hold; with --repeat it passes when it
holds in at least "min_pass" of the runs (default: all). Exit code 1 if any playthrough fails.

This covers the server side of the test checklist (rounds 1 to 4 of docs/checklist_roadmap5.md and later rounds): what
the patient says, when he tells his worry, whether he accepts a drink, how the conversation ends and the debrief. What
only a person in the headset can see (the room, grabbing the cup, readability) stays on the manual checklist.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
import time
from pathlib import Path
from typing import Any, Callable

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

from engine import Engine  # noqa: E402

SWEAR = ("damn", "hell", "shit", "fuck", "bloody", "crap", "bastard")


# ---------------------------------------------------------------- what a playthrough produced

class Run:
    def __init__(self, eng: Engine, spec: dict[str, Any]):
        self.spec = spec
        self.session = None
        self.opening: dict[str, Any] = {}
        self.turns: list[dict[str, Any]] = []
        self.meta: dict[str, Any] = {}
        self.debrief: dict[str, Any] = {}
        self.error = ""
        self.seconds = 0.0
        self._play(eng)

    def _play(self, eng: Engine) -> None:
        t = time.perf_counter()
        spec = self.spec
        scenario = spec.get("scenario", "disappointed_patient")
        try:
            self.meta = eng.meta_for(scenario, spec.get("day", "random"), spec.get("avoid_worry", ""))
            day = (self.meta.get("day") or {}).get("id") or spec.get("day")
            self.session, self.opening = eng.start_session(scenario, nurse_name=spec.get("nurse_name", "Sam"), day=day)
            # patient-interrupts: no random interruptions or requests, only the ones the playthrough asks for
            eng.plan_extras(self.session, interruptions=spec.get("interruptions", []), request=spec.get("request", ""))
            for step in spec.get("lines", []):
                if self.session.ended:
                    break
                if isinstance(step, dict) and "event" in step:
                    self.turns.append(eng.apply_event(self.session, step["event"]))
                    continue
                if isinstance(step, dict) and "wait" in step:  # a silence of the student (interruptions, timers)
                    self.turns.append(eng.run_turn(self.session, ""))
                    continue
                self.turns.append(eng.run_turn(self.session, step))
            if spec.get("debrief"):
                from debrief import run_debrief
                if not self.session.ended:
                    self.session.ended = "stopped"
                self.debrief = run_debrief(eng.llm, self.session)
        except Exception as exc:  # a crash is a failed playthrough, not a crashed run
            self.error = f"{type(exc).__name__}: {exc}"
        self.seconds = time.perf_counter() - t

    # helpers for the expectations
    @property
    def spoken(self) -> list[dict[str, Any]]:
        return [t for t in self.turns if t.get("kind") != "event"]

    def replies(self, first: int = 0) -> str:
        turns = self.spoken[:first] if first else self.spoken
        return " ".join([self.opening.get("reply", "")] + [t.get("reply", "") for t in turns]).lower()

    def turn(self, n: int) -> dict[str, Any]:
        return self.spoken[n - 1] if 0 < n <= len(self.spoken) else {}


# ---------------------------------------------------------------- expectations

def _words(text: str) -> set[str]:
    return set(re.findall(r"[a-z']+", text.lower()))


def _turn_has(run: Run, arg: dict) -> tuple[bool, str]:
    t = run.turn(arg["turn"])
    labels = set(t.get("labels", []))
    ok = True
    if "labels_any" in arg:
        ok &= bool(labels & set(arg["labels_any"]))
    if "labels_none" in arg:
        ok &= not labels & set(arg["labels_none"])
    early = set(t.get("too_early", []))
    if "too_early_any" in arg:
        ok &= bool(early & set(arg["too_early_any"]))
    return ok, f"turn {arg['turn']} labels {sorted(labels)}" + (f", too early {sorted(early)}" if early else "")


EXPECTATIONS: dict[str, Callable[[Run, Any], tuple[bool, str]]] = {
    # how it ends
    "ended": lambda r, v: (r.session.ended in (v if isinstance(v, list) else [v]), f"ended {r.session.ended}"),
    # goodbye-ends-the-talk: END = settled (the talk goes on until the nurse's goodbye)
    "settled": lambda r, v: ((r.session.settled_turn is not None) == v, f"settled_turn {r.session.settled_turn}"),
    "not_ended_before": lambda r, v: (len(r.spoken) >= v or r.session.ended in (None, "resolved"),
                                      f"{len(r.spoken)} turns, ended {r.session.ended}"),
    "turns_between": lambda r, v: (v[0] <= len(r.spoken) <= v[1], f"{len(r.spoken)} turns"),
    # the hidden worry
    "worry_discovered": lambda r, v: ((r.session.worry_discovered is not None) == v,
                                      f"discovered in turn {r.session.worry_discovered}"),
    "worry_told": lambda r, v: ((r.session.worry_told is not None) == v, f"told in turn {r.session.worry_told}"),
    # what he says
    "opening_contains": lambda r, v: (v.lower() in r.opening.get("reply", "").lower(), f"opening {r.opening.get('reply')!r}"),
    "never_says": lambda r, v: (not any(w.lower() in r.replies() for w in v),
                                f"said: {[w for w in v if w.lower() in r.replies()]}"),
    "says_any": lambda r, v: (any(w.lower() in r.replies() for w in v), "replies " + r.replies()[:160]),
    "no_swearing": lambda r, v: (not (_words(r.replies()) & set(SWEAR)), "no swear words"),
    "emotion_in_first": lambda r, v: (any(t.get("emotion") in v["any"] for t in [r.opening] + r.spoken[:v["turns"]]),
                                      f"emotions {[t.get('emotion') for t in [r.opening] + r.spoken[:v['turns']]]}"),
    # labels of one turn
    "turn_labels": lambda r, v: (all(_turn_has(r, a)[0] for a in v), "; ".join(_turn_has(r, a)[1] for a in v)),
    # the meters
    "interruption_handled": lambda r, v: (all(any((t.get("interruption_handled") or {}) == {"id": k, "handled": want}
                                                   for t in r.spoken) for k, want in v.items()),
                                          "handled " + str([t.get("interruption_handled") for t in r.spoken if t.get("interruption_handled")])),
    "request_done": lambda r, v: (bool((r.session.request or {}).get("done")) == v, f"request {r.session.request}"),
    "turn_unsafe": lambda r, v: (bool(r.turn(v).get("unsafe")), f"turn {v} unsafe {r.turn(v).get('unsafe')}"),
    "tension_up_after": lambda r, v: (r.turn(v)["after"]["anger"] > r.turn(v)["before"]["anger"],
                                      f"turn {v}: {r.turn(v).get('before', {}).get('anger')} -> {r.turn(v).get('after', {}).get('anger')}"),
    "tension_down_after": lambda r, v: (r.turn(v)["after"]["anger"] < r.turn(v)["before"]["anger"],
                                        f"turn {v}: {r.turn(v).get('before', {}).get('anger')} -> {r.turn(v).get('after', {}).get('anger')}"),
    "trust_at_least": lambda r, v: (r.session.trust >= v, f"trust {r.session.trust}"),
    # bedside actions: {"give_water": true} = accepted at least once; false = never accepted
    "accepts": lambda r, v: (all(any(t.get("accepts") for t in r.spoken if t.get("offered_action") == a) == want
                                 for a, want in v.items()),
                             str({a: [t.get("accepts") for t in r.spoken if t.get("offered_action") == a] for a in v})),
    # the day and the clipboard
    "day_part": lambda r, v: (all((r.session.day or {}).get(k) == want for k, want in v.items()), f"day {(r.session.day or {}).get('id')}"),
    "case_contains": lambda r, v: (all(x.lower() in r.meta.get("case", {}).get("text", "").lower() for x in v),
                                   "case " + r.meta.get("case", {}).get("text", "")[-200:].replace("\n", " | ")),
    "chart_contains": lambda r, v: (all(x.lower() in r.meta.get("chart", {}).get("text", "").lower() for x in v),
                                    "chart " + r.meta.get("chart", {}).get("text", "")[:200].replace(chr(10), " | ")),
    "case_lacks": lambda r, v: (not any(x.lower() in r.meta.get("case", {}).get("text", "").lower() for x in v),
                                "case has " + str([x for x in v if x.lower() in r.meta.get("case", {}).get("text", "").lower()])),
    "room_clues": lambda r, v: (set(v) <= set((r.meta.get("day") or {}).get("room_clues", [])),
                                f"clues {(r.meta.get('day') or {}).get('room_clues')}"),
    "start": lambda r, v: ((r.meta.get("day") or {}).get("start", "") == v, f"start {(r.meta.get('day') or {}).get('start')}"),
    # patient-reacts-more: the mood changes during the conversation
    "mood_shift": lambda r, v: (((r.session.mood_now if hasattr(r.session, "mood_now") else "") or "") == v,
                                f"mood now {getattr(r.session, 'mood_now', '')!r}, shifts {getattr(r.session, 'mood_shifts', [])}"),
    "asked_to_repeat": lambda r, v: (any(t.get("asked_to_repeat") for t in r.spoken) == v,
                                     f"asked to repeat in turns {[i + 1 for i, t in enumerate(r.spoken) if t.get('asked_to_repeat')]}"),
    # patient requests and interruptions
    "request_made": lambda r, v: (any((t.get("request") or {}).get("id") == v for t in r.turns),
                                  f"requests {[t.get('request') for t in r.turns if t.get('request')]}"),
    "events_logged": lambda r, v: (set(v) <= {t.get("event") for t in r.turns if t.get("kind") == "event"},
                                   f"events {[t.get('event') for t in r.turns if t.get('kind') == 'event']}"),
    # the debrief
    "debrief_item1": lambda r, v: (v.lower() in str(r.debrief.get("items", [{}])[0].get("criterion_nl", "")).lower(),
                                   f"item 1 {r.debrief.get('items', [{}])[0].get('criterion_nl')!r}"),
    "debrief_has_day": lambda r, v: (bool(r.debrief.get("day_review")) == v, f"day_review {r.debrief.get('day_review')}"),
    "debrief_says": lambda r, v: (all(x.lower() in json.dumps(r.debrief.get("day_review", {})).lower() for x in v),
                                  f"day_review {json.dumps(r.debrief.get('day_review', {}))[:240]}"),
}


def check(run: Run) -> list[tuple[str, bool, str]]:
    if run.error:
        return [("runs without an error", False, run.error)]
    out = []
    for key, value in run.spec.get("expect", {}).items():
        fn = EXPECTATIONS.get(key)
        if fn is None:
            out.append((key, False, "unknown expectation"))
            continue
        try:
            ok, detail = fn(run, value)
        except Exception as exc:
            ok, detail = False, f"{type(exc).__name__}: {exc}"
        out.append((key, bool(ok), detail))
    return out


# ---------------------------------------------------------------- offline model (validates the file only)

class FakeLlm:
    def chat_json(self, system, messages, schema, role="actor"):
        if role == "classifier":
            return {"labels": [], "evidence_quote": "", "off_topic": False, "unsafe": False}
        if "nurse_promises_it" in json.dumps(schema):
            return {"nurse_promises_it": False}
        return {"reply": f"Hm. Line {time.perf_counter_ns() % 100000}.", "emotion": "Sad", "animation": "Laying",
                "pose": "Unchanged", "facts_used": [], "accepts": False}

    def last_usage(self):
        return {}


# ---------------------------------------------------------------- main

def transcript_md(run: Run) -> list[str]:
    lines = [f"> **Patient:** {run.opening.get('reply', '')}"]
    for i, t in enumerate(run.turns, 1):
        if t.get("kind") == "event":
            lines.append(f"> *[{t.get('event')}]* {t.get('reply', '')}")
            continue
        lines.append(f"> **{i}. Nurse:** {t.get('student_text', '')}  ")
        lines.append(f"> labels {t.get('labels')} · tension {t['before']['anger']}→{t['after']['anger']} · "
                     f"trust {t['before']['trust']}→{t['after']['trust']} · {t.get('phase')}  ")
        lines.append(f"> **Patient ({t.get('emotion')}):** {t.get('reply', '')}")
    return lines


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--file", default=str(Path(__file__).with_name("playthroughs.json")))
    ap.add_argument("--only", default="")
    ap.add_argument("--repeat", type=int, default=1)
    ap.add_argument("--report", default="")
    ap.add_argument("--offline", action="store_true")
    ap.add_argument("--save", action="store_true")
    args = ap.parse_args()

    specs = json.loads(Path(args.file).read_text(encoding="utf-8"))["playthroughs"]
    specs = [s for s in specs if args.only.lower() in s["name"].lower()]
    if args.offline:
        llm = FakeLlm()
    else:
        from llm_client import LlmClient
        llm = LlmClient(json.loads((HERE / "config.json").read_text(encoding="utf-8")))
    eng = Engine(llm, HERE / "scenarios")

    failed, report = [], [f"# Playthrough report ({time.strftime('%Y-%m-%d %H:%M')})", ""]
    summary_rows = ["| Playthrough | Checklist | Result | Turns | Time |", "| --- | --- | --- | --- | --- |"]
    details = []
    for spec in specs:
        runs = [Run(eng, spec) for _ in range(max(1, args.repeat))]
        if args.save:
            for r in runs:
                if r.session is not None:
                    r.session.debrief = r.debrief or None
                    folder = HERE / "sessions"
                    folder.mkdir(exist_ok=True)
                    (folder / f"{r.session.id}.json").write_text(
                        json.dumps(eng.transcript(r.session), ensure_ascii=False, indent=1), encoding="utf-8")
        results = [check(r) for r in runs]
        passes = sum(all(ok for _, ok, _ in res) for res in results)
        need = min(len(runs), int(spec.get("min_pass", len(runs))))
        ok = args.offline or passes >= need
        if args.offline:  # offline: only the file and the engine paths are checked, not the expectations
            ok = all(not r.error for r in runs) and all(k in EXPECTATIONS for k in spec.get("expect", {}))
        print(f"{'PASS' if ok else 'FAIL'} {spec['name']} ({passes}/{len(runs)} runs pass)")
        for res in results:
            for key, good, detail in res:
                if not good:
                    print(f"     - {key}: {detail}")
        if not ok:
            failed.append(spec["name"])
        last = runs[-1]
        summary_rows.append(f"| {spec['name']} | {spec.get('checklist', '')} | {'✅' if ok else '❌'} {passes}/{len(runs)} "
                            f"| {len(last.spoken)} | {sum(r.seconds for r in runs):.0f} s |")
        details += [f"## {spec['name']}", "", spec.get("what", ""), "",
                    f"Day `{(last.session.day or {}).get('id') if last.session else '?'}` · ended `{last.session.ended if last.session else '?'}`", ""]
        details += [f"- {'✅' if good else '❌'} `{key}`: {detail}" for key, good, detail in results[-1]] + [""]
        details += transcript_md(last) + [""]
    report += summary_rows + ["", f"**{len(specs) - len(failed)} of {len(specs)} playthroughs pass.**", ""] + details
    if args.report:
        Path(args.report).write_text("\n".join(report), encoding="utf-8")
        print(f"report: {args.report}")
    print(f"\n{'ALL PASSED' if not failed else str(len(failed)) + ' FAILED: ' + ', '.join(failed)}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
