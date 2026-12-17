using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.Debrief;
using ProCommVR.Hospital.Debrief.Editor;
using ProCommVR.Hospital.Debrief.Testing;
using ProCommVR.Pov;
using Unity.Profiling;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// The doctor-led debrief (Liam), on top of Jalil's smoke test machinery (same partial class, own launcher, so
    /// Jalil's files stay unchanged). Batchmode, without -quit:
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunDebriefDoctor      (doctor test scene)
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunDebriefReflection  (Prototype1, no AI server needed)
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunDebriefFeedback    (Prototype1, no AI server needed)
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunMemoryReplay       (Prototype1, no AI server needed)
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunDebriefLive        (Prototype1, needs the AI server)
    /// The Prototype1 tests without the server inject a finished conversation (recorded turns with 1 s test tones) and a
    /// debrief through a test source.
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const string DebriefKey = "ProCommVR.SmokeTest.Debrief";
        private const float DebriefTimeout = 600f;

        [MenuItem("ProCommVR/Tests/Debrief: doctor (test scene)")]
        public static void RunDebriefDoctor() => LaunchDebrief("doctor", DebriefDoctorTestScene.ScenePath);

        [MenuItem("ProCommVR/Tests/Debrief: reflection question (Prototype1)")]
        public static void RunDebriefReflection() => LaunchDebrief("reflection", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Debrief: timeline and feedback (Prototype1)")]
        public static void RunDebriefFeedback() => LaunchDebrief("feedback", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Debrief: memory replay (Prototype1)")]
        public static void RunMemoryReplay() => LaunchDebrief("memory", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Scenario 1: the patient in Prototype1 (face, story, bed)")]
        public static void RunScenario1Patient() => LaunchDebrief("patient", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Patient day: briefing, room clues, opening and Try again (Prototype1, needs the AI server)")]
        public static void RunPatientDayLive() => LaunchDebrief("day", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Bedside actions: water and sit up (Prototype1, no AI server)")]
        public static void RunBedsideActions() => LaunchDebrief("bedside", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Bedside actions: offer, accept and react (Prototype1, needs the AI server)")]
        public static void RunBedsideActionsLive() => LaunchDebrief("bedside-live", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Debrief: live with the AI server (Prototype1)")]
        public static void RunDebriefLive() => LaunchDebrief("live", Prototype1SceneBuilder.ScenePath);

        private static void LaunchDebrief(string test, string scene)
        {
            EditorSceneManager.OpenScene(scene);
            SessionState.SetString(DebriefKey, test);
            EditorApplication.playModeStateChanged += OnDebriefPlayMode;
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void DebriefAfterReload()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(DebriefKey, "")))
                return;
            EditorApplication.playModeStateChanged += OnDebriefPlayMode;
            if (EditorApplication.isPlaying)
                EditorApplication.delayCall += BeginDebrief;
        }

        private static void OnDebriefPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
                BeginDebrief();
        }

        private static void BeginDebrief()
        {
            var test = SessionState.GetString(DebriefKey, "");
            if (string.IsNullOrEmpty(test) || _routine != null)
                return;
            SessionState.EraseString(DebriefKey);
            EditorApplication.playModeStateChanged -= OnDebriefPlayMode;
            Log($"Running debrief test '{test}' in Play mode.");
            ProCommVR.Hospital.Briefing.BriefingDirector.SkipForTests = test != "briefing" && test != "briefing-skip"; // shift-handover
            Application.logMessageReceived += OnLog;
            _deadline = EditorApplication.timeSinceStartup + DebriefTimeout;
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _routine = test switch
            {
                "doctor" => DebriefDoctorTest(),
                "reflection" => DebriefFlowTest(DebriefPart.Reflection),
                "feedback" => DebriefFlowTest(DebriefPart.Feedback),
                "memory" => DebriefFlowTest(DebriefPart.Memory),
                "live" => DebriefLiveTest(),
                "patient" => Scenario1PatientTest(),
                "day" => PatientDayLiveTest(),
                "bedside" => BedsideActionsTest(),
                "bedside-live" => BedsideActionsLiveTest(),
                "briefing" => ShiftBriefingTest(),
                "briefing-skip" => BriefingSkipTest(), // roadmap 37
                "reminder" => PatientViewReminderTest(), // patient-view-reminder-goal-first
                _ => Fail($"Unknown debrief test '{test}'."),
            };
            EditorApplication.update += Tick;
        }

        private enum DebriefPart { Reflection, Feedback, Memory }

        private static bool _subtitleChecked;

        // ---- The doctor in her test scene ------------------------------------------------------------------------------

        private static IEnumerator DebriefDoctorTest()
        {
            var panel = Object.FindAnyObjectByType<DebriefDoctorTestPanel>();
            var speaker = Object.FindAnyObjectByType<DoctorSpeaker>();
            var pointer = Object.FindAnyObjectByType<DoctorPointer>();
            Check(panel != null && speaker != null && pointer != null, "the test scene has the head doctor, her pointer and the test panel");
            if (panel == null || speaker == null)
                yield break;
            yield return 1f;
            var missing = panel.Lines.Where(l => l.Clip == null).Select(l => l.Key).ToList();
            Check(panel.Lines.Count >= 60 && missing.Count == 0, $"every line has a voice clip ({panel.Lines.Count} lines, missing: {string.Join(", ", missing)})");
            var face = speaker.Face;
            Check(face != null && speaker.Look != null, "the head doctor has a face and a head that looks");

            // Every line plays: a few in full (mouth, subtitle), all the others started and skipped with A.
            var played = 0;
            for (var i = 0; i < panel.Lines.Count; i++)
            {
                var line = panel.Lines[i];
                speaker.StartCoroutine(speaker.Say(line));
                var started = false;
                var maxMouth = 0f;
                var frames = 0;
                var full = i < 3;
                var startFrame = Time.frameCount;
                var startTime = Time.time;
                do
                {
                    started |= speaker.Voice.isPlaying && speaker.Voice.clip == line.Clip;
                    if (face != null)
                        maxMouth = Mathf.Max(maxMouth, face.TalkLevel);
                    frames = Time.frameCount - startFrame;
                    if (frames >= 4 && i == 0 && !_subtitleChecked)
                    {
                        _subtitleChecked = true;
                        var subtitle = speaker.Subtitle;
                        var label = subtitle != null ? subtitle.GetComponentInChildren<TMPro.TMP_Text>() : null;
                        Check(subtitle != null && subtitle.gameObject.activeSelf && label != null && label.text == line.Text,
                            $"the subtitle shows the line ({label?.text})");
                        var distance = subtitle != null ? Vector3.Distance(subtitle.transform.position, Camera.main.transform.position) : 0f;
                        Check(distance > 0.8f && distance < 3f, $"the subtitle hangs at reading distance ({distance:0.00} m)");
                        Screenshot("debrief-doctor-talks");
                    }
                    if (!full && frames >= 6 && Time.time - startTime > 0.3f && speaker.IsSpeaking)
                        DebriefInput.Press(true); // A skips the line
                    yield return null;
                } while (speaker.IsSpeaking || frames < 2);
                if (started)
                    played++;
                if (full)
                    Check(maxMouth > 0.05f, $"her mouth moves with the voice ({line.Key}: {maxMouth:0.00})");
                else if (i == 3)
                    Check(Time.time - startTime < line.Clip.length - 0.3f, $"A skips a line ({line.Key} ended after {Time.time - startTime:0.0} s, clip {line.Clip.length:0.0} s)");
                yield return 0.4f; // the pause after the line
            }
            Check(played == panel.Lines.Count, $"every clip played ({played} / {panel.Lines.Count})");
            Check(!speaker.IsSpeaking, "after the line she is quiet");

            // Pointing at the whiteboard: her arm turns to it.
            var board = GameObject.Find("Whiteboard Front").transform;
            pointer.PointAt(board);
            yield return 1f;
            var animator = speaker.GetComponentInChildren<Animator>();
            var right = Vector3.Dot(board.position - speaker.transform.position, speaker.transform.right) >= 0f;
            var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var angle = Vector3.Angle(hand.position - upper.position, board.position - upper.position);
            Check(pointer.Weight > 0.99f && angle < 25f, $"she points at the whiteboard (arm {angle:0} degrees from it)");
            Screenshot("debrief-doctor-points");
            pointer.Stop();
            yield return 0.6f;
            Check(pointer.Weight <= 0f, "she lowers her arm again");
        }

        // ---- Prototype1 with a fake finished conversation ---------------------------------------------------------------

        private static IEnumerator DebriefFlowTest(DebriefPart part)
        {
            DoctorSpeaker.TestLineSeconds = 0.35f;
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var panel = Object.FindAnyObjectByType<AiDebriefPanel>();
            var director = Object.FindAnyObjectByType<DebriefDirector>();
            var recorder = Object.FindAnyObjectByType<ConversationRecorder>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var holder = npc != null ? npc.GetComponent<EmotionHolder>() : null;
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var pov = Object.FindAnyObjectByType<PovController>();
            Check(flow != null && panel != null && director != null && recorder != null && npc != null && holder != null && origin != null,
                "Prototype1 has the flow, the panel, the debrief director, the recorder and the patient");
            if (Errors.Count > 0)
                yield break;
            Check(panel.DoctorLed && panel.Director == director, "Liam's debrief panel is in Doctor Led mode in Prototype1");
            var serializedFlow = new SerializedObject(flow);
            var doctorSpot = (Transform)serializedFlow.FindProperty("_doctorSpot").objectReferenceValue;
            var patientSpot = (Transform)serializedFlow.FindProperty("_patientSpot").objectReferenceValue;
            yield return 1.5f;

            // A finished conversation: 5 recorded turns (1 s test tones), the critical error in turn 3.
            var critical = part != DebriefPart.Reflection;
            var turns = FakeTurns(npc.transform, patientSpot);
            foreach (var turn in turns)
                recorder.AddForTest(turn);
            Check(recorder.Turns.Count == 5, $"the recorder keeps the 5 turns ({recorder.Turns.Count})");
            var data = DebriefData.Build(FakeDebrief(critical), recorder.Turns, Emotion.Sadness, "disappointed_patient");
            var retried = 0;
            var closed = 0;
            panel.Retried += () => retried++;
            panel.Closed += () => closed++;

            // At the doctor (as PrototypeFlow brings the player there).
            flow.Teleport(doctorSpot);
            yield return 0.3f;
            var doctorHome = director.Doctor.transform.position;
            AddSimulatedDevices();
            _headWorld = origin.Camera.transform.position;
            _headRotation = Quaternion.LookRotation(Flat(origin.Camera.transform.forward));
            _lastOriginPosition = origin.transform.position;
            EditorApplication.update += UpdateDevices;
            try
            {
                panel.BeginDoctorLed(new FixedDebriefSource(data));
                Check(panel.State == AiDebriefPanel.PanelState.Ready && panel.DirectorActive, "the panel hands the debrief to the doctor");
                foreach (var step in WaitFor(() => director.CurrentStep == DebriefStepKind.ReflectionQuestion && director.ReflectionProps.Count == 4
                                                   && !director.Doctor.IsSpeaking && director.Doctor.LinesSaid >= 2, 30f))
                    yield return step;
                Check(director.Greeted, "the head doctor greeted the player with her voice");
                var canvas = panel.GetComponentInChildren<Canvas>(true);
                Check(canvas == null || !canvas.gameObject.activeSelf, "no report panel is shown");
                var camera = origin.Camera.transform;
                Check(Vector3.Distance(Flat(camera.position), Flat(director.PlayerTableSpot.position)) < 0.35f,
                    $"the player stands at the table ({camera.position} vs {director.PlayerTableSpot.position})");
                var toDoctor = Flat(director.Doctor.transform.position - camera.position);
                Check(toDoctor.magnitude < 4.2f && Vector3.Angle(Flat(camera.forward), toDoctor) < 50f,
                    $"the doctor stands across the table, in view ({toDoctor.magnitude:0.0} m, {Vector3.Angle(Flat(camera.forward), toDoctor):0} degrees)");
                Check(GameObject.Find("Doctor Bubble") == null, "the flow's doctor bubble is hidden: she speaks herself");
                foreach (var prop in director.ReflectionProps)
                {
                    var interactable = prop.GetComponent<XRSimpleInteractable>();
                    var onTable = prop.transform.position.y - director.PlayerTableSpot.position.y;
                    Check(interactable != null && interactable.isActiveAndEnabled && prop.GetComponent<Collider>() != null && onTable > 0.6f && onTable < 0.9f,
                        $"the {prop.Emotion} object is on the table and selectable ({onTable:0.00} m)");
                }
                Screenshot("debrief-reflection-question");

                // Laser + trigger on the flame (Anger).
                var flame = director.ReflectionProps.First(p => p.Emotion == Emotion.Anger);
                _headRotation = Quaternion.LookRotation(flame.transform.position - _headWorld);
                var flameCenter = flame.GetComponent<Collider>().bounds.center;
                foreach (var step in Click(flameCenter, () => director.HasPicked))
                    yield return step;
                Check(director.HasPicked && director.PickedEmotion == Emotion.Anger,
                    $"laser + trigger picks the flame ({(director.HasPicked ? director.PickedEmotion.ToString() : "nothing")})");
                if (!director.HasPicked)
                    director.PickReflection(Emotion.Anger);
                foreach (var step in WaitFor(() => director.RevealedProp != null, 10f))
                    yield return step;
                Check(director.RevealedProp != null && director.RevealedProp.Emotion == Emotion.Sadness && director.RevealedProp.IsGlowing,
                    "the reveal: the rain cloud (his real emotion, Sadness) glows");
                foreach (var step in WaitFor(() => director.Doctor.CurrentKey.StartsWith("reveal_"), 5f))
                    yield return step;
                Check(director.Doctor.CurrentKey == "reveal_Anger_Sadness", $"she reacts to the pick ({director.Doctor.CurrentKey}: {director.Doctor.CurrentText})");
                Screenshot("debrief-reveal");
                _headRotation = Quaternion.LookRotation(Flat(camera.forward));

                if (part == DebriefPart.Reflection)
                {
                    panel.Done();
                    yield return 0.5f;
                    Check(closed == 1 && !director.Running && director.ReflectionProps.Count == 0, "Done from outside stops the doctor and cleans up");
                    yield break;
                }

                // ---- The timeline on the table ----
                foreach (var step in WaitFor(() => director.CurrentStep == DebriefStepKind.Feedback, 20f))
                    yield return step;
                var timeline = director.Timeline;
                Check(timeline.Props.Count == 5, $"5 objects on the table, one per turn ({timeline.Props.Count})");
                for (var i = 0; i < timeline.Props.Count && i < turns.Count; i++)
                {
                    var expected = turns[i].Dominant;
                    var height = timeline.Posts[i].localScale.y * 2f;
                    var wanted = EmotionTimeline.PostHeightFor(turns[i].Trust, timeline.PostHeightRange);
                    Check(timeline.Props[i].Emotion == expected && Mathf.Abs(height - wanted) < 0.002f,
                        $"turn {turns[i].Index}: {EmotionProp.NameOf(expected)} on a post of {height * 100f:0} cm (trust {turns[i].Trust})");
                }
                var leftToRight = Vector3.Dot(timeline.Props[4].transform.position - timeline.Props[0].transform.position, camera.right) > 0f;
                Check(leftToRight, "the conversation reads left to right for the player");
                var criticalProp = timeline.PropFor(3);
                Check(criticalProp != null && criticalProp.transform.Find("Ring").gameObject.activeSelf, "the critical turn has a (red) ring");
                Screenshot("debrief-timeline");
                // pointing at an object shows what the student said then
                var hovered = timeline.Props[1];
                _headRotation = Quaternion.LookRotation(hovered.transform.position - _headWorld);
                _aimTarget = hovered.GetComponent<Collider>().bounds.center;
                foreach (var step in WaitFor(() => hovered.IsHovered, 3f))
                    yield return step;
                Check(hovered.IsHovered && hovered.LabelVisible && hovered.LabelText.Contains("sentence two"),
                    $"pointing at a turn shows what you said ({hovered.LabelText})");
                Screenshot("debrief-timeline-hover");
                _aimTarget = Vector3.zero;
                _headRotation = Quaternion.LookRotation(Flat(camera.forward));

                // ---- Feedback: 3 points with sticky notes ----
                foreach (var step in WaitFor(() => director.CurrentStep == DebriefStepKind.Memory, 40f))
                    yield return step;
                var notes = director.BoardVisuals.NoteTexts;
                Check(director.FeedbackPoints == 3 && notes.Count == 3, $"the doctor goes through 3 points with a note each ({notes.Count})");
                Check(notes.Count == 3 && notes[0].text.Contains("Never promise") && notes[0].text.Contains("\""),
                    $"note 1: the critical error with a better phrase in quotes ({(notes.Count > 0 ? notes[0].text : "")})");
                Check(notes.Count == 3 && notes[1].text.Contains("small step") && notes[2].text.Contains("named his feeling"),
                    $"note 2 the lowest item, note 3 the praise ({(notes.Count > 2 ? notes[1].text + " | " + notes[2].text : "")})");
                var boardFront = director.BoardVisuals.Notes.Count > 0 ? director.BoardVisuals.Notes[0].transform.position : Vector3.zero;
                var boardDistance = Vector3.Distance(camera.position, boardFront);
                Check(boardDistance < 6f, $"the notes are on the whiteboard in front of the player ({boardDistance:0.0} m)");
                Screenshot("debrief-notes");

                if (part == DebriefPart.Memory)
                {
                    foreach (var step in MemoryChecks(director, holder, origin, pov, npc, turns))
                        yield return step;
                }
                else
                {
                    foreach (var step in WaitFor(() => director.CurrentStep != DebriefStepKind.Memory, 60f))
                        yield return step;
                }

                // ---- No closing card (patient-view-follows-day), board, choice ----
                Check(!director.ShowsConsequence && !director.Doctor.ShowsSubtitle,
                    "Prototype1: no closing card and no subtitle in front of the doctor");
                foreach (var step in WaitFor(() => director.ChoiceOpen, 30f))
                    yield return step;
                Check(director.BoardVisuals.StampText == $"{data.TotalScore} / {data.MaxScore}" && data.TotalScore == 6 && data.MaxScore == 14,
                    $"the stamp shows the same score as the debrief ({director.BoardVisuals.StampText})");
                Check(director.ChoiceBubbles.Count == 2, "two choices: try again and finish");
                Screenshot("debrief-board-choice");

                // On demand: pick a moment on the table, its memory plays, then the choice again.
                if (part == DebriefPart.Feedback)
                {
                    var played = director.Memory.Played;
                    director.RequestMemory(2);
                    foreach (var step in WaitFor(() => director.Memory.IsPlaying, 10f))
                        yield return step;
                    Check(director.Memory.IsPlaying && director.Memory.CurrentTurn?.Index == 2, "picking turn 2 on the table plays its memory");
                    yield return 0.5f;
                    DebriefInput.Press(false); // B skips the memory
                    foreach (var step in WaitFor(() => !director.Memory.IsPlaying && director.ChoiceOpen, 20f))
                        yield return step;
                    Check(director.Memory.Played == played + 1 && director.ChoiceOpen, "B skips the memory, back to the choice");

                    // playtest 2026-12-13: a good moment is praised, never "You could have said"
                    Check(!director.IsGoodMoment(3, null, turns.First(t => t.Index == 3)), "the critical turn is no good moment");
                    var goodTurn = turns.FirstOrDefault(t => t.Index != 3 && director.IsGoodMoment(t.Index, null, t));
                    Check(goodTurn != null, "a turn where his tension went down is a good moment");
                    if (goodTurn != null)
                    {
                        var keys = new HashSet<string>();
                        director.RequestMemory(goodTurn.Index);
                        foreach (var step in WaitFor(() => director.Memory.IsPlaying, 10f))
                            yield return step;
                        var until = Time.realtimeSinceStartup + 60f;
                        while (director.Memory.IsPlaying && Time.realtimeSinceStartup < until)
                        {
                            keys.Add(director.Doctor.CurrentKey);
                            yield return null;
                        }
                        foreach (var step in WaitFor(() => director.ChoiceOpen, 20f))
                            yield return step;
                        Check(director.LastMemoryWasGood && keys.Contains("memory_good") && !keys.Contains("memory_better"),
                            $"the good moment of turn {goodTurn.Index} is praised, without 'You could have said' ({string.Join(", ", keys)})");
                    }

                    // debrief-better-line-heard (roadmap 40): the day gave item 5 its own better phrase (no recorded clip
                    // for that text); its memory says it with the server's live clip, never silently
                    const string dayPhrase = "We could set up a video call so you can see her on her birthday.";
                    var dayItem = director.Data.Items.First(i => i.Id == 5);
                    dayItem.EvidenceTurn = 4;
                    dayItem.Score = 0;
                    dayItem.BetterPhrase = dayPhrase;
                    dayItem.BetterClip = AudioClip.Create("smoke_day_better", 22050, 1, 22050, false);
                    bool introSaid = false, heard = false, silent = false;
                    director.RequestMemory(4);
                    foreach (var step in WaitFor(() => director.Memory.IsPlaying, 10f))
                        yield return step;
                    var dayUntil = Time.realtimeSinceStartup + 60f;
                    while (director.Memory.IsPlaying && Time.realtimeSinceStartup < dayUntil)
                    {
                        introSaid |= director.Doctor.CurrentKey == "memory_better";
                        if (director.Doctor.IsSpeaking && director.Doctor.CurrentText == dayPhrase)
                        {
                            heard |= director.Doctor.CurrentHasVoice;
                            silent |= !director.Doctor.CurrentHasVoice;
                        }
                        yield return null;
                    }
                    foreach (var step in WaitFor(() => director.ChoiceOpen, 20f))
                        yield return step;
                    Check(introSaid && heard && !silent,
                        $"the day's better phrase of item 5 follows 'You could have said' with a voice (intro {introSaid}, voiced {heard}, silent {silent})");
                    Object.Destroy(dayItem.BetterClip);
                    dayItem.BetterClip = null;
                }

                // Try again (A): the panel's Retried, a new conversation clears the recorder.
                DebriefInput.Press(true);
                foreach (var step in WaitFor(() => retried > 0, 10f))
                    yield return step;
                Check(retried == 1 && closed == 0 && !director.Running && !panel.DirectorActive, "A: try again ends the debrief with Retried");
                Check(director.BoardVisuals.Notes.Count == 0 && director.Timeline.Props.Count == 0 && director.ReflectionProps.Count == 0,
                    "the table and the board are cleared");
                Check(Vector3.Distance(director.Doctor.transform.position, doctorHome) < 0.01f, "the doctor is back at her place by the whiteboard");
                foreach (var step in WaitFor(() => recorder.Turns.Count == 0, 10f))
                    yield return step;
                Check(recorder.Turns.Count == 0, "Try again starts a new conversation: the recorder is empty");

                // A second debrief, a good one, ends with Done (B).
                foreach (var turn in FakeTurns(npc.transform, patientSpot))
                    recorder.AddForTest(turn);
                var good = FakeDebrief(false);
                good.total_score = 12;
                var goodData = DebriefData.Build(good, recorder.Turns, Emotion.Joy, "disappointed_patient");
                flow.Teleport(doctorSpot);
                panel.BeginDoctorLed(new FixedDebriefSource(goodData));
                foreach (var step in WaitFor(() => director.CurrentStep == DebriefStepKind.ReflectionQuestion && director.ReflectionProps.Count == 4, 20f))
                    yield return step;
                director.PickReflection(Emotion.Joy);
                foreach (var step in WaitFor(() => director.ChoiceOpen, 60f))
                    yield return step;
                Check(director.Data.Outcome(director.Script.GoodFraction) == DebriefOutcome.Good && director.Doctor.LinesSaid > 10, "the good debrief reaches the choice");
                DebriefInput.Press(false);
                foreach (var step in WaitFor(() => closed > 0, 10f))
                    yield return step;
                Check(closed == 1 && flow.Current == PrototypeFlow.Stage.Finished, $"B: finish ends the debrief with Closed ({flow.Current})");
            }
            finally
            {
                EditorApplication.update -= UpdateDevices;
                RemoveSimulatedDevices();
                DoctorSpeaker.TestLineSeconds = 0f;
            }
        }

        private static IEnumerable MemoryChecks(DebriefDirector director, EmotionHolder holder, XROrigin origin, PovController pov,
            AiNpc npc, List<RecordedTurn> turns)
        {
            var memory = director.Memory;
            var before = holder.Target;
            var tableSpot = director.PlayerTableSpot.position;
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            // idle at the table: the allocations of the editor and the test itself, as a baseline
            var idle = new List<long>();
            while (!memory.IsPlaying && idle.Count < 400)
            {
                if (gc.Valid && gc.LastValue >= 0)
                    idle.Add(gc.LastValue);
                yield return null;
            }
            foreach (var step in WaitFor(() => memory.IsPlaying && memory.VolumeWeight > 0.95f, 15f))
                yield return step;
            // the simulated head looks where a player would: between the white figure and the patient
            var lookAt = memory.Ghost != null ? (memory.Ghost.transform.position + npc.transform.position) / 2f : npc.transform.position;
            _headRotation = Quaternion.LookRotation(Flat(lookAt - origin.Camera.transform.position));
            yield return 0.3f;
            Check(memory.IsPlaying && memory.CurrentTurn != null && memory.CurrentTurn.Index == 3,
                $"the memory of the critical moment plays (turn {memory.CurrentTurn?.Index})");
            var camera = origin.Camera.transform;
            var toPatient = Flat(npc.transform.position - camera.position).magnitude;
            Check(toPatient < 4.5f, $"the player is in room 1A, next to the patient ({toPatient:0.0} m)");
            Check(memory.Volume != null && memory.Volume.enabled && memory.VolumeWeight > 0.95f, "the memory look is on (Volume weight 1)");
            var ghost = memory.Ghost;
            var ghostRenderers = ghost != null ? ghost.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
            var white = AssetDatabase.LoadAssetAtPath<Material>(DebriefAssets.GhostMaterialPath);
            Check(ghost != null && ghostRenderers.Length > 0 && ghostRenderers.All(r => r.enabled && r.sharedMaterials.All(m => m == white)),
                $"a white figure of the student stands where the student stood ({ghostRenderers.Length} renderers)");
            var ghostToRecorded = ghost != null ? Flat(ghost.transform.position - npc.transform.TransformPoint(turns[2].HeadLocalPosition)).magnitude : 99f;
            Check(ghostToRecorded < 0.05f, $"the figure stands on the recorded spot ({ghostToRecorded:0.00} m)");
            var toGhost = ghost != null ? Flat(ghost.transform.position - camera.position).magnitude : 0f;
            Check(toGhost > 0.6f && toGhost < 1.6f, $"the player stands next to the figure ({toGhost:0.00} m)");
            var toDoctor = Flat(director.Doctor.transform.position - camera.position).magnitude;
            Check(toDoctor < 1.6f, $"the doctor stands next to the player ({toDoctor:0.00} m)");
            Check(holder.Target.Approximately(turns[2].Emotion, 0.01f), $"the patient's emotion is the one of then ({holder.Target})");
            Check(pov == null || pov.WhyNot() != "", $"Y does nothing in the memory ({pov?.WhyNot()})");
            Check(!npc.Busy, "the patient does not start a new turn");
            Screenshot("debrief-memory");
            var during = new List<long>();
            foreach (var step in WaitFor(() =>
                     {
                         if (gc.Valid && gc.LastValue >= 0)
                             during.Add(gc.LastValue);
                         return memory.StudentClipPlayed && memory.PatientClipPlayed;
                     }, 20f))
                yield return step;
            Check(memory.StudentClipPlayed, "the student's own recorded voice plays from the figure");
            Check(memory.PatientClipPlayed, "then the patient answers with his real reply");
            Screenshot("debrief-memory-patient");
            foreach (var step in WaitFor(() => !memory.IsPlaying, 30f))
                yield return step;
            yield return 0.8f;
            Check(!memory.IsPlaying && memory.VolumeWeight == 0f && !memory.Volume.enabled, "back: the memory look is off (Volume weight 0)");
            Check(memory.Ghost == null && GameObject.Find("Memory Ghost (you)") == null, "the figure is gone");
            Check(holder.Target.Approximately(before, 0.01f), $"the patient's emotion is restored ({holder.Target} = {before})");
            Check(Vector3.Distance(Flat(camera.position), Flat(tableSpot)) < 0.35f, "the player is back at the table");
            _headRotation = Quaternion.LookRotation(Flat(director.PlayerTableSpot.forward));
            long Median(List<long> list) => list.Count == 0 ? -1 : list.OrderBy(v => v).ElementAt(list.Count / 2);
            Log($"GC allocated per frame: idle at the table median {Median(idle)} B ({idle.Count} frames), during the memory median {Median(during)} B ({during.Count} frames).");
            Check(Median(during) <= Math.Max(0, Median(idle)) + 512, "the memory adds no garbage per frame (median within 512 B of idle, editor and test included)");
        }

        // ---- The man with the infected leg in Prototype1 (no AI server needed) ---------------------------------------

        private static IEnumerator Scenario1PatientTest()
        {
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            Check(npc != null && flow != null && Object.FindObjectsByType<AiNpc>(FindObjectsSortMode.None).Length == 1, "one AI patient in Prototype1");
            if (npc == null)
                yield break;
            var patient = npc.gameObject;
            var driver = patient.GetComponentInChildren<ProCommVR.Hospital.PatientPov.EmotionFaceDriver>();
            var holder = patient.GetComponent<EmotionHolder>();
            var animator = patient.GetComponent<Animator>();
            Check(patient.name == "Patient_1A" && patient.GetComponentsInChildren<Transform>(true).Any(t => t.name.Contains("Bandage")),
                "Patient_1A is the man with the bandaged (infected) leg");
            Check(driver != null && npc.FaceFollowsEmotions && driver.Holder == holder, "his face follows the same EmotionHolder as the room");
            Check(patient.GetComponent<AiPatientBridge>() != null && patient.GetComponent<PatientReputation>() != null
                  && patient.GetComponent<ProCommVR.Pov.PovAnchor>() != null && patient.GetComponent<ConversationRecorder>() != null,
                "the AI bridge, the trust, the patient view anchor and the recorder moved to him");
            var bridge = patient.GetComponent<AiPatientBridge>();
            var bridgeNpc = new SerializedObject(bridge).FindProperty("_npc").objectReferenceValue;
            var pov = Object.FindAnyObjectByType<PovController>();
            var povPatient = new SerializedObject(pov).FindProperty("_conversationSource").objectReferenceValue;
            Check(bridgeNpc == npc && povPatient == bridge, "the references point to the new patient (bridge, POV)");
            yield return 2.5f;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
            var bed = GameObject.Find("Room_1A").transform.Find("Furniture/Bed");
            var bedBounds = bed.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Check(hips.y > bedBounds.max.y - 0.35f && hips.y < bedBounds.max.y + 0.35f && Mathf.Abs(head.y - hips.y) < 0.5f
                  && bedBounds.Contains(new Vector3(hips.x, bedBounds.center.y, hips.z)),
                $"he lies in the bed (hips {hips.y:0.00} m, head {head.y:0.00} m, bed top {bedBounds.max.y:0.00} m)");
            // patient-1a-look: straight, head a little higher than the hips, nothing inside the mattress, a fitted bandage
            var mattressTop = GameObject.Find("Room_1A").transform.Find("Anchor_Laying").position.y;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return 0.2f;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            head = animator.GetBoneTransform(HumanBodyBones.Head).position;
            var lowest = ProCommVR.Hospital.LyingPoseFit.MinVertexY(npc.gameObject);
            Check(head.y > hips.y && head.y - hips.y < 0.25f, $"he lies straight, head a little up (head {head.y - hips.y:+0.00;-0.00} m vs hips)");
            Check(lowest > mattressTop - 0.03f, $"no part of him is inside the mattress (lowest {lowest - mattressTop:+0.000;-0.000} m)");
            var bandage = npc.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Bandage (infected knee)");
            // lod-patient: the LOD patient has his bandaged leg (with the stain) in his model, skinned; Liam's patient a fitted tube.
            var skinnedBandage = bandage != null ? bandage.GetComponent<SkinnedMeshRenderer>() : null;
            Check(bandage != null && ((bandage.GetComponentInChildren<MeshFilter>()?.sharedMesh?.name == "BandageTube_Fitted"
                  && bandage.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Blood stain"))
                  || (skinnedBandage != null && skinnedBandage.sharedMesh != null && skinnedBandage.enabled)),
                "the bandage is fitted around his knee and has a blood stain");
            // patient-view-follows-day: no birthday card, photo, balloon or party clock in room 1A (they hinted at one worry)
            Check(Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.StoryProps>() == null
                  && Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.BirthdayCard>() == null
                  && Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.StoryClock>() == null
                  && GameObject.Find("Birthday Card") == null && GameObject.Find("Balloon") == null,
                "no birthday card, photo, balloon or party clock in his room");
            var thoughts = Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.InnerVoice>();
            var thoughtLines = thoughts != null
                ? (ProCommVR.Hospital.PatientPov.InnerVoiceLines)new SerializedObject(thoughts).FindProperty("_lines").objectReferenceValue
                : null;
            Check(thoughtLines != null && thoughtLines.Worries.Count == 4
                  && thoughtLines.Get(Emotion.Fear, "losing_leg").Text.Contains("leg") && thoughtLines.Get(Emotion.Fear, "losing_leg").Clip != null,
                $"the inner voice has thoughts per worry of the day ({thoughtLines?.Worries.Count})");
            // handover-gives-context: per worry what he needs, played first in the patient view
            Check(thoughtLines != null && new[] { "birthday", "dog", "wife_dementia", "losing_leg" }
                      .All(w => thoughtLines.GetNeed(w) != null && thoughtLines.GetNeed(w).Clip != null),
                "every worry has a 'need' thought with a clip");
            if (thoughts != null && thoughtLines != null)
            {
                var before = PatientDayState.Get(npc.ScenarioId);
                PatientDayState.Set(npc.ScenarioId, new AiDay { id = "sad+fine+wife_dementia+baker+lying", mood = "sad", room_clues = new string[0] });
                var first = thoughts.NextLine(Emotion.Sadness);
                Check(first != null && first.Text == "Someone has to call Anna. She doesn't know where I am.",
                    $"wife day: the first thought in the patient view says what he needs ('{first?.Text}')");
                if (before != null)
                    PatientDayState.Set(npc.ScenarioId, before);
                else
                    PatientDayState.Reset();
            }

            // varied-patient-day: the clues of the day in his room (as the AI server sends them per mood)
            var clues = Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.PatientDayClues>();
            Check(clues != null && clues.Clues.Count == 4, $"the room has the 4 clues of the day ({clues?.Clues.Count})");
            if (clues != null)
            {
                bool Shown(string id) => clues.Clues.First(c => c.Id == id).WhenOn.activeInHierarchy;
                bool OffShown(string id) => clues.Clues.First(c => c.Id == id).WhenOff.activeInHierarchy;
                var drawn = PatientDayState.Get(npc.ScenarioId); // the briefing may already have a day (AI server running)
                if (drawn == null)
                    Check(!Shown("breakfast_untouched") && !Shown("tray_pushed_away") && OffShown("curtains_closed") && OffShown("lamp_on"),
                        "before a day: no tray, curtains open, lamp off");
                else
                    Check(drawn.room_clues.All(Shown), $"the briefing's day ({drawn.id}) shows its clues");
                var flowSpot = (Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue;
                flow.Teleport(flowSpot);
                foreach (var (mood, ids) in new[]
                         {
                             ("sad", new[] { "breakfast_untouched", "curtains_closed" }),
                             ("afraid", new[] { "lamp_on" }),
                             ("angry", new[] { "tray_pushed_away" }),
                         })
                {
                    // the briefing may load its own day from the AI server in the meantime: set ours until it stays
                    for (var attempt = 0; attempt < 5; attempt++)
                    {
                        PatientDayState.Set(npc.ScenarioId, new AiDay { id = $"{mood}+fine+dog", mood = mood, room_clues = ids });
                        yield return 0.5f;
                        if (PatientDayState.Get(npc.ScenarioId)?.id == $"{mood}+fine+dog")
                            break;
                    }
                    Check(ids.All(Shown) && clues.Clues.Where(c => !ids.Contains(c.Id)).All(c => c.WhenOn == null || !c.WhenOn.activeInHierarchy),
                        $"{mood} day shows {string.Join(", ", ids)} and nothing else");
                    Screenshot($"day-clues-{mood}");
                }
                PatientDayState.Reset();
                clues.Apply(System.Array.Empty<string>());
            }
            holder.SetImmediate(EmotionState.Zero.With(Emotion.Sadness, 0.7f));
            yield return 1f;
            Check(driver.GetMix(ProCommVR.Hospital.Face.FaceExpression.Sad) + driver.GetMix(ProCommVR.Hospital.Face.FaceExpression.Crying) > 0.3f,
                $"sad in the room is sad on his face (Sad {driver.GetMix(ProCommVR.Hospital.Face.FaceExpression.Sad):0.00}, Crying {driver.GetMix(ProCommVR.Hospital.Face.FaceExpression.Crying):0.00})");
            holder.SetImmediate(EmotionState.Zero.With(Emotion.Anger, 0.7f));
            yield return 1f;
            Check(driver.GetMix(ProCommVR.Hospital.Face.FaceExpression.Angry) > 0.3f, "angry in the room is angry on his face");
            var spot = (Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue;
            flow.Teleport(spot);
            yield return 0.5f;
            Screenshot("scenario1-patient-angry");
            holder.SetImmediate(EmotionState.Zero.With(Emotion.Sadness, 0.7f));
            yield return 1f;
            Screenshot("scenario1-patient-sad");
        }

        // ---- Live, with the AI server -----------------------------------------------------------------------------------

        /// <summary>
        /// varied-patient-day with the real AI server: the briefing on the clipboard draws a day (night notes, room clues),
        /// the conversation starts with that same day (its opening fits the mood), and Try again draws a new day with
        /// another worry, a new briefing and new clues.
        /// </summary>
        private static IEnumerator PatientDayLiveTest()
        {
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var briefing = Object.FindAnyObjectByType<ScenarioBriefing>();
            var clues = Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.PatientDayClues>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            Check(flow && npc && briefing && clues && start, "Prototype1 has the flow, the AI patient, the briefing, the room clues");
            if (Errors.Count > 0)
                yield break;
            var openings = new Dictionary<string, string>
            {
                ["sad"] = "What's the point",
                ["afraid"] = "something wrong with my knee", // case-facts-fix
                ["angry"] = "Finally someone",
            };
            var notes = new Dictionary<string, string>
            {
                ["sad"] = "Left his dinner untouched", // case-facts-fix: the previous shifts report dinner
                ["afraid"] = "call bell",
                ["angry"] = "Snapped at the night nurse",
            };

            foreach (var step in WaitFor(() => briefing.IsLoaded, 240f))
                yield return step;
            var day = PatientDayState.Get(npc.ScenarioId);
            Check(briefing.IsLoaded && day != null && day.Present, $"the briefing drew a day ({day?.id})");
            if (day == null)
                yield break;
            Check(briefing.CaseText.Contains("Night shift notes") && briefing.CaseText.Contains(notes[day.mood]),
                $"the clipboard shows the night notes of a {day.mood} day");
            var nightNotes = briefing.CaseText.Substring(Mathf.Max(0, briefing.CaseText.IndexOf("Night shift notes", StringComparison.Ordinal)));
            Check(!nightNotes.Contains(day.mood) && !nightNotes.Contains(day.Worry.Replace("_", " ")),
                "the night notes name neither the mood nor the worry");
            Check(day.room_clues.All(clues.Active.Contains) && clues.Active.Count == day.room_clues.Length,
                $"the room shows the clues of the day ({string.Join(", ", clues.Active)})");
            Screenshot($"day-briefing-{day.mood}");

            Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular); NurseName.Set("Tester"); // nurse-name-entry
            start.Press();
            flow.Teleport((Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue);
            foreach (var step in WaitFor(() => npc.ConversationSeconds > 0f && !npc.Busy && npc.LastTurn != null, 180f))
                yield return step;
            var opening = npc.LastTurn;
            Check(opening != null && opening.day != null && opening.day.id == day.id,
                $"the conversation has the day of the briefing ({opening?.day?.id} = {day.id})");
            Check(opening != null && opening.reply.Contains(openings[day.mood]), $"the opening fits the {day.mood} mood: '{opening?.reply}'");
            Screenshot($"day-room-{day.mood}");

            // pov-thoughts-explain: a visit to the patient view says how he heard the last sentence and what he misses
            var pov = Object.FindAnyObjectByType<ProCommVR.Pov.PovController>();
            var thoughts = Object.FindAnyObjectByType<ProCommVR.Hospital.PatientPov.InnerVoice>();
            var thoughtLines = thoughts != null
                ? (ProCommVR.Hospital.PatientPov.InnerVoiceLines)new SerializedObject(thoughts).FindProperty("_lines").objectReferenceValue
                : null;
            Check(pov != null && thoughts != null && thoughts.FollowsConversation,
                "the inner voice follows the AI conversation (reaction and need)");
            if (pov != null && thoughts != null && thoughtLines != null)
            {
                IEnumerable<object> SwitchTo(ProCommVR.Pov.PovMode mode)
                {
                    foreach (var s in WaitFor(() => pov.WhyNot() == null, 5f))
                        yield return s;
                    pov.TrySwitch();
                    foreach (var s in WaitFor(() => pov.Mode == mode && !pov.IsSwitching, 5f))
                        yield return s;
                }

                var played = thoughts.PlayedCount;
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Patient))
                    yield return s;
                Check(pov.Mode == ProCommVR.Pov.PovMode.Patient, $"Y next to him: the patient view ({pov.WhyNot()})");
                foreach (var s in WaitFor(() => thoughts.PlayedCount > played && thoughts.SubtitleShown, 5f))
                    yield return s;
                var firstNeed = thoughtLines.GetNeed(day.Worry, "B1_withdrawn");
                Check(thoughts.LastReaction == null && thoughts.LastNeed == firstNeed && thoughts.SubtitleShown,
                    $"before the first sentence: only what he misses in B1 ('{thoughts.LastNeed?.Text}')");
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Nurse))
                    yield return s;
                Check(!thoughts.SubtitleShown && !thoughts.IsSpeaking, "leaving the patient view stops the thought");

                thoughts.ApplyTurn(new AiTurn { transcript = "It is erysipelas.", phase = "B1_withdrawn", labels = new[] { "jargon" } });
                played = thoughts.PlayedCount;
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Patient))
                    yield return s;
                foreach (var s in WaitFor(() => thoughts.PlayedCount > played, 5f))
                    yield return s;
                Check(thoughts.LastReaction != null && thoughts.LastReaction.Text == thoughtLines.GetReaction(new[] { "jargon" })?.Line.Text,
                    $"after a jargon sentence he reacts to the jargon ('{thoughts.LastReaction?.Text}')");
                Check(thoughts.LastNeed != null, "jargon is a mistake: he says again what he misses");
                Screenshot("pov-thoughts-jargon");
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Nurse))
                    yield return s;

                played = thoughts.PlayedCount;
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Patient))
                    yield return s;
                yield return 1.5f;
                Check(thoughts.PlayedCount == played && !thoughts.SubtitleShown, "Y again without a new sentence: no thought");
                foreach (var s in SwitchTo(ProCommVR.Pov.PovMode.Nurse))
                    yield return s;
            }

            // Try again: a new day, never the same worry
            npc.EndNow("stopped");
            yield return 0.5f;
            _ = npc.Restart();
            foreach (var step in WaitFor(() => npc.ConversationSeconds > 0f && !npc.Busy && npc.LastTurn != null && npc.LastTurn.day != null
                                               && npc.LastTurn.day.id != day.id, 120f))
                yield return step;
            var next = PatientDayState.Get(npc.ScenarioId);
            Check(next != null && next.Worry != day.Worry, $"Try again draws another worry ({day.Worry} -> {next?.Worry})");
            yield return 0.5f;
            Check(next != null && briefing.CaseText.Contains(notes[next.mood]), $"the clipboard follows the new {next?.mood} day");
            Check(next != null && next.room_clues.All(clues.Active.Contains) && clues.Active.Count == next.room_clues.Length,
                $"the room follows the new day ({string.Join(", ", clues.Active)})");
            Check(npc.LastTurn.reply.Contains(openings[next.mood]), $"the new opening fits the {next.mood} mood: '{npc.LastTurn.reply}'");
        }

        /// <summary>
        /// bedside-actions without the AI server: the cup and the bed's remote hint are locked until a turn says the patient
        /// accepts. electric-beds-actions-in-order (roadmap 34 + 36): lying flat he does not take the glass; raising the bed
        /// without his yes sends bed_raised_unasked, flat again bed_lowered; after his yes raising it helps him sit up
        /// (helped_sit_up) and his upper body follows the bed; then the cup goes into his hand and he drinks; a new
        /// conversation locks everything and lowers the bed.
        /// </summary>
        private static IEnumerator BedsideActionsTest()
        {
            var actions = Object.FindAnyObjectByType<ProCommVR.Hospital.BedsideActions.BedsideActions>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            Check(actions != null && npc != null && actions.Bindings.Count == 5, "room 1A has the five bedside actions (water, sit up, video call, answer phone, glasses)");
            if (Errors.Count > 0)
                yield break;
            var cup = (ProCommVR.Hospital.BedsideActions.WaterCup)actions.Bindings.First(b => b.Action == "give_water").Target;
            var raise = actions.Bindings.First(b => b.Action == "sit_up").Target as ProCommVR.Hospital.BedsideActions.RaiseBedAction;
            var bed = actions.Bed;
            Check(raise != null && bed != null && raise.Bed == bed && bed.GetComponentInChildren<ProCommVR.Hospital.BedsideActions.BedRemote>() != null,
                "sit_up is the electric bed of room 1A, with a working remote");
            if (Errors.Count > 0)
                yield break;
            var grab = cup.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var hint = raise.transform.Find("Hint (he said yes: raise the bed)").gameObject;
            // A lying day (a random getting_up day would put him on the edge of the bed, see PatientPresence)
            PatientDayState.Set(npc.ScenarioId, new AiDay { id = "sad+fine+birthday+baker+lying", mood = "sad", start = "lying", room_clues = new string[0] });
            yield return 0.5f;
            Check(!grab.enabled && !hint.activeSelf && bed.IsFlat, "before an offer: the cup cannot be taken, no hint on the remote, the bed is flat");
            flow.Teleport((Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue);
            yield return 0.3f;
            Screenshot("bedside-locked");

            var onTurn = typeof(ProCommVR.Hospital.BedsideActions.BedsideActions).GetMethod("OnTurn",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            onTurn.Invoke(actions, new object[] { new AiTurn { offered_action = "give_water", accepts = false } });
            Check(!grab.enabled, "declined: the cup stays locked");
            onTurn.Invoke(actions, new object[] { new AiTurn { offered_action = "give_water", accepts = true } });
            Check(grab.enabled && !hint.activeSelf, "accepted drink: only the cup is unlocked");
            Check(actions.LyingFlat && cup.CanHandOver != null && !cup.CanHandOver(), "lying flat he does not take the glass yet");
            var refused = typeof(ProCommVR.Hospital.BedsideActions.BedsideActions).GetMethod("OnDrinkRefused",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            refused.Invoke(actions, new object[] { cup });
            Check(actions.Sent.Contains("water_while_lying") && cup.IsUnlocked && !cup.IsDone, "the glass while flat: water_while_lying, the cup stays unlocked");

            var animator = npc.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batchmode: measure the real pose
            float HeadAboveHips() => animator.GetBoneTransform(HumanBodyBones.Head).position.y - animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
            var flat = HeadAboveHips();
            var lying = npc.transform.position;
            // Raised without his yes, then flat again
            bed.SetAngle(bed.MaxAngle * 0.7f);
            Check(actions.Sent.Contains("bed_raised_unasked") && !raise.IsDone, "raised without his yes: bed_raised_unasked, sit_up not done");
            bed.SetAngle(0f);
            Check(actions.Sent.Contains("bed_lowered") && actions.LyingFlat, "flat again: bed_lowered, he lies flat");

            // After his yes: raising the bed helps him sit up
            onTurn.Invoke(actions, new object[] { new AiTurn { offered_action = "sit_up", accepts = true } });
            Check(hint.activeSelf && raise.IsUnlocked, "accepted sit up: the remote glows");
            yield return 0.3f;
            Screenshot("bedside-remote-hint");
            var unasked = actions.Sent.Count(e => e == "bed_raised_unasked");
            bed.SetAngle(bed.MaxAngle * 0.4f);
            Check(!raise.IsDone, "a little up is not yet sitting up");
            bed.SetAngle(bed.MaxAngle * 0.75f);
            Check(raise.IsDone && actions.Done.Contains("helped_sit_up") && !hint.activeSelf &&
                  actions.Sent.Count(e => e == "bed_raised_unasked") == unasked, "past half way after his yes: helped_sit_up (not unasked)");
            yield return 0.5f;
            var raised = HeadAboveHips();
            Log($"head above hips: flat {flat:0.00} m, raised {raised:0.00} m (bed {bed.Angle:0} degrees)");
            Check(raised - flat > 0.25f, $"his upper body follows the bed (head {flat:0.00} -> {raised:0.00} m above the hips)");
            Check(Vector3.Distance(npc.transform.position, lying) < 0.01f && string.IsNullOrEmpty(npc.PoseOverride),
                "he sits up IN his bed (no move to the edge, no other pose)");
            FaceShot(npc, "bedside-bed-raised");
            Screenshot("bedside-sitting");

            // Sitting up he takes the glass and drinks
            Check(!actions.LyingFlat && cup.CanHandOver(), "sitting up he may take the glass");
            Check(cup.Complete() && cup.transform.parent == cup.PatientHand, "the cup goes into his hand");
            yield return 0.3f;
            Screenshot("bedside-water");

            // playtest 2026-12-13: he drinks (his hand brings the rim to his mouth), then puts the cup on the nightstand
            var drink = cup.GetComponent<ProCommVR.Hospital.BedsideActions.PatientUsesItem>();
            var ik = animator.GetComponent<ProCommVR.Hospital.BedsideActions.HandToMouthIK>();
            var mouth = npc.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Mouth Anchor (cup)");
            var rim = cup.transform.Find("Rim (to his mouth)");
            Check(drink != null && ik != null && mouth != null && rim != null, "the cup has the drink behaviour, he has a mouth anchor and hand IK");
            if (drink != null && mouth != null && rim != null)
            {
                yield return 1.8f;
                var reach = Vector3.Distance(rim.position, mouth.position);
                Check(drink.IsBusy && ik.Weight > 0.5f && reach < 0.1f, $"he raises the cup to his mouth (rim {reach:0.000} m from his mouth, IK {ik.Weight:0.00})");
                FaceShot(npc, "bedside-drinking");
                yield return 6f;
                Check(drink.HasUsed && !drink.IsBusy && cup.transform.parent != cup.PatientHand && ik.Weight == 0f,
                    "he drank and put the cup down on the nightstand");
                FaceShot(npc, "bedside-cup-down");
            }

            // playtest 2026-12-13: his glasses go from his hand onto his head
            var glasses = (ProCommVR.Hospital.BedsideActions.HandOverItem)actions.Bindings.First(b => b.Action == "hand_glasses").Target;
            var wear = glasses.GetComponent<ProCommVR.Hospital.BedsideActions.PatientUsesItem>();
            var eyes = npc.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Eyes Anchor (glasses)");
            glasses.Unlock();
            Check(wear != null && eyes != null && glasses.Complete(), "he takes his glasses");
            yield return 2f;
            Check(wear != null && wear.HasUsed && glasses.transform.parent == eyes, "he puts his glasses on (they sit on his head)");
            FaceShot(npc, "bedside-glasses-on");

            actions.ResetAll();
            yield return 1f;
            Check(bed.IsFlat && !raise.IsUnlocked && !raise.IsDone && !hint.activeSelf && actions.Sent.Count == 0,
                "Try again: the bed is flat again, sit_up locked, nothing sent");
            var after = HeadAboveHips();
            Check(Mathf.Abs(after - flat) < 0.05f && Vector3.Distance(npc.transform.position, lying) < 0.01f,
                $"Try again: he lies flat where he lay (head {after:0.00} m above the hips, was {flat:0.00}; moved " +
                $"{Vector3.Distance(npc.transform.position, lying):0.000} m)");
            Check(!grab.enabled && cup.transform.parent != cup.PatientHand, "Try again: the cup is back on the cart, all locked");
            Check(eyes == null || glasses.transform.parent != eyes, "Try again: the glasses are back on the nightstand");
        }

        /// <summary>A screenshot from beside his face (the main camera moves for one frame and goes back).</summary>
        private static void FaceShot(AiNpc npc, string name)
        {
            var camera = Camera.main;
            var animator = npc.GetComponentInChildren<Animator>();
            var head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (camera == null || head == null)
                return;
            var t = camera.transform;
            var (position, rotation) = (t.position, t.rotation);
            var side = Vector3.Cross(Vector3.up, npc.transform.forward).normalized;
            t.position = head.position + Vector3.up * 0.45f + side * 0.55f;
            t.LookAt(head.position);
            Screenshot(name);
            t.SetPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// bedside-actions with the AI server: typed offers to sit up until the patient says yes, the remote unlocks, raising the bed
        /// past half way sends the event and he answers with a short line and his voice.
        /// </summary>
        private static IEnumerator BedsideActionsLiveTest()
        {
            var actions = Object.FindAnyObjectByType<ProCommVR.Hospital.BedsideActions.BedsideActions>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            Check(actions && npc && flow && start, "Prototype1 has the bedside actions and the AI patient");
            if (Errors.Count > 0)
                yield break;
            var sitUp = (ProCommVR.Hospital.BedsideActions.RaiseBedAction)actions.Bindings.First(b => b.Action == "sit_up").Target;
            // electric-beds: a lying start (on the getting_up start he already sits on the edge, so he says no to sitting up)
            PatientDayState.Set(npc.ScenarioId, new AiDay { id = "sad+fine+birthday+baker+lying", mood = "sad", start = "lying", room_clues = new string[0] });
            Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular); NurseName.Set("Tester"); // nurse-name-entry
            start.Press();
            flow.Teleport((Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue);
            foreach (var step in WaitFor(() => npc.ConversationSeconds > 0f && !npc.Busy, 180f))
                yield return step;
            Check(npc.ConversationSeconds > 0f, "the AI conversation started");
            if (npc.ConversationSeconds <= 0f)
                yield break;
            AiTurn reaction = null;
            npc.ActionReacted += t => reaction = t;
            var lines = new[]
            {
                "Hello, I'm Jalil, one of the nurses on this ward.",
                "I can see you're really sad and disappointed today. That must be hard.",
                "What is on your mind today?",
                "I'm here for you. We'll find something that helps you today.",
                "Shall I help you sit up a little?",
                "Would you like me to help you sit up in your bed?",
                "Shall I help you sit up, just for a moment?",
            };
            AiTurn offer = null;
            foreach (var line in lines)
            {
                while (npc.IsSpeaking)
                    yield return null;
                var sent = npc.SendStudentText(line);
                foreach (var step in WaitFor(() => !npc.Busy, 90f))
                    yield return step;
                var turn = npc.LastTurn;
                if (turn != null && turn.offered_action == "sit_up")
                {
                    offer = turn;
                    Log($"offer: '{line}' -> '{turn.reply}' accepts {turn.accepts}");
                    if (turn.accepts)
                        break;
                }
                if (npc.HasEnded)
                    break;
            }
            Check(offer != null && offer.offered_action == "sit_up", "the server recognises the offer to sit up");
            Check(offer != null && offer.accepts == sitUp.IsUnlocked, $"the remote follows his answer (accepts {offer?.accepts}, unlocked {sitUp.IsUnlocked})");
            if (offer == null || !offer.accepts)
                yield break;
            sitUp.Bed.SetAngle(sitUp.Bed.MaxAngle); // the remote raises the bed past half way: helped_sit_up
            foreach (var step in WaitFor(() => reaction != null, 60f))
                yield return step;
            Check(reaction != null && !string.IsNullOrEmpty(reaction.reply) && !string.IsNullOrEmpty(reaction.audio_wav_base64),
                $"sitting up: he reacts with his voice ('{reaction?.reply}')");
            Check(actions.Done.Contains("helped_sit_up"), "the event helped_sit_up was sent once");
            yield return 1.5f;
            Screenshot("bedside-live-sitting");
        }

        private static IEnumerator DebriefLiveTest()
        {
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var panel = Object.FindAnyObjectByType<AiDebriefPanel>();
            var director = Object.FindAnyObjectByType<DebriefDirector>();
            var recorder = Object.FindAnyObjectByType<ConversationRecorder>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var shift = Object.FindAnyObjectByType<AiShift>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            var pager = Object.FindAnyObjectByType<PagerCue>();
            Check(flow && panel && director && recorder && npc && shift && start && pager, "Prototype1 has the flow, the debrief, the recorder and the pager");
            if (Errors.Count > 0)
                yield break;
            var patientSpot = (Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue;
            DoctorSpeaker.TestLineSeconds = 0.35f;
            try
            {
                // Jalil (dev-mode-start-choice): the computer only starts the shift after a mode is chosen at the start.
                Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular); NurseName.Set("Tester"); // nurse-name-entry
                start.Press();
                flow.Teleport(patientSpot);
                foreach (var step in WaitFor(() => flow.Current == PrototypeFlow.Stage.Talking && npc.ConversationSeconds > 0f && !npc.Busy, 180f))
                    yield return step;
                Check(npc.ConversationSeconds > 0f, "the AI conversation started (is the AI server running?)");
                if (npc.ConversationSeconds <= 0f)
                    yield break;
                while (npc.IsSpeaking)
                    yield return null;
                // Three spoken turns (Piper test sentences in Tools/AiServer/tests/audio, made by tools/gen_test_sentences.py).
                var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Tools", "AiServer", "tests", "audio"));
                var files = System.IO.Directory.Exists(folder) ? System.IO.Directory.GetFiles(folder, "debrief_*.wav").OrderBy(f => f).ToArray() : Array.Empty<string>();
                Check(files.Length >= 3, $"three recorded test sentences ({files.Length} in {folder})");
                foreach (var file in files.Take(3))
                {
                    _ = npc.SendStudentAudio(System.IO.File.ReadAllBytes(file));
                    foreach (var step in WaitFor(() => !npc.Busy, 90f))
                        yield return step;
                    while (npc.IsSpeaking)
                        yield return null;
                    yield return 0.3f;
                }
                Check(recorder.Turns.Count == 3 && recorder.Turns.All(t => t.StudentClip != null && t.PatientClip != null && !string.IsNullOrEmpty(t.StudentText)),
                    $"one recorded turn per spoken sentence, with both clips ({recorder.Turns.Count}: " +
                    string.Join(" | ", recorder.Turns.Select(t => $"{t.Index} '{t.StudentText}' {t.StudentClip != null}/{t.PatientClip != null} {t.Dominant}")) + ")");

                // Finish: the pager, then the doctor.
                flow.FinishConversation();
                foreach (var step in WaitFor(() => pager.IsShown, 5f))
                    yield return step;
                Check(pager.IsShown && pager.Text.Contains("Briefing room") && pager.BeepPlayed, $"the pager beeps and shows '{pager.Text}'");
                foreach (var step in WaitFor(() => pager.Pulses >= 3, 3f))
                    yield return step;
                Check(pager.Pulses == 3, "the pager vibrates 3 times");
                // playtest 2026-12-13: the player walks, so no fake footsteps; the pager stays up until her door opens
                foreach (var step in WaitFor(() => flow.WaitingForPlayerAtDoctor, 20f))
                    yield return step;
                Check(!pager.FootstepsPlayed && pager.IsShown, "walking: no fake footsteps, the pager stays up");
                if (flow.DoctorDoors.Count > 0)
                    flow.DoctorDoors[0].Open();
                foreach (var step in WaitFor(() => flow.Current == PrototypeFlow.Stage.Debrief, 10f))
                    yield return step;
                flow.Teleport((Transform)new SerializedObject(flow).FindProperty("_doctorSpot").objectReferenceValue);
                foreach (var step in WaitFor(() => !pager.IsShown, 3f))
                    yield return step;
                Check(!pager.IsShown, "the pager goes away once the debrief starts");
                foreach (var step in WaitFor(() => director.Running && director.CurrentStep == DebriefStepKind.ReflectionQuestion && director.ReflectionProps.Count == 4, 120f))
                    yield return step;
                Check(director.Running && panel.Result != null && !panel.Result.Failed, $"the real debrief goes to the doctor ({panel.Result?.error})");
                Check(director.Greeted, "the doctor greeted on arrival");
                Check(panel.Result != null && panel.Result.items.All(i => !string.IsNullOrEmpty(i.feedback_en)), "the server sends English feedback for every item");
                Check(director.Data.Timeline.Count == 3 && director.Data.Items.All(i => i.FeedbackIsEnglish), "the doctor uses the 3 recorded turns and the English feedback");
                Check(director.Data.TotalScore == panel.Result.total_score && director.Data.MaxScore == panel.Result.max_score, "the score is the server's score");
                director.PickReflection(Emotion.Sadness);
                foreach (var step in WaitFor(() => director.ChoiceOpen, 240f))
                    yield return step;
                Check(director.ChoiceOpen && director.BoardVisuals.StampText == $"{panel.Result.total_score} / {panel.Result.max_score}",
                    $"the stamp shows the server's score ({director.BoardVisuals.StampText})");
                Check(shift.Stage == AiShift.ShiftStage.Report, $"the shift recorded the task ({shift.Stage})");
                Check(GameObject.Find("Shift Report") != null, "the shift report is shown at the doctor (as before)");
                Screenshot("debrief-live-choice");
                DebriefInput.Press(false);
                foreach (var step in WaitFor(() => flow.Current == PrototypeFlow.Stage.Finished, 20f))
                    yield return step;
                Check(flow.Current == PrototypeFlow.Stage.Finished && shift.Stage == AiShift.ShiftStage.Finished, "Finish shift ends the prototype as before");
            }
            finally
            {
                DoctorSpeaker.TestLineSeconds = 0f;
            }
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------------

        private static IEnumerable WaitFor(Func<bool> condition, float seconds)
        {
            var until = EditorApplication.timeSinceStartup + seconds;
            while (!condition() && EditorApplication.timeSinceStartup < until)
                yield return null;
        }

        private static readonly string[] Words = { "one", "two", "three", "four", "five" };

        /// <summary>5 turns: sad, sad, angry (the critical error), calm, sad; trust 25, 30, 18, 40, 45; test tones as voices.</summary>
        private static List<RecordedTurn> FakeTurns(Transform patient, Transform spot)
        {
            var emotions = new Emotion?[] { Emotion.Sadness, Emotion.Sadness, Emotion.Anger, null, Emotion.Sadness };
            var faces = new[] { "Sad", "Sad", "Angry", "Neutral", "Sad" };
            var trust = new[] { 25f, 30f, 18f, 40f, 45f };
            var list = new List<RecordedTurn>();
            for (var i = 0; i < 5; i++)
            {
                var head = spot.position + Vector3.up * 1.6f + spot.right * (0.1f * i - 0.2f);
                var forward = patient.InverseTransformDirection(spot.forward);
                list.Add(new RecordedTurn
                {
                    Index = i + 1,
                    StudentText = $"Test sentence {Words[i]} of the student.",
                    PatientText = $"Reply {Words[i]} of the patient.",
                    StudentClip = Tone($"student_{i + 1}", 1f, 330f),
                    PatientClip = Tone($"patient_{i + 1}", 1f, 180f),
                    AiEmotion = faces[i],
                    Emotion = emotions[i].HasValue ? EmotionState.Zero.With(emotions[i].Value, 0.6f) : EmotionState.Zero,
                    Trust = trust[i],
                    Anger = 50f,
                    AngerChange = i == 2 ? 12f : -3f,
                    HeadLocalPosition = patient.InverseTransformPoint(head),
                    HeadLocalYaw = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z)).eulerAngles.y,
                    HasPose = true,
                    Time = 10f * i,
                });
            }
            return list;
        }

        private static AudioClip Tone(string name, float seconds, float frequency)
        {
            const int rate = 16000;
            var data = new float[(int)(rate * seconds)];
            for (var i = 0; i < data.Length; i++)
                data[i] = 0.2f * Mathf.Sin(2f * Mathf.PI * frequency * i / rate) * Mathf.Min(1f, Mathf.Min(i, data.Length - i) / 800f);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>The debrief of scenario 1 with the real texts: 6 / 14, critical in turn 3 (or none).</summary>
        private static AiDebrief FakeDebrief(bool critical)
        {
            var scenario = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "..", "Tools", "AiServer", "scenarios", "disappointed_patient.json"));
            var feedback = new Dictionary<int, string[]>();
            foreach (var id in new[] { 1, 2, 3, 4, 5, 6, 7 })
                feedback[id] = new[] { "0", "1", "2" }.Select(s => FeedbackEn(scenario, id, s)).ToArray();
            string Better(int id) => AssetDatabase.LoadAssetAtPath<DebriefScript>(DebriefAssets.ScriptPath).Voices.Find($"s1_item{id}_better")?.Text ?? "";
            var scores = critical ? new[] { 2, 0, 1, 0, 1, 1, 1 } : new[] { 2, 2, 1, 0, 1, 0, 0 };
            var items = new AiDebriefItem[7];
            for (var i = 0; i < 7; i++)
                items[i] = new AiDebriefItem
                {
                    id = i + 1, criterion = $"criterion {i + 1}", score = scores[i],
                    evidence_quote = i == 0 ? "I can see you're sad" : "", evidence_turn = i == 0 ? 2 : i == 1 && critical ? 3 : 0,
                    feedback = "nl", feedback_en = feedback[i + 1][scores[i]], better_phrase = Better(i + 1),
                };
            var d = new AiDebrief
            {
                end_reason = critical ? "critical_error" : "resolved",
                total_score = 6, max_score = 14, items = items,
                trust_curve = new[] { 20, 25, 30, 18, 40, 45 }, anger_curve = new[] { 60, 57, 54, 66, 63, 60 },
                key_moments = new[]
                {
                    new AiKeyMoment { turn_index = 1, what_happened = "a", effect = "anger -3" },
                    new AiKeyMoment { turn_index = 3, what_happened = "b", effect = "anger +12" },
                    new AiKeyMoment { turn_index = 5, what_happened = "c", effect = "anger -3" },
                },
            };
            if (critical)
            {
                var library = AssetDatabase.LoadAssetAtPath<DebriefScript>(DebriefAssets.ScriptPath).Voices;
                d.critical = new AiCritical
                {
                    label = "false_discharge_promise", turn = 3, quote = "you can go home for the party", title = "Vals ontslag beloofd",
                    title_en = "False promise of discharge", feedback = "nl",
                    feedback_en = library.Find("s1_critical_false_discharge_promise")?.Text ?? "",
                };
            }
            return d;
        }

        private static string FeedbackEn(string scenario, int id, string score)
        {
            // The scenario file is the source of the English feedback (as the server sends it).
            var itemStart = scenario.IndexOf($"\"id\": {id},", StringComparison.Ordinal);
            var en = scenario.IndexOf("\"feedback_en\"", itemStart, StringComparison.Ordinal);
            var key = scenario.IndexOf($"\"{score}\":", en, StringComparison.Ordinal);
            var open = scenario.IndexOf('"', key + score.Length + 3);
            var close = scenario.IndexOf('"', open + 1);
            return scenario.Substring(open + 1, close - open - 1);
        }
    }
}
