using ProCommVR.Hospital.BedsideActions;
using ProCommVR.Hospital.PatientPov;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-reacts-more (roadmap 6): adds <see cref="PatientPresence"/> to the AI patient of a U-ward room (Prototype1,
    /// room 1A), with a phone in his right hand for the start "on_phone" (hidden on other days) and a spot on the
    /// nightstand where the phone lies after the call. Called from LiamPrototype1Setup after the bedside actions (it uses
    /// their sit-up spot for the start "getting_up").
    /// </summary>
    public static class PatientPresenceSetup
    {
        private const string LogPrefix = "[PatientPresence] ";

        public static PatientPresence AddToRoom(Transform room, AiNpc npc, BedsideActions.BedsideActions actions)
        {
            // electric-beds-actions-in-order: the sit-up on the edge is no longer the sit_up action, it is in the bedside root
            var sitUp = actions != null ? actions.GetComponentInChildren<SitUpAction>(true) : null;
            if (sitUp == null)
                Debug.LogWarning($"{LogPrefix}no sit-up action in {room.name}: the start getting_up cannot sit him up.");

            // The phone: a small dark slab with a lit screen, in his right hand.
            var animator = npc.GetComponentInChildren<Animator>();
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            GameObject phone = null;
            if (hand != null)
            {
                phone = new GameObject("Phone (on_phone)");
                phone.transform.SetParent(hand, false);
                phone.transform.localPosition = new Vector3(0f, 0.07f, 0.03f);
                phone.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var body = PatientDayCluesSetup.MaterialOf("PhoneBody", new Color(0.08f, 0.08f, 0.1f), 0.6f);
                var screen = PatientDayCluesSetup.EmissiveOf("PhoneScreen", new Color(0.55f, 0.75f, 1f), 1.2f);
                var shell = PatientDayCluesSetup.Part("Body", phone.transform, Vector3.zero, new Vector3(0.075f, 0.155f, 0.009f), body);
                PatientDayCluesSetup.Part("Screen", phone.transform, new Vector3(0f, 0f, -0.005f), new Vector3(0.068f, 0.142f, 0.001f), screen);
                // The hand bone is scaled with the rig: keep the phone its real size in the world.
                var lossy = hand.lossyScale;
                phone.transform.localScale = new Vector3(1f / Mathf.Max(lossy.x, 1e-4f), 1f / Mathf.Max(lossy.y, 1e-4f), 1f / Mathf.Max(lossy.z, 1e-4f));
                shell.name = "Body";
            }
            else
                Debug.LogWarning($"{LogPrefix}{npc.name} has no right hand bone: no phone for on_phone.");

            // After the call the phone lies on the nightstand.
            Transform afterCall = null;
            var nightstand = room.Find("Furniture/Nightstand");
            if (nightstand != null)
            {
                var bounds = ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(nightstand.gameObject);
                afterCall = new GameObject("Phone Spot (nightstand)").transform;
                afterCall.SetParent(room, true);
                afterCall.SetPositionAndRotation(new Vector3(bounds.center.x + bounds.extents.x * 0.35f, bounds.max.y + 0.006f, bounds.center.z),
                    Quaternion.LookRotation(Vector3.down, room.forward));
            }

            // patient-interrupts: the drip pump next to the head of his bed and his phone on the nightstand can sound.
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : npc.transform;
            var sounds = new GameObject("Interruption Sounds").transform;
            sounds.SetParent(room, true);
            var drip = Speaker("Drip Pump (beeps)", sounds, head.position + Vector3.up * 0.4f);
            var ring = Speaker("Phone (rings)", sounds, afterCall != null ? afterCall.position : head.position);
            var interruptions = npc.gameObject.GetComponent<InterruptionSounds>() ?? npc.gameObject.AddComponent<InterruptionSounds>();
            interruptions.Configure(npc, drip, ring);
            EditorUtility.SetDirty(interruptions);

            var presence = npc.gameObject.GetComponent<PatientPresence>() ?? npc.gameObject.AddComponent<PatientPresence>();
            presence.Configure(npc, sitUp, phone, afterCall);
            EditorUtility.SetDirty(presence);
            Debug.Log($"{LogPrefix}added to {npc.name} in {room.name} (phone {(phone != null ? "in the right hand" : "none")}, " +
                      $"after the call {(afterCall != null ? "on the nightstand" : "hidden")}, sit-up {(sitUp != null ? "yes" : "no")}).");
            return presence;
        }

        private static AudioSource Speaker(string name, Transform parent, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 0.8f;
            source.maxDistance = 12f;
            source.volume = 0.7f;
            return source;
        }
    }
}
