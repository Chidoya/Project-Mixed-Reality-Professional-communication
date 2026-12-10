# Roadmap

Wat we nog willen toevoegen en verbeteren, in volgorde. Niet alles in één sessie.

Werkwijze per punt: `/openspec-propose` (of eerst `/openspec-explore` bij een vaag punt), plan nakijken,
`/openspec-apply-change`, testen en committen, `/openspec-archive-change`. Vraag `/openspec` waar we staan.

**Geen dubbel werk:** elk punt staat ook in Notion (Project Tasks, "Roadmap N: ..."). Wie een punt oppakt, zet daar
eerst zijn naam bij Assignee en de status op In progress, en kijkt of niemand anders het al deed. Na de merge: Done.
Er is geen vaste verdeling: Jalil of Liam kan elk punt doen.

Status: `todo`, `verkennen`, `voorgesteld` (change bestaat), `bezig` (change wordt gebouwd), `klaar` (gearchiveerd
of gedaan), `wacht` (wacht op input). Houd de kolommen Status en Change bij bij elke propose en archive.

| # | Punt | Status | Change | Notities |
| --- | --- | --- | --- | --- |
| 1 | `jalil` bijwerken naar Liam's nieuwste werk | klaar | `document-scenario1-v2` (gearchiveerd) | 2026-11-30: `full-loop-infectedLegSchene-v2` gemerged in `jalil` (`c2fe8d1`, compile-check geslaagd). Specs bijgewerkt naar Liam's werk. Twijfel van Jalil: de innerlijke stem in de patient view blijft voorlopig, na een playtest herbekijken. |
| 2 | Dev-tab op het klembord terug | bezig | `dev-mode-start-choice` | De pagina bestaat nog, enkel achter *Dev Mode* (`DevClipboard._devMode`, sinds 2026-11-23). |
| 3 | HUD bovenaan: luistert of praat de patiënt | bezig | `talk-status-hud` | Mag geen feedback over het gesprek geven in de nurse view (spec `patient-view`). |
| 4 | Score volgens de rubric van de verpleegkundestudent | wacht | | Wacht op de rubric en de cursussen: criteria, niveaus, voorbeeldzinnen, wat kritiek is, bron. Vooral data (`rubric[]`, labels in de scenario-JSON). Is de rubric er nog niet, dan eerst punt 5. |
| 5 | Acties aan het bed: water geven, rechtop helpen zitten, tablet geven | bezig | `varied-patient-day`, `bedside-actions`, `patient-1a-look` | Liam (Notion: In progress). 2026-12-04: drie changes voorgesteld: een dag per playthrough (stemming verdrietig/bang/boos, lichaam en verborgen zorg), water en rechtop zitten enkel na een aanbod dat de patiënt aanvaardt, patiënt ligt recht en verband rond het been. Alle drie gebouwd (2026-12-04), wachten op Liam's test en archive. 2026-12-07 playtest: de verjaardag lekte in elke dag; nu enkel nog een zorg (taken 4 in `varied-patient-day`). Tablet en videogesprek later. Als events naar de AI-server (`POST /session/{id}/event`), zodat de rubric ze later kan scoren. Past bij de kleine stap in bed en het videogesprek voor de verjaardag in `disappointed_patient`. |
| 6 | Patiënt beweegt meer en reageert meer op de speler | bezig | `patient-reacts-more`, `patient-interrupts`, `video-call-tablet` | Liam (Notion: In progress). 2026-12-10 gebouwd zonder Liam (autonome run): hoe je hem vindt (slapend, aan de telefoon, uit bed, huilend), zijn stemming verschuift tijdens het gesprek, twee hardhorende personen, knikken, ooghoogte en weglopen als events; onderbrekingen (infuus, telefoon, pijn), hij vraagt zelf iets (bril, drinken), tablet voor het videogesprek. Wacht op de test van Liam en Jalil (`docs/rapport_2026-12-10.pdf`). |
| 7 | Complexer AI-gesprek | bezig | `less-scripted-patient` | 2026-12-07 explore met Liam: het gesprek voelde gestaged, je leert het recept na een paar keer. Gekozen: A (herhaling werkt minder, te vroeg landt niet, wat variatie, minder recept op het klembord) en C (een persoon van de dag). Gebouwd 2026-12-07, wacht op Liam's test (checklist roadmap 5, sectie 4c). Later misschien: B (patiënt brengt zelf iets in) en D (niet-lineair gesprek). |
| 8 | Meer verhaal rond de speler | verkennen | | Eerst `/openspec-explore`. |
| 9 | Puzzel in de patient view om te vinden wat je moet zeggen (misschien) | verkennen | | Eerst `/openspec-explore`; sluit aan bij de Guide op het klembord. |
| 10 | Assets bijwerken | wacht | | Welke assets? |
| 11 | Geluid verbeteren | wacht | | Wat precies? |
| 12 | Muziek | wacht | | Wacht op de muziek van Jalil. `MoodAudio` en de profielen bestaan al. |
| 13 | Naam ingeven in het spel | bezig | `nurse-name-entry` | 2026-12-07 gevraagd door Liam: bij de start typt de student zijn naam op het klembord (laser-toetsenbord, veld altijd leeg), de shift start pas met een naam. Gebouwd, wacht op Liam's test (checklist roadmap 5, sectie 0b). Kleine aanpassing in Jalils `AiShiftStartButton` en de smoke tests: Jalil verwittigen. |
| 14 | Patient view volgt de dag | bezig | `patient-view-follows-day` | Playtest 2026-12-07: innerlijke stem per zorg, geen verjaardagsprops, geen slotkaart en geen ondertitel van de dokter in Prototype1, microfoon wacht 1,5 s. Wacht op Liam's test (checklist 4d). `VoiceActivityTalk` is van Jalil: verwittigen. |
| 15 | Patiëntendossier op het klembord | bezig | `patient-file-page` | 2026-12-07 gevraagd door Liam: meer context in vaktaal (diagnose, verloop van de infectie, status van vandaag) op een eigen pagina Patient. Wacht op Liam's test (checklist 4e). Paginatelling in Jalils smoke tests aangepast: verwittigen. |
| 16 | Minder foute labels | bezig | `fewer-wrong-labels` | Playtest: "antibiotics through the drip" telde als vaktaal, een onbeleefde eerste zin was niet altijd unsafe. Gebouwd 2026-12-10, wacht op test. |
| 17 | Nabespreking per dag, in het Engels | bezig | `debrief-per-day`, `debrief-in-english` | "About today" in de debrief en het shift report, slotkaart per zorg, samenvatting en momenten in het Engels. Gebouwd 2026-12-10, wacht op test. |
| 18 | De beste poging telt in de shift | bezig | `best-attempt-counts` | Kleine aanpassing in Jalils `AiShift`: Jalil nakijken. Gebouwd 2026-12-10. |
| 19 | Testen zonder headset en sessieverslag | bezig | `playthrough-tests` | `tests/run_playthroughs.py` (20 gescripte gesprekken met het echte model) en `tools/session_report.py`. Gebouwd 2026-12-10. |
| 20 | AI-server stopt mee met Unity | bezig | `server-cleanup-on-quit` | Uit `LATER.md`. Geen achtergebleven Python-server meer na een test (geverifieerd 2026-12-10). |
