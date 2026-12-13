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
    /// patient-sbar-sheet: with <c>meta.sbar</c> the file is an SBAR nurse report sheet, each section in a block with a
    /// coloured letter bar. A side shows as many sections as there are blocks: with four blocks (sbar-one-page) S, B, A
    /// and R fit on one page and the side button stays hidden; with two blocks the sheet has two sides and
    /// <see cref="TurnOver"/> (the side button) shows the other one. The blocks are stacked in the sheet area, each as
    /// high as its rows need. Without <c>sbar</c> the old running text (<c>meta.chart</c>) is shown. Built by
    /// PatientFilePageSetup.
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
        [Tooltip("The blocks of a side, top to bottom (four: S, B, A and R on one page).")]
        [SerializeField] private Block[] _blocks = new Block[0];
        [Tooltip("sbar-one-page: the area the blocks are stacked in (y of the top and bottom edge, in page units), the gap " +
                 "between blocks, the height of a block's header strip and the smallest block height. Top = bottom: no layout.")]
        [SerializeField] private float _sheetTop;
        [SerializeField] private float _sheetBottom;
        [SerializeField] private float _blockGap = 2f;
        [SerializeField] private float _headerHeight = 12f;
        [SerializeField] private float _minBlockHeight = 30f;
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
        /// <summary>The side shown (always 0 when all sections fit on one page).</summary>
        public int Side { get; private set; }
        /// <summary>How many sides the sheet has (1 with four blocks).</summary>
        public int Sides { get; private set; } = 1;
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
            if (!ShowsSbar || Sides < 2)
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

            var perSide = _blocks.Length;
            Sides = Mathf.Max(1, (sbar.sections.Length + perSide - 1) / perSide);
            Side = Mathf.Clamp(Side, 0, Sides - 1);
            var letters = new StringBuilder();
            for (var i = 0; i < perSide; i++)
            {
                var index = Side * perSide + i;
                var section = index < sbar.sections.Length ? sbar.sections[index] : null;
                var block = _blocks[i];
                if (block == null)
                    continue;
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
            if (_turnOverButton != null)
                _turnOverButton.SetActive(Sides > 1);
            if (_turnOverLabel != null)
                _turnOverLabel.text = $"<b>Side {Side + 1}/{Sides} ></b>";
            StackBlocks();
        }

        /// <summary>
        /// sbar-one-page: stacks the shown blocks from the top of the sheet area, each as high as its header and rows
        /// need at the largest font size. Space left over is shared evenly; when the rows need more than there is, every
        /// block shrinks in proportion and the rows' auto size makes the text smaller.
        /// </summary>
        private void StackBlocks()
        {
            if (_sheetTop <= _sheetBottom)
                return;
            var shown = new System.Collections.Generic.List<(RectTransform rect, float need)>();
            foreach (var block in _blocks)
            {
                if (block?.Root == null || !block.Root.activeSelf || !(block.Root.transform is RectTransform rect))
                    continue;
                var need = _headerHeight + 6f;
                if (block.Body != null && block.Body.font != null) // no font (tests): an even share
                {
                    var width = block.Body.rectTransform.rect.width;
                    var size = block.Body.fontSize;
                    var auto = block.Body.enableAutoSizing;
                    block.Body.enableAutoSizing = false;
                    block.Body.fontSize = auto ? block.Body.fontSizeMax : size;
                    need += block.Body.GetPreferredValues(block.Body.text, width > 1f ? width : 170f, 0f).y;
                    block.Body.fontSize = size;
                    block.Body.enableAutoSizing = auto;
                }
                shown.Add((rect, Mathf.Max(_minBlockHeight, need)));
            }
            if (shown.Count == 0)
                return;
            var room = _sheetTop - _sheetBottom - _blockGap * (shown.Count - 1);
            var total = 0f;
            foreach (var s in shown)
                total += s.need;
            var extra = total < room ? (room - total) / shown.Count : 0f;
            var scale = total > room ? room / total : 1f;
            var y = _sheetTop;
            foreach (var (rect, need) in shown)
            {
                var height = need * scale + extra;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y - height / 2f);
                y -= height + _blockGap;
            }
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
