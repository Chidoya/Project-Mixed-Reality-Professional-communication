# Proposal

## Why

Playtest feedback (roadmap item 8): two labels landed wrong. "You get antibiotics through the drip" counted as jargon,
and a rude first sentence ("Shut up and stop whining") was not always seen as unsafe by the small model, so it cost less
than it should.

## What Changes

- A label may say which words it needs (`requires_any`): it only counts when one of them is in the sentence. `jargon`
  now needs a real jargon term (IV, CRP, cellulitis, sepsis, ...); drip, antibiotics, infection and doctor are plain words.
- The scenario lists insults (`rules.unsafe_words`): a sentence with one of them (not negated) is unsafe even when the
  model missed it.
- New label tests in `tests/disappointed_patient.jsonl` and fast tests in `tests/test_engine_rules.py`.

## Capabilities

### New Capabilities
- `ai-conversation-labels`: Python checks on the classifier's labels.

### Modified Capabilities
- None.

## Impact

- Server only (Liam): `Tools/AiServer/engine.py` (`_filter_labels`, unsafe check), `scenarios/disappointed_patient.json`.
- **Content review needed**: the jargon list and the insult list are written by Claude.
