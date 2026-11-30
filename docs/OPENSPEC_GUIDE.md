# OpenSpec: korte handleiding

OpenSpec houdt bij **hoe de ervaring werkt** (specs) en **wat we gaan veranderen** (changes). Claude Code gebruikt het
via skills die al in de repo staan. Jij hoeft dus enkel de CLI te installeren.

## Opzetten (eenmalig)

1. Haal `jalil` binnen, daar staat alles: `openspec/`, `.claude/skills/` en `.agents/skills/`.
2. Installeer de CLI. Kies één van de twee:

   **In WSL** (zo doet Jalil het):
   ```bash
   curl -o- https://raw.githubusercontent.com/nvm-sh/nvm/v0.40.3/install.sh | bash
   # terminal sluiten en opnieuw openen
   nvm install 22
   npm install -g @fission-ai/openspec@2.2.0
   ```

   **Op Windows** (PowerShell, Node.js 22.20 of hoger nodig, check met `node --version`):
   ```powershell
   npm install -g @fission-ai/openspec@2.2.0
   ```

3. Zet de anonieme statistieken uit: `openspec config set telemetry.enabled false`
4. Check: `openspec --version` geeft `2.2.0`, en in de projectmap geeft `openspec validate --all --strict` alles groen.

**Niet** opnieuw `openspec init` draaien: het project is al opgezet. Moet het toch (bv. na een update van OpenSpec),
gebruik dan `openspec init --tools claude --scope project`, anders komen de skills in je home-map en ziet Claude Code
ze niet in dit project.

## Waar staat wat

| Map of bestand | Wat |
| --- | --- |
| `openspec/specs/<naam>/spec.md` | hoe een deel van de ervaring vandaag werkt (bv. `patient-view`, `ai-conversation`) |
| `openspec/changes/<naam>/` | een geplande wijziging: proposal, delta-specs, design, takenlijst |
| `openspec/changes/archive/` | afgewerkte changes |
| `openspec/ROADMAP.md` | wat we nog willen bouwen, in volgorde, met status |
| `openspec/config.yaml` | projectregels die Claude bij elke stap leest |

## Een punt van de roadmap doen

1. **Claimen in Notion** (Project Tasks, taak "Roadmap N: ..."): je naam bij Assignee en status In progress. Staat er al
   iemand, kies dan een ander punt. Zo doen we geen dubbel werk.
2. **Plannen:** in Claude Code `/openspec-propose <wat je wil>`. Bij een vaag idee eerst `/openspec-explore`.
3. **Nakijken:** lees de proposal en de takenlijst in `openspec/changes/<naam>/`. Aanpassen kan gewoon in de chat
   of met `/openspec-update-change`. Er is nog geen code geschreven.
4. **Bouwen:** `/openspec-apply-change`. Stop je halverwege, dan gaat een volgende sessie verder waar de takenlijst
   stopte.
5. **Testen en committen** (compile-check, smoke tests, liefst op de Quest).
6. **Afsluiten:** `/openspec-archive-change`. De specs worden bijgewerkt en de change gaat naar het archief.
7. **Notion:** status Done na de merge.

Waar staan we? Typ `/openspec` (zonder meer) of vraag "waar staan we in de roadmap?". In de terminal: `openspec list`
(lopende changes) of `openspec view` (overzicht).

## Tips

- Specs en changes zijn in het Engels (taal van de code); de roadmap en de chat in het Nederlands.
- Een kleine fix (een typfout, een waarde) heeft geen change nodig. Een nieuwe feature of iets dat een spec verandert wel.
- Pas je iets aan zonder change, kijk dan of een spec in `openspec/specs/` nog klopt.
