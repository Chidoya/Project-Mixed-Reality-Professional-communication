namespace ProCommVR.AiTalk
{
    /// <summary>Whose turn it is in the voice conversation, as the <see cref="TalkStatusHud"/> shows it.</summary>
    public enum TalkState
    {
        GettingReady,
        Listening,
        HearingYou,
        Thinking,
        Speaking,
        MicrophoneOff,
    }

    /// <summary>
    /// Decides the talk state from the patient (Liam's AiNpc) and the microphone (<see cref="VoiceActivityTalk"/>).
    /// One rule, in the priority of the spec <c>talk-status</c>: Speaking, Getting ready, Thinking, Microphone off,
    /// Hearing you, Listening. Getting ready comes before Thinking because the patient is already busy while it connects
    /// to the AI server. Says nothing about how the conversation goes: no trust, emotion or score.
    /// </summary>
    public static class TalkStatus
    {
        /// <param name="npcSpeaking">The patient's voice plays.</param>
        /// <param name="npcBusy">The patient waits for the AI server (connecting or thinking about an answer).</param>
        /// <param name="conversationStarted">The AI server opened the conversation.</param>
        /// <param name="mic">The microphone state; <see cref="VoiceActivityTalk.State.Ready"/> without a microphone component.</param>
        public static TalkState From(bool npcSpeaking, bool npcBusy, bool conversationStarted, VoiceActivityTalk.State mic)
        {
            if (npcSpeaking)
                return TalkState.Speaking;
            if (!conversationStarted || mic == VoiceActivityTalk.State.Starting)
                return TalkState.GettingReady;
            if (npcBusy || mic == VoiceActivityTalk.State.Sending)
                return TalkState.Thinking;
            switch (mic)
            {
                case VoiceActivityTalk.State.Off:
                    return TalkState.MicrophoneOff;
                case VoiceActivityTalk.State.Hearing:
                    return TalkState.HearingYou;
                case VoiceActivityTalk.State.Waiting:
                    // A short moment after the patient's voice the microphone does not listen yet: still his turn.
                    return TalkState.Speaking;
                default:
                    return TalkState.Listening;
            }
        }
    }
}
