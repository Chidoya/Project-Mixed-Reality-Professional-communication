# Proposal

## Why

Playtest Liam (2026-12-07, Quest Link): in the conversation Patient X talked about his brother (worry `losing_leg`), but
in the patient view his inner voice thought about his granddaughter's birthday. The birthday props in room 1A (card,
photo, balloon, party clock) and the closing card of the debrief ("Saturday, 3 pm") also always tell the birthday story,
so on other days they contradict the conversation and on every day they hint at the answer. The doctor's subtitle in the
debrief hangs between the player and the doctor, so the player does not see her. And the open microphone cut sentences in
half ("Maybe you should", "...later this evening and"): it ends a sentence after 0.9 s of silence.

## What Changes

- **The inner voice follows the day:** per hidden worry one thought per emotion (sadness, anger, fear, joy), with the
  same Piper voice, and neutral thoughts when there is no day. The birthday thoughts only on a birthday day.
- **Birthday props removed from Prototype1:** no card, photo, balloon or party clock in room 1A (nurse view and patient
  view). Liam's other scenes keep them. They may come back later, per worry.
- **No closing card in the debrief of Prototype1** for now (it always showed the birthday).
- **No doctor subtitle in the debrief of Prototype1:** she is heard, not read. The doctor test scene keeps it.
- **The conversation no longer knows the card:** the fact "the card on my nightstand" is removed; Emma is only known on
  a birthday day.
- **The open microphone waits 1.5 s of silence** (was 0.9 s) before it sends the sentence.

## Capabilities

### New Capabilities
- `patient-view-day`: what the patient view and the debrief show of the day (inner voice per worry, no birthday props,
  no closing card, no doctor subtitle in Prototype1) and how long the microphone waits.

### Modified Capabilities
- None (described as new requirements so the open changes `varied-patient-day` and `less-scripted-patient` stay as
  they are).

## Impact

- Scene `Assets/_Project/Scenes/Prototype1.unity` (rebuilt). Liam: `InnerVoice`, `InnerVoiceLines`, `PatientPovSetup`,
  `LiamPrototype1Setup`, `DoctorSpeaker`, `DebriefDirector`, 16 new thought clips in `Assets/Hospital/Audio/PatientPov`
  (generator `Tools/AiServer/tools/gen_inner_voice.py`), scenario JSON. Jalil: the default of `_endSilenceSeconds` in
  `VoiceActivityTalk` (one number). Tell Jalil.
- **Content review needed:** the new inner voice lines per worry are written by Claude.
