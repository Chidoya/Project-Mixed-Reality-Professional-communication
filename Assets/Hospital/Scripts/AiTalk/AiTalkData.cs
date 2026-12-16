using System;

namespace ProCommVR.Hospital.AiTalk
{
    // JSON van Tools/AiServer (zie Tools/AiServer/README.md). Veldnamen = JSON-sleutels, voor JsonUtility.
    // Ontbrekende velden blijven op hun standaardwaarde; "null" wordt een lege string.

    [Serializable]
    public class AiStateSnapshot
    {
        public int anger;
        public int trust;
        public string band;
        public string phase;
    }

    [Serializable]
    public class AiTimings
    {
        public int stt_ms;
        public int classify_ms;
        public int state_ms;
        public int actor_ms;
        public int tts_ms;
        public int total_ms;
        public int request_total_ms;
        public int classify_calls; // aantal AI-oproepen (2 = eerste antwoord afgekeurd en opnieuw gevraagd)
        public int actor_calls;
    }

    /// <summary>Eén beurt (antwoord van /turn/audio) of de openingszin (opening van /session/start).</summary>
    [Serializable]
    public class AiTurn
    {
        public bool retry;
        /// <summary>conversation-quick-fixes: the server heard the patient's own line back (echo): no turn, ignore it.</summary>
        public bool echo;
        public string transcript;
        public string reply;
        public string emotion;
        public string animation;
        public string pose;
        public string[] labels;
        public string evidence_quote;
        public bool off_topic;
        public bool @unsafe;
        public bool fallback_used;
        public int anger;
        public int trust;
        public string band;
        public string phase;
        public string ended;
        /// <summary>De kritieke fout die het gesprek in deze beurt beëindigde (anders leeg).</summary>
        public AiCritical critical;
        public AiStateSnapshot before;
        public AiStateSnapshot after;
        /// <summary>bedside-actions: de actie die de student in deze zin aanbood (give_water, sit_up) of leeg.</summary>
        public string offered_action;
        /// <summary>patient-reacts-more: his mood now (after a shift during the conversation), e.g. "sad".</summary>
        public string mood_now;
        /// <summary>patient-reacts-more: he is hard of hearing and did not catch a long sentence.</summary>
        public bool asked_to_repeat;
        /// <summary>patient-interrupts: something interrupts the conversation in this turn (empty id = nothing). JsonUtility
        /// always fills it, so check <see cref="AiInterruption.Present"/>.</summary>
        public AiInterruption interruption;
        /// <summary>patient-interrupts: he asks for something himself in this turn (empty id = nothing).</summary>
        public AiRequest request;
        /// <summary>bedside-actions: de patiënt aanvaardt die actie (Python heeft het laatste woord).</summary>
        public bool accepts;
        /// <summary>goodbye-ends-the-talk: the checklist ids (meta.checklist) that are done after this turn or event;
        /// null when the scenario has no checklist.</summary>
        public string[] checklist_done;
        public AiTimings timings_ms;
        public int tts_ms;
        public string audio_wav_base64;
        // Alleen in de opening (van /session/start)
        /// <summary>De dag van deze playthrough (stemming, lichaam, zorg); leeg voor scenario's zonder "days".</summary>
        public AiDay day;
        public float time_limit_seconds;
        public string time_up_line;
        public string rest_animation;
        public string tension_name;
        public string character_name;
        /// <summary>Optioneel (alleen in de opening): case, guide en de grenzen van het gesprek uit het scenario.</summary>
        public AiScenarioMeta meta;
        /// <summary>Nummer van de beurt (1, 2, ...); 0 in de opening.</summary>
        public int turn;

        // Alleen in Unity, niet van de server
        [NonSerialized] public bool localFallback;
        /// <summary>conversation-quick-fixes: not a turn (an echo): AiNpc plays nothing and raises no TurnApplied.</summary>
        [NonSerialized] public bool ignored;
        [NonSerialized] public string error;
        [NonSerialized] public int roundTripMs;

        public bool HasEnded => !string.IsNullOrEmpty(ended);
    }

    /// <summary>Grenzen van het gesprek uit het scenario (meta.progress): fasen, einde en escalatie.</summary>
    [Serializable]
    public class AiProgressMeta
    {
        public string[] phases;
        public float resolve_trust;
        public float resolve_tension;
        public float escalate_tension;
        public float escalate_trust;
        public int min_turns_total;

        public bool Present => phases != null && phases.Length > 0;
    }

    /// <summary>De briefing van het scenario (meta.case), voor het klembord.</summary>
    [Serializable]
    public class AiCaseMeta
    {
        public string title;
        public string text;
    }

    /// <summary>patient-sbar-sheet: the patient file as an SBAR nurse report sheet (meta.sbar).</summary>
    [Serializable]
    public class AiSbar
    {
        public string title;
        public AiSbarSection[] sections;
        public bool Present => sections != null && sections.Length > 0;

        public AiSbarSection Section(string letter)
        {
            if (sections == null)
                return null;
            foreach (var s in sections)
            {
                if (s != null && s.letter == letter)
                    return s;
            }
            return null;
        }
    }

    /// <summary>One SBAR section: its letter (S, B, A, R), its name and rows "Label: value".</summary>
    [Serializable]
    public class AiSbarSection
    {
        public string letter;
        public string name;
        public AiSbarRow[] rows;
    }

    [Serializable]
    public class AiSbarRow
    {
        public string label;
        public string value;
    }

    /// <summary>Een tip voor de verpleegkundige bij een toestand van de patiënt (meta.guide).</summary>
    [Serializable]
    public class AiGuideHint
    {
        public string when;
        public string title;
        public string text;
    }

    /// <summary>Wat Unity over het scenario mag tonen naast het gesprek zelf (meta in de opening).</summary>
    [Serializable]
    public class AiScenarioMeta
    {
        public AiProgressMeta progress;
        public AiCaseMeta @case;
        /// <summary>patient-file-page: het dossier van de patiënt (vaktaal) met de status van vandaag, voor het klembord.</summary>
        public AiCaseMeta chart;
        /// <summary>patient-sbar-sheet: the same file as an SBAR sheet (S, B, A, R) with the rows of the drawn day.</summary>
        public AiSbar sbar;
        public AiGuideHint[] guide;
        /// <summary>De geloten dag (enkel bij /scenarios/{id}/meta met ?day=...); leeg zonder "days".</summary>
        public AiDay day;
        /// <summary>shift-handover: what the night nurse says in the briefing room about this day.</summary>
        public AiHandover handover;
        /// <summary>goodbye-ends-the-talk: the checklist of his needs for the Goal page (no items without needs).</summary>
        public AiChecklist checklist;
    }

    /// <summary>goodbye-ends-the-talk: the Goal page checklist: his needs of the day, then "Say goodbye".</summary>
    [Serializable]
    public class AiChecklist
    {
        public string title;
        public AiChecklistItem[] items;
        public bool Present => items != null && items.Length > 0;
    }

    [Serializable]
    public class AiChecklistItem
    {
        public string id;
        public string text;
    }

    /// <summary>
    /// shift-handover: the night nurse's spoken handover (from the scenario's "handover" block and the drawn day: mood,
    /// body, start; never the hidden worry). Spoken with <see cref="AiTalkClient.Speak"/>.
    /// </summary>
    [Serializable]
    public class AiHandover
    {
        public string speaker;
        public string voice;
        public float length_scale = 1f;
        public string[] lines;
        public bool Present => lines != null && lines.Length > 0;
    }

    [Serializable]
    public class AiSpeakRequest
    {
        public string text;
        public string voice;
        public float length_scale = 1f;
    }

    [Serializable]
    public class AiSpeakResponse
    {
        public string audio_wav_base64;
        public int tts_ms;
    }

    /// <summary>
    /// De dag van een playthrough (varied-patient-day): id "mood+body+worry" om terug te sturen naar /session/start,
    /// de stemming (voor tests), de ids van de aanwijzingen in de kamer en de acties die hij vandaag weigert.
    /// Nooit als tekst aan de student tonen.
    /// </summary>
    [Serializable]
    public class AiDay
    {
        public string id;
        public string mood;
        public string[] room_clues;
        public string[] declines;
        /// <summary>patient-reacts-more: how the nurse finds him (lying, asleep, on_phone, getting_up, crying).</summary>
        public string start;
        /// <summary>patient-reacts-more: the person of the day is hard of hearing.</summary>
        public bool hard_of_hearing;

        public bool Present => !string.IsNullOrEmpty(id);
        /// <summary>Het derde deel van het id (de verborgen zorg), leeg als er geen is.</summary>
        public string Worry
        {
            get
            {
                var parts = (id ?? "").Split('+');
                return parts.Length >= 3 ? parts[2] : "";
            }
        }
    }

    [Serializable]
    public class AiStartResponse
    {
        public string session_id;
        public AiTurn opening;
    }

    // --- Nabespreking (/session/{id}/debrief) ------------------------------------------------

    [Serializable]
    public class AiDebriefItem
    {
        public int id;
        public string kind;
        public string criterion;
        public string criterion_nl;
        public int score;
        public int[] scores;
        public bool uncertain;
        public string evidence_quote;
        /// <summary>Beurt van het citaat (0 = geen).</summary>
        public int evidence_turn;
        public string feedback;
        /// <summary>De feedback in het Engels (voor de dokter in de nabespreking); leeg bij een oudere server.</summary>
        public string feedback_en;
        public string better_phrase;
        /// <summary>debrief-better-line-heard: the doctor's live voice of better_phrase when the day changed it (else empty).</summary>
        public string better_audio_wav_base64;
    }

    [Serializable]
    public class AiKeyMoment
    {
        public int turn_index;
        public string what_happened;
        public string what_happened_en; // debrief-in-english ("" = the scenario has no English yet)
        public string effect;
        public int anger_after;
    }

    /// <summary>patient-interrupts: the drip pump beeps, his phone rings, a pain peak.</summary>
    [Serializable]
    public class AiInterruption
    {
        public string id;
        public string sound;
        public string emotion;

        public bool Present => !string.IsNullOrEmpty(id);
    }

    /// <summary>patient-interrupts: his own request; action = the bedside action it unlocks (hand_glasses, give_water).</summary>
    [Serializable]
    public class AiRequest
    {
        public string id;
        public string action;
        public string @event;

        public bool Present => !string.IsNullOrEmpty(id);
    }

    /// <summary>debrief-per-day: what the debrief says about this day, and the consequence card of the day's worry.</summary>
    [Serializable]
    public class AiDayReview
    {
        public string[] lines_en;
        public AiConsequence consequence;
        public string mood;
        public string mood_now;
        public string worry;
        public string start;

        public bool Present => lines_en != null && lines_en.Length > 0;
    }

    /// <summary>The consequence card of the day's worry ("picture": false = only text, the pictures are of the party).</summary>
    [Serializable]
    public class AiConsequence
    {
        public string title;
        public string good;
        public string mixed;
        public string critical;
        public bool picture = true;

        public bool Present => !string.IsNullOrEmpty(good);
    }

    [Serializable]
    public class AiDebriefTimings
    {
        public int total_ms;
        public int[] runs_ms;
    }

    /// <summary>De kritieke fout die het scenario beëindigde (leeg als er geen was).</summary>
    [Serializable]
    public class AiCritical
    {
        public string label;
        public int turn;
        public string quote;
        public string title;
        public string feedback;
        /// <summary>Titel en uitleg in het Engels (voor de dokter); leeg bij een oudere server.</summary>
        public string title_en;
        public string feedback_en;

        public bool Present => !string.IsNullOrEmpty(label);
    }

    /// <summary>
    /// patient-needs-debrief: one feedback point of the doctor. role = critical, improve or praise; kind = missed_cue,
    /// wrong_feeling, need_unmet, too_early, repeat, item, critical or praise. The audio is the doctor's voice rendered by
    /// the server for this conversation ("" when Piper could not speak it: then the text is shown without voice).
    /// </summary>
    [Serializable]
    public class AiFeedbackPoint
    {
        public string role;
        public string kind;
        public int item_id;
        public string need;
        /// <summary>The turn the point is about (0 = none).</summary>
        public int turn;
        public string quote;
        public string his_line;
        public string text_en;
        public string better_phrase;
        public string note_en;
        public string audio_wav_base64;
        public string better_audio_wav_base64;
    }

    [Serializable]
    public class AiDebrief
    {
        public string session_id;
        public string end_reason;
        public string summary;
        public string summary_en; // debrief-in-english
        public AiDayReview day_review; // debrief-per-day (null without a day)
        public AiDebriefItem[] items;
        public int total_score;
        public int max_score;
        public AiKeyMoment[] key_moments;
        public int[] anger_curve;
        public int[] trust_curve;
        public AiDebriefTimings timings_ms;
        public string tension_name_nl;
        public AiCritical critical;
        // v2: the end state (trust and mood are part of the score) and the feeling of the whole conversation
        public int final_trust;
        public int final_tension;
        public AiFeltEmotion felt_emotion;
        /// <summary>patient-needs-debrief: at most three points (critical, improve, praise) in the order the doctor says
        /// them; null or empty for a scenario without needs (then the doctor uses the items as before).</summary>
        public AiFeedbackPoint[] feedback_points;

        // Alleen in Unity
        [NonSerialized] public string error;
        [NonSerialized] public int roundTripMs;
        public bool Failed => !string.IsNullOrEmpty(error);
    }

    [Serializable]
    internal class AiEndRequest
    {
        public string reason;
    }

    [Serializable]
    internal class AiTextRequest
    {
        public string session_id;
        public string text;
    }

    [Serializable]
    internal class AiEventRequest
    {
        public string @event;
    }

    [Serializable]
    internal class AiStartRequest
    {
        public string scenario_id;
        public string nurse_name;
        public string day;
        public string avoid_worry;
    }

    /// <summary>v2: what the patient felt most over the whole conversation (Joy, Anger, Fear, Sadness or empty).</summary>
    [Serializable]
    public class AiFeltEmotion
    {
        public string emotion;
        public float share;
    }
}
