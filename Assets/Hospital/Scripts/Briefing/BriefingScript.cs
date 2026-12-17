using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// shift-handover: what happens in the briefing room before the shift, as data. The tutorial is a list of steps; each
    /// step is a line of a colleague (text + clip) and a condition the player has to meet before the next step (try the
    /// control). The texts come from Assets/Hospital/Data/Briefing/BriefingLines.json (BriefingSetup fills them), the clips
    /// from Tools/AiServer/tools/gen_briefing_lines.py. The night nurse's handover itself is not here: it changes per day
    /// and comes from the AI server (scenario "handover" block, spoken with /speak).
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Briefing/Briefing Script", fileName = "BriefingScript")]
    public class BriefingScript : ScriptableObject
    {
        /// <summary>What the player has to do before the next step starts.</summary>
        public enum Condition
        {
            /// <summary>Nothing: the next step starts when the line is done.</summary>
            None,
            /// <summary>Walk (the head moved Move Distance from where the step started).</summary>
            Moved,
            /// <summary>Select the handover sheet on the table with the laser and the trigger.</summary>
            SelectedSheet,
            /// <summary>Speak (the microphone hears speech for Speech Seconds), no turn is sent to the AI.</summary>
            Spoke,
            /// <summary>Press Y: the player looks through the colleague's eyes.</summary>
            PovEntered,
            /// <summary>Press Y again: back in the own view.</summary>
            PovLeft,
            /// <summary>Turn with the right joystick (the rig turned Turn Degrees from where the step started).</summary>
            Turned,
            /// <summary>Turn a page of the clipboard (laser on the arrow + trigger).</summary>
            ClipboardPage,
            /// <summary>Press X twice: the clipboard is put away and taken in the hand again.</summary>
            ClipboardCarry,
            /// <summary>playtest 2026-12-14: grab the cup (grip) and bring it to the colleague's hand, as with the patient.</summary>
            HandedOver,
        }

        /// <summary>Which controller shows the hint of a step.</summary>
        public enum Hand { None, Left, Right }

        [Serializable]
        public class Line
        {
            [TextArea] public string Text;
            public AudioClip Clip;
            public bool Present => !string.IsNullOrEmpty(Text) || Clip != null;
        }

        [Serializable]
        public class Step
        {
            [Tooltip("A short id (for tests and the log), e.g. move, select, talk, pov_in.")]
            public string Id;
            public Line Say = new Line();
            public Condition WaitFor = Condition.None;
            [Tooltip("Shown on the controller (or under the subtitle with Hand None) while the step waits.")]
            public string Hint;
            public Hand HintOn = Hand.None;
            [Tooltip("briefing-polish: the button that lights up on the Hint On controller (and vibrates).")]
            public ControllerButtonHighlight.Button Button = ControllerButtonHighlight.Button.None;
            [Tooltip("Said when the player did it (optional, e.g. \"Good.\").")]
            public Line Done = new Line();
            [Tooltip("Said again after Timeout Seconds when the player has not done it yet.")]
            public Line Repeat = new Line();
            [Min(3f)] public float TimeoutSeconds = 20f;
            [Tooltip("After this many timeouts the Give Up line is said and the tutorial goes on (never stuck).")]
            [Min(0)] public int GiveUpAfter;
            public Line GiveUp = new Line();
        }

        [Header("Speakers")]
        [Tooltip("The colleague who explains the controls.")]
        public string TutorName = "Alex";
        [Tooltip("The colleague of the night shift who gives the handover (the server's handover.speaker when empty).")]
        public string NightNurseName = "Sam";

        [Header("Tutorial")]
        public List<Step> Steps = new List<Step>();

        [Header("In the colleague's eyes (the Y step)")]
        [Tooltip("Trust the aura shows while the player looks through the colleague's eyes (gold from 60).")]
        [Range(0f, 100f)] public float DemoTrust = 70f;
        [Tooltip("What the colleague thinks, whispered when the player enters his view.")]
        public Line ColleagueThought = new Line();
        [Tooltip("Said in the colleague's view after the thought (explains the white figure and the aura).")]
        public Line InView = new Line();

        [Header("Handover")]
        [Tooltip("Said by the tutor before the night nurse starts.")]
        public Line HandoverIntro = new Line();
        [Tooltip("When the AI server has no handover (not ready): one line instead.")]
        public Line HandoverFallback = new Line();
        [Tooltip("Pause between two lines of the handover, seconds.")]
        [Min(0f)] public float PauseBetweenLines = 0.35f;
        [Tooltip("Without a clip: seconds a subtitle stays per character of text (and at least 2 s).")]
        [Min(0f)] public float SubtitleSecondsPerChar = 0.06f;
        [Tooltip("briefing-polish: a spoken line longer than this is shown in parts in the speech bubble.")]
        [Min(20)] public int BubbleMaxChars = 90;

        [Header("Skip the tutorial (roadmap 37)")]
        [Tooltip("Shown on the whiteboard during the tutorial. The handover of the night nurse is never skipped.")]
        [TextArea] public string SkipHint = "Hold <b>B</b> on your right controller to skip the tutorial";
        [Tooltip("How long B must be held to skip, seconds (a short press does nothing).")]
        [Min(0.2f)] public float SkipHoldSeconds = 1f;

        [Header("Conditions")]
        [Min(0.1f)] public float MoveDistance = 0.6f;
        [Min(5f)] public float TurnDegrees = 25f;
        [Min(0.1f)] public float SpeechSeconds = 0.5f;

        public Step Find(string id) => Steps.Find(s => s.Id == id);
    }
}
