# CLAUDE.md: Professional Communication VR (Immersive Storytelling)

Dit bestand wordt automatisch ingeladen door Claude Code bij elke sessie in deze repo.
Het bevat de projectcontext.
Houd dit bestand actueel: "Status" en "Beslissingen" zijn het geheugen van het project.

## OpenSpec

Specs van hoe de ervaring vandaag werkt staan in `openspec/specs/` (één map per capability), geplande
wijzigingen in `openspec/changes/`. Projectregels voor de artifacts staan in `openspec/config.yaml`.
De roadmap (wat we nog willen bouwen, in volgorde, met status) staat in `openspec/ROADMAP.md`.
Handleiding (opzetten en gebruiken): `docs/OPENSPEC_GUIDE.md`.
- Skills: `/openspec-explore`, `/openspec-propose`, `/openspec-apply-change`, `/openspec-archive-change`
  (in `.claude/skills/` en `.agents/skills/`, aangemaakt met `openspec init --tools claude --scope project`).
- CLI: OpenSpec 2.2.0 in WSL (Node 22.20 of hoger), bv. `openspec validate --all --strict`.
- Specs in het Engels (taal van de code). Een grotere feature: eerst een change voorstellen, na de bouw archiveren
  zodat de specs kloppen met de code.

## Over het project

- Vak: Merging Realities: Immersive Storytelling (AP Hogeschool Antwerpen), multidisciplinair, 2026-2027.
- Opdracht "Professional Communication": een VR-ervaring waarmee eerste- en tweedejaars
  zorgstudenten hun professionele communicatie (en veerkracht) trainen in situaties
  waarin mensen lijden, zichtbaar of niet.
- Voorbeeld uit de opdracht: ViCoSim (Artevelde).
- Mogelijke varianten (nog te kiezen): slechtnieuwsgesprek, motiverende gespreksvoering,
  (psycho)educatie, gesprek met suïcidale patiënt, omgaan met agressie.
- Platform: Meta Quest 3 (standalone, Android). Publicatie via SideQuest + APK.
- Nooit echte patiëntgegevens gebruiken: enkel fictieve of goedgekeurde scenario's.

## Team (5)

| Rol | Persoon | Opleiding | Verantwoordelijk voor |
| --- | --- | --- | --- |
| Developer | Liam | EA-ICT | TODO |
| Developer | TODO | EA-ICT | TODO |
| Content / script | TODO | Communicatie | Dialoogscript, playbook, gesprekstechnieken |
| Story / media | TODO | Journalistiek | Storyboard, opnames, demo video, documentatie |
| Inhoudsexpert | TODO | TODO (mogelijk verpleegkunde) | Realisme, theorie, testen met doelgroep |

## Belangrijke data

- DocLab Amsterdam: 14-15 november 2026 (verplicht voor COMM/JOU, optioneel voor ons).
- Midterm presentatie + peer assessment 1: TODO datum.
- Prototype demo: TODO datum.
- Finale presentatie + peer assessment 2: januari 2027, TODO datum.

Mijlpalen (volgorde uit de lesplanning): concept en user-centered design, storystructuur en
immersiedesign, midterm, opnames en prototype bouwen, prototype demo, finetuning en finale.

## Op te leveren (eindbeoordeling)

VR-applicatie
- Gedeelde map met alle assets, documenten, code, clips en APK.
- Publicatie op SideQuest.

Documentatie
- Teamsamenstelling + rollen + groepsnummer.
- Titel die het functionele doel duidelijk maakt + visual.
- Geschreven playbook + visuele storyboards (logica van de simulatie).
- Toepassing van theoretische concepten in de VR-ervaring (min. 1 A4).
- 1 paragraaf: waarom VR een meerwaarde is t.o.v. zonder VR.
- Ervaring multidisciplinaire samenwerking (min. 1/2 A4).
- Individuele conclusie per teamlid (min. 10 zinnen).
- Volgende stappen van prototype naar echt product (min. 1/2 A4).

Opnames
- Filmpje (demo) van de VR-applicatie.
- Opgenomen teampresentatie (max. 20 minuten).

Theorie uit de les die we kunnen gebruiken: levels of immersion (involvement, engrossment,
total immersion), typologie (strategic, tactical, spatial, narrative, temporal, emotional),
dissociation, presence, flow, model van Hyunkook Lee (plausibility, interestingness, interactivity).

## Notion

Workspace "Kyumin Yominro's Space". Notion is voor planning en coördinatie, GitHub is de bron
van waarheid voor code. Beweer nooit dat Notion bijgewerkt is als de tool het niet effectief deed.

- Project Hub: https://app.notion.com/p/3f7b4e82942c814299f4c9f681a5b10c
- Project Tasks (database): https://app.notion.com/p/9c8d4928ebf64c3590c2105c1bb85a2f
  - Velden: Task, Status (Not started / In progress / Done), Assignee, Priority (Low / Medium / High),
    Workstream (Research / Storytelling / Unity / Testing / Documentation / Presentation),
    Schedule (datum of periode), GitHub Issue (URL), Notes.
  - Zet in Notes: acceptatiecriteria, persoonlijke branch en feature branch.
- Brainstorm & Storyboards: https://app.notion.com/p/3f7b4e82942c8122b2ffc5a7f25a50f6
- Meetings & Decisions (meeting template + decision log): https://app.notion.com/p/3f7b4e82942c8141b782f6a0ac0cd3f1
- Unity & GitHub (technische afspraken + build log): https://app.notion.com/p/3f7b4e82942c81c5bd43dcb6241856fe
- Documentation & Deliverables (eindchecklist): https://app.notion.com/p/3f7b4e82942c81948963ce83a92131ad

Taak in Notion
1. Taak bestaat in Project Tasks met Assignee, Workstream, Priority en Schedule.
2. Codetaak: GitHub issue aanmaken en de link in "GitHub Issue" zetten.
3. Status "In progress" bij de start, "Done" na de merge in de persoonlijke branch.
4. Demo build: datum, versie, toestel, resultaat en blockers in de build log (pagina Unity & GitHub).
5. Belangrijke beslissing: decision log in Notion en "Beslissingen" hieronder.

## Technische stack

- GitHub repo: https://github.com/Chidoya/Project-Mixed-Reality-Professional-communication
- Unity versie: 6000.3.9f1 (Unity 6.3). Beide developers exact deze versie, geen upgrade zonder akkoord.
- Render pipeline: URP (aanbevolen voor Quest)
- XR: XR Interaction Toolkit 3.6.1 + OpenXR 1.18.0 (XR Plug-in Management 4.7.0),
  Meta Quest feature, profielen Oculus Touch en Meta Quest Touch Plus. Details: `ARCHITECTURE.md`.
- Interactie: laserpointer op beide controllers, trigger = select, grip = activate, geen gaze-select.
- Dialoogsysteem: twee varianten. Keuzeknoppen (Jalil): eigen ScriptableObjects (`Assets/_Project/Dialogue/Scenarios/`).
  Vrij gesprek (Liam): lokale AI-server `Tools/AiServer` met scenario's in JSON (`Tools/AiServer/scenarios/`).
- Spraak: faster-whisper (spraak naar tekst, `small.en`) en Piper (stemmen), beide lokaal in `Tools/AiServer`;
  in Unity een open microfoon (`VoiceActivityTalk`). Taalmodel: Ollama met `qwen3.5:4b`.
- Build target: Android, ARM64, IL2CPP, min. API 32, Vulkan, Linear color space

## Unity en code conventies

Unity
- Asset Serialization: Force Text en Version Control mode: Visible Meta Files (beide al ingesteld).
- Git LFS en `.gitattributes`: nog niet ingesteld. Voorstel, maar enkel na akkoord van het team
  (geen bestaande history migreren): fbx, blend, png, jpg, psd, wav, mp3, mp4.
- Eén persoon tegelijk in een scene; werk zoveel mogelijk in prefabs. Scene-eigenaar staat in Notion.
- Mappenstructuur onder `Assets/_Project/`: `Scenes/`, `Scripts/`, `Prefabs/`,
  `Art/`, `Audio/`, `Dialogue/`, `Materials/`, `Settings/`, `Editor/` (editor-scripts).
- Third-party assets buiten `_Project/` laten. Package-samples staan in `Assets/Samples/` en
  worden niet aangepast; wijzigingen aan de XR rig gebeuren in de prefab variant
  `Assets/_Project/Prefabs/XR Origin (ProCommVR).prefab`.
- Houd `ARCHITECTURE.md` bij bij elke stap die iets opzet of verandert (zie `GAME_BRIEF.md`).

Code (C#)
- Namespace: `ProCommVR`.
- PascalCase voor klassen en publieke members, `_camelCase` voor private fields.
- Dialoogcontent hoort in data (bestanden), niet hardcoded in scripts, zodat
  niet-IT teamleden het script kunnen aanpassen zonder Unity-kennis.
- Test op de Quest 3 zelf, niet alleen in de editor. Doel: stabiel 72 fps.
  Kan er niet op de headset getest worden, zeg dat dan expliciet in het eindrapport.

## Build validatie

Voor elke commit die Unity-bestanden of C# raakt draai je een Unity batchmode
compile-check, niet enkel vertrouwen op wat de editor toont:

```bash
"/mnt/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Unity.exe" \
  -batchmode -quit -nographics \
  -projectPath "<pad naar dit project>" \
  -logFile "<pad naar dit project>/build.log"
```

- Commit enkel als het logbestand geen compile-errors bevat.
- Kan Unity in deze omgeving niet draaien (geen toegang tot het Windows-bestandssysteem
  of de Unity-installatie), zeg dat dan expliciet in plaats van te doen alsof er gecheckt is.
- Dit is een compile-check, geen volledige Android-build. Een Android-build testen
  (bijvoorbeeld voor een demo) gebeurt apart en enkel na overleg, want dat duurt langer.

## Hoe Claude moet helpen

- Antwoord in het Nederlands, code, commits en PR-beschrijvingen in het Engels.
- Geen em dashes in teksten; gebruik punten, komma's of dubbele punten.
- Lees deze file en de relevante code voor je iets voorstelt.
- Stel bij grote wijzigingen eerst een plan voor en wacht op akkoord.
- Teksten voor de documentatie (playbook, theorie, reflectie) mogen als concept,
  maar de individuele reflecties schrijft elk teamlid zelf.
- Na een belangrijke beslissing of mijlpaal: stel voor om "Status" en "Beslissingen"
  hieronder bij te werken, en de Notion decision log.
- Hou rekening met gevoelige thema's (suïcide, agressie): realistisch en respectvol,
  met een duidelijke debriefing en uitstapmogelijkheid in de ervaring.

## Status

- 2026-10-12: Notion hub, subpagina's en taakdatabase aangemaakt; database nog leeg.
  In Notion zijn enkel Liam en Jalil lid. GitHub repo met leeg Unity 6.3 URP project
  (branches `main`, `Jalil`, `Liam`). Jalil zette `instructie.md` (Git workflow voor Claude Code)
  op `main`; `Jalil` en `Liam` zijn op 2026-10-12 bijgewerkt naar `main`. Nog geen `.gitattributes`/LFS,
  geen XR packages, geen README, geen branch protection gecontroleerd.
  Scenario, rollen en data nog niet beslist.
- 2026-10-18: Jalil installeerde per ongeluk Unity 6000.6.6f1. Bevestigd dat het project bij
  de afgesproken versie 6000.3.9f1 blijft, zodat het bestaande lege project niet geüpgraded
  moet worden. Jalil installeert 6000.3.9f1 ernaast via Unity Hub (beide versies kunnen
  naast elkaar bestaan).
- 2026-10-19: PR #10 (`feature/jalil/scenario01-patient-room` naar `Jalil`) gemerged.
  Scenario 1 uitgewerkt (uit het brondocument, scores 3/0/-2/1, mood Somber) in
  `Scenario01_PatientRoom.unity` (4x4m kamer, deur-bed-raam). Eigen URP-materialen
  gebruikt omdat de asset-kit Standard-shaders had. Patient X zit rechtop op de bedrand
  ipv plat liggend. Proximity-bug opgelost met marge. Directe feedback vervangen door
  NPC-houding + korte reactiezin; volledige uitleg staat enkel nog op het eindscherm.
  Enkel compile-check en screenshot-renders gecontroleerd, nog niet getest in Play mode
  of op de Quest 3 zelf. De 4 reactiezinnen zijn door Claude verzonnen, nog niet
  nagekeken door content/inhoudsexpert.
- 2026-10-20: PR #11 (`feature/jalil/shift-gameloop`) en PR #12 (`feature/jalil/shift-followups`)
  gemerged in `jalil`. Shift-loop in `ShiftHospital.unity` (briefing, 5 patiëntkamers, timer,
  eindscherm) met mood per kamer (licht, deurbordje, sfeer). Elke patiënt heeft een interne
  `PatientId` (`patient-01` tot `patient-05`); op het scherm blijft het "Patient X".
  De patiënt zit op een stoel naast het bed (niet meer op de bedrand). Nieuwe component
  `MoodAudio` vloeit over naar het geluid van de mood; nu enkel placeholder-tonen.
  Getest: batchmode compile-check en Play mode smoke tests met de XR-simulator
  (`RunShiftLoop`, `RunShiftTimeout`, `RunScenario01Mood`, alle drie geslaagd).
  Nog niet getest op de Quest 3 of via Quest Link, overvloeien van het geluid niet beluisterd.
- 2026-10-25: PR #15 (Scenario 2, de boze dochter in de gang van verdieping 3) is rechtstreeks in `main` gemerged,
  niet in `jalil`. `origin/jalil` staat nog op PR #13. Kamer 2B is sinds Scenario 2 weer een kamer van Liam.
- 2026-10-26: Scenario 3 (de arts en de familie) gebouwd op `feature/jalil/scenario03-doctor-family`, op aanvraag van
  Jalil gestart vanaf de Scenario 2-commit `b594ba1` (optie B), omdat `jalil` Scenario 2 nog niet bevat. Taak 3 speelt aan
  de verpleegpost van verdieping 2 met kamer 2C als bureau van de arts; kamer 2A is weer van Liam. Nieuw en herbruikbaar:
  mood per antwoord, een toeschouwer (`BystanderSpeech`), `NpcAttention`, `BusyNpc` en `FacePlayer`. Getest: batchmode
  compile-check en Play mode smoke tests met de XR-simulator (alle bestaande plus `RunScenario03Good`/`Poor`). Nog niet
  getest op de Quest 3 of via Quest Link. Tekst, scores en reacties door Claude geschreven, nog na te kijken.
- 2026-10-26: Scenario 4 (familie van een patiënt met een slechte prognose) gebouwd op
  `feature/jalil/scenario04-poor-prognosis` (bovenop Scenario 3), in kamer 1B: nieuwe mood `Distressed` (paars, gedimd),
  slapende patiënt in bed, de vrouw staat op als de speler nadert, monitor met vitale functies. Ontdekt: in Liam's
  opgeslagen scene staan zijn patiënten (1A, 2A, 3A) op het nulpunt; de shift-builder verbergt die van 2A en 3A met een
  waarschuwing. Getest: compile-check en alle smoke tests (ook `RunScenario04Good`/`Poor`). Niet op de Quest 3 getest.
- 2026-10-26: Scenario 5 (verbaal agressieve patiënt, privacy) gebouwd op `feature/jalil/scenario05-aggressive-patient`
  (bovenop Scenario 4), in de gedeelde kamer 1C met twee bedden, een privacygordijn (plek-keuze, telt 1 punt) en een
  meeluisterende buurman. Nieuw: een antwoord kan de taak laten mislukken (`Fails Task`, uitkomst `FailedAnswer`, rood
  alarm). Alle vijf taken uit de bron zitten nu in de shift. Getest: compile-check en alle 13 smoke tests. Niet op de
  Quest 3 getest; tekst, scores en reacties door Claude geschreven, nog na te kijken door content en inhoudsexpert.
- 2026-11-10/11 (Liam): vrij gesprek met AI, als variant naast Jalils keuzeknoppen.
  - `Tools/AiServer` (Python, buiten `Assets/`): lokale server met FastAPI, Ollama (`qwen3.5:4b`),
    faster-whisper (spraak naar tekst, GPU) en Piper (stem per personage). Per beurt: labels
    classificeren, spanning en vertrouwen in Python, antwoord van het personage, checks in Python
    (geen herhaling, geen verzonnen tijden of namen), stem. Alles loopt lokaal op de laptop.
  - Alle 5 scenario's van Jalil als JSON in `Tools/AiServer/scenarios/` (1, 3, 4 en 5 zijn concepten
    die nog nagelezen moeten worden door een docent verpleegkunde). Kritieke fouten (vals ontslag,
    valse hoop, diagnose hardop) beëindigen het scenario meteen.
  - Nabespreking: scores in Python uit de labels per beurt, vaste Nederlandse feedback per rubric-item,
    3 belangrijke momenten, samenvatting uit vaste teksten. Duurt minder dan een seconde.
  - Unity (`Assets/Hospital/Scripts/AiTalk/`): push-to-talk (spatie, rechtertrigger), `AiNpc` stuurt gezicht,
    animatie, kijkrichting, mond en stem; nabesprekingspaneel (A/B, R/Enter); testscene
    `Assets/Scenes/liam_ai_gesprek_test.unity` met scenariokiezer (toetsen 1-5, linker joystick).
  - Branches `feature/liam/ai-gesprek` en `feature/liam/ai-gesprek-unity` staan als back-up op origin,
    nog geen PR naar `Liam`. Uitleg: `docs/ai_gesprek.md` en `Tools/AiServer/README.md`.
  - Nog niet getest: echte microfoon, Quest (knoppen, joystick, headset). De Unity Editor maakt de server
    ongeveer 2x trager (gedeelde GPU); op een losse Quest speelt dat niet.
- 2026-11-22: Prototype1 gebouwd op `feature/jalil/prototype1` (vanaf `origin/jalil`, plus een merge van Liam's
  `feature/liam/ai-gesprek-unity` met zijn U-afdeling), na Jalils playtest van de patient view. Nieuwe scene
  `Assets/_Project/Scenes/Prototype1.unity` in Liam's U-afdeling: briefing in de gang, AI-gesprek met Liam's patiënt in
  kamer 1A (rechtertrigger praten, Y patient view, B vasthouden om af te ronden), daarna naar de dokter in de
  briefingruimte (ballon, dan Liam's nabesprekingspaneel; A opnieuw, B klaar). Het vertrouwen van de AI-server is de
  reputatie (`PatientReputation`), getoond als trust-meter in de HUD. In de patient view is de speler een witte figuur
  met een trust-aura (`ReputationAura`: vleugels van licht, gouden aura, niets, zwarte vloeistof, zwarte golven).
  Playtest-fixes: HUD dichter (1,1 m), Fear donkerder, regen binnen met plassen, planten op de vloer.
  Getest: compile-check en Play mode smoke tests (`RunPrototype1` met de echte AI-server plus 8 regressietests), alle
  geslaagd. Niet getest op de Quest 3 of via Quest Link; werkt enkel in de editor of via Quest Link (AI-server op de
  laptop). PR #25 naar `jalil` staat open en bevat ook Liam's AI-branch. Gewerkt in een aparte worktree
  `Project_prototype1`. Volgende stap: Jalils playtest, daarna de volledige gameloop voor de playtest van de lector.
- 2026-11-22: Liam, `feature/liam/patient-pov-plus` (vanaf `origin/jalil`, lokaal, niet gepusht): Patient POV plus
  (`ARCHITECTURE.md` sectie 22). Liam's gezichten overgezet; in Scenario 1 vervangt `Patient_Male_Old` (met verband) de
  capsule; één `EmotionHolder` stuurt nu ook het gezicht en de blik, de verpleegkundige zoals de patiënt haar ziet, kaart,
  foto, ballon en klok van de kleindochter, hartslag met haptics, dof geluid en een innerlijke stem (Piper). In Jalils
  builders enkel de capsule vervangen en één regel `PatientPovSetup.AddToScene`. Getest met batchmode en Play mode smoke
  tests (zie het eindrapport); niet op de Quest 3 getest.
- 2026-11-23: Liam, `feature/liam/full-loop-v2` (vanaf `full-loop-infectedLegSchene`, worktree `Project_v2`, lokaal):
  v2 van Scenario 1 met de verbeterpunten uit de playtest (`docs/v2_playtest_fixes.md`): vertrouwen en stemming tellen
  mee in de score (max 18), de vraag "wat voelde hij?" kijkt naar het hele gesprek, "ik mag je niet laten gaan, enkel de
  dokter" is geen vals ontslag meer, Whisper krijgt woorden en naam als hint, de patiënt noemt de student nooit X, de
  verjaardagskaart staat dicht tot de student iets positiefs voorstelt. Getest: Python-tests (ook live met Ollama),
  EditMode 11/11, smoke tests (RunMemoryReplay faalt op de gekende instabiele GC-check). Niet op de Quest 3 getest.
- 2026-11-30: Liam, branch `debrief_v2` (vanaf `feature/liam/full-loop-v2`, worktree `Project_v2`), gepusht naar origin
  `debrief_v2`, nog geen PR. Volledige playthrough in de editor opgenomen (26 beurten, vertrouwen 25 naar 97, score 11 / 18).
  Nieuw: `README.md` (opstarten, knoppen, werking, status) en `ARCHITECTURE.md` sectie 23 (scenario 1 v2 en de
  nabespreking v2). `AiTalkSettings`: Nurse Name, timeout van de nabespreking, AI-server start vanzelf in de editor,
  fps-limiet 72 in de editor. Gezien in de opname: de eerste keer Y kan de patient view even egaal blauw zijn terwijl
  Unity de shaders nog compileert. Niet op de Quest 3 getest (AI-server op de laptop, spelen via Quest Link).
- 2026-11-30: OpenSpec 2.2.0 opgezet op `jalil` (Jalil). `openspec/config.yaml` met de projectcontext en regels per
  artifact; zes specs van hoe Prototype1 op `jalil` werkte vóór de merge van Liam's v2: `hospital-ward` (één afdeling),
  `ai-conversation`, `patient-view`, `task-clipboard`, `shift-loop`, `doctor-debrief`. `openspec validate --all --strict`:
  6/6 geldig. Roadmap in `openspec/ROADMAP.md`, ook als taken in Notion. `instructie.md` verwijderd, zonder vervanging.
- 2026-11-30: Roadmap punt 1: Liam's `full-loop-infectedLegSchene-v2` (Scenario 1 v2: de man met het geïnfecteerde
  been, Patient POV plus, nabespreking bij de hoofddokter met momenten herbekijken) gemerged in `jalil`. De specs moeten
  nog bijgewerkt worden voor wat v2 toevoegt.
- 2026-12-04: Liam, roadmap 5 (`feature/liam/bed-acties`, worktree `Project_openspec`, lokaal): change
  `varied-patient-day` gebouwd. Elke playthrough loot de AI-server een dag voor Patiënt X: stemming (verdrietig, bang,
  boos), lichaam (in orde, veel pijn, slecht geslapen, misselijk) en een verborgen zorg (verjaardag, hond, vrouw met
  dementie, bang zijn been te verliezen) die pas vrijkomt na een open vraag en genoeg vertrouwen. Nachtnotities op het
  klembord, aanwijzingen in kamer 1A (dienblad, gordijnen, leeslamp), Try again loot een andere zorg
  (`ARCHITECTURE.md` sectie 24). Getest: Python-tests (ook live met Ollama), EditMode 16/16, Play mode
  `RunScenario1Patient` en `RunPatientDayLive` geslaagd, debrief- en dev-mode-tests geslaagd; in `RunPrototype1` falen
  telkens twee microfoonchecks die per run verschillen (echte laptopmicrofoon vangt geluid op), de rest slaagt. Niet op de
  Quest 3 getest. Teksten van stemmingen en zorgen nog na te lezen door de inhoudsexpert.
- 2026-12-04: Liam, roadmap 5 verder: changes `bedside-actions` (water geven en rechtop helpen zitten, enkel na een
  aanbod dat de patiënt aanvaardt, reactie met zijn stem, event in het log zonder score; `ARCHITECTURE.md` sectie 25) en
  `patient-1a-look` (Patiënt X ligt recht met het hoofd op het kussen, verband gemeten rond het been met een bloedvlek;
  sectie 26) gebouwd. De U-afdeling en Prototype1 zijn opnieuw gebouwd. Niet op de Quest 3 getest (grijpen van de beker
  enkel in de headset te testen).
- 2026-12-07: Liam, nieuwe pc: Ollama 0.40.21 (`qwen3.5:4b`), Python 3.13 en `Tools/AiServer/.venv` geïnstalleerd; Whisper
  draait hier op de CPU (CUDA-bestanden ontbreken). Playtest-feedback op roadmap 5: te vaak verdrietig, te vaak de
  verjaardag, en het gesprek voelt gestaged. De verjaardag is nu enkel nog een zorg (`varied-patient-day` taken 4) en
  nieuwe change `less-scripted-patient` (roadmap 7): herhaling werkt minder, te vroeg landt niet, wat variatie per sessie,
  minder recept op het klembord, en een persoon van de dag (vijf beroepen). Getest: `test_engine_rules.py`,
  `test_v2_fixes.py` en live `test_conversation_length.py` (Ollama) geslaagd. Geen Unity-code veranderd, niet in Unity
  of op de Quest 3 getest. Teksten door Claude geschreven, na te lezen door de inhoudsexpert.
- 2026-12-10: Liam, autonome run op `feature/liam/roadmap-run` (vanaf `origin/Liam`, worktree `Project_openspec`, lokaal,
  niet gepusht): roadmap 6 (`patient-reacts-more`), onderbrekingen en eigen vraag (`patient-interrupts`), tablet en
  videogesprek (`video-call-tablet`), minder foute labels, nabespreking per dag en in het Engels, beste poging telt
  (Jalils `AiShift`), gescripte playthroughs en sessieverslag, AI-server stopt mee (`ARCHITECTURE.md` 30-33). Getest:
  Python-tests, 20 live playthroughs met `qwen3.5:9b`, EditMode 44/44, Play mode smoke tests (ook live met de server);
  `RunPrototype1` faalt op de naamcheck van het klembord (zie het rapport). Niet op de Quest 3 getest. Alle teksten door
  Claude geschreven, na te lezen door de inhoudsexpert. Verslag en speltest-checklist: `docs/rapport_2026-12-10.pdf`.
- 2026-12-10 (Jalil): de LOD-verpleegkundige in zes looks (vrouw en man; jong, volwassen, ouder), commit 2698c75 op
  `jalil`, niet gepusht (`ARCHITECTURE.md` sectie 39). `Tools/Blender/nurse_lod_variants.py` maakt uit de download
  (`nurse-surgical-rigged/`) per look een FBX met LOD0 17.668, LOD1 7.239 en LOD2 2.730 driehoeken, met texturen op de
  grootte van de download. `NurseLodVariantsSetup` maakt URP Lit-materialen in de specular-workflow (met de specular- en
  glossmaps van de download) en prefabs met een `LODGroup`: wissels op ongeveer 3 m, 8 m en 80 m op de Quest (LOD bias 1;
  in de editor op dubbele afstand). In de catalogus staan acht variaties `LOD_Nurse_*` (huid, haar, lengte: vrouwen
  0,96 tot 1,00, mannen 1,04 tot 1,07). `Prototype1_LOD.unity` is een kopie van Prototype1 (builder
  `Prototype1LodSceneBuilder`, menu 13) waarin de vijf verpleegkundigen in de lobby de LOD-looks dragen; Prototype1 is
  ongewijzigd. Gecontroleerd: de planten van Joy hebben dezelfde vorm als de download, maar hun textuur is 1K in plaats
  van 2K, zonder normal-, AO- of roughnessmap; het gedownloade ziekenhuis wordt niet gebruikt. Getest: compile-check,
  setup, builder en previews in batchmode. Geen smoke tests, niet op de Quest 3 getest. Ongeveer 26 MB extra in Git
  zonder LFS.
- 2026-12-12/13 (Jalil): roadmap 30 (`conversation-quick-fixes`, commit `e8b84fd`) en 31 (`patient-needs-debrief`,
  commit `f6e22b7`) samen gebouwd, rechtstreeks op `jalil`, niet gepusht (`ARCHITECTURE.md` secties 42 en 43).
  - 30: een echo van zijn eigen zin telt niet als beurt, nooit "X" tegen de verpleegkundige, de reactie op vals ontslag
    past bij de dag, eigen reactiezinnen op een belediging of ander onderwerp, de animatie volgt uit de emotie, een sterker
    label vervangt een zwakker, geen tweede classifier-aanroep voor de quote.
  - 31: de patiënt heeft per dag behoeften (gehoord worden, weten waarom, iets kleins doen, de klacht van zijn lichaam,
    de verborgen zorg) en laat hints vallen; de server houdt bij of de student erop ingaat. De rubric scoort per niveau
    met voorwaarden als data (basis voor roadmap 4). De dokter geeft hoogstens drie punten (kritiek, werkpunt, compliment)
    met de beurt, zijn zin, een betere zin, live in zijn stem; de herinnering speelt de beurt van het werkpunt.
  - Getest: Python-tests geslaagd, labeltest 37/40 (was 36/40), live playthroughs 17/20 (de drie die falen, faalden ook
    vóór de changes), goede gesprekken 9 tot 14 op 18 en niets zeggen 0, de andere vier scenario's scoren zoals voordien,
    nabespreking met stem 0,2 tot 0,5 s, compile-check en EditMode 32/32.
  - Nog niet getest: `RunPrototype1` en de nabespreking in Unity met de live server (doet Jalil), de Quest 3. Liam's check
    in `test_engine_rules.py` aangepast (rechtop helpen zitten telt nu als kleine stap). Alle nieuwe teksten door Claude
    geschreven, na te lezen door de inhoudsexpert of een docent verpleegkunde. Liam nog op de hoogte brengen.

## Beslissingen

| Datum | Beslissing | Waarom |
| --- | --- | --- |
| 2026-10-12 | Unity 6000.3.9f1 + URP | Zelfde versie voor beide developers, URP geschikt voor Quest |
| 2026-10-12 | Git workflow volgens `instructie.md` (feature, persoonlijke branch, main) | Veilig werken met een agent, `main` blijft stabiel |
| 2026-10-12 | Notion voor planning, GitHub voor code | Gekoppeld via het veld "GitHub Issue" |
| 2026-10-18 | XR Interaction Toolkit + OpenXR, geen Meta XR SDK | Gevraagd in `GAME_BRIEF.md`; open standaard, geen vendor lock-in |
| 2026-10-18 | Trigger = select, grip = activate, geen gaze-select | Dialoogopties kiezen met laser + trigger, zonder tijdsdruk (`GAME_BRIEF.md`) |
| 2026-10-18 | Projectsetup gescript via menu `ProCommVR > Setup` | Reproduceerbaar voor beide developers, ook in batchmode |
| 2026-10-18 | Unity 6000.3.9f1 bevestigd, geen upgrade naar 6000.6.6f1 | Bestaand leeg project staat al in 6000.3.9f1, voorkomt onnodige project-upgrade |
| 2026-10-19 | Directe feedback vervangen door NPC-houding + reactiezin, volledige uitleg enkel op eindscherm | Realistischer, studenten leren non-verbale signalen lezen ipv meteen een score te zien |
| 2026-10-19 | Patient X zit rechtop op de bedrand ipv plat liggend | Past bij "sitting slumped" uit het scenario, makkelijker te animeren |
| 2026-10-19 | Eigen URP-materialen ipv de materialen uit de asset-kit | Kit gebruikte Standard-shaders, niet compatibel met URP op Quest |
| 2026-10-20 | `MoodController` houdt enkel de mood-data bij; lezers (`MoodAtmosphere`, `MoodRoomLight`, `RoomSign`) tonen ze | Eén mood-gegeven per patiënt/kamer, uitbreidbaar zonder dat de data iets van licht, UI of bordjes weet |
| 2026-10-20 | Shift-loop in een placeholder-ziekenhuis (`ShiftHospital`, Kenney) tot Liam's hospital op GitHub staat | `origin/Liam` bevatte enkel de personages, geen hospital-scene; de shift-scripts hangen niet aan deze layout |
| 2026-10-20 | `ShiftHospital` eerst in de Build Settings | Een headset-build start met de shift (briefing, 5 taken, eindscherm) |
| 2026-10-20 | Patiënt in de shift zit op een stoel naast het bed, niet op de bedrand (wijkt af van 2026-10-19) | De zitanimatie verwacht ongeveer 0,45 m zithoogte; de matras ligt op 0,66 m met bedhekken tot 0,83 m |
| 2026-10-20 | Interne `PatientId` per `ShiftTask`, op het scherm blijft het "Patient X" | Mood, voortgang en latere content per patiënt gescheiden houden zonder namen te tonen |
| 2026-10-20 | Geluid per mood via een aparte `MoodAudio`, die de mood enkel leest | `MoodController` blijft pure data; een nieuw geluid is enkel een clip in het mood-profiel, zonder code |
| 2026-10-26 | Scenario 3 tot 5 op gestapelde branches vanaf `b594ba1`, elk met een eigen PR naar `jalil` | `jalil` bevat Scenario 2 niet; zo kan een probleem in een later scenario een eerder niet breken (keuze van Jalil) |
| 2026-10-26 | Taakindeling: 1A (S1), gang 3 (S2), verpleegpost 2 + bureau 2C (S3), 1B (S4), 1C (S5); 2A terug naar Liam | Scenario 3 heeft een verpleegpost en een werkplek van de arts nodig; elk scenario op een eigen plek |
| 2026-10-26 | Mood na een keuze als optioneel veld van de optie (`Changes Mood`, `Mood After`), geen nieuw systeem | De bron laat de sfeer veranderen na de keuze (S3 opgelost, S4 paars naar blauw, S5 alarm); bordje, licht en geluid volgen vanzelf |
| 2026-10-26 | Drukke arts zonder navigatie-AI: een vaste ronde en een bureau (`BusyNpc`) | Volstaat voor de bron ("de arts vinden op een bereikbaar moment"), voorspelbaar en testbaar |
| 2026-10-26 | Een antwoord kan een taak laten mislukken (`Fails Task`, `FailedAnswer`), naast de bestaande countdown | Task 5 van de bron eindigt bij een fout in rode lichten en "opnieuw op een andere dag", net als een verlopen countdown |
| 2026-10-26 | In Scenario 5 telt het dichttrekken van het privacygordijn 1 punt (plek-keuze) | De bron maakt het gordijn deel van de goede aanpak (Image 4); bij Scenario 2 telt de plek nog niet mee |
| 2026-10-26 | Nieuwe mood `Distressed` (paars) en `Room Light Intensity` per mood-profiel | De bron gebruikt paars voor "distressed/challenging" en een gedimde kamer; past in het bestaande mood-systeem |
| 2026-11-10 | Vrij gesprek via een lokale AI-server (`Tools/AiServer`), niet in de cloud | Gratis, geen patiëntgesprekken naar externe diensten, werkt zonder internet |
| 2026-11-10 | Ollama met `qwen3.5:4b`, faster-whisper `small.en` (GPU) en Piper | Snel genoeg op de laptop (ongeveer 3 s per beurt), alles lokaal |
| 2026-11-10 | Ollama via `127.0.0.1`, niet `localhost` | Op Windows kost `localhost` (IPv6 eerst) 2 s per nieuwe verbinding |
| 2026-11-10 | Alle scenario-inhoud in JSON (`Tools/AiServer/scenarios/`), geen scenario-code in C# | Niet-IT teamleden kunnen scenario's aanpassen; één `AiNpc` voor alle personages |
| 2026-11-10 | Nabespreking: scores in Python uit de labels, vaste feedbackteksten, samenvatting uit sjabloon (`summary_mode: template`) | Het 4B-model beoordeelde onbetrouwbaar en traag (25-75 s); nu juist en direct |
| 2026-11-11 | Kritieke labels tellen alleen met een sleutelwoord (`critical_requires_any`) | Een fout label mag een scenario niet onterecht beëindigen |
| 2026-11-11 | Acteur-checks in Python: geen herhaalde zinnen, tijden en namen alleen uit de feiten of van de student | Het 4B-model herhaalde zinnen en verzon tijden en namen |
| 2026-11-22 | Prototype1 in Liam's U-afdeling (kamer 1A) met het AI-gesprek, na het gesprek naar de dokter (ballon + Liam's nabespreking) | Feedback van Jalils playtest: NPC's via AI, scene in Liam's hospital, nabespreking bij de dokter |
| 2026-11-22 | Het vertrouwen van de AI-server is de reputatie, getoond als trust-meter in de HUD; de patient view blijft manueel (Y) | Eén bron voor vertrouwen, meter en AI spreken elkaar niet tegen; Jalil koos zelf voor Y |
| 2026-11-22 | In de patient view is de speler een witte figuur met een trust-aura (vanaf 80 licht met vleugels, 60 tot 80 goud, 40 tot 60 niets, 20 tot 40 zwarte vloeistof, onder 20 zwarte golven), enkel in Prototype1 | De student ziet door de ogen van de patiënt meteen hoe die over hem denkt (idee van Jalil) |
| 2026-11-22 | Grenzen van het vertrouwen op 40 en 60, voor de meter en de aura | De aura leest de grenzen van `PatientReputation`, zodat meter en aura altijd overeenkomen |
| 2026-11-23 | Vertrouwen en stemming tellen mee in de score (rubric-items 8 en 9, max 18), grenzen in de scenario-JSON | Playtest: wat de meters toonden, telde niet mee in de beoordeling |
| 2026-11-23 | "Wat voelde hij?" = de emotie die hij het meest voelde over het hele gesprek; `Surprised` is geen `Fear` meer | Playtest: na een fout op het einde was hij plots "bang" en werd het foute antwoord goedgekeurd |
| 2026-11-23 | Naam van de student in `AiTalkSettings` (Nurse Name); de patiënt noemt de student nooit "X" | Playtest: Whisper schreef de naam in kleine letters en de patiënt zei "X" |
| 2026-11-30 | Scenario 1 v2 en de nabespreking v2 op branch `debrief_v2`, met `README.md` | Gevraagd door Liam: zijn laatste versie op GitHub, met documentatie |
| 2026-11-30 | `instructie.md` verwijderd, zonder vervanging (vervangt 2026-10-12) | Jalil vond het geen goede werkwijze |
| 2026-11-30 | OpenSpec 2.2.0 voor specs en changes, skills per project in de repo | Eén plek die zegt hoe de ervaring werkt, voor beide developers en elke agent |
| 2026-12-10 | Taalmodel terug naar `qwen3.5:4b` (was `qwen3.5:9b`) | 9b paste niet in 8 GB VRAM naast Unity en antwoordde traag; 4b is ongeveer 3x sneller, iets minder betrouwbaar bij labels (Liam koos snelheid) |
| 2026-12-10 | Personages met drie LOD's op basis van de download: 17.668 driehoeken tot ongeveer 3 m, 7.239 tot 8 m, 2.730 daarna | Veel NPC's in een scene, van dichtbij de kwaliteit van het origineel (keuze van Jalil) |
| 2026-12-10 | LOD-verpleegkundigen in URP Lit specular-workflow met de specular- en glossmaps van de download (specular hoogstens 0,3) | De glans van het licht maakt het origineel beter; de eerdere vergelijking rendeerde het origineel zonder spiegeling |
| 2026-12-10 | Geslacht en leeftijd in het model (Blender); huid, haar en lengte als variatiedata in Unity | Een man en ouderdom vragen een andere vorm en huid; kleur en lengte kunnen zonder nieuw model |
| 2026-12-10 | De LOD-verpleegkundigen eerst in een kopie (`Prototype1_LOD`), Prototype1 blijft ongewijzigd | Stijlverschil met Liam's low-poly dokters en de framerate op de Quest nog niet beoordeeld |
| 2026-12-12 | Roadmap 30 en 31 samen door Jalil (met Claude), rechtstreeks op `jalil`, geen feature branch | Beslissing van Jalil: 31 bouwt op 30, zo staan ze samen klaar voor de playtest; raakt Liam's code, Liam wordt op de hoogte gebracht |
| 2026-12-12 | De patiënt krijgt geen cijfers voor spanning en vertrouwen meer, maar zijn open behoeften van de dag, voorbeeldzinnen per stemming en hoogstens één duwtje per beurt | Hij sprak te algemeen; een gesprek dat zijn zorg (de hond), de pijn en de juiste emotie miste, scoorde 18/18 |
| 2026-12-12 | Rubric per niveau met voorwaarden als data; items met `scoring` houden de oude berekening | De echte rubric (roadmap 4) wordt dan enkel JSON; de andere vier scenario's scoren ongewijzigd |
| 2026-12-12 | Nabespreking: hoogstens drie punten (kritiek, werkpunt, compliment) die de beurt en zijn zin noemen, met een betere zin, live in de stem van de dokter | De feedback was te algemeen; feed back en feed forward (Hattie en Timperley) op het echte moment |
| 2026-12-12 | De animatie volgt uit de emotie, het taalmodel kiest ze niet meer | Het model koos in 94 van 102 beurten een animatie die gecorrigeerd moest worden |


## Open vragen

- Scenario's: `GAME_BRIEF.md` kiest voor de MVP "de ontslagen patiënt" en "de boze dochter".
  Nog te bevestigen door het hele team (inhoudsexpert, content).
- Branchnamen gelijk trekken: op GitHub staan nu `jalil` (klein) en `Liam` (hoofdletter).
- Git LFS instellen, en voor welke bestandstypes? (De XRI-sample, ongeveer 10 MB, staat nu zonder LFS in Git.)
- Locomotion uit de Starter Assets (thumbstick, snap turn, teleport) houden, of enkel fysiek rondlopen?
- Hoe "praat" de student: keuzemenu, spraak naar tekst, of een combinatie? Beide bestaan nu (Jalils knoppen,
  Liams vrij gesprek); Liam en Jalil spreken af hoe de shift per scenario kiest.
- Wie leest de AI-scenario's en feedbackteksten na (inhoudsexpert of docent verpleegkunde)?
- Wie is de vijfde persoon en welke opleiding?
- Hoe meten we "resilience" en communicatie in de ervaring (feedback, score, debrief)?
- Echte mood-geluiden: de huidige `Mood_*_Placeholder.wav` zijn gegenereerde tonen, geen muziek.
  Wie maakt of kiest ze (en met welke licentie)?
- CREDITS.md voor de personages van Liam: bron en licentie nog na te vragen bij Liam.
- De vier placeholder-WAV's (ongeveer 1 MB) staan zonder LFS in Git; meenemen in de LFS-beslissing.
- Shift-loop en zithouding nog testen op de Quest 3 (72 fps, geluid op de headset).
- Oude remote branch `feature/jalil/shift-gameloop` mag door een mens verwijderd worden.
- Liam: in `liam_test_scene.unity` staan Patient_1A, 2A en 3A op (0, 0, 0); zijn builder bewaart de poses niet
  (AnimationMode zet ze terug). De shift verbergt ze voorlopig.
