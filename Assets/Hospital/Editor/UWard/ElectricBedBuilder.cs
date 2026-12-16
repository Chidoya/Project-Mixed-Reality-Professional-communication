using System.IO;
using ProCommVR.Hospital.BedsideActions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Editor
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 36): an electric hospital bed built from primitives, in place of the Kenney
    /// bedSingle in every bay of the U-ward (UWardBuilder.BuildRoomPrefab). Same footprint and mattress height as the Kenney
    /// bed, so the nightstand, chair, curtains and Anchor_Laying stay where they were. Parts (local, foot end at +Z like the
    /// Kenney bed, origin on the floor in the middle):
    /// <list type="bullet">
    /// <item>Frame, Leg_*, Wheel_*, Headboard, Footboard, ControlBox, Mattress_Foot, Rail_*: fixed;</item>
    /// <item>HeadSection: the hinge (rotates around its x, <see cref="ElectricBed"/>) with Mattress_Head and Pillow;</item>
    /// <item>Remote (pivot at its top) with Body, Button_Up, Button_Down, hanging on the outside of the footboard, and a
    /// Cord from CordAnchor on the footboard.</item>
    /// </list>
    /// Every bed gets an <see cref="ElectricBed"/> (the hinge); <see cref="MakeInteractive"/> adds the motor sound and a
    /// working remote (only room 1A of Prototype1, BedsideActionsSetup).
    /// </summary>
    public static class ElectricBedBuilder
    {
        public const string MotorClipPath = "Assets/Hospital/Audio/Bed/BedMotor.wav";
        private const string MaterialFolder = "Assets/Hospital/Materials";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const float MattressThickness = 0.14f;
        private const float PillowThickness = 0.08f;
        private const float HeadEndInset = 0.07f;
        private const float FootEndInset = 0.09f;
        /// <summary>
        /// The hinge, from the middle of the bed towards the foot end (negative: towards the head), at the top of the mattress.
        /// A lying patient (LyingPoseFit, centred on Anchor_Laying) has his lower spine about 0.22 m towards the head; the
        /// hinge sits about 0.08 m past it, so his back (turned around the spine by BedPosture) stays on the raised mattress
        /// within a few cm from 0 to 60 degrees (roadmap 36 check, 2026-12-14).
        /// </summary>
        private const float HingePastMiddle = -0.3f;
        private const float RemoteFromSide = 0.15f;
        private const float CordThickness = 0.006f;

        /// <summary>Names of the parts that move (never static).</summary>
        public static bool IsMoving(Transform t) => t.name == "HeadSection" || t.name == "Remote" || t.name == "Cord";

        /// <summary>
        /// Builds the bed under parent. length and width: the footprint (z and x), mattressHeight: the top of the mattress
        /// above the floor. The bed's origin is the middle of its footprint on the floor, the foot end at local +Z.
        /// </summary>
        public static GameObject Build(Transform parent, string name, float length, float width, float mattressHeight)
        {
            var bed = new GameObject(name);
            bed.transform.SetParent(parent, false);
            var t = bed.transform;
            var frameMat = Mat("BedFrame", new Color(0.86f, 0.87f, 0.88f), 0.3f, 0.45f);
            var darkMat = Mat("BedDark", new Color(0.22f, 0.23f, 0.25f), 0f, 0.3f);
            var boardMat = Mat("BedBoard", new Color(0.62f, 0.74f, 0.80f), 0f, 0.35f);
            var mattressMat = Mat("BedMattress", new Color(0.93f, 0.95f, 0.96f), 0f, 0.15f);
            var pillowMat = Mat("BedPillow", new Color(0.98f, 0.98f, 0.98f), 0f, 0.1f);

            var frameTop = mattressHeight - MattressThickness;
            var halfL = length / 2f;
            var halfW = width / 2f;

            // Frame, legs and wheels
            Box("Frame", t, new Vector3(0f, frameTop - 0.04f, 0f), new Vector3(width - 0.06f, 0.08f, length - 0.12f), frameMat);
            var legHeight = frameTop - 0.08f - 0.1f;
            foreach (var (x, z, id) in new[] { (-1f, -1f, "HL"), (1f, -1f, "HR"), (-1f, 1f, "FL"), (1f, 1f, "FR") })
            {
                var at = new Vector3(x * (halfW - 0.1f), 0f, z * (halfL - 0.18f));
                Box($"Leg_{id}", t, at + Vector3.up * (0.1f + legHeight / 2f), new Vector3(0.05f, legHeight, 0.05f), frameMat);
                var wheel = Primitive(PrimitiveType.Cylinder, $"Wheel_{id}", t, at + Vector3.up * 0.05f, new Vector3(0.1f, 0.015f, 0.1f), darkMat);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Box("ControlBox", t, new Vector3(0f, frameTop - 0.13f, halfL - 0.35f), new Vector3(0.16f, 0.07f, 0.1f), darkMat);

            // Head and foot boards
            Box("Headboard", t, new Vector3(0f, 0.6f, -halfL + 0.03f), new Vector3(width, 0.7f, 0.04f), boardMat);
            const float footboardTop = 0.8f;
            Box("Footboard", t, new Vector3(0f, (0.3f + footboardTop) / 2f, halfL - 0.07f), new Vector3(width, footboardTop - 0.3f, 0.04f), boardMat);

            // Mattress: a fixed foot part and the head section on its hinge
            var hingeZ = HingePastMiddle;
            var headLength = hingeZ - (-halfL + HeadEndInset);
            var footLength = halfL - FootEndInset - hingeZ;
            Box("Mattress_Foot", t, new Vector3(0f, frameTop + MattressThickness / 2f, hingeZ + footLength / 2f),
                new Vector3(width - 0.08f, MattressThickness, footLength), mattressMat);
            var hinge = new GameObject("HeadSection").transform;
            hinge.SetParent(t, false);
            hinge.localPosition = new Vector3(0f, mattressHeight, hingeZ);
            Box("Mattress_Head", hinge, new Vector3(0f, -MattressThickness / 2f, -headLength / 2f),
                new Vector3(width - 0.08f, MattressThickness, headLength), mattressMat);
            Box("Pillow", hinge, new Vector3(0f, PillowThickness / 2f, -headLength + 0.24f),
                new Vector3(width - 0.35f, PillowThickness, 0.38f), pillowMat);

            // Side rails along his upper body (not along his legs: on the getting_up start he sits on the edge there)
            var railTop = mattressHeight + 0.2f;
            var railFrom = -halfL + 0.15f;
            var railTo = hingeZ - 0.1f;
            foreach (var (side, id) in new[] { (-1f, "Left"), (1f, "Right") })
            {
                var x = side * (halfW - 0.015f);
                Box($"Rail_{id}", t, new Vector3(x, railTop, (railFrom + railTo) / 2f), new Vector3(0.03f, 0.03f, railTo - railFrom), frameMat);
                foreach (var (z, post) in new[] { (railFrom + 0.05f, "A"), (railTo - 0.05f, "B") })
                    Box($"Rail_{id}_Post{post}", t, new Vector3(x, (frameTop + railTop) / 2f, z), new Vector3(0.025f, railTop - frameTop, 0.025f), frameMat);
            }

            // The remote on the outside of the footboard (towards the student at the foot end), on the chair side when the
            // bed stands with its head against the outer wall (local -X), and its cord
            AddRemote(t, -(halfW - RemoteFromSide), footboardTop, halfL - 0.05f);

            bed.AddComponent<ElectricBed>().Configure(hinge, null);
            Physics.SyncTransforms();
            return bed;
        }

        /// <summary>
        /// hospital-kit: the remote hangs 10 cm under the footboard top (boardTop) on its outside (boardOutside, local z), at
        /// local x; its cord runs from CordAnchor on the footboard (2 cm inside) to the remote's top.
        /// </summary>
        private static void AddRemote(Transform t, float x, float boardTop, float boardOutside)
        {
            var remoteMat = Mat("BedRemote", new Color(0.92f, 0.92f, 0.9f), 0f, 0.4f);
            var darkMat = Mat("BedDark", new Color(0.22f, 0.23f, 0.25f), 0f, 0.3f);
            var remote = new GameObject("Remote").transform;
            remote.SetParent(t, false);
            remote.localPosition = new Vector3(x, boardTop - 0.1f, boardOutside + 0.0125f);
            Box("Body", remote, new Vector3(0f, -0.07f, 0f), new Vector3(0.06f, 0.14f, 0.025f), remoteMat);
            Box("Button_Up", remote, new Vector3(0f, -0.035f, 0.016f), new Vector3(0.042f, 0.032f, 0.01f),
                Mat("BedButtonUp", new Color(0.2f, 0.62f, 0.35f), 0f, 0.5f));
            Box("Button_Down", remote, new Vector3(0f, -0.09f, 0.016f), new Vector3(0.042f, 0.032f, 0.01f),
                Mat("BedButtonDown", new Color(0.25f, 0.42f, 0.75f), 0f, 0.5f));
            var anchor = new GameObject("CordAnchor").transform;
            anchor.SetParent(t, false);
            anchor.localPosition = new Vector3(x, boardTop, boardOutside - 0.02f);
            var cord = Primitive(PrimitiveType.Cylinder, "Cord", t, Vector3.zero, Vector3.one, darkMat);
            Object.DestroyImmediate(cord.GetComponent<Collider>());
            cord.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var from = anchor.localPosition;
            var to = remote.localPosition;
            cord.transform.localPosition = (from + to) / 2f;
            cord.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            cord.transform.localScale = new Vector3(CordThickness, Vector3.Distance(from, to) / 2f, CordThickness);
        }

        // ---- hospital-kit: the bed of the hospital download ---------------------------------------------------------

        /// <summary>The download's bed made electric (HospitalKitSetup). Null until ProCommVR > Setup > Hospital Kit ran.</summary>
        public static GameObject KitBedPrefab => HospitalKitSetup.LoadPrefab("Bed");

        /// <summary>
        /// hospital-kit: the bed of the hospital download (full detail, 2.15 m, mattress at 0.57 m) with the same working
        /// parts as <see cref="Build"/>: HeadSection (Mattress_Head and Pillow on the hinge), the remote with its cord on
        /// the footboard (FootboardTop in the prefab) and ElectricBed. Origin in the middle of its footprint on the floor,
        /// foot end at +Z. Mesh colliders on its parts (the frame, the mattress, the pillow), none on the cord.
        /// </summary>
        public static GameObject BuildKit(Transform parent, string name)
        {
            var prefab = KitBedPrefab ?? throw new System.InvalidOperationException(
                "[ElectricBedBuilder] No kit bed: run ProCommVR > Setup > Hospital Kit first.");
            var bed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(bed, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            bed.name = name;
            var t = bed.transform;
            foreach (var filter in bed.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.GetComponent<Collider>() == null)
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            var board = t.Find("FootboardTop") ?? throw new System.InvalidOperationException("[ElectricBedBuilder] The kit bed has no FootboardTop.");
            AddRemote(t, board.localPosition.x, board.localPosition.y, board.localPosition.z);
            bed.AddComponent<ElectricBed>().Configure(t.Find("HeadSection"), null);
            Physics.SyncTransforms();
            return bed;
        }

        /// <summary>The top of the mattress of a bed from <see cref="BuildKit"/>, in its parent's space (the hinge's height).</summary>
        public static float MattressTop(GameObject bed) => bed.transform.localPosition.y + bed.transform.Find("HeadSection").localPosition.y;

        /// <summary>
        /// Makes one bed work: the motor sound on the bed, the remote grabbable (grip) with two laser buttons and labels.
        /// Returns the remote. Safe to call twice (returns the existing one).
        /// </summary>
        public static BedRemote MakeInteractive(GameObject bed)
        {
            var electric = bed.GetComponent<ElectricBed>() ?? throw new System.InvalidOperationException($"{bed.name} is not an electric bed.");
            var remote = bed.transform.Find("Remote") ?? throw new System.InvalidOperationException($"{bed.name} has no Remote.");
            var existing = remote.GetComponent<BedRemote>();
            if (existing != null)
                return existing;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MotorClipPath);
            if (clip == null)
                Debug.LogWarning($"[ElectricBedBuilder] No motor clip at {MotorClipPath} (run Tools/AiServer/tools/gen_bed_motor.py).");
            var motor = electric.HeadSection.gameObject.AddComponent<AudioSource>();
            motor.clip = clip;
            motor.loop = true;
            motor.playOnAwake = false;
            motor.spatialBlend = 1f;
            motor.minDistance = 0.5f;
            motor.maxDistance = 8f;
            motor.volume = 0.6f;
            var serialized = new SerializedObject(electric);
            serialized.FindProperty("_motor").objectReferenceValue = motor;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var body = remote.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var grab = remote.gameObject.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.colliders.Clear();
            grab.colliders.Add(remote.Find("Body").GetComponent<Collider>());

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            XRSimpleInteractable Button(string name, string text)
            {
                var button = remote.Find(name);
                Label(button, text, font);
                return button.gameObject.AddComponent<XRSimpleInteractable>();
            }
            var up = Button("Button_Up", "UP");
            var down = Button("Button_Down", "DOWN");

            var bedRemote = remote.gameObject.AddComponent<BedRemote>();
            bedRemote.Configure(electric, up, down, bed.transform.Find("CordAnchor"), bed.transform.Find("Cord"));
            return bedRemote;
        }

        /// <summary>A small label on the front (+Z) of a button. TextMeshPro is read from its back: forward away from the reader.</summary>
        private static void Label(Transform button, string text, TMP_FontAsset font)
        {
            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(button.parent, false);
            label.transform.localPosition = button.localPosition + new Vector3(0f, 0f, button.localScale.z / 2f + 0.001f);
            label.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            if (font != null)
                label.font = font;
            label.text = text;
            label.rectTransform.sizeDelta = new Vector2(0.04f, 0.03f);
            label.fontSize = 0.12f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localCenter, Vector3 size, Material mat) =>
            Primitive(PrimitiveType.Cube, name, parent, localCenter, size, mat);

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localCenter, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Loads a material from Assets/Hospital/Materials, or makes it with these values (an existing one is kept).</summary>
        private static Material Mat(string name, Color color, float metallic, float smoothness)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(MaterialFolder).Replace('\\', '/'), Path.GetFileName(MaterialFolder));
            mat = new Material(Shader.Find(LitShader));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
