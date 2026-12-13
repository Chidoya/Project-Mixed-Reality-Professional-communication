using System.Collections;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// playtest 2026-12-13: what the patient does with something the student handed him (<see cref="HandOverItem"/>):
    /// <list type="bullet">
    /// <item><see cref="Use.Drink"/>: the cup. His right hand brings it to his mouth (<see cref="HandToMouthIK"/>), he tilts it
    /// and drinks, the water gets lower, his hand goes down and he puts the cup on the nightstand.</item>
    /// <item><see cref="Use.Wear"/>: his glasses. They go from his hand to his eyes and stay on his head.</item>
    /// </list>
    /// The anchors (eyes, mouth) are children of his head bone, measured by BedsideActionsSetup, so they follow him lying,
    /// sitting up or turning his head. <see cref="ResetUse"/> undoes it all (Try again).
    /// </summary>
    public class PatientUsesItem : MonoBehaviour
    {
        public enum Use { Drink, Wear }

        [SerializeField] private Use _use = Use.Drink;
        [Tooltip("Drink: his mouth. Wear: between his eyes (the glasses sit here). A child of his head bone.")]
        [SerializeField] private Transform _anchor;
        [Tooltip("Drink: the IK on his Animator that moves his right hand.")]
        [SerializeField] private HandToMouthIK _ik;
        [Tooltip("Drink: where he puts the cup down afterwards (the nightstand). Optional.")]
        [SerializeField] private Transform _restSpot;
        [Tooltip("Drink: the water in the cup, lower after he drank. Optional.")]
        [SerializeField] private Transform _water;
        [Tooltip("Drink: the rim of the cup (what goes to his mouth).")]
        [SerializeField] private Transform _rim;
        [SerializeField, Min(0.1f)] private float _raiseSeconds = 1.1f;
        [SerializeField, Min(0.1f)] private float _drinkSeconds = 1.8f;
        [SerializeField, Range(0f, 80f)] private float _tiltDegrees = 45f;
        [SerializeField, Range(0.1f, 1f)] private float _waterLeft = 0.45f;

        private Vector3 _waterScale;
        private bool _stored;

        public bool IsBusy { get; private set; }
        public bool HasUsed { get; private set; }
        public Use Kind => _use;

        public void Configure(Use use, Transform anchor, HandToMouthIK ik = null, Transform restSpot = null,
            Transform water = null, Transform rim = null)
        {
            _use = use;
            _anchor = anchor;
            _ik = ik;
            _restSpot = restSpot;
            _water = water;
            _rim = rim;
        }

        /// <summary>Called by <see cref="HandOverItem"/> when he has taken it.</summary>
        public void Begin()
        {
            if (_anchor == null || IsBusy)
                return;
            StopAllCoroutines();
            StartCoroutine(_use == Use.Drink ? Drink() : Wear());
        }

        public void ResetUse()
        {
            StopAllCoroutines();
            IsBusy = HasUsed = false;
            if (_ik != null)
                _ik.Release();
            if (_water != null && _stored)
                _water.localScale = _waterScale;
        }

        private IEnumerator Wear()
        {
            IsBusy = true;
            yield return new WaitForSeconds(0.4f);
            var startPos = transform.position;
            var startRot = transform.rotation;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                var k = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(startPos, _anchor.position, k),
                    Quaternion.Slerp(startRot, _anchor.rotation, k));
                yield return null;
            }
            Attach(_anchor);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            IsBusy = false;
            HasUsed = true;
        }

        private IEnumerator Drink()
        {
            IsBusy = true;
            if (_water != null && !_stored)
            {
                _waterScale = _water.localScale;
                _stored = true;
            }
            var hand = transform.parent; // HandOverItem put the cup in his hand
            yield return new WaitForSeconds(0.5f);
            if (_ik != null && hand != null)
            {
                var upright = transform.localRotation;
                // the hand moves so that the rim of the cup reaches his mouth, then the cup tilts toward him
                yield return Blend(0f, 1f, _raiseSeconds, k => Aim(hand, k, upright, 0f));
                var level = _water != null ? _water.localScale : Vector3.one;
                for (var t = 0f; t < 1f; t += Time.deltaTime / _drinkSeconds)
                {
                    Aim(hand, 1f, upright, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 2.5f)));
                    if (_water != null)
                        _water.localScale = new Vector3(level.x, Mathf.Lerp(level.y, _waterScale.y * _waterLeft, t), level.z);
                    yield return null;
                }
                yield return Blend(1f, 0f, _raiseSeconds, k => Aim(hand, k, upright, k));
                transform.localRotation = upright;
                _ik.Release();
            }
            yield return new WaitForSeconds(0.6f);
            if (_restSpot != null)
            {
                var startPos = transform.position;
                var startRot = transform.rotation;
                var size = transform.lossyScale;
                transform.SetParent(_restSpot.parent, true);
                SetWorldScale(size);
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
                {
                    var k = Mathf.SmoothStep(0f, 1f, t);
                    transform.SetPositionAndRotation(Vector3.Lerp(startPos, _restSpot.position, k) + Vector3.up * (0.08f * Mathf.Sin(k * Mathf.PI)),
                        Quaternion.Slerp(startRot, _restSpot.rotation, k));
                    yield return null;
                }
                transform.SetPositionAndRotation(_restSpot.position, _restSpot.rotation);
            }
            IsBusy = false;
            HasUsed = true;
        }

        /// <summary>Hand target so the rim is at his mouth; <paramref name="tilt"/> 0..1 tips the cup toward his face.</summary>
        private void Aim(Transform hand, float weight, Quaternion upright, float tilt)
        {
            transform.localRotation = upright;
            if (tilt > 0f)
            {
                var axis = Vector3.Cross(Vector3.up, _anchor.forward).normalized; // across his face
                if (axis.sqrMagnitude < 0.01f)
                    axis = _anchor.right;
                transform.rotation = Quaternion.AngleAxis(-_tiltDegrees * tilt, axis) * transform.rotation;
            }
            var rim = _rim != null ? _rim.position : transform.position;
            _ik.Hold(_anchor.position + (hand.position - rim), weight);
        }

        private IEnumerator Blend(float from, float to, float seconds, System.Action<float> apply)
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            apply(to);
        }

        private void Attach(Transform parent)
        {
            var size = transform.lossyScale;
            transform.SetParent(parent, true);
            SetWorldScale(size);
        }

        private void SetWorldScale(Vector3 size)
        {
            var p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(size.x / Mathf.Max(p.x, 1e-4f), size.y / Mathf.Max(p.y, 1e-4f),
                size.z / Mathf.Max(p.z, 1e-4f));
        }
    }
}
