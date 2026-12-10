# Design

`summary_en` is always made from fixed texts (no model), the same way as the template summary: the first sentence of the
strongest item's `feedback_en`, then "To work on:" and the first sentence of the weakest item's, or "Keep it up.". A
critical error gives `critical_feedback_en`. The panel uses `AiDebriefPanel.Summary(d)`; `DebriefData` takes
`what_happened_en` when it is not empty.
