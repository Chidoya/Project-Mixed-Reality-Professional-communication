"""Why does the character sound canned? Reads the session logs in sessions/*.json and counts where every reply came from.

    .venv\\Scripts\\python tools\\why_canned.py [sessions_folder] [--scenario disappointed_patient]

Per reply one source:
  model            the actor wrote it, accepted at the first try
  model_retry      the actor's first reply was refused by a guard (repeat, time word, name), the second was kept
  fb_guard         both actor replies were refused by a guard: fixed fallback line
  fb_actor_json    the actor gave invalid JSON twice: fixed fallback line
  fb_classifier    the classifier failed twice: fixed fallback line
  fb_off_topic     the classifier marked the sentence off topic: fixed fallback line
  fb_unsafe        the classifier marked the sentence unsafe: fixed fallback line
  fixed_other      time up, critical error or an event reaction (fixed on purpose)
Then: why the guard refused replies, which sentences were marked off topic, and the replies that came back most often.
"""
from __future__ import annotations

import json
import re
import sys
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent


def source(turn: dict) -> str:
    notes = " | ".join(turn.get("notes", []))
    if turn.get("kind") == "event":
        return "fixed_other"
    if not turn.get("fallback_used"):
        if turn.get("critical"):
            return "fixed_other"
        return "model_retry" if "actor reply rejected" in notes else "model"
    if turn.get("unsafe"):
        return "fb_unsafe"
    if turn.get("off_topic"):
        return "fb_off_topic"
    if "classifier failed twice" in notes:
        return "fb_classifier"
    if "actor failed twice" in notes:
        return "fb_actor_json"
    if re.search(r"still .*: fallback line", notes):
        return "fb_guard"
    return "fixed_other"  # time up


def guard_reason(note: str) -> str:
    """'actor reply rejected (mentions today, week, which is not in your facts), ...' -> 'time word: today, week'"""
    m = re.search(r"mentions (.+?), which is not in your facts", note)
    if m:
        return "time word: " + m.group(1)
    if "repeats your earlier line" in note:
        return "repeats an earlier line"
    if "repeats the nurse" in note:
        return "repeats the nurse"
    if "name" in note:
        return "name: " + re.sub(r".*\((.*)\).*", r"\1", note)[:60]
    return note[:70]


def main() -> None:
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    folder = Path(args[0]) if args else HERE / "sessions"
    only = sys.argv[sys.argv.index("--scenario") + 1] if "--scenario" in sys.argv else None
    files = sorted(folder.glob("*.json"))
    if not files:
        sys.exit(f"no session logs in {folder}")

    sources, reasons, off_topic, replies = Counter(), Counter(), [], Counter()
    sessions = 0
    for path in files:
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        if only and data.get("scenario_id", data.get("scenario")) != only:
            continue
        sessions += 1
        for turn in data.get("turns", []):
            src = source(turn)
            sources[src] += 1
            for note in turn.get("notes", []):
                if "actor reply rejected" in note or re.search(r"^still .*: fallback line", note):
                    reasons[guard_reason(note)] += 1
            if turn.get("off_topic") and not turn.get("unsafe"):
                off_topic.append(turn.get("student_text", ""))
            if turn.get("reply"):
                replies[turn["reply"].strip()] += 1

    total = sum(sources.values())
    if not total:
        sys.exit("no turns found")
    print(f"{sessions} sessions, {total} replies\n")
    print("Where the replies came from:")
    for name, n in sources.most_common():
        print(f"  {name:<14} {n:>4}  {100 * n / total:5.1f} %")
    fixed = sum(n for k, n in sources.items() if k.startswith("fb_"))
    print(f"  -> fallback lines: {fixed} of {total} ({100 * fixed / total:.0f} %)\n")

    if reasons:
        print("Why the guard refused an actor reply:")
        for reason, n in reasons.most_common(10):
            print(f"  {n:>4}  {reason}")
        print()
    if off_topic:
        print("Sentences marked off topic (check: were they really?):")
        for text in off_topic[:15]:
            print(f"  - {text}")
        print()
    print("Replies heard most often:")
    for reply, n in replies.most_common(10):
        if n > 1:
            print(f"  {n:>4}x  {reply}")


if __name__ == "__main__":
    main()
