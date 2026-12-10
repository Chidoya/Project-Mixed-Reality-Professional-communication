using System.Collections;
using System.Collections.Generic;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Pov;
using ProCommVR.Scenarios;
using TMPro;
using UnityEngine;

namespace ProCommVR.Hospital.PatientPov
{
    /// <summary>
    /// When the player steps into the patient's head (PovChanged(Patient)), the patient whispers one thought for his
    /// dominant emotion, after the fade: 2D, a little quieter than the dialogue, with an italic subtitle under the emotion
    /// HUD that fades after the clip. Each thought plays at most once per conversation (a new conversation or a new day
    /// resets it). patient-view-follows-day: the thought belongs to the hidden worry of the day (<see cref="PatientDayState"/>).
    /// <para>
    /// pov-thoughts-explain: with the AI conversation (an <see cref="AiNpc"/> in the scene and reactions/needs in the
    /// lines) a visit plays up to two thoughts instead: a reaction to the student's last sentence (its labels, a mistake
    /// first; skipped without a new turn since the previous visit), then what he misses now (per worry and phase; not
    /// again in the same phase, unless the reaction was a mistake). No thought per emotion there.
    /// </para>
    /// </summary>
    public class InnerVoice : MonoBehaviour
    {
        [SerializeField] private EmotionHolder _holder;
        [SerializeField] private PovController _pov;
        [SerializeField] private InnerVoiceLines _lines;
        [SerializeField] private AudioSource _source;
        [Tooltip("The scenario whose day decides the thoughts (PatientDayState).")]
        [SerializeField] private string _scenarioId = "disappointed_patient";
        [Tooltip("pov-thoughts-explain: the AI patient whose turns the thoughts react to (found in the scene when empty).")]
        [SerializeField] private AiNpc _npc;

        [Header("Subtitle")]
        [SerializeField] private CanvasGroup _subtitle;
        [SerializeField] private TMP_Text _subtitleText;
        [Tooltip("The emotion HUD the subtitle hangs under (it follows it). Empty: in front of the camera.")]
        [SerializeField] private Transform _hud;
        [SerializeField] private Vector3 _offsetFromHud = new Vector3(0f, -0.24f, 0f);
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.4f;

        private readonly bool[] _played = new bool[4];
        private bool _needPlayed; // handover-gives-context: the need of the day is the first thought, once
        private ScenarioPresenter _presenter;
        private Coroutine _routine;

        // pov-thoughts-explain: what the conversation did since the last visit
        private readonly List<string> _lastLabels = new List<string>();
        private int _turns;
        private int _turnsSeen;
        private string _phase = "";
        private string _lastNeedPhase;

        public int PlayedCount { get; private set; }
        public InnerVoiceLines.Line LastLine { get; private set; }
        /// <summary>pov-thoughts-explain: the reaction and the need of the last visit (null when not played).</summary>
        public InnerVoiceLines.Line LastReaction { get; private set; }
        public InnerVoiceLines.Line LastNeed { get; private set; }
        /// <summary>True when the thoughts follow the AI conversation (reaction + need) instead of the emotion.</summary>
        public bool FollowsConversation => _npc != null && _lines != null && _lines.HasConversationThoughts;
        public string Phase => _phase;
        public bool IsSpeaking => _source != null && _source.isPlaying;
        public bool SubtitleShown => _subtitle != null && _subtitle.alpha > 0.01f;

        private void Awake()
        {
            if (_npc == null)
                _npc = FindAnyObjectByType<AiNpc>();
            if (_subtitle != null)
            {
                _subtitle.alpha = 0f;
                _subtitle.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_pov != null)
                _pov.PovChanged += OnPovChanged;
            _presenter = _holder != null ? _holder.Presenter : null;
            if (_presenter != null)
                _presenter.ScenarioStarted += OnScenarioStarted;
            PatientDayState.DayChanged += OnDayChanged;
            if (_npc != null)
            {
                _npc.TurnApplied += ApplyTurn;
                _npc.ConversationStarting += ResetConversation;
            }
        }

        private void OnDayChanged(string scenarioId, AiDay day)
        {
            if (scenarioId == _scenarioId)
                OnScenarioStarted(null);
        }

        /// <summary>The worry of the current day ("" without a day).</summary>
        public string Worry => PatientDayState.Get(_scenarioId)?.Worry ?? "";

        private void OnDisable()
        {
            if (_pov != null)
                _pov.PovChanged -= OnPovChanged;
            if (_presenter != null)
                _presenter.ScenarioStarted -= OnScenarioStarted;
            PatientDayState.DayChanged -= OnDayChanged;
            if (_npc != null)
            {
                _npc.TurnApplied -= ApplyTurn;
                _npc.ConversationStarting -= ResetConversation;
            }
            StopThought();
        }

        private void OnScenarioStarted(Scenario scenario)
        {
            for (var i = 0; i < _played.Length; i++)
                _played[i] = false;
            _needPlayed = false;
            ResetConversation();
        }

        /// <summary>pov-thoughts-explain: a new conversation (or day): no turns, no need heard yet.</summary>
        public void ResetConversation()
        {
            _lastLabels.Clear();
            _turns = _turnsSeen = 0;
            _phase = "";
            _lastNeedPhase = null;
        }

        /// <summary>
        /// pov-thoughts-explain: remember what the last turn did. Only a sentence of the student counts as a turn (not the
        /// opening, not a local fallback); the phase is taken from every turn. Public for tests.
        /// </summary>
        public void ApplyTurn(AiTurn turn)
        {
            if (turn == null || turn.localFallback)
                return;
            if (!string.IsNullOrEmpty(turn.phase))
                _phase = turn.phase;
            if (string.IsNullOrEmpty(turn.transcript))
                return;
            _turns++;
            _lastLabels.Clear();
            if (turn.labels != null)
                _lastLabels.AddRange(turn.labels);
            if (turn.@unsafe)
                _lastLabels.Add("unsafe");
        }

        /// <summary>
        /// pov-thoughts-explain: the reaction and the need the next visit plays (either can be null), without playing them.
        /// </summary>
        public (InnerVoiceLines.Reaction reaction, InnerVoiceLines.Line need) NextThoughts()
        {
            if (_lines == null)
                return (null, null);
            var reaction = _turns > _turnsSeen ? _lines.GetReaction(_lastLabels) : null;
            var need = _lines.GetNeed(Worry, _phase);
            var phase = string.IsNullOrEmpty(_phase) ? InnerVoiceLines.FirstPhase : _phase;
            if (need != null && phase == _lastNeedPhase && !(reaction != null && _lines.IsMistake(reaction.Label)))
                need = null;
            return (reaction, need);
        }

        /// <summary>pov-thoughts-explain: marks the thoughts as heard (what the visit does when it plays them).</summary>
        private void MarkHeard(InnerVoiceLines.Reaction reaction, InnerVoiceLines.Line need)
        {
            _turnsSeen = _turns;
            LastReaction = reaction?.Line;
            LastNeed = need;
            if (need != null)
                _lastNeedPhase = string.IsNullOrEmpty(_phase) ? InnerVoiceLines.FirstPhase : _phase;
            if (reaction != null || need != null)
            {
                PlayedCount++;
                LastLine = need ?? reaction.Line;
            }
        }

        /// <summary>
        /// The thought the next entry plays: handover-gives-context: first what he needs for the day's worry (once per
        /// conversation), then one thought per emotion not heard yet. Null when there is nothing new to say.
        /// </summary>
        public InnerVoiceLines.Line NextLine(Emotion? dominant)
        {
            if (_lines == null)
                return null;
            var need = _needPlayed ? null : _lines.GetNeed(Worry);
            if (need != null)
                return need;
            if (!dominant.HasValue || _played[(int)dominant.Value])
                return null;
            return _lines.Get(dominant.Value, Worry);
        }

        private void OnPovChanged(PovMode mode)
        {
            StopThought();
            if (mode == PovMode.Patient)
                _routine = StartCoroutine(Think());
        }

        private IEnumerator Think()
        {
            while (_pov.IsSwitching)
                yield return null;
            var delay = _lines != null ? _lines.Delay : 0.4f;
            for (var t = 0f; t < delay; t += Time.deltaTime)
                yield return null;
            if (_pov.Mode != PovMode.Patient || _lines == null)
                yield break;
            if (FollowsConversation)
            {
                var (reaction, need) = NextThoughts();
                MarkHeard(reaction, need);
                var lines = new List<InnerVoiceLines.Line>();
                if (reaction != null)
                    lines.Add(reaction.Line);
                if (need != null)
                    lines.Add(need);
                if (lines.Count > 0)
                    yield return Play(lines);
                _routine = null;
                yield break;
            }
            if (_holder == null)
                yield break;
            var line = NextLine(_holder.Dominant);
            if (line == null)
                yield break;
            if (line == _lines.GetNeed(Worry))
                _needPlayed = true;
            else
                _played[(int)line.Emotion] = true;
            PlayedCount++;
            LastLine = line;
            yield return Play(new List<InnerVoiceLines.Line> { line });
            _routine = null;
        }

        /// <summary>Whispers the lines one after the other (gap between), the subtitle shows the one that is heard.</summary>
        private IEnumerator Play(List<InnerVoiceLines.Line> lines)
        {
            var faded = false;
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var length = 2.5f;
                if (_source != null && line.Clip != null)
                {
                    _source.clip = line.Clip;
                    _source.volume = _lines.Volume;
                    _source.Play();
                    length = line.Clip.length;
                }
                if (_subtitle != null)
                {
                    _subtitleText.SetText(line.Text);
                    _subtitle.gameObject.SetActive(true);
                    if (!faded)
                    {
                        for (var t = 0f; t < _fadeSeconds; t += Time.deltaTime)
                        {
                            _subtitle.alpha = t / _fadeSeconds;
                            yield return null;
                        }
                        faded = true;
                    }
                    _subtitle.alpha = 1f;
                }
                var hold = i < lines.Count - 1 ? _lines.Gap : _lines.SubtitleHold;
                for (var t = 0f; t < length + hold; t += Time.deltaTime)
                    yield return null;
            }
            if (_subtitle != null)
            {
                for (var t = 0f; t < _fadeSeconds; t += Time.deltaTime)
                {
                    _subtitle.alpha = 1f - t / _fadeSeconds;
                    yield return null;
                }
                _subtitle.alpha = 0f;
                _subtitle.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_subtitle == null || !_subtitle.gameObject.activeSelf)
                return;
            // Follow the HUD (it eases after the head), just under it.
            var t = _subtitle.transform;
            if (_hud != null)
                t.SetPositionAndRotation(_hud.position + _hud.rotation * _offsetFromHud, _hud.rotation);
            else if (Camera.main != null)
            {
                var cam = Camera.main.transform;
                var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                t.SetPositionAndRotation(cam.position + forward * 1.6f - Vector3.up * 0.35f, Quaternion.LookRotation(forward));
            }
        }

        private void StopThought()
        {
            if (_routine != null)
                StopCoroutine(_routine);
            _routine = null;
            if (_source != null && _source.isPlaying)
                _source.Stop();
            if (_subtitle != null)
            {
                _subtitle.alpha = 0f;
                _subtitle.gameObject.SetActive(false);
            }
        }
    }
}
