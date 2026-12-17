using System.Collections.Generic;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.PatientPov;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.BedsideActions.Editor
{
    /// <summary>
    /// bedside-actions: builds the two actions at the bed of a U-ward room (Prototype1, room 1A) and the
    /// <see cref="BedsideActions"/> that unlocks them when the AI patient accepts an offer:
    /// <list type="bullet">
    /// <item>give_water: a small cart at the foot of the bed (on the free side) with a jug and a cup to grab;</item>
    /// <item>sit_up: the remote of the electric bed (roadmap 36): raising the bed past half way after his yes; his upper body
    /// follows the head section (BedPosture). The spot on the mattress edge stays for the getting_up start.</item>
    /// </list>
    /// Called from LiamPrototype1Setup. Measured from the room (bed, Anchor_Laying), no fixed coordinates.
    /// </summary>
    public static class BedsideActionsSetup
    {
        private const string LogPrefix = "[BedsideActions] ";

        public static BedsideActions AddToRoom(Transform room, AiNpc npc)
        {
            var bed = room.Find("Furniture/Bed") ?? throw new System.InvalidOperationException($"{LogPrefix}{room.name} has no Furniture/Bed.");
            var laying = room.Find("Anchor_Laying") ?? throw new System.InvalidOperationException($"{LogPrefix}{room.name} has no Anchor_Laying.");
            var forward = Flat(room.forward);
            var right = Vector3.Cross(Vector3.up, forward);
            var bounds = ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(bed.gameObject);
            var length = Mathf.Abs(Vector3.Dot(bounds.size, forward));
            var halfWidth = Mathf.Abs(Vector3.Dot(bounds.extents, right));
            var floor = room.position.y;
            var mattress = laying.position.y;
            var center = new Vector3(bounds.center.x, floor, bounds.center.z);

            var root = new GameObject($"Bedside Actions ({room.name})");
            root.transform.SetParent(room, true);

            // ---- give_water: the cart and the cup ----
            var cart = new GameObject("Water Cart").transform;
            cart.SetParent(root.transform, false);
            cart.SetPositionAndRotation(center - forward * (length * 0.32f) + right * (halfWidth + 0.42f), Quaternion.LookRotation(forward));
            var metal = PatientDayCluesSetup.MaterialOf("CartMetal", new Color(0.78f, 0.8f, 0.82f), 0.5f);
            const float top = 0.8f;
            PatientDayCluesSetup.Part("Top", cart, new Vector3(0f, top, 0f), new Vector3(0.42f, 0.03f, 0.5f), metal);
            PatientDayCluesSetup.Part("Shelf", cart, new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.02f, 0.5f), metal);
            foreach (var (x, z) in new[] { (-0.19f, -0.23f), (0.19f, -0.23f), (-0.19f, 0.23f), (0.19f, 0.23f) })
                PatientDayCluesSetup.Part("Leg", cart, new Vector3(x, top / 2f, z), new Vector3(0.025f, top, 0.025f), metal);
            // playtest 2026-12-13: a real drinking glass and carafe (BedsideProps), and he drinks from the glass
            var carafe = BedsideProps.Carafe("Carafe", cart);
            carafe.transform.localPosition = new Vector3(-0.1f, top + 0.015f, 0.12f);
            var cup = BedsideProps.Glass("Water Cup (grab when he said yes)", cart, out var cupWater, out var cupRim);
            cup.transform.localPosition = new Vector3(0.08f, top + 0.015f + BedsideProps.GlassHeight / 2f, -0.05f);
            var body = cup.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var grab = cup.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.enabled = false;
            var hint = PatientDayCluesSetup.Cylinder("Hint (you may take it)", cart, new Vector3(0.08f, top + 0.017f, -0.05f),
                new Vector3(0.14f, 0.004f, 0.14f), PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
            hint.SetActive(false);
            var animator = npc.GetComponentInChildren<Animator>();
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
                Debug.LogWarning($"{LogPrefix}{npc.name} has no right hand bone: the cup cannot be given.");
            var waterCup = cup.AddComponent<WaterCup>();
            waterCup.Configure(hand, hint);

            // his face: anchors for the glasses and the cup, and the IK that brings the cup to his mouth
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Transform eyes = null, mouth = null;
            HandToMouthIK ik = null;
            if (head != null)
            {
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(npc.gameObject);
                (eyes, mouth) = BedsideProps.FaceAnchors(source != null ? source : npc.gameObject, head);
                BedsideProps.EnableIkPass(animator);
                ik = animator.GetComponent<HandToMouthIK>() ?? animator.gameObject.AddComponent<HandToMouthIK>();
            }
            else
                Debug.LogWarning($"{LogPrefix}{npc.name} has no head bone: he cannot drink or wear his glasses.");
            Transform cupRest = null;
            var standForCup = room.Find("Furniture/Nightstand");
            if (standForCup != null)
            {
                var sb = ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(standForCup.gameObject);
                cupRest = new GameObject("Cup Rest (nightstand)").transform;
                cupRest.SetParent(root.transform, false);
                cupRest.SetPositionAndRotation(new Vector3(sb.center.x + sb.extents.x * 0.35f, sb.max.y + BedsideProps.GlassHeight / 2f + 0.001f,
                    sb.center.z), Quaternion.LookRotation(forward));
            }
            if (mouth != null)
                cup.AddComponent<PatientUsesItem>().Configure(PatientUsesItem.Use.Drink, mouth, ik, cupRest, cupWater, cupRim);

            // ---- sit_up: the electric bed (roadmap 34 + 36): its remote works, raising it after his yes helps him sit up ----
            var electric = bed.GetComponent<ElectricBed>();
            RaiseBedAction raise = null;
            if (electric != null)
            {
                var remote = ProCommVR.Editor.ElectricBedBuilder.MakeInteractive(bed.gameObject);
                // A glowing frame around the remote: the plate is larger than the body (0.06 x 0.14) and sits just in front of the
                // footboard (the body's back is at z -0.0125), so its rim shows while the remote hangs there
                var remoteHint = PatientDayCluesSetup.Part("Hint (he said yes: raise the bed)", remote.transform, new Vector3(0f, -0.07f, -0.0105f),
                    new Vector3(0.12f, 0.21f, 0.004f), PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
                Object.DestroyImmediate(remoteHint.GetComponent<Collider>());
                remoteHint.SetActive(false);
                raise = remote.gameObject.AddComponent<RaiseBedAction>();
                raise.Configure(electric, remoteHint);
            }
            else
                Debug.LogWarning($"{LogPrefix}{room.name}: Furniture/Bed is not an electric bed (rebuild the U-ward): no sit_up.");

            // The getting_up start (PatientPresence): he sits on the edge of his bed without an action, and lies back when the
            // nurse keeps him safe. SitUpAction does that; it has no button any more (not bound to sit_up).
            var edge = new GameObject("Sit On Edge (getting_up start)");
            edge.transform.SetParent(root.transform, false);
            edge.AddComponent<XRSimpleInteractable>().enabled = false;
            var sitSpot = new GameObject("Sit Up Spot (hips, facing out)").transform;
            sitSpot.SetParent(root.transform, false);
            // On the nightstand side (the chair and the cart are on the other side), facing out: his legs hang beside the bed.
            sitSpot.SetPositionAndRotation(new Vector3(center.x, mattress, center.z) - forward * (length * 0.08f) - right * (halfWidth - 0.2f),
                Quaternion.LookRotation(-right));
            var sitOnEdge = edge.AddComponent<SitUpAction>();
            sitOnEdge.Configure(npc, npc.transform, sitSpot, null);

            // He sits up IN his bed: his upper body follows the head section (not while he sits on the edge).
            if (electric != null && animator != null && animator.isHuman)
            {
                var posture = animator.GetComponent<BedPosture>() ?? animator.gameObject.AddComponent<BedPosture>();
                posture.Configure(electric, animator, sitOnEdge);
            }

            // ---- patient-interrupts: his glasses on the nightstand (he may ask for them) ----
            HandOverItem glasses = null;
            var nightstand = room.Find("Furniture/Nightstand");
            if (nightstand != null)
            {
                var stand = ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(nightstand.gameObject);
                // playtest 2026-12-13: real reading glasses (BedsideProps), standing on their temples; he puts them on
                var frame = BedsideProps.Glasses("Glasses (hand them over when he asks)", root.transform);
                frame.transform.position = new Vector3(stand.center.x - stand.extents.x * 0.35f, stand.max.y + 0.024f, stand.center.z);
                frame.transform.rotation = Quaternion.LookRotation(-forward);
                var glassesBody = frame.AddComponent<Rigidbody>();
                glassesBody.isKinematic = true;
                glassesBody.useGravity = false;
                var glassesGrab = frame.AddComponent<XRGrabInteractable>();
                glassesGrab.movementType = XRBaseInteractable.MovementType.Kinematic;
                glassesGrab.throwOnDetach = false;
                glassesGrab.enabled = false;
                var glassesHint = PatientDayCluesSetup.Cylinder("Hint (he asked for them)", root.transform,
                    new Vector3(frame.transform.position.x, stand.max.y + 0.003f, frame.transform.position.z),
                    new Vector3(0.18f, 0.004f, 0.18f), PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
                glassesHint.transform.SetParent(root.transform, true);
                glassesHint.SetActive(false);
                glasses = frame.AddComponent<HandOverItem>();
                glasses.Configure(hand, glassesHint, null, new Vector3(0f, 0.05f, 0.05f));
                if (eyes != null)
                    frame.AddComponent<PatientUsesItem>().Configure(PatientUsesItem.Use.Wear, eyes);
            }
            else
                Debug.LogWarning($"{LogPrefix}{room.name} has no Furniture/Nightstand: no glasses.");

            // ---- phone-on-nightstand (roadmap 50): his phone always lies on the nightstand (no tablet any more). Handed
            // to him after his yes to a call (video_call) or while it rings (answer_phone); its screen then shows the call.
            // PatientPresence borrows it for the on_phone start (in his hand until his opening line).
            HandOverItem phone = null;
            if (nightstand != null)
            {
                var stand = ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(nightstand.gameObject);
                // playtest 2026-12-17: the phone lay on the cup's rest spot (x + 0.35), so the glass came back onto it.
                // Glasses left, cup right, the phone in the middle towards the front of the nightstand.
                var front = Mathf.Sign(forward.z == 0f ? 1f : forward.z);
                var phoneAt = new Vector3(stand.center.x, stand.max.y + 0.006f,
                    stand.center.z + front * Mathf.Max(0f, stand.extents.z - 0.085f));
                phone = BuildPhone(root.transform, hand, phoneAt, forward);
            }
            else
                Debug.LogWarning($"{LogPrefix}{room.name} has no Furniture/Nightstand: no phone.");

            var actions = root.AddComponent<BedsideActions>();
            var bindings = new List<BedsideActions.Binding>
            {
                new BedsideActions.Binding { Action = "give_water", Event = "gave_water", Target = waterCup },
                new BedsideActions.Binding { Action = "sit_up", Event = "helped_sit_up", Target = raise },
            };
            if (phone != null)
            {
                bindings.Add(new BedsideActions.Binding { Action = "video_call", Event = "video_call", Target = phone });
                bindings.Add(new BedsideActions.Binding { Action = "answer_phone", Event = "answered_phone", Target = phone });
            }
            if (glasses != null)
                bindings.Add(new BedsideActions.Binding { Action = "hand_glasses", Event = "handed_glasses", Target = glasses });
            actions.Configure(npc, bindings, electric, sitOnEdge);
            EditorUtility.SetDirty(actions);
            Debug.Log($"{LogPrefix}cart with a cup and the electric bed's remote in {room.name} (hand: {(hand != null ? hand.name : "none")}).");
            return actions;
        }

        /// <summary>The name of his phone in the bedside root (PatientPresenceSetup finds it by this name).</summary>
        public const string PhoneName = "Phone (his, hand it over after his yes or when it rings)";

        /// <summary>
        /// phone-on-nightstand: his phone, a dark slab with a lit screen lying face up at <paramref name="at"/>, as a
        /// <see cref="HandOverItem"/>: a glow ring when it may be taken, a warm "call" screen when he has it.
        /// </summary>
        public static HandOverItem BuildPhone(Transform parent, Transform hand, Vector3 at, Vector3 roomForward)
        {
            var phone = new GameObject(PhoneName);
            phone.transform.SetParent(parent, false);
            // Lying face up: its forward (the back of the phone) points down, its top toward the room's forward.
            phone.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.down, roomForward));
            var body = PatientDayCluesSetup.MaterialOf("PhoneBody", new Color(0.08f, 0.08f, 0.1f), 0.6f);
            var screen = PatientDayCluesSetup.EmissiveOf("PhoneScreen", new Color(0.55f, 0.75f, 1f), 1.2f);
            PatientDayCluesSetup.Part("Body", phone.transform, Vector3.zero, new Vector3(0.075f, 0.155f, 0.009f), body);
            PatientDayCluesSetup.Part("Screen", phone.transform, new Vector3(0f, 0f, -0.005f), new Vector3(0.068f, 0.142f, 0.001f), screen);
            var call = PatientDayCluesSetup.Part("Screen (video call)", phone.transform, new Vector3(0f, 0f, -0.0058f),
                new Vector3(0.068f, 0.142f, 0.001f), PatientDayCluesSetup.EmissiveOf("PhoneCall", new Color(0.95f, 0.8f, 0.55f), 1.3f)).gameObject;
            call.SetActive(false);
            // The parts have no colliders (PatientDayCluesSetup): one box on the phone to grab it by.
            var box = phone.AddComponent<BoxCollider>();
            box.size = new Vector3(0.075f, 0.155f, 0.014f);
            var rigidbody = phone.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            var grab = phone.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.enabled = false;
            var hint = PatientDayCluesSetup.Cylinder("Hint (his phone: he said yes, or it rings)", parent,
                new Vector3(at.x, at.y - 0.003f, at.z), new Vector3(0.2f, 0.004f, 0.2f),
                PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
            hint.transform.SetParent(parent, true);
            hint.SetActive(false);
            var item = phone.AddComponent<HandOverItem>();
            // In his hand: upright, the screen toward his face (as the tablet was).
            item.Configure(hand, hint, call, new Vector3(0f, 0.08f, 0.08f), new Vector3(0f, 180f, 0f));
            return item;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
    }
}
