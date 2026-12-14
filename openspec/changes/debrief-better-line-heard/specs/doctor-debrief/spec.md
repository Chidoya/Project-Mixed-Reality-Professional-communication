# Spec Delta

## ADDED Requirements

### Requirement: The better phrase is always heard or shown
When the head doctor says "You could have said:" (in the feedback points or in a replayed memory), the better phrase
SHALL follow in her voice. When no voice exists for that text, the phrase SHALL be shown as a subtitle near her, also
in scenes where her subtitles are normally off. The intro SHALL NOT be said when no better phrase with text follows.

#### Scenario: The day changed the better phrase of a rubric item
- **WHEN** the day's worry is the birthday, the replayed memory is about rubric item 5 and its better phrase is "We
  could set up a video call so you can see her on her birthday." (the recorded clip says another sentence)
- **THEN** the doctor says "Now listen to this. You could have said:" and then that sentence in her live voice

#### Scenario: The recorded clip matches
- **WHEN** an item's better phrase is the same as the recorded text of its clip
- **THEN** the recorded clip is used, as before

#### Scenario: No voice at all
- **WHEN** the AI server could not voice a better phrase and there is no matching recorded clip
- **THEN** the doctor's subtitle shows the phrase for its reading time, even in Prototype1, and the debrief goes on

#### Scenario: No better phrase
- **WHEN** a weak point or memory has no better phrase (empty text)
- **THEN** the doctor does not say "You could have said:"

### Requirement: Voiced better phrases of the day
The debrief response SHALL carry the doctor's voice for every rubric item whose better phrase differs from the
scenario's base text, next to the voiced feedback points. A phrase that cannot be voiced SHALL keep its text with
empty audio and SHALL NOT break the debrief.

#### Scenario: Item changed by the day
- **WHEN** the debrief is requested for a day whose worry gives item 5 its own better phrase
- **THEN** item 5 in the response has `better_audio_wav_base64` with the doctor's voice of that phrase

#### Scenario: Items with the base text
- **WHEN** an item's better phrase is the scenario's base text
- **THEN** no live audio is made for it (the recorded clip covers it)
