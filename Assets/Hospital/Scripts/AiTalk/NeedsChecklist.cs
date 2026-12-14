using System;
using System.Collections.Generic;
using ProCommVR.AiTalk;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// goodbye-ends-the-talk (roadmap 39): the checklist of the patient's needs on the Goal page of the clipboard. The
    /// lines come from the scenario meta (<c>meta.checklist</c>: the short <c>note_en</c> of each need, then "Say
    /// goodbye"); the server decides what is done (<see cref="AiNpc.ChecklistDone"/>), this only shows it.
    /// <para>
    /// A line that becomes done plays the pen sound at once (also when another page is open) and gets a pen line drawn
    /// over it, left to right, as soon as its row is visible. Sits on an object that stays active (the patient): the
    /// clipboard hangs on the left controller, which XRI turns off while it is not tracked. Built by NeedsChecklistSetup.
    /// </para>
    /// </summary>
    public class NeedsChecklist : MonoBehaviour
    {
        [SerializeField] private AiNpc _npc;
        [SerializeField] private ScenarioBriefing _briefing;
        [Tooltip("The area on the Goal page the rows are stacked in (top to bottom).")]
        [SerializeField] private RectTransform _area;
        [Tooltip("The title above the rows (meta.checklist.title); hidden without a checklist.")]
        [SerializeField] private TMP_Text _title;
        [Tooltip("Style of a row: font, size and colour are copied from this text (it stays hidden).")]
        [SerializeField] private TMP_Text _rowStyle;
        [SerializeField] private float _rowHeight = 9f;
        [SerializeField] private Color _doneTextColor = new Color(0.35f, 0.35f, 0.35f);
        [SerializeField] private Color _lineColor = new Color(0.1f, 0.2f, 0.6f);
        [SerializeField] private float _lineThickness = 0.9f;
        [SerializeField, Min(0.05f)] private float _drawSeconds = 0.35f;
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _penClip;
        [SerializeField] private string _bullet = "☐ ";

        private class Row
        {
            public string Id;
            public TMP_Text Text;
            public RectTransform Line;
            public float Drawn; // 0..1 of the line
            public bool Done;
        }

        private readonly List<Row> _rows = new();
        private AiChecklist _shown;
        private readonly HashSet<string> _done = new();

        /// <summary>The lines of the checklist, top to bottom (tests).</summary>
        public IReadOnlyList<string> Lines => _rows.ConvertAll(r => r.Text != null ? r.Text.text : "");
        /// <summary>The ids done so far, as shown (tests).</summary>
        public IReadOnlyCollection<string> Done => _done;
        /// <summary>How often the pen sound was played (tests).</summary>
        public int PenSounds { get; private set; }
        /// <summary>How far the line of a row is drawn, 0..1 (tests); -1 for an unknown id.</summary>
        public float DrawnOf(string id) => _rows.Find(r => r.Id == id)?.Drawn ?? -1f;

        private void LateUpdate()
        {
            var checklist = CurrentChecklist();
            if (checklist != _shown)
                Build(checklist);
            Sync(_npc != null ? _npc.ChecklistDone : null);
            Animate(Time.deltaTime);
        }

        private AiChecklist CurrentChecklist()
        {
            var meta = _npc != null && _npc.Meta != null ? _npc.Meta : _briefing != null ? _briefing.Meta : null;
            return meta?.checklist != null && meta.checklist.Present ? meta.checklist : null;
        }

        /// <summary>For tests: show this checklist and these done ids without a patient or briefing.</summary>
        public void Show(AiChecklist checklist, string[] done)
        {
            _npc = null;
            _briefing = null;
            if (checklist != _shown)
                Build(checklist);
            Sync(done);
        }

        /// <summary>For tests: run the drawing for this many seconds.</summary>
        public void Tick(float seconds) => Animate(seconds);

        private void Build(AiChecklist checklist)
        {
            foreach (var row in _rows)
                if (row.Text != null)
                {
                    if (Application.isPlaying)
                        Destroy(row.Text.gameObject);
                    else
                        DestroyImmediate(row.Text.gameObject);
                }
            _rows.Clear();
            _done.Clear();
            _shown = checklist;
            if (_area != null)
                _area.gameObject.SetActive(checklist != null);
            if (_title != null)
            {
                _title.gameObject.SetActive(checklist != null);
                if (checklist != null && !string.IsNullOrEmpty(checklist.title))
                    _title.text = checklist.title;
            }
            if (checklist == null || _area == null)
                return;
            for (var i = 0; i < checklist.items.Length; i++)
                _rows.Add(MakeRow(checklist.items[i], i));
        }

        private Row MakeRow(AiChecklistItem item, int index)
        {
            var go = new GameObject("Need " + item.id, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_area, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(0f, _rowHeight);
            rect.anchoredPosition = new Vector2(0f, -index * _rowHeight);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (_rowStyle != null)
            {
                text.font = _rowStyle.font;
                text.fontSize = _rowStyle.fontSize;
                text.color = _rowStyle.color;
            }
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            text.text = _bullet + item.text;

            var line = new GameObject("Pen line", typeof(RectTransform), typeof(Image));
            var lineRect = (RectTransform)line.transform;
            lineRect.SetParent(rect, false);
            lineRect.anchorMin = new Vector2(0f, 0.5f);
            lineRect.anchorMax = new Vector2(0f, 0.5f);
            lineRect.pivot = new Vector2(0f, 0.5f);
            lineRect.anchoredPosition = Vector2.zero;
            lineRect.sizeDelta = new Vector2(0f, _lineThickness);
            lineRect.localRotation = Quaternion.Euler(0f, 0f, 1.2f); // a hand-drawn line is never quite straight
            var image = line.GetComponent<Image>();
            image.color = _lineColor;
            image.raycastTarget = false;
            line.SetActive(false);
            return new Row { Id = item.id, Text = text, Line = lineRect };
        }

        private void Sync(string[] done)
        {
            if (done == null || _rows.Count == 0)
                return;
            if (done.Length < _done.Count)
            {
                Build(_shown); // a new conversation (Try again): start with nothing struck
                if (done.Length == 0)
                    return;
            }
            foreach (var id in done)
            {
                if (!_done.Add(id))
                    continue;
                var row = _rows.Find(r => r.Id == id);
                if (row == null)
                    continue;
                row.Done = true;
                PenSounds++;
                if (_penClip == null)
                    continue;
                if (_audio != null && _audio.isActiveAndEnabled)
                    _audio.PlayOneShot(_penClip);
                else if (Application.isPlaying) // the clipboard is off (controller not tracked): play it where it is
                    AudioSource.PlayClipAtPoint(_penClip, _audio != null ? _audio.transform.position : transform.position,
                        _audio != null ? _audio.volume : 0.8f);
            }
        }

        private void Animate(float dt)
        {
            foreach (var row in _rows)
            {
                if (!row.Done || row.Drawn >= 1f || row.Text == null)
                    continue;
                if (!row.Text.gameObject.activeInHierarchy && Application.isPlaying)
                    continue; // drawn when the player looks at the Goal page
                row.Line.gameObject.SetActive(true);
                row.Drawn = Mathf.Min(1f, row.Drawn + dt / _drawSeconds);
                var width = Mathf.Min(row.Text.preferredWidth, ((RectTransform)row.Text.transform).rect.width);
                row.Line.sizeDelta = new Vector2(width * row.Drawn, _lineThickness);
                if (row.Drawn >= 1f)
                    row.Text.color = _doneTextColor;
            }
        }
    }
}
