using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// shift-handover: "Replay handover" on the clipboard's Case page: plays the night nurse's handover again where the
    /// player stands, after the briefing and before the conversation starts. Hidden at other times.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HandoverReplayButton : MonoBehaviour
    {
        [SerializeField] private BriefingDirector _director;
        [SerializeField] private GameObject _visual;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _text = "Replay handover";
        [SerializeField] private string _playingText = "Playing the handover...";

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);
            if (_director == null)
                _director = FindAnyObjectByType<BriefingDirector>(FindObjectsInactive.Include);
        }

        private void OnClick()
        {
            if (_director != null)
                _director.ReplayHandover();
        }

        private void Update()
        {
            var replaying = _director != null && _director.IsReplaying;
            var shown = _director != null && (_director.CanReplay || replaying);
            if (_visual != null && _visual.activeSelf != shown)
                _visual.SetActive(shown);
            _button.interactable = shown && !replaying;
            if (_label != null)
                _label.text = replaying ? _playingText : _text;
        }
    }
}
