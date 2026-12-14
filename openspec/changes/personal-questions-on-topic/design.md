# Design

## Context

`Engine._classify` asks the model for `labels`, `evidence_quote`, `off_topic`, `unsafe`. The instruction for
`off_topic` is only "nothing to do with this conversation (weather, sports, AI)". When `off_topic` is true the labels
are dropped (`"off_topic/unsafe: ignored labels"`), and `run_turn` gives the off-topic penalty and a reaction line.

## Decisions

1. **Instruction:** add "A question or remark about him (his life, work, family, home, pets, hobbies) is never
   off topic." to the classifier system prompt.
2. **Python guard** in `_classify`, before the labels are dropped: `off_topic` and not `unsafe`, the sentence has the
   word "you" or "your", and one of `about_him_words` -> `off_topic = False`, note `"off_topic: about him (<word>),
   kept"`. Words in `labels_common.json` (generic, all scenarios): living, job, work, worked, family, wife, husband,
   children, kids, grandchildren, granddaughter, grandson, son, daughter, brother, sister, home, house, dog, cat, pet,
   hobby, hobbies, garden, retired, life, friends, before all this.
3. The labels then come from the model as usual; "What did you do..." is an open question about him, so
   `asked_open_question` is expected (that also unlocks his "asked" facts, the day's person).
4. Not chosen: removing `off_topic` (it still catches "Did you see the football?") or a new label (the existing
   `asked_open_question` fits).

## Data

`labels_common.json`: new top-level `about_him_words`.

## Risks

An unsafe sentence about his family stays unsafe (the guard only touches `off_topic`).
