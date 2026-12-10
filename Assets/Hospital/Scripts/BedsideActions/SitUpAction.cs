using System.Collections;
using ProCommVR.Hospital.AiTalk;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// bedside-actions "sit_up": a button above the bed ("Help him sit up", point and pull the trigger) that only shows
    /// after the patient accepted. Pressed, he goes from lying to sitting up on the edge of his bed: the Sitting state of
    /// his Animator, turned to <see cref="_sitSpot"/> and moved so his hips rest on the mattress there. He stays in the bed
    /// area and keeps that pose for the rest of the conversation (AiNpc.PoseOverride). Reset puts him back as he lay.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class SitUpAction : BedsideAction
    {
        [SerializeField] private AiNpc _npc;
        [SerializeField] private Transform _patient;
        [Tooltip("Where his hips go and which way he faces when sitting up (on the mattress, near the edge).")]
        [SerializeField] private Transform _sitSpot;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _text = "Help him sit up\n<size=60%>point and pull the trigger</size>";
        [SerializeField] private string _state = "Sitting";
        [Tooltip("The hips above the mattress when sitting (the thighs rest on it).")]
        [SerializeField] private float _hipsAboveSpot = 0.1f;

        private XRSimpleInteractable _interactable;
        private Renderer _renderer;
        private Vector3 _lyingPosition;
        private Quaternion _lyingRotation;
        private bool _stored;
        private int _lyingState; // the Animator state he lay in (before the first conversation AiNpc's rest is still Idle)

        public bool IsSitting { get; private set; }

        /// <summary>
        /// patient-reacts-more: sit him up without the action (he was trying to get out of bed when the nurse came in).
        /// The action itself stays as it was (locked, not done).
        /// </summary>
        public void SitWithoutAction()
        {
            if (IsSitting || _patient == null || _sitSpot == null)
                return;
            if (!_stored)
            {
                _lyingPosition = _patient.position;
                _lyingRotation = _patient.rotation;
                var lyingAnimator = _patient.GetComponentInChildren<Animator>();
                _lyingState = lyingAnimator != null ? lyingAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash : 0;
                _stored = true;
            }
            StartCoroutine(SitUp());
        }

        /// <summary>patient-reacts-more: he lies back down where he lay (the nurse helped him back, for his safety).</summary>
        public void LieBack()
        {
            if (!IsSitting || _patient == null || !_stored)
                return;
            StopAllCoroutines();
            _patient.SetPositionAndRotation(_lyingPosition, _lyingRotation);
            IsSitting = false;
            RestoreLyingState();
        }

        /// <summary>Clears the pose override and plays the state he lay in (not AiNpc's rest state, Idle before a talk).</summary>
        private void RestoreLyingState()
        {
            if (_npc != null && !string.IsNullOrEmpty(_npc.PoseOverride))
                _npc.SetPoseOverride(null);
            var animator = _patient != null ? _patient.GetComponentInChildren<Animator>() : null;
            if (animator != null && _lyingState != 0 && animator.HasState(0, _lyingState))
                animator.CrossFadeInFixedTime(_lyingState, 0.3f, 0);
        }

        public void Configure(AiNpc npc, Transform patient, Transform sitSpot, TMP_Text label)
        {
            _npc = npc;
            _patient = patient;
            _sitSpot = sitSpot;
            _label = label;
        }

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _renderer = GetComponent<Renderer>();
        }

        private void OnEnable() => _interactable.selectEntered.AddListener(OnSelected);

        private void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelected);

        private void OnSelected(SelectEnterEventArgs args) => Complete();

        protected override void OnUnlocked() => Show(true);

        protected override void OnReset()
        {
            if (_interactable == null)
                Awake();
            Show(false);
            var wasSitting = IsSitting;
            if (IsSitting && _patient != null && _stored)
                _patient.SetPositionAndRotation(_lyingPosition, _lyingRotation);
            IsSitting = false;
            if (wasSitting && _stored)
                RestoreLyingState();
            else if (_npc != null && !string.IsNullOrEmpty(_npc.PoseOverride))
                _npc.SetPoseOverride(null);
        }

        protected override void OnCompleted()
        {
            Show(false);
            if (_patient == null || _sitSpot == null)
                return;
            if (!_stored)
            {
                _lyingPosition = _patient.position;
                _lyingRotation = _patient.rotation;
                var lyingAnimator = _patient.GetComponentInChildren<Animator>();
                _lyingState = lyingAnimator != null ? lyingAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash : 0;
                _stored = true;
            }
            StartCoroutine(SitUp());
        }

        private IEnumerator SitUp()
        {
            IsSitting = true;
            var animator = _patient.GetComponentInChildren<Animator>();
            // Measure real bones: an Animator that is culled (not seen) keeps its old pose until it is seen again.
            var culling = animator != null ? animator.cullingMode : AnimatorCullingMode.AlwaysAnimate;
            if (animator != null)
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _patient.rotation = Quaternion.LookRotation(Flat(_sitSpot.forward), Vector3.up);
            if (_npc != null)
                _npc.SetPoseOverride(_state);
            else if (animator != null)
                animator.Play(_state, 0, 0f);
            // Measure the hips in the new pose (after the cross-fade) and move him so they rest on the spot.
            yield return new WaitForSeconds(0.4f); // the cross-fade
            for (var i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.1f);
                var hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (hips == null)
                    yield break;
                var target = _sitSpot.position + Vector3.up * _hipsAboveSpot;
                _patient.position += target - hips.position;
            }
            if (animator != null)
                animator.cullingMode = culling;
        }

        private void Show(bool shown)
        {
            if (_renderer != null)
                _renderer.enabled = shown;
            _interactable.enabled = shown;
            if (_label != null)
            {
                _label.gameObject.SetActive(shown);
                _label.text = _text;
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
    }
}
