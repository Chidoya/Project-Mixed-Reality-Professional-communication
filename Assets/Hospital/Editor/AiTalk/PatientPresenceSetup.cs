using System.Linq;
using ProCommVR.Hospital.BedsideActions;
using ProCommVR.Hospital.PatientPov;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-reacts-more (roadmap 6): adds <see cref="PatientPresence"/> to the AI patient of a U-ward room (Prototype1,
    /// room 1A). phone-on-nightstand (roadmap 50): his phone is the bedside actions' phone on the nightstand, borrowed into
    /// his right hand for the start "on_phone". Called from LiamPrototype1Setup after the bedside actions (it uses their
    /// sit-up spot for the start "getting_up" and their phone).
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

            // phone-on-nightstand (roadmap 50): his phone is the bedside actions' phone on the nightstand; the on_phone start
            // borrows it into his right hand.
            var animator = npc.GetComponentInChildren<Animator>();
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var phoneItem = actions != null
                ? actions.GetComponentsInChildren<HandOverItem>(true).FirstOrDefault(i => i.name == ProCommVR.Hospital.BedsideActions.Editor.BedsideActionsSetup.PhoneName)
                : null;
            var phone = phoneItem != null ? phoneItem.gameObject : null;
            if (phone == null)
                Debug.LogWarning($"{LogPrefix}no phone on the nightstand of {room.name}: the start on_phone shows no phone.");
            if (hand == null)
                Debug.LogWarning($"{LogPrefix}{npc.name} has no right hand bone: the phone stays on the nightstand when he is on the phone.");

            // patient-interrupts: the drip pump next to the head of his bed and his phone can sound (the ring comes from
            // the phone itself, phone-on-nightstand).
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : npc.transform;
            var sounds = new GameObject("Interruption Sounds").transform;
            sounds.SetParent(room, true);
            var drip = Speaker("Drip Pump (beeps)", sounds, head.position + Vector3.up * 0.4f);
            var ring = phone != null ? Speaker("Ring", phone.transform, phone.transform.position) : Speaker("Phone (rings)", sounds, head.position);
            var interruptions = npc.gameObject.GetComponent<InterruptionSounds>() ?? npc.gameObject.AddComponent<InterruptionSounds>();
            interruptions.Configure(npc, drip, ring);
            EditorUtility.SetDirty(interruptions);

            var presence = npc.gameObject.GetComponent<PatientPresence>() ?? npc.gameObject.AddComponent<PatientPresence>();
            presence.Configure(npc, sitUp, phone, hand);
            EditorUtility.SetDirty(presence);
            Debug.Log($"{LogPrefix}added to {npc.name} in {room.name} (phone {(phone != null ? "on the nightstand" : "none")}, " +
                      $"sit-up {(sitUp != null ? "yes" : "no")}).");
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
