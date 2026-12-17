using System;
using System.Collections;
using System.Collections.Generic;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Pov;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// shift-handover: the briefing round before the shift. The start computer (AiShiftStartButton) calls
    /// <see cref="Run"/> on the first start of a run:
    /// <list type="number">
    /// <item>Fade, the player stands at the briefing table (seat), with the colleagues (<see cref="_cast"/>).</item>
    /// <item>Tutorial (<see cref="BriefingScript.Steps"/>): a colleague explains a control and why, and waits until the
    /// player has tried it (walk, turn, select the handover sheet, turn a clipboard page, X away and back, speak, Y into
    /// his eyes, Y back); B is only explained.</item>
    /// <item>Handover: the night nurse speaks the lines of the drawn day (from the AI server's meta, spoken with /speak,
    /// fetched during the tutorial), with subtitles; without the server one fallback line.</item>
    /// <item>Fade, the colleagues are gone, the player stands where they pressed Start shift; then the task starts.</item>
    /// </list>
    /// Try again never comes here (the shift is already running). <see cref="ReplayHandover"/> plays the handover again in
    /// the lobby (clipboard button), until the conversation starts.
    /// </summary>
    public class BriefingDirector : MonoBehaviour
    {
        public enum BriefingStage { Idle, Tutorial, Handover, Done }

        private const string LogPrefix = "[Briefing] ";

        /// <summary>Set by the Play mode smoke tests (all but the briefing test): the shift starts without the briefing.</summary>
        public static bool SkipForTests;

        [SerializeField] private BriefingScript _script;

        [Header("Places")]
        [SerializeField] private XROrigin _origin;
        [SerializeField] private ScreenFade _fade;
        [Tooltip("Where the player stands at the table, facing the colleagues (forward).")]
        [SerializeField] private Transform _seat;
        [Tooltip("The colleagues, the night nurse and the handover sheet: only shown during the briefing.")]
        [SerializeField] private GameObject _cast;
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.5f;

        [Header("Voices")]
        [SerializeField] private AudioSource _tutorVoice;
        [SerializeField] private AudioSource _nurseVoice;
        [Tooltip("Replay in the lobby: a voice near the player (2D).")]
        [SerializeField] private AudioSource _lobbyVoice;

        [Header("Parts")]
        [SerializeField] private ColleaguePov _pov;
        [SerializeField] private VoiceActivityTalk _microphone;
        [SerializeField] private ScenarioBriefing _case;
        [SerializeField] private AiNpc _npc;
        [SerializeField] private XRSimpleInteractable _sheet;
        [Tooltip("The clipboard (X takes it / puts it away, the arrows turn the page): the clipboard steps.")]
        [SerializeField] private ProCommVR.Testing.DevClipboard _clipboard;
        [Tooltip("playtest 2026-12-14: the cup the player hands to the colleague next to him (the HandedOver step).")]
        [SerializeField] private ProCommVR.Hospital.BedsideActions.HandOverItem _handOver;
        [TextArea, SerializeField] private string _clipboardAwayHint = "X: take your clipboard";

        [Header("Text")]
        [Tooltip("The subtitle panel, placed in front of the player for every line.")]
        [SerializeField] private GameObject _subtitlePanel;
        [SerializeField] private TMP_Text _subtitle;
        [SerializeField] private TMP_Text _hintBelow;
        [SerializeField] private GameObject _leftHint;
        [SerializeField] private GameObject _rightHint;
        [SerializeField, Min(0.5f)] private float _subtitleDistance = 1.4f;

        [Header("briefing-polish")]
        [Tooltip("Speech bubble above the tutor's head (his lines in the briefing room).")]
        [SerializeField] private SpeechBubble _tutorBubble;
        [Tooltip("Speech bubble above the night nurse's head (the handover in the briefing room).")]
        [SerializeField] private SpeechBubble _nurseBubble;
        [SerializeField] private ControllerButtonHighlight _leftHighlight;
        [SerializeField] private ControllerButtonHighlight _rightHighlight;
        [Header("Skip the tutorial (roadmap 37)")]
        [Tooltip("The sign on the whiteboard (its text from the script's SkipHint), shown during the tutorial only.")]
        [SerializeField] private GameObject _skipHint;
        [Tooltip("Held for the script's SkipHoldSeconds during the tutorial: straight to the handover. K in the editor.")]
        [SerializeField] private InputAction _skipAction = new InputAction("Skip Tutorial", InputActionType.Button,
            "<XRController>{RightHand}/secondaryButton");

        private readonly List<AudioClip> _handoverClips = new List<AudioClip>();
        private AiHandover _handover;
        private bool _handoverFetched;
        private bool _sheetSelected;
        private float _spokeSeconds;
        private bool _spokeByTest;
        private int _clipboardStartPage;
        private bool _clipboardWasAway;
        private bool _replaying;
        private Vector3 _lobbyPosition;
        private Quaternion _lobbyRotation;
        private bool _stepsRunning;
        private bool _skipRequested;
        private float _skipHeld;

        public BriefingStage Stage { get; private set; } = BriefingStage.Idle;
        public bool Played { get; private set; }
        public bool IsRunning => Stage == BriefingStage.Tutorial || Stage == BriefingStage.Handover;
        /// <summary>The id of the tutorial step that runs now ("" outside the tutorial).</summary>
        public string CurrentStepId { get; private set; } = "";
        /// <summary>True while the current step waits for the player (the line was said).</summary>
        public bool IsWaiting { get; private set; }
        /// <summary>The handover lines that were spoken (or shown) last time.</summary>
        public IReadOnlyList<string> HandoverLines => _handover?.lines ?? Array.Empty<string>();
        public int HandoverClipCount => _handoverClips.Count;
        public string SubtitleText => _subtitle != null && _subtitle.gameObject.activeInHierarchy ? _subtitle.text : "";
        public bool IsReplaying => _replaying;
        public BriefingScript Script => _script;
        public ColleaguePov Pov => _pov;
        public Transform Seat => _seat;
        public SpeechBubble TutorBubble => _tutorBubble;
        public SpeechBubble NurseBubble => _nurseBubble;
        public ControllerButtonHighlight LeftHighlight => _leftHighlight;
        public ControllerButtonHighlight RightHighlight => _rightHighlight;
        public ProCommVR.Testing.DevClipboard Clipboard => _clipboard;
        /// <summary>roadmap 37: the tutorial was skipped this time (straight to the handover).</summary>
        public bool TutorialSkipped { get; private set; }
        /// <summary>roadmap 37: the skip sign on the whiteboard is shown (for tests).</summary>
        public bool SkipHintShown => _skipHint != null && _skipHint.activeSelf;
        /// <summary>How long the skip button has been held now (for tests and the sign's progress).</summary>
        public float SkipHeldSeconds => _skipHeld;

        /// <summary>The hint above the left controller ("" when it is hidden). For tests.</summary>
        public string LeftHintText => _leftHint != null && _leftHint.activeSelf
            ? _leftHint.GetComponentInChildren<TMP_Text>(true)?.text ?? "" : "";

        /// <summary>The practice cup of the HandedOver step (null without one).</summary>
        public ProCommVR.Hospital.BedsideActions.HandOverItem HandOver => _handOver;

        /// <summary>True when the next shift start should go through the briefing first.</summary>
        public bool ShouldRun => !SkipForTests && !Played && isActiveAndEnabled && _script != null;

        /// <summary>The replay button: after the briefing, before the conversation starts.</summary>
        public bool CanReplay => Played && !_replaying && !IsRunning && (_npc == null || _npc.ConversationSeconds <= 0f)
                                 && _handover != null && _handover.Present;

        public event Action<BriefingStage> StageChanged;

        private void Awake()
        {
            if (_origin == null)
                _origin = FindAnyObjectByType<XROrigin>();
            if (_npc == null)
                _npc = FindAnyObjectByType<AiNpc>();
            if (_case == null)
                _case = FindAnyObjectByType<ScenarioBriefing>();
            if (_clipboard == null)
                _clipboard = FindAnyObjectByType<ProCommVR.Testing.DevClipboard>();
            if (_microphone == null)
                _microphone = FindAnyObjectByType<VoiceActivityTalk>();
            if (_cast != null)
                _cast.SetActive(false);
            ShowSubtitle(null, null);
            ShowHint(BriefingScript.Hand.None, null);
            ShowSkipHint(false);
            if (_skipAction != null && _skipAction.bindings.Count < 2)
                _skipAction.AddBinding("<Keyboard>/k"); // the editor / Quest Link without a controller in the hand
        }

        private void OnEnable()
        {
            if (_sheet != null)
                _sheet.selectEntered.AddListener(OnSheetSelected);
            _skipAction?.Enable();
        }

        private void OnDisable()
        {
            if (_sheet != null)
                _sheet.selectEntered.RemoveListener(OnSheetSelected);
            _skipAction?.Disable();
        }

        private void Update()
        {
            // roadmap 37: B held during the tutorial steps skips them; the handover always follows.
            if (!_stepsRunning || _skipRequested || _skipAction == null)
            {
                _skipHeld = 0f;
                return;
            }
            _skipHeld = _skipAction.IsPressed() ? _skipHeld + Time.deltaTime : 0f;
            if (_script != null && _skipHeld >= _script.SkipHoldSeconds)
                SkipTutorial();
        }

        /// <summary>
        /// roadmap 37: ends the tutorial at once and goes on with the handover of the night nurse (also for tests). Only
        /// while the tutorial steps run; the handover itself cannot be skipped.
        /// </summary>
        public void SkipTutorial()
        {
            if (!_stepsRunning || _skipRequested)
                return;
            _skipRequested = true;
            Debug.Log(LogPrefix + $"tutorial skipped at step '{CurrentStepId}'.", this);
        }

        private void OnSheetSelected(SelectEnterEventArgs args) => SelectSheet();

        /// <summary>The handover sheet was picked (laser + trigger), also for tests.</summary>
        public void SelectSheet()
        {
            if (CurrentStepId == "" || _sheetSelected)
                return;
            _sheetSelected = true;
            if (_sheet != null)
                _sheet.gameObject.SetActive(false); // "on your clipboard"
        }

        /// <summary>For tests: count as if the microphone heard the player speak.</summary>
        public void NotifySpoke() => _spokeByTest = true;

        /// <summary>Starts the briefing; <paramref name="done"/> is called back in the lobby (then the task starts).</summary>
        public void Run(Action done)
        {
            if (IsRunning)
                return;
            StartCoroutine(Routine(done));
        }

        private IEnumerator Routine(Action done)
        {
            SetStage(BriefingStage.Tutorial);
            FetchHandover();
            var rig = _origin.transform;
            _lobbyPosition = rig.position;
            _lobbyRotation = rig.rotation;

            if (_fade != null)
                yield return _fade.FadeTo(1f, _fadeSeconds);
            if (_cast != null)
                _cast.SetActive(true);
            _sheetSelected = false;
            if (_sheet != null)
                _sheet.gameObject.SetActive(true);
            if (_handOver != null)
                _handOver.ResetAction(); // the practice cup back on the table, locked
            PlaceRigAt(_seat.position, _seat.forward);
            if (_clipboard != null && !_clipboard.IsCarried)
                _clipboard.Take(); // the clipboard steps need it in the hand
            if (_pov != null)
                _pov.DemoTrust = _script.DemoTrust;
            if (_fade != null)
                yield return _fade.FadeTo(0f, _fadeSeconds);
            Debug.Log(LogPrefix + "tutorial started at the briefing table.", this);

            // roadmap 37: the steps run on their own, so holding B can stop them; the handover follows either way.
            TutorialSkipped = false;
            _skipRequested = false;
            _stepsRunning = true;
            ShowSkipHint(true);
            var steps = StartCoroutine(RunSteps());
            while (_stepsRunning && !_skipRequested)
                yield return null;
            ShowSkipHint(false);
            if (_stepsRunning)
            {
                StopCoroutine(steps);
                _stepsRunning = false;
                EndSkippedTutorial();
            }
            CurrentStepId = "";
            if (_pov != null)
            {
                _pov.ForceBack();
                _pov.Armed = false;
            }

            SetStage(BriefingStage.Handover);
            yield return Say(_script.HandoverIntro, _tutorVoice, _script.TutorName);
            yield return PlayHandover(_nurseVoice, _nurseBubble);

            if (_fade != null)
                yield return _fade.FadeTo(1f, _fadeSeconds);
            ShowSubtitle(null, null);
            if (_cast != null)
                _cast.SetActive(false);
            rig.SetPositionAndRotation(_lobbyPosition, _lobbyRotation);
            Physics.SyncTransforms();
            Played = true;
            SetStage(BriefingStage.Done);
            Debug.Log(LogPrefix + $"handover done ({HandoverLines.Count} lines, {_handoverClips.Count} spoken), back in the lobby.", this);
            done?.Invoke();
            if (_fade != null)
                yield return _fade.FadeTo(0f, _fadeSeconds);
        }

        private IEnumerator RunSteps()
        {
            foreach (var step in _script.Steps)
                yield return RunStep(step);
            _stepsRunning = false;
        }

        /// <summary>
        /// roadmap 37: what a skipped tutorial leaves behind is cleaned up: no voice, bubble, subtitle, hint or lit button;
        /// the sheet is on the clipboard (as if picked), the practice cup back on the table. The colleague's eyes are left
        /// right after (ForceBack in Routine).
        /// </summary>
        private void EndSkippedTutorial()
        {
            TutorialSkipped = true;
            IsWaiting = false;
            if (_tutorVoice != null)
                _tutorVoice.Stop();
            if (_tutorBubble != null)
                _tutorBubble.Show(null);
            ShowSubtitle(null, null);
            ShowHint(BriefingScript.Hand.None, null);
            Highlight(BriefingScript.Hand.None, ControllerButtonHighlight.Button.None);
            if (!_sheetSelected)
            {
                _sheetSelected = true;
                if (_sheet != null)
                    _sheet.gameObject.SetActive(false); // "on your clipboard", as when picked
            }
            if (_handOver != null)
                _handOver.ResetAction();
        }

        private void ShowSkipHint(bool shown)
        {
            if (_skipHint == null)
                return;
            if (shown && _script != null)
            {
                var label = _skipHint.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.text = _script.SkipHint;
            }
            _skipHint.SetActive(shown && _script != null && !string.IsNullOrEmpty(_script.SkipHint));
        }

        private IEnumerator RunStep(BriefingScript.Step step)
        {
            CurrentStepId = step.Id ?? "";
            IsWaiting = false;
            if (step.WaitFor == BriefingScript.Condition.PovEntered && _pov != null)
                _pov.Armed = true;
            if (step.WaitFor == BriefingScript.Condition.HandedOver && _handOver != null)
            {
                _handOver.ResetAction();
                _handOver.Unlock();
            }
            ShowHint(step.HintOn, step.Hint);
            Highlight(step.HintOn, step.Button);
            yield return Say(step.Say, _tutorVoice, _script.TutorName);
            if (step.WaitFor == BriefingScript.Condition.None)
            {
                ShowHint(BriefingScript.Hand.None, null);
                Highlight(BriefingScript.Hand.None, ControllerButtonHighlight.Button.None);
                yield break;
            }

            // Where the player starts this step (walk / turn).
            var head = _origin.Camera.transform;
            var startHead = head.position;
            var startYaw = _origin.transform.eulerAngles.y;
            _clipboardStartPage = _clipboard != null ? _clipboard.Page : 0;
            _clipboardWasAway = _clipboard != null && !_clipboard.IsCarried;
            _spokeSeconds = 0f;
            _spokeByTest = false;
            var timeouts = 0;
            var timer = 0f;
            IsWaiting = true;
            ShowHint(step.HintOn, step.Hint);
            Debug.Log(LogPrefix + $"step '{step.Id}' waits for {step.WaitFor}.", this);
            var awayHintShown = false;
            while (!Met(step.WaitFor, startHead, startYaw))
            {
                timer += Time.deltaTime;
                // playtest 2026-12-14: turning a page needs the clipboard in the hand; if it is away, say how to take it
                if (step.WaitFor == BriefingScript.Condition.ClipboardPage && _clipboard != null
                    && awayHintShown == _clipboard.IsCarried)
                {
                    awayHintShown = !_clipboard.IsCarried;
                    ShowHint(awayHintShown ? BriefingScript.Hand.Left : step.HintOn, awayHintShown ? _clipboardAwayHint : step.Hint);
                    Highlight(awayHintShown ? BriefingScript.Hand.Left : step.HintOn,
                        awayHintShown ? ControllerButtonHighlight.Button.Primary : step.Button);
                }
                if (step.WaitFor == BriefingScript.Condition.Spoke && !AnyVoicePlaying() && _microphone != null
                    && _microphone.Level > _microphone.Threshold)
                    _spokeSeconds += Time.deltaTime;
                if (timer >= step.TimeoutSeconds && !AnyVoicePlaying() && !(_pov != null && _pov.IsBusy))
                {
                    timer = 0f;
                    timeouts++;
                    if (step.GiveUpAfter > 0 && timeouts >= step.GiveUpAfter)
                    {
                        Debug.LogWarning(LogPrefix + $"step '{step.Id}': gave up after {timeouts} timeouts.", this);
                        IsWaiting = false;
                        ShowHint(BriefingScript.Hand.None, null);
                        Highlight(BriefingScript.Hand.None, ControllerButtonHighlight.Button.None);
                        yield return Say(step.GiveUp, _tutorVoice, _script.TutorName);
                        yield break;
                    }
                    HighlightFor(step.HintOn)?.Pulse();
                    if (step.Repeat.Present)
                        yield return Say(step.Repeat, _tutorVoice, _script.TutorName);
                }
                yield return null;
            }
            IsWaiting = false;
            ShowHint(BriefingScript.Hand.None, null);
            Highlight(BriefingScript.Hand.None, ControllerButtonHighlight.Button.None);
            if (step.WaitFor == BriefingScript.Condition.PovEntered)
            {
                // In his eyes: his thought first (italic), then what the player sees.
                while (_pov != null && _pov.IsBusy)
                    yield return null;
                yield return Say(_script.ColleagueThought, _tutorVoice, _script.TutorName, thought: true);
                yield return Say(_script.InView, _tutorVoice, _script.TutorName);
            }
            if (step.WaitFor == BriefingScript.Condition.PovLeft && _pov != null)
                _pov.Armed = false;
            yield return Say(step.Done, _tutorVoice, _script.TutorName);
        }

        private bool Met(BriefingScript.Condition condition, Vector3 startHead, float startYaw)
        {
            switch (condition)
            {
                case BriefingScript.Condition.Moved:
                    var head = _origin.Camera.transform;
                    var moved = head.position - startHead;
                    moved.y = 0f;
                    return moved.magnitude >= _script.MoveDistance;
                case BriefingScript.Condition.Turned:
                    return Mathf.Abs(Mathf.DeltaAngle(startYaw, _origin.transform.eulerAngles.y)) >= _script.TurnDegrees;
                case BriefingScript.Condition.ClipboardPage:
                    return _clipboard == null || _clipboard.Page != _clipboardStartPage;
                case BriefingScript.Condition.ClipboardCarry:
                    if (_clipboard == null)
                        return true;
                    if (!_clipboard.IsCarried)
                        _clipboardWasAway = true;
                    return _clipboardWasAway && _clipboard.IsCarried;
                case BriefingScript.Condition.SelectedSheet:
                    return _sheetSelected;
                case BriefingScript.Condition.HandedOver:
                    return _handOver == null || _handOver.IsDone;
                case BriefingScript.Condition.Spoke:
                    return _spokeByTest || _spokeSeconds >= _script.SpeechSeconds;
                case BriefingScript.Condition.PovEntered:
                    return _pov == null || (_pov.IsInside && !_pov.IsBusy);
                case BriefingScript.Condition.PovLeft:
                    return _pov == null || (!_pov.IsInside && !_pov.IsBusy);
                default:
                    return true;
            }
        }

        /// <summary>Plays the handover again where the player stands (the clipboard button in the lobby).</summary>
        public void ReplayHandover()
        {
            if (!CanReplay)
                return;
            StartCoroutine(Replay());
        }

        private IEnumerator Replay()
        {
            _replaying = true;
            yield return PlayHandover(_lobbyVoice != null ? _lobbyVoice : _nurseVoice, null); // in front of the player
            ShowSubtitle(null, null);
            _replaying = false;
        }

        private IEnumerator PlayHandover(AudioSource voice, SpeechBubble bubble)
        {
            // Wait for the day's handover (the server may still be starting), at most a little while.
            var until = Time.realtimeSinceStartup + 20f;
            while (!_handoverFetched && Time.realtimeSinceStartup < until)
                yield return null;
            var speaker = _handover != null && !string.IsNullOrEmpty(_handover.speaker)
                ? $"{_script.NightNurseName} ({_handover.speaker.ToLowerInvariant()})" : _script.NightNurseName;
            if (_handover == null || !_handover.Present)
            {
                Debug.LogWarning(LogPrefix + "no handover from the AI server: the fallback line.", this);
                yield return Say(_script.HandoverFallback, voice, _script.NightNurseName, bubble: bubble);
                yield break;
            }
            for (var i = 0; i < _handover.lines.Length; i++)
            {
                var clip = i < _handoverClips.Count ? _handoverClips[i] : null;
                yield return Say(new BriefingScript.Line { Text = _handover.lines[i], Clip = clip }, voice, speaker, bubble: bubble);
                yield return new WaitForSeconds(_script.PauseBetweenLines);
            }
        }

        /// <summary>Gets the day's handover from the lobby meta and lets the server speak every line (in the background).</summary>
        private async void FetchHandover()
        {
            _handoverFetched = false;
            _handoverClips.Clear();
            try
            {
                var until = Time.realtimeSinceStartup + 60f;
                while ((_case == null || !_case.IsLoaded) && Time.realtimeSinceStartup < until)
                    await Awaitable.WaitForSecondsAsync(0.25f);
                if (this == null)
                    return;
                _handover = _case != null ? _case.Meta?.handover : null;
                if (_handover == null || !_handover.Present || _npc == null || _npc.Settings == null)
                    return;
                var client = new AiTalkClient(_npc.Settings, _npc.ScenarioId);
                foreach (var line in _handover.lines)
                {
                    var clip = await client.Speak(line, _handover.voice,
                        _handover.length_scale > 0f ? _handover.length_scale : 1f);
                    if (this == null)
                        return;
                    _handoverClips.Add(clip);
                }
            }
            finally
            {
                if (this != null)
                    _handoverFetched = true;
            }
        }

        private IEnumerator Say(BriefingScript.Line line, AudioSource voice, string speaker, bool thought = false,
            SpeechBubble bubble = null, bool useTutorBubble = true)
        {
            if (line == null || !line.Present)
                yield break;
            // briefing-polish: in the briefing room a spoken line floats above the speaker; the colleague's thought, the
            // lines while the player looks through the tutor's eyes and the replay in the lobby stay in front.
            if (bubble == null && useTutorBubble && voice == _tutorVoice)
                bubble = _tutorBubble;
            if (thought || (_pov != null && _pov.IsInside) || bubble == null || !bubble.isActiveAndEnabled)
            {
                yield return SayInFront(line, voice, speaker, thought);
                yield break;
            }
            var parts = SplitForBubble(line.Text ?? "", _script.BubbleMaxChars);
            float total;
            if (line.Clip != null && voice != null)
            {
                voice.clip = line.Clip;
                voice.Play();
                total = line.Clip.length;
            }
            else
            {
                total = Mathf.Max(2f, (line.Text ?? "").Length * _script.SubtitleSecondsPerChar);
            }
            var chars = Mathf.Max(1, (line.Text ?? "").Length);
            foreach (var part in parts)
            {
                bubble.Show(part);
                var seconds = total * part.Length / chars;
                for (var t = 0f; t < seconds; t += Time.deltaTime)
                    yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            bubble.Show(null);
        }

        /// <summary>The line in parts of at most <paramref name="max"/> characters, cut after a sentence or a comma.</summary>
        public static List<string> SplitForBubble(string text, int max)
        {
            var parts = new List<string>();
            text = (text ?? "").Trim();
            if (text.Length <= max)
            {
                if (text.Length > 0)
                    parts.Add(text);
                return parts;
            }
            var pieces = new List<string>();
            var start = 0;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var end = (c == '.' || c == '?' || c == '!' || c == ',' || c == ':') && (i + 1 == text.Length || text[i + 1] == ' ');
                if (end)
                {
                    pieces.Add(text.Substring(start, i + 1 - start).Trim());
                    start = i + 1;
                }
            }
            if (start < text.Length)
                pieces.Add(text.Substring(start).Trim());
            var current = "";
            foreach (var piece in pieces)
            {
                if (current.Length > 0 && current.Length + 1 + piece.Length > max)
                {
                    parts.Add(current);
                    current = piece;
                }
                else
                {
                    current = current.Length == 0 ? piece : current + " " + piece;
                }
            }
            if (current.Length > 0)
                parts.Add(current);
            return parts;
        }

        private IEnumerator SayInFront(BriefingScript.Line line, AudioSource voice, string speaker, bool thought)
        {
            ShowSubtitle(speaker, thought ? $"<i>{line.Text}</i>" : line.Text);
            float seconds;
            if (line.Clip != null && voice != null)
            {
                voice.clip = line.Clip;
                voice.Play();
                seconds = line.Clip.length;
            }
            else
            {
                seconds = Mathf.Max(2f, (line.Text ?? "").Length * _script.SubtitleSecondsPerChar);
            }
            for (var t = 0f; t < seconds; t += Time.deltaTime)
                yield return null;
            yield return new WaitForSeconds(0.25f);
            ShowSubtitle(null, null);
        }

        private bool AnyVoicePlaying() =>
            (_tutorVoice != null && _tutorVoice.isPlaying) || (_nurseVoice != null && _nurseVoice.isPlaying)
            || (_lobbyVoice != null && _lobbyVoice.isPlaying);

        private void ShowSubtitle(string speaker, string text)
        {
            var shown = !string.IsNullOrEmpty(text);
            if (_subtitle != null)
            {
                if (shown)
                    _subtitle.text = string.IsNullOrEmpty(speaker) ? text : $"<b>{speaker}:</b> {text}";
                _subtitle.gameObject.SetActive(shown);
            }
            if (shown)
                PlacePanel();
            UpdatePanel();
        }

        private void ShowHint(BriefingScript.Hand hand, string text)
        {
            var has = !string.IsNullOrEmpty(text);
            SetHint(_leftHint, has && hand == BriefingScript.Hand.Left ? text : null);
            SetHint(_rightHint, has && hand == BriefingScript.Hand.Right ? text : null);
            // playtest 2026-12-13: the hint above the controller is enough; the same text in the panel in front of the
            // player ended up in the table. The panel only shows a hint that has no controller to show it.
            var onController = (hand == BriefingScript.Hand.Left && _leftHint != null)
                               || (hand == BriefingScript.Hand.Right && _rightHint != null);
            var below = has && !onController;
            if (_hintBelow != null)
            {
                _hintBelow.text = below ? $"<b>{text}</b>" : "";
                _hintBelow.gameObject.SetActive(below);
            }
            if (below && (_subtitle == null || !_subtitle.gameObject.activeSelf))
                PlacePanel();
            UpdatePanel();
        }

        private void UpdatePanel()
        {
            if (_subtitlePanel == null)
                return;
            var on = (_subtitle != null && _subtitle.gameObject.activeSelf)
                     || (_hintBelow != null && _hintBelow.gameObject.activeSelf);
            _subtitlePanel.SetActive(on);
        }

        /// <summary>The panel in front of the player's eyes, level, a bit below the eye line.</summary>
        private void PlacePanel()
        {
            if (_subtitlePanel == null || _origin == null || _origin.Camera == null)
                return;
            var head = _origin.Camera.transform;
            var forward = head.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            _subtitlePanel.transform.SetPositionAndRotation(head.position + forward * _subtitleDistance + Vector3.up * -0.3f,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private ControllerButtonHighlight HighlightFor(BriefingScript.Hand hand) =>
            hand == BriefingScript.Hand.Left ? _leftHighlight : hand == BriefingScript.Hand.Right ? _rightHighlight : null;

        /// <summary>briefing-polish: lights up the step's button on its controller (and vibrates); None turns both off.</summary>
        private void Highlight(BriefingScript.Hand hand, ControllerButtonHighlight.Button button)
        {
            if (_leftHighlight != null && (hand != BriefingScript.Hand.Left || button == ControllerButtonHighlight.Button.None))
                _leftHighlight.Hide();
            if (_rightHighlight != null && (hand != BriefingScript.Hand.Right || button == ControllerButtonHighlight.Button.None))
                _rightHighlight.Hide();
            if (button != ControllerButtonHighlight.Button.None)
                HighlightFor(hand)?.Show(button);
        }

        private static void SetHint(GameObject hint, string text)
        {
            if (hint == null)
                return;
            hint.SetActive(!string.IsNullOrEmpty(text));
            var label = hint.GetComponentInChildren<TMP_Text>(true);
            if (label != null && text != null)
                label.text = text;
        }

        /// <summary>Puts the rig so the camera stands above <paramref name="position"/> (floor level), facing forward.</summary>
        private void PlaceRigAt(Vector3 position, Vector3 forward)
        {
            forward.y = 0f;
            _origin.MatchOriginUpCameraForward(Vector3.up, forward.normalized);
            var rig = _origin.transform;
            var camera = _origin.Camera.transform.position;
            rig.position += new Vector3(position.x - camera.x, 0f, position.z - camera.z);
            rig.position = new Vector3(rig.position.x, position.y, rig.position.z);
            Physics.SyncTransforms();
        }

        private void SetStage(BriefingStage stage)
        {
            Stage = stage;
            StageChanged?.Invoke(stage);
        }
    }
}
