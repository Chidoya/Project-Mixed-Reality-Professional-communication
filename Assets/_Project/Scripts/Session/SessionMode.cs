using System;
using UnityEngine;

namespace ProCommVR.Session
{
    /// <summary>The mode of a run: not chosen yet, the student experience, or with the developer controls.</summary>
    public enum SessionModeKind
    {
        None,
        Regular,
        Dev,
    }

    /// <summary>
    /// The mode the player chose at the start of the game (<see cref="SessionModeMenu"/>). It is chosen once and holds
    /// until the game is closed, also after Try again. It lives only in this object (no PlayerPrefs), so every new start
    /// asks again and a student never inherits Dev mode from the previous player.
    /// <para>Readers: <see cref="Testing.DevClipboard"/> (the Dev page) and <see cref="AiTalk.AiShiftStartButton"/>
    /// (no shift before a mode is chosen).</para>
    /// </summary>
    public class SessionMode : MonoBehaviour
    {
        public SessionModeKind Current { get; private set; } = SessionModeKind.None;
        public bool IsChosen => Current != SessionModeKind.None;
        public bool IsDev => Current == SessionModeKind.Dev;

        /// <summary>Raised once, when the mode is chosen.</summary>
        public event Action<SessionModeKind> Chosen;

        /// <summary>Chooses the mode. Only the first choice counts; returns false if a mode was already chosen.</summary>
        public bool Choose(SessionModeKind mode)
        {
            if (IsChosen || mode == SessionModeKind.None)
                return false;
            Current = mode;
            Debug.Log($"[ProCommVR] Session mode: {mode}.", this);
            Chosen?.Invoke(mode);
            return true;
        }
    }
}
