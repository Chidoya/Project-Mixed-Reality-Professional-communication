using System;
using TMPro;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// nurse-name-entry: the first screen of the clipboard, "What is your name?". An empty field, letter keys, Space,
    /// Backspace and OK (UI buttons, laser and trigger, also with the XR simulator in the editor). The computer keyboard
    /// is not used: its keys already move the simulator and the clipboard. It covers the clipboard pages until OK with a
    /// name (<see cref="NurseName"/>), then hides itself. The field always starts empty. Lives on a holder object, with
    /// the overlay as its panel (so hiding the panel does not disable this component). Built by NurseNameEntrySetup;
    /// the texts are inspector fields.
    /// </summary>
    public class NurseNameEntry : MonoBehaviour
    {
        [Tooltip("The overlay (paper, keys, field); hidden after OK.")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _field;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private string _hintText = "The patient will call you by this name.";
        [SerializeField] private string _emptyHintText = "<color=#B03030>Type your name first.</color>";
        [SerializeField] private string _caret = "_";

        private string _typed = "";

        /// <summary>Raised after OK with the cleaned name.</summary>
        public event Action<string> Confirmed;

        public string Typed => _typed;
        public bool IsShown => _panel != null && _panel.activeSelf;
        public string HintText => _hint != null ? _hint.text : "";
        public string FieldText => _field != null ? _field.text : "";

        private void OnEnable()
        {
            _typed = "";
            if (_panel != null)
                _panel.SetActive(!NurseName.IsSet);
            ShowHint(_hintText);
            Refresh();
        }

        /// <summary>A key: adds its letter (a key button calls this with its letter).</summary>
        public void Type(string letter)
        {
            if (!IsShown || string.IsNullOrEmpty(letter) || _typed.Length >= NurseName.MaxLength)
                return;
            _typed += _typed.Length == 0 || _typed.EndsWith(" ") ? letter.ToUpperInvariant() : letter.ToLowerInvariant();
            ShowHint(_hintText);
            Refresh();
        }

        public void Space()
        {
            if (_typed.Length > 0 && !_typed.EndsWith(" "))
                Type(" ");
        }

        public void Backspace()
        {
            if (!IsShown || _typed.Length == 0)
                return;
            _typed = _typed.Substring(0, _typed.Length - 1);
            Refresh();
        }

        /// <summary>OK: stores the name and shows the clipboard, or asks for a name when the field is empty.</summary>
        public void Confirm()
        {
            if (!IsShown)
                return;
            if (!NurseName.Set(_typed))
            {
                ShowHint(_emptyHintText);
                return;
            }
            _panel.SetActive(false);
            Confirmed?.Invoke(NurseName.Current);
        }

        private void Refresh()
        {
            if (_field != null)
                _field.text = _typed + _caret;
        }

        private void ShowHint(string text)
        {
            if (_hint != null)
                _hint.text = text;
        }
    }
}
