using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-interrupts: plays the sound of an interruption the AI server planned in a turn (the drip pump beeps, his
    /// phone rings on the nightstand). The sounds are made in code (placeholder tones, no audio files); a clip in the
    /// inspector replaces one. The patient reacts in his reply (the server tells the actor); a pain peak has no sound.
    /// </summary>
    public class InterruptionSounds : MonoBehaviour
    {
        [SerializeField] private AiNpc _npc;
        [Tooltip("Where the drip pump beeps (next to his bed, at the head).")]
        [SerializeField] private AudioSource _drip;
        [Tooltip("Where his phone rings (on the nightstand).")]
        [SerializeField] private AudioSource _phone;
        [SerializeField] private AudioClip _dripClip;
        [SerializeField] private AudioClip _phoneClip;

        /// <summary>The last interruption sound played (for tests).</summary>
        public string LastPlayed { get; private set; } = "";

        public void Configure(AiNpc npc, AudioSource drip, AudioSource phone)
        {
            _npc = npc;
            _drip = drip;
            _phone = phone;
        }

        private void OnEnable()
        {
            if (_npc != null)
                _npc.TurnApplied += OnTurn;
        }

        private void OnDisable()
        {
            if (_npc != null)
                _npc.TurnApplied -= OnTurn;
        }

        private void OnTurn(AiTurn turn)
        {
            if (turn?.interruption == null || !turn.interruption.Present)
                return;
            Play(turn.interruption.sound);
        }

        /// <summary>Plays "drip_beep" or "phone_ring" (also for tests); anything else is silent.</summary>
        public void Play(string sound)
        {
            var (source, clip) = sound switch
            {
                "drip_beep" => (_drip, _dripClip != null ? _dripClip : _dripClip = Beeps()),
                "phone_ring" => (_phone, _phoneClip != null ? _phoneClip : _phoneClip = Ring()),
                _ => (null, null),
            };
            if (source == null || clip == null)
                return;
            LastPlayed = sound;
            source.clip = clip;
            source.Play();
        }

        private const int Rate = 22050;

        /// <summary>A drip pump alarm: three short high beeps, three times.</summary>
        private static AudioClip Beeps()
        {
            var data = new float[(int)(Rate * 2.7f)];
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / Rate;
                var inGroup = t % 0.9f;
                var on = inGroup < 0.45f && inGroup % 0.15f < 0.08f;
                data[i] = on ? 0.35f * Mathf.Sin(2f * Mathf.PI * 1850f * t) : 0f;
            }
            var clip = AudioClip.Create("drip_beep", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A phone ringing: two bursts of a warbling double tone, twice.</summary>
        private static AudioClip Ring()
        {
            var data = new float[(int)(Rate * 4f)];
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / Rate;
                var inCycle = t % 2f;
                var on = inCycle < 0.4f || (inCycle > 0.6f && inCycle < 1.0f);
                var warble = Mathf.Sin(2f * Mathf.PI * 20f * t) > 0f ? 1f : 0.6f;
                data[i] = on ? 0.18f * warble * (Mathf.Sin(2f * Mathf.PI * 880f * t) + Mathf.Sin(2f * Mathf.PI * 1320f * t)) : 0f;
            }
            var clip = AudioClip.Create("phone_ring", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
