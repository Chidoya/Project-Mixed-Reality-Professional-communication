"""Turns saved session transcripts (sessions/<id>.json) into a short readable Markdown report.

    .venv\\Scripts\\python tools\\session_report.py --latest 1                 the newest session, printed
    .venv\\Scripts\\python tools\\session_report.py --latest 5 --out last5.md  the newest five, to a file
    .venv\\Scripts\\python tools\\session_report.py sessions\\abc123.json       one session

Per session: the day and its parts, how it ended, when the hidden worry was discovered and told, the bedside and body
language events, mood shifts, a table per turn (the student's line, labels, tension and trust before and after, his reply)
and the debrief (total and items) if it was made.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
SESSIONS = HERE / "sessions"

END = {"resolved": "resolved (he agreed to a small step)", "escalated": "escalated (he had enough)",
       "critical_error": "critical error", "time_up": "time up", "stopped": "stopped by the student", None: "not ended"}


def _cell(text: str) -> str:
    return str(text or "").replace("|", "/").replace("\n", " ").strip()


def report(path: Path) -> list[str]:
    d = json.loads(path.read_text(encoding="utf-8"))
    day = d.get("day") or {}
    turns = d.get("turns", [])
    spoken = [t for t in turns if t.get("kind") != "event"]
    events = [t for t in turns if t.get("kind") == "event"]
    out = [f"## Session {d.get('session_id')} ({d.get('scenario_id')})", ""]
    out.append(f"- **Started:** {str(d.get('started', ''))[:19].replace('T', ' ')} UTC, {d.get('duration_s', 0):.0f} s, "
               f"{len(spoken)} turns")
    if day:
        parts = ", ".join(f"{k} **{day.get(k)}**" for k in ("mood", "body", "worry", "person", "start") if day.get(k))
        out.append(f"- **Day:** `{day.get('id')}` ({parts})" + (", hard of hearing" if day.get("hard_of_hearing") else ""))
    end = d.get("end_reason")
    out.append(f"- **Ended:** {END.get(end, end)}")
    fs = d.get("final_state") or {}
    out.append(f"- **At the end:** tension {fs.get('anger')}, trust {fs.get('trust')}, phase {fs.get('phase')}")
    if day.get("worry"):
        found = d.get("worry_discovered")
        told = d.get("worry_told")
        out.append(f"- **Hidden worry ({day['worry']}):** " + (f"unlocked in turn {found}" if found else "never unlocked")
                   + (f", told in turn {told}" if told else ", never told"))
    if d.get("mood_shifts"):
        out.append("- **Mood shifts:** " + "; ".join(f"turn {s['turn']}: {s['from']} → {s['to']}" for s in d["mood_shifts"]))
    if events:
        out.append("- **Events:** " + ", ".join(f"{e.get('event')} (turn {e.get('turn')})" for e in events))
    accepted = [t for t in spoken if t.get("accepts")]
    if accepted:
        out.append("- **Accepted offers:** " + ", ".join(f"{t.get('offered_action')} (turn {t.get('turn')})" for t in accepted))
    if d.get("critical"):
        out.append(f"- **Critical error:** {d['critical'].get('title')} in turn {d['critical'].get('turn')}: "
                   f"\"{d['critical'].get('quote')}\"")
    out += needs_lines(d)
    out += ["", f"> **Opening:** {d.get('opening', '')}", "",
            "| # | Nurse | Labels | Tension | Trust | Patient |", "| --- | --- | --- | --- | --- | --- |"]
    for t in turns:
        b, a = t.get("before") or {}, t.get("after") or {}
        nurse = t.get("student_text", "")
        if t.get("asked_to_repeat"):
            nurse += " *(too long, half heard)*"
        if t.get("too_early"):
            nurse += f" *(too early: {', '.join(t['too_early'])})*"
        labels = ", ".join(t.get("labels", [])) or ("off topic" if t.get("off_topic") else "unsafe" if t.get("unsafe") else "")
        out.append(f"| {t.get('turn')} | {_cell(nurse)} | {_cell(labels)} | {b.get('anger')}→{a.get('anger')} "
                   f"| {b.get('trust')}→{a.get('trust')} | {_cell(t.get('reply'))} |")
    deb = d.get("debrief")
    if deb:
        out += ["", f"**Debrief:** {deb.get('total_score')} / {deb.get('max_score')}. {deb.get('summary', '')}", ""]
        for item in deb.get("items", []):
            out.append(f"- {item.get('criterion_nl')}: {item.get('score')}" + (" (uncertain)" if item.get("uncertain") else "")
                       + (f" ({item['why']})" if item.get("level") is not None else ""))
        points = deb.get("feedback_points") or []
        if points:
            out += ["", "**Feedback points:**"]
            for p in points:
                where = f" (turn {p['turn']})" if p.get("turn") else ""
                out.append(f"- *{p.get('kind')}*{where}, note \"{p.get('note_en')}\": {p.get('text_en')}"
                           + (f" Better: \"{p['better_phrase']}\"" if p.get("better_phrase") else ""))
        review = deb.get("day_review")
        if review:
            out.append("")
            out.append("**About today:** " + " ".join(review.get("lines_nl", [])))
    return out + [""]


def needs_lines(d: dict) -> list[str]:
    """patient-needs-debrief: per need its status, the cues he gave and whether the student followed them, and how often
    the actor got a "This turn" line from the needs."""
    state = d.get("needs") or {}
    if not state:
        return []
    out = ["- **Needs:**"]
    for nid, st in state.items():
        status = st.get("status")
        when = (f" in turn {st['met_turn']}" if status == "met" else
                f" in turn {st['partly_turn']}" if status == "partly" else "")
        named = (f", named \"{st['named_word']}\" while {st.get('mood_then')} (turn {st.get('named_turn')})"
                 if st.get("named_word") else "")
        cues = ", ".join(str(c["turn"]) for c in st.get("cues", []))
        followed = ", ".join(str(c["turn"]) for c in st.get("followed", []))
        missed = ", ".join(str(c["turn"]) for c in st.get("missed", []))
        out.append(f"  - {nid}: {status}{when}{named}" + (f"; cues in turns {cues}" if cues else "")
                   + (f"; followed in {followed}" if followed else "") + (f"; missed in {missed}" if missed else ""))
    nudges = [n for t in d.get("turns", []) for n in t.get("notes", []) if n.startswith("needs: this turn")]
    if nudges:
        cue_notes = sum(1 for n in nudges if " cue_note " in n)
        out.append(f"- **This turn lines:** {len(nudges)} ({cue_notes} to let a quiet need show, "
                   f"{len(nudges) - cue_notes} after a need was met)")
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="*")
    ap.add_argument("--latest", type=int, default=0)
    ap.add_argument("--out", default="")
    args = ap.parse_args()
    paths = [Path(f) for f in args.files]
    if args.latest:
        paths += sorted(SESSIONS.glob("*.json"), key=lambda p: p.stat().st_mtime, reverse=True)[:args.latest]
    if not paths:
        print("No sessions given. Use --latest N or give files.", file=sys.stderr)
        return 1
    lines = ["# Session report", ""]
    for path in paths:
        try:
            lines += report(path)
        except (OSError, ValueError, KeyError) as exc:
            lines += [f"## {path.name}", "", f"Could not read it: {exc}", ""]
    text = "\n".join(lines)
    if args.out:
        Path(args.out).write_text(text, encoding="utf-8")
        print(f"report: {args.out}")
    else:
        sys.stdout.reconfigure(encoding="utf-8")
        print(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())
