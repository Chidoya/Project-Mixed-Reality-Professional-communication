"""Small local AI server for the VR conversation training.

Start:  .venv\\Scripts\\python server.py      (see README.md)
"""
from __future__ import annotations

import base64
import json
import logging
import time
from contextlib import asynccontextmanager
from datetime import datetime, timezone
from pathlib import Path
from typing import Optional

import uvicorn
from fastapi import FastAPI, File, Form, HTTPException, Request, UploadFile
from fastapi.responses import JSONResponse
from pydantic import BaseModel

from engine import Engine, Session, SessionEndedError, echo_of
from debrief import run_debrief
from llm_client import LlmClient, LlmOutputError, LlmUnavailableError
from speech import SpeechToText, TextToSpeech, timed

HERE = Path(__file__).resolve().parent
CONFIG = json.loads((HERE / "config.json").read_text(encoding="utf-8"))
SESSIONS_DIR = HERE / "sessions"
MODELS_DIR = HERE / CONFIG.get("models_dir", "models")
MAX_AUDIO_BYTES = 10 * 1024 * 1024  # about 5 minutes of 16 kHz mono 16-bit

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(message)s")
logging.getLogger("httpx").setLevel(logging.WARNING)
log = logging.getLogger("aiserver")

llm = LlmClient(CONFIG)
engine = Engine(llm, HERE / "scenarios")
sessions: dict[str, Session] = {}
stt: Optional[SpeechToText] = None
tts: Optional[TextToSpeech] = None


@asynccontextmanager
async def lifespan(app: FastAPI):
    global stt, tts
    stt = SpeechToText(CONFIG, MODELS_DIR)  # loaded once
    tts = TextToSpeech(CONFIG, MODELS_DIR)
    _, ms = timed(tts.synthesize, "Hello.")
    log.info("warm-up text to speech done in %d ms", ms)
    for path in sorted((HERE / "scenarios").glob("*.json")):  # every character's voice, downloaded once
        sc = engine.scenario(path.stem)
        for voice in (sc.voice().get("piper"), (sc.data.get("handover") or {}).get("voice")):  # + shift-handover
            if voice:
                tts.load(voice)
    try:
        for line in engine.warm_up():
            log.info(line)
        for line in engine.llm.gpu_report():
            (log.warning if "NOT fully" in line else log.info)(line)
    except LlmUnavailableError as exc:
        log.error("WARM-UP FAILED: %s", exc)
        log.error("The server keeps running, but every turn will fail until Ollama is available.")
    yield


app = FastAPI(title="ProCommVR AI server", lifespan=lifespan)


@app.exception_handler(LlmUnavailableError)
async def llm_unavailable(_: Request, exc: LlmUnavailableError):
    log.error("%s", exc)
    return JSONResponse(status_code=503, content={"error": "llm_unavailable", "detail": str(exc)})


class StartRequest(BaseModel):
    scenario_id: str
    nurse_name: str = ""  # v2: the student's own name (Unity setting), so the patient never calls them by another
    day: str = "random"  # the day from /scenarios/{id}/meta (its day.id), "random" or "none" (scenarios with "days")
    avoid_worry: str = ""  # the worry of the playthrough before, so Try again never gets the same one


class SpeakRequest(BaseModel):
    text: str
    voice: str = ""  # a Piper voice name (models/piper); empty: the default voice of config.json
    length_scale: float = 1.0  # above 1 is slower


class TurnRequest(BaseModel):
    session_id: str
    text: str


def get_session(session_id: str) -> Session:
    session = sessions.get(session_id)
    if session is None:
        raise HTTPException(404, f"unknown session {session_id}")
    return session


def speak(text: str, band: str, session: Session) -> tuple[str, int]:
    """Speak with the voice of the session's character (scenario "voice"), or the default voice."""
    voice = session.scenario.voice()
    wav, ms = timed(tts.synthesize, text, band, voice.get("piper"), voice.get("length_scale_by_band"))
    return base64.b64encode(wav).decode("ascii"), ms


@app.get("/health")
def health():
    return {
        "ok": True,
        "models": llm.models,
        "stt": {"model": stt.model_name, "device": stt.device, "compute_type": stt.compute_type,
                "fallback_reason": stt.fallback_reason},
        "tts": {"voice": tts.voice_name},
        "sessions": len(sessions),
    }


@app.post("/session/start")
def session_start(req: StartRequest):
    try:
        session, opening = engine.start_session(req.scenario_id, req.nurse_name, req.day, req.avoid_worry)
    except FileNotFoundError:
        raise HTTPException(404, f"unknown scenario {req.scenario_id}")
    except ValueError as exc:  # an unknown mood, body or worry in "day"
        raise HTTPException(400, str(exc))
    opening["audio_wav_base64"], opening["tts_ms"] = speak(opening["reply"], opening["band"], session)
    opening["time_limit_seconds"] = session.scenario.data.get("time_limit_seconds", 0)
    opening["time_up_line"] = session.scenario.data.get("time_up_line", "")
    sessions[session.id] = session
    log.info("session %s started (%s, day %s)", session.id, req.scenario_id, (session.day or {}).get("id", "none"))
    return {"session_id": session.id, "opening": opening}


@app.post("/turn/text")
def turn_text(req: TurnRequest):
    session = get_session(req.session_id)
    with session.lock:
        try:
            result = engine.run_turn(session, req.text)
        except SessionEndedError as exc:
            raise HTTPException(409, str(exc))
    result["input"] = "text"
    return result


@app.post("/turn/audio")
def turn_audio(session_id: str = Form(...), audio: UploadFile = File(...)):
    """wav -> text -> the same turn as /turn/text -> reply as wav.

    The uploaded wav is only kept in memory and dropped at the end of this request.
    """
    t_start = time.perf_counter()
    session = get_session(session_id)
    wav_bytes = audio.file.read(MAX_AUDIO_BYTES + 1)
    if len(wav_bytes) > MAX_AUDIO_BYTES:
        raise HTTPException(413, "audio too long")
    try:
        (transcript, confidence), stt_ms = timed(stt.transcribe_detailed, wav_bytes, engine.stt_hints(session))
    except Exception as exc:  # noqa: BLE001 - bad or non-wav upload
        raise HTTPException(400, f"could not read the wav: {exc}")
    finally:
        del wav_bytes  # never stored
        audio.file.close()

    if len(transcript.split()) < CONFIG.get("stt_min_words", 2):
        log.info("audio turn %s: transcript too short (%r), asking for retry", session_id, transcript)
        return {"retry": True, "transcript": transcript, "timings_ms": {"stt_ms": stt_ms}}
    # v2: Whisper was guessing (mumbling, noise, a half sentence): the patient asks to say it again instead of
    # reacting to words the student never said. Nothing in the conversation changes.
    if confidence < CONFIG.get("stt_min_confidence", -1.0):
        log.info("audio turn %s: unsure transcript (%r, %.2f), asking for retry", session_id, transcript, confidence)
        return {"retry": True, "transcript": transcript, "confidence": confidence, "timings_ms": {"stt_ms": stt_ms}}

    with session.lock:
        # conversation-quick-fixes: the microphone heard the patient's own line: no turn, nothing changes, the client
        # ignores it and keeps listening. Kept in session.echoes (saved transcript) to find the cause.
        echo = echo_of(session, transcript, CONFIG.get("echo_threshold", 0.85))
        if echo:
            session.echoes.append({"time": datetime.now(timezone.utc).isoformat(), "transcript": transcript, "line": echo})
            log.warning("audio turn %s: echo of the patient's own line ignored (%r)", session_id, transcript)
            return {"echo": True, "transcript": transcript, "timings_ms": {"stt_ms": stt_ms}}
        try:
            result = engine.run_turn(session, transcript)
        except SessionEndedError as exc:
            raise HTTPException(409, str(exc))
        result["input"] = "audio"
        result["transcript"] = transcript
        result["stt_confidence"] = confidence
        audio_b64, tts_ms = speak(result["reply"], result["band"], session)
        # result is the same dict that is stored in the session log, so the log gets these too
        timings = result["timings_ms"]
        timings["stt_ms"] = stt_ms
        timings["tts_ms"] = tts_ms
        timings["request_total_ms"] = int((time.perf_counter() - t_start) * 1000)
    log.info("audio turn %d %s: stt %d ms, turn %d ms, tts %d ms, total %d ms", result["turn"],
             session_id, stt_ms, timings["total_ms"], tts_ms, timings["request_total_ms"])
    if timings["request_total_ms"] > 10000:  # slow turn: show whether the model still fits on the GPU
        for line in engine.llm.gpu_report():
            log.warning("slow turn: %s", line)
    response = dict(result)  # audio only in the response, not in the session log
    response["audio_wav_base64"] = audio_b64
    return response


class EventRequest(BaseModel):
    event: str  # e.g. "curtain_closed", "stepped_back" (see the scenario's "events")


_speak_cache: dict[tuple[str, str, float], str] = {}


@app.post("/speak")
def speak_line(req: SpeakRequest):
    """shift-handover: one short line spoken with a given Piper voice, for lines that change per day (the night nurse's
    handover in the briefing room). Returns {"audio_wav_base64", "tts_ms"}; the same line is cached in memory."""
    text = req.text.strip()
    if not text:
        raise HTTPException(400, "empty text")
    if len(text) > 600:
        raise HTTPException(400, "text too long (max 600 characters)")
    key = (text, req.voice, round(req.length_scale, 2))
    if key in _speak_cache:
        return {"audio_wav_base64": _speak_cache[key], "tts_ms": 0}
    try:
        wav, ms = timed(tts.synthesize, text, None, req.voice or None, {"": req.length_scale})
    except Exception as exc:  # an unknown voice name that cannot be downloaded
        raise HTTPException(400, f"cannot speak with voice {req.voice!r}: {exc}")
    _speak_cache[key] = base64.b64encode(wav).decode("ascii")
    return {"audio_wav_base64": _speak_cache[key], "tts_ms": ms}


@app.get("/scenarios")
def list_scenarios():
    """The scenarios the server knows (id, title, character model in Assets/Character, tension name)."""
    out = []
    for path in sorted((HERE / "scenarios").glob("*.json")):
        sc = engine.scenario(path.stem)
        out.append({"id": sc.id, "title": sc.data.get("title", sc.id), "number": sc.data.get("number"),
                    "character_model": sc.data.get("character_model"), "tension_name": sc.tension_name})
    return out


@app.get("/scenarios/{scenario_id}/meta")
def scenario_meta(scenario_id: str, day: str = "none", avoid_worry: str = ""):
    """The case, guide and progress limits of a scenario (the same "meta" as in the opening), before any session, so a
    client can show the briefing in the lobby. With day=random (or "mood+body+worry") a day is drawn: the case text
    gets its night notes and "day" says which day it is; send day.id back to /session/start."""
    try:
        return engine.meta_for(scenario_id, day, avoid_worry)
    except FileNotFoundError:
        raise HTTPException(404, f"unknown scenario {scenario_id}")
    except ValueError as exc:
        raise HTTPException(400, str(exc))


@app.post("/session/{session_id}/event")
def session_event(session_id: str, req: EventRequest):
    """A non-verbal action from Unity: the effect from the scenario's "events", logged like a turn; an event with
    "reactions" (bedside-actions) also returns a short reaction line with the character's voice."""
    session = get_session(session_id)
    with session.lock:
        try:
            result = engine.apply_event(session, req.event)
            if result.get("reply"):  # bedside-actions: a short reaction with his voice (not stored in the log)
                result = dict(result)
                result["audio_wav_base64"], result["tts_ms"] = speak(result["reply"], result["band"], session)
            return result
        except KeyError:
            raise HTTPException(404, f"unknown event {req.event} for scenario {session.scenario.id}")
        except SessionEndedError as exc:
            raise HTTPException(409, str(exc))


class EndRequest(BaseModel):
    reason: Optional[str] = None  # e.g. "time_up" when the client's timer ran out


def save_session(session: Session) -> Path:
    SESSIONS_DIR.mkdir(exist_ok=True)
    path = SESSIONS_DIR / f"{session.id}.json"
    path.write_text(json.dumps(engine.transcript(session), indent=2, ensure_ascii=False), encoding="utf-8")
    return path


@app.post("/session/{session_id}/end")
def session_end(session_id: str, req: Optional[EndRequest] = None):
    """Ends and saves the session. It stays in memory, so /debrief still works afterwards."""
    session = get_session(session_id)
    with session.lock:
        if session.ended is None:
            session.ended = (req.reason if req and req.reason else None) or "stopped"
        path = save_session(session)
    log.info("session %s ended (%s), saved to %s", session_id, session.ended, path)
    return {"saved": str(path), "end_reason": session.ended, "turns": len(session.turns)}


@app.post("/session/{session_id}/debrief")
def session_debrief(session_id: str, force: bool = False):
    """Rubric scores from the labels per turn (Python) and a short model summary. Ends the session if needed."""
    session = get_session(session_id)
    with session.lock:
        if session.debrief is not None and not force:
            return session.debrief
        if session.ended is None:
            session.ended = "stopped"
        try:
            result = run_debrief(llm, session)
        except LlmOutputError as exc:
            raise HTTPException(502, f"debrief failed: {exc}")
        session.debrief = result
        path = save_session(session)
    log.info("debrief %s: %d/%d in %d ms (summary %s %d ms), saved to %s", session_id, result["total_score"],
             result["max_score"], result["timings_ms"]["total_ms"], result["summary_source"],
             result["timings_ms"]["summary_ms"], path)
    return result


if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=CONFIG["port"])
