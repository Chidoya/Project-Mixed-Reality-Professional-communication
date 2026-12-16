using System;
using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// A ward door that swings open and closed by itself (change working-doors), started by a <see cref="ClickableDoor"/>
    /// (the ray on the door and the trigger; until door-click a button on the wall).
    /// On the door holder (Liam's Door_&lt;id&gt;: x along the wall, z into the room, origin on the floor in the middle of
    /// the opening). The leaf (a pivot on the hinge axis holding the door model) turns to the open yaw with an ease in and
    /// out; the door closes by itself after a delay, never while the player stands in the doorway (the timer restarts),
    /// or earlier on a second press. The blocker (a box collider over the opening) is on only while the door is closed or
    /// nearly closed, so an open door never blocks the player or the teleport ray and a closed one always does. One 3D
    /// audio source plays the open or the close sound. Built by the editor setup WardDoorSetup from the door list data.
    /// No allocations per frame (the doorway check uses a cached buffer).
    /// </summary>
    public class SwingDoor : MonoBehaviour
    {
        public enum DoorState
        {
            Closed,
            Opening,
            Open,
            Closing,
        }

        [Header("Swing")]
        [Tooltip("The pivot on the hinge axis that turns (holds the door model).")]
        [SerializeField] private Transform _leaf;
        [Tooltip("The leaf's local rotation when the door is closed (set by the setup).")]
        [SerializeField] private Quaternion _leafClosed = Quaternion.identity;
        [Tooltip("Yaw of the leaf around its up axis when fully open, in degrees (the sign turns it into the room).")]
        [SerializeField] private float _openYaw = -90f;
        [Tooltip("Seconds for a full swing (open or close), with an ease in and out.")]
        [SerializeField, Min(0.1f)] private float _openSeconds = 1.2f;
        [Tooltip("Seconds the door stays open before it closes by itself (0: it stays open until the next press).")]
        [SerializeField, Min(0f)] private float _autoCloseSeconds = 6f;
        [SerializeField] private bool _startsOpen;

        [Header("Collision")]
        [Tooltip("Covers the opening; on only while the leaf is turned less than Block Below Angle.")]
        [SerializeField] private Collider _blocker;
        [SerializeField] private float _blockBelowAngle = 12f;
        [Tooltip("The doorway (local to this holder): while the player's CharacterController is in it, the door does not close.")]
        [SerializeField] private Vector3 _doorwayCenter = new Vector3(0f, 1f, 0.4f);
        [SerializeField] private Vector3 _doorwaySize = new Vector3(1.2f, 2f, 1.8f);

        [Header("Sound (3D)")]
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _openClip;
        [SerializeField] private AudioClip _closeClip;

        private readonly Collider[] _hits = new Collider[16];
        private float _progress;      // 0 closed, 1 open (before easing)
        private float _openTimer;

        /// <summary>The door reached fully open.</summary>
        public event Action<SwingDoor> Opened;

        /// <summary>The door reached fully closed.</summary>
        public event Action<SwingDoor> Closed;

        public DoorState State { get; private set; } = DoorState.Closed;

        /// <summary>0 closed, 1 open (the eased swing).</summary>
        public float OpenAmount => Ease(_progress);

        /// <summary>How far the leaf is turned, in degrees (0 closed).</summary>
        public float Angle => Mathf.Abs(_openYaw) * OpenAmount;

        public bool IsBlocking => _blocker != null && _blocker.enabled;
        public bool IsFullyOpen => State == DoorState.Open;
        public bool IsFullyClosed => State == DoorState.Closed;
        public float OpenSeconds => _openSeconds;
        public float AutoCloseSeconds => _autoCloseSeconds;
        public Transform Leaf => _leaf;
        public Collider Blocker => _blocker;
        public AudioSource Audio => _audio;
        public AudioClip OpenClip => _openClip;
        public AudioClip CloseClip => _closeClip;

        /// <summary>Seconds until the door closes by itself (only while it is open).</summary>
        public float TimeUntilClose => State == DoorState.Open ? _openTimer : 0f;

        /// <summary>The doorway box in world space (centre, half size, rotation), for tests.</summary>
        public (Vector3 Center, Vector3 HalfSize, Quaternion Rotation) Doorway =>
            (transform.TransformPoint(_doorwayCenter), Vector3.Scale(_doorwaySize * 0.5f, transform.lossyScale), transform.rotation);

        private void Awake()
        {
            _progress = _startsOpen ? 1f : 0f;
            State = _startsOpen ? DoorState.Open : DoorState.Closed;
            _openTimer = _autoCloseSeconds;
            Apply();
        }

        /// <summary>Opens the door (from wherever it is; a closing door turns back).</summary>
        public void Open()
        {
            if (State == DoorState.Open || State == DoorState.Opening)
            {
                _openTimer = _autoCloseSeconds;
                return;
            }
            State = DoorState.Opening;
            Play(_openClip);
        }

        /// <summary>Closes the door, unless the player stands in the doorway (then it stays open and waits again).</summary>
        public void Close()
        {
            if (State == DoorState.Closed || State == DoorState.Closing)
                return;
            if (DoorwayOccupied())
            {
                _openTimer = _autoCloseSeconds;
                return;
            }
            State = DoorState.Closing;
            Play(_closeClip);
        }

        /// <summary>What a button press does: a closed or closing door opens, an open or opening door closes.</summary>
        public void Toggle()
        {
            if (State == DoorState.Closed || State == DoorState.Closing)
                Open();
            else
                Close();
        }

        /// <summary>True while the player's CharacterController is in the doorway (the opening and the swing area).</summary>
        public bool DoorwayOccupied()
        {
            var (center, half, rotation) = Doorway;
            var count = Physics.OverlapBoxNonAlloc(center, half, _hits, rotation, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (_hits[i] is CharacterController)
                    return true;
            }
            return false;
        }

        /// <summary>Sets the swing at once (0 closed, 1 open), without sound or events. For the builder and tests.</summary>
        public void SetOpenImmediate(float amount)
        {
            _progress = Mathf.Clamp01(amount);
            State = _progress >= 1f ? DoorState.Open : _progress <= 0f ? DoorState.Closed : DoorState.Opening;
            _openTimer = _autoCloseSeconds;
            Apply();
        }

        private void Update()
        {
            var step = Time.deltaTime / _openSeconds;
            switch (State)
            {
                case DoorState.Opening:
                    _progress = Mathf.Min(1f, _progress + step);
                    if (_progress >= 1f)
                    {
                        State = DoorState.Open;
                        _openTimer = _autoCloseSeconds;
                        Apply();
                        Opened?.Invoke(this);
                        return;
                    }
                    break;
                case DoorState.Open:
                    if (_autoCloseSeconds <= 0f)
                        return;
                    if (DoorwayOccupied())
                        _openTimer = _autoCloseSeconds; // wait the whole delay again once the doorway is free
                    else
                    {
                        _openTimer -= Time.deltaTime;
                        if (_openTimer <= 0f)
                            Close();
                    }
                    return;
                case DoorState.Closing:
                    // Someone stepped into the doorway: open again instead of closing on them.
                    if (DoorwayOccupied())
                    {
                        State = DoorState.Opening;
                        Play(_openClip);
                        break;
                    }
                    _progress = Mathf.Max(0f, _progress - step);
                    if (_progress <= 0f)
                    {
                        State = DoorState.Closed;
                        Apply();
                        Closed?.Invoke(this);
                        return;
                    }
                    break;
                default:
                    return;
            }
            Apply();
        }

        private void Apply()
        {
            var amount = OpenAmount;
            if (_leaf != null)
                _leaf.localRotation = _leafClosed * Quaternion.Euler(0f, _openYaw * amount, 0f);
            if (_blocker != null)
                _blocker.enabled = Mathf.Abs(_openYaw) * amount < _blockBelowAngle;
        }

        private void Play(AudioClip clip)
        {
            if (_audio == null || clip == null)
                return;
            _audio.Stop();
            _audio.clip = clip;
            _audio.Play();
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);
    }
}
