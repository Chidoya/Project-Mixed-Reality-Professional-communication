using System.Collections.Generic;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.PatientPov;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.BedsideActions.Editor
{
    /// <summary>
    /// bedside-actions: builds the two actions at the bed of a U-ward room (Prototype1, room 1A) and the
    /// <see cref="BedsideActions"/> that unlocks them when the AI patient accepts an offer:
    /// <list type="bullet">
    /// <item>give_water: a small cart at the foot of the bed (on the free side) with a jug and a cup to grab;</item>
    /// <item>sit_up: a "Help him sit up" button above the foot of the bed and the spot on the mattress edge where he sits.</item>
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

            // ---- sit_up: the button above the foot of the bed and the spot on the mattress edge ----
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Sit Up Button (shown when he said yes)";
            button.transform.SetParent(root.transform, false);
            var buttonAt = center - forward * (length / 2f - 0.05f) + Vector3.up * (mattress - floor + 0.85f);
            button.transform.SetPositionAndRotation(buttonAt, Quaternion.LookRotation(forward));
            button.transform.localScale = new Vector3(0.5f, 0.16f, 0.02f);
            var buttonRenderer = button.GetComponent<Renderer>();
            buttonRenderer.sharedMaterial = PatientDayCluesSetup.MaterialOf("ActionButton", new Color(0.1f, 0.35f, 0.75f));
            buttonRenderer.shadowCastingMode = ShadowCastingMode.Off;
            button.AddComponent<XRSimpleInteractable>();
            var label = new GameObject("Sit Up Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            // TextMeshPro is read from its back side: forward points away from the reader (who stands at the foot).
            label.transform.SetPositionAndRotation(buttonAt - forward * 0.015f, Quaternion.LookRotation(forward));
            label.rectTransform.sizeDelta = new Vector2(0.48f, 0.15f);
            label.fontSize = 0.45f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            var sitSpot = new GameObject("Sit Up Spot (hips, facing out)").transform;
            sitSpot.SetParent(root.transform, false);
            // On the nightstand side (the chair and the cart are on the other side), facing out: his legs hang beside the bed.
            sitSpot.SetPositionAndRotation(new Vector3(center.x, mattress, center.z) - forward * (length * 0.08f) - right * (halfWidth - 0.2f),
                Quaternion.LookRotation(-right));
            var sitUp = button.AddComponent<SitUpAction>();
            sitUp.Configure(npc, npc.transform, sitSpot, label);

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

            // ---- patient-interrupts: a tablet on the cart's shelf for a video call (video_call) ----
            var tablet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tablet.name = "Tablet (video call, grab when he said yes)";
            tablet.transform.SetParent(cart, false);
            tablet.transform.localPosition = new Vector3(0.05f, top + 0.022f, 0.12f);
            tablet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tablet.transform.localScale = new Vector3(0.24f, 0.17f, 0.01f);
            tablet.GetComponent<Renderer>().sharedMaterial = PatientDayCluesSetup.MaterialOf("TabletBody", new Color(0.1f, 0.1f, 0.12f), 0.6f);
            var screenOn = PatientDayCluesSetup.Part("Screen (video call)", tablet.transform, new Vector3(0f, 0f, -0.6f),
                new Vector3(0.92f, 0.88f, 0.2f), PatientDayCluesSetup.EmissiveOf("TabletCall", new Color(0.95f, 0.8f, 0.55f), 1.3f)).gameObject;
            screenOn.SetActive(false);
            var tabletBody = tablet.AddComponent<Rigidbody>();
            tabletBody.isKinematic = true;
            tabletBody.useGravity = false;
            var tabletGrab = tablet.AddComponent<XRGrabInteractable>();
            tabletGrab.movementType = XRBaseInteractable.MovementType.Kinematic;
            tabletGrab.throwOnDetach = false;
            tabletGrab.enabled = false;
            var tabletHint = PatientDayCluesSetup.Cylinder("Hint (video call)", cart, new Vector3(0.05f, top + 0.017f, 0.12f),
                new Vector3(0.3f, 0.004f, 0.3f), PatientDayCluesSetup.EmissiveOf("CupHint", new Color(0.5f, 0.85f, 1f), 1.5f)).gameObject;
            tabletHint.SetActive(false);
            var tabletItem = tablet.AddComponent<HandOverItem>();
            // In his hand: upright, the screen toward his face.
            tabletItem.Configure(hand, tabletHint, screenOn, new Vector3(0f, 0.1f, 0.12f), new Vector3(0f, 180f, 0f));

            var actions = root.AddComponent<BedsideActions>();
            var bindings = new List<BedsideActions.Binding>
            {
                new BedsideActions.Binding { Action = "give_water", Event = "gave_water", Target = waterCup },
                new BedsideActions.Binding { Action = "sit_up", Event = "helped_sit_up", Target = sitUp },
                new BedsideActions.Binding { Action = "video_call", Event = "video_call", Target = tabletItem },
            };
            if (glasses != null)
                bindings.Add(new BedsideActions.Binding { Action = "hand_glasses", Event = "handed_glasses", Target = glasses });
            actions.Configure(npc, bindings);
            EditorUtility.SetDirty(actions);
            Debug.Log($"{LogPrefix}cart with a cup and a sit-up button in {room.name} (hand: {(hand != null ? hand.name : "none")}).");
            return actions;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
    }
}
