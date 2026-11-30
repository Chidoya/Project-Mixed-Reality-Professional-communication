# Design

## Context

The behaviour already exists in `jalil` since the merge `c2fe8d1` and is described in `ARCHITECTURE.md` sections 21,
21.1 and 22 and in `docs/v2_playtest_fixes.md`. This change only updates the specs (see proposal.md - Why). The specs were
written from those documents; the implementation is not changed.

## Goals / Non-Goals

**Goals:**
- Main specs describe Prototype1 as it behaves after the merge, so the next roadmap items start from a correct baseline.

**Non-Goals:**
- No code, scene or data changes, and no fixes for the open points Liam listed (patient view during the memory, the
  button version of the debrief, room 1A in `ShiftHospital` still using the younger patient).
- `ShiftHospital` and `Scenario01_PatientRoom` are not described here: the specs cover Prototype1.

## Decisions

- **New capability `disappointed-patient` for Patient X and the birthday card**, instead of putting him in
  `patient-view` or `ai-conversation`. His appearance, face and story objects belong to the scenario, and other
  scenarios will get their own patient capability. Alternative: one `patients` capability for all, rejected because each
  scenario has different story objects.
- **MODIFIED for the three existing debrief requirements**, ADDED for the new steps. The old requirements described a
  panel that the student no longer sees, so keeping them as ADDED would leave contradictions in the main spec.
- **Specs stay behavioural**: no class names; thresholds that a teacher may want to check (70% for a good outcome, trust
  55 for item 8, max score 18) are in the specs because they are visible to the student.
- **Where the content lives** (unchanged by this change): the doctor's lines in
  `Assets/Hospital/Data/Debrief/DebriefLines_Scenario1.json`, feedback and rubric items 8 and 9 in
  `Tools/AiServer/scenarios/disappointed_patient.json`, story objects, face mapping and inner voice in ScriptableObjects
  under `Assets/Hospital/Data/PatientPov/`, the student's name in the `Nurse Name` field of `AiTalkSettings`.

## Risks / Trade-offs

- [The specs are based on the documentation, not on a fresh play-through] → The tasks verify the key behaviours with
  the existing smoke tests and Python tests before archiving.
- [The `shift-loop` spec still says the doctor "says a short line and opens the debrief"] → Still true in spirit (she
  greets and leads the debrief); left unchanged to keep this change small.
