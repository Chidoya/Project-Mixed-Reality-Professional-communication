# Spec Delta

## ADDED Requirements

### Requirement: Echo guard on the server
When a spoken sentence is almost the same as one of the patient's own recent lines (the opening or his last replies),
the AI server SHALL treat it as an echo of his own voice: it SHALL NOT be a student turn, SHALL NOT change tension,
trust or phase, and SHALL NOT make the patient ask the student to repeat. The client SHALL ignore it silently and keep
listening.

#### Scenario: The opening line is heard back
- **WHEN** the patient has just said "What's the point? I just want to stay in bed and go home." and the next spoken
  transcript is "What's the point, I just want to stay in bed and go home"
- **THEN** no turn is logged, tension and trust do not change, the patient says nothing and the microphone keeps
  listening

#### Scenario: The student reflects a few of his words
- **WHEN** the patient said "I just want to go home" and the student says "You just want to go home, and today feels
  pointless?"
- **THEN** the sentence is a normal student turn

### Requirement: Reaction to an insult
When the student's sentence is unsafe (an insult, a threat, hateful or sexual content) and the conversation does not
escalate, the patient SHALL react to that kind of sentence (hurt or curt, in the tone of his mood) with a line from the
scenario data, and SHALL NOT use a line that ignores it. He SHALL NOT say the same reaction line twice in a row.

#### Scenario: A rude sentence
- **WHEN** the student insults the patient and the tension stays below the escalation limit
- **THEN** the patient answers with a short hurt or curt reaction to being spoken to like that, not with a line such as
  "I'd rather be at home."

### Requirement: Reaction to off-topic talk
When the student's sentence has nothing to do with the conversation, the patient SHALL react with a short line from the
scenario data that shows he does not want to talk about that now, in the tone of his mood, and SHALL NOT say the same
line twice in a row.

#### Scenario: Talking about football
- **WHEN** the student talks about last night's football match
- **THEN** the patient briefly says he does not feel like talking about that, and tension rises as before

### Requirement: Critical reaction fits the day
The patient's fixed reaction to a critical error SHALL fit the day: it SHALL only mention the day's worry (for example
his dog or a party) when that worry was already discovered in this conversation, otherwise it SHALL use a neutral line;
its emotion SHALL come from the mood of the day.

#### Scenario: False discharge promise on a dog day
- **WHEN** the day's worry is his dog, the dog was not mentioned yet, and the student promises he can go home
- **THEN** the patient's last line does not mention a party or the dog, and the conversation ends as a critical error

#### Scenario: Worry already known
- **WHEN** the student promises a discharge after the patient told about his granddaughter's party
- **THEN** the patient's last line may mention the party

### Requirement: Animation follows the emotion
The language model SHALL NOT choose the patient's body animation. The AI server SHALL derive it from the patient's
emotion and the animations the current band allows, so a reply never needs an animation correction.

#### Scenario: A patient in bed
- **WHEN** the patient lies in bed (every band allows only Laying) and replies with the emotion Sad
- **THEN** the turn's animation is Laying and the turn log has no animation correction note

### Requirement: A stronger label replaces a weaker one
When one sentence gets two labels where one is the full version of the other (as declared in the scenario data), only
the stronger label SHALL count for that sentence.

#### Scenario: Naming the emotion
- **WHEN** the student says "I can see you're really sad and disappointed. That must be hard."
- **THEN** the sentence counts as named_emotion only, and named_emotion_partial is not counted or remembered as used

### Requirement: Quote without a second model call
When the classifier returns an evidence quote with extra text around it, the AI server SHALL clean the quote and match
it to the student's sentence itself. It SHALL NOT ask the language model a second time for the quote; when no part
matches, the whole sentence SHALL be the quote and the turn SHALL be marked as uncertain evidence.

#### Scenario: Quote with trailing markdown
- **WHEN** the classifier returns the quote `hurts a lot. What is on your mind?"}**` for the sentence "It sounds like
  today hurts a lot. What is on your mind?"
- **THEN** the quote becomes "hurts a lot. What is on your mind?" and the turn used one classifier call

## MODIFIED Requirements

### Requirement: The student's name
The patient SHALL call the student by the student's own name, taken from the settings or from an introduction such as
"I'm Jalil" (also in lower case). The patient SHALL NOT call the student "X" in any form (for example "Mr. X", "Mister X"
or "nurse X") or any other name.

#### Scenario: Student introduces themselves
- **WHEN** the student says "I'm jalil"
- **THEN** the patient addresses the student as Jalil and never as X

#### Scenario: Mr. X
- **WHEN** the model's reply is "I was a baker, Mr. X. Now I can't do anything."
- **THEN** the patient says "I was a baker. Now I can't do anything." without X
