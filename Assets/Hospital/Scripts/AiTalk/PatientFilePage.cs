using ProCommVR.AiTalk;
using TMPro;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-file-page: the "Patient" page of the clipboard. Shows the patient's file (diagnosis, treatment, course,
    /// plan, in nursing terms) and today's status of the drawn day, from the scenario meta (<c>chart</c>) that
    /// <see cref="ScenarioBriefing"/> loads. The text lives in the scenario JSON (Tools/AiServer/scenarios), not here.
    /// </summary>
    public class PatientFilePage : MonoBehaviour
    {
        [SerializeField] private ScenarioBriefing _briefing;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [TextArea, SerializeField] private string _loadingText = "Loading the patient file... (the AI server is starting)";
        [SerializeField] private string _defaultTitle = "PATIENT FILE";

        private AiScenarioMeta _shown;

        public string Text => _body != null ? _body.text : "";
        public string Title => _title != null ? _title.text : "";

        private void OnEnable() => Refresh(true);

        private void LateUpdate() => Refresh(false);

        private void Refresh(bool force)
        {
            var meta = _briefing != null ? _briefing.Meta : null;
            if (!force && meta == _shown)
                return;
            _shown = meta;
            var chart = meta?.chart;
            var hasChart = chart != null && !string.IsNullOrEmpty(chart.text);
            if (_title != null)
                _title.text = $"<b>{(hasChart && !string.IsNullOrEmpty(chart.title) ? chart.title : _defaultTitle)}</b>";
            if (_body != null)
                _body.text = hasChart ? chart.text.TrimEnd() : _loadingText;
        }
    }
}
