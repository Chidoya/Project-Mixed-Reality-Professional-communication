# Design

- `_filter_labels`: after the critical and negation checks, a label with `requires_any` is dropped (with a note) when none
  of its words is in the sentence (whole word, case-insensitive, the same `_has_word` as `drop_if_any`).
- `run_turn`: after the filters, when the classifier did not say unsafe, the first word of `rules.unsafe_words` that is
  in the sentence and not negated ("that's not stupid") makes it unsafe, with a note. The usual unsafe effect follows
  (tension +30, trust -25, no AI reply).
- Lists are data. Left out on purpose: words with a normal meaning in a hospital ("bloody" bandage, "culture").
