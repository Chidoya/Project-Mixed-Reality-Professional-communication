using System.Collections;
using System.Linq;
using ProCommVR.Hospital.BedsideActions;
using ProCommVR.Hospital.Face;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-reacts-more (roadmap 6): the AI patient reacts more to the player and to the day, without new animations.
    /// <list type="bullet">
    /// <item><b>How the nurse finds him</b> (the "start" of the day): asleep (eyes closed, head still), on the phone (a
    /// phone in his hand), trying to get up (sitting on the edge of his bed), crying (crying face) or just lying. It stays
    /// like that until his opening line; then he wakes up, puts the phone away or wipes his tears. Trying to get up, he only
    /// lies back once the nurse asks him to stay in bed or helps him back (label kept_him_safe).</item>
    /// <item><b>His look</b>: asleep his head stays still, on the phone or crying he looks away, until his opening line.
    /// Otherwise his gaze follows his emotion (EmotionFaceDriver: sad looks at the window, angry stares, afraid glances at the
    /// door).</item>
    /// <item><b>Listening</b>: while the student speaks (the open microphone hears speech) and he trusts the nurse
    /// (trust from <see cref="_nodTrust"/>), he nods slowly.</item>
    /// <item><b>The nurse's body language</b>, sent once per conversation to the AI server as an event (scenario JSON
    /// "events", logged for the debrief): the nurse comes down to his eye level (sits or crouches close to the bed), or
    /// walks away in the middle of the conversation.</item>
    /// </list>
    /// Built by PatientPresenceSetup (Liam) in room 1A of Prototype1. Every number is an inspector field.
    /// </summary>
    public class PatientPresence : MonoBehaviour
    {
        [SerializeField] private AiNpc _npc;
        [SerializeField] private SitUpAction _sitUp;
        [Tooltip("phone-on-nightstand (roadmap 50): his phone, which lies on the nightstand (a HandOverItem of the bedside " +
                 "actions). Borrowed into his hand while he is on the phone (start on_phone), back on the nightstand after it.")]
        [SerializeField] private GameObject _phone;
        [Tooltip("His hand that holds the phone during the on_phone start.")]
        [SerializeField] private Transform _phoneHand;
        [SerializeField] private Vector3 _phoneInHandPosition = new(0f, 0.07f, 0.03f);
        [SerializeField] private Vector3 _phoneInHandEuler = new(0f, 0f, 90f);
        [Tooltip("The player's head. Empty = Camera.main.")]
        [SerializeField] private Transform _playerHead;

        [Header("Listening")]
        [SerializeField, Range(0, 100)] private int _nodTrust = 55;

        [Header("Eye level (event nurse_at_eye_level)")]
        [SerializeField] private string _eyeLevelEvent = "nurse_at_eye_level";
        [Tooltip("The player's head at most this high above the floor (sitting on the chair, crouching).")]
        [SerializeField] private float _eyeLevelHeight = 1.3f;
        [Tooltip("And at most this far from his head (horizontally).")]
        [SerializeField] private float _eyeLevelDistance = 1.8f;
        [SerializeField] private float _eyeLevelSeconds = 1.5f;

        [Header("Walking away (event nurse_walked_away)")]
        [SerializeField] private string _walkedAwayEvent = "nurse_walked_away";
        [SerializeField] private float _walkAwayDistance = 4.5f;
        [SerializeField] private float _walkAwaySeconds = 4f;

        [Header("Safety (start getting_up)")]
        [SerializeField] private string _safetyLabel = "kept_him_safe";

        private float _eyeLevelTime, _awayTime;
        private bool _eyeLevelSent, _walkedAwaySent;
        private string _start = "";
        private bool _startActive;
        private bool _sittingFromStart;
        private bool _gazeChanged;
        private Transform _phoneHome;
        private Vector3 _phoneLocalPosition;
        private Quaternion _phoneLocalRotation;
        private Vector3 _phoneLocalScale;
        private bool _phoneInHand;
        private ProCommVR.AiTalk.VoiceActivityTalk _voice;

        /// <summary>The start of the day being shown ("" before a day is known).</summary>
        public string StartSituation => _start;
        /// <summary>True until his opening line: he is still found as the start says.</summary>
        public bool StartActive => _startActive;
        public bool SittingFromStart => _sittingFromStart;
        /// <summary>Events sent this conversation (for tests).</summary>
        public bool EyeLevelSent => _eyeLevelSent;
        public bool WalkedAwaySent => _walkedAwaySent;
        public GameObject Phone => _phone;

        public Transform PhoneHand => _phoneHand;

        public void Configure(AiNpc npc, SitUpAction sitUp, GameObject phone, Transform phoneHand)
        {
            _npc = npc;
            _sitUp = sitUp;
            _phone = phone;
            _phoneHand = phoneHand;
        }

        private void Awake()
        {
            if (_phone != null)
            {
                // Its place on the nightstand (the bedside actions put it back there too: HandOverItem.ResetAction).
                _phoneHome = _phone.transform.parent;
                _phoneLocalPosition = _phone.transform.localPosition;
                _phoneLocalRotation = _phone.transform.localRotation;
                _phoneLocalScale = _phone.transform.localScale;
            }
        }

        private void OnEnable()
        {
            PatientDayState.DayChanged += OnDayChanged;
            if (_npc == null)
                return;
            _npc.ConversationStarting += OnConversationStarting;
            _npc.TurnApplied += OnTurn;
        }

        private void OnDisable()
        {
            PatientDayState.DayChanged -= OnDayChanged;
            if (_npc == null)
                return;
            _npc.ConversationStarting -= OnConversationStarting;
            _npc.TurnApplied -= OnTurn;
        }

        private void Start()
        {
            _voice = FindAnyObjectByType<ProCommVR.AiTalk.VoiceActivityTalk>(FindObjectsInactive.Include);
            var day = _npc != null ? PatientDayState.Get(_npc.ScenarioId) : null;
            if (day != null)
                ApplyStart(day);
        }

        private void OnDayChanged(string scenarioId, AiDay day)
        {
            if (_npc != null && scenarioId == _npc.ScenarioId)
                ApplyStart(day);
        }

        private void OnConversationStarting()
        {
            _eyeLevelSent = _walkedAwaySent = false;
            _eyeLevelTime = _awayTime = 0f;
            // The bedside actions put him back as he lay when a conversation starts. Found trying to get up (and his opening
            // line still to come), he sits up again right after that. On Try again the new day follows with DayChanged.
            if (_startActive && _start == "getting_up" && _sitUp != null)
                StartCoroutine(SitAgain());
            else
                _sittingFromStart = false;
            // phone-on-nightstand: the bedside actions put his phone back on the nightstand; still on the phone, he takes it
            // again right after that.
            if (_startActive && _start == "on_phone")
                StartCoroutine(PhoneAgain());
        }

        private IEnumerator PhoneAgain()
        {
            yield return null;
            if (_startActive && _start == "on_phone")
                ShowPhoneInHand(true);
        }

        private IEnumerator SitAgain()
        {
            yield return null;
            if (!_sitUp.IsSitting)
                _sitUp.SitWithoutAction();
            _sittingFromStart = true;
        }

        // ---- How the nurse finds him ------------------------------------------------------------------------------------

        /// <summary>Shows the start of the day (before his opening line). Public for tests.</summary>
        public void ApplyStart(AiDay day)
        {
            EndStart(keepSitting: false);
            _start = day?.start ?? "";
            _startActive = true;
            var face = _npc != null ? _npc.Face : null;
            var look = _npc != null ? _npc.HeadLook : null;
            var driver = _npc != null ? _npc.GetComponentInChildren<ProCommVR.Hospital.PatientPov.EmotionFaceDriver>() : null;
            if (driver != null)
                driver.GazeSuspended = _start == "asleep" || _start == "on_phone" || _start == "crying";
            switch (_start)
            {
                case "asleep":
                    if (face != null)
                        face.EyesClosed = true;
                    SetLook(look, HeadLookAt.LookMode.LookAtPlayer, 0f);
                    break;
                case "on_phone":
                    ShowPhoneInHand(true);
                    SetLook(look, HeadLookAt.LookMode.AvoidGaze, 1f);
                    break;
                case "getting_up":
                    if (_sitUp != null && !_sitUp.IsSitting)
                    {
                        _sitUp.SitWithoutAction();
                        _sittingFromStart = true;
                    }
                    SetLook(look, HeadLookAt.LookMode.LookAtPlayer, 1f);
                    break;
                case "crying":
                    if (face != null)
                        face.SetExpression(FaceExpression.Crying, 1f, 0.5f);
                    SetLook(look, HeadLookAt.LookMode.AvoidGaze, 1f);
                    break;
                default:
                    break; // lying: his gaze follows his emotion (EmotionFaceDriver) or looks at the nurse
            }
        }

        /// <summary>His opening line: he wakes up, ends the call, the conversation takes over his look and face.</summary>
        private void EndStart(bool keepSitting)
        {
            if (!_startActive)
                return;
            _startActive = false;
            var face = _npc != null ? _npc.Face : null;
            if (face != null)
                face.EyesClosed = false;
            ShowPhoneInHand(false);
            var driver = _npc != null ? _npc.GetComponentInChildren<ProCommVR.Hospital.PatientPov.EmotionFaceDriver>() : null;
            if (driver != null)
                driver.GazeSuspended = false;
            if (_gazeChanged && _npc != null && _npc.HeadLook != null)
            {
                _npc.HeadLook.Mode = HeadLookAt.LookMode.LookAtPlayer;
                _npc.HeadLook.Weight = 1f;
            }
            _gazeChanged = false;
            if (!keepSitting && _sittingFromStart && _sitUp != null)
            {
                _sitUp.LieBack();
                _sittingFromStart = false;
            }
        }

        private void SetLook(HeadLookAt look, HeadLookAt.LookMode mode, float weight)
        {
            if (look == null)
                return;
            look.Mode = mode;
            look.Weight = weight;
            _gazeChanged = true;
        }

        /// <summary>
        /// phone-on-nightstand: on the phone, the phone is in his hand (its real size, the rig's bones are scaled); else it
        /// lies on the nightstand. Only moves it back when this start took it, so a phone he was handed stays with him.
        /// </summary>
        private void ShowPhoneInHand(bool inHand)
        {
            if (_phone == null)
                return;
            _phone.SetActive(true);
            if (inHand)
            {
                if (_phoneHand == null)
                    return;
                var size = _phone.transform.lossyScale;
                _phone.transform.SetParent(_phoneHand, false);
                _phone.transform.localPosition = _phoneInHandPosition;
                _phone.transform.localRotation = Quaternion.Euler(_phoneInHandEuler);
                var hand = _phoneHand.lossyScale;
                _phone.transform.localScale = new Vector3(size.x / Mathf.Max(hand.x, 1e-4f), size.y / Mathf.Max(hand.y, 1e-4f),
                    size.z / Mathf.Max(hand.z, 1e-4f));
                _phoneInHand = true;
                return;
            }
            if (!_phoneInHand)
                return;
            _phoneInHand = false;
            _phone.transform.SetParent(_phoneHome, false);
            _phone.transform.localPosition = _phoneLocalPosition;
            _phone.transform.localRotation = _phoneLocalRotation;
            _phone.transform.localScale = _phoneLocalScale;
        }

        // ---- Turns -----------------------------------------------------------------------------------------------------

        private void OnTurn(AiTurn turn)
        {
            if (turn == null)
                return;
            if (_startActive)
                EndStart(keepSitting: true); // the opening line: awake, call ended; sitting on the edge he stays sitting
            // Trying to get up: the nurse asked him to stay in bed or helped him back, so he lies down again.
            if (_sittingFromStart && turn.labels != null && turn.labels.Contains(_safetyLabel) && _sitUp != null)
            {
                Debug.Log("[PatientPresence] the nurse kept him safe: he lies back down.", this);
                _sitUp.LieBack();
                _sittingFromStart = false;
            }
        }

        // ---- The player --------------------------------------------------------------------------------------------------

        private void Update()
        {
            if (_npc == null)
                return;
            var talking = _npc.ConversationSeconds > 0f && !_npc.HasEnded;
            var look = _npc.HeadLook;
            if (look != null)
                look.Nod = talking && Listening && _npc.Trust >= _nodTrust ? 1f : 0f;
            if (!talking)
                return;
            var head = _playerHead != null ? _playerHead : Camera.main != null ? Camera.main.transform : null;
            if (head == null)
                return;
            Evaluate(head.position, Time.deltaTime);
        }

        private bool Listening => _voice != null && _voice.Current == ProCommVR.AiTalk.VoiceActivityTalk.State.Hearing;

        /// <summary>
        /// One step of watching the player's head (public for tests): eye level close to the bed, or walking away. Each event
        /// goes once per conversation to the AI server.
        /// </summary>
        public void Evaluate(Vector3 playerHead, float dt)
        {
            if (_npc == null)
                return;
            var patient = PatientHead();
            var flat = new Vector3(playerHead.x - patient.x, 0f, playerHead.z - patient.z).magnitude;
            var floor = _npc.transform.position.y;
            var low = playerHead.y - floor <= _eyeLevelHeight && flat <= _eyeLevelDistance;
            _eyeLevelTime = low ? _eyeLevelTime + dt : 0f;
            if (!_eyeLevelSent && _eyeLevelTime >= _eyeLevelSeconds)
            {
                _eyeLevelSent = true;
                Debug.Log("[PatientPresence] the nurse is at his eye level: event " + _eyeLevelEvent, this);
                _ = _npc.SendEvent(_eyeLevelEvent);
            }
            _awayTime = flat >= _walkAwayDistance ? _awayTime + dt : 0f;
            if (!_walkedAwaySent && _awayTime >= _walkAwaySeconds)
            {
                _walkedAwaySent = true;
                Debug.Log("[PatientPresence] the nurse walked away during the conversation: event " + _walkedAwayEvent, this);
                _ = _npc.SendEvent(_walkedAwayEvent);
            }
        }

        private Vector3 PatientHead()
        {
            var animator = _npc.GetComponentInChildren<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position : _npc.transform.position;
        }
    }
}
