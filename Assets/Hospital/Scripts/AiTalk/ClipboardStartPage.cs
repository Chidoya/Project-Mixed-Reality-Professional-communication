using ProCommVR.AiTalk;
using ProCommVR.Testing;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 46): the clipboard opens on the page named <see cref="PageName"/>
    /// ("Goal": the task, the night notes and the checklist of his needs) when the game starts and again when the shift
    /// starts, instead of the first page. Turning pages works as before. A name that is not on the clipboard changes
    /// nothing. Sits on the clipboard itself, so its Start runs after the clipboard's Awake built the pages. Jalil's
    /// <see cref="DevClipboard"/> and <see cref="AiShift"/> are only used.
    /// </summary>
    public class ClipboardStartPage : MonoBehaviour
    {
        [SerializeField] private DevClipboard _clipboard;
        [Tooltip("Empty: only at the start of the game.")]
        [SerializeField] private AiShift _shift;
        [Tooltip("The name of the page to open on, as on the clipboard's footer.")]
        [SerializeField] private string _pageName = "Goal";

        public string PageName => _pageName;

        public void Configure(DevClipboard clipboard, AiShift shift, string pageName = "Goal")
        {
            _clipboard = clipboard;
            _shift = shift;
            _pageName = pageName;
        }

        private void Awake()
        {
            if (_clipboard == null)
                _clipboard = GetComponent<DevClipboard>();
            // From Awake to OnDestroy, like the clipboard: it hangs on the left controller, which is off while untracked.
            if (_shift != null)
                _shift.StageChanged += OnStageChanged;
        }

        private void OnDestroy()
        {
            if (_shift != null)
                _shift.StageChanged -= OnStageChanged;
        }

        private void Start() => ShowStartPage();

        private void OnStageChanged(AiShift.ShiftStage stage)
        {
            if (stage == AiShift.ShiftStage.Running)
                ShowStartPage();
        }

        /// <summary>The index of the page with <see cref="PageName"/>, or -1.</summary>
        public int FindPage()
        {
            if (_clipboard == null || string.IsNullOrEmpty(_pageName))
                return -1;
            for (var i = 0; i < _clipboard.PageCount; i++)
            {
                if (_clipboard.PageName(i) == _pageName)
                    return i;
            }
            return -1;
        }

        /// <summary>Shows the start page. Returns false when the clipboard has no page with that name.</summary>
        public bool ShowStartPage()
        {
            var page = FindPage();
            if (page < 0)
                return false;
            _clipboard.ShowPage(page);
            return true;
        }
    }
}
