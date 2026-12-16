using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 34 + 36): "sit_up" with the electric bed. Unlocked (he said yes, or asked) a
    /// soft glow shows on the remote; <see cref="BedsideActions"/> completes it when the head section goes past half way
    /// (helped_sit_up). The remote itself always works: raising the bed without his yes is an event of its own
    /// (bed_raised_unasked, sent by BedsideActions). Reset (a new conversation, or flat again) lowers the bed.
    /// </summary>
    public class RaiseBedAction : BedsideAction
    {
        [SerializeField] private ElectricBed _bed;
        [Tooltip("Shown while raising the bed is welcome (after his yes).")]
        [SerializeField] private GameObject _hint;

        public ElectricBed Bed => _bed;

        public void Configure(ElectricBed bed, GameObject hint)
        {
            _bed = bed;
            _hint = hint;
        }

        protected override void OnUnlocked()
        {
            if (_hint != null)
                _hint.SetActive(true);
        }

        protected override void OnReset()
        {
            if (_hint != null)
                _hint.SetActive(false);
            if (_bed != null && !_bed.IsFlat)
                _bed.ResetBed();
        }

        protected override void OnCompleted()
        {
            if (_hint != null)
                _hint.SetActive(false);
        }
    }
}
