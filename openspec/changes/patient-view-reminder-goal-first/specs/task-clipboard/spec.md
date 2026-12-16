## ADDED Requirements

### Requirement: The clipboard opens on the Goal page
When the game starts and again when the shift starts, the clipboard SHALL show the Goal page (the task, the night
notes and the checklist of his needs), not the first page. The student SHALL still be able to turn to every other page.
The page to open on SHALL be set by its name, without code.

#### Scenario: Start of the shift
- **WHEN** the student starts the shift at the computer in the lobby
- **THEN** the clipboard shows the Goal page

#### Scenario: Other pages still available
- **WHEN** the clipboard shows the Goal page and the student turns the page
- **THEN** the next page appears as before
