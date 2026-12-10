# Proposal

## Why

Playtest feedback 2026-12-10 (Liam):
- The infection should come from his **knee replacement**: that is why he has the infection and why he cannot go home
  yet. Today the case says only "a leg infection" and the patient file says cellulitis from a wound on the shin.
- The previous shift cannot have given him **breakfast**: breakfast is served in the morning shift. The night notes and
  the handover say "refused breakfast" and "pushed his breakfast tray away". Use the evening meal instead.
- Small inconsistency found while exploring: the persona says "an older man", the clipboard says 51.

## What Changes

- The reason he stays becomes an **infected knee replacement** (right knee, placed earlier, fictional): in the Case
  page, the Patient file (diagnosis, treatment, course, plan), the night nurse's handover intro, the persona and facts,
  the Whisper vocabulary and the debrief texts that name the infection.
- The patient talks about "my new knee" / "my knee replacement"; the label `jargon` keeps everyday words (knee,
  infection, antibiotics, drip) allowed and adds the real nursing terms (prosthetic joint infection, PJI, arthroplasty).
- What the previous shifts saw about food is about **last night's dinner**, not breakfast: night notes, handover lines
  and the clue key. The breakfast tray in room 1A stays: the player sees it in the morning, it is not reported.
- One age everywhere: 51 (persona "a man of 51").
- The dressing on the 3D patient moves from the shin to the right knee, if the current look shows it on the shin.

## Capabilities

### New Capabilities
- `patient-case`: the medical facts of Patient X that every source (case, file, handover, persona, debrief) must share.

### Modified Capabilities
- (none in `openspec/specs/`; the texts live in the scenario JSON)

## Impact

- Data only for the AI server: `Tools/AiServer/scenarios/disappointed_patient.json` (Liam). No new labels.
- Scene: `Assets/_Project/Scenes/Prototype1.unity` only if the dressing moves (Liam's `PatientLookSetup` / U-ward
  builder, then rebuild Prototype1). Jalil's code is not touched.
- Voice clips that contain the infection (handover intro is spoken live by `/speak`; inner voice and debrief clips are
  regenerated with the existing tools).
- Content review: all medical lines (diagnosis, treatment, course, what the patient knows) are written by Claude and
  MUST be reviewed by the content expert. The `jargon` label change also needs a check.
