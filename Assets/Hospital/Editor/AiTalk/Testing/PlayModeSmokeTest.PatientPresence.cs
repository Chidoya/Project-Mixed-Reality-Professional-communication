using System.Collections;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.BedsideActions;
using ProCommVR.Hospital.Face;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// patient-reacts-more (Liam), on top of Jalil's smoke test machinery (same partial class, own launcher). Batchmode,
    /// without -quit, no AI server needed:
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunPatientPresence [-smokeTestScreenshots folder]
    /// Every start of the day (asleep, on the phone, getting up, crying, lying sad or afraid), the end of the start at his
    /// opening line, lying back after kept_him_safe, the nod, and the eye-level and walking-away events.
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const string PresenceKey = "ProCommVR.SmokeTest.Presence";

        [MenuItem("ProCommVR/Tests/Patient presence: start of the day, look, nod, body language (Prototype1, no AI server)")]
        public static void RunPatientPresence()
        {
            EditorSceneManager.OpenScene(Prototype1SceneBuilder.ScenePath);
            SessionState.SetString(PresenceKey, "presence");
            EditorApplication.playModeStateChanged += OnPresencePlayMode;
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void PresenceAfterReload()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(PresenceKey, "")))
                return;
            EditorApplication.playModeStateChanged += OnPresencePlayMode;
            if (EditorApplication.isPlaying)
                EditorApplication.delayCall += BeginPresence;
        }

        private static void OnPresencePlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
                BeginPresence();
        }

        private static void BeginPresence()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(PresenceKey, "")) || _routine != null)
                return;
            SessionState.EraseString(PresenceKey);
            EditorApplication.playModeStateChanged -= OnPresencePlayMode;
            Log("Running 'patient presence' in Play mode.");
            Application.logMessageReceived += OnLog;
            _deadline = EditorApplication.timeSinceStartup + 300f;
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _routine = PatientPresenceTest();
            EditorApplication.update += Tick;
        }

        private static IEnumerator PatientPresenceTest()
        {
            var presence = Object.FindAnyObjectByType<PatientPresence>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var actions = Object.FindAnyObjectByType<ProCommVR.Hospital.BedsideActions.BedsideActions>();
            Check(presence != null && npc != null && flow != null && actions != null, "room 1A has the patient presence, the AI patient and the bedside actions");
            if (Errors.Count > 0)
                yield break;
            var sitUp = actions.GetComponentInChildren<SitUpAction>(true); // electric-beds: the edge sit-up has no button any more
            var face = npc.Face;
            var look = npc.HeadLook;
            Check(face != null && look != null && presence.Phone != null, $"he has a face, a head that looks and a phone (face {face != null}, look {look != null}, phone {presence.Phone != null})");
            if (Errors.Count > 0)
                yield break;
            var animator = npc.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batchmode: measure the real pose
            // phone-on-nightstand (roadmap 50): his phone always lies on the nightstand
            var nightstand = GameObject.Find("Room_1A").transform.Find("Furniture/Nightstand");
            var standBounds = nightstand.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            bool PhoneOnNightstand()
            {
                var at = presence.Phone.transform.position;
                return presence.Phone.activeInHierarchy && Mathf.Abs(at.y - standBounds.max.y) < 0.05f
                       && standBounds.Contains(new Vector3(at.x, standBounds.center.y, at.z));
            }
            Check(PhoneOnNightstand(), $"before a day: his phone lies on the nightstand ({presence.Phone.transform.position})");
            flow.Teleport((Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue);
            yield return 0.5f;
            var onTurn = typeof(PatientPresence).GetMethod("OnTurn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            void Opening() => onTurn.Invoke(presence, new object[] { new AiTurn { reply = "Hello.", labels = new string[0] } });
            var n = 0;
            AiDay Day(string mood, string start) => new AiDay { id = $"{mood}+fine+dog+baker+{start}+{++n}", mood = mood, start = start, room_clues = new string[0] };

            // Asleep: eyes closed, the head does not turn; awake at his opening line.
            PatientDayState.Set(npc.ScenarioId, Day("sad", "asleep"));
            foreach (var step in WaitFor(() => face.EyesClosedAmount > 0.99f, 4f))
                yield return step;
            Check(presence.StartActive && face.EyesClosedAmount > 0.95f && look.Weight == 0f,
                $"asleep: eyes closed ({face.EyesClosedAmount:0.00}) and the head still (weight {look.Weight})");
            Screenshot("presence-asleep");
            Opening();
            yield return 1.2f;
            Check(!presence.StartActive && face.EyesClosedAmount < 0.05f && look.Weight == 1f, $"asleep: awake after the opening (eyes {face.EyesClosedAmount:0.00})");
            Check(PhoneOnNightstand(), "asleep: his phone lies on the nightstand");

            // On the phone: his phone in his hand, back on the nightstand after the opening.
            PatientDayState.Set(npc.ScenarioId, Day("sad", "on_phone"));
            yield return 0.5f;
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var phoneSize = presence.Phone.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).size;
            Check(presence.Phone.activeSelf && presence.Phone.transform.parent == hand && phoneSize.magnitude < 0.3f && phoneSize.magnitude > 0.1f,
                $"on the phone: a phone of real size in his right hand ({phoneSize})");
            Screenshot("presence-on-phone");
            Opening();
            yield return 0.3f;
            Check(presence.Phone.transform.parent != hand && PhoneOnNightstand(),
                $"after the call the phone lies on the nightstand ({presence.Phone.transform.position}, top {standBounds.max.y:0.00})");

            // Getting up: sitting on the edge, still sitting after the opening, lying after kept_him_safe.
            var lying = npc.transform.position;
            var lyingHeight = animator.GetBoneTransform(HumanBodyBones.Head).position.y - animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
            PatientDayState.Set(npc.ScenarioId, Day("angry", "getting_up"));
            yield return 1.5f;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
            Check(sitUp.IsSitting && presence.SittingFromStart && head.y - hips.y > 0.45f && !sitUp.IsUnlocked && !sitUp.IsDone,
                $"getting up: he sits on the edge of the bed (head {head.y - hips.y:0.00} m above the hips), the sit-up action untouched");
            Screenshot("presence-getting-up");
            Opening();
            yield return 0.3f;
            Check(sitUp.IsSitting, "getting up: he still sits after his opening line");
            onTurn.Invoke(presence, new object[] { new AiTurn { reply = "Fine.", labels = new[] { "named_emotion" } } });
            Check(sitUp.IsSitting, "getting up: another label does not lay him down");
            onTurn.Invoke(presence, new object[] { new AiTurn { reply = "Alright, alright.", labels = new[] { "kept_him_safe" } } });
            yield return 1f;
            Check(!sitUp.IsSitting && string.IsNullOrEmpty(npc.PoseOverride) && Vector3.Distance(npc.transform.position, lying) < 0.01f,
                "kept him safe: he lies back down where he lay");
            var hipsBack = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            var headBack = animator.GetBoneTransform(HumanBodyBones.Head).position;
            Check(headBack.y - hipsBack.y < lyingHeight + 0.05f,
                $"kept him safe: he really lies again (head {headBack.y - hipsBack.y:0.00} m above the hips, lying {lyingHeight:0.00}, sitting 0.6)");

            // Crying: the crying face, looking away.
            PatientDayState.Set(npc.ScenarioId, Day("sad", "crying"));
            yield return 0.8f;
            Check(face.Expression == FaceExpression.Crying && look.Mode == HeadLookAt.LookMode.AvoidGaze,
                $"crying: crying face ({face.Expression}) and he looks away ({look.Mode})");
            Screenshot("presence-crying");
            Opening();

            // Lying: the emotion drives his gaze again (EmotionFaceDriver), the presence leaves it alone.
            PatientDayState.Set(npc.ScenarioId, Day("sad", "lying"));
            yield return 0.3f;
            var driver = npc.GetComponentInChildren<ProCommVR.Hospital.PatientPov.EmotionFaceDriver>();
            Check(driver == null || !driver.GazeSuspended, "lying: his emotion steers his gaze");
            Opening();

            // The nod (normally while the student speaks and he trusts the nurse).
            presence.enabled = false; // the presence sets Nod every frame from the microphone; here the test drives it
            look.Nod = 1f;
            var maxNod = 0f;
            for (var i = 0; i < 40; i++)
            {
                maxNod = Mathf.Max(maxNod, Mathf.Abs(look.NodPitch));
                yield return 0.05f;
            }
            look.Nod = 0f;
            yield return 1f;
            Check(maxNod > 3f && Mathf.Abs(look.NodPitch) < 0.5f, $"the nod moves the head ({maxNod:0.0} degrees) and fades out ({look.NodPitch:0.0})");
            presence.enabled = true;

            // The nurse's body language (without the AI server the events are not sent, but they are raised once).
            var patientHead = animator.GetBoneTransform(HumanBodyBones.Head).position;
            var floor = npc.transform.position.y;
            var low = new Vector3(patientHead.x + 0.9f, floor + 1.15f, patientHead.z);
            presence.Evaluate(low, 1f);
            Check(!presence.EyeLevelSent, "eye level: not after 1 second");
            presence.Evaluate(low, 1f);
            Check(presence.EyeLevelSent, "eye level: after 1.5 seconds low and close to the bed");
            var standing = new Vector3(patientHead.x + 0.9f, floor + 1.7f, patientHead.z);
            presence.Evaluate(standing, 3f);
            Check(!presence.WalkedAwaySent, "standing close: no walking away");
            var far = new Vector3(patientHead.x + 6f, floor + 1.7f, patientHead.z);
            presence.Evaluate(far, 2f);
            presence.Evaluate(far, 2.5f);
            Check(presence.WalkedAwaySent, "walking away: after 4 seconds more than 4.5 m from him");

            // patient-interrupts: the sound of an interruption, his own request, his phone (video call and a ring).
            var sounds = npc.GetComponent<InterruptionSounds>();
            Check(sounds != null, "the AI patient has interruption sounds");
            if (sounds != null)
            {
                var soundTurn = typeof(InterruptionSounds).GetMethod("OnTurn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                soundTurn.Invoke(sounds, new object[] { new AiTurn { reply = "Hm.", interruption = new AiInterruption() } });
                Check(sounds.LastPlayed == "", "a turn without an interruption is silent");
                soundTurn.Invoke(sounds, new object[] { new AiTurn { reply = "What's that?", interruption = new AiInterruption { id = "drip_alarm", sound = "drip_beep" } } });
                var dripSource = sounds.transform.root.GetComponentsInChildren<AudioSource>(true).FirstOrDefault(a => a.name.StartsWith("Drip"));
                var playing = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a => a.isPlaying && a.clip != null && a.clip.name == "drip_beep");
                Check(sounds.LastPlayed == "drip_beep" && playing, $"the drip pump beeps ({sounds.LastPlayed}, playing {playing})");
                sounds.Play("phone_ring");
                var ringSource = sounds.transform.root.GetComponentsInChildren<AudioSource>(true).FirstOrDefault(a => a.isPlaying && a.clip != null && a.clip.name == "phone_ring");
                Check(sounds.LastPlayed == "phone_ring" && ringSource != null && ringSource.transform.IsChildOf(presence.Phone.transform),
                    $"his phone rings, from the phone itself ({(ringSource != null ? ringSource.name : "no source")})");
            }
            var bedOnTurn = typeof(ProCommVR.Hospital.BedsideActions.BedsideActions).GetMethod("OnTurn",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var glasses = (HandOverItem)actions.Bindings.First(b => b.Action == "hand_glasses").Target;
            var phone = (HandOverItem)actions.Bindings.First(b => b.Action == "video_call").Target;
            Check(phone.gameObject == presence.Phone && actions.Bindings.First(b => b.Action == "answer_phone").Target == phone,
                "the video call and answering a ring both use his phone");
            Check(!glasses.IsUnlocked && !phone.IsUnlocked, "the glasses and the phone are locked");
            Check(phone.GetComponentsInParent<Transform>().All(t => !t.name.Contains("Cart")) &&
                  !Object.FindObjectsByType<HandOverItem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(i => i.name.StartsWith("Tablet")),
                "there is no tablet any more");
            Screenshot("presence-glasses-phone");
            bedOnTurn.Invoke(actions, new object[] { new AiTurn { reply = "Could you hand me my glasses?", request = new AiRequest { id = "glasses", action = "hand_glasses" } } });
            Check(glasses.IsUnlocked && !phone.IsUnlocked, "he asks for his glasses: only the glasses unlock");
            // playtest 2026-12-13: the glasses are a model with their renderers on child objects
            Vector3 GlassesSize() => glasses.GetComponentsInChildren<Renderer>().Select(r => r.bounds)
                .Aggregate((x, y) => { x.Encapsulate(y); return x; }).size;
            var glassesSize = GlassesSize();
            Check(glasses.Complete() && glasses.transform.parent == glasses.PatientHand
                  && Mathf.Abs(GlassesSize().magnitude - glassesSize.magnitude) < 0.05f,
                "the glasses go into his hand, at their own size");
            bedOnTurn.Invoke(actions, new object[] { new AiTurn { reply = "Yes, please.", offered_action = "video_call", accepts = true } });
            Check(phone.IsUnlocked, "he accepts the video call: his phone unlocks");
            Check(phone.Complete() && phone.OnWhenDone != null && phone.OnWhenDone.activeSelf && actions.Done.Contains("video_call"),
                "his phone goes to him, the call screen lights up, event video_call");
            yield return 0.3f;
            Screenshot("presence-video-call");
            actions.ResetAll();
            Check(!phone.OnWhenDone.activeSelf && phone.transform.parent != phone.PatientHand && PhoneOnNightstand(),
                "a new conversation puts his phone back on the nightstand, screen off");

            // His phone rings: it unlocks, handing it answers it (answered_phone), not the video call.
            bedOnTurn.Invoke(actions, new object[] { new AiTurn { reply = "Oh, that's my son.", interruption = new AiInterruption { id = "phone_ring", sound = "phone_ring" } } });
            Check(phone.IsUnlocked, "his phone rings: it unlocks");
            Check(phone.Complete() && actions.Done.Contains("answered_phone") && !actions.Done.Contains("video_call"),
                $"handing him the ringing phone sends answered_phone ({string.Join(", ", actions.Sent)})");
            bedOnTurn.Invoke(actions, new object[] { new AiTurn { reply = "Yes, let's call Emma.", offered_action = "video_call", accepts = true } });
            Check(actions.Done.Contains("video_call"), "he already holds his phone: yes to the video call counts at once");
            actions.ResetAll();
        }
    }
}
