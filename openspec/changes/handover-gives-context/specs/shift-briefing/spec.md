# shift-briefing

## MODIFIED Requirements

### Requirement: Spoken handover of the day
The night nurse SHALL tell, in 5 to 7 spoken lines with subtitles, who the patient is, why he stays, one sentence on
how he is today, how his night was, what he took and did not take, and one observation linked to the hidden worry.
The lines SHALL come from templates in the scenario file, filled in with the drawn day, the same day as the clipboard.
The hidden worry itself SHALL NOT be told.

#### Scenario: Wife with dementia day
- **WHEN** the hidden worry of the day is his wife with dementia
- **THEN** the night nurse says he asked if someone could call home and mentioned Anna, and does not say dementia or
  that she is alone

#### Scenario: Losing his leg day
- **WHEN** the hidden worry is losing his leg
- **THEN** the night nurse says he kept looking at his leg and mentioned his brother, and does not say that his
  brother lost a leg

#### Scenario: No voice available
- **WHEN** the AI server cannot speak the lines
- **THEN** the subtitles are shown for the same time and the briefing continues
