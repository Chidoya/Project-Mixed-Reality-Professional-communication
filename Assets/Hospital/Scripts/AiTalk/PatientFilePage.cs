using System;
using System.Text;
using ProCommVR.AiTalk;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-file-page: the "Patient" page of the clipboard. Shows the patient's file (diagnosis, treatment, course,
    /// plan, in nursing terms) and today's status of the drawn day, from the scenario meta that
    /// <see cref="ScenarioBriefing"/> loads. The text lives in the scenario JSON (Tools/AiServer/scenarios), not here.
    /// <para>
    /// patient-sbar-sheet: with <c>meta.sbar</c> the file is an SBAR nurse report sheet with two sides: side 1 shows
    /// Situation and Background, side 2 Assessment and Recommendation, each in a block with a coloured letter bar.
    /// <see cref="TurnOver"/> (the side button on the page) shows the other side. Without <c>sbar</c> the old running text
    /// (<c>meta.chart</c>) is shown. Built by PatientFilePageSetup.
    /// </para>
    /// </summary>
    public class PatientFilePage : MonoBehaviour
    {
        [Serializable]
        public class Block
        {
            public GameObject Root;
            public Image Bar;
            public TMP_Text Letter;
            public TMP_Text Name;
            public TMP_Text Body;
        }

        [SerializeField] private ScenarioBriefing _briefing;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [TextArea, SerializeField] private string _loadingText = "Loading the patient file... (the AI server is starting)";
        [SerializeField] private string _defaultTitle = "PATIENT FILE";

        [Header("patient-sbar-sheet")]
        [Tooltip("The two blocks of a side (top, bottom).")]
        [SerializeField] private Block[] _blocks = new Block[0];
        [Tooltip("The button that turns the sheet over, and its label.")]
        [SerializeField] private GameObject _turnOverButton;
        [SerializeField] private TMP_Text _turnOverLabel;
        [Tooltip("Colour of the letter bar for S, B, A and R (as on the SBAR nurse report sheet).")]
        [SerializeField] private Color[] _letterColors =
        {
            new Color(0.61f, 0.58f, 0.71f), // S purple
            new Color(0.73f, 0.62f, 0.54f), // B brown
            new Color(0.79f, 0.58f, 0.58f), // A pink
            new Color(0.48f, 0.68f, 0.61f), // R green
        };

        private const string Letters = "SBAR";
        private AiScenarioMeta _shown;

        /// <summary>All text of the file: with SBAR every row of both sides (tests search in it).</summary>
        public string Text { get; private set; } = "";
        public string Title => _title != null ? _title.text : "";
        /// <summary>0: Situation and Background, 1: Assessment and Recommendation.</summary>
        public int Side { get; private set; }
        public bool ShowsSbar { get; private set; }
        /// <summary>The letters shown on the current side (e.g. "SB").</summary>
        public string SideLetters { get; private set; } = "";

        private void OnEnable()
        {
            Side = 0; // a new look at the page starts at the front
            Refresh(true);
        }

        private void LateUpdate() => Refresh(false);

        /// <summary>Shows the other side of the SBAR sheet (the side button on the page).</summary>
        public void TurnOver()
        {
            if (!ShowsSbar)
                return;
            Side = 1 - Side;
            Refresh(true);
        }

        /// <summary>For tests: show this meta without the briefing.</summary>
        public void Show(AiScenarioMeta meta)
        {
            _briefing = null;
            Render(meta);
        }

        private void Refresh(bool force)
        {
            if (_briefing == null && !force)
                return;
            var meta = _briefing != null ? _briefing.Meta : _shown;
            if (!force && meta == _shown)
                return;
            Render(meta);
        }

        private void Render(AiScenarioMeta meta)
        {
            _shown = meta;
            var sbar = meta?.sbar;
            ShowsSbar = sbar != null && sbar.Present && _blocks.Length >= 2;
            if (ShowsSbar)
            {
                RenderSbar(sbar);
                return;
            }
            SetBlocksActive(false);
            var chart = meta?.chart;
            var hasChart = chart != null && !string.IsNullOrEmpty(chart.text);
            if (_title != null)
                _title.text = $"<b>{(hasChart && !string.IsNullOrEmpty(chart.title) ? chart.title : _defaultTitle)}</b>";
            Text = hasChart ? chart.text.TrimEnd() : _loadingText;
            if (_body != null)
            {
                _body.gameObject.SetActive(true);
                _body.text = Text;
            }
        }

        private void RenderSbar(AiSbar sbar)
        {
            if (_body != null)
                _body.gameObject.SetActive(false);
            if (_title != null)
                _title.text = $"<b>{(string.IsNullOrEmpty(sbar.title) ? _defaultTitle : sbar.title)}</b>";
            SetBlocksActive(true);

            var all = new StringBuilder(sbar.title).AppendLine();
            foreach (var section in sbar.sections)
                all.AppendLine(section?.name).AppendLine(Rows(section));
            Text = all.ToString();

            var letters = new StringBuilder();
            for (var i = 0; i < 2; i++)
            {
                var index = Side * 2 + i;
                var section = index < sbar.sections.Length ? sbar.sections[index] : null;
                var block = _blocks[i];
                if (block.Root != null)
                    block.Root.SetActive(section != null);
                if (section == null)
                    continue;
                letters.Append(section.letter);
                var colour = ColourOf(section.letter);
                if (block.Bar != null)
                    block.Bar.color = colour;
                if (block.Letter != null)
                    block.Letter.text = section.letter;
                if (block.Name != null)
                {
                    block.Name.text = $"<b>{section.name}</b>";
                    block.Name.color = colour * 0.85f + new Color(0f, 0f, 0f, 0.15f);
                }
                if (block.Body != null)
                    block.Body.text = Rows(section);
            }
            SideLetters = letters.ToString();
            var sides = (sbar.sections.Length + 1) / 2;
            if (_turnOverButton != null)
                _turnOverButton.SetActive(sides > 1);
            if (_turnOverLabel != null)
                _turnOverLabel.text = $"<b>Side {Side + 1}/{sides} ></b>";
        }

        private static string Rows(AiSbarSection section)
        {
            if (section?.rows == null)
                return "";
            var text = new StringBuilder();
            foreach (var row in section.rows)
            {
                if (row == null)
                    continue;
                if (text.Length > 0)
                    text.Append('\n');
                text.Append("<b>").Append(row.label).Append(":</b> ").Append(row.value);
            }
            return text.ToString();
        }

        private Color ColourOf(string letter)
        {
            var at = string.IsNullOrEmpty(letter) ? -1 : Letters.IndexOf(letter[0]);
            return at >= 0 && at < _letterColors.Length ? _letterColors[at] : Color.gray;
        }

        private void SetBlocksActive(bool on)
        {
            foreach (var block in _blocks)
            {
                if (block?.Root != null)
                    block.Root.SetActive(on);
            }
            if (_turnOverButton != null)
                _turnOverButton.SetActive(on);
        }
    }
}
