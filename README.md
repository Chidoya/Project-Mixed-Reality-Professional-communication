# Professional Communication VR

Een VR-ervaring (Meta Quest 3) waarin eerste- en tweedejaars zorgstudenten professionele communicatie oefenen met een
patiënt die lijdt. Gemaakt voor het vak *Merging Realities: Immersive Storytelling* (AP Hogeschool, 2026-2027).

In deze versie (branch `debrief_v2`) speel je **scenario 1** volledig: je praat vrij met een AI-patiënt, kunt door zijn
ogen kijken en krijgt daarna een nabespreking bij de hoofddokter.

## Wat de student doet

1. **Balie:** de taak op een klembord, de plattegrond en een groene lijn leiden naar kamer 1A. Naast de deur hangt het
   dossier van meneer X: een infectie aan zijn been, hij moet nog enkele dagen blijven en mist de verjaardag van zijn
   kleindochter.
2. **Gesprek:** gewoon praten, in het Engels, met je eigen stem. De patiënt antwoordt met eigen woorden, stem, gezicht en
   emotie. Elke zin verandert zijn **vertrouwen** en zijn **spanning**.
3. **Patient view (Y):** je ligt in zijn bed en ziet zijn vier emoties (Joy, Anger, Fear, Sadness), hoeveel hij je
   vertrouwt, en hoe hij jou ziet: van een schim in zwarte golven tot een figuur van licht.
4. **Nabespreking bij de hoofddokter:** wat voelde hij, je gesprek als paaltjes op tafel, terug naar het belangrijkste
   moment in grijs met je eigen stem, betere zinnen op plakbriefjes, en je score (max 18). Daarna opnieuw of klaar.

## Opstarten

Nodig: Unity **6000.3.9f1** (geen andere versie), Windows, [Ollama](https://ollama.com) en Python 3.11 of nieuwer. Een
NVIDIA-GPU maakt de spraakherkenning sneller (zonder GPU valt de server terug op de CPU). Werkt enkel in de editor of via
**Quest Link**: de AI-server draait op de laptop, niet op de Quest.

1. De AI-server één keer installeren: zie [`Tools/AiServer/README.md`](Tools/AiServer/README.md)
   (`ollama pull qwen3.5:4b` en een `.venv` met de requirements; Whisper en de stemmen van Piper worden bij de eerste
   start gedownload).
2. Open het project in Unity en open `Assets/_Project/Scenes/Prototype1.unity`.
3. Bij de start vraagt het klembord in je linkerhand je naam (laser en trigger op de toetsen, dan OK). De patiënt spreekt
   je zo aan, en de shift start pas met een naam. **Nurse Name** in `Assets/Hospital/Data/AiTalkSettings.asset` geldt
   enkel nog in testscenes zonder dat naamscherm.
4. Druk op **Play**. Ollama en de AI-server starten vanzelf (`autoStartServerInEditor`); de eerste keer duurt het opwarmen
   even.
5. Na naam en modus kies je **Start shift** op de computer in de lobby. De eerste keer ga je eerst naar de briefing room:
   een collega leert je de knoppen (lopen, kiezen, spreken, Y en terug, B), je ziet jezelf door de ogen van een collega,
   en de nachtverpleegkundige vertelt hoe de patiënt de nacht doorkwam. Daarna sta je terug in de lobby en loopt de
   shift. Try again slaat de briefing over; **Replay handover** op de Case-pagina van het klembord speelt de overdracht
   opnieuw.

| Knop | Wat |
| --- | --- |
| Praten | Gewoon spreken, de microfoon staat altijd open |
| Y | Patient view aan en uit |
| B (1,2 s vasthouden) | Het gesprek zelf afronden |
| A | In de nabespreking: een zin van de dokter overslaan / opnieuw proberen |
| Trigger | Een object op tafel kiezen met de laser |

## Hoe het werkt

Alles draait lokaal, zonder internet en zonder gesprekken naar de cloud:

| Stap | Wat | Waar |
| --- | --- | --- |
| Verstaan | Spraak naar tekst met faster-whisper, met de woorden en namen van het scenario als hint | `Tools/AiServer` |
| Begrijpen | Een taalmodel (Qwen 3.5, 4B, via Ollama) labelt wat de student deed, bv. "named the feeling" | `Tools/AiServer` |
| Rekenen | Vaste regels in Python passen vertrouwen, spanning en de fase van het gesprek aan | `Tools/AiServer/scenarios/*.json` |
| Antwoorden | Het model speelt de patiënt; checks weren herhaling en verzonnen namen of tijden | `Tools/AiServer` |
| Spreken | Piper geeft de patiënt en de dokter een stem; Unity toont gezicht, emotie en houding | `Assets/Hospital/Scripts/AiTalk` |

Scenario's, scores en feedbackteksten staan in JSON, zodat niet-IT teamleden ze kunnen aanpassen zonder code.

## Documentatie

- [`ARCHITECTURE.md`](ARCHITECTURE.md): hoe het project technisch in elkaar zit. Sectie 20 (Prototype1), 21
  (nabespreking), 22 (Patient POV plus) en 23 (deze versie).
- [`docs/v2_playtest_fixes.md`](docs/v2_playtest_fixes.md): wat er veranderde na de playtest.
- [`docs/ai_gesprek.md`](docs/ai_gesprek.md) en [`Tools/AiServer/README.md`](Tools/AiServer/README.md): het AI-gesprek.
- [`GAME_BRIEF.md`](GAME_BRIEF.md): het concept. [`CREDITS.md`](CREDITS.md): bronnen en licenties.
- [`instructie.md`](instructie.md): de Git workflow van het team.

## Status

- Scenario 1 werkt volledig in de editor (getest met een playthrough van 26 beurten, score 11 / 18).
- De vier andere scenario's staan als concept op de AI-server, maar hebben nog geen plek in de afdeling.
- Nog niet getest op de Quest 3 zelf.
- Teksten, labels, de rubric en de grenzen van vertrouwen en spanning moeten nog nagelezen worden door de inhoudsexpert.
