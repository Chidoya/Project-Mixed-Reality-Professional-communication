"""Local speech: speech-to-text (faster-whisper) and text-to-speech (Piper).

Audio is handled in memory only. Incoming audio is never written to disk.
"""
from __future__ import annotations

import ctypes
import io
import logging
import os
import re
import sys
import threading
import time
import wave
from difflib import SequenceMatcher
from pathlib import Path
from typing import Any

import numpy as np

log = logging.getLogger("aiserver")
logging.getLogger("faster_whisper").setLevel(logging.WARNING)
os.environ.setdefault("HF_HUB_DISABLE_SYMLINKS_WARNING", "1")  # Windows without developer mode

WHISPER_RATE = 16000

# DLLs that CTranslate2 (faster-whisper) needs for CUDA on Windows. If one is missing, the
# process can crash hard during transcription instead of raising a Python error, so we check
# them before we even try the GPU.
CUDA_DLLS_WINDOWS = ("cublas64_12.dll", "cublasLt64_12.dll", "cudnn64_9.dll", "cudnn_ops64_9.dll")


def _add_nvidia_dll_dirs() -> None:
    """Make the DLLs from the nvidia-cublas-cu12 / nvidia-cudnn-cu12 pip packages findable."""
    try:
        import nvidia  # namespace package from the pip packages (requirements-gpu.txt)
    except ImportError:
        return
    for base in getattr(nvidia, "__path__", []):
        for bin_dir in Path(base).glob("*/bin"):
            if str(bin_dir) not in os.environ.get("PATH", ""):
                os.environ["PATH"] = str(bin_dir) + os.pathsep + os.environ.get("PATH", "")
                os.add_dll_directory(str(bin_dir))


def _missing_cuda_dlls() -> list[str]:
    if sys.platform != "win32":
        return []
    _add_nvidia_dll_dirs()
    missing = []
    for dll in CUDA_DLLS_WINDOWS:
        try:
            ctypes.WinDLL(dll)
        except OSError:
            missing.append(dll)
    return missing


def read_wav_mono_16k(data: bytes) -> np.ndarray:
    """Decode a PCM wav (bytes) to float32 mono at 16 kHz."""
    with wave.open(io.BytesIO(data), "rb") as w:
        channels, width, rate = w.getnchannels(), w.getsampwidth(), w.getframerate()
        frames = w.readframes(w.getnframes())
    if width == 2:
        audio = np.frombuffer(frames, dtype="<i2").astype(np.float32) / 32768.0
    elif width == 4:
        audio = np.frombuffer(frames, dtype="<i4").astype(np.float32) / 2147483648.0
    elif width == 1:
        audio = (np.frombuffer(frames, dtype=np.uint8).astype(np.float32) - 128.0) / 128.0
    else:
        raise ValueError(f"unsupported wav sample width {width}")
    if channels > 1:
        audio = audio.reshape(-1, channels).mean(axis=1)
    if rate != WHISPER_RATE and len(audio):
        n = int(round(len(audio) * WHISPER_RATE / rate))
        audio = np.interp(np.linspace(0, len(audio) - 1, n), np.arange(len(audio)), audio).astype(np.float32)
    return audio


# stt-no-prompt-echo: the prompt Whisper used to get before 2026-12-14; it can still come back from old habits of the
# model, so it stays a phantom
OLD_PROMPT_SENTENCE = "A nurse talks to a patient in hospital."
PHANTOM_FILLERS = {"words", "word", "a", "an", "the", "and", "um", "uh", "hmm", "mm"}
PHANTOM_SIMILARITY = 0.85


def whisper_prompt(words: list[str]) -> str | None:
    """The initial prompt for Whisper: only the hint words ("Words: Emma, Liam."), or None without hints."""
    return ("Words: " + ", ".join(words) + ".") if words else None


def _phantom_words(text: str) -> list[str]:
    return re.findall(r"[a-z']+", text.lower())


def is_phantom(transcript: str, hint_words: list[str] | None = None) -> bool:
    """True when the transcript is not something the student said but Whisper writing its prompt back: (almost) the
    old fixed sentence or the prompt itself, or nothing but hint words and fillers ("Antibiotics, Emma.")."""
    words = _phantom_words(transcript)
    if not words:
        return False
    text = " ".join(words)
    hints = [w for w in (hint_words or []) if w]
    for ref in (OLD_PROMPT_SENTENCE, whisper_prompt(hints) or ""):
        ref_text = " ".join(_phantom_words(ref))
        if ref_text and SequenceMatcher(None, text, ref_text).ratio() > PHANTOM_SIMILARITY:
            return True
        if ref_text and len(words) >= 4 and text in ref_text:
            return True
        # the prompt written back more than once ("A nurse talks ... hospital. A nurse talks to a")
        rest = text
        while ref_text and rest.startswith(ref_text):
            rest = rest[len(ref_text):].strip()
        if ref_text and rest != text and (not rest or ref_text.startswith(rest)):
            return True
    hint_set = {w for h in hints for w in _phantom_words(h)}
    return bool(hint_set) and all(w in hint_set or w in PHANTOM_FILLERS for w in words)


class SpeechToText:
    def __init__(self, config: dict[str, Any], models_dir: Path):
        from faster_whisper import WhisperModel

        self.model_name = config.get("stt_model", "small.en")
        self.language = config.get("stt_language", "en")
        self.beam_size = config.get("stt_beam_size", 5)
        self.no_speech_prob = config.get("stt_no_speech_prob", 0.6)
        self.no_speech_logprob = config.get("stt_no_speech_logprob", -1.0)
        root = str(models_dir / "whisper")
        self._lock = threading.Lock()
        self.device = "cpu"
        self.compute_type = "int8"
        self.fallback_reason = ""

        model = None
        if config.get("stt_try_gpu", True):
            missing = _missing_cuda_dlls()
            if missing:
                self.fallback_reason = f"CUDA/cuDNN files missing: {', '.join(missing)}"
            else:
                try:
                    model = WhisperModel(self.model_name, device="cuda", compute_type="float16",
                                         download_root=root)
                    # run the encoder once: missing libraries often only show up here
                    list(model.transcribe(np.zeros(WHISPER_RATE, dtype=np.float32), language=self.language)[0])
                    self.device, self.compute_type = "cuda", "float16"
                except Exception as exc:  # noqa: BLE001 - any CUDA problem means: use the CPU
                    self.fallback_reason = f"GPU failed: {exc}"
                    model = None
        if model is None:
            if self.fallback_reason:
                log.warning("Speech recognition: %s. Falling back to CPU (int8).", self.fallback_reason)
            model = WhisperModel(self.model_name, device="cpu", compute_type="int8", download_root=root,
                                 cpu_threads=config.get("stt_cpu_threads", 8))
        self.model = model
        log.info("Speech recognition ready: %s on %s (%s)", self.model_name, self.device, self.compute_type)

    def transcribe(self, wav_bytes: bytes, hint_words: list[str] | None = None) -> str:
        return self.transcribe_detailed(wav_bytes, hint_words)[0]

    def transcribe_detailed(self, wav_bytes: bytes, hint_words: list[str] | None = None) -> tuple[str, float]:
        """Text and confidence (the mean avg_logprob of the segments, about -0.2 = sure, below -1 = guessing).

        hint_words (the scenario's vocabulary and the nurse's name) go in as the initial prompt and as hotwords:
        Whisper then writes "Jalil" or "antibiotics" instead of a word that only sounds like it."""
        audio = read_wav_mono_16k(wav_bytes)
        if len(audio) < WHISPER_RATE // 4:  # shorter than 0.25 s
            return "", 0.0
        words = [w for w in dict.fromkeys(hint_words or []) if w]
        # stt-no-prompt-echo: only the hint words, no fixed sentence: on noise Whisper wrote "A nurse talks to a patient
        # in hospital." back as the student's sentence (9 of 34 turns, playtest 2026-12-14)
        prompt = whisper_prompt(words)
        with self._lock:
            segments, _ = self.model.transcribe(
                audio, language=self.language, vad_filter=True, beam_size=self.beam_size,
                condition_on_previous_text=False, initial_prompt=prompt,
                hotwords=" ".join(words) if words else None,
            )
            # stt-no-prompt-echo: Whisper's own rule for silence: no speech likely and a low score
            segments = [seg for seg in segments
                        if not (seg.no_speech_prob > self.no_speech_prob and seg.avg_logprob < self.no_speech_logprob)]
        text = " ".join(s.text.strip() for s in segments).strip()
        if not segments:
            return text, 0.0
        total = sum(max(1, len(s.text.split())) for s in segments)
        logprob = sum(s.avg_logprob * max(1, len(s.text.split())) for s in segments) / total
        return text, round(logprob, 3)


# playtest 2026-12-14: American espeak sounds this voice never heard in its training (it learned British "en"
# phonemes): "sad" with ae sounded like "sed". Each becomes the nearest British sound the voice knows.
BRITISH_FOR_AMERICAN = {"æ": "a", "ɚ": "ə", "ɾ": "t", "ʔ": "t", "ᵻ": "ɪ", "o": "ə"}


def british_phonemes(sentences: list[list[str]]) -> list[list[str]]:
    return [[BRITISH_FOR_AMERICAN.get(p, p) for p in sentence] for sentence in sentences]


def fix_espeak_voice(voice: Any, name: str) -> None:
    """Some American Piper voices (norman, kristin) ship with espeak voice "en" (British phonemes: "Max" as m-a-k-s,
    "dog" as d-o-g with a British o). Use "en-us" for every en_US voice, so names and words sound American, but map the
    American sounds the voice was never trained on to British ones (BRITISH_FOR_AMERICAN)."""
    if name.startswith("en_US") and getattr(voice.config, "espeak_voice", "") in ("en", "en-gb"):
        voice.config.espeak_voice = "en-us"
        american = voice.phonemize
        voice.phonemize = lambda text: british_phonemes(american(text))


class TextToSpeech:
    """Piper voices, one per character. The default voice comes from config.json; a scenario can name its own
    ("voice": {"piper": ..., "length_scale_by_band": {...}}). Missing voices are downloaded once."""

    def __init__(self, config: dict[str, Any], models_dir: Path):
        self.voice_name = config.get("tts_voice", "en_US-amy-medium")
        self.length_scale_by_band: dict[str, float] = config.get("tts_length_scale_by_band", {})
        self.voices_dir = models_dir / "piper"
        self.voices_dir.mkdir(parents=True, exist_ok=True)
        self._voices: dict[str, Any] = {}
        self._lock = threading.Lock()
        self.voice = self.load(self.voice_name)

    def load(self, name: str):
        """Load (and if needed download) a Piper voice; cached."""
        from piper import PiperVoice
        from piper.download_voices import download_voice

        if name in self._voices:
            return self._voices[name]
        model_path = self.voices_dir / f"{name}.onnx"
        if not model_path.exists() or not (self.voices_dir / f"{name}.onnx.json").exists():
            log.info("Downloading Piper voice %s ...", name)
            download_voice(name, self.voices_dir)
        voice = PiperVoice.load(model_path)
        fix_espeak_voice(voice, name)
        self._voices[name] = voice
        log.info("Text to speech ready: Piper %s (%d Hz)", name, voice.config.sample_rate)
        return voice

    def synthesize(self, text: str, band: str | None = None, voice: str | None = None,
                   length_scale_by_band: dict[str, float] | None = None) -> bytes:
        """Return the spoken text as wav bytes (mono, 16-bit, the voice's sample rate)."""
        from piper import SynthesisConfig

        scales = length_scale_by_band if length_scale_by_band is not None else self.length_scale_by_band
        length_scale = scales.get(band or "", 1.0)
        buf = io.BytesIO()
        with self._lock:
            piper_voice = self.load(voice or self.voice_name)
            with wave.open(buf, "wb") as w:
                piper_voice.synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=length_scale))
        return buf.getvalue()


def timed(fn, *args, **kwargs) -> tuple[Any, int]:
    t = time.perf_counter()
    out = fn(*args, **kwargs)
    return out, int((time.perf_counter() - t) * 1000)
