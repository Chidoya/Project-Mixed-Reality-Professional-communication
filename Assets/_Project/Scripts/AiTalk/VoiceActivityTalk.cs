using System;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.AiTalk
{
    /// <summary>
    /// Hands-free talking with the AI patient, instead of Liam's push-to-talk: the microphone is always on, and when the
    /// player stops speaking (a short silence), what was said is sent to the AI server (<see cref="AiNpc.SendStudentAudio"/>).
    /// <para>
    /// Why: starting the microphone on every press of the trigger froze the picture for a moment, and the first words were
    /// lost while it started. Here the microphone starts once, and a short piece from before the speech (pre-roll) is
    /// always included, so a sentence is never cut at the start.
    /// </para>
    /// <para>
    /// Speech is detected by loudness (voice activity detection): a frame is speech when it is clearly louder than the
    /// background noise, which is measured all the time. While the patient speaks or the AI is thinking, the microphone
    /// is ignored (no echo of the patient's own voice). M (keyboard) or <see cref="Listening"/> switches it off.
    /// </para>
    /// </summary>
    public class VoiceActivityTalk : MonoBehaviour
    {
        public enum State { Off, Starting, Waiting, Ready, Hearing, Sending, Ended }

        private const string LogPrefix = "[ProCommVR] Voice: ";
        private const string DevicePref = "ProCommVR.Voice.Microphone";
        private const int Rate = 16000;
        private const int BufferSeconds = 20;
        private const int FrameSamples = Rate / 50; // 20 ms

        [SerializeField] private AiNpc _npc;
        [Tooltip("Empty: the microphone of the Quest headset (name with \"Oculus\"), else the default microphone.")]
        [SerializeField] private string _microphoneDevice = "";
        [SerializeField] private bool _listening = true;

        [Header("Speech detection")]
        [Tooltip("Speech must be this many times louder than the background noise.")]
        [SerializeField, Range(1.5f, 10f)] private float _noiseFactor = 3f;
        [Tooltip("Speech is at least this loud (RMS, 0..1), also in a very quiet room.")]
        [SerializeField, Range(0.002f, 0.1f)] private float _minLevel = 0.012f;
        [Tooltip("Seconds of loud sound before it counts as speech (a click or a cough is shorter).")]
        [SerializeField, Range(0.05f, 0.5f)] private float _startSeconds = 0.15f;
        [Tooltip("Seconds of silence that end what the player says; then it is sent.")]
        [SerializeField, Range(0.3f, 3f)] private float _endSilenceSeconds = 1.5f;
        [Tooltip("Seconds from before the speech that are sent too, so the first word is complete.")]
        [SerializeField, Range(0f, 1f)] private float _preRollSeconds = 0.4f;
        [Tooltip("Shorter speech is ignored.")]
        [SerializeField, Range(0.1f, 2f)] private float _minSpeechSeconds = 0.5f;
        [Tooltip("Longer speech is sent anyway.")]
        [SerializeField, Range(3f, 30f)] private float _maxSpeechSeconds = 15f;
        [Tooltip("Seconds after the patient stopped speaking before the microphone listens again (echo of his voice).")]
        [SerializeField, Range(0f, 1.5f)] private float _afterPatientSeconds = 0.4f;

        private AudioClip _clip;
        private string _device;
        private int _readPosition;
        private float[] _ring;          // all samples of the last BufferSeconds, mono 16 kHz
        private long _written;          // samples written into the ring in total
        private readonly float[] _frame = new float[FrameSamples];
        private int _frameFill;
        private float[] _read = new float[Rate];

        private float _noise = 0.005f;
        private int _loudFrames;
        private int _silentFrames;
        private long _speechStart = -1; // ring index (total count) where the sent piece starts
        private int _speechFrames;
        private float _blockedUntil;
        private float _patientStoppedAt = -1f; // last time the patient was heard speaking (unscaled)
        private float _lastSentAfterPatient = -1f; // seconds between the patient's last word and the last sent speech

        public State Current { get; private set; } = State.Off;
        public float Level { get; private set; }
        /// <summary>The loudest level of the last second (for a meter).</summary>
        public float RecentPeak { get; private set; }
        /// <summary>A frame must be louder than this to count as speech.</summary>
        public float Threshold => Mathf.Max(_minLevel, _noise * _noiseFactor);
        public string DeviceName => _device ?? "default microphone";
        [Tooltip("A microphone that gives no sound at all (not even noise) this long is replaced by the next one.")]
        [SerializeField, Range(1f, 10f)] private float _switchWhenSilentSeconds = 3f;
        private float _zeroSince = -1f;
        private int _autoSwitches;
        private float _peakHold;
        private float _peakTime;
        private float _logTime;
        private float _logPeak;
        public float NoiseLevel => _noise;

        /// <summary>Raised with the wav (16 kHz mono) and its length in seconds, right before it is sent.</summary>
        public event Action<byte[], float> SpeechSent;

        public bool Listening
        {
            get => _listening;
            set
            {
                _listening = value;
                if (!value)
                    ResetSpeech();
            }
        }

        private void Start()
        {
            if (_npc == null)
                _npc = FindAnyObjectByType<AiNpc>();
            if (_npc != null)
                _npc.EchoIgnored += OnEchoIgnored;
            _ring = new float[Rate * BufferSeconds];
            StartMicrophone();
        }

        private void OnDestroy()
        {
            if (_npc != null)
                _npc.EchoIgnored -= OnEchoIgnored;
        }

        /// <summary>
        /// conversation-quick-fixes: the AI server ignored what was sent as an echo of the patient's own line. Logged with
        /// the time between his last word and the start of the sent speech, to find out why the block did not hold.
        /// </summary>
        private void OnEchoIgnored(AiTurn turn)
        {
            var after = _lastSentAfterPatient < 0f ? "unknown" : $"{_lastSentAfterPatient:0.00} s";
            Debug.LogWarning($"{LogPrefix}the AI server heard the patient's own line back ('{turn.transcript}'); the speech " +
                             $"started {after} after the patient stopped (block: {_afterPatientSeconds:0.00} s, pre-roll: " +
                             $"{_preRollSeconds:0.00} s). Speakers instead of a headset? Raise After Patient Seconds.");
            Current = State.Ready;
        }

        private void OnDisable()
        {
            if (_clip != null)
            {
                Microphone.End(_device);
                Destroy(_clip);
                _clip = null;
            }
            Current = State.Off;
        }

        private void StartMicrophone(string device = null)
        {
            if (Microphone.devices.Length == 0)
            {
                Debug.LogWarning(LogPrefix + "no microphone found.");
                return;
            }
            // A microphone chosen on the dev clipboard (remembered), else the one in the inspector, else the Quest's.
            var chosen = PlayerPrefs.GetString(DevicePref, "");
            _device = device != null ? device
                : System.Array.IndexOf(Microphone.devices, chosen) >= 0 ? chosen
                : !string.IsNullOrEmpty(_microphoneDevice) ? _microphoneDevice : PickDevice();
            Microphone.GetDeviceCaps(_device, out var min, out var max);
            var rate = (min == 0 && max == 0) || (min <= Rate && Rate <= max) ? Rate : max;
            // Looping: the microphone runs for the whole scene, started once.
            _clip = Microphone.Start(_device, true, 2, rate);
            _readPosition = 0;
            Debug.Log($"{LogPrefix}listening on '{_device ?? "default microphone"}' ({rate} Hz), always on.");
        }

        /// <summary>Switches to the next microphone of the computer (and remembers it, when chosen by hand).</summary>
        public void NextMicrophone() => NextMicrophone(true);

        private void NextMicrophone(bool remember)
        {
            var devices = Microphone.devices;
            if (devices.Length == 0)
                return;
            var next = devices[(System.Array.IndexOf(devices, _device) + 1 + devices.Length) % devices.Length];
            OnDisable();
            if (remember)
            {
                PlayerPrefs.SetString(DevicePref, next);
                PlayerPrefs.Save();
            }

            _noise = 0.005f;
            ResetSpeech();
            StartMicrophone(next);
        }

        private static string PickDevice()
        {
            foreach (var name in Microphone.devices)
                if (name.IndexOf("Oculus", StringComparison.OrdinalIgnoreCase) >= 0)
                    return name;
            return null;
        }

        private void Update()
        {
            if (Application.isEditor && UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.mKey.wasPressedThisFrame)
                Listening = !Listening;
            if (_clip == null)
            {
                Current = State.Off;
                return;
            }
            ReadMicrophone();
        }

        /// <summary>Reads the new samples of the looping clip, resampled to 16 kHz mono, frame by frame.</summary>
        private void ReadMicrophone()
        {
            var position = Microphone.GetPosition(_device);
            if (position < 0 || position == _readPosition)
            {
                // No new samples at all: also a microphone that is not connected.
                if (DeadFor(Time.unscaledTime))
                    SwitchFromDeadMicrophone();
                return;
            }
            var available = position - _readPosition;
            if (available < 0)
                available += _clip.samples;
            ReadClip(_readPosition, available);
            _readPosition = position;

            if (SwitchedFromDeadMicrophone())
                return;
            var mono = _clip.channels == 1 ? _read : WavUtility.ToMono(_read, _clip.channels);
            var samples = _clip.frequency == Rate ? mono : WavUtility.Resample(mono, _clip.frequency, Rate);
            Process(samples, _clip.frequency == Rate && _clip.channels == 1 ? available : samples.Length);
        }

        /// <summary>
        /// A microphone that gives exact zeros is not connected (e.g. the Quest's microphone while Quest Link sends the
        /// sound to another input). After a few seconds of that, try the next microphone, once per microphone.
        /// </summary>
        private bool SwitchedFromDeadMicrophone()
        {
            var peak = 0f;
            foreach (var v in _read)
                peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.0002f) // a real microphone always has some noise
            {
                _zeroSince = -1f;
                return false;
            }
            return DeadFor(Time.unscaledTime) && SwitchFromDeadMicrophone();
        }

        /// <summary>True when the microphone has given nothing but silence (or nothing) for Switch When Silent Seconds.</summary>
        private bool DeadFor(float now)
        {
            if (_zeroSince < 0f)
                _zeroSince = now;
            return now - _zeroSince >= _switchWhenSilentSeconds;
        }

        private bool SwitchFromDeadMicrophone()
        {
            if (_autoSwitches >= Microphone.devices.Length - 1)
                return false;
            _autoSwitches++;
            _zeroSince = -1f;
            var old = DeviceName;
            NextMicrophone(false);
            Debug.LogWarning($"{LogPrefix}'{old}' gives (almost) no sound at all, switched to '{DeviceName}'.");
            return true;
        }

        /// <summary>
        /// Feeds sound as if it came from the microphone (mono, any rate), e.g. a recorded sentence in a test.
        /// </summary>
        public void Feed(float[] mono, int rate)
        {
            if (_ring == null)
                _ring = new float[Rate * BufferSeconds];
            var samples = rate == Rate ? mono : WavUtility.Resample(mono, rate, Rate);
            Process(samples, samples.Length);
        }

        /// <summary>Stops the microphone (e.g. in a test that feeds its own sound).</summary>
        public void StopMicrophone() => OnDisable();

        private void Process(float[] samples, int length)
        {
            for (var i = 0; i < length; i++)
            {
                _ring[_written % _ring.Length] = samples[i];
                _written++;
                _frame[_frameFill++] = samples[i];
                if (_frameFill == FrameSamples)
                {
                    _frameFill = 0;
                    OnFrame();
                }
            }
        }

        private void ReadClip(int start, int count)
        {
            // GetData wraps around the end of a looping clip by itself.
            if (_read.Length != count * _clip.channels)
                Array.Resize(ref _read, count * _clip.channels);
            _clip.GetData(_read, start);
        }

        private void OnFrame()
        {
            var sum = 0f;
            for (var i = 0; i < FrameSamples; i++)
                sum += _frame[i] * _frame[i];
            Level = Mathf.Sqrt(sum / FrameSamples);
            if (Level > _peakHold || Time.unscaledTime - _peakTime > 1f)
            {
                _peakHold = Level;
                _peakTime = Time.unscaledTime;
            }
            RecentPeak = _peakHold;
            _logPeak = Mathf.Max(_logPeak, Level);
            if (Time.unscaledTime - _logTime > 10f)
            {
                // Every 10 s in the log: is the microphone hearing anything at all?
                Debug.Log($"{LogPrefix}'{DeviceName}': loudest {_logPeak:0.0000}, noise {_noise:0.0000}, speech above {Threshold:0.0000}, state {Current}.");
                if (_logPeak < 0.0005f)
                    Debug.LogWarning(LogPrefix + "the microphone is silent. Choose another one (dev clipboard, Next mic) or check the Quest Link audio input.");
                _logTime = Time.unscaledTime;
                _logPeak = 0f;
            }
            var threshold = Mathf.Max(_minLevel, _noise * _noiseFactor);
            var loud = Level > threshold;

            // The patient speaks or the AI thinks: do not listen (and do not learn his voice as noise).
            // No conversation yet (the patient has not started), or it has ended: nothing to send to.
            var noConversation = _npc == null || _npc.ConversationSeconds <= 0f || _npc.HasEnded;
            var blocked = !_listening || noConversation || _npc.Busy || _npc.IsSpeaking;
            if (_npc != null && _npc.IsSpeaking)
            {
                _blockedUntil = Time.unscaledTime + _afterPatientSeconds;
                _patientStoppedAt = Time.unscaledTime;
            }
            if (blocked || Time.unscaledTime < _blockedUntil)
            {
                if (_speechStart >= 0)
                    ResetSpeech();
                Current = !_listening || _npc == null ? State.Off
                    : _npc.HasEnded ? State.Ended
                    : noConversation ? State.Starting
                    : _npc.Busy ? State.Sending : State.Waiting;
                return;
            }

            if (!loud)
                _noise = Mathf.Lerp(_noise, Level, 0.02f); // the background noise follows slowly
            const float frameSeconds = FrameSamples / (float)Rate;

            if (_speechStart < 0)
            {
                Current = State.Ready;
                _loudFrames = loud ? _loudFrames + 1 : 0;
                if (_loudFrames * frameSeconds >= _startSeconds)
                {
                    var preRoll = (long)((_preRollSeconds + _loudFrames * frameSeconds) * Rate);
                    _speechStart = Math.Max(Math.Max(0, _written - _ring.Length + Rate), _written - preRoll);
                    _speechFrames = _loudFrames;
                    _silentFrames = 0;
                    Current = State.Hearing;
                }
                return;
            }

            Current = State.Hearing;
            _silentFrames = loud ? 0 : _silentFrames + 1;
            if (loud)
                _speechFrames++;
            var seconds = (_written - _speechStart) / (float)Rate;
            if (_silentFrames * frameSeconds >= _endSilenceSeconds || seconds >= _maxSpeechSeconds)
                Send();
        }

        private void Send()
        {
            const float frameSeconds = FrameSamples / (float)Rate;
            var speech = _speechFrames * frameSeconds;
            if (speech < _minSpeechSeconds)
            {
                ResetSpeech();
                return;
            }
            // Keep 0.25 s of the silence at the end, cut the rest.
            var end = _written - (long)(Mathf.Max(0f, _silentFrames * frameSeconds - 0.25f) * Rate);
            var count = (int)(end - _speechStart);
            var samples = new float[count];
            for (var i = 0; i < count; i++)
                samples[i] = _ring[(_speechStart + i) % _ring.Length];
            // diagnosis of an echo (OnEchoIgnored): how long after the patient's last word did the sent piece start?
            var startedAgo = (_written - _speechStart) / (float)Rate;
            _lastSentAfterPatient = _patientStoppedAt < 0f ? -1f : Time.unscaledTime - startedAgo - _patientStoppedAt;
            ResetSpeech();
            var wav = WavUtility.Encode(samples, Rate);
            var seconds = count / (float)Rate;
            Debug.Log($"{LogPrefix}sent {seconds:F1} s of speech (level {Level:0.000}, noise {_noise:0.000}).");
            Current = State.Sending;
            SpeechSent?.Invoke(wav, seconds);
            _ = _npc.SendStudentAudio(wav);
        }

        private void ResetSpeech()
        {
            _speechStart = -1;
            _speechFrames = 0;
            _silentFrames = 0;
            _loudFrames = 0;
        }

        /// <summary>A short text for a hint: what the microphone does now.</summary>
        public string StatusText => Current switch
        {
            State.Off => "Microphone off",
            State.Starting => "The patient is getting ready (the AI is starting), one moment...",
            State.Ended => "Conversation finished",
            State.Waiting => "Wait, the patient is talking...",
            State.Ready => "Listening, just talk",
            State.Hearing => "Hearing you...",
            State.Sending => "The patient is thinking...",
            _ => "",
        };
    }
}
