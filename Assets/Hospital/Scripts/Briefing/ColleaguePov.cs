using System;
using System.Collections;
using System.Collections.Generic;
using ProCommVR.Emotions;
using ProCommVR.Player;
using ProCommVR.Pov;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// shift-handover: the tutorial's patient view. Y (the same Switch Pov action as the real patient view) moves the
    /// player into the eyes of a colleague at the briefing table, looking at the player's own place: the player sees the
    /// nurse avatar as the white figure with the trust aura (a fixed demo trust), and hears the colleague's thought. Y
    /// again comes back. Only while <see cref="Armed"/> (the tutorial's Y steps).
    /// <para>
    /// Separate from Jalil's PovController on purpose: that one belongs to the patient (HUD, room reactions, heartbeat,
    /// switch limits all listen to it), none of which should react here. It does the same steps: fade, avatar where the
    /// player stood, rig to the eyes, locomotion and lasers off, the colleague's body hidden, "Press Y" hint; back in
    /// reverse, to exactly the remembered pose.
    /// </para>
    /// </summary>
    public class ColleaguePov : MonoBehaviour
    {
        [SerializeField] private Animator _colleague;
        [SerializeField] private XROrigin _origin;
        [SerializeField] private ScreenFade _fade;
        [SerializeField] private PlayerAvatar _avatar;
        [Tooltip("The trust that the aura reads. Set to the script's demo trust while inside, restored after.")]
        [SerializeField] private PatientReputation _reputation;
        [Tooltip("The Switch Pov action (Y), the same as the patient view.")]
        [SerializeField] private InputActionReference _switchAction;
        [Tooltip("\"Press Y to go back\", placed in front of the eyes while inside.")]
        [SerializeField] private GameObject _hint;
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.3f;
        [Tooltip("From the head bone to the eyes: forward and up (meters).")]
        [SerializeField] private Vector2 _eyeOffset = new Vector2(0.09f, 0.07f);

        private readonly List<Behaviour> _turnedOff = new List<Behaviour>();
        private CharacterController _characterController;
        private bool _characterControllerWasEnabled;
        private Renderer[] _renderers;
        private bool[] _wasEnabled;
        private Vector3 _savedPosition;
        private Quaternion _savedRotation;
        private float _savedTrust;
        private float _demoTrust = 70f;

        /// <summary>Y works only while armed (the tutorial's Y steps).</summary>
        public bool Armed { get; set; }
        public bool IsInside { get; private set; }
        public bool IsBusy { get; private set; }
        public Animator Colleague => _colleague;

        /// <summary>Raised with true after entering the colleague's view, false after coming back (the view still black).</summary>
        public event Action<bool> Changed;

        public float DemoTrust
        {
            get => _demoTrust;
            set => _demoTrust = Mathf.Clamp(value, PatientReputation.Min, PatientReputation.Max);
        }

        private void Awake()
        {
            if (_origin == null)
                _origin = FindAnyObjectByType<XROrigin>();
            if (_avatar == null)
                _avatar = FindAnyObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
            if (_hint != null)
                _hint.SetActive(false);
            if (_colleague != null)
                _renderers = _colleague.GetComponentsInChildren<Renderer>(true);
        }

        private void OnEnable()
        {
            if (_switchAction != null && _switchAction.action != null)
            {
                _switchAction.action.performed += OnSwitch;
                _switchAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (_switchAction != null && _switchAction.action != null)
                _switchAction.action.performed -= OnSwitch;
        }

        private void OnSwitch(InputAction.CallbackContext context) => Toggle();

        /// <summary>Into the colleague's eyes or back, as Y does. False when not armed or busy.</summary>
        public bool Toggle()
        {
            if (!Armed || IsBusy || _origin == null || _colleague == null)
                return false;
            StartCoroutine(Switch(!IsInside));
            return true;
        }

        /// <summary>Back to the own view at once (the briefing ends or is skipped), without a fade.</summary>
        public void ForceBack()
        {
            if (!IsInside)
                return;
            StopAllCoroutines();
            Exit();
            IsInside = false;
            IsBusy = false;
            if (_fade != null)
                _fade.SetAlpha(0f);
            Changed?.Invoke(false);
        }

        private IEnumerator Switch(bool inside)
        {
            IsBusy = true;
            if (_fade != null)
                yield return _fade.FadeTo(1f, _fadeSeconds);
            if (inside)
                Enter();
            else
                Exit();
            IsInside = inside;
            Changed?.Invoke(inside);
            if (_fade != null)
                yield return _fade.FadeTo(0f, _fadeSeconds);
            IsBusy = false;
        }

        private void Enter()
        {
            if (_avatar != null)
            {
                _avatar.FollowHead = false;
                _avatar.PlaceAtHead();
                _avatar.SetVisible(true);
            }
            if (_reputation != null)
            {
                _savedTrust = _reputation.Value;
                _reputation.Set(_demoTrust);
            }

            var rig = _origin.transform;
            _savedPosition = rig.position;
            _savedRotation = rig.rotation;
            SetPlayerControlsEnabled(false);

            GetEyes(out var eyes, out var forward);
            _origin.MatchOriginUpCameraForward(Vector3.up, forward);
            _origin.MoveCameraToWorldLocation(eyes);
            Physics.SyncTransforms();
            SetColleagueHidden(true);

            if (_hint != null)
            {
                _hint.transform.SetPositionAndRotation(eyes + forward * 1.1f + Vector3.up * -0.35f,
                    Quaternion.LookRotation(forward, Vector3.up));
                _hint.SetActive(true);
            }
        }

        private void Exit()
        {
            if (_hint != null)
                _hint.SetActive(false);
            SetColleagueHidden(false);
            _origin.transform.SetPositionAndRotation(_savedPosition, _savedRotation);
            Physics.SyncTransforms();
            SetPlayerControlsEnabled(true);
            if (_reputation != null)
                _reputation.Set(_savedTrust);
            if (_avatar != null)
            {
                _avatar.SetVisible(false);
                _avatar.FollowHead = true;
            }
        }

        /// <summary>The colleague's eyes, looking toward where the player stands (the avatar), level.</summary>
        public void GetEyes(out Vector3 position, out Vector3 forward)
        {
            var head = _colleague != null && _colleague.isHuman ? _colleague.GetBoneTransform(HumanBodyBones.Head) : null;
            var body = _colleague != null ? _colleague.transform : transform;
            forward = body.forward;
            var target = _avatar != null ? _avatar.transform.position
                : _origin != null && _origin.Camera != null ? _origin.Camera.transform.position : body.position + body.forward;
            var toward = target - body.position;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.01f)
                forward = toward.normalized;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            position = head != null
                ? head.position + forward * _eyeOffset.x + Vector3.up * _eyeOffset.y
                : body.position + Vector3.up * 1.2f;
        }

        private void SetColleagueHidden(bool hidden)
        {
            if (_renderers == null)
                return;
            if (hidden)
            {
                _wasEnabled = new bool[_renderers.Length];
                for (var i = 0; i < _renderers.Length; i++)
                {
                    _wasEnabled[i] = _renderers[i] != null && _renderers[i].enabled;
                    if (_renderers[i] != null)
                        _renderers[i].enabled = false;
                }
            }
            else if (_wasEnabled != null)
            {
                for (var i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null)
                        _renderers[i].enabled = _wasEnabled[i];
                _wasEnabled = null;
            }
        }

        /// <summary>Locomotion, the lasers and the character controller off, and back on (only what was on).</summary>
        private void SetPlayerControlsEnabled(bool enabled)
        {
            if (!enabled)
            {
                _turnedOff.Clear();
                foreach (var provider in _origin.GetComponentsInChildren<LocomotionProvider>(true))
                    TurnOff(provider);
                foreach (var interactor in _origin.GetComponentsInChildren<XRBaseInteractor>(true))
                    TurnOff(interactor);
                _characterController = _origin.GetComponent<CharacterController>();
                _characterControllerWasEnabled = _characterController != null && _characterController.enabled;
                if (_characterControllerWasEnabled)
                    _characterController.enabled = false;
                return;
            }
            foreach (var behaviour in _turnedOff)
                if (behaviour != null)
                    behaviour.enabled = true;
            _turnedOff.Clear();
            if (_characterControllerWasEnabled && _characterController != null)
                _characterController.enabled = true;
        }

        private void TurnOff(Behaviour behaviour)
        {
            if (!behaviour.enabled)
                return;
            behaviour.enabled = false;
            _turnedOff.Add(behaviour);
        }
    }
}
