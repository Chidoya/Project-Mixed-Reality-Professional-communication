# Status

Logboek van het project, per datum (verplaatst uit CLAUDE.md op 2026-12-10).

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
- 2026-12-13: Liam, `feature/liam/roadmap-run` (worktree `Project_openspec`, lokaal): `origin/jalil` (roadmap 30 en 31)
  gemerged, SBAR op één pagina gecommit, daarna fixes na de playtest (`ARCHITECTURE.md` sectie 44): hij raakt niet meer
  vast in B1, de zorg komt vrij als de student ernaar vraagt, `en-us`-uitspraak, "A good talk" op het klembord, neutraal
  deurkaartje en infobord, briefinghint enkel boven de controller. Getest: Python-tests, live met Ollama, compile-check,
  EditMode 64/67 (3 U-afdelingstests vallen zonder GPU uit), `RunShiftBriefing` geslaagd, `RunPrototype1` 116 ok en 1
  bekende fout (minstens 10 beurten). Niet op de Quest 3 getest.
- 2026-12-13: Liam, `feature/liam/roadmap-run` (lokaal), tweede playtest-ronde: de Case-pagina is de Goal-pagina na de SBAR;
  aan het bed drinkt hij echt (hand-IK naar zijn mond), zet hij zijn bril op en herkent de server "help you upright" en een ja op
  zijn eigen vraag; een mooier glas en een karaf; de debrief noemt geen namen die nooit vielen, haalt geen zin aan die hij niet
  verstond, en prijst een goed moment zonder "You could have said"; na het gesprek wandel je zelf naar de dokter en
  begint de debrief als je de deur van de briefingruimte opent. Niet op de Quest 3 getest.
- 2026-12-14: Liam, `feature/liam/roadmap-run` (lokaal), na de Quest-playtest: hij vraagt zelf wat er met zijn been is,
  "sad" klinkt niet meer als "sed" (Amerikaanse klanken die de stem niet kent worden Britse), de tutorial leert eerst X en dan
  de pagina's, een nieuwe stap om iets aan te geven (glas naar de collega), en de tekst op het overdrachtsblad past op het blad.
  Getest: Python-tests, live met Ollama, `RunShiftBriefing` geslaagd, `RunPrototype1` (gekende check van 10 beurten),
  EditMode 64/67. Niet op de Quest 3 getest.
- 2026-12-14: Liam, `Project_feedback` (`feature/liam/playtest-feedback`, lokaal), roadmap 34 en 36
  (`electric-beds-actions-in-order`): elektrische bedden in alle kamers, in 1A rechtop helpen met de afstandsbediening
  na zijn ja (zonder ja kost het vertrouwen), water pas als hij rechtop zit, hij vraagt geen gedane actie opnieuw.
  Getest: Python-tests en playthroughs 20/20, EditMode 87/87, smoke tests bedside, patient presence, scenario 1 en
  bedside live. Niet op de Quest 3 getest.
- 2026-12-14: Liam, `Project_feedback` (`feature/liam/playtest-feedback`, lokaal), roadmap 45 en 46
  (`patient-view-reminder-goal-first`): de Y-knop licht op aan de linkercontroller als de student de patient view na 3
  beurten (of na een daling van zijn vertrouwen) nog niet gebruikte, hoogstens 2 keer per gesprek; het klembord opent
  op de Goal-pagina. Getest: EditMode 98/98, smoke test `RunPatientViewReminder`. Niet op de Quest 3 getest.
- 2026-12-15: Jalil (met Claude), op `jalil`: Liam's `gameplay/feedback` ingevoegd (fast-forward). De GPS-minikaart is
  vervangen door een rond blauw verkeersbord met een witte pijl (Blender-model `Tools/Blender/gps_sign.py`, `GpsSign`): de
  pijl wijst naar het volgende punt van de route. `RunWardNavigation` slaagt behalve de bekende GC-check; screenshots in
  `docs/Screenshots/gps_sign/`. Niet op de Quest 3 getest.
- 2026-12-16: Jalil (met Claude), op `jalil`: Liam's nieuwste `gameplay/feedback` (14 commits, o.a. de elektrische
  bedden) ingevoegd met een merge-commit; `Prototype1.unity` van Liam overgenomen en daarna opnieuw gebouwd.
- 2026-12-16: Jalil (met Claude), op `jalil`: de LOD-verpleegkundigen en LOD-dokters staan nu in Prototype1 zelf
  (`Prototype1_LOD` verwijderd). Nieuwe LOD-patiënt Mr. X (51) uit de oudere LOD-verpleegkundige
  (`Tools/Blender/patient_lod.py`, `PatientLodSetup`, `PatientX_LOD.prefab`): kort grijsbruin haar, stoppels, pyjama,
  opgerolde broekspijp met een verbonden knie, Liam's 14 gezichtsvormen; Prototype1 gebruikt hem voor Patient_1A. Deuren
  gaan open door met de laser op de deur te klikken, met een bordje (plaatje van de trigger + "Pull the trigger to open")
  op beide kanten; de knoppen op de muur zijn weg. Tests: zie ARCHITECTURE 46. Niet op de Quest 3 getest.
- 2026-12-16 (Jalil, met Claude): het hospital opnieuw ingericht met de hospital-download (`hospital/`, niet in Git):
  `Tools/Blender/hospital_kit.py` haalt het bed, het gaspaneel, het nachtkastje, de infuuspaal, de bureaustoel, de monitor,
  het toetsenbord en de wachtbank er op volle detail uit; `HospitalKitSetup` maakt er prefabs van. Het bed is elektrisch
  gemaakt (rugleuning los en plat, 2,15 m, kussen) en krijgt via `ElectricBedBuilder.BuildKit` Liam's afstandsbediening,
  snoer en `ElectricBed`. Liam's U-afdeling gebruikt ze in alle kamers, de verpleegpost en de hal. Zie ARCHITECTURE 47.
  Niet op de Quest 3 getest (volle detail: framerate te controleren).
- 2026-12-17 (Project_feedback, Liam met Claude): playtest-fixes. De server liep vast als iemand tekst selecteerde in zijn
  consolevenster (nu uit). Water geven en rechtop helpen verhogen zijn vertrouwen. Roadmap 50 (`phone-on-nightstand`):
  zijn gsm ligt altijd op het nachtkastje en is aan te geven na zijn ja of als hij rinkelt, de tablet is weg. Roadmap
  47 tot 51 toegevoegd. Lokaal, niet gepusht; niet op de Quest 3 getest. Zie ARCHITECTURE 45j.
