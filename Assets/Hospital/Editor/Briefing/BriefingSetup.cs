using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Player;
using ProCommVR.Pov;
using ProCommVR.Testing;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ProCommVR.Hospital.Briefing.Editor
{
    /// <summary>
    /// shift-handover: the briefing room of Prototype1, called once from LiamPrototype1Setup (after the debrief, which
    /// owns the same room). In the U-ward's BriefingRoom: two colleagues and the night nurse sit at the table on the
    /// chairs far from the doctor's place, the player stands at the other side (behind a chair), a handover sheet lies in
    /// front of the player. Adds the <see cref="BriefingDirector"/> (tutorial steps from BriefingLines.json, clips from
    /// gen_briefing_lines.py), the <see cref="ColleaguePov"/> (Y into the colleague's eyes), a subtitle panel, a hint on
    /// each controller and "Replay handover" on the clipboard's Case page, and hooks the start computer to the briefing.
    /// </summary>
    public static class BriefingSetup
    {
        private const string LogPrefix = "[Briefing] ";
        private const string LinesPath = "Assets/Hospital/Data/Briefing/BriefingLines.json";
        private const string ScriptPath = "Assets/Hospital/Data/Briefing/BriefingScript.asset";
        private const string AudioFolder = "Assets/Hospital/Audio/Briefing";
        private const string CharacterFolder = "Assets/Character";
        private const float HipsAboveSeat = 0.12f;   // as AiTalkSceneBuilder.SitOn
        private const float SeatBackOffset = 0.05f;
        private const float DefaultSeatHeight = 0.45f;

        public static BriefingDirector AddToScene(Transform prototype)
        {
            var script = EnsureScript();
            var origin = Object.FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include);
            var npc = Object.FindAnyObjectByType<AiNpc>(FindObjectsInactive.Include);
            if (origin == null || npc == null)
                throw new System.InvalidOperationException(LogPrefix + "Prototype1 needs its XR rig and AI patient first.");
            var fade = origin.Camera.GetComponentInChildren<ScreenFade>(true);
            var avatar = origin.GetComponentInChildren<PlayerAvatar>(true)
                         ?? Object.FindAnyObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
            var reputation = Object.FindAnyObjectByType<PatientReputation>(FindObjectsInactive.Include);
            var pov = Object.FindAnyObjectByType<PovController>(FindObjectsInactive.Include);
            var switchAction = pov != null
                ? new SerializedObject(pov).FindProperty("_switchAction").objectReferenceValue as InputActionReference
                : null;
            if (switchAction == null)
                Debug.LogWarning(LogPrefix + "no Switch Pov action (PovController): Y does nothing in the tutorial.");

            // ---- The room: table, board side (the doctor's), chairs ----
            var room = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "BriefingRoom" && t.Find("Furniture/Table") != null);
            if (room == null)
                throw new System.InvalidOperationException(LogPrefix + "No BriefingRoom with Furniture/Table in the ward.");
            var table = Bounds(room.Find("Furniture/Table"));
            var board = Bounds(room.Find("Whiteboard/Board") ?? room.Find("Whiteboard"));
            var toPlayer = Flat(table.center - board.center).normalized;  // from the board over the table
            var floor = table.min.y;
            var center = new Vector3(table.center.x, floor, table.center.z);
            var chairs = room.Find("Furniture").Cast<Transform>().Where(t => t.name.StartsWith("Chair_")).ToList();
            var boardSide = chairs.Where(c => Vector3.Dot(c.position - center, toPlayer) < 0f).ToList();
            var playerSide = chairs.Where(c => Vector3.Dot(c.position - center, toPlayer) > 0f).ToList();
            if (boardSide.Count < 2 || playerSide.Count < 2)
                throw new System.InvalidOperationException(LogPrefix + $"expected chairs on both sides of the table ({boardSide.Count}/{playerSide.Count}).");
            // Away from the doctor's place (she stands on the board side during the debrief).
            var doctor = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "Doctor (table, board side)");
            var away = doctor != null ? doctor.position : center - toPlayer;
            var far = boardSide.OrderByDescending(c => Flat(c.position - away).sqrMagnitude).Take(2)
                .OrderBy(c => Flat(c.position - center).sqrMagnitude).ToList();
            var nurseChair = far[0];   // nearer the middle: the night nurse, opposite the player
            var tutorChair = far[1];   // the outer one: the colleague who explains
            var playerChair = Nearest(playerSide, Mirror(nurseChair.position, center, toPlayer));
            // The third colleague sits next to the player, on the side away from the tutor, so the tutor sees the player.
            var tutorMirror = Mirror(tutorChair.position, center, toPlayer);
            var extraChair = playerSide.Where(c => c != playerChair)
                .OrderBy(c => Flat(c.position - playerChair.position).sqrMagnitude).Take(2)
                .OrderByDescending(c => Flat(c.position - tutorMirror).sqrMagnitude).First();

            var old = prototype.Find("Briefing (shift handover)");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Briefing (shift handover)").transform;
            root.SetParent(prototype, false);
            var cast = new GameObject("Cast").transform;
            cast.SetParent(root, false);

            // ---- The colleagues ----
            var tutor = Sit("Nurse_Male_White", "Tutor (Alex)", cast, tutorChair, toPlayer);
            var nurse = Sit("Nurse_Female_Scrubs", "Night Nurse (Sam)", cast, nurseChair, toPlayer);
            var colleague = Sit("Nurse_Female_White", "Colleague", cast, extraChair, -toPlayer);
            var tutorVoice = Voice(tutor, "Voice");
            var nurseVoice = Voice(nurse, "Voice");

            // ---- The player's place: behind the chair, facing the colleagues ----
            var seat = new GameObject("Player Spot (briefing)").transform;
            seat.SetParent(root, false);
            seat.SetPositionAndRotation(new Vector3(playerChair.position.x, floor, playerChair.position.z) + toPlayer * 0.45f,
                Quaternion.LookRotation(-toPlayer, Vector3.up));

            // ---- The handover sheet on the table, in front of the player ----
            var top = table.max.y;
            var sheetPos = new Vector3(playerChair.position.x, top + 0.004f, playerChair.position.z)
                           - toPlayer * (Vector3.Distance(Flat(playerChair.position), Flat(center)) - 0.25f);
            var sheet = Sheet(cast, sheetPos, toPlayer);

            // ---- playtest 2026-12-14: a cup to practise handing something over (grip), to the colleague next to the player ----
            var handOver = PracticeCup(cast, colleague, sheetPos + Flat(extraChair.position - playerChair.position).normalized * 0.3f);

            // ---- Subtitles and hints ----
            var (panel, subtitle, hintBelow) = SubtitlePanel(root);
            var leftHint = ControllerHint(origin, "Left Controller", "Briefing Hint (left)");
            var rightHint = ControllerHint(origin, "Right Controller", "Briefing Hint (right)");
            var povHint = WorldText(root, "Colleague View Hint", "<b>Y</b>: back to your own eyes", new Vector2(700f, 90f), 46f);
            povHint.SetActive(false);
            // roadmap 37: on the whiteboard, facing the player, during the tutorial only: how to skip it
            var skipHint = WorldText(root, "Skip Tutorial Hint (whiteboard)", "", new Vector2(900f, 110f), 42f);
            skipHint.transform.SetPositionAndRotation(new Vector3(board.center.x, board.max.y - 0.12f, board.center.z) + toPlayer * 0.03f,
                Quaternion.LookRotation(-toPlayer, Vector3.up));
            // roadmap 61 (playtest 2026-12-17): not only on the whiteboard but always in view, low in the field of view
            skipHint.name = "Skip Tutorial Hint (in view)";
            skipHint.transform.localScale = Vector3.one * 0.0004f;
            skipHint.AddComponent<ProCommVR.Hospital.Briefing.HeadLockedHint>()
                .Configure(origin.Camera.transform, 1.1f, 0.32f);
            skipHint.SetActive(false);
            // briefing-polish: the button lights up on the controller, the lines float above the speaker
            var leftHighlight = ButtonHighlight(origin, "Left Controller");
            var rightHighlight = ButtonHighlight(origin, "Right Controller");
            var tutorBubble = Bubble(cast, tutor, "Speech Bubble (tutor)");
            var nurseBubble = Bubble(cast, nurse, "Speech Bubble (night nurse)");

            // ---- A voice near the player for the replay in the lobby ----
            var lobbyVoice = new GameObject("Briefing Replay Voice").AddComponent<AudioSource>();
            lobbyVoice.transform.SetParent(origin.Camera.transform, false);
            lobbyVoice.playOnAwake = false;
            lobbyVoice.spatialBlend = 0f;

            // ---- Colleague's eyes ----
            var colleaguePov = root.gameObject.AddComponent<ColleaguePov>();
            Set(colleaguePov, "_colleague", tutor.GetComponent<Animator>());
            Set(colleaguePov, "_origin", origin);
            Set(colleaguePov, "_fade", fade);
            Set(colleaguePov, "_avatar", avatar);
            Set(colleaguePov, "_reputation", reputation);
            Set(colleaguePov, "_switchAction", switchAction);
            Set(colleaguePov, "_hint", povHint);

            // ---- The director ----
            var director = root.gameObject.AddComponent<BriefingDirector>();
            Set(director, "_script", script);
            Set(director, "_origin", origin);
            Set(director, "_fade", fade);
            Set(director, "_seat", seat);
            Set(director, "_cast", cast.gameObject);
            Set(director, "_tutorVoice", tutorVoice);
            Set(director, "_nurseVoice", nurseVoice);
            Set(director, "_lobbyVoice", lobbyVoice);
            Set(director, "_pov", colleaguePov);
            Set(director, "_microphone", Object.FindAnyObjectByType<VoiceActivityTalk>(FindObjectsInactive.Include));
            Set(director, "_case", Object.FindAnyObjectByType<ScenarioBriefing>(FindObjectsInactive.Include));
            Set(director, "_npc", npc);
            Set(director, "_sheet", sheet);
            Set(director, "_handOver", handOver);
            Set(director, "_clipboard", Object.FindAnyObjectByType<ProCommVR.Testing.DevClipboard>(FindObjectsInactive.Include));
            Set(director, "_subtitlePanel", panel);
            Set(director, "_subtitle", subtitle);
            Set(director, "_hintBelow", hintBelow);
            Set(director, "_leftHint", leftHint);
            Set(director, "_rightHint", rightHint);
            Set(director, "_tutorBubble", tutorBubble);
            Set(director, "_nurseBubble", nurseBubble);
            Set(director, "_leftHighlight", leftHighlight);
            Set(director, "_rightHighlight", rightHighlight);
            Set(director, "_skipHint", skipHint);

            // ---- The start computer goes through the briefing ----
            var start = Object.FindAnyObjectByType<AiShiftStartButton>(FindObjectsInactive.Include);
            if (start != null)
                Set(start, "_briefing", director);
            else
                Debug.LogWarning(LogPrefix + "no start computer (AiShiftStartButton): the briefing never runs.");

            // ---- Replay on the clipboard's Case page ----
            AddReplayButton(director);

            Debug.Log(LogPrefix + $"briefing room: tutor on {tutorChair.name}, night nurse on {nurseChair.name}, player at {playerChair.name}, " +
                      $"{script.Steps.Count} tutorial steps, start computer hooked: {start != null}.");
            return director;
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The script asset from BriefingLines.json

        [System.Serializable]
        private class LinesFile
        {
            public string tutor_name;
            public string night_nurse_name;
            public float demo_trust = 70f;
            public string skip_hint;
            public float skip_hold_seconds = 1f;
            public StepData[] steps;
            public string colleague_thought;
            public string in_view;
            public string handover_intro;
            public string handover_fallback;
        }

        [System.Serializable]
        private class StepData
        {
            public string id;
            public string say;
            public string wait_for;
            public string hint;
            public string hint_on;
            public string button;
            public string done;
            public string repeat;
            public float timeout = 20f;
            public int give_up_after;
            public string give_up;
        }

        /// <summary>BriefingScript.asset, filled from BriefingLines.json and the clips (missing clips: subtitles only).</summary>
        public static BriefingScript EnsureScript()
        {
            var json = File.ReadAllText(LinesPath);
            var data = JsonUtility.FromJson<LinesFile>(json);
            var script = AssetDatabase.LoadAssetAtPath<BriefingScript>(ScriptPath);
            if (script == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScriptPath));
                script = ScriptableObject.CreateInstance<BriefingScript>();
                AssetDatabase.CreateAsset(script, ScriptPath);
            }
            script.TutorName = string.IsNullOrEmpty(data.tutor_name) ? "Alex" : data.tutor_name;
            script.NightNurseName = string.IsNullOrEmpty(data.night_nurse_name) ? "Sam" : data.night_nurse_name;
            // roadmap 37: the sign that says how to skip the tutorial
            if (!string.IsNullOrEmpty(data.skip_hint))
                script.SkipHint = data.skip_hint;
            script.SkipHoldSeconds = Mathf.Max(0.2f, data.skip_hold_seconds);
            script.DemoTrust = data.demo_trust;
            script.Steps = new List<BriefingScript.Step>();
            var missing = 0;
            foreach (var s in data.steps ?? new StepData[0])
            {
                script.Steps.Add(new BriefingScript.Step
                {
                    Id = s.id,
                    Say = Line(s.say, $"step_{s.id}_say", ref missing),
                    WaitFor = System.Enum.TryParse(s.wait_for, out BriefingScript.Condition c) ? c : BriefingScript.Condition.None,
                    Hint = s.hint ?? "",
                    HintOn = System.Enum.TryParse(s.hint_on, out BriefingScript.Hand h) ? h : BriefingScript.Hand.None,
                    Button = System.Enum.TryParse(s.button, out ControllerButtonHighlight.Button b) ? b : ControllerButtonHighlight.Button.None,
                    Done = Line(s.done, $"step_{s.id}_done", ref missing),
                    Repeat = Line(s.repeat, $"step_{s.id}_repeat", ref missing),
                    TimeoutSeconds = s.timeout > 0f ? s.timeout : 20f,
                    GiveUpAfter = s.give_up_after,
                    GiveUp = Line(s.give_up, $"step_{s.id}_give_up", ref missing),
                });
            }
            script.ColleagueThought = Line(data.colleague_thought, "colleague_thought", ref missing);
            script.InView = Line(data.in_view, "in_view", ref missing);
            script.HandoverIntro = Line(data.handover_intro, "handover_intro", ref missing);
            script.HandoverFallback = Line(data.handover_fallback, "handover_fallback", ref missing);
            EditorUtility.SetDirty(script);
            AssetDatabase.SaveAssets();
            if (missing > 0)
                Debug.LogWarning(LogPrefix + $"{missing} lines have no clip yet: run Tools/AiServer/tools/gen_briefing_lines.py.");
            return script;
        }

        private static BriefingScript.Line Line(string text, string key, ref int missing)
        {
            if (string.IsNullOrEmpty(text))
                return new BriefingScript.Line();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{key}.wav");
            if (clip == null)
                missing++;
            return new BriefingScript.Line { Text = text, Clip = clip };
        }

        // ---------------------------------------------------------------------------------------------------------------
        // Characters

        /// <summary>A character from Assets/Character, sitting on the chair, facing <paramref name="face"/>.</summary>
        private static GameObject Sit(string prefabName, string name, Transform parent, Transform chair, Vector3 face)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterFolder}/{prefabName}/{prefabName}.prefab");
            if (prefab == null)
                throw new System.InvalidOperationException(LogPrefix + $"character {prefabName} not found.");
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            character.name = name;
            face = Flat(face).normalized;
            var seat = SeatPoint(chair);
            character.AddComponent<CharacterPose>().Configure("Sitting", 0f);
            var probe = Object.Instantiate(prefab);
            probe.hideFlags = HideFlags.DontSave;
            try
            {
                probe.transform.SetPositionAndRotation(new Vector3(seat.x, 0f, seat.z), Quaternion.LookRotation(face));
                if (!SamplePose(probe, "Sitting"))
                {
                    character.transform.SetPositionAndRotation(new Vector3(seat.x, chair.position.y, seat.z), Quaternion.LookRotation(face));
                    return character;
                }
                var animator = probe.GetComponent<Animator>();
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                var target = new Vector3(seat.x, seat.y + HipsAboveSeat, seat.z) - face * SeatBackOffset;
                probe.transform.position += target - hips;
                character.transform.SetPositionAndRotation(probe.transform.position, probe.transform.rotation);
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                    AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(probe);
            }
            return character;
        }

        /// <summary>The middle of the chair's seat: a ray down onto the chair's own colliders, else 0.45 m.</summary>
        private static Vector3 SeatPoint(Transform chair)
        {
            var b = Bounds(chair);
            var from = new Vector3(b.center.x, b.max.y + 1f, b.center.z);
            var best = float.NegativeInfinity;
            foreach (var collider in chair.GetComponentsInChildren<Collider>())
            {
                if (collider.Raycast(new Ray(from, Vector3.down), out var hit, 5f))
                    best = Mathf.Max(best, hit.point.y);
            }
            var y = best > b.min.y + 0.2f && best < b.min.y + 0.7f ? best : chair.position.y + DefaultSeatHeight;
            return new Vector3(b.center.x, y, b.center.z);
        }

        private static bool SamplePose(GameObject character, string state)
        {
            var animator = character.GetComponent<Animator>();
            var clip = animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == state)
                : null;
            if (clip == null)
            {
                Debug.LogWarning($"{LogPrefix}{character.name}: no animation '{state}'.");
                return false;
            }
            var position = character.transform.position;
            var rotation = character.transform.rotation;
            if (!AnimationMode.InAnimationMode())
                AnimationMode.StartAnimationMode();
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(character, clip, 0f);
            AnimationMode.EndSampling();
            character.transform.SetPositionAndRotation(position, rotation);
            return true;
        }

        private static AudioSource Voice(GameObject character, string name)
        {
            var animator = character.GetComponent<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var go = new GameObject(name);
            go.transform.SetParent(head != null ? head : character.transform, false);
            if (head == null)
                go.transform.localPosition = Vector3.up * 1.2f;
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.2f;
            source.maxDistance = 10f;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        // ---------------------------------------------------------------------------------------------------------------
        // Objects

        private static XRSimpleInteractable Sheet(Transform parent, Vector3 position, Vector3 toPlayer)
        {
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sheet.name = "Handover Sheet";
            sheet.transform.SetParent(parent, false);
            sheet.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-toPlayer, Vector3.up));
            sheet.transform.localScale = new Vector3(0.21f, 0.006f, 0.297f);
            var renderer = sheet.GetComponent<Renderer>();
            renderer.sharedMaterial = PaperMaterial();
            var interactable = sheet.AddComponent<XRSimpleInteractable>();
            var label = WorldText(sheet.transform, "Label", "<b>HANDOVER</b>\nRoom 1A", new Vector2(190f, 120f), 28f, transparent: true);
            var labelText = label.GetComponentInChildren<TMP_Text>(true);
            if (labelText != null)
                labelText.textWrappingMode = TextWrappingModes.NoWrap; // "HANDOVER" on one line
            // playtest 2026-12-14: the text was about 50x too big and off the sheet. The label lies flat (turned 90 degrees
            // about x), so its y runs along the sheet's z and its z along the sheet's y: undo the sheet's scale per axis
            // in that order (it was x, y, z).
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            label.transform.localScale = new Vector3(1f / 0.21f, 1f / 0.297f, 1f / 0.006f) * 0.001f;
            label.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            return interactable;
        }

        /// <summary>
        /// playtest 2026-12-14: the same glass and glow as the cup at the bedside; locked until the HandedOver step, then
        /// the player grabs it (grip) and brings it to the colleague's right hand.
        /// </summary>
        private static ProCommVR.Hospital.BedsideActions.HandOverItem PracticeCup(Transform cast, GameObject colleague, Vector3 onTable)
        {
            var cup = ProCommVR.Hospital.BedsideActions.Editor.BedsideProps.Glass("Practice Cup (hand it to your colleague)", cast, out _, out _);
            var half = ProCommVR.Hospital.BedsideActions.Editor.BedsideProps.GlassHeight / 2f;
            cup.transform.position = onTable + Vector3.up * (half + 0.001f);
            var body = cup.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var grab = cup.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.enabled = false;
            var hint = ProCommVR.Hospital.PatientPov.PatientDayCluesSetup.Cylinder("Hint (you may take it)", cast,
                cast.InverseTransformPoint(onTable + Vector3.up * 0.002f), new Vector3(0.14f, 0.004f, 0.14f),
                ProCommVR.Hospital.PatientPov.PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
            hint.SetActive(false);
            var animator = colleague != null ? colleague.GetComponentInChildren<Animator>() : null;
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
                Debug.LogWarning(LogPrefix + "the colleague has no right hand bone: the hand-over step cannot be done.");
            var item = cup.AddComponent<ProCommVR.Hospital.BedsideActions.HandOverItem>();
            item.Configure(hand, hint, null, new Vector3(0f, 0.05f, 0.05f));
            return item;
        }

        private static Material PaperMaterial()
        {
            const string path = "Assets/Hospital/Data/Briefing/HandoverSheet.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "HandoverSheet" };
            material.SetColor("_BaseColor", new Color(0.97f, 0.96f, 0.9f));
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static (GameObject panel, TMP_Text subtitle, TMP_Text hint) SubtitlePanel(Transform parent)
        {
            var canvas = Canvas(parent, "Briefing Subtitles", new Vector2(900f, 230f));
            var background = canvas.gameObject.AddComponent<Image>();
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            background.type = Image.Type.Sliced;
            background.color = new Color(0.05f, 0.06f, 0.08f, 0.82f);
            var subtitle = Text(canvas, "Subtitle", "", 34f, new Vector2(0f, 30f), new Vector2(860f, 160f), Color.white);
            subtitle.enableAutoSizing = true; // a long handover line gets smaller, never out of the panel
            subtitle.fontSizeMin = 20f;
            subtitle.fontSizeMax = 34f;
            var hint = Text(canvas, "Hint", "", 30f, new Vector2(0f, -80f), new Vector2(860f, 50f), new Color(1f, 0.83f, 0.35f));
            canvas.gameObject.SetActive(false);
            return (canvas.gameObject, subtitle, hint);
        }

        /// <summary>briefing-polish: a pulsing marker for the button to press, on one controller (off until a step uses it).</summary>
        private static ControllerButtonHighlight ButtonHighlight(XROrigin origin, string controller)
        {
            var hand = origin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == controller);
            if (hand == null)
            {
                Debug.LogWarning(LogPrefix + $"no {controller} in the rig: no button highlight.");
                return null;
            }
            foreach (var old in hand.GetComponentsInChildren<ControllerButtonHighlight>(true).ToArray())
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Briefing Button Highlight");
            go.transform.SetParent(hand, false);
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Marker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(go.transform, false);
            marker.transform.localScale = Vector3.one * 0.016f;
            var renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = HighlightMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker.SetActive(false);
            var highlight = go.AddComponent<ControllerButtonHighlight>();
            Set(highlight, "_controller", hand);
            Set(highlight, "_marker", marker.transform);
            return highlight;
        }

        private static Material HighlightMaterial()
        {
            const string path = "Assets/Hospital/Data/Briefing/ButtonHighlight.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "ButtonHighlight" };
            material.SetColor("_BaseColor", new Color(1f, 0.83f, 0.2f)); // the yellow of the hints
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>briefing-polish: a speech bubble that floats above a colleague's head (hidden until he speaks).</summary>
        private static SpeechBubble Bubble(Transform parent, GameObject character, string name)
        {
            var animator = character.GetComponent<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : character.transform;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = head.position + Vector3.up * 0.38f;
            // readable from the other side of the table (about 2.5 m): twice the size of the panel in front
            var panel = WorldText(root.transform, "Bubble", "", new Vector2(620f, 180f), 40f);
            panel.transform.localScale = Vector3.one * 0.0018f;
            var text = panel.GetComponentInChildren<TMP_Text>(true);
            text.color = Color.white;
            text.enableAutoSizing = true;
            text.fontSizeMin = 30f;
            text.fontSizeMax = 40f;
            panel.SetActive(false);
            var bubble = root.AddComponent<SpeechBubble>();
            Set(bubble, "_head", head);
            Set(bubble, "_panel", panel);
            Set(bubble, "_text", text);
            return bubble;
        }

        private static GameObject ControllerHint(XROrigin origin, string controller, string name)
        {
            var hand = origin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == controller);
            if (hand == null)
            {
                Debug.LogWarning(LogPrefix + $"no {controller} in the rig: its hint is not shown.");
                return null;
            }
            var go = WorldText(hand, name, "", new Vector2(420f, 110f), 34f);
            go.transform.localPosition = new Vector3(0f, 0.07f, 0.06f);
            go.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.0005f;
            go.SetActive(false);
            return go;
        }

        /// <summary>A small world-space canvas with one text, background dark unless transparent.</summary>
        private static GameObject WorldText(Transform parent, string name, string text, Vector2 size, float fontSize,
            bool transparent = false)
        {
            var canvas = Canvas(parent, name, size);
            if (!transparent)
            {
                var background = canvas.gameObject.AddComponent<Image>();
                background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                background.type = Image.Type.Sliced;
                background.color = new Color(0.05f, 0.06f, 0.08f, 0.85f);
            }
            Text(canvas, "Text", text, fontSize, Vector2.zero, size - new Vector2(20f, 10f),
                transparent ? new Color(0.15f, 0.15f, 0.18f) : new Color(1f, 0.83f, 0.35f));
            return canvas.gameObject;
        }

        private static RectTransform Canvas(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * 0.001f;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;
            go.AddComponent<CanvasScaler>();
            return rect;
        }

        private static TMP_Text Text(RectTransform parent, string name, string text, float fontSize, Vector2 position,
            Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private static void AddReplayButton(BriefingDirector director)
        {
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            var page = clipboard != null
                ? clipboard.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t => t.name == "Page Case")
                : null;
            if (page == null)
            {
                Debug.LogWarning(LogPrefix + "no clipboard Case page: no Replay handover button.");
                return;
            }
            var size = new Vector2(62f, 16f);
            // The root holds the Button and the script (always running); the child "Visual" holds what is seen and hit,
            // so the script can hide it outside the lobby.
            var go = new GameObject("Replay Handover", typeof(RectTransform), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(page, false);
            rect.anchoredPosition = new Vector2(70f, 128f);
            rect.sizeDelta = size;
            var visual = new GameObject("Visual", typeof(RectTransform), typeof(Image));
            var visualRect = (RectTransform)visual.transform;
            visualRect.SetParent(rect, false);
            visualRect.sizeDelta = size;
            var image = visual.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 6f;
            image.color = new Color(0.75f, 0.85f, 0.95f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var label = Text(visualRect, "Label", "Replay handover", 6.5f, Vector2.zero, size, new Color(0.1f, 0.1f, 0.14f));
            var replay = go.AddComponent<HandoverReplayButton>();
            Set(replay, "_director", director);
            Set(replay, "_visual", visual);
            Set(replay, "_label", label);
            Debug.Log(LogPrefix + "Replay handover on the clipboard's Case page.");
        }

        // ---------------------------------------------------------------------------------------------------------------

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException(LogPrefix + $"{target.GetType().Name} has no field {field}.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Bounds Bounds(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1))
                b.Encapsulate(r.bounds);
            return b;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 Mirror(Vector3 p, Vector3 center, Vector3 normal)
        {
            var d = Vector3.Dot(Flat(p - center), normal);
            return p - normal * (2f * d);
        }

        private static Transform Nearest(IEnumerable<Transform> chairs, Vector3 point) =>
            chairs.OrderBy(c => Flat(c.position - point).sqrMagnitude).First();
    }
}
