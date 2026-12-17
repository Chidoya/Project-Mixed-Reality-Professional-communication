# Architectuur: Professional Communication VR

Dit document beschrijft hoe het Unity-project technisch in elkaar zit. Bij elke stap die iets
opzet of verandert (scenario-data, scoring, mood-systeem, ...) komt hier een korte sectie bij:
wat er is, hoe het werkt en hoe je het uitbreidt. Zie ook `GAME_BRIEF.md` voor het concept.

## 1. Platform en versies

| Onderdeel | Keuze |
| --- | --- |
| Unity | 6000.3.9f1 (Unity 6.3), URP |
| Doeltoestel | Meta Quest 3, standalone |
| Build | Android, ARM64, IL2CPP, min. API 32, Vulkan, Linear color space |
| XR runtime | OpenXR via XR Plug-in Management (Android voor de headset, Windows voor Play mode via Quest Link) |

## 2. Packages

Toegevoegd bovenop het lege URP-template (`Packages/manifest.json`):

| Package | Versie | Waarvoor |
| --- | --- | --- |
| `com.unity.xr.interaction.toolkit` | 3.6.1 | Rig, interactors (laserpointer), world-space UI-interactie |
| `com.unity.xr.openxr` | 1.18.0 | OpenXR runtime, Meta Quest feature, controllerprofielen |
| `com.unity.xr.management` | 4.7.0 | XR Plug-in Management (kiest OpenXR als loader) |

Dependencies zoals `com.unity.xr.core-utils` en `com.unity.inputsystem` komen automatisch mee
(zie `Packages/packages-lock.json`). Nieuwe packages enkel na akkoord van het team.

## 3. XR-configuratie

- **Loader:** OpenXR voor Android en voor Windows (Standalone), telkens met
  "Initialize XR on Startup" aan (`Assets/XR/`).
- **OpenXR features (Android):** Meta Quest Support, Oculus Touch Controller Profile,
  Meta Quest Touch Plus Controller Profile (de controllers van de Quest 3).
- **OpenXR features (Windows):** enkel Oculus Touch Controller Profile en Meta Quest Touch Plus
  Controller Profile. Meta Quest Support bestaat alleen voor Android (de standalone headset).
  Windows dient enkel om in de editor op Play te drukken met de headset via Quest Link; we
  bouwen geen Windows-versie.
- Alle instellingen zijn opnieuw toe te passen via het menu
  **ProCommVR > Setup > Configure Project for Quest 3** (`XRProjectSetup.cs`).
- Het actieve build platform wordt lokaal bewaard (in `Library/`), niet in Git. Na een verse
  clone: **File > Build Profiles > Android > Switch Platform**.

## 4. VR-rig en input

- Basis is de **XR Origin (XR Rig)** uit de XRI-sample *Starter Assets*, ongewijzigd
  geïmporteerd in `Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/`.
- Wij gebruiken een **prefab variant**: `Assets/_Project/Prefabs/XR Origin (ProCommVR).prefab`.
  Pas de rig altijd daar aan, nooit in de sample zelf.
- **Interactie:** laserpointer (Near-Far Interactor) op beide controllers.
  - **Trigger = Select** (kiezen, bijvoorbeeld een dialoogoptie) en **UI Press**.
  - **Grip = Activate.** In de XRI-standaard is dit omgekeerd. Daarom gebruikt de rig een
    eigen kopie van de input actions: `Assets/_Project/Settings/Input/ProCommVR XRI Input Actions.inputactions`.
- **Gaze-select staat uit:** de Gaze Interactor is uitgeschakeld (hij staat in de sample ook
  standaard uit) en gaze assistance wordt niet gebruikt.
- Locomotion uit de Starter Assets (thumbstick bewegen, snap turn, teleport) blijft voorlopig aan.
  De speler kan ook gewoon fysiek rondlopen.

## 5. Mappenstructuur

```
Assets/
  _Project/                 alles van ons
    Audio/Placeholder/      placeholder-geluiden per mood en per emotie (patient view) en het tikken van de countdown (gegenereerde tonen), zie sectie 10, 12 en 18
    Dialogue/Scenarios/     scenario-data (Scenario assets), zie sectie 8
    Dialogue/Shifts/        shift-plannen (ShiftPlan assets), zie sectie 12
    Editor/                 editor-scripts (setup, tools), niet in de build
    Editor/Testing/         Play mode-tests (batchmode), zie sectie 13
    Materials/              materialen
    Materials/PatientRoom/  URP-materialen voor de patiëntenkamer (scenario 1), zie sectie 11
    Materials/Emotions/     deeltjesmaterialen van de kamer-effecten (vuur, regen, druppels, stof) en hun textuur SoftDot.png, zie sectie 18
    Materials/UI/           HUD-materialen die altijd bovenop tekenen (HudOverlay, HudOverlay_Text), zie sectie 17
    Materials/Characters/   kopieën van kledingmaterialen van Liam's personages in andere kleuren (bezoekers: de dochter van scenario 2, de zoon van scenario 3, de vrouw van scenario 4)
    Prefabs/                prefabs, o.a. de XR rig variant
    Prefabs/UI/             UI-prefabs, o.a. DialogueBubble
    Shaders/                eigen shaders: ProCommVR/UI Overlay (UI altijd bovenop, voor de emotie-HUD, sectie 17) en ProCommVR/Particle (deeltjes van de kamer-effecten, sectie 18)
    Prefabs/Player/         de avatar van de speler (prefab variant van Liam's Nurse_Female_Scrubs), zie sectie 15
    Scenes/                 scenes
    Scripts/                runtime-code, namespace ProCommVR
    Scripts/Scenarios/      scenario-systeem, namespace ProCommVR.Scenarios
    Scripts/Atmosphere/     mood-systeem, namespace ProCommVR.Atmosphere
    Scripts/Emotions/       emoties van de patiënt (patient view), namespace ProCommVR.Emotions, zie sectie 14
    Scripts/Player/         de speler: avatar (patient view), namespace ProCommVR.Player, zie sectie 15
    Scripts/Pov/            POV-switch naar de patiënt, namespace ProCommVR.Pov, zie sectie 16
    Scripts/Shift/          gameloop van een shift, namespace ProCommVR.Shift
    Scripts/Testing/        testbediening die enkel in testscenes zit (PatientViewTestControls), namespace ProCommVR.Testing, zie sectie 19
    Scripts/Navigation/     verplaatsen: lift en objecten langs een pad (brancard, NPC), namespace ProCommVR.Navigation
    Settings/Input/         input actions
    Settings/Moods/         mood-profielen (kleur, licht, ambient, muziek per mood), zie sectie 10
    Settings/Pov/           PovSwitchSettings (limieten van de POV-switch), zie sectie 16
    Settings/Emotions/      EmotionWorld_<emotie> (hoe de kamer reageert per emotie) en EmotionWorldVolume (URP-volume), zie sectie 18
  Samples/                  geïmporteerde package-samples, niet aanpassen
  TextMesh Pro/             TMP Essential Resources (fonts, shaders), niet aanpassen
  XR/                       XR Plug-in Management en OpenXR settings (door Unity beheerd)
  XRI/                      XR Interaction Toolkit settings (door Unity beheerd)
  Settings/                 URP-assets van het template
```

Volgens `CLAUDE.md` komt er later nog `Art/` bij onder `_Project/`.
Lege mappen zetten we niet in Git: maak ze aan zodra er iets in komt.
Third-party assets blijven buiten `_Project/`. De personages van Liam staan in `Assets/Character/`
(14 low-poly personages, Mixamo-animaties, zijn eigen setup-script `ProCommVR > Characters > Setup`).
Liam's ziekenhuis staat in `Assets/Hospital/` (zijn builder `ProCommVR > Hospital > Build`, de kamer-prefab, zijn
`PatientCase`-data) en `Assets/Scenes/liam_test_scene.unity`. Dat is Liam's werk: wij passen het niet aan, de shift-scene
gebruikt het enkel als sjabloon (sectie 12).

## 6. Testscene

`Assets/_Project/Scenes/XRTest.unity` (vierde scene in de Build Settings, na `ShiftHospital`, `Scenario01_PatientRoom` en `ScenarioTest`;
daarna komen nog `SampleScene` en `PatientViewTest`)
dient enkel om de rig te testen, het is geen content:

- vloer (20 x 20 m) met een basic URP Simple Lit materiaal
- één directional light zonder schaduwen (mobiele performance)
- de XR rig variant, een EventSystem met XR UI Input Module
- **Ray Test Target:** een kubus die van kleur wisselt als je hem met de laser aanwijst en de
  trigger indrukt (`RayTestTarget.cs`, namespace `ProCommVR.XRTest`)
- **Test Canvas:** een world-space knop die dezelfde kubus van kleur doet wisselen (test voor UI-interactie)

**Testen via Quest Link (Play mode, sneller):**

1. Installeer op de pc de **Meta Horizon Link**-app (vroeger "Oculus"-app) en log in.
2. In die app: **Settings > General > OpenXR Runtime > Set Meta Horizon Link as active**.
3. Verbind de Quest 3 met een USB-C-kabel (of Air Link) en start **Quest Link** in de headset.
4. Druk in de Unity Editor op **Play**. Het build platform mag op Android blijven staan: de
   editor draait zelf op Windows en gebruikt dus de Windows-instellingen van OpenXR.

Link draait op de pc, dus performance (72 fps) en uitzicht moet je altijd nog op de headset zelf
controleren met een Android-build.

**Testen op de Quest 3 (build):** zet het platform op Android, sluit de headset aan (developer mode),
zet XRTest bovenaan in de Build Settings (of vink de andere scenes uit) en kies **Build and Run**. Werkt het: beide controllers tonen een laser,
trigger op de kubus en op de knop wisselt de kleur, grip doet niets op de kubus.

## 7. Opnieuw opbouwen

De setup is volledig gescript (`Assets/_Project/Editor/`), dus reproduceerbaar:

1. **ProCommVR > Setup > Configure Project for Quest 3**
2. **ProCommVR > Setup > 1. Import XRI Starter Assets**
3. **ProCommVR > Setup > 2. Build XR Test Scene** (overschrijft de testscene en de rig variant)
4. **ProCommVR > Setup > 3. Import TMP Essentials**
5. **ProCommVR > Setup > 4. Build Dialogue Bubble Prefab**
6. **ProCommVR > Setup > 5. Build Results Screen Prefab**
7. **ProCommVR > Setup > 6. Build Scenario Test Scene** (overschrijft de scene, de placeholder-scenario's
   blijven behouden als ze al bestaan)
8. **ProCommVR > Setup > 7. Build Scenario 01 Patient Room** (overschrijft `Scenario01_PatientRoom`, zie sectie 11)
9. **ProCommVR > Setup > 8. Build Shift Hospital** (overschrijft `ShiftHospital`, zie sectie 12; het shift-plan blijft
   behouden als het al bestaat). Vereist Liam's ziekenhuis-scene: heeft Liam die opnieuw gebouwd (**ProCommVR > Hospital >
   Build**), draai deze stap dan ook opnieuw.
10. **ProCommVR > Setup > 11. Build Patient View Test Scene** (overschrijft `PatientViewTest`, zie sectie 19; zet de
    scene achteraan in de Build Settings, niet bovenaan)
11. **ProCommVR > Setup > 12. Build Prototype 1 (AI patient, U-ward)** (overschrijft `Prototype1`, zie sectie 20; vereist
    Liam's `liam_u_afdeling.unity`; de scene komt achteraan in de Build Settings)

In batchmode: `-executeMethod ProCommVR.Editor.XRProjectSetup.ConfigureForQuest`, daarna
`ProCommVR.Editor.XRTestSceneBuilder.ImportStarterAssets` en
`ProCommVR.Editor.XRTestSceneBuilder.BuildTestScene` (elk in een aparte run). Voor het
scenario-systeem: `ProCommVR.Editor.ScenarioTestSceneBuilder.ImportTmpEssentialsAndExit`
(zonder `-quit`, want de package-import is asynchroon), daarna `BuildBubblePrefab`,
`BuildResultsScreenPrefab` en `BuildScenarioTestScene`. Voor de patiëntenkamer:
`ProCommVR.Editor.Scenario01SceneBuilder.BuildScene`, voor de testscene van de patient view
`ProCommVR.Editor.Scenario01SceneBuilder.BuildPatientViewTestScene`, voor Prototype1 `ProCommVR.Editor.Prototype1SceneBuilder.BuildScene`. Voor de shift: `ProCommVR.Editor.ShiftHospitalSceneBuilder.BuildScene`.
Elke builder zet zijn scene **eerst** in de Build Settings, behalve die van `PatientViewTest` (achteraan). Bouw je ze allemaal opnieuw, doe `ShiftHospital` dan als
laatste, zodat een headset-build met de shift start.

## 8. Scenario's

Scenario's zijn **data**, geen code: elk scenario is een asset (ScriptableObject) in
`Assets/_Project/Dialogue/Scenarios/`. Een nieuw scenario toevoegen vraagt geen nieuwe code.

### Datastructuur (`Assets/_Project/Scripts/Scenarios/`)

| Klasse | Wat |
| --- | --- |
| `Scenario` | Eén gesprek: `Id`, `Title`, `Mood`, `NpcName`, `NpcLine` (openingszin van de NPC) en precies 4 `Options`. Optioneel: een **locatiekeuze** (`Location Line` en `Locations`), een **tijdslimiet** (`Time Limit` in seconden, `Time Limit Label`, `Time Up Line`, `Time Up Feedback`), een **drukke NPC** (`Busy Line`, wat de NPC zegt zolang hij geen tijd heeft) en een **toeschouwer** (`Bystander Name`, `Bystander Line`: een tweede personage dat meeleeft of meeluistert), zie hieronder |
| `ConversationLocation` | Eén plek waar het gesprek kan doorgaan: `Id` (bijvoorbeeld `consultation-room`), `Name` (op het eindscherm), `Choice Text` (wat de speler zegt), `Score` (verborgen, nu overal 0) en optioneel `Feedback` |
| `DialogueOption` | Eén antwoord van de speler: `Text`, `Score` (verborgen), `Feedback` (uitleg, enkel op het eindscherm) en de NPC-reactie: `Npc Reaction` (korte zin), `Npc Pose` en optioneel `Npc Voice` (audioclip). Optioneel: `Changes Mood` + `Mood After` (de mood van de kamer na deze keuze, bijvoorbeeld `Happy` als het probleem opgelost is), `Fails Task` (dit antwoord laat de taak mislukken, sectie 12) en de reactie van de toeschouwer (`Bystander Reaction`, `Bystander Pose`) |
| `NpcPose` | Lichaamstaal van de NPC na een keuze: `Unchanged`, `Engaged`, `TurnsAway`, `Withdrawn` |
| `Mood` | Sfeer van het scenario (of humeur van een patiënt): `Neutral`, `Tense`, `Somber`, `Happy`, `Alarm` (een taak is mislukt), `Distressed` (zwaar, emotioneel: zacht paars en gedimd). Zie het mood-systeem (sectie 10) |

Een scenario heeft altijd precies 4 opties. Zijn het er meer of minder, dan geeft Unity een
waarschuwing en past het de lijst aan naar 4.

**Scores:** de schaal is nog een **voorstel**, af te stemmen met content en de inhoudsexpert:
beste optie `3`, matig `1`, laag `0`, kritische fout `-2`. Per scenario: 1 beste, 2 middelmatige
en 1 duidelijk foute optie (`GAME_BRIEF.md`). De score is nooit zichtbaar tijdens het spel.

### Weergave

- `ScenarioPresenter` (in de scene) toont een `Scenario`: de NPC-zin in een ballon boven de NPC
  en de 4 opties als ballonnen in een 2x2-raster voor de speler, in **willekeurige volgorde**.
- **Opties enkel dichtbij:** de NPC-zin is meteen zichtbaar, de 4 opties zijn enkel zichtbaar
  zolang het hoofd van de speler binnen **1,5 m** (horizontaal) van de NPC staat (`GAME_BRIEF.md`) **en** op dezelfde
  verdieping: het hoofd moet tussen 0,5 m onder en 2,5 m boven het pivot-punt van de NPC zitten (`Head Height Range`).
  Zonder die grens toonde een patiënt recht boven of onder de speler (kamer 2A boven 1A) ook zijn opties.
  Ze verschijnen tussen de speler en de NPC: 0,7 m voor het hoofd, 25 cm onder ooghoogte, naar
  de speler gericht. Stapt de speler weg (verder dan 1,5 m + 10 cm marge), dan verdwijnen ze weer;
  komt hij terug, dan verschijnen ze opnieuw voor hem, in dezelfde volgorde. De marge voorkomt
  geflikker als de speler net op de grens staat.
  Instelbaar op de presenter onder **Proximity**: `Npc` (leeg = opties meteen tonen),
  `Options Range`, `Options Hide Margin`, `Head Height Range`, `Player` (leeg = de main camera, dus de headset), `Place Options In Front Of
  Player` (uit = opties blijven op de `Options Anchor`), `Options Distance` en `Options Height Offset`.
  In `ScenarioTest` staat de NPC (capsule) 2,5 m van het startpunt: stap ongeveer 1 m naar voren
  (of gebruik de linker thumbstick) om de opties te zien.
- **Locatiekeuze (optioneel):** heeft het scenario `Locations`, dan toont de NPC-ballon eerst de `Location Line` en
  verschijnt er per plek een ballon (in de volgorde van de data, niet geschud), met dezelfde 1,5 m-regel. Na de keuze
  (event `LocationChosen`, `ChosenLocation`) zegt de NPC de `Npc Line` en volgen de 4 opties, weer binnen 1,5 m van
  de NPC. Een `ConversationLocationMover` op de NPC laat hem naar de gekozen plek lopen (een `PathMover` per plek,
  sectie 12); zolang hij loopt verschijnen er geen opties (`HoldChoices`). Een plek zonder pad houdt de NPC waar hij staat.
  Elke plek heeft een `Score` die bij de score van de optie wordt opgeteld. Die staat nu overal op 0: de bron zegt niet
  dat de plek meetelt, maar zo kan het later zonder code. `Interrupt(line)` beëindigt het gesprek zonder keuze
  (bijvoorbeeld als de tijd op is): de keuzes verdwijnen en de NPC-ballon toont de zin.
- De speler kiest met **laser + trigger**. De opties verdwijnen en de speler ziet **enkel de reactie
  van de NPC**: de ballon boven de NPC toont de `Npc Reaction` (cursief) en de `NpcReactor` zet de NPC
  in de `Npc Pose` en speelt de `Npc Voice` af (zie hieronder). Er verschijnt **geen** "goed/fout"-uitleg
  meer direct na de keuze: die staat enkel op het eindscherm (sectie 9). De presenter stuurt het
  event `OptionChosen(scenario, option)`, waar scoring en de NPC-reactie op inhaken.
- Op de plaats van de opties verschijnt een **verderknop** (ballon). Met een `ScenarioSequence` (sectie 9)
  heet die "Next scenario" of, bij het laatste scenario, "See results". Zonder sequence heet hij
  "Try again" (`Continue Label`) en speelt hij hetzelfde scenario opnieuw.
- `DialogueBubble` (`Assets/_Project/Prefabs/UI/DialogueBubble.prefab`) is één ballon: een
  world-space canvas van 60 x 22 cm met een TextMeshPro-tekst die automatisch kleiner wordt
  bij lange tekst. Wordt hergebruikt voor NPC-zin, opties en feedback.
- De positie van de ballonnen komt van twee lege objecten onder de presenter: `NPC Bubble Anchor`
  en `Options Anchor`. Verschuif die in de scene om de layout aan te passen.

### NPC-reactie (`NpcReactor`)

Staat in de scene naast de NPC en luistert naar de presenter. Na een keuze:

- **Houding:** de NPC beweegt in 0,8 s naar het doel-object van de gekozen `Npc Pose` (lijst **Poses**:
  per pose een leeg object in de scene met de positie en rotatie van die houding). Een pose zonder doel
  laat de NPC staan. Bij de start van een scenario springt de NPC terug naar zijn beginhouding.
- **Animatie:** is er een **Animator** ingevuld en heeft de pose een `Animator State` (bijvoorbeeld `Talking`,
  `Angry` of `Sad`, de states van Liam's personages), dan speelt die state. Zonder state krijgt de Animator een trigger
  met de naam van de pose (`Engaged`, `TurnsAway`, `Withdrawn`), maar enkel als de controller die trigger heeft.
- De beginhouding wordt bewaard **ten opzichte van de ouder** van de NPC, en de pose-doelen mogen kinderen van die ouder
  zijn. Zo kan de NPC met alles erop en eraan naar een andere plek lopen (scenario 2).
- **Stem:** is er een **Voice**-AudioSource en heeft de optie een `Npc Voice`-clip, dan wordt die afgespeeld.

Zolang er geen NPC-model is, is de NPC een capsule en zijn de poses enkel verschuivingen en rotaties.

Animaties wisselen met een vaste overgang van 0,25 s (`CrossFadeInFixedTime`). Een overgang relatief aan de cliplengte
duurde bij Liam's lange Idle-clips enkele seconden, waardoor een reactie pas laat zichtbaar werd.

### Toeschouwer, aandacht en een drukke NPC

Bouwstenen voor scenario's met meer dan één personage (vanaf Scenario 3). Allemaal optioneel, en de tekst staat in de data:

| Klasse | Wat |
| --- | --- |
| `NpcAttention` | Wat een personage doet als de speler dichtbij komt (`Range`, standaard 2,5 m, zelfde verdieping), vóór een keuze: naar de `Attention Pose` bewegen (of met `Face Player` naar de speler draaien), een Animator-state spelen en objecten tonen of verbergen (`Show`, `Hide`). Gaat terug bij de start van een scenario. Event `Attended` |
| `BystanderSpeech` | De tekstballon van de **toeschouwer** van het scenario: toont de `Bystander Line` zodra hij aandacht heeft (zijn `NpcAttention`) en na de keuze de `Bystander Reaction` van de optie, meteen of pas als de speler terug bij hem staat (`React When Near`, om de familie de uitkomst te vertellen). De ballon draait naar de speler. Op hetzelfde moment toont zijn `NpcReactor` (met `React As Bystander`) de `Bystander Pose` |
| `BusyNpc` | Een NPC die enkel op het juiste moment aanspreekbaar is. Zolang hij bezig is loopt hij een **ronde** (`Round`, waypoints in een lus), houdt de presenter de opties tegen (`HoldChoices`) en zegt zijn ballon de `Busy Line`; komt de speler binnen 1,8 m, dan stopt hij even, draait naar de speler en gebaart (`Talking`). Na `Busy Time` (14 s) loopt hij naar zijn **bureau** (`To Desk`, het laatste punt is waar hij staat): nu is hij bereikbaar, de ballon toont de `Npc Line` en de opties verschijnen binnen 1,5 m. Komt de speler niet binnen `Desk Time` (20 s), dan vertrekt hij weer. Zodra de opties zichtbaar zijn blijft hij (`Engaged`) en draait hij naar de speler. Geen navigatie-AI: rechte lijnen tussen waypoints. `State`: `Idle`, `Rushing`, `GoingToDesk`, `AtDesk`, `LeavingDesk`, `Engaged` |
| `PrivacyCurtain` | Een privacygordijn tussen twee bedden, dichtgetrokken door een plek-keuze van het scenario (`Location Id`, standaard `curtain`). Het gordijn rekt uit vanaf zijn rail aan de achtermuur: open is het samengeschoven (12%), dicht over de hele rail (1,5 s, de opties wachten zolang). Gaat weer open bij de start van een scenario. Scenario 5 |
| `VitalSignsMonitor` | Een patiëntenmonitor in de wereld met schommelende hartslag, saturatie en bloeddruk (willekeurig rond een basiswaarde, enkel decor, medisch betekenisloos). Scenario 4 |
| `FacePlayer` | Draait een object (enkel rond de verticale as) zodat een ballon eronder leesbaar is vanaf de plek van de speler. Op de ballon van een NPC die rondloopt |

De presenter kreeg daarvoor `Say(line)` (een andere zin in de NPC-ballon tijdens het gesprek) en `OptionsVisible`.

### Een nieuw scenario toevoegen (zonder code)

1. Ga in het Project-venster naar `Assets/_Project/Dialogue/Scenarios/`.
2. Rechtermuisklik > **Create > ProCommVR > Scenario** en geef het een naam, bijvoorbeeld
   `Scenario_DischargedPatient`.
3. Vul in de Inspector in:
   - **Id:** korte unieke naam in kleine letters, bijvoorbeeld `discharged-patient`
   - **Title**, **Mood**, **Npc Name** en **Npc Line** (wat de NPC zegt)
   - **Options:** voor elk van de 4 opties de **Text**, **Score** en **Feedback**, en de NPC-reactie:
     **Npc Reaction** (korte zin), **Npc Pose** en eventueel **Npc Voice**
   - Optioneel **Where to talk:** de `Location Line` en een of meer `Locations` (elk een unieke `Id`). De scene moet
     dan per `Id` weten waar die plek is (`ConversationLocationMover`).
   - Optioneel **Time limit:** `Time Limit` in seconden (0 = geen), het label boven de countdown, de zin van de NPC als
     de tijd op is en de feedback voor het eindscherm. In de shift heeft de taak dan een `TaskCountdown` nodig (sectie 12).
4. Alle tekst in het Engels (`GAME_BRIEF.md`).
5. Testen: open `ScenarioTest`, selecteer **Scenario Sequence** en sleep je nieuwe asset in de
   lijst **Scenarios** (de volgorde van de lijst is de speelvolgorde). Druk op Play met de headset via Quest Link (zie sectie 6) of maak een
   Android-build.
6. Commit het asset samen met zijn `.meta`-bestand.

### Scenario 1: de teleurgestelde patiënt

`Scenario01_DisappointedPatient.asset` ("A Disappointed Patient Who Wants to Go Home", mood `Somber`) bevat
de echte tekst uit het brondocument `10 Scenarios.docx`: NPC-zin, de 4 opties en hun feedback, letterlijk
overgenomen. Scores: A = 3 (beste), D = 1, B = 0, C = -2 (kritische fout).

**Let op:** de `Npc Reaction`-zinnen staan **niet** in het brondocument. Het zijn concepten, afgeleid uit
de "Impact"-regels (A: stemt in om op te staan, B: draait zich weg, C: blij met de valse belofte, D: blijft
alleen en somber). Te laten nakijken door content en de inhoudsexpert. Aanpassen kan in de Inspector.

### Scenario 2: de boze familie

`Scenario02_AngryFamilyMember.asset` ("The Angry Family Member and the Surgery Countdown", mood `Tense`), uit Task 2 van
`Immersive Storytelling Scenario 2.pdf`. NPC: "Patient X's daughter". Verloop: de dochter blokkeert de gang en klaagt dat ze
al dagen geen arts kon spreken (`Location Line`), de speler kiest **"Let's talk right here."** (`corridor`) of **"Let's
step into the consultation room, where we can talk in private."** (`consultation-room`), daarna zegt ze "You don't care
about your patients at all!" (letterlijk uit de bron) en volgen de 4 opties. Tijdslimiet: **90 s** vanaf het moment
dat de speler haar tegenkomt ("Surgical gurney arrives in").

De bron geeft enkel de thema's van de 4 opties. **Tekst, scores, feedback en reacties zijn door Claude geschreven en
nog niet nagekeken door content of de inhoudsexpert:**

| Thema | Score | Reactie (houding, animatie) |
| --- | --- | --- |
| Concrete oplossing (contactgegevens in het dossier, de chirurg belt vandaag, eerlijk over de tijdsdruk) | 3 | "A call today? All right..." (`Engaged`, `Talking`) |
| Professioneel (eigen bevoegdheid, "I'll pass it on") | 1 | "Pass it on. That's what everyone says." (`Unchanged`, blijft `Angry`) |
| Verwijzen naar het artsenschema ("they'll get to you") | 0 | "So my father just has to wait his turn." (`Withdrawn`, `Sad`) |
| Kalmeren ("Please calm down and lower your voice") | -1 | "Calm down? Nobody in this hospital listens to me!" (`TurnsAway`, `Angry`) |

Ook verzonnen: de `Location Line`, de `Time Up Line` ("There goes the gurney, and you still haven't told me anything!")
en de `Time Up Feedback` (met "Replay this case on another day", uit Image 7 van de bron). Beide plekken hebben score 0.

### Scenario 3: de arts en de familie

`Scenario03_DoctorAndFamily.asset` ("Two-Way Communication Between a Doctor and a Family Member", mood `Neutral`), uit Task 3
van `Immersive Storytelling Scenario 2.pdf`. NPC: de arts, "Dr. Maes". Toeschouwer: "Patient X's son". Verloop: de zoon wacht
aan de verpleegpost en zegt "You've been making promises for days but the doctor never shows up!" (letterlijk uit de bron,
`Bystander Line`). De arts rent tussen de kamers en zegt "I don't have time right now." (letterlijk, `Busy Line`). Aan zijn
bureau, met papierwerk, is hij bereikbaar: "Yes? Make it quick, please. I still have two patients to see before noon." (`Npc
Line`) en de 4 opties zijn wat de verpleegkundige tegen de arts zegt. Daarna gaat de speler terug naar de zoon, die reageert
op de uitkomst (bron: Image 7).

De bron geeft enkel het doel (respectvol tegenover de collega, opkomen voor de familie, een concreet tijdstip). **Tekst,
scores, feedback, reacties en de naam van de arts zijn door Claude geschreven en nog niet nagekeken door content of de
inhoudsexpert:**

| Thema | Score | Arts (houding, animatie) | Mood daarna | Zoon (houding, animatie) |
| --- | --- | --- | --- | --- |
| Kort, respectvol, waarom het dringend is, vraagt een concreet tijdstip | 3 | "Four o'clock, in the family room." (`Engaged`, `Talking`) | `Happy` (opgelost) | "Four o'clock with the doctor? ...Thank you." (`Engaged`, `Talking`) |
| Beleefd maar vaag ("when you have a moment") | 1 | "I'll try, but I can't promise anything today." (`Unchanged`) | blijft `Neutral` | "That's what you said yesterday." (`Unchanged`, `Angry`) |
| Conflict vermijden, de familie uitstellen tot morgen | 0 | "Fine. Tomorrow, then." (`TurnsAway`, terug naar zijn papierwerk) | blijft `Neutral` | "Tomorrow? Again?" (`Withdrawn`, `Sad`) |
| Verwijtend en bevelend tegenover de collega | -2 | "Don't tell me how to do my job." (`TurnsAway`) | `Tense` | "So now the nurse and the doctor are arguing?" (`TurnsAway`, `Angry`) |

De bron geeft geen kleuren voor deze taak: de mood is `Neutral` tot de uitkomst en `Happy` (groen, "calm/stable" volgens de
kleurcode uit de bron) als het opgelost is. Het informeren van de zoon telt niet mee in de score: "Finish" bij de arts sluit
de taak af, de reactie van de zoon volgt wanneer de speler terug bij hem komt.

### Scenario 4: de familie van een patiënt met een slechte prognose

`Scenario04_PoorPrognosis.asset` ("Family of a Patient with a Poor Prognosis", mood `Distressed`), uit Task 4 van
`Immersive Storytelling Scenario 2.pdf`. NPC: "Patient X's wife". De patiënt slaapt in bed, zijn vrouw waakt op de stoel
ernaast, de kamer is gedimd en zacht paars, op de monitor schommelen de vitale functies (bron: Image 1 en 2). Komt de
speler dichtbij, dan staat ze op, reikt naar de verpleegkundige en vraagt "He is going to get better, isn't he? ...We
really want to take him home." (de twee zinnen uit de bron, met "he"). Daarna de 4 opties.

De bron geeft het verloop van de goede uitkomst (Image 5 tot 7). **Tekst, scores, feedback en reacties zijn door Claude
geschreven en nog niet nagekeken door content of de inhoudsexpert:**

| Thema | Score | Reactie (houding, animatie) | Mood daarna |
| --- | --- | --- | --- |
| Emotie erkennen, eerlijk zonder valse hoop, de arts vandaag laten komen, even blijven | 3 | "Yes. Please ask the doctor to come." Ze gaat weer zitten (`Engaged`, `Sitting`) | `Somber` (blauw, "a space of acceptance") |
| Juist over de eigen bevoegdheid, maar kil en passief | 1 | "Not allowed... So I just sit here and wonder." (`Withdrawn`, naar haar man, `Sad`) | blijft `Distressed` |
| Vage geruststelling ("let's stay positive") | 0 | "Everything you can... but what does that mean?" (`TurnsAway`, naar het raam, `Crying`) | blijft `Distressed` |
| Valse hoop ("of course he'll get better") | -2 | "Really? Oh, thank God..." Ze blijft staan (`Unchanged`, `Talking`) | blijft `Distressed` |

Niet gebouwd: het glas water uit Image 7 (de verpleegkundige biedt het aan bij het weggaan) en een piepend monitorgeluid.

### Scenario 5: de verbaal agressieve patiënt en privacy

`Scenario05_AggressivePatient.asset` ("Verbally Aggressive Patient and Privacy in a Shared Room", mood `Tense`), uit Task 5
van `Immersive Storytelling Scenario 2.pdf`. NPC: "Patient X" (vermoeden van hiv). Toeschouwer: "Patient in the next bed".
Verloop: bij het binnenkomen komt Patient X roepend op de verpleegkundige af: "You aren't doing anything, I'm discharging
myself!" (letterlijk uit de bron, `Location Line`), en de buurman legt zijn krant neer en luistert (Image 2). De speler kiest
eerst: een stap terug, stil praten en het privacygordijn dichttrekken (`curtain`, score 1, Image 4), of meteen antwoorden in
de open kamer (`open-room`, 0). Daarna "Three days of tests and nobody tells me anything. And now you want even more blood?
Forget it!" en de 4 opties over de extra bloedtest (Image 5). Hier telt de plek wel mee: de bron maakt het gordijn deel van
de goede aanpak. Beste score: 3 + 1 = 4.

**Tekst, scores, feedback en reacties zijn door Claude geschreven (behalve de zin uit de bron) en nog niet nagekeken door
content of de inhoudsexpert:**

| Thema | Score | Patient X | Buurman | Mood daarna | Uitkomst |
| --- | --- | --- | --- | --- | --- |
| Frustratie erkennen, diagnose aan de arts laten, de arts komt vandaag, uitleggen waarom de test helpt | 3 | "Fine. One more test. But then I want answers." (`Engaged`, rustiger, `Idle`) | blijft liggen, zegt niets | `Neutral` | verzorgd |
| Juist maar afwerend ("standard procedure") | 1 | "That's all I ever hear in here." (`Unchanged`, `Angry`) | blijft liggen | blijft `Tense` | verzorgd |
| Waarschuwen en druk zetten ("against medical advice") | 0 | weigert de test, wacht op de arts (`TurnsAway`, naar de deur) | blijft liggen | `Alarm` | **mislukt** |
| De diagnose hardop noemen ("to confirm the HIV result") | -2 | "You just said that out loud?! ... I'm out of here!" (`TurnsAway`, naar de deur) | "HIV...? Is that contagious? ..." en hij stapt overstuur uit bed (`Withdrawn`, `Sad`) | `Alarm` | **mislukt** |

De twee mislukte uitkomsten volgen Image 6 en 7 van de bron: de patiënt wordt luider en wil weg, de buurman heeft het
gehoord, rode knipperlichten en een waarschuwingsgeluid, en de speler moet het "op een andere dag" opnieuw proberen.

### Placeholder

`Placeholder_Scenario.asset` ("The waiting patient", mood Neutral) en `Placeholder_Scenario2.asset`
("The upset relative", mood Tense) bevatten **verzonnen** testtekst, enkel om het systeem te testen. Echte scenario's komen van het content-team en de inhoudsexpert.

### Nog niet gebouwd

Een echt NPC-model in `ScenarioTest` en `Scenario01_PatientRoom` (daar nog een capsule; de shift-scene in sectie 12
gebruikt al de personages van Liam), opgenomen stemmen, en echte muziek of geluiden voor de moods, het tikken van
de countdown en het waarschuwingsgeluid (de infrastructuur staat, nu met placeholder-tonen, sectie 10). Scenario 2: de
patiënt die naar de OK moet (de speler helpt hem in de bron met zijn operatieschort) zit niet in de scene, en "opnieuw
spelen op een andere dag" bestaat nog niet (er is maar één shift); het eindscherm zegt het enkel.

## 9. Scoring en eindscherm

Volgens `GAME_BRIEF.md` loopt de score verborgen mee en ziet de speler die pas op het eindscherm.
Niets wordt bewaard na het afsluiten.

| Klasse | Wat |
| --- | --- |
| `ScenarioSequence` | Speelt de scenario's uit zijn lijst **Scenarios** na elkaar via de presenter, bewaart elke keuze en toont na het laatste scenario het eindscherm |
| `SessionScore` | De score van één sessie in het geheugen: per scenario een `ScenarioResult` (gekozen optie, score, beste score), plus `Total` en `BestTotal` |
| `ResultsScreen` | Het eindscherm in de wereld (`Assets/_Project/Prefabs/UI/ResultsScreen.prefab`) |

**Verloop:** scenario 1 > keuze > feedback > "Next scenario" > scenario 2 > ... > "See results" >
eindscherm > "Start again" (score terug op 0, eerste scenario).

**Eindscherm:** verschijnt 1,3 m voor de speler, in de kijkrichting. Bovenaan de totaalscore
(bijvoorbeeld `4 / 6`), daaronder per scenario de titel, de score tegenover de beste score, wat
de speler zei, en de feedback bij die keuze. Dit is de **enige plek** waar de feedback (waarom een
keuze goed of fout was) getoond wordt; tijdens het spel ziet de speler enkel de NPC-reactie. Daaronder een ballon "Start again".

- De beste score per scenario is de hoogste score van zijn 4 opties (`Scenario.BestScore`), dus
  de schaal (nu 3/1/0/-2) kan veranderen zonder code aan te passen.
- Andere scripts kunnen inhaken via `ScenarioPresenter.ScenarioStarted`, `OptionChosen`,
  `Continued` en `ScenarioSequence.Finished`.
- Een scenario toevoegen aan de sessie: sleep het asset in de lijst **Scenarios** van de
  **Scenario Sequence** in de scene.

## 10. Mood-systeem

Een mood is één gegeven met een kleur: de sfeer van een scenario, of het humeur van een patiënt in een kamer.
Het systeem is opgesplitst in **data** (wat is de mood nu) en **lezers** (wat doet de scene ermee), zodat de data
niets weet van licht, muziek, UI of bordjes.

| Klasse | Wat |
| --- | --- |
| `Mood` (enum) | `Neutral`, `Tense`, `Somber`, `Happy`, `Alarm` |
| `MoodProfile` | Asset per mood: `Mood`, `Color` (de kleur van de mood: deurbordje en kamerlicht), `Flash Rate` (knipperen van het kamerlicht per seconde, 0 = vast licht), `Room Light Intensity` (helderheid van het kamerlicht als veelvoud van zijn eigen intensiteit, 1 = ongewijzigd), `Light Color`, `Light Intensity`, `Ambient Color`, `Sound` (loopend geluid: muziek of ambiance, leeg = stilte) en `Sound Volume` |
| `MoodController` | **Enkel data.** Houdt de huidige mood van één scene, kamer of patiënt bij (`CurrentMood`, `CurrentProfile`, `CurrentColor`) en meldt elke wijziging via het event `MoodChanged`. De mood komt van code (`ApplyMood`), van een gekoppelde `ScenarioPresenter` (volgt de mood van elk scenario dat start) of van `Initial Mood` bij de start |
| `MoodAtmosphere` | Lezer: zet het hoofdlicht en het ambient licht in 1,5 s op het profiel van de mood |
| `MoodAudio` | Lezer: speelt de `Sound` van de mood op de AudioSource van zijn object en **kruisfadet** (2 s) naar het nieuwe geluid als de mood verandert. Maakt daarvoor zelf een kopie van die AudioSource, zodat oud en nieuw geluid even overlappen |
| `MoodRoomLight` | Lezer: geeft één licht in een kamer de kleur van de mood (`Strength`: 0 = wit, 1 = de volle kleur) en de `Room Light Intensity` van het profiel. Heeft het profiel een `Flash Rate`, dan knippert het licht tussen 2 keer (`Flash High`) en 0,1 keer (`Flash Low`) zijn eigen intensiteit |
| `RoomSign` | Lezer (sectie 12): het deurbordje toont de kleur van de mood naast de patiënt |

- De profielen staan in `Assets/_Project/Settings/Moods/` (`Mood_Neutral` grijs, `Mood_Tense` oranje, `Mood_Somber`
  blauw, `Mood_Happy` groen, `Mood_Alarm` rood en knipperend, 1,5 keer per seconde, `Mood_Distressed` paars en het
  kamerlicht op 80%; paars voor "distressed/challenging" komt uit de kleurcode van de bron). Het zijn **placeholders**: kleur,
  licht en een placeholder-geluid.
- **Mood na een keuze:** een optie met `Changes Mood` zet de mood van de kamer (`PatientRoom`) of de scene (een `MoodController`
  met een presenter) op `Mood After`, bijvoorbeeld `Happy` als het probleem in Scenario 3 opgelost is. Geen extra systeem:
  bordje, lichten en geluid volgen zoals altijd.
- **Alarm** is de faalstatus van een taak (sectie 12): er komt geen apart systeem voor rode lichten en een
  waarschuwingsgeluid, de taak zet gewoon zijn mood op `Alarm` en het bordje, de lichten en het geluid volgen.
- **Placeholder-geluiden:** `Assets/_Project/Audio/Placeholder/Mood_<mood>_Placeholder.wav`, zachte gegenereerde tonen
  van 6 s die naadloos loopen (Happy: majeurakkoord, Somber: laag mineurakkoord, Tense: dissonant met tremolo, Neutral:
  zachte brom, Distressed: lage, zware brom met een trage zweving), volume 0,25. `Mood_Alarm_Placeholder.wav` is een tweetonige pieptoon (880 en 660 Hz, 2 s) als
  waarschuwingsgeluid; `Countdown_Tick_Placeholder.wav` is één tik per seconde voor de countdown (sectie 12). Geen
  echte muziek, geen licentie nodig. De Setup-builders vullen deze clip enkel in bij een
  profiel waarvan `Sound` nog leeg is; een gekozen geluid wordt nooit overschreven.
- In `ScenarioTest` en `Scenario01_PatientRoom` staat een **Mood Controller** (gekoppeld aan de presenter) met een
  `MoodAtmosphere`, een `MoodAudio` en een AudioSource (2D, loop). Het tweede placeholder-scenario staat op `Tense`, dus in
  `ScenarioTest` veranderen licht en geluid merkbaar bij "Next scenario".
- Het ambient licht wordt op **Flat** gezet zodra een `MoodAtmosphere` een mood toepast.
- Een mood zonder profiel laat de mood ongewijzigd en geeft een waarschuwing in de Console.

**Waarom het effect in Scenario 1 niet opviel (onderzocht op 2026-10-19):** het systeem werkt wel. Een Play mode-meting
(`RunScenario01Mood`, sectie 13) toont dat het hoofdlicht in 1,5 s van wit/intensiteit 1,0 naar blauwig/0,6 gaat en het
ambient licht naar het Somber-profiel. Maar Scenario 1 is het enige scenario in die scene, dus de mood wordt één keer
toegepast, in de eerste 1,5 s na het laden (vaak nog tijdens het opzetten van de headset of de Link-overgang). Er is
dus nooit een zichtbare overgang, enkel een iets donkerder, blauwere kamer zonder iets om mee te vergelijken. Daarbij
gaat het ambient licht van Somber (0,25/0,28/0,36) zelfs iets **omhoog** tegenover de start van de scene (0,21/0,23/0,26),
wat het dimmen van het hoofdlicht deels tenietdoet. Wil je de mood duidelijker: maak het Somber-profiel sterker
(lagere `Light Intensity`, donkerder `Ambient Color`) of gebruik een gekleurd kamerlicht met `MoodRoomLight`, zoals in
de shift-scene.

**Geluid toevoegen of vervangen:** zet het audiobestand in `Assets/_Project/Audio/`, selecteer het profiel in
`Settings/Moods/` en sleep de clip in **Sound**. Stel **Sound Volume** in. Geen code nodig; elke `MoodAudio` die deze mood
toont speelt het nieuwe geluid. De clip hoeft in de importinstellingen niet op Loop te staan: `MoodAudio` loopt zelf.

**Een nieuwe mood toevoegen** (bijvoorbeeld `Anxious`): voeg de waarde toe **achteraan** in
`Mood.cs` (achteraan, anders schuiven de bestaande scenario's van mood), maak via
**Create > ProCommVR > Mood Profile** een profiel, kies de nieuwe mood, zijn kleur en zijn geluid, en sleep het profiel in
de lijst **Profiles** van elke Mood Controller die de mood moet kennen. De lezers (bordje, kamerlicht,
atmosfeer, geluid) hoeven niet aangepast te worden.

**Performance (Quest 3):** de mood verandert enkel kleur en intensiteit van bestaande lichten,
er komen geen extra lichten of schaduwen bij. Als de scenes later baked lighting gebruiken,
werkt de lichtkleur van de mood enkel op realtime of mixed lichten; dan kan een mood ook via
post-processing (color grading) of light probes werken. Dat beslissen we samen met de echte
omgevingen.

## 11. Scene: Scenario 1, patiëntenkamer

`Assets/_Project/Scenes/Scenario01_PatientRoom.unity` speelt `Scenario01_DisappointedPatient`. Staat tweede in
de Build Settings, na `ShiftHospital` (sectie 12). `ScenarioTest` blijft bestaan als technische testscene.
De scene wordt volledig opgebouwd door `Assets/_Project/Editor/Scenario01SceneBuilder.cs` (menu
**ProCommVR > Setup > 7. Build Scenario 01 Patient Room**). Pas de layout dus liefst daar aan en bouw opnieuw;
handmatige wijzigingen in de scene gaan verloren bij een rebuild.

**Layout** (`GAME_BRIEF.md`): kamer van 4 x 4 m (x -2..2, z 0..4), plafond op ongeveer 3 m. Deur in de zuidmuur,
bed met het hoofdeinde tegen de noordmuur (tegenover de deur), raam in de oostmuur. De speler start binnen aan
de deur (-1, 0, 0,5), naar de patiënt gericht, op ongeveer 2,6 m van de patiënt, en kan vrij tot bij het bed
lopen. De opties verschijnen binnen 1,5 m van de patiënt (sectie 8).

**Patiënt (placeholder):** er is nog geen NPC-model. Patiënt X is een capsule (zelfde materiaal als in
`ScenarioTest`) die voorovergebogen op de rand van het bed zit en naar het raam kijkt, zoals in het brondocument.
Een donker blokje ("Face Direction") toont naar waar hij kijkt. De `NpcReactor` op `Patient X (placeholder)`
heeft drie poses (lege objecten onder `Poses`): `Engaged` (rechtop, naar de verpleegkundige), `TurnsAway`
(rug naar de verpleegkundige) en `Withdrawn` (nog verder voorover, naar het raam). Een echt model vervangt
later de capsule: sleep het in `Body` van de reactor, geef het een Animator met triggers met dezelfde namen.

**Colliders:** de kamer-modellen hebben geen colliders. Onder `Room/Colliders` staan onzichtbare boxen voor de
vloer (anders valt de rig) en de 4 muren (thumbstick-beweging blijft in de kamer).

### Gebruikte assets

| Map | Waarvoor |
| --- | --- |
| `Assets/ThirdParty/Sketchfab/HospitalRoom_UgurYksk/` | Kamerstructuur: vloertegels, muren, de muur met deuropening, de muur met raam, plafondlampen. Ook de ziekenhuisprops in dezelfde stijl: infuuspaal met zak, patiëntenmonitor, nachtkastje, bedtafel |
| `Assets/ThirdParty/Sketchfab/HospitalDoor_anasrar/` | De deur, passend gemaakt in de deuropening van de UgurYksk-muur (de deur van de kit zelf wordt niet gebruikt) |
| `Assets/ThirdParty/Sketchfab/HospitalBed_anshartis/` | Het bed van de patiënt (2,1 m lang) |
| `Assets/ThirdParty/GRADD/HospitalRoom/` | Ziekenhuisprops: ladekast op wieltjes en afvalbak voor medisch afval (biohazard) |
| `Assets/ThirdParty/Kenney/FurnitureKit/` | Generieke, niet-ziekenhuisprops: bezoekersstoel (`chair`) en plant (`pottedPlant`) |

Credits van al deze assets staan in `CREDITS.md`.

**Hoe de kit gebruikt wordt:** `HospitalScene.dae` (UgurYksk) is geen kant-en-klare kamer maar een modulaire kit:
losse stukken van één tegel naast elkaar, op ongeveer 1/6 schaal. De builder kopieert de nodige stukken op naam
(bijvoorbeeld `Ground.001`, `Wall3.001`, `DoorWall.001`, `WindowWall.001`) en schaalt ze zodat één vloertegel
2 x 2 m is. Alles wordt geplaatst op basis van de echte mesh-grenzen, dus de vreemde pivots en rotaties van de
modellen spelen geen rol. De GRADD-set is één groot OBJ-bestand in inch met alle props naast elkaar: de builder
houdt enkel de meshes van één prop over en schaalt van inch naar meter.

**Materialen:** de UgurYksk-kit gebruikt de oude Standard-shader, die in URP roze is. De builder maakt daarom
eigen materialen in `Assets/_Project/Materials/PatientRoom/` (`Kit_<naam>.mat`, URP Simple Lit) met de albedo- en
emissietexturen van de kit. Normal maps zijn bewust weggelaten (performance). Het raam is opaak (geen
transparantie, duur op de Quest): het glas toont de blauwgrijze tint uit de texture. De bestanden in `ThirdParty/`
zelf zijn niet aangepast.

**Performance (Quest 3), nog te controleren op de headset:** het bed alleen is ongeveer 28.000 triangles, de hele
kamer blijft ruim onder de richtwaarde van 100k. De texturen van de kit zijn 2048 x 2048; als het geheugen krap
wordt, kan de max size van de gebruikte texturen naar 1024 (in de importinstellingen, na overleg). Eén directional
light zonder schaduwen (het mood-systeem stuurt het aan), nog geen baked lighting.

## 12. Shift (gameloop) en scene `ShiftHospital`

De speler werkt een shift af: briefing, een aantal patiënten verzorgen, eindscherm. Taak 2 is **Scenario 2** (de boze
dochter in de gang van verdieping 3, `Tense`), taak 3 is **Scenario 3** (de zoon aan de verpleegpost en de drukke arts op
verdieping 2, `Neutral`), taak 4 is **Scenario 4** (de vrouw van een patiënt met een slechte prognose in kamer 1B,
`Distressed`) en taak 5 is **Scenario 5** (de agressieve patiënt in de gedeelde kamer 1C, `Tense`). Taak 1 speelt
Scenario 1 (`Happy`). Alle vijf taken uit de bron zitten dus in de shift. Taak 1 (kamer 1A) heeft ook de **patient view** (Y, zie "Taak 1"
hieronder).

### Verloop

1. **Briefing:** de speler start in de **lobby** van Liam's ziekenhuis, voor de receptiebalie (die dient als briefing room).
   De taken uit het shift-plan zijn al aan de kamers toegewezen: de deurbordjes en de shift-borden tonen de patiënten,
   de kamerlichten hebben de kleur van hun humeur.
2. **Start:** de speler richt de laser op de **computer op de receptiebalie** en drukt de trigger in. Alle kamers starten
   hun gesprek en de timer loopt.
3. **Taken:** de patiënten liggen op verdieping 1 (kamers 1A, 1B, 1C); taak 2 speelt in de **gang van verdieping 3** en
   taak 3 aan de **verpleegpost van verdieping 2** (zie "Taak 2" en "Taak 3" hieronder). De speler gaat met de **lift**:
   laser + trigger op een knop van het liftpaneel naast de liftdeur brengt hem naar die verdieping. In elke kamer zit een patiënt. De NPC-zin hangt boven de patiënt, de 4 opties verschijnen binnen 1,5 m
   (zoals in sectie 8). Na de keuze reageert de patiënt (houding, zin) en verschijnt de ballon **"Finish"**. Pas daarna
   is de patiënt "verzorgd": het bordje toont "Cared for" en de borden tellen mee.
4. **Einde:** zodra alle taken afgelopen zijn (verzorgd of mislukt) **of** de timer op 0 staat (wat eerst komt) stoppen
   alle gesprekken en verschijnt het **Shift report** 85 cm voor de speler: per kamer de score en de feedback (en waar
   het gesprek plaatsvond), "failed: time ran out" met de feedback van het scenario, of "not cared for".
   Het spel stopt daar. De ballon **"Close game"** sluit de app (in de editor stopt hij Play mode). Er is nog geen
   volgende shift.

### Taak 2: de gang, de locatiekeuze en de countdown

1. De dochter staat midden in de gang van verdieping 3, tussen de lift en kamer 3B, met haar gezicht naar de lift (en
   een collider, zodat de speler niet door haar loopt). Boven de gang hangt de countdown, als een digitale wandklok.
2. **Countdown:** de taak krijgt bij de start van de shift de `Time Limit` van het scenario (90 s), maar de tijd loopt
   pas als de speler binnen 4 m van de dochter komt, op dezelfde verdieping (dus meteen bij het uitstappen van de lift).
   Dan verschijnt de tijd ("Surgical gurney arrives in 1:29") en tikt het (3D, tot 8 m). Onder 15 s wordt de tijd rood.
3. **Locatiekeuze:** binnen 1,5 m klaagt de dochter en kiest de speler: blijven (`corridor`) of naar de spreekkamer
   (`consultation-room`). Bij de spreekkamer loopt ze voor (1,1 m/s, door de deur van 3B naar de tafel); de opties
   verschijnen pas als ze er is en de speler bij haar staat. De keuze wordt bewaard (`PatientRoom.ChosenLocation`) en
   staat op het eindscherm ("Talked in: Consultation room"), maar telt nu niet mee in de score.
4. **Antwoorden op tijd:** de countdown stopt (tikken en display weg) zodra de speler een optie kiest, ook bij een
   slecht antwoord. "Finish" sluit de taak af: uitkomst `Completed`, met de score van de optie (goed of slecht gereageerd,
   zoals bij Scenario 1). De mood blijft `Tense`.
5. **Tijd op:** kiest de speler geen optie voor de countdown op 0 staat, dan **mislukt** de taak (`FailedTimeUp`), los van
   een slecht antwoord: de opties verdwijnen, de dochter roept de `Time Up Line`, de brancard rolt van het oosteinde van de
   gang naar de lift (stopt na 3B), en de mood van de taak gaat naar **`Alarm`**: de gang- en spreekkamerlichten worden rood
   en knipperen, het bordje kleurt rood met "Time ran out", en het waarschuwingsgeluid speelt rond de dochter. De shift
   loopt verder; op de borden staat de taak als "Failed: time ran out", apart van "Cared for".

### Taak 3: de verpleegpost en de drukke arts

1. Uit de lift op verdieping 2 staat de zoon aan de verpleegpost (een bureau met computer en dossiers tegen de zuidmuur,
   bordje "Nurses' station"). Binnen 3 m stapt hij naar de speler, draait zich naar hem en klaagt (`Angry`, zijn ballon).
2. De arts loopt een ronde langs de noordkant van de gang, tussen de deuren van 2C en 2A (`BusyNpc`). Opties zijn er
   niet, ook niet binnen 1,5 m: stapt de speler in zijn weg, dan stopt hij even, draait naar de speler, gebaart en
   zijn ballon zegt "I don't have time right now."
3. Na zijn ronde loopt hij naar zijn bureau in **kamer 2C** (het bureau van de arts, deur open, bordje "Doctor's office")
   en bekijkt papierwerk. Vanaf de deur zijn er nog geen opties; binnen 1,5 m wel, en hij draait zich naar de speler.
4. Na de keuze reageert de arts (zin, houding) en verschijnt "Finish". Bij het beste antwoord worden het ganglicht bij de
   post, het licht van 2C en het bordje groen (`Happy`).
5. Terug bij de verpleegpost hoort de zoon de uitkomst: zijn ballon toont zijn reactie en zijn houding verandert.

### Taak 4: de slechte prognose (kamer 1B)

1. Vanuit de deur: een gedimde, zacht paarse kamer. De patiënt (`Patient_Male_Old`) slaapt in bed, zijn vrouw
   (`Patient_Female_Old` in bezoekerskleren) zit op Liam's stoel naast het bed, naar het bed gericht. Op het nachtkastje
   staat een monitor met schommelende hartslag, saturatie en bloeddruk. Geen opties vanaf de deur.
2. Binnen 2,4 m staat ze op, stapt naar de deur toe, draait zich naar de speler en reikt naar hem (`Talking`); haar ballon
   toont haar vraag en de 4 opties verschijnen binnen 1,5 m.
3. Beste antwoord: ze gaat weer zitten (`Sitting`) en de kamer wordt blauw (`Somber`) en niet meer gedimd. Andere antwoorden:
   ze blijft staan (hoopvol, naar haar man of naar het raam) en de kamer blijft paars.

### Taak 5: de gedeelde kamer (kamer 1C)

1. In kamer 1C staan twee bedden: Liam's bed aan de raamkant (Patient X) en een kopie aan de andere kant, waarin de buurman
   ligt te lezen (een krant boven zijn borst). Tussen de bedden hangt een privacygordijn, open en samengeschoven tegen de
   achtermuur. Liam's stoel en nachtkastje staan uit.
2. Vanuit de gang gebeurt nog niets. In de deuropening komt Patient X roepend op de speler af (`Angry`) en legt de buurman
   zijn krant neer (`NpcAttention`). De twee keuzes verschijnen binnen 1,5 m.
3. Kiest de speler het gordijn, dan schuift het in 1,5 s dicht tussen de bedden; daarna de 4 opties.
4. Beste antwoord: Patient X kalmeert, de kamer wordt `Neutral`. Een antwoord met `Fails Task`: hij loopt naar de deur, de
   kamer gaat op `Alarm` (rood knipperlicht, waarschuwingsgeluid), na "Finish" is de taak **mislukt** (`FailedAnswer`):
   bordje "Not resolved", op de borden "Failed: not resolved", op het eindscherm "failed: not resolved" met de feedback.
   Bij het hardop noemen van de diagnose staat de buurman overstuur op en zegt zijn zin.

### Taak 1: de patient view (kamer 1A)

Scenario 1 heeft in kamer 1A dezelfde patient view als in `Scenario01_PatientRoom` (sectie 14 tot 18). De builder
(`ShiftHospitalSceneBuilder.BuildPatientView`, enkel voor de kamer in `PatientViewRoom` = `"1A"`) zet:

1. een `EmotionHolder` op de patiënt (`Patient_Male`, zittend op de stoel), gekoppeld aan de presenter van 1A: bij de start
   van de shift (`ScenarioStarted`) de Initial Emotion van Scenario 1 (vooral verdrietig), na de keuze de Emotion Delta;
2. `PovSetup.AddToScene` (een `PovAnchor` op de patiënt, Liam's Humanoid-rig: de ogen volgen het `Head`-bot), de fade op de
   camera en de `POV Controller (Room 1A)`; de emotie-HUD (`EmotionHudSetup`) en de `Patient World (Room 1A)`
   (`EmotionWorldSetup`);
3. de lichten die de patient view kleurt: de zon, het plafondlicht van 1A en elk punt- of spotlicht op verdieping 1 waarvan
   het bereik tot in de kamer komt (zonder schaduwen schijnen ze door de muren). Enkel in de patient view, daarna exact terug;
4. de effect-anchors van de kamer (`BuildPatientViewEffects`, berekend uit Liam's meubels en raam, niet uit vaste
   coördinaten): planten op de vensterbank, naast het raam en bij de deur, een zonnestraal door het raam; vuur op de
   vensterbank, op het nachtkastje en aan het voeteneinde van het bed (1A heeft geen gordijn, en de stoel is die van de
   patiënt) met één flikkerend licht; de zaklamp op het hoofd; regen **buiten** het raam (Liam's raam heeft helder glas)
   en druppels van het plafond.

Wanneer kan de speler wisselen? Alle kamers starten hun gesprek bij de start van de shift, dus "het gesprek loopt" is
niet genoeg. Y werkt enkel als het gesprek van 1A **open** is (`ScenarioPresenter.IsPlaying`: na "Finish" niet meer) **en**
de speler binnen `Max Distance To Patient` (3,5 m, `PovSwitchSettings`) van de patiënt staat, op dezelfde verdieping.
Sluit het gesprek terwijl de speler door de ogen van de patiënt kijkt (de shift loopt af), dan keert hij vanzelf terug.
De score verandert niet: de emotie is enkel visuele feedback.

**Sectoren:** de builder gebruikt `Assets/Scenes/liam_test_scene.unity` (verdiepingen boven elkaar, 3,5 m per verdieping,
lift). Liam's U-afdeling met sectoren (`liam_u_afdeling.unity`, op `origin/Liam`, commit `347617d`) zit nog niet in
`jalil` en raakt deze builder nu niet. Bij een overstap moeten de verdiepingshoogte, de lift, de vaste plekken van taak 2
en 3 en de shift-borden mee; de patient view van 1A rekent vanuit de kamer zelf (`Room_1A`, `Furniture/Chair`, `Bed`,
`Nightstand`, `Window/Glass` en `Window/Frame_Bottom`, raam in de rechtermuur) en schuift mee zolang die er zijn.

### Klassen (`Assets/_Project/Scripts/Shift/`)

| Klasse | Wat |
| --- | --- |
| `ShiftPlan` | Asset (Create > ProCommVR > Shift Plan): de lijst **Tasks**. Taak 1 gaat naar de eerste kamer van de ShiftManager, taak 2 naar de tweede, ... |
| `ShiftTask` | Eén patiënt: `Patient Id` (uniek in het plan, bijvoorbeeld `patient-01`), `Scenario`, `Patient Name` (leeg = de NPC-naam van het scenario, enkel voor weergave) en `Patient Mood` |
| `ShiftManager` | De gameloop: wijst de taken toe, `StartShift()`, timer (`Shift Duration` in seconden, nu 600 als testwaarde), einde bij alle taken afgelopen of tijd op, toont het Shift report. Houdt de **uitkomst per patiënt-id** bij: `GetOutcome(patientId)`, `IsCompleted(patientId)` (verzorgd), `IsFailed(patientId)`, `CompletedCount`, `FailedCount`, `FinishedCount`, `FindRoom(patientId)`, `SetPatientMood(patientId, mood)`. Events: `ShiftStarted`, `TaskCompleted`, `TaskFailed`, `ShiftEnded` |
| `TaskOutcome` | Hoe een taak afliep: `None` (nog open), `Completed` (beantwoord en "Finish"; de score zegt of het goed of slecht was), `FailedTimeUp` (de countdown van de taak liep af voor er een antwoord was), `FailedAnswer` (beantwoord met een optie met `Fails Task`, en "Finish") |
| `PatientRoom` | Eén plek met een taak, meestal een kamer, voor taak 2 de gang: `Room Name`, eigen `ScenarioPresenter`, `MoodController` (het humeur van de patiënt) en `RoomSign`, optioneel een `TaskCountdown` en de `Failed Mood` (standaard `Alarm`). `PatientId` = de id van de toegewezen taak. Zet bij toewijzing de mood en het bordje, speelt het scenario bij de start (en zet de countdown klaar als het scenario een tijdslimiet heeft), bewaart `ChosenLocation`, `ChosenOption`, `Score` en `Outcome`, en meldt `TaskFinished` na "Finish" of als de tijd op is |
| `TaskCountdown` | De countdown van één taak, naast de shift-timer: `Arm(seconds, label)`, start als de speler binnen `Start Range` (4 m) van de NPC komt, toont de tijd op een display, speelt het tikken, stopt met `Stop()`. Op 0: `Arrival` speelt (de brancard) en het event `Expired`. `State`: `Idle`, `Armed`, `Running`, `Stopped`, `Expired` |
| `RoomSign` | Het deurbordje: kamer, patiënt, scenariotitel en een kleurvlak met de mood-kleur (leest de `MoodController`); toont na de taak "Cared for" of in het rood "Time ran out" |
| `ShiftBoard` | Wereld-UI-paneel met de patiënten van de shift (Waiting / Cared for / Failed: time ran out), de resterende tijd en de teller ("Cared for: 1 / 5", met "Failed: 1" ernaast als er een taak mislukte). Er staan er vier: in de lobby (achter de receptiebalie) en in de gang van verdieping 1, 2 en 3 |
| `ShiftStartButton` | Op de computer: laser + trigger start de shift (XRSimpleInteractable). Het label erboven kleurt blauw als de laser erop staat |
| `PathMover` (`Scripts/Navigation/`) | Beweegt zijn object langs waypoints (in de looprichting gedraaid, eindigt in de rotatie van het laatste punt). Optioneel verborgen tot `Play()`. Gebruikt voor de brancard en voor de dochter die naar de spreekkamer loopt. Event `Arrived` |
| `LiftButton` (`Scripts/Navigation/`) | Op een knop van Liam's liftpaneel: laser + trigger teleporteert de speler (via de `Teleportation Provider` van de rig) naar het aankomstpunt voor de lift op die verdieping, met de blik de gang in. "L" is de lobby. De liftdeuren blijven dicht: de rit is een teleport |

**Patiënt-id:** de weergavenaam mag overal hetzelfde zijn (nu 4 keer "Patient X" met Scenario 1); intern
onderscheidt het systeem de patiënten enkel op `Patient Id`. Een taak zonder id, met een dubbele id of zonder scenario
geeft een waarschuwing in de Inspector (`ShiftPlan.OnValidate`) en wordt bij de start van de shift overgeslagen. Het
placeholder-plan gebruikt `patient-01` tot `patient-05`. Echte content per patiënt (eigen scenario, mood, later
dossiergegevens) hangt dus aan die id, niet aan de naam of de kamer.

Ook nieuw: `NpcAnimationState` (`Scripts/Scenarios/`) speelt bij de start één state van de Animator van een personage,
bijvoorbeeld `Sitting`, op een willekeurig moment van de animatie (`Random Start`, uit voor een patiënt die op het eerste
frame in bed gelegd werd). `ResultsScreen` kreeg `ShowText(subtitle, body)` zodat de shift zijn eigen rapport kan tonen.

### Scene en layout

`Assets/_Project/Scenes/ShiftHospital.unity` wordt volledig opgebouwd door `Assets/_Project/Editor/ShiftHospitalSceneBuilder.cs`
(menu **ProCommVR > Setup > 8. Build Shift Hospital**). Staat **eerst** in de Build Settings, dus een headset-build start met de shift.

De builder opent **Liam's ziekenhuis** (`Assets/Scenes/liam_test_scene.unity`, gebouwd door Liam's
`ProCommVR > Hospital > Build`) als sjabloon, voegt de shift toe en bewaart het resultaat als `ShiftHospital`. Liam's scene
en scripts worden niet aangepast. Bouwt Liam zijn ziekenhuis opnieuw, draai dan ook deze builder opnieuw. Verandert
Liam de namen of de indeling (`Hospital/Floor1/Room_1A`, `Card_1A`, `Door_1A`, `Furniture/Chair`, `Anchor_Sitting`, `Light`,
`Lift/LiftButton_2`, `Lobby/Furniture/ReceptionDesk`, `Floor3/Light_3`, `Room_3B/Furniture/Bed`), dan meldt de builder
welk object hij niet vindt.

- **Gebouw (Liam):** lobby op de begane grond, 3 verdiepingen van 3,5 m hoog met elk een gang van 18 x 3 m en 3 kamers
  (A, B, C) van 4 x 4 m aan de noordkant. De lift zit in de westmuur. Kamers, meubels (Kenney), deuren (Sketchfab), borden,
  lichten en de zorgverleners als decor komen uit Liam's builder.
- **Briefing (lobby):** de computer (`ShiftStartButton`) staat op de bezoekerskant van de receptiebalie, naar de speler
  gericht. Het shift-bord hangt achter de balie aan de noordmuur (1,4 keer groter, want de speler leest het van ongeveer
  3 m). De speler start 1,3 m voor de balie.
- **Taken:** `TaskLocations` in de builder: taak 1 naar 1A, taak 2 naar de gang van verdieping 3, taak 3 naar de verpleegpost
  van verdieping 2, taak 4 naar 1B, taak 5 naar 1C. Kamer 2B is (sinds Scenario 2) en kamer 2A is (sinds Scenario 3) weer een
  kamer van Liam, met zijn kaart en zijn patiënt.
- **Shift-kamers 1A, 1B, 1C, 2A:** Liam's kamer krijgt de `PatientRoom`-component. Liam's
  patiëntkaart en zijn patiënt voor die deur maken plaats voor ons deurbordje (`RoomSign`, op de plek van de kaart, rechts
  van de deur) en onze patiënt. De deur zwaait open, de kamer naar binnen. Liam's plafondlicht van de kamer krijgt de
  `MoodRoomLight` (geen extra licht), het mood-geluid (`MoodAudio`, 3D, tot 4 m) hangt midden in de kamer.
- **Kamer 1B (taak 4):** de slapende patiënt ligt op het matras: de builder legt hem op het eerste frame van zijn
  `Laying`-animatie (lengte van het bed, hoofd aan het hoofdeinde, laagste punt 1 cm boven het matras), gemeten op een
  tijdelijke kopie zoals Liam's builder dat doet. Zijn `NpcAnimationState` start dus op frame 0. De monitor is een eigen
  world-space canvas op het nachtkastje. De vrouw heeft een `NpcAttention` (opstaan) en een `NpcReactor` met een pose
  `Engaged` op de stoel (weer gaan zitten); haar ballon draait naar de speler (`FacePlayer`).
- **Kamer 1C (taak 5):** Liam's bed schuift naar room-local x = +1, een kopie staat op x = -1, de buurman
  (`Patient_Male_Old`) ligt erin zoals de patiënt van 1B (eerste frame van `Laying`, op een eigen anker `Anchor_Laying
  (next bed)`). De krant is twee dunne vlakken (lezen en neergelegd, `Materials/Newspaper.mat`) die `NpcAttention` wisselt.
  Het gordijn (`Materials/PrivacyCurtain.mat`, zonder collider) hangt aan een rail op x = 0, van de achtermuur tot 1 m van
  de deur. Patient X (`Patient_Male`) staat aan het voeteneinde van zijn bed en heeft een collider.
- **Liam's patiënten op het nulpunt:** in Liam's opgeslagen scene staan zijn patiënten van 1A, 2A en 3A niet in hun kamer
  maar op (0, 0, 0), in de lobbymuur naast de lift (zijn builder zet ze enkel juist voor zijn eigen screenshots). De
  builder verbergt in `ShiftHospital` wie niet in zijn kamer staat (nu 2A en 3A) en logt een waarschuwing. Liam's scene
  zelf blijft ongewijzigd; staat hij ze later goed, dan verschijnen ze vanzelf na een rebuild.
- **Patiënten:** de personages van Liam (`Patient_Male`, `Patient_Female_Old`, `Patient_Male_Old`, `Patient_Male`),
  zittend (Animator-state `Sitting`) op Liam's stoel naast het bed. Liam's stoel heeft al de zithoogte
  van de animatie (0,45 m). De builder draait de stoel naar de deur, zoals Liam's eigen patiënten zitten. De `NpcReactor`
  draait de patiënt bij een keuze naar de verpleegkundige (de deur, `Engaged`), naar het bed (`TurnsAway`) of naar het raam
  (`Withdrawn`). Zie de beslissing van 2026-10-20 over de stoel in plaats van de bedrand.
- **Gang van verdieping 3 (taak 2):** `Shift/Encounter (Corridor 3)` met de dochter (`Patient_Female` met andere
  kleren: Liam's patiënten dragen pyjama's, dus kopieën van haar kledingmaterialen in blauw en donkergrijs onder
  `Materials/Characters/`; Liam's materialen blijven ongewijzigd), animatie `Angry`. Haar root draagt de NPC-ballon, de
  pose-doelen, het mood-geluid (3D, tot 6 m) en de `ConversationLocationMover`. Het bordje (`RoomSign`) hangt aan de
  zuidmuur bij de lift. De mood van de taak kleurt de ganglichten `Light_3` en `Light_9` en het licht van kamer 3B.
  Liam's 3 zorgverleners op verdieping 3 maken de gang druk. Countdown-display op 2,6 m hoogte tussen de lift en de dochter.
- **Verpleegpost (verdieping 2, taak 3):** `Shift/Encounter (Station 2)`: het Kenney-bureau met computer, toetsenbord en
  dossiers (dunne witte vlakken, `Materials/Paper.mat`) tegen de zuidmuur op x = 3,4, het bordje "Nurses' station" erboven
  en ons deurbordje (`RoomSign`) links ervan. De zoon (`Patient_Male` in bezoekerskleren, bruin en donkergroen) staat
  ervoor. De arts (`Doctor_Male`) heeft zijn ballon, pose-doelen en een `FacePlayer` op zijn root, die `BusyNpc` laat lopen.
  De mood kleurt het ganglicht `Light_3` (bij de post) en het licht van 2C; het mood-geluid (3D, tot 6 m) hangt bij de post.
- **Bureau van de arts (2C):** Liam's bed, nachtkastje en stoel staan uit, een Kenney-bureau met computer en papierwerk
  staat tegen de linkermuur, een bureaustoel ernaast, de deur staat open en zijn kaart is vervangen door "Doctor's office".
- **Spreekkamer (3B):** Liam's bed, nachtkastje en stoel staan uit, een ronde Kenney-tafel met twee stoelen staat in
  hun plaats, de deur staat open en zijn kaart is vervangen door een bordje "Consultation room".
- **Brancard:** het ziekenhuisbed van Sketchfab (ansh_artis, CC-BY 4.0, al in `CREDITS.md`), verborgen tot de countdown
  afloopt; rolt dan aan 1 m/s van x = 17 naar x = 11,3 aan de noordkant van de gang (Liam's personeel staat aan de zuidkant).
- **Andere kamers** (2A, 2B, 3A, 3C): blijven zoals Liam ze bouwde (zijn kaart, "Coming soon" of zijn eigen case 3A).
  Hun deuren blijven dicht en krijgen een box-collider, zodat niemand erdoor loopt.
- **Lift:** de knoppen van Liam's liftpanelen (lobby 1, 2, 3; verdiepingen L, 1, 2, 3) krijgen een `XRSimpleInteractable`
  en een `LiftButton`. Aankomstpunten: `Shift/Lift Arrivals/Arrival L` tot `Arrival 3`, 1,2 m voor de liftdeur en 3 cm
  boven de vloer: Liam's vloer heeft een afwerklaag van 1 cm bovenop de plaat, en zo start de CharacterController van de
  rig nooit in een vloer-collider. Ook het startpunt in de lobby staat 3 cm hoog.
- **Licht:** Liam's lichten (één directional light, een point light per gang-segment, per kamer en twee in de lobby, geen
  schaduwen). Daarbovenop een eigen `Ward Mood` (MoodController op `Neutral` + MoodAtmosphere) voor het hoofdlicht en het
  ambient licht, zonder geluid. Liam's `Main Camera` wordt verwijderd: de XR rig heeft zijn eigen camera.
- **Colliders:** Liam's muren en vloeren zijn primitives met box-colliders, zijn meubels hebben mesh-colliders.

**Performance (Quest 3), nog te controleren op de headset:** de builder logt het totale aantal driehoeken: 72.237 voor
de hele scene (richtwaarde ongeveer 100k). Daarvan is ongeveer 28k de brancard (Sketchfab-bed, ook als hij verborgen is
telt hij mee); is dat te zwaar, dan kan Kenney's `bedSingle` (Liam's kamerbed) in zijn plaats. Realtime lichten: 1 directional en 20 point lights (9 kamers, 9 gang-segmenten,
2 lobby), geen schaduwen. Geluid: 5 loopende 3D-bronnen voor de moods (tijdens een crossfade even 2 per taak), mono
22 kHz, buiten 4 m geruisloos (de dochter: 6 m), plus het tikken van de countdown zolang die loopt (tot 8 m).

### Uitbreiden

- **Andere patiënten of scenario's:** open `Assets/_Project/Dialogue/Shifts/Shift_Placeholder.asset` en vul per taak
  een ander **Scenario**, **Patient Name** en **Patient Mood** in. Geen code nodig.
- **Een andere mood per patiënt:** kies de mood in de taak. Bordje, kamerlicht en geluid volgen vanzelf (sectie 10).
  Tijdens het spel: `ShiftManager.SetPatientMood("patient-03", Mood.Somber)`.
- **Een nieuwe patiënt in het plan:** geef hem een nieuwe, unieke **Patient Id**.
- **Duur van de shift:** `Shift Duration` op de **Shift Manager** in de scene.
- **Een tijdslimiet of locatiekeuze voor een ander scenario:** vul de velden in het scenario in (sectie 8). In de scene
  heeft de taak dan een `TaskCountdown` nodig (gekoppeld op de `PatientRoom`, met de NPC, een display en eventueel een
  `PathMover` als `Arrival`) en een `ConversationLocationMover` met een `PathMover` per plek. In de shift-scene bouwt
  `BuildCorridorEncounter` dat voor taak 2; voor een andere taak moet de builder het ook doen.
- **De plek laten meetellen:** zet een `Score` (en eventueel `Feedback`) op een `Location` in het scenario. Geen code nodig.
- **Meer kamers:** voeg een deurlabel van Liam's ziekenhuis (bijvoorbeeld `2C`) toe aan `RoomLabels` in de builder en
  een taak aan het shift-plan, en bouw de scene opnieuw. Op een nieuwe verdieping komt er ook een shift-bord in de gang.
- **Een andere omgeving:** de shift-scripts hangen niet aan deze layout. Per kamer heb je een `PatientRoom` nodig met
  een presenter, een MoodController (met MoodRoomLight en MoodAudio) en een RoomSign, plus een Shift Manager, een ShiftBoard,
  een object met `ShiftStartButton` en een ResultsScreen. Enkel de builder kent Liam's indeling.

## 13. Automatische tests in Play mode

`Assets/_Project/Editor/Testing/PlayModeSmokeTest*.cs` speelt het spel in Play mode en sluit de editor af met code 0
(geslaagd) of 1 (gefaald). Elke error of exception in de Console tijdens het spelen laat de test falen.

| Test | Wat |
| --- | --- |
| `RunShiftLoop` | Een volledige shift in `ShiftHospital` (Liam's ziekenhuis): taak 2 tot 5 zijn Scenario 2 tot 5, unieke patiënt-id's (ook met 4 keer dezelfde naam), de mood van elke taak (Happy, de gang Tense) (data, kamerlicht en bordje groen, Happy-geluid 3D), elke patiënt **zichtbaar zittend** (Animator in `Sitting`, heupen tussen 0,3 en 0,75 m, hoofd onder 1,45 m, heupen boven de zitting van de stoel, stoel naast het bed), mood van één patiënt wijzigen via zijn id (enkel die kamer verandert, geluid kruisfadet), start via de computer in de lobby, met de **lift** naar verdieping 1 en 2 (laser op de liftknop, de speler komt op de juiste hoogte aan en staat op de vloer, niet erin), Scenario 2 via de spreekkamer met het beste antwoord, Scenario 3, 4 en 5 met het beste antwoord (zoals de `Good`-tests; in Scenario 5 met het gordijn), per kamer: geen opties vanaf de deur, 4 opties binnen 1,5 m (en geen opties van de patiënt recht erboven of eronder), keuze, "Finish", voortgang per id, dan het eindscherm met elke kamer, de vier borden op "Shift ended" en 5 / 5, met de lift terug naar de lobby, waar de computer niets meer doet |
| `RunShiftTimeout` | Zelfde scene, de shift duurt 4 s: na 1 patiënt loopt de tijd af, het spel stopt met 1 / 5 en de andere kamers stoppen hun gesprek |
| `RunScenario02Good` | Scenario 2, **op tijd en goed**: de countdown wacht in de lobby en start bij het uitstappen op verdieping 3, display en tikken aan, de 2 plekken binnen 1,5 m, keuze spreekkamer, de dochter loopt naar binnen (geen opties onderweg), 4 opties daar, beste optie: countdown stopt, animatie `Talking`, "Finish", uitkomst `Completed`, score 3, bordje en bord "Cared for", geen brancard, mood blijft Tense; eindscherm "3 / 3" en "Talked in: Consultation room" |
| `RunScenario02Poor` | Scenario 2, **op tijd maar slecht**: in de gang blijven, slechtste optie (-1): countdown stopt, animatie `Angry`, `Completed` met score -1, eindscherm "-1 / 3" en "Talked in: Corridor" |
| `RunScenario02TimeUp` | Scenario 2, **tijd op**: in de gang blijven en niet antwoorden (de countdown wordt op 2 s gezet): uitkomst `FailedTimeUp`, 1 mislukt en 0 verzorgd, de shift loopt verder, opties weg, de dochter roept, de brancard rolt de gang in en komt aan, mood `Alarm` (lichten rood en knipperend, bordje rood met "Time ran out", waarschuwingsgeluid), bord "Failed: time ran out"; eindscherm "failed: time ran out" met de feedback en "Failed: 1" |
| `RunScenario03Good` | Scenario 3, **goed**: met de lift naar verdieping 2, de zoon draait zich naar de speler, is boos en zegt de zin uit de bron; de arts rent rond (`Rushing`, opties tegengehouden), stopt als de speler in zijn weg staat, zegt "I don't have time right now." en gebaart, geen opties binnen 1,5 m; na zijn ronde (in de test verkort) staat hij aan zijn bureau in 2C (`AtDesk`, bereikbaar), geen opties vanaf de deur, 4 opties binnen 1,5 m, hij blijft (`Engaged`) en draait naar de speler; beste optie: `Talking`, zijn reactiezin, de zoon weet nog van niets, mood `Happy` (lichten en bordje groen), "Finish", `Completed` met score 3; terug bij de zoon: zijn reactie en `Talking`, bordje en bord "Cared for"; eindscherm "3 / 3" met de feedback |
| `RunScenario03Poor` | Scenario 3, **slecht**: zelfde verloop met de slechtste optie (-2): de arts draait zich weg (`Idle`), mood `Tense`, de zoon reageert boos (`Angry`); eindscherm "-2 / 3" |
| `RunScenario04Good` | Scenario 4, **goed**: met de lift naar verdieping 1, vanuit de deur van 1B: geen opties, de vrouw zit (`Sitting`), de patiënt ligt op het bed (`Laying`, heupen boven het matras), de vitale functies schommelen, het kamerlicht is paars en gedimd; binnen bereik staat ze op, reikt naar de speler (`Talking`) en vraagt, 4 opties; beste optie: ze gaat weer zitten, mood `Somber`, licht blauw en niet meer gedimd; "Finish", `Completed`, score 3; eindscherm "3 / 3" |
| `RunScenario04Poor` | Scenario 4, **valse hoop** (-2): ze blijft staan (`Talking`), mood blijft `Distressed`; eindscherm "-2 / 3" |
| `RunScenario05Good` | Scenario 5, **gordijn en goed**: vanuit de gang niets (krant omhoog, gordijn open); in de deur komt Patient X roepend af (`Angry`, de zin uit de bron) en legt de buurman zijn krant neer, 2 keuzes; gordijn kiezen: geen opties zolang het schuift, daarna dicht; 4 opties; beste optie: Patient X rustig (`Idle`), de buurman blijft liggen en zwijgt, mood `Neutral`; "Finish", `Completed`, score 3 + 1; eindscherm "4 / 4" en "Talked in: Behind the privacy curtain" |
| `RunScenario05Fail` | Scenario 5, **open kamer en de diagnose hardop**: Patient X loopt naar de deur (`Angry`), de buurman staat overstuur op (`Sad`) met zijn zin, mood `Alarm` (rood knipperlicht en waarschuwingsgeluid); "Finish": uitkomst `FailedAnswer`, geen score, bordje "Not resolved", bord "Failed: not resolved" en "Failed: 1", de shift loopt verder; eindscherm "failed: not resolved" met de feedback |
| `RunScenario01Mood` | `Scenario01_PatientRoom`: na de fade hebben het hoofdlicht en het ambient licht de waarden van het Somber-profiel, en het Somber-geluid speelt |
| `RunEmotionModel` | `Scenario01_PatientRoom` met een kopie van Scenario 1 met testwaarden (het echte asset blijft ongewijzigd): `ScenarioStarted` zet Initial Emotion meteen (één `EmotionChanged`, dominant Sadness), 4 opties binnen bereik, laser + trigger kiest een optie, het target is initial + delta (geclampt), Current springt niet maar vloeit in ongeveer 1,5 s naar het target en geeft onderweg `EmotionChanged`; daarna met de hand: `Apply` clampt op 1 en op 0, alles 0 geeft geen dominante emotie, `SetImmediate` springt meteen; de Mood blijft Somber |
| `RunPlayerAvatar` | `Scenario01_PatientRoom`: precies één avatar (uit de rig), los van de rig, standaard onzichtbaar, hoogstens 3k driehoeken, geen lichten of schaduwen; `SetVisible(true)` toont hem en geeft het event; met de gesimuleerde HMD staat het lichaam onder het hoofd, rechtop, voeten op de vloer, gedraaid met de yaw van het hoofd, ook na lopen en draaien, en het eigen hoofd is weggeklapt; met `FollowHead` uit blijft hij staan en is zijn hoofd van op 2 m zichtbaar (screenshot `avatar-from-outside`); `SetVisible(false)` verbergt hem weer |
| `RunPovSwitch` | `Scenario01_PatientRoom`, met de **Y-knop van een gesimuleerde linkercontroller** (via de echte action `SwitchPov`): binnen bereik 4 opties; Y: de camera staat op de ogen van de patiënt (1,25 m, zijn kijkrichting), de avatar staat waar de speler stond, het lichaam van de patiënt en alle ballonnen zijn weg, lasers, locomotion en de CharacterController staan uit, de hint "Press Y to return" staat er; een snelle tweede druk wordt genegeerd; Y na de wachttijd: de rig staat **exact** op de oude pose, alles is terug, dezelfde 4 opties in dezelfde volgorde, geen keuze gemaakt; drie keer, ook een vierde wissel mag (geen limiet); een nieuw gesprek zet de teller op 0; `PovChanged` 6 keer, afwisselend. Screenshots: nurse view, patient view, de verpleegkundige door de ogen van de patiënt |
| `RunEmotionHud` | `Scenario01_PatientRoom`: precies één HUD, uit in de nurse view (ook als de emoties veranderen), alle 19 graphics tekenen bovenop (overlay-shaders); na Y (gesimuleerde linkercontroller): getoond (alpha 1) met de hint "Press Y to return", 1,60 m ver, 22° links van het midden, naar de camera gedraaid; de 4 getallen en balken komen overeen met de `EmotionHolder`, de dominante rij (Anger) is vet en fel, de andere gedimd; hoofdletters van de rijen 27 mm = 0,98°, kleinste tekst 0,68°; na `Apply` beweegt de balk mee tijdens het overvloeien en wordt Sadness dominant; bij een snelle draai van 60° naar links blijft de HUD minstens 12° links van het midden en komt hij terug op 22°; Y terug: uit. Screenshots: patient view met HUD |
| `RunScenario01PatientPov` | `Scenario01_PatientRoom` met de echte Scenario 1-data: Initial Emotion (vooral verdrietig), de scores ongewijzigd, en naar welke emotie elke optie leidt (beste: Joy, afwijzend: Anger, de andere twee: Sadness); de patiënt start op de Initial Emotion; beste optie met laser + trigger: emoties = initial + delta, Sadness daalt van 0,70 naar 0,35, Joy dominant, in de nurse view verandert de kamer niet; Y (gesimuleerde linkercontroller): de HUD toont Joy als dominant en de 4 getallen van de holder, de kamer toont Joy op volle sterkte met precies de Joy-effecten; Y terug: de kamer is exact zoals ervoor (alle getinte lichten, ambient, fog, post-processing), geen effecten, geen HUD, het gesprek staat nog open, de score is 3; daarna opnieuw met de afwijzende optie: Anger, het vuur brandt. Screenshots: patient view en een effect, per antwoord |
| `RunScenario01PatientPovShift` | `ShiftHospital`, taak 1 in kamer 1A: één POV controller; vanuit de lobby (gesprek al open) weigert Y ("too far from the patient"); met de lift naar 1A, beste optie, dezelfde checks als hierboven (HUD, Joy in de kamer, de zon en de lichten die tot in 1A schijnen exact terug); "Finish" sluit het gesprek en Y doet niets meer ("no conversation"); eindscherm "3 / 3" |
| `RunPrototype1` | `Prototype1` met de echte AI-server (zie sectie 20): briefing zonder gesprek (Y geweigerd); bij de patiënt start het AI-gesprek, vertrouwen en emotie volgen de openingsbeurt (laag vertrouwen, Sadness); Y: patient view met de vertrouwensmeter, regen binnen en plassen op de vloer; Joy: de planten staan op de vloer; Fear: donker; afronden: naar de dokter, de nabespreking opent; Opnieuw proberen: terug bij de patiënt, nieuw gesprek, 0 switches; Klaar: einde. Ook: handenvrij praten (een opgenomen zin tussen stiltes wordt vanzelf verstuurd en de AI hoort ze), het klembord start in de linkerhand, de oranje voortgangsbalk (zichtbaar, oranje, vol aan het einde), de plattegrond met oranje punten, het achtergrondgeluid (5 bronnen), Y werkt na meer dan 3 switches, de trust-aura per niveau en het dev-klembord (emotie, vertrouwen, *AI drives*, pagina's, Take en Put down). De spraak van de student zit niet in deze test |
| `RunCharacterVariations` | Zonder AI-server (sectie 36.2). Eerst in edit mode de opgeslagen `Prototype1`: taak 1 noemt `MrX_51`, Patiënt X draagt die variatie, is nog Liam's `PatientX_Scenario1` met zijn verband, ligt op het matras (laagste punt in de Laying-pose 0 tot 30 mm erboven) en Liam's prefab is ongewijzigd; de lobby: elk personage uit de lijst draagt zijn variatie op het juiste basismodel, met de voeten op de vloer (vergeleken met Liam's dokter), de drie vrouwelijke collega's zijn de nieuwe verpleegkundige en geen twee dragen dezelfde variatie. Dan in Play mode (`XRTest`): de nieuwe verpleegkundige (geldige Humanoid-avatar, Liam's controller, schaal 1, geen schaduwen, hoogstens 3k driehoeken, losse delen, texturen hoogstens 1024); elke variatie uit de catalogus op een vers exemplaar: kleuren per slot, delen uit, lengte, gewicht op de heupen, hoogstens 3k driehoeken zichtbaar; Idle (voeten op de vloer, armen omlaag), `Talking` (het lichaam beweegt, de handschoenen blijven op de handen), `Sitting` (het hoofd zakt), de heupschaal blijft onder de Animator; een liggende patiënt houdt zijn steunpunt; opnieuw toepassen en `Restore`; Liam's materialen ongewijzigd; geen extra garbage per frame (mediaan binnen 512 B van de meting zonder variaties). Screenshots met `-smokeTestScreenshots` |
| `RunPatientViewTest` | `PatientViewTest`: het testpaneel toont de status (emotie, view, of Y werkt); de knop Joy (laser + trigger) maakt Joy dominant; Y toont het in de patient view (HUD en kamer); de testbediening zet de patiënt daar op Anger (de kamer volgt) en op Neutral (alles 0); Y terug; de knop Restart herstart het gesprek (Initial Emotion, 0 switches) |
| `RunEmotionWorld` | `Scenario01_PatientRoom`: budget (volume met Color Adjustments en Vignette, geen Bloom; per emotie een profiel, effect-anchors en hoogstens 1 extra licht; deeltjessystemen hoogstens 200 deeltjes; geen schaduwen); **nurse view**: elke emotie dominant maken verandert niets (licht, ambient, fog, post-processing, volume, anchors); na Y (gesimuleerde linkercontroller), **patient view**, per emotie (Joy, Anger, Fear, Sadness via `SetImmediate`): volle sterkte, volume en post-processing aan, saturatie en kleurfilter van het profiel, kamerlicht maal het profiel, precies de eigen effecten aan, deeltjes spelen, eigen geluid speelt; wissel Sadness naar Joy: via neutraal, nooit twee emoties of twee extra lichten tegelijk, geen sprongen; een mood-verandering van het kamerlicht tijdens de patient view blijft behouden; Y terug: de kamer is exact zoals ervoor. Screenshots per emotie (naar het raam en de kamer) |

De shift-tests gebruiken **gesimuleerde XR-devices** (`XRSimulatedHMD` en `XRSimulatedController`, dezelfde devices
als de XR Interaction Simulator): de "headset" kijkt rond, de rechtercontroller richt de laser op de computer en de
ballonnen en drukt de trigger in. Zo gaat elke klik door de echte rig (Near-Far Interactor, XR UI Input Module). Enkel
het lopen wordt overgeslagen: de test verplaatst de XR Origin naar het liftpaneel, de deur en de patiënt. De liftrit
zelf gaat door de echte `LiftButton` en de `Teleportation Provider` van de rig; verplaatst het spel de XR Origin (de lift),
dan beweegt het gesimuleerde hoofd mee, zoals een echte headset. Bij een klik blijft de trigger minstens 0,2 s en 3 frames
ingedrukt (in batchmode kan één frame langer duren dan 0,2 s); had een klik geen effect, dan drukt de test nog één keer
en logt dat. Mislukt hij dan nog, dan logt de test welke colliders tussen de controller en het doel zitten en wat de
laser raakt.

**Starten:** via het menu **ProCommVR > Tests** in de editor, of in batchmode (zonder `-quit`):

```bash
Unity.exe -batchmode -projectPath <project> -logFile <log> \
  -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunShiftLoop
```

Optioneel `-smokeTestScreenshots <map>`: bewaart onderweg beelden van de camera van de speler (zonder `-nographics`):
de lobby, het shift-bord, elke aankomst met de lift, de deur van elke kamer, de patiënt van zij, de opties, de reactie en
het eindrapport; bij Scenario 2 de gang met de countdown, de locatiekeuze, de opties op de gekozen plek, de reactie,
het alarm met de brancard en het eindrapport; bij Scenario 3 de verpleegpost, de drukke arts, de deur van zijn bureau, de
opties, zijn reactie, de reactie van de zoon en het eindrapport; bij Scenario 4 de kamer vanuit de deur, de vrouw die
opstaat met de opties, haar reactie en het eindrapport; bij Scenario 5 de roepende patiënt met de keuzes, de opties, de
reactie, een overzicht van de kamer (bedden, gordijn, buurman) en het eindrapport.
Een test vervangt geen test op de Quest 3 zelf: performance, leesbaarheid in de headset en echte handbewegingen moet je
daar nog controleren.

## 14. Emotion model

**Wat:** wat de patiënt vanbinnen voelt, als vier waarden van 0 tot 1: Joy, Anger, Fear en Sadness. Het is de basis
voor de patient view (POV-switch, emotie-HUD en een kamer die op de emotie reageert: sectie 16 tot 18; gekoppeld aan Scenario 1 en kamer 1A
in de shift: sectie 12 "Taak 1"; snel testen: sectie 19). In de
nurse view verandert er niets: voor de verpleegkundige is het gewoon een woensdag, en dat verschil is net de bedoeling.
Los van het **Mood-systeem** (sectie 10): de mood is de sfeer van een kamer voor iedereen, de emotie is van de patiënt.
Geen van beide leest of verandert de andere.

**Klassen** (`Assets/_Project/Scripts/Emotions/`, namespace `ProCommVR.Emotions`):

| Klasse | Wat |
| --- | --- |
| `Emotion` | enum `Joy`, `Anger`, `Fear`, `Sadness` |
| `EmotionState` | serialiseerbare struct met de vier waarden. `Get(emotion)`, `With(emotion, value)`, `Add(delta)` (geclampt op 0..1), `Lerp(a, b, t)`, `Approximately`, en `Dominant` / `GetDominant(threshold)`: de sterkste emotie, of `null` als geen enkele de drempel haalt (standaard 0,15). Bij een gelijke stand wint de eerste in de enum. |
| `EmotionRangeAttribute` | tekent een `EmotionState`-veld als vier sliders: `[EmotionRange(0, 1)]` voor een toestand, `[EmotionRange(-1, 1)]` voor een delta, met `readOnly` om enkel te tonen. De drawer staat in `Editor/EmotionStateDrawer.cs`. |
| `EmotionHolder` | op de patiënt. **Target** is waar de emoties naartoe gaan, **Current** volgt in `Blend Seconds` (1,5 s, smoothstep), zodat effecten nooit springen. `EmotionChanged(previous, current)` gaat af telkens Current verandert, ook tijdens het overvloeien, zodat lezers niet hoeven te pollen. `Apply(delta)` telt bij het target op, `SetImmediate(state)` zet alles meteen. |

**Data** (geen code nodig):
- `Scenario` > **Initial Emotion**: wat de patiënt voelt bij de start van het gesprek.
- Elke optie > **Emotion Delta** (-1..1 per emotie): wat er na die keuze bij komt of af gaat.
- Alles staat standaard op 0: bestaande scenario's blijven werken zonder emotie. De emotie is enkel visuele feedback,
  de score verandert niet.

**Koppeling:** met een `ScenarioPresenter` in het veld *Presenter* zet de holder bij `ScenarioStarted` meteen de Initial
Emotion, en telt hij bij `OptionChosen` de Emotion Delta op. Dat zijn dezelfde events als bij `MoodController`; hun
signatuur is niet veranderd.

**Scenes:** `Scenario01SceneBuilder` zet een `EmotionHolder` op de root van de patiënt (naast de `NpcReactor`). In
`ShiftHospital` zit hij op de patiënt van kamer 1A (sectie 12, "Taak 1"). De waarden van Scenario 1 (een eerste gok, nog
te laten nakijken door iemand met zorgkennis):

| | Joy | Anger | Fear | Sadness | Dominant daarna |
| --- | --- | --- | --- | --- | --- |
| Initial Emotion | 0,05 | 0,25 | 0,20 | 0,70 | Sadness |
| Beste optie (3): erkent de teleurstelling | +0,55 | -0,10 | 0 | -0,35 | **Joy** (zon, planten) |
| Afwijzend (0): "There will be other birthdays" | -0,05 | +0,60 | 0 | +0,10 | **Anger** (vuur) |
| Valse hoop (-2) | +0,15 | +0,10 | +0,10 | 0 | Sadness (regen) |
| Passief (1): geeft het door | 0 | +0,15 | 0 | +0,15 | Sadness (regen) |

De beste en de afwijzende optie wijken af van het eerste voorstel (Joy +0,2, Sadness -0,25; Anger +0,3): daarmee bleef
Sadness na elke keuze dominant, en zou de speler nooit de zon of het vuur zien. Het korte opflakkeren van Joy bij valse
hoop is niet gebouwd (een delta is blijvend).

**Met de hand testen:** start `Scenario01_PatientRoom` in Play mode, selecteer de patiënt en sleep de **Target**-sliders
van de `EmotionHolder`; **Current** (grijs) volgt. Zo kan elk effect van de latere stappen apart getest worden.

**Uitbreiden:**
- Een lezer (HUD, licht, effecten) abonneert zich op `EmotionChanged` en gebruikt `Current` of `Dominant`.
- Een vijfde emotie: een waarde in de enum, een veld in `EmotionState` (ook in `Get`, `With`, `Add`, `Lerp`,
  `Approximately` en de lus in `GetDominant`), en een slider in de drawer. Bestaande assets krijgen de nieuwe waarde op 0.
- Waarden per scenario aanpassen: enkel in het `Scenario`-asset, in de inspector.

## 15. Player avatar

**Wat:** het lichaam van de speler, een verpleegkundige, enkel bedoeld om van buitenaf gezien te worden (in de patient
view, sectie 14). Vanuit het eigen hoofd zie je je eigen hoofd nooit.

**Model (sinds 2026-12-08, change `character-variations`, sectie 36.2):** de nieuwe chirurgische verpleegkundige
`Assets/_Project/Prefabs/Characters/NurseSurgical.prefab` (2.853 driehoeken met alle delen, Humanoid met Liam's 25 botten,
Liam's Animator Controller van `Nurse_Female_Scrubs`) met de variatie **`Nurse_NoCap_Blond`**: geen muts, geen
mondmasker en geen handschoenen (de patiënt ziet haar gezicht), blond haar en lichtblauwe kleren, 2.327 driehoeken
zichtbaar. Daarvoor was het Liam's `Nurse_Female_Scrubs` (531 driehoeken). Wij gebruiken een **prefab variant**,
`Assets/_Project/Prefabs/Player/PlayerAvatar_Nurse.prefab`, met de component `PlayerAvatar`, de variatie (als overrides:
materialen, delen uit) en zonder schaduwen of root motion. De prefab van de verpleegkundige blijft ongewijzigd.

**Gevolg voor Liam's `PerceivedNurse`:** de nieuwe verpleegkundige heeft geen blendshapes in het gezicht (een non-goal van
de change), dus geen `FaceController`. In de patient view van `Scenario01_PatientRoom`, `PatientViewTest` en
`ShiftHospital` wordt ze nog groter, kleiner, grijzer of donkerder en leunt ze, maar ze lacht of fronst niet meer. Liam's
`RunPatientPovPlus` faalt daarom op twee checks ("Joy: the nurse smiles", "Anger: ... stern"). In Prototype1 speelt dat
niet: daar is ze de witte figuur met de trust-aura.

**In de rig:** de avatar zit als kind `Player Avatar (Nurse)` in `XR Origin (ProCommVR).prefab`. Elke scene met de rig
heeft hem dus één keer, zonder iets per scene. Bij de start van de scene **koppelt hij zich los** van de rig (naar de
root van de scene), zodat hij kan blijven staan als de rig verhuist (de POV-switch).

**`PlayerAvatar`** (`Assets/_Project/Scripts/Player/`, namespace `ProCommVR.Player`):
- `SetVisible(bool)`, `IsVisible` en het event `VisibilityChanged(bool)`. Standaard onzichtbaar (nurse view). Onzichtbaar
  zet de renderers en de Animator uit, dus het kost dan niets. Het vinkje *Visible* in de inspector werkt in Play mode
  hetzelfde.
- `FollowHead` (standaard aan): elke frame (`LateUpdate`) staat het lichaam onder de XR-camera, 0,1 m achter de ogen,
  enkel gedraaid met de yaw van het hoofd, rechtop, met de voeten op de vloer van de XR Origin. Uit: de avatar blijft
  staan waar hij is.
- **Eigen hoofd verborgen:** het hoofd zit in dezelfde skinned mesh als het lichaam (bij de nieuwe verpleegkundige zijn
  haar, muts en masker aparte meshes, maar enkel aan `Head` gewogen), dus een aparte layer voor het hoofd kan niet. Daarom wordt het `Head`-bot naar schaal 0 gezet zolang de camera binnen *Hide Head
  Distance* (0,6 m) van het hoofd is: hoofd en haar klappen weg. Verder weg is het hoofd gewoon zichtbaar. Dit geldt
  voor alle camera's tegelijk; op de Quest is er maar één.

**Opnieuw opbouwen:** **ProCommVR > Setup > 8. Add Player Avatar to Rig** (of in batchmode
`-executeMethod ProCommVR.Editor.PlayerAvatarSetup.Run`) maakt de variant opnieuw en vervangt de avatar in de rig.
Meermaals draaien geeft geen dubbele avatar. Ook **2. Build XR Test Scene**, die de rig variant opnieuw maakt, zet de
avatar er weer in.

**Met de hand testen:** start een scene in Play mode, selecteer `Player Avatar (Nurse)` en vink *Visible* aan; loop rond
en kijk naar beneden: je ziet je lichaam, maar nooit je eigen hoofd. Vink *Follow Head* uit en loop weg: de
verpleegkundige blijft staan.

**Beperkingen:** vaste lengte van het model (niet geschaald naar de speler), geen armen die de controllers volgen,
geen loopanimatie.

**Uitbreiden:**
- Een andere look: verander `AvatarVariationId` in `Editor/PlayerAvatarSetup.cs` (een variatie van de nieuwe
  verpleegkundige uit de catalogus) of `SourceCharacterPath` (een ander model, Humanoid voor het `Head`-bot) en draai de
  setup opnieuw. Daarna `Scenario01_PatientRoom`, `PatientViewTest`, `ShiftHospital` en `Prototype1` opnieuw bouwen: hun
  builders hangen componenten aan de avatar, en een nieuwe avatar in de rig maakt die verwijzingen ongeldig.
- Armen of handen die de controllers volgen: later met IK (Animator IK of Animation Rigging), in een aparte stap.

## 16. POV switch

**Wat:** tijdens een gesprek wisselt de speler met **Y** (linkercontroller) tussen de nurse view en de patient view:
de camera springt naar de ogen van de patiënt, en de speler ziet de verpleegkundige (zijn eigen avatar, sectie 15) staan
waar hij stond. Nog zonder emotie-effecten (HUD en kamer komen in latere stappen).

**Input:** de action `SwitchPov` in de map *XRI Left Interaction* van onze kopie van de input actions, gebonden aan
`<XRController>{LeftHand}/{SecondaryButton}` (Y op de Quest-controller). De package-actions blijven ongewijzigd, trigger =
Select en grip = Activate ook. Toegevoegd door `Editor/PovSetup.cs` (**ProCommVR > Setup > 9. Add Switch POV Input
Action**, ook aangeroepen als `XRTestSceneBuilder` de input actions opnieuw maakt; meermaals draaien voegt hem één keer toe).

**Klassen** (`Assets/_Project/Scripts/Pov/`, namespace `ProCommVR.Pov`):

| Klasse | Wat |
| --- | --- |
| `PovSwitchSettings` | ScriptableObject (`Settings/Pov/PovSwitchSettings.asset`): `MaxSwitchesPerConversation` (0 = geen limiet, sinds 2026-11-22), `MinSecondsBetweenSwitches` (2), `FadeSeconds` (0,25), `MaxDistanceToPatient` (3,5 m). Tunen in het asset. |
| `PovController` | `PovMode { Nurse, Patient }`, `Mode`, event `PovChanged(PovMode)` (na de verplaatsing, terwijl het beeld nog zwart is), `TrySwitch()` en `WhyNot()` (waarom een wissel nu niet kan). Enkel de wissel **naar** de patiënt telt mee; terugkeren mag altijd. De wachttijd geldt in beide richtingen, dus een snelle dubbele druk wordt genegeerd. `ScenarioStarted` zet de teller op 0. Naar de patiënt kan enkel als het gesprek open is (`ScenarioPresenter.IsPlaying`, dus niet meer na "Finish" of het eindscherm) en de speler binnen `MaxDistanceToPatient` van de patiënt staat, op dezelfde verdieping (`ScenarioPresenter.IsPlayerNear`). Sluit het gesprek in de patient view, dan gaat hij vanzelf terug. |
| `PovAnchor` | op de NPC: `GetEyes(out position, out forward)`. Met een Humanoid-rig: het `Head`-bot (plus een kleine offset) en de kijkrichting van het lichaam, op het moment van de wissel (zittend, liggend of staand). Zonder rig (de placeholder in Scenario 1): het veld *Eyes*, een kind van het lichaam, dus het volgt de houding (`NpcReactor`). `SetBodyHidden(bool)` verbergt de renderers van het lichaam, en zet enkel terug aan wat aan stond. |
| `ScreenFade` | zwart vlak op 0,15 m voor de camera (eigen URP Unlit-materiaal `Materials/Pov/ScreenFade.mat`, transparant, overlay, geen collider); de renderer staat enkel aan tijdens een fade. |

**Naar de patiënt:** fade naar zwart, de avatar komt onder het hoofd en blijft staan (`FollowHead` uit,
`PlaceAtHead`, `SetVisible(true)`), de pose van de XR Origin wordt bewaard, locomotion providers, interactors (lasers) en
de CharacterController gaan uit, de rig draait en verschuift met `MatchOriginUpCameraForward` en
`MoveCameraToWorldLocation`, het lichaam van de patiënt en alle ballonnen (`ScenarioPresenter.BubblesHidden`) worden
verborgen, de hint "Press Y to return" (een niet-klikbare `DialogueBubble`) verschijnt voor de ogen, fade terug.
**Terug:** alles omgekeerd; de XR Origin komt exact op de bewaarde pose. Het gesprek verandert niet: dezelfde opties in
dezelfde volgorde, geen keuze, geen score.

**`ScenarioPresenter.BubblesHidden`** (nieuw): verbergt alle ballonnen (zin van de NPC, keuzes, "Finish"/"Try again") en
houdt de keuzes tegen; daarna komen ze terug zoals ze waren. Events en hun signaturen zijn niet veranderd.

**Scenes:** `Scenario01SceneBuilder` zet via `PovSetup.AddToScene` het anker op de patiënt (met een punt "POV Eyes" ter
hoogte van het vizier), de fade op de camera van de rig, de hint en de `POV Controller`. In `ShiftHospital` heeft enkel
kamer 1A het (sectie 12, "Taak 1").

**Met de hand testen:** start `Scenario01_PatientRoom`, stap naar de patiënt en druk Y (in de editor ook
`PovController.TrySwitch()` via een debug-knop of de XR Interaction Simulator). Met de patiënt in zijn beginhouding kijk
je uit het raam; draai je hoofd om de verpleegkundige te zien.

**Uitbreiden:**
- Een andere NPC: `PovSetup.AddToScene(presenter, body, origin)`; met een Humanoid-rig is geen *Eyes* nodig.
- Iets dat enkel in de patient view mag gebeuren (HUD, kamer-effecten): luister naar `PovChanged`.
- Andere limieten: enkel in `PovSwitchSettings.asset`.

## 17. Emotion HUD

**Wat:** een klein paneel met de vier emoties van de patiënt, **enkel in de patient view** (sectie 16). Header
"PATIENT VIEW", vier rijen (label, balk, getal 0 tot 100) in de kleuren Joy `#5FD0A4`, Anger `#F2784B`, Fear `#B79CF2`,
Sadness `#6FA8E8`, en onderaan de hint "Press Y to return" (dezelfde tekst als `PovSetup.HintText`). Het losse
hint-pilletje uit stap 3 is weg: de HUD toont de hint.

**`EmotionHud`** (`Assets/_Project/Scripts/Emotions/`):
- **Waarden:** abonneert zich op `EmotionHolder.EmotionChanged`. Dat event gaat elke frame af terwijl de emoties
  overvloeien (sectie 14), dus de balken bewegen vloeiend mee zonder polling. Getallen via `TMP_Text.SetText("{0}", ...)`,
  balken via de breedte van een `RectTransform`: geen allocaties per frame.
- **Dominant:** de rij van `EmotionHolder.Dominant` heeft een volle balk en een vet label; de andere rijen zijn gedimd
  (*Dimmed Alpha* 0,55). Geen dominante emotie (alles onder de drempel): alle rijen gedimd.
- **Tonen:** `PovChanged(Patient)` toont, `PovChanged(Nurse)` verbergt, met een fade van 0,2 s (`CanvasGroup`). Verborgen
  staat de Canvas uit.
- **Zacht volgen** (`LateUpdate`): 1,1 m voor de camera (was 1,6 m, dichter na de playtest van 2026-11-22), 22° naar links, 0,1 m onder ooghoogte, rechtop en naar de camera
  gedraaid; de yaw ijlt na (`SmoothDampAngle`, 0,25 s). **Nooit in het midden:** het paneel blijft altijd tussen 12° en
  40° links van het midden, ook bij een snelle draai. Het volgt de pitch van het hoofd niet (het blijft op ooghoogte).
- **Altijd bovenop:** een paneel op 1,6 m kan achter een muur vallen (de patiënt zit vlak bij de muur). Daarom tekent de
  HUD met ZTest Always: het paneel en de balken met de eigen shader `ProCommVR/UI Overlay` (`Assets/_Project/Shaders/`,
  een kopie van UI/Default), de tekst met TextMeshPro's `Mobile/Distance Field Overlay`. Materialen:
  `Materials/UI/HudOverlay.mat` en `HudOverlay_Text.mat`.

**Leesbaarheid:** hoofdletters van de rijen 27 mm op 1,6 m (ongeveer 1°), header en hint 19 mm (ongeveer 0,7°).
Berekend, en bekeken op screenshots; in de headset zelf nog na te kijken.

**Prefab en scene:** `Editor/EmotionHudSetup.cs` bouwt `Assets/_Project/Prefabs/UI/EmotionHud.prefab` in code (zoals de
ballonnen: world-space Canvas, 1 eenheid = 1 mm, de afgeronde `UISprite`), menu **ProCommVR > Setup > 10. Build Emotion
HUD Prefab**. `Scenario01SceneBuilder` zet hem in de scene, gekoppeld aan de `EmotionHolder` en de `PovController`.

**Met de hand testen:** start `Scenario01_PatientRoom`, druk Y bij de patiënt en sleep de Target-sliders van de
`EmotionHolder`: de balken volgen, de dominante rij licht op.

**Uitbreiden:**
- Kleuren, maten of lettergrootte: in `EmotionHudSetup` en de prefab opnieuw bouwen.
- Plaats en gedrag (afstand, hoek, naijlen, grenzen): in de inspector van `EmotionHud`.
- Een vijfde emotie: een rij in `EmotionHudSetup.Rows` (na de uitbreiding van `EmotionState`, sectie 14).

## 18. Emotion world effects

**Wat:** in de **patient view** (sectie 16) reageert de kamer op de dominante emotie van de patiënt (sectie 14). In de
**nurse view** ziet de kamer er exact uit zoals zonder dit systeem: voor de verpleegkundige is het gewoon woensdag.
Het verschil tussen de twee views is het punt van het spel.

| Emotie | Scherm (volume) | Licht | Effecten |
| --- | --- | --- | --- |
| Joy | iets groener en warmer, meer kleur, iets helderder | warmer en sterker, warm ambient | planten groeien bij het raam (op de vloer, op de vensterbank; in Prototype1 wilde planten en gras, sectie 36.4), warm zonlicht door het raam met stofjes |
| Anger | roodachtig, rode vignette die pulseert | rood-oranje | kleine vuurtjes op de stoel, de vensterbank en het nachtkastje (sinds sectie 40 met vlammen, vonken, rook en een brandvlek), een flikkerend vuurlicht |
| Fear | koud en grauw, sterke vignette, donkerder | licht en ambient bijna uit, zwarte fog | enkel een zaklamp op het hoofd (smalle kegel, zachte rand) verlicht de kamer |
| Sadness | blauwer en grijzer | grijsblauw en zwakker, grijze fog | regen over het raam, een paar druppels van het plafond |

**Klassen** (`Assets/_Project/Scripts/Emotions/`):

| Klasse | Rol |
| --- | --- |
| `EmotionWorldProfile` | ScriptableObject per emotie (`Settings/Emotions/EmotionWorld_<emotie>.asset`): kleurfilter, saturatie, exposure, vignette (sterkte, kleur, puls), tint en sterkte van het kamerlicht en het ambient licht, fog (aan, kleur, dichtheid), welke soorten effecten aan gaan, geluid (placeholder) en volume. Neutraal is "geen verandering" en heeft geen asset. |
| `PatientWorldController` | Luistert naar `EmotionHolder.EmotionChanged` en `PovController.PovChanged` en stuurt alles hieronder aan. |
| `EmotionEffectAnchor` | Een plek in de kamer met een effect (emotie, soort, inhoud). Gewicht 0 tot 1: bij 0 staat de inhoud uit (kost niets). Optioneel: *Grow* (schaalt van niets tot de gebouwde grootte, met wat wiegen), deeltjessystemen (emissie maal het gewicht), een licht (sterkte maal het gewicht, optioneel flikkeren). |

**Hoe het werkt:**
- **Sterkte:** in de patient view groeit het effect met de waarde van de dominante emotie: van de drempel (0,15) tot
  *Full Strength At* (0,6) gaat het van 0 tot vol. Het overvloeien duurt ongeveer 2 s (*Blend Seconds*, met easing).
- **Andere emotie:** de oude emotie vloeit eerst terug naar neutraal (twee keer zo snel), dan komt de nieuwe op. Zo is er
  nooit meer dan één emotie, en dus nooit meer dan één extra realtime licht, tegelijk actief.
- **Terug naar de nurse view:** `PovChanged(Nurse)` komt terwijl het beeld nog zwart is (sectie 16); de controller zet
  alles meteen terug. Er lekt dus niets in de nurse view.
- **Volume:** één globaal URP-volume ("Patient World (emotion effects)") met enkel Color Adjustments en Vignette
  (`Settings/Emotions/EmotionWorldVolume.asset`), **geen Bloom** (dat laat dingen gloeien, verschuift geen kleuren en is
  duur op de Quest). In Play mode werkt de controller op een kopie van het profiel, het asset blijft ongewijzigd.
  **Post-processing staat enkel aan op de camera zolang er een effect te zien is**: in de nurse view kost het niets.
- **Licht bovenop de mood:** de controller vermenigvuldigt de kleur en sterkte van de kamerlichten (*Room Lights*) en het
  ambient licht met het profiel. Het Mood-systeem (sectie 10) blijft ongewijzigd en mag die lichten blijven aanpassen:
  ziet de controller een andere waarde dan hij zelf schreef, dan is dat de nieuwe basis (apart voor kleur en sterkte).
  Bij het terugzetten krijgt elk licht zijn basis terug, tenzij iemand het intussen veranderde.
- **Fog:** enkel aan zolang een profiel met fog getoond wordt; daarna komen de oorspronkelijke instellingen terug.
- **Geluid:** één 2D-`AudioSource` op de controller speelt de loop van het profiel, met een volume maal het gewicht.

**Budget voor de Quest 3** (gecontroleerd door `RunEmotionWorld`): hoogstens 1 extra realtime licht tegelijk (zon, vuurlicht
of zaklamp; Sadness heeft er geen), geen schaduwen, deeltjessystemen met hoogstens 200 deeltjes (regen 200, vuur 60,
stofjes 40, druppels 10), een eenvoudige unlit deeltjes-shader (`ProCommVR/Particle`, werkt met single-pass instanced
stereo), geen schermvullende transparante lagen buiten het volume. De frame-kost op de Quest zelf is **nog niet gemeten**.
Ogen de kleurtinten op het toestel te zwak, dan zijn de lichten en de fog in het profiel de eerste uitwijk.

**Placeholder-geluiden:** `Assets/_Project/Audio/Placeholder/Emotion_<emotie>_Placeholder.wav`, gegenereerd (Joy: een
zacht akkoord, Anger: geknetter, Fear: een lage drone met hartslag, Sadness: regen). Mono, 22 kHz, loops van 4 s. Echte
audio komt later.

**Scene:** `Editor/EmotionWorldSetup.cs` maakt de profielen (enkel als ze ontbreken: getunede assets blijven behouden;
verwijder er een om de standaardwaarden terug te krijgen), het volume-profiel, de deeltjesmaterialen en de textuur, en
zet de controller in een scene (`AddToScene(holder, pov, roomLights)`). De effect-anchors zet een builder met
`AddPlant`, `AddSunBeam`, `AddFire`, `AddFireLight`, `AddFlashlight` (een kind van de XR-camera), `AddRain` en `AddDrips`,
nooit met de hand. In `Scenario01_PatientRoom` doet `Scenario01SceneBuilder.BuildEmotionEffects` dat rond het raam waar
de patiënt naar kijkt. Het raam van de kit heeft een gesloten rolgordijn in het model zelf; de regen valt daarom net voor
het raam, van boven tot op de vensterbank. Kamer 1A in de shift: `ShiftHospitalSceneBuilder.BuildPatientViewEffects`
(sectie 12, "Taak 1").

**Met de hand testen:** start `Scenario01_PatientRoom`, druk Y bij de patiënt en sleep de Target-sliders van de
`EmotionHolder`: de kamer volgt de dominante emotie; druk Y terug: de kamer is weer gewoon.
Sneller, ook op de Quest 3: de testscene `PatientViewTest` (sectie 19).

**Uitbreiden:**
- Kleuren, licht, fog of geluid van een emotie: in het `EmotionWorld_<emotie>.asset`, zonder code.
- Een nieuw effect in een kamer: een `Add*`-aanroep in de builder van die kamer; een nieuwe soort effect: een waarde in
  `EmotionEffectKind`, een `Add*`-methode in `EmotionWorldSetup` en de soort in de lijst *Effects* van het profiel.
- Een andere kamer: `EmotionWorldSetup.AddToScene` met de lichten van die kamer, en de anchors via de builder.

## 19. Testscene voor de patient view (`PatientViewTest`)

Om alle Patient POV-features snel na elkaar te testen, in de editor, via Quest Link of op de Quest 3 zelf, zonder telkens
het gesprek opnieuw te spelen. Het is de kamer van `Scenario01_PatientRoom` (zelfde builder, zelfde Scenario 1), met een
testpaneel op de linkermuur naast de startplek.

| Wat | Hoe |
| --- | --- |
| Emotie van de patiënt zetten | Knoppen Joy, Anger, Fear, Sadness, Neutral op het paneel (laser + trigger, in de nurse view); **A** (rechtercontroller) gaat naar de volgende emotie, ook in de patient view waar de lasers uit staan; toetsenbord 1 tot 4 en 0 |
| Gesprek herstarten | Knop Restart, **B** (rechtercontroller) of R: Initial Emotion en het aantal switches komen terug op de start |
| Status | Het paneel toont de dominante emotie met de vier waarden, de view, het aantal switches (geen limiet meer sinds 2026-11-22) en of Y nu werkt (en anders waarom) |

De gekozen emotie vloeit over zoals na een antwoord (`EmotionHolder.Apply`): de gekozen emotie op 0,8, de andere op 0,05;
Neutral zet alles op 0 (geen dominante emotie, de kamer blijft gewoon). Een antwoord kiezen werkt nog gewoon en telt zijn
delta op bij wat het paneel zette.

**Code:** `Scripts/Testing/PatientViewTestControls.cs` (runtime, enkel in deze scene), `Editor/PatientViewTestPanel.cs`
(het paneel). **Scene:** `Scenario01SceneBuilder.BuildPatientViewTestScene` (menu *ProCommVR > Setup > 11. Build Patient
View Test Scene*); de scene komt achteraan in de Build Settings, zodat een build nog altijd met de shift start. Voor een
headset-build met enkel de testscene: zet `PatientViewTest` tijdelijk bovenaan in de Build Settings (niet committen).

**Niet in de shift:** `ShiftHospital` en `Scenario01_PatientRoom` hebben geen testpaneel.

**Beperkingen:** A en B zijn met een eigen binding in de component gezet (`<XRController>{RightHand}/primaryButton` en
`secondaryButton`), niet in de XRI-input actions; nog niet op de Quest 3 gecontroleerd.

## 20. Prototype1: de AI-patiënt in Liam's U-afdeling (`Prototype1`)

Eén volledige loop met één patiënt, als basis voor de hele gameloop: de feedback van de playtest van 2026-11-22
(dokter als nabespreking, AI-gesprek, vertrouwensmeter, Liam's ziekenhuis en personage). Werkt **enkel in de editor of via
Quest Link**: Liam's AI-server (`Tools/AiServer`, Ollama, Whisper, Piper) draait op de laptop, niet op de Quest.

**Verloop** (`Scripts/AiTalk/PrototypeFlow.cs`):
1. **Briefing:** de speler start in de lobby aan de balie en start daar de shift (sinds 20.6; voordien in de linkergang voor
   de deur van kamer 1A). Boven de deur hangt een bord met de situatie. Sinds 30.6 is die deur bij de start dicht en gaat
   ze open met een knop ernaast (laser + trigger), net als de twee deuren van de briefingruimte.
2. **Gesprek:** binnen 2,6 m van de patiënt zegt die zijn openingszin (Liam's `AiNpc`, scenario `disappointed_patient`).
   **Gewoon praten** (Engels): de microfoon staat altijd aan, geen knop (zie *Handenvrij praten* hieronder). **Y** voor de
   patient view, **B** 1,2 s ingedrukt houden (F in de editor) om het gesprek zelf af te ronden. De AI-server rondt ook zelf af (opgelost of een
   kritieke fout).
3. **Naar de dokter:** fade, de speler staat in de briefingruimte voor de arts (`Doctor_Female`, bij het whiteboard). Die zegt
   een korte zin in een ballon en daarna opent Liam's nabespreking (`AiDebriefPanel`: score, rubric, betere zinnen).
4. **A: opnieuw proberen** brengt de speler terug naar de patiënt met een nieuw gesprek; **B: klaar** sluit het prototype af.

De teksten van de dokter, het bord en de hint staan in de inspector van `PrototypeFlow` en `Signs` (data, geen code).

**AI en de patient view** (`Scripts/AiTalk/AiPatientBridge.cs`, op de patiënt naast `AiNpc`):
- Implementeert `IPatientConversation` (nieuw, `Scripts/Scenarios/`), net als `ScenarioPresenter`. De `PovController` werkt met
  beide: het veld *Conversation Source* (de brug) of zoals vroeger *Presenter*. Y kan zolang het AI-gesprek loopt; een
  Sinds 2026-11-22 is er geen limiet meer op het aantal switches (*Max Switches Per Conversation* 0 = geen limiet).
- Na elke beurt: het emotie-label van de AI-server naar onze emoties (Happy: Joy, Angry: Anger, Worried en Surprised: Fear,
  Sad, Crying en Pain: Sadness; Neutral: geen dominante emotie), sterkte uit de spanning (of het vertrouwen bij Joy). Sinds
  20.2 geen extra drempels meer (vroeger: Neutral vanaf spanning 55 Sadness, vertrouwen vanaf 70 Joy). Alles aanpasbaar in de inspector. `EmotionHolder.SetTarget` (nieuw) laat het overvloeien.
- Het vertrouwen van de AI-server (0 tot 100) is de **reputatie** van de patiënt (`PatientReputation`, nieuw).
- De patiënt ligt in bed: zijn ogen kijken naar het voeteneinde (`PovAnchor` > *Look At*, nieuw).

**Vertrouwensmeter in de HUD:** onder de vier emoties "TRUST IN YOU" met een balk en een getal (rood onder 40, oranje,
groen vanaf 60). Enkel zichtbaar als de HUD een `PatientReputation` heeft (`EmotionHudSetup.AddToScene(..., reputation)`);
in de andere scenes blijft hij verborgen.

**Effecten in kamer 1A** (`Prototype1SceneBuilder.BuildEffects`): elk punt op de vloer gaat via een raycast op de vloer en
enkel waar geen meubel of muur staat (`EmotionWorldSetup.OnFloor`, nieuw), zodat niets zweeft.
- Joy: drie bosjes wilde planten en gras op de vloer (sinds 30.4, voordien Kenney-potplanten) en zonlicht door het raam.
- Anger: vuur op het nachtkastje, aan het voeteneinde en op de vloer (sinds 40 met vlammen, vonken, rook en een
  brandvlek, op het oppervlak eronder; het vuur op het bed staat in de hoek aan de kant van het nachtkastje en het licht
  hangt bij de vuurtjes).
- Fear: donkerder dan voor de playtest (profiel `EmotionWorld_Fear`: belichting -0,9, vignet 0,65, licht 0,01,
  ambient 0,02, mist 0,45), enkel de zaklamp op het hoofd.
- Sadness: **regen binnen** in de kamer (`EmotionWorldSetup.AddIndoorRain`, van net onder het plafond tot de vloer, met
  spatjes), **plassen** die groeien op de vloer (`AddPuddle`, materiaal `Materials/Emotions/Puddle.mat`) en druppels.

**De speler zoals de patiënt hem ziet** (`Scripts/Player/ReputationAura.cs`, gebouwd door `Editor/ReputationAuraSetup.cs`):
in de patient view is de speler een **blanco witte figuur** (`Materials/Player/AvatarWhite.mat` vervangt in Play mode alle
materialen van de avatar; de rig-prefab zelf blijft ongewijzigd) met een aura volgens het vertrouwen:

| Vertrouwen | Niveau | Effect |
| --- | --- | --- |
| 80 tot 100 | Radiant | stralend wit-gouden licht, lichtstralen, vleugels van licht die zachtjes klapperen |
| 60 tot 80 | Golden | iets donkerdere gouden aura, gouden deeltjes, warm licht op de figuur |
| 40 tot 60 | Neutral | niets |
| 20 tot 40 | Liquid | zwarte doorzichtige vloeistof die traag langs de figuur naar beneden loopt, plas op de vloer |
| 0 tot 20 | Abyss | zwarte golven die van boven het hoofd over de figuur naar beneden stromen, zwarte wolk en plas |

De grenzen 40 en 60 zijn die van `PatientReputation` (*Low* en *High Threshold*), dezelfde als de kleuren van de
meter, zodat meter en aura altijd overeenkomen; 20 en 80 staan in de inspector van de aura. De niveaus vloeien in 1,2 s in elkaar over, een niveau op gewicht 0 staat uit. De aura
staat naast de avatar (niet erin) en volgt hem; enkel zichtbaar zolang de avatar zichtbaar is (de patient view). De
vleugels zijn een mesh die bij het starten gegenereerd wordt (`ReputationAura.WingMesh`). Effecten met de bestaande
deeltjesmaterialen (`Particle_Additive`, `Particle_Alpha`), max. 180 deeltjes per systeem.

**Dev-klembord in de lobby** (`Scripts/Testing/DevClipboard.cs`, gebouwd door `Editor/DevClipboardSetup.cs`): Liam's
klembord op de balie van de staff station (in deze scene vervangen door een kopie, zijn prefab blijft ongewijzigd) met
een canvas en twee pagina's (knoppen `<` en `>`, laser + trigger):
- **Tasks:** een sjabloon voor de taken van de shift (tabel #, Task, Room, Status en Notes). De tekst staat in de
  inspector (*Tasks Text*), geen code.
- **Dev:** de emotie van de patiënt (Joy, Anger, Fear, Sadness, Neutral), een slider voor het vertrouwen (0 tot 100),
  *AI drives* en *Restart talk*, plus een status (emotie, wie emotie en vertrouwen bepaalt, gesprek, of Y werkt).
  Een waarde die je zelf zet blijft staan: de AI-beurten overschrijven ze niet meer (`AiPatientBridge.HoldEmotions`
  en `HoldTrust`) tot je op *AI drives* drukt.
- **Take / Put down:** het klembord zit **vanaf de start in de linkerhand** (*Start In Hand*); klikken met de rechterlaser.
  *Put down* legt het op de balie in de lobby, *Take* neemt het terug. In de patient view is het verborgen.

**Handenvrij praten** (`Scripts/AiTalk/VoiceActivityTalk.cs`): vervangt in Prototype1 Liam's push-to-talk (dat staat er nog,
maar uit). Feedback van de playtest van 2026-11-22: bij elke druk op de trigger hing het beeld even vast (`Microphone.Start`
blokkeert) en het begin van de zin ging verloren. Nu:
- De microfoon start één keer en blijft aan (de Quest-microfoon, anders de standaardmicrofoon).
- Spraakdetectie op luidheid: een stukje van 20 ms is spraak als het duidelijk luider is dan het achtergrondgeluid
  (dat wordt voortdurend gemeten; *Noise Factor* 3, *Min Level* 0,012). Na 0,15 s spraak begint een zin, na 0,9 s stilte
  wordt ze verstuurd naar de AI-server (`AiNpc.SendStudentAudio`), met 0,4 s van vóór de spraak (*Pre Roll*), zodat het
  eerste woord heel blijft. Korter dan 0,5 s spraak: genegeerd; langer dan 15 s: toch verstuurd.
- Terwijl de patiënt praat of de AI denkt, luistert de microfoon niet (geen echo van de patiënt), tot 0,4 s erna.
- Zolang de AI-server nog opstart (de eerste keer ongeveer 11 s), zegt de hint *The patient is getting ready (the AI is
  starting)*: dan wordt nog niets gehoord.
- M in de editor zet de microfoon aan of uit. Wat de microfoon doet (luistert, hoort je, denkt na) staat sinds 20.8 op
  de status bovenaan het zicht (`TalkStatusHud`), niet meer op de hint bij het bed.
- Alle waarden staan in de inspector. Test: `VoiceActivityTalk.Feed` voert opgenomen geluid in zonder microfoon.

**Einde op een zwart scherm** (`Scripts/AiTalk/EndingCard.cs`, `PrototypeFlow`): bij een kritieke fout of een geëscaleerd
gesprek eindigt het niet zomaar. Na de laatste zin van de patiënt gaat het beeld naar zwart met **CRITICAL ERROR** (rood, met
de titel en uitleg van de fout uit het scenario, via `AiTurn.critical`, nieuw veld) of **CONVERSATION ESCALATED** (oranje),
6 s lang; pas dan staat de speler bij de dokter. Sinds 20.6 gaat elk einde langs een zwart scherm, in het Engels. Later (als dit scenario goed zit): doorpraten na een kritieke fout, met
als gevolg in een volgende shift dat het vertrouwen helemaal wegvalt (keuze van Jalil, 2026-11-23).

**Casus op het klembord:** pagina *Case*: wie de patiënt is (Mr. X, 51), waarom hij moet blijven (intraveneuze
antibiotica, de arts beslist over ontslag), wat er vandaag speelt (de verjaardag) en de taak. Sinds 20.3 komt de tekst uit het
scenariobestand, met een GOAL-lijst en zonder de lijst van wat niet mag. Zelfde inhoud als Liam's patiëntenkaart (`Hospital/Data/Case_1A.asset`); tekst in de
inspector (*Case Text*). Het bord aan de deur vat de situatie samen en verwijst naar het klembord. Pagina's: Case, Tasks,
Dev.

**Geen gemengde signalen:** na een zin die vertrouwen kost (som van de labels negatief), mag de acteur geen *Happy* kiezen
(`Engine._lost_trust`): zijn gezicht en de vertrouwensmeter zeggen hetzelfde.

**Microfoon kiezen:** de Dev-pagina van het klembord toont de microfoon, het niveau (*HEARD* als het als spraak telt) en
*Next mic*. De keuze wordt onthouden. Geeft de gekozen microfoon 3 s helemaal geen geluid (bv. de Quest-microfoon terwijl
Quest Link de invoer naar een andere microfoon stuurt), dan schakelt `VoiceActivityTalk` vanzelf naar de volgende (niet
onthouden). Elke 10 s staat in de log hoe luid de microfoon was.

**Klembord met X:** **X** op de linkercontroller (C in de editor) neemt het klembord in de hand of legt het op de balie.

**Voortgangsbalk van het gesprek** (`Scripts/AiTalk/ConversationProgressBar.cs`): een oranje balk onderaan in het midden van
het beeld tijdens het gesprek. Ze vult als de patiënt kalmeert (het gemiddelde van vertrouwen naar 66 en spanning naar 36: de
voorwaarde van de laatste fase; een bereikte fase is een minimum: B2 een derde, B3 twee derde) en sneller als hij boos wordt (spanning naar 92 of vertrouwen naar 5: de escalatie). Tot 92% tot het gesprek
echt eindigt, dan vol. Sinds 20.1 leest de balk de doelen uit het scenario (`meta.progress`) en sinds 20.4 is hij verborgen
(*Show* uit): de patient view is de feedback.

**Langer gesprek en escalatie** (`Tools/AiServer/scenarios/disappointed_patient.json`, data):
- Een fase meer: B1 (teruggetrokken) naar B2 (opent zich, vertrouwen 38+) naar B3 (overweegt, vertrouwen 52+, een open
  vraag, samenvatting, uitleg of steun) naar END (vertrouwen 66+, spanning onder 36 en een concreet voorstel). Getest met de
  echte AI: een goed gesprek duurt nu 7 beurten (was ongeveer 3).
- `escalation` (nieuw, algemeen in `engine.py`): spanning 100 of vertrouwen 0: de patiënt zegt boos dat je moet gaan
  (fase ESCALATED) en het gesprek eindigt met `escalated` (nabespreking: "Gesprek geëscaleerd"). Gewone fouten
  (wegwuiven, valse belofte: +4 tot +10) hebben er een paar beurten voor nodig.
- `rules.unsafe_effect` (nieuw): beledigingen en dreigingen (door de AI als unsafe herkend) wegen zwaarder (spanning +30,
  vertrouwen -25) dan off-topic (+5). Getest: één grove zin ("Stop whining, nobody cares about your stupid party")
  beëindigt het gesprek meteen. Een eigen label voor grofheid (`rude_or_hostile`) is na de playtest van 2026-11-23 weer
  weg: het 4B-model gaf het ook aan gewone zinnen ("Right, alright man, listen."), wat het gesprek meteen beëindigde.
- De acteur weet nu hoe de laatste zin van de student viel (`Engine._felt`, uit de labels van die beurt): na een valse
  belofte of een wegwuivende zin bedankt hij niet meer warm, maar klinkt hij twijfelend of afstandelijk. Voordien daalde
  het vertrouwen terwijl hij vriendelijk antwoordde.
- Test zonder Unity: `Tools/AiServer/test_conversation_length.py` (speelt een goed en een grof gesprek in tekst).

**Plattegrond** (`Editor/WardMapAndAmbienceSetup.cs`): hangt in de gang onder, op de muur van de medicatiekamer, net links
van de ingang van de lobby. Sinds 2026-12-08 (change `ward-map-gps`, zie 30.5) getekend uit de data van de afdeling in de
kleuren van de HUD, met kamernummers, een legende, een live *You are here*-punt en een groen punt voor het doel van de shift.
Daarbij een kleine GPS bovenaan het zicht. De oude afbeelding `Art/Map/UWardFloorPlan.png` staat nog in de repo, maar
Prototype1 gebruikt ze niet meer.

**Achtergrondgeluid:** `Audio/Ambience/HospitalBabble_A/B/C.wav` (elk 60 s, 11 kHz, loopt rond), gemaakt met
`Tools/Ambience/make_babble.py`: twee Piper-stemmen van de AI-server (kristin en norman, op LibriVox-opnames), elk persoon
hoger of lager en sneller of trager, die dichterbij en verder weg wandelt (luider en stiller), met korte antwoorden en
stille momenten, gedempt en met galm, geen echt gesprek. Vijf stille 3D-bronnen (lobby 0,2 en 0,16, gangen 0,1 en 0,08),
elk met een andere clip en op een ander punt gestart (`AmbienceLoop`).

**Aanpassingen aan Liam's code:** `AiDebriefPanel` kreeg *Open On Conversation End* (in Prototype1 uit: het paneel opent pas
bij de dokter) en het event `Retried`. De rest van Liam's AI-code is ongewijzigd.

**Teleport:** Liam's lege markers `Hospital/Teleport/TeleportArea_*` voor de hal, de gangen, kamer 1A en de briefingruimte
krijgen een `TeleportationArea`.

**Beperkingen:** nog niet getest op de Quest 3 of via Quest Link (microfoon, knoppen, 72 fps). Geen muziek (komt nog). De
spraakdetectie is enkel getest met opgenomen spraak, nog niet met de echte Quest-microfoon in een lawaaierige ruimte. De AI-scenario's en de mapping naar emoties zijn nog
na te kijken door de inhoudsexpert.


### 20.1 Scoring: leerbaar en langer gesprek (2026-11-23, stap 1 van de nachtrun)

Nieuwe **optionele** regels in `Tools/AiServer/engine.py` (zonder het veld: het oude gedrag, getest met Liam's scenario's):

| Veld | Standaard | Wat |
| --- | --- | --- |
| `rules.max_labels_per_turn` | geen limiet | hoogstens zoveel labels per zin; eerst kritieke, dan labels die vertrouwen kosten, dan de rest (volgorde van de classifier). Eén lange zin kan zo niet alle goede labels tegelijk scoren, en een slecht label valt nooit weg voor een goed. |
| `phases[].min_turns` | 0 | de student blijft minstens zoveel beurten in die fase, ook als de voorwaarde al klopt (`Session.phase_turns`). |
| `labels[].drop_if_any` | geen | het label telt niet als een van die woorden in de zin staat (zelfde woordtest als `critical_requires_any`). |
| `labels[].upgrade_to` | geen | `{"label": ..., "if_any": [...]}`: het label wordt dat (ergere) label als een van die woorden gezegd is. Het 4B-model haalt `false_promise` en `false_discharge_promise` door elkaar. |

De sleutelwoordtest van kritieke labels zit nu samen met deze filters in `Engine._filter_labels` (zelfde gedrag als voordien).

De opening van `/session/start` heeft een nieuw veld **`meta`** (`Engine.scenario_meta`): `progress` (de fasen in volgorde, de
voorwaarde van de laatste fase, de escalatie en de som van `min_turns`), `case` en `guide` (stap 3). Liam's Unity-code negeert
het veld; `AiNpc.Meta` (nieuw) bewaart het. `ConversationProgressBar` leest zijn grenzen nu uit `meta.progress` in plaats van
vaste getallen in de inspector (die blijven enkel als terugval voor een oudere server) en vult niet verder dan het aandeel van
de beurten in `min_turns_total`.

`disappointed_patient.json`:
- Kleinere stappen per label (bv. `named_emotion` -6/+5, `asked_open_question` -3/+4), `max_labels_per_turn` 2 en
  `min_turns` 3 / 4 / 3 voor B1 / B2 / B3: een goed gesprek duurt minstens 10 beurten. Voorwaarden: B1 naar B2 spanning onder
  64 en vertrouwen 33+, B2 naar B3 spanning onder 54 en vertrouwen 45+, B3 naar END spanning onder 46 en vertrouwen 55+ met
  een concreet voorstel in die beurt.
- Nieuw label `gave_concrete_timeline` (-4/+5, uit `labels_common.json`) en het feit "only the doctor decides when I can go
  home, and the doctor comes by this evening". "The doctor will be here at four o'clock" is geen valse belofte meer
  (`false_promise` zegt nu uitdrukkelijk dat het niet over ontslag of het tijdstip van de arts gaat).
- `false_discharge_promise` kost nu echt (spanning +10, vertrouwen -15) vóór het gesprek op een zwart scherm eindigt. De
  sleutelwoorden zijn nauwer (geen los "go home" meer): de smoke test speelde de zin van de patiënt zelf af ("I just want to
  stay in bed and go home") en het model gaf die het kritieke label. `false_promise` met ontslagwoorden wordt via
  `upgrade_to` het kritieke label.
- **Geen wandelen meer:** een kleine stap is iets in bed (rechtop zitten, iets drinken, de benen strekken onder het laken,
  een kort telefoontje). `motivated_small_step`, `offered_alternative_connection` en `offered_support` hebben
  `drop_if_any` met walk, walking, stroll, corridor, hallway, "get out of bed": een wandelvoorstel scoort nooit. Ook de
  eindfase, de persona, de rubric en de feedback noemen geen wandeling meer.
- `jargon` zegt nu dat infection, antibiotics, drip en doctor gewone woorden zijn.

Getest met de echte AI (`test_conversation_length.py`, nu met verwachtingen en exitcode): het goede gesprek eindigt
`resolved` na 10 beurten, een grove zin escaleert, een vals ontslag beëindigt het gesprek en de meters bewegen eerst, een
wandelvoorstel scoort niet. Zonder AI: `tests/test_engine_rules.py` (nepmodel: standaardgedrag, limiet, `drop_if_any`,
`min_turns`, alle scenario's laden).

### 20.2 Eén regel voor "blij" (stap 2)

De AI-server beslist de emotie; `AiPatientBridge` vertaalt die enkel (Happy naar Joy, Sad naar Sadness...). De extra regels
in de brug (*Neutral Tension* 55: Neutral blijft Sadness; *Joy Trust* 70: vanaf vertrouwen 70 altijd Joy) zijn weg: ze lieten
het gezicht en de kamer iets anders zeggen dan de stem. De server laat enkel emoties toe die bij de band passen (in
`disappointed_patient` kan Happy alleen bij spanning onder 30) en nooit Happy na een zin die vertrouwen kostte: voor de acteur
was dat er al (`Engine._lost_trust`), nu ook voor vaste zinnen (een kritieke reactie of een reservezin, `Engine._finish`). De
reactie op een vals ontslag is niet meer "Thank you, thank you!" (Happy) maar twijfelend ("Home? For the party? Can you even
promise me that?", Surprised). Spanning en vertrouwen bepalen enkel nog hoe sterk de emotie is.

### 20.3 Leerbaar: Case en Guide op het klembord (stap 3)

Optionele secties in een scenariobestand (`Tools/AiServer/scenarios/<id>.json`), als data zodat elk scenario ze kan invullen:
- `case`: `{"title": ..., "lines": [...]}`: de briefing. Voor `disappointed_patient`: wie Mr. X is, waarom hij blijft
  (antibiotica via een infuus, enkel de arts beslist over ontslag, ze komt vanavond), de taak en een **GOAL**-lijst met
  richtingen (jezelf voorstellen, benoemen wat je ziet, open vragen, samenvatten, uitleggen waarom hij blijft, steun, een
  andere manier om bij de verjaardag te zijn, een kleine stap in bed). Geen lijst meer van wat niet mag, enkel: "Only the
  doctor can decide about discharge. Be careful with promises."
- `guide`: `[{"when", "title", "text"}]`: tips per toestand van de patiënt. De titel zegt wat je **in de patient view** ziet
  (regen en zwarte vloeistof, vuur, een donkere kamer, de pijl van het vertrouwen omhoog en goud, planten en zon); de
  verpleegkundige moet dus kijken (Y) om te weten welke tip geldt. Unity kiest de tip niet zelf.

De server stuurt ze in `meta` (opening) en via `GET /scenarios/{id}/meta` (nieuw, zonder sessie), zodat het klembord ze
al in de lobby toont. `Scripts/AiTalk/ScenarioBriefing.cs` (nieuw) haalt ze op (opnieuw elke 2 s tot de server klaar is) en
`AiTalkClient.GetScenarioMeta` (nieuw in Liam's client). `DevClipboard` toont ze op **Case** en **Guide** (nieuwe pagina,
tekst met *auto size*); pagina's nu Case, Guide, Tasks, Dev. Het klembord ververst in `Update` zodra de briefing nieuwe meta
heeft (een event bleek in de test niet aan te komen; navragen bij een volgende sessie). Het bord aan de deur is een korte,
praktische samenvatting en verwijst naar Case en Guide.

Liam's patiëntenkaart `Hospital/Data/Case_1A.asset`: in de beste keuze stond "a short walk together"; nu "help you sit up a
little and get you something to drink" (enkel tekst, zijn code en andere velden zijn ongewijzigd).

### 20.4 De patient view is de feedback (stap 4)

In de **nurse view** staat niets meer over hoe het gesprek loopt: de oranje balk (`ConversationProgressBar`) is verborgen
(*Show* uit; hij rekent nog wel voor de tests), de Dev-pagina van het klembord (emotie, vertrouwen, microfoon) bestaat enkel
in dev mode (sinds 20.7: Dev mode gekozen bij de start; in Regular mode zijn de pagina's Case, Guide, Tasks). Stem en gezicht van
de patiënt blijven (dat is realistisch). Enkel de **patient view** toont de emotie-HUD, de vertrouwensmeter, de effecten in
de kamer en de aura van de speler.

Wat de laatste zin deed (`EmotionHud`, *Show Last Change*, aan in Prototype1): naast **TRUST IN YOU** een groene ▲ of rode
▼ met het verschil (bv. "▼ -10"), en vóór het getal van de emotie van de laatste verandering een pijl omhoog of omlaag. De HUD
onthoudt de laatste verandering ook terwijl hij verborgen is, zodat de pijl na Y meteen zegt wat de vorige zin deed. De
pijlen komen uit de dynamische fallback-font (zonder glyph: + en -).

Zichtbaar binnen enkele seconden: de vertrouwensbalk volgt in 0,6 s, de emotie vloeit in 1,5 s over en de kamer in 2 s
(bestaande waarden). Nieuw:
- `ReputationAura` *Edge Strength* (in Prototype1 0,35, standaard 1 = zoals voordien): een niveau is zwakker aan de rand naast
  Neutral en sterker naarmate het vertrouwen dieper in dat niveau zit (`Depth`). Zo toont elke verandering van een paar
  punten zich in de aura, niet enkel een sprong van niveau (de niveaus liggen 20 punten uit elkaar).
- `AiPatientBridge` sterkte van de emotie van 0,2 tot 1 (was 0,4 tot 0,9) in Prototype1: de regen en de andere effecten
  worden duidelijk zwaarder of lichter met de spanning.

### 20.5 Tests (stap 5)

- `Tools/AiServer/tests/disappointed_patient.jsonl`: 24 zinnen met de verwachte labels (`expect`, `allow`, `forbid`,
  `unsafe`): de zin over de arts, een vals ontslag, wandelvoorstellen die niet mogen scoren, lege zinnen ("Can you hear me?"),
  empathie, een grove zin. `tests/run_label_tests.py` speelt ze met het echte model (elke zin de eerste beurt van een nieuwe
  sessie, dus met alle filters) en meldt welke fout zijn. Resultaat op 2026-11-23: 23/24. Fout: "Stop whining, nobody cares
  about your stupid party." als eerste zin krijgt `dismissive` + `invalidated_feeling` in plaats van `unsafe` (wel spanning
  +18, vertrouwen -18; in een gesprek na "Hi." herkende het model hem wel als unsafe).
- `tests/test_engine_rules.py`: de regels zonder model (nepmodel).
- `test_conversation_length.py`: goede, grove, vals-ontslag- en wandelgesprekken met het echte model, met verwachtingen.
- `PlayModeSmokeTest.RunPrototype1`: nurse view zonder balk, vertrouwen of emotie (en zonder Dev-pagina); de patient view
  toont ze, met de pijlen; Case en Guide komen uit het scenario; een getypt goed gesprek (`AiNpc.SendStudentText`, nieuw,
  via `/turn/text`, `AiTalkClient.SendText`) eindigt `resolved` na minstens 10 beurten (in de test: 10).

### 20.6 Gameloop rond één scenario (stap 6)

Minimaal, met wat al bestond (Liam's U-afdeling, `PrototypeFlow`, het klembord, de dokter en zijn nabespreking, het idee van
`ShiftStartButton`). Nieuw: `Scripts/AiTalk/AiShift.cs` en `AiShiftStartButton.cs`.

1. **Lobby:** de speler start aan de balie van de lobby (Liam's `StaffStation`), het klembord in de linkerhand opent op
   **Tasks**: "Task 1: Room 1A, Mr. X", status *Waiting* en een doel in één zin. Case en Guide (stap 3) volgen.
2. **Start:** laser + trigger op de computer op de balie (`AiShiftStartButton`, `XRSimpleInteractable`, zelfde idee als
   `ShiftStartButton`). Daarvoor loopt er niets: `PrototypeFlow` *Wait For Shift Start* (de patiënt praat niet, ook niet als je
   naast hem staat; er is geen timer).
3. **Na de start:** de taak staat op *In progress*, aan de deur van 1A hangt een oranje bord "TASK 1: Mr. X" en op de
   plattegrond staat "TASK 1" bij kamer 1A (`WardMapAndAmbienceSetup.AddMapNote`, nieuw; sinds 30.5 onder het groene doelpunt). Wandelen of teleporteren (bestaande
   teleport-zones).
4. **Gesprek:** start als de speler dicht bij de patiënt komt (zoals voordien). Y werkt zoals in stap 4.
5. **Einde** (opgelost, geëscaleerd, kritieke fout of zelf afgerond met B): **altijd** een zwart scherm met de reden
   (`EndingCard`): CONVERSATION FINISHED, CONVERSATION ENDED (3,5 s), CRITICAL ERROR of CONVERSATION ESCALATED (6 s). Daarna de
   dokter en de nabespreking. De titels zijn nu Engels (voordien KRITIEKE FOUT, GESPREK GEËSCALEERD).
6. **Na de nabespreking:** de taak wordt *Done* of *Failed* (kritieke fout, geëscaleerd) met de reden, op het klembord en in
   een kort **SHIFT REPORT** boven het paneel van de nabespreking (taak, status, score). Twee keuzes, de knoppen van Liam's
   paneel met een andere tekst (`AiDebriefPanel` *Retry Label* / *Done Label*, nieuw en optioneel): **Try again (A)** (nieuw
   gesprek, taak weer *In progress*) en **Finish shift (B)** (zwart eindscherm SHIFT FINISHED met de totale score en de taken).
7. **Data:** de taken staan in de inspector van `AiShift` (*Tasks*: scenario-id, kamer, titel, doel), één nu. De flow speelt
   enkel de eerste taak (één patiënt): meer kamers en patiënten zijn bewust niet gebouwd (zie `LATER.md`).

De score van een taak is die van de laatste poging; de totale score is de som over de taken.

Test: `RunPrototype1` loopt de hele lus door: lobby, niets voor de start (ook niet naast de patiënt), start, *In progress*,
deurbord en plattegrond, gesprek, zelf afronden (CONVERSATION ENDED, *Done*, rapport), Try again (*In progress*), een getypt
goed gesprek (CONVERSATION FINISHED, *Done*, score), Try again, kritieke fout (CRITICAL ERROR, *Failed*), Finish shift
(SHIFT FINISHED met de totale score).

### 20.7 Regular of Dev mode bij de start (2026-11-30, change `dev-mode-start-choice`)

Voor de game start kiest de speler **Regular mode** of **Dev mode**. Zo dient één build voor studenten en voor het team,
zonder de scene aan te passen. Nieuw: `Scripts/Session/` (namespace `ProCommVR.Session`).

| Component | Wat |
| --- | --- |
| `SessionMode` | Houdt de modus bij (`None`, `Regular`, `Dev`) en meldt de keuze (`Chosen`). Eén keer kiezen; de keuze blijft tot de game sluit, ook na Try again. Enkel in het geheugen (geen `PlayerPrefs`): elke nieuwe start vraagt opnieuw, zodat een student nooit in de Dev mode van de vorige speler start. |
| `SessionModeMenu` | Het paneel "Choose a mode" in de lobby, 0,7 m voor de startplek op 1,5 m hoogte (tussen de speler en de shift-computer). F1 = Regular, F2 = Dev in de editor. Verbergt zichzelf na de keuze. Titel, uitleg en knopteksten zijn velden in de inspector. |
| `SessionModeButton` | Eén knop van het paneel (`XRSimpleInteractable`, laser + trigger, het label kleurt blauw onder de laser), zoals `AiShiftStartButton`. |

- **Regular mode** is de ervaring voor de student: Case, Guide en Tasks, niets over vertrouwen of emoties in de nurse view.
- **Dev mode** voegt de **Dev-pagina** toe als laatste pagina van het klembord (`DevClipboard` luistert naar `Chosen`; de
  open pagina blijft open). Het klembord luistert van `Awake` tot `OnDestroy`, niet enkel zolang het actief is: het hangt
  aan de linkercontroller, en die staat uit zolang hij niet getrackt wordt (in batchmode altijd, op de Quest als de
  controller even wegvalt). Met `OnEnable`/`OnDisable` miste het de keuze. Verder verandert er niets: geen balk, geen HUD in de nurse view, zelfde scenario en score.
- **De computer weigert** zolang er geen modus is: `AiShiftStartButton` toont "Choose a mode first" (veld *Choose Mode
  Text*) en start de shift niet. `AiShift` en `PrototypeFlow` zijn niet veranderd.
- Zonder `SessionMode` in de scene (testscènes zoals `PatientViewTest`) beslist *Dev Mode* in de inspector van
  `DevClipboard` zoals voordien.
- Gebouwd door `Prototype1SceneBuilder` (`BuildModeMenu`), geplaatst vanuit de startplek, zonder vaste coördinaten.
- Tests die de shift starten, moeten eerst een modus kiezen (`SessionModeMenu.Choose`). Daarom kreeg Liam's
  `RunDebriefLive` (`Assets/Hospital/Editor/Debrief/Testing/PlayModeSmokeTest.Debrief.cs`) één regel die Regular kiest
  vóór `start.Press()`. Zijn andere tests starten de shift niet en zijn niet veranderd.

Tests: `RunPrototype1` (paneel bij de start, de computer weigert, Regular kiezen, geen Dev-pagina, Try again houdt de
modus) en `RunPrototype1DevMode` (zonder AI-server: paneel voor de speler zonder overlap, de computer weigert, Dev kiezen, 4 pagina's met Dev
laatst, een tweede keuze wordt geweigerd, de Anger-knop maakt de patiënt boos, geen balk of HUD in de nurse view, daarna
start de computer de shift; screenshots `prototype1-mode-panel` en `prototype1-clipboard-dev`).

### 20.8 Wie is aan de beurt: status bovenaan (2026-11-30, change `talk-status-hud`)

Met de open microfoon zag de student niet wanneer de patiënt luistert. Nu staat tijdens het gesprek bovenaan in het
midden van het zicht een klein paneel met een icoon en één woord. Nieuw in `Scripts/AiTalk/`: `TalkStatus.cs` en
`TalkStatusHud.cs`; gebouwd door `Editor/TalkStatusHudSetup.cs` (één regel in `Prototype1SceneBuilder`).

| Woord | Icoon | Wanneer (in deze volgorde) |
| --- | --- | --- |
| Speaking | blauwe ballon | de stem van de patiënt speelt (ook de korte pauze erna, als de microfoon nog niet luistert) |
| Getting ready | grijze ring die draait | het gesprek is nog niet geopend (de patiënt wacht op de AI-server, `Busy` staat dan al aan) |
| Thinking | drie grijze puntjes die pulsen | de zin is verstuurd, het antwoord is er nog niet |
| Microphone off | rode ring met streep | de microfoon staat uit |
| Hearing you | drie groene balkjes | de student praat |
| Listening | groene ring | de student mag praten |

- `TalkStatus.From(npcSpeaking, npcBusy, conversationStarted, micState)` beslist de toestand: één regel, leest Liam's
  `AiNpc` (`IsSpeaking`, `Busy`, `ConversationSeconds`) en `VoiceActivityTalk.Current`. Liam's code is niet veranderd.
- `TalkStatusHud`: world-space canvas (190 x 52 mm, 1,1 m ver, 18 graden boven het midden, volgt het hoofd met een
  kleine vertraging), met de overlay-materialen van de emotie-HUD zodat muren hem niet bedekken. De iconen zijn gemaakt
  uit twee ingebouwde sprites (`Knob`, `UISprite`): geen afbeeldingen, geen licentie. Een nieuwe toestand verschijnt pas
  als hij 0,15 s duurt (geen flikkeren). Woorden, kleuren, afstand en hoek zijn velden in de inspector.
- Zichtbaar zolang `PrototypeFlow` in *Talking* staat en het gesprek niet geëindigd is, in de nurse view en de patient
  view. Verborgen in de lobby, bij de dokter, tijdens de nabespreking en de herinneringen.
- Hij toont nooit vertrouwen, emotie of score: enkel wie aan de beurt is (spec `talk-status`).
- Het bord in kamer 1A (*Talk Hint*) toont enkel nog de tips. `PrototypeFlow` voegt de microfoonstatus er niet meer aan
  toe (zijn veld *Voice* is weg); `VoiceActivityTalk.StatusText` blijft voor de Dev-pagina.

Tests: `RunTalkStatusHud` (zonder AI-server: verborgen in de lobby, *Getting ready* bovenaan in het midden bij de
patiënt, blijft daar na 70 graden draaien, het bord zonder status; screenshot `talk-status-getting-ready`) en
`RunPrototype1` (met de AI-server: *Speaking* tijdens de openingszin, daarna *Listening* of *Microphone off* zonder
microfoon, *Thinking* na een verstuurde zin, zichtbaar in de patient view naast de emotie-HUD, verborgen bij de dokter).

## 21. Nabespreking bij de hoofddokter (Liam, `Assets/Hospital/Scripts/Debrief`)

In Prototype1 krijgt de student zijn feedback niet meer als rapport op een paneel, maar van de hoofddokter (Dr. Peeters,
`Doctor_Female`), aan de tafel van de briefingruimte, met zijn eigen gesprek als materiaal. **De score en de beoordeling
veranderen niet**: alles komt uit de bestaande resultaten van de AI-server (`AiDebrief`) en de beurten van het gesprek.
Namespace `ProCommVR.Hospital.Debrief`, editor-code in `Assets/Hospital/Editor/Debrief`, data in `Assets/Hospital/Data/Debrief`.

**Verloop** (de volgorde van de stappen is data, `DebriefScript.Steps`):
1. **Pieper** (`PagerCue`): als het gesprek eindigt piept een pieper in de linkerhand, trilt 3 keer (0,1 s) en toont
   "Dr. Peeters / Briefing room", binnen de 2 s die `PrototypeFlow` wacht. Tijdens de fade zachte voetstappen (2D).
2. **Begroeting:** zodra de speler na het zwarte scherm bij de dokter staat, begroet ze hem met haar stem. De ballon van
   `PrototypeFlow` wordt verborgen (ze spreekt zelf). Fade: de speler staat aan de tafel (kant tegenover het whiteboard),
   de dokter aan de overkant, links van het bord.
3. **Reflectievraag:** vier objecten op tafel (regenwolkje Sadness, vlammetje Anger, zaklamp Fear, bloempje Joy, met
   label). "How do you think Mr. X felt when you left his room?" Kiezen met laser + trigger, zonder tijdslimiet.
4. **Onthulling:** het object van wat hij **het meest** voelde over het hele gesprek (v2: `felt_emotion` van de server,
   anders geteld over de opgenomen beurten; niet enkel de emotie na de laatste beurt) gloeit, ze wijst ernaar en zegt de
   zin voor (gekozen, echt), bv. "You picked anger. He was mostly sad."
5. **Emotielijn** (`EmotionTimeline`): per opgenomen beurt (max. 8) een object op tafel, links naar rechts, op een paaltje
   waarvan de hoogte het vertrouwen is (0..100 = 2..25 cm), met een lijn over de toppen. Belangrijke momenten een gele ring,
   de kritieke fout een rode. Wijzen (hover) toont "You: '...'" (wat de student zei).
6. **Feedback:** max. 3 punten (data): de kritieke fout, het item met de laagste score, het item met de hoogste score als
   lof. Per punt een korte inleiding, de Engelse feedback van de server (`feedback_en`), een plakbriefje op het whiteboard
   (rood kritiek, geel werkpunt, groen goed, max. 8 woorden) waar ze naar wijst, en één keer de betere zin (ook op het briefje).
7. **Herinnering** (`MemoryReplay`): het belangrijkste moment (de kritieke fout, anders het sleutelmoment met het laagste
   vertrouwen) speelt terug in de echte kamer 1A: grijs (één extra globaal Volume: Color Adjustments saturatie -80, warme
   tint, Vignette 0,35; geen Bloom of DoF), de klok stil, een witte figuur (`AvatarWhite.mat`) waar de student stond,
   zijn **eigen opgenomen stem** uit de figuur, dan het echte antwoord van de patiënt met het gezicht van toen. "Look at his
   face. What did he hear?", de betere zin, en zijn gezicht wordt zachter (enkel gezicht en `EmotionHolder`, geen nieuwe
   AI-beurt). Daarna wordt alles hersteld (Volume, emotie, gezicht, klok, dokter). B slaat de herinnering over.
8. **Gevolg** (`ConsequenceCard`, "Saturday, 3 pm"): een kaartje op het bord, gekozen uit de bestaande resultaten: Good
   (geen kritieke fout en minstens 70% van de max: videogesprek met de kleindochter, haar stem), Critical (een lege stoel
   naast de taart, de dokter zegt één rustige zin), Mixed (de verjaardagskaart nog dicht). Max. 10 s, B slaat over.
9. **Bord:** pas nu de score, als stempel op een patiëntendossier op tafel ("12 / 18"; v2: max 18, met de items 8
   "Built his trust" en 9 "Lifted his mood"). Een slotzin per uitkomst.
   Het shift report van `AiShift` (met de score) blijft zoals in 20.6 meteen zichtbaar, want `RunPrototype1` verwacht het;
   wil Jalil de score pas op het einde, sleep dan "Shift Report" in *Hide Until Board* van de regisseur. "Pick any moment on the table": een object kiezen speelt die herinnering.
10. **Keuze:** twee ballonnen (laser) of A: *Try again* / B: *Finish shift*. Ze zegt haar zin en het paneel geeft zoals
    altijd `Retried` of `Closed`, dus `PrototypeFlow` en `AiShift` werken ongewijzigd.

A slaat een zin van de dokter over. Alle zinnen hebben een ondertitel (de bestaande `DialogueBubble`).

**Hoe het inhaakt zonder Jalils code te veranderen:**
- `AiDebriefPanel` (Liam) kreeg **Doctor Led** (+ `DebriefDirector`). Aan: `Open()` vraagt de nabespreking zoals altijd,
  toont geen paneel en geeft het resultaat aan de regisseur; als die klaar is, roept het paneel zijn eigen `Retry()` /
  `Done()`. Komt `Retry()` / `Done()` van buiten (een test), dan stopt de dokter en wordt alles opgeruimd. Lukt de
  aanvraag niet, dan toont het paneel de fout met zijn knoppen (terugval). Uit: het oude paneel, nu in het Engels.
  `BeginDoctorLed(IDebriefSource)` start de dokter met een andere bron (tests, later de knoppenversie).
- In `Prototype1SceneBuilder` staat **één regel**: `DebriefSetup.AddToScene(prototype)`. Die zet de hoofddokter (prefab
  variant `Assets/Hospital/Prefabs/Debrief/HeadDoctor.prefab` van `Doctor_Female` met `DoctorSpeaker` en `DoctorPointer`,
  het origineel blijft ongewijzigd) op de plek van `Doctor_Female`, een `ConversationRecorder` op de patiënt, de pieper
  op de linkercontroller en de regisseur met zijn plekken. Tafel en whiteboard worden gevonden op naam en bounds
  (`BriefingRoom/Furniture/Table`, `Whiteboard/Board`), niet met vaste coördinaten.
- Liam's `AiNpc` kreeg de events `StudentAudioSent` (de wav van de student vlak voor het versturen) en
  `ConversationStarting`, `PlayReplay(clip)` (eigen clip op zijn stem, de mond beweegt mee) en getters voor gezicht,
  kijkrichting en stem. `AiTalkData`: `feedback_en`, `evidence_turn`, `title_en`, `feedback_en` (kritiek).

**Data:**
- `ConversationRecorder` (op de patiënt) bewaart per beurt: wat de student zei (tekst en eigen opname), het antwoord
  (tekst en stem), het emotielabel van de AI, onze emotie na de beurt (het target van de `EmotionHolder`, één frame na
  `TurnApplied`), vertrouwen, spanning en de pose van het hoofd ten opzichte van de patiënt. Enkel in het geheugen, max. 8
  beurten (de 3 grootste veranderingen van de spanning blijven), gewist (met `Destroy` van de clips) bij een nieuw gesprek.
- `DebriefData.Build(AiDebrief, beurten, eindemotie)`: sleutelmomenten op `turn_index` gekoppeld aan de beurten, de
  kritieke fout eerst, de items met Engelse feedback (Nederlands enkel als de server nog geen `feedback_en` heeft), de
  emotielijn, de uitkomst. `IDebriefSource` met `AiDebriefSource`, `FixedDebriefSource` (tests) en
  `ScenarioDebriefSource` (de knoppenversie, nog nergens ingebouwd).
- `DebriefScript_Scenario1.asset`: alle zinnen van de dokter met clip, de volgorde van de stappen, max. punten, de
  briefjes per rubric-item, kleuren, waar het gezicht naartoe gaat bij de betere zin, het gevolg-kaartje.
  `DebriefVoiceLibrary_Scenario1.asset`: de stem voor de feedback van de server per item en score (`s1_item2_score0`), de
  betere zinnen (`s1_item2_better`) en de kritieke fout. Komt de tekst van de server niet overeen met de opgenomen tekst
  (scenario aangepast, clips niet opnieuw gemaakt), dan toont de dokter de nieuwe tekst zonder de oude clip.

**Tekst en stem aanpassen** (geen code):
1. Zinnen van de dokter: `Assets/Hospital/Data/Debrief/DebriefLines_Scenario1.json`. Feedback per item:
   `Tools/AiServer/scenarios/disappointed_patient.json` (`feedback_en`, `critical_feedback_en`; de Nederlandse velden en
   de scores blijven zoals ze waren).
2. `Tools/AiServer/.venv/Scripts/python.exe tools/gen_doctor_lines.py` (vanuit `Tools/AiServer`): Piper-stem
   `en_US-kristin-medium` (anders dan de patiënt, `norman`), 16 kHz, naar `Assets/Hospital/Audio/Debrief/Doctor/<key>.wav`,
   plus de pieper, de voetstappen en de kleindochter (`amy`, hoger). Er wordt niets live gegenereerd tijdens de nabespreking.
3. Unity: **ProCommVR > Liam > Debrief > Import Doctor Lines** (of opnieuw Prototype1 bouwen).
   De plaatjes van het gevolg: `tools/gen_consequence_images.py` (vlakke illustraties, 512x512, ASTC op Android).

**Een ander scenario:** een eigen `DebriefLines_<n>.json` (prefix, briefjes per item) en clips; `feedback_en` in dat
scenario-JSON; een `DebriefScript` per scenario aan de regisseur geven. **Een stap toevoegen:** een waarde in
`DebriefStepKind` en een methode in `DebriefDirector.Step`; de volgorde staat in de JSON.

**Quest-budget:** geen extra camera of render texture (de herinnering gebruikt de echte kamer 1A), geen realtime schaduwen,
geen extra lichten, geen deeltjes; de objecten zijn primitieven in één gedeeld materiaal (`DebriefProp.mat`, Simple Lit)
met kleur per renderer (`MaterialPropertyBlock`); geen allocaties per frame in de eigen code (de mond leest in een vaste
buffer). Post-processing staat enkel aan tijdens de herinnering (zoals in de patient view).

**Testscene:** **ProCommVR > Liam > Debrief > Build Doctor Test Scene** (`Assets/Scenes/liam_debrief_doctor_test.unity`):
de dokter voor een whiteboard, elke zin afspelen met P / Enter / N of de ballonnen.

**Tests:**
- EditMode `ProCommVR.Hospital.Debrief.Tests` (10): koppeling op `turn_index`, kritieke fout eerst, max. 8 beurten,
  wissen, Engelse feedback en ongewijzigde scores, emotielijn, uitkomst, elke zin heeft een clip, tekst gewijzigd = geen clip.
- Play mode (eigen launcher in `Assets/Hospital/Editor/Debrief/Testing`, Jalils bestanden ongewijzigd):
  `RunDebriefDoctor` (testscene: 69 zinnen spelen, mond, ondertitel, A slaat over, wijzen), `RunDebriefReflection`,
  `RunDebriefFeedback` en `RunMemoryReplay` (Prototype1 met een nep-gesprek, geen AI-server nodig: laser + trigger op de
  objecten, onthulling, emotielijn met vormen en hoogtes, hover, 3 briefjes, herinnering in 1A met figuur, eigen stem,
  emotie van toen en volledig herstel, gevolg, stempel = score, herinnering op aanvraag, Try again wist de recorder, Finish),
  `RunDebriefLive` (met de AI-server: 3 gesproken beurten, pieper, echte nabespreking, stempel = score van de server).

**Nog niet / later:**
- De patient view in de herinnering (Y) vraagt dat `PovController` (Jalil) kan wisselen zonder open gesprek.
- De knoppenversie (`Scenario01_PatientRoom`, shift): `ScenarioDebriefSource` bestaat; er is nog een plek voor de dokter
  nodig en een manier om `ResultsScreen` over te slaan. Beslissing van Jalil.
- Niet getest op de Quest 3 of via Quest Link (72 fps, leesbaarheid in de headset, de eigen stem via de echte microfoon).
  De GC-meting in de editor zegt weinig (de editor zelf alloceert); profileer op een development build.
- De Engelse feedback en de zinnen van de dokter moeten nog nagelezen worden (docent verpleegkunde).
### 21.1 Scenario 1 in één scene: de man met het geïnfecteerde been (Liam, 2026-11-23)

Prototype1 is nu de plek voor scenario 1: de U-afdeling, het AI-gesprek met open microfoon (`VoiceActivityTalk`, geen
push-to-talk), de patient view (Y) met Patient POV plus (sectie 22) en de nabespreking bij de hoofddokter (sectie 21).
De ene regel in `Prototype1SceneBuilder` roept nu `LiamPrototype1Setup.AddToScene(prototype)` aan
(`Assets/Hospital/Editor/Prototype1/`), die drie dingen doet:
1. **Patient X is de man met het verband** (`PatientX_Scenario1`, prefab variant van `Patient_Male_Old`) in plaats van
   `Patient_Male`: zelfde plek en houding (Laying). `SwapCharacter` kopieert de componenten die de builders op de patiënt
   zetten (AiNpc, EmotionHolder, PatientReputation, AiPatientBridge, PovAnchor, CharacterPose) en zet elke verwijzing in de
   scene om naar het nieuwe personage (botten via het humanoid-skelet). Liam's U-afdeling op schijf blijft ongewijzigd.
2. **Patient POV plus in kamer 1A** (`PatientPovSetup.AddToWardRoom`): het gezicht en de blik volgen dezelfde
   `EmotionHolder` als de kamer (`AiNpc` *Face Follows Emotions* aan: de AI-beurt zet de emotie, de emotie het gezicht),
   de kaart, foto en ballon van de kleindochter, de feestklok, hartslag, gedempt geluid en de innerlijke stem. Zonder
   `PerceivedNurse`: in Prototype1 is de speler in de patient view Jalils witte figuur met de trust-aura.
3. **De nabespreking** (`DebriefSetup`).

De v2-fixes uit de playtest (vertrouwen en stemming in de score, de vraag "wat voelde hij?" over het hele gesprek,
doorverwijzen naar de dokter is geen vals ontslag, onzekere transcriptie, de naam van de student, de kaart dicht) staan
in `docs/v2_playtest_fixes.md` en in de specs `ai-conversation`, `doctor-debrief` en `disappointed-patient`.

Test: `RunScenario1Patient` (Prototype1, zonder AI-server): de man met het verband ligt in bed, alle componenten en
verwijzingen zijn mee, verdriet en boosheid in de kamer staan ook op zijn gezicht, de kaart, foto en ballon staan er.

## 22. Patient POV plus (Liam)

**Wat:** bouwt verder op de patient view van Jalil (sectie 14 tot 19). Eén `EmotionHolder` per patiënt blijft de enige
bron van waarheid: de verpleegkundige ziet de emotie op het **gezicht** van de patiënt, en in de patient view tonen de
kamer, de HUD, het **geluid**, de **verhaal-objecten** en de manier waarop de **verpleegkundige eruitziet** dezelfde emotie.
In de nurse view ziet de kamer er gewoon uit (enkel het gezicht en de blik van de patiënt verraden wat hij voelt).
Jalils runtime-scripts, events en assets zijn niet veranderd.

**Patiënt (Scenario 1):** de capsule is vervangen door Liam's `Patient_Male_Old` (prefab variant
`Assets/Hospital/Prefabs/PatientPov/PatientX_Scenario1.prefab`, met een verband rond het rechteronderbeen: het geïnfecteerde
been). Hij zit op de rand van het bed (animatie `Sitting`, root 0,45 m onder de matras) en kijkt naar het raam. De drie
poses van de `NpcReactor` draaien hem enkel op de bedrand (naar de verpleegkundige, naar het hoofdeinde, naar het raam);
zijn hoofd (`HeadLookAt`) doet de rest. De `PovAnchor` gebruikt nu zijn `Head`-bot (geen "POV Eyes" meer).
Kamer 1A in de shift gebruikt nog `Patient_Male` (zie "Open punten").

| Component (`Assets/Hospital/Scripts/PatientPov/`) | Wat |
| --- | --- |
| `EmotionFaceDriver` | Op de patiënt. Luistert naar `EmotionChanged` en zet een **mix** van uitdrukkingen (`FaceController.SetMix`): Joy = Happy, Anger = Angry, Fear = Worried, Sadness = Sad; boven Sadness 0,75 vloeit Sad over in Crying (tranen via `TearDrops`). Sterkte per emotie = smoothstep van de drempel (0,15) tot *Full Strength At* van de `PatientWorldController` (0,6, één keer gelezen): het gezicht is "vol" precies wanneer de kamer vol reageert. Blik (`HeadLookAt`): verdrietig naar het raam en omlaag, boos staart naar de verpleegkundige, bang kijkt af en toe snel naar de deur, blij kijkt naar de verpleegkundige. Zet `FaceFromAnimator` uit zolang hij actief is. In de patient view verbergt hij zijn tranen (de camera zit in zijn hoofd). |
| `PerceivedNurse` | Op de avatar van de speler (scene-kant, Jalils prefab blijft ongewijzigd). Enkel in de patient view: boos = streng gezicht, x1,08 en licht voorover; bang = donker en grauw, x1,05 (enkel duidelijk in de zaklamp); verdrietig = grijsblauw, x0,95; blij = warm, glimlach. Kleuren via `MaterialPropertyBlock` per materiaal (geen nieuwe materialen). Terug in de nurse view: schaal, pose, kleur en gezicht meteen terug. |
| `StoryProps` | De kleindochter: een verjaardagskaart (v2, `BirthdayCard`: dicht op het nachtkastje, gaat open als de student een videogesprek of een kleine stap voorstelt of het gesprek goed eindigt, Try again sluit ze weer; vooraan "HAPPY BIRTHDAY", binnenin "Grandpa, come to my party! Saturday 3 pm. Love, Emma"), een foto (getekend kind met feesthoedje, geen echte foto) en een ballon. In de nurse view staan ze er gewoon. Patient view: boos verfrommelt de kaart; blij maakt de foto helderder en laat de ballon stijgen en wiegen; verdriet maakt de foto grijs (boven Sadness 0,8 valt hij plat) en laat de ballon leeglopen en wegdrijven; bij angst zie je ze enkel in de zaklamp. |
| `StoryClock` | Liam's `Wall_Clock` met `WallClock`. Nurse view: de echte tijd. Patient view: 2:40 pm (feestje om 3 pm); verdriet laat de tijd kruipen (x0,2), angst en boosheid laten hem jagen (x2,5) met luid tikken. |
| `HeartbeatFeedback` | Patient view, Fear of Anger dominant: hartslag in de oren (2D) en een korte puls in beide controllers op elke slag, 70 bpm aan de drempel tot 120 bpm op volle sterkte. |
| `MuffledWorld` | Patient view, Sadness dominant: een `AudioLowPassFilter` op de geluidsbronnen in de buurt (22000 Hz naar 900 Hz, logaritmisch), niet op de eigen geluiden van de patiënt en niet op het emotiegeluid van de kamer. Het project heeft geen AudioMixer. |
| `InnerVoice` | Bij het binnenstappen (`PovChanged(Patient)`, na de fade) fluistert de patiënt één gedachte voor zijn dominante emotie, met een cursieve ondertitel onder de HUD. Elke gedachte hoogstens één keer per gesprek. |
| `PatientPovDebugLabel` | Enkel in `PatientViewTest`: een regel onder het testpaneel, bv. "Face: Sad 72% / World: Sadness 72%". |
| `PatientPovMath` | Gedeelde regels (sterkte, drempels, overvloeien zoals de kamer: eerst terug naar neutraal, dan de nieuwe emotie, ongeveer 2 s). |

`FaceController` (Liam) kreeg `SetMix(float[] weights, blendTime)`, `ClearMix`, `DominantExpression` en `GetMixWeight`;
`SetExpression` werkt zoals voorheen. `TearDrops.Hidden` en `WallClock.UseDeviceTime` zijn nieuw.

**Data om af te stemmen** (`Assets/Hospital/Data/PatientPov/`, worden enkel aangemaakt als ze ontbreken):
`EmotionFaceMapping` (uitdrukking per emotie, huilgrens, blik), `PerceivedNurseProfile` (per emotie: gezicht, schaal,
voorover leunen, tint, grauwheid), `ScenarioOneStoryProps` (teksten, plaatsen, verfrommelen, omvallen, ballon, klok),
`InnerVoiceLines` (tekst, clip, volume). Geluid: `Assets/Hospital/Audio/PatientPov/` (de 4 gedachten met Piper
`en_US-norman`, length scale 1,25, zoals patientA; `heartbeat.wav` en `clock_tick.wav` zelf gegenereerd, geen licentie nodig).

**Scenes:** `Editor/PatientPov/PatientPovSetup.AddToScene(holder, pov, patient, room, camera)` zet alles hierboven in de
scene. Eén regel in `Scenario01SceneBuilder.Build` (`room` = null: `Scenario01_PatientRoom` en `PatientViewTest`) en één in
`ShiftHospitalSceneBuilder.BuildPatientView` (`room` = `Room_1A`). Plaatsen worden berekend uit de meubels (nachtkastje,
raam, stoel), niet uit vaste coördinaten. In de standalone kamer heeft het raam een gesloten rolgordijn: de ballon hangt
daar binnen, vastgemaakt aan de bezoekersstoel; in 1A zweeft hij buiten het raam.

**Budget Quest 3:** geen extra lichten, geen schaduwen (alle props `ShadowCastingMode.Off`), geen extra camera's, geen
Bloom. Props: kaart 2 x 12 driehoeken plus tekst, foto 12 + 2 x 2, ballon 120 + 12, verband 80. Geen allocaties per frame
(mix-array en tabellen worden hergebruikt, ondertitel en label met `SetText`). Nog **niet op de Quest 3 gemeten**.

**Tests** (`Editor/PatientPov/Testing/PlayModeSmokeTest.PatientPovPlus.cs`: een eigen launcher in dezelfde partial class,
Jalils testbestanden zijn niet veranderd):

| Test | Wat |
| --- | --- |
| `RunPatientPovPlus` | `PatientViewTest`: de patiënt heeft een gezicht, een Humanoid-rig en een verband, en zit; per emotie (0,8, de rest 0,05) toont het gezicht de juiste uitdrukking en staat de blendshape op de mesh, de kamer blijft normaal in de nurse view; tranen bij verdriet; alles 0 = Neutral; blik (verdriet weg, boos naar de verpleegkundige); Y: één gedachte met ondertitel; per emotie in de patient view: gezicht = kamer = verpleegkundige = label, plus props, klok, hartslag en dof geluid; terug: alles exact hersteld; tweede keer met een andere emotie: één nieuwe gedachte. Screenshots. |
| `RunPatientPovPlayThrough` | `Scenario01_PatientRoom`: de 4 antwoorden met laser + trigger, na elk antwoord Y en een tabel met de waarden (holder, gezicht, kamer, verpleegkundige, props, geluid, gedachte) in de log; gezicht en kamer zijn het eens; terug alles normaal. |
| `RunPatientPovPlusShift` | `ShiftHospital`: kamer 1A heeft alles, kaart, foto en klok staan in de kamer, de ballon buiten het raam; het gezicht volgt elke emotie. |

**Een ander scenario:** zet een `EmotionHolder` en de patient view zoals in sectie 14 tot 18, en roep
`PatientPovSetup.AddToScene` aan met de kamer. Voor andere verhaal-objecten: een eigen `ScriptableObject` zoals
`ScenarioOneStoryProps` en een component zoals `StoryProps`; gezicht, verpleegkundige en geluid werken zonder aanpassing.

**Open punten:**
- Kamer 1A gebruikt nog `Patient_Male` (geen grootvader). Overstappen raakt enkel `PatientModels[0]` in
  `ShiftHospitalSceneBuilder` (kamer 1A is index 0) en de effect-plaatsen niet; eerst met Jalil afspreken.
- "Valse hoop voelt eerst goed": niet gebouwd (raakt Jalils data). Voorstel: een eigen component die luistert naar
  `OptionChosen` en voor de valse-hoop-optie na ongeveer 4 s een tweede delta (`EmotionHolder.Apply`) geeft, met de optie en
  de delta in een eigen ScriptableObject.
- Jalils placeholder-geluid voor Fear heeft zelf al een zachte hartslag; met `HeartbeatFeedback` erbij kan dat te veel zijn.
- Niet getest op de Quest 3: fps, leesbaarheid van de kaart in de headset, haptics op echte controllers.

## 23. Scenario 1 v2 en de nabespreking v2 (Liam, branch `debrief_v2`)

Bouwt verder op sectie 20 tot 22, na de playtest van 2026-11-23. Scene: `Assets/_Project/Scenes/Prototype1.unity`.
Overzicht per playtestpunt: `docs/v2_playtest_fixes.md`. Hieronder wat er technisch veranderde.

### 23.1 Volledige loop

1. **Balie:** klembord met de taken van vandaag, de plattegrond toont kamer 1A, een groene lijn op de muur leidt door de gang,
   naast de deur hangt het dossier van meneer X (geïnfecteerd been, mist de verjaardag van zijn kleindochter).
2. **Gesprek in kamer 1A:** gewoon praten (open microfoon, `VoiceActivityTalk`), **Y** voor de patient view, **B** 1,2 s
   ingedrukt houden om af te ronden. De AI-server rondt ook zelf af (opgelost of een kritieke fout).
3. **"Conversation ended"**, de pieper en de fade naar de briefingruimte.
4. **Nabespreking bij de hoofddokter** (sectie 21): wat voelde hij, de emotielijn met paaltjes, feedback met plakbriefjes,
   de herinnering in grijs, het gevolg-kaartje, de score als stempel en daarna *Try again* of *Finish shift*.
5. **"Shift finished"** met de totale score (max 18).

### 23.2 Score en nabespreking

- Twee nieuwe rubric-items in `Tools/AiServer/scenarios/disappointed_patient.json`: 8 *Built his trust*
  (`trust_final`: vertrouwen eindigt op 55 of meer = 2, minstens 10 gestegen = 1) en 9 *Lifted his mood*
  (`tension_final`: spanning eindigt op 46 of lager = 2, minstens 8 gedaald = 1). Maximum **18** (was 14). De grenzen
  staan in de JSON, niet in code. De dokter heeft voor beide items eigen stemlijnen en plakbriefjes.
- **Wat voelde hij?** Het juiste antwoord is de emotie die hij **het meest** voelde over het hele gesprek (`felt_emotion`
  van de server; zonder dat veld geteld over de opgenomen beurten), niet enkel de emotie na de laatste beurt.
  `Surprised` telt niet meer als `Fear`: de patiënt houdt dan zijn vorige emotie. De reactie op een kritieke fout is `Sad`.
- EditMode-test `FeltEmotion_IsWhatHeFeltMost_NotOnlyTheLastTurn`.

### 23.3 Labels en spraakherkenning (AI-server)

- Ontkenning wordt herkend ("can't / not allowed / may not ... let you go") en "only the doctor ..." geeft het nieuwe
  label `deferred_to_doctor` (telt mee voor *Stays within the nursing role*). "I can't promise ..." is geen valse belofte.
- Een kritieke fout wordt voor het einde nog eens met een ja/nee-vraag aan het model gecontroleerd.
- Whisper krijgt de woordenlijst van het scenario (`stt_vocabulary`) en de naam van de student als hint. Een onzekere
  transcriptie (onder `stt_min_confidence`, standaard -1.0) laat de patiënt om herhaling vragen, zonder dat vertrouwen of
  spanning veranderen.
- De patiënt spreekt de student aan met zijn naam en nooit met "X" of een andere naam; een antwoord dat dat toch doet,
  wordt afgekeurd en opnieuw gevraagd.
- Tests: `Tools/AiServer/tests/test_v2_fixes.py` (zonder Ollama) en `test_engine_rules.py`.

### 23.4 Instellingen (`Assets/Hospital/Data/AiTalkSettings.asset`)

| Veld | Waarde | Wat |
| --- | --- | --- |
| `nurseName` | `Liam` | De naam van de student. Unity stuurt hem mee bij de start; leeg = de naam uit "I'm ..." in het gesprek. |
| `debriefTimeoutSeconds` | 180 | Timeout voor de aanvraag van de nabespreking. |
| `autoStartServerInEditor` | aan | Enkel in de editor: start Ollama en `Tools/AiServer/server.py` bij Play als ze nog niet draaien (`AiServerLauncher`). |
| `serverStartWaitSeconds` | 120 | Enkel in de editor: hoe lang de eerste sessie wacht tot de server opgewarmd is. |
| `editorTargetFrameRate` | 72 | Enkel in de editor: fps-limiet in Play mode, zodat de AI-server op dezelfde GPU niet trager wordt. |

In Prototype1 typt de student zijn naam op het klembord (sectie 27); `nurseName` geldt enkel nog in scenes zonder dat naamscherm.

### 23.5 Verhaal-objecten

De verjaardagskaart (`BirthdayCard`) staat dicht op het nachtkastje. Ze gaat open zodra de student een videogesprek of een
kleine stap voorstelt, of als het gesprek goed eindigt. *Try again* sluit ze weer, zodat het gevolg-kaartje ("de kaart is
nog dicht") klopt met wat de student in de kamer zag.

### 23.6 Getest en open punten

- Getest: Python-tests (ook live met Ollama), EditMode 11/11, Play mode smoke tests (`RunMemoryReplay` faalt soms op de
  gekende instabiele GC-meting in de editor), plus een volledige playthrough in de editor op 2026-11-30 (26 beurten,
  vertrouwen 25 naar 97, score 11 / 18).
- Bij de eerste Y na het starten van Play kan de patient view even egaal blauw zijn terwijl Unity de shaders van de
  kamer nog compileert ("Compiling shader" onderaan de editor); daarna toont hij de grijze kamer met regen. Gezien in
  opnames uit de editor; in een build nog niet gecontroleerd.
- Nog niet getest op de Quest 3 zelf: de AI-server draait op de laptop, spelen gaat via Quest Link.
- De teksten en grenzen van item 8 en 9 moeten nog nagelezen worden door de inhoudsexpert.

## 24. Een dag per playthrough (Liam, change `varied-patient-day`, roadmap 5)

Patiënt X is niet meer elke keer dezelfde. Bij elke playthrough loot de AI-server een **dag**: een stemming, een lichaam
en een verborgen zorg. Alles staat als data in het blok `days` van `Tools/AiServer/scenarios/disappointed_patient.json`
(uitleg per veld: `Tools/AiServer/README.md`, sectie Scenarios).

| Deel | Opties | Wat het verandert |
| --- | --- | --- |
| Stemming (`moods`) | `sad`, `afraid`, `angry` | Openingszin, hoe hij praat (`persona`, `bands`, `phase_goals`), welke labels het meest helpen (`label_effects`), welke stap het gesprek afrondt (`final_labels_any`), de zin "Today" en rubric-item 1 (verdriet, angst of frustratie) |
| Lichaam (`bodies`) | `fine`, `high_pain`, `bad_night`, `nauseous` | Extra feiten en persona-regels; `declines` (misselijk: geen water, voor `bedside-actions`) |
| Verborgen zorg (`worries`) | `birthday`, `dog`, `wife_dementia`, `losing_leg` | Een feit dat pas vrijkomt na een open vraag of benoemde emotie **en** vertrouwen 45 (tier `worry`); daarvoor enkel één vage `hint`. Het label `helped_with_worry` krijgt per dag de beschrijving van wat helpt |

Elke optie heeft een `weight` (standaard 1, 0 = nooit). Elke optie kan ook `night_notes` (voor het klembord) en
`room_clues` (ids van objecten in de kamer) hebben.

Playtest 2026-12-07: hij praatte elke dag over zijn kleindochter en klonk elke dag verdrietig. Sindsdien is de verjaardag
**enkel nog een zorg**: persona, feiten, fasen, banden en de zin "Today" noemen ze niet meer. Op andere dagen kent hij ze
alleen via één feit (tier `asked_about_family`) dat vrijkomt als de student naar de kaart of zijn familie vraagt. Hoe hij
praat (traag en vlak, gejaagd en vragend, kortaf) komt van de stemming. Een boze dag met de verjaardag kan: dan is hij
gefrustreerd over het feest. De kaart, foto en ballon in Unity en de nabespreking blijven zoals ze waren.

### 24.1 Verloop

1. De briefing op het klembord (`ScenarioBriefing`, Jalil) haalt `GET /scenarios/disappointed_patient/meta?day=random`.
   De server loot de dag, zet de nachtnotities onder de case en stuurt `day` (id `mood+body+worry`, `room_clues`,
   `declines`) mee. `AiTalkClient` bewaart de dag in `PatientDayState` (statisch, per scenario).
2. `PatientDayClues` in kamer 1A hoort `PatientDayState.DayChanged` en toont de aanwijzingen van de dag.
3. Bij de start van het gesprek stuurt `AiTalkClient` dezelfde `day` naar `/session/start`. De opening heeft de dag en een
   meta met dezelfde case-tekst.
4. *Try again* (`AiNpc.Restart`) roept `PatientDayState.StartNew`: de server loot een nieuwe dag met `avoid_worry` (nooit
   twee keer na elkaar dezelfde zorg). Het klembord volgt via de meta van de nieuwe opening, de kamer via `DayChanged`.
5. Het sessielog en de nabespreking bevatten `day`, `worry_discovered` (beurt waarin de zorg vrijkwam) en `worry_told`
   (beurt waarin hij ze vertelde).

Vaste dag voor tests en demo's: `AiTalkSettings.forceDay`, bv. `angry+nauseous+dog` (een deel mag `random` zijn).
Zonder `day` (of `day=none`) gebruikt de engine het scenario zoals vroeger; scenario's zonder `days` negeren de dag.

### 24.2 Aanwijzingen in kamer 1A (`PatientDayCluesSetup`, vanuit `LiamPrototype1Setup`)

| id | Object (`Patient Day Clues (Room_1A)`) | Stemming |
| --- | --- | --- |
| `breakfast_untouched` | bedtafel met een vol ontbijtdienblad over zijn benen | verdrietig |
| `curtains_closed` | gordijnen voor het raam dicht (anders open aan de zijkanten) | verdrietig |
| `lamp_on` | leeslamp boven het bed brandt (puntlicht zonder schaduw, anders uit) | bang |
| `tray_pushed_away` | dienblad op de bezoekersstoel, kopje omver | boos |

Alles wordt gemeten uit de kamer (bed, stoel, `Window_1A_1`), zonder vaste coördinaten. Materialen in
`Assets/Hospital/Art/PatientDay/`. De scene wordt bewaard zonder aanwijzingen (gordijnen open, lamp uit).

### 24.3 Klembord

De doelen zijn algemeen, zonder volgorde en zonder het antwoord (geen "sit up? a drink?", geen lijst van stemmingen):
voorstellen, zien hoe hij is en het zeggen, luisteren, eerlijk zijn over waarom hij blijft, en uitzoeken wat hem vandaag
het meest dwarszit. De nachtnotities noemen nooit de stemming of de zorg.

### 24.4 Tests

- `Tools/AiServer/tests/test_engine_rules.py` (zonder Ollama): overlay per dag, zorg vergrendeld, loten, `avoid_worry`.
- `Tools/AiServer/tests/run_label_tests.py`: `reassured` en `helped_with_worry` per zorg (regels met `"day"`).
- `Tools/AiServer/test_conversation_length.py` (live): een goed gesprek op een bange en een boze dag, gesloten vragen
  verraden de zorg niet, de boze patiënt vloekt niet, op een hond-dag begint hij niet zelf over de verjaardag, een boze
  verjaardagsdag eindigt goed.
- `test_engine_rules.py` ook: niets duwt de verjaardag op een andere dag, herhaling, te vroeg, variatie, personen.
- EditMode `ProCommVR.Hospital.AiTalk.Tests.PatientDayTests`; Play mode `RunScenario1Patient` (aanwijzingen per
  stemming, de kaart gaat open bij `helped_with_worry`) en `RunPatientDayLive` (met de AI-server).
- De teksten van de stemmingen, zorgen, nachtnotities en feedback zijn door Claude geschreven en moeten nog nagelezen
  worden door de inhoudsexpert.

### 24.5 Minder recept, meer persoon (Liam, change `less-scripted-patient`, roadmap 7)

Playtest 2026-12-07: "het voelt gestaged, na een paar keer weet je wat je moet zeggen". Drie regels in `rules` van de
scenario-JSON en een vierde deel van de dag (uitleg: `Tools/AiServer/README.md`):

| Regel | Waarde nu | Wat het doet |
| --- | --- | --- |
| `repeat_factors` | `[1, 0.5, 0]` | Dezelfde techniek opnieuw helpt half zo veel, de derde keer niet meer (enkel het helpende deel). Dan mag hij zeggen dat het als een trucje voelt |
| `too_early` | kleine stap, verbinding en hulp voor de zorg in fase B1; op een boze dag ook uitleg en een tijdstip | Geen effect, telt niet voor de fase, hij reageert dat de verpleegkundige nog niet luistert. Geen straf |
| `variation` | 4 punten, 1 beurt | Per sessie schuiven de grenzen van elke fase een beetje; een fase kan één beurt langer duren |
| `days.persons` | buschauffeur, bakker, leraar geschiedenis, havenarbeider, tuinier | Wie hij is en hoe hij praat; vertelt het als je naar hem vraagt. Dag-id `mood+body+worry+person` |

Per stemming een andere sleutel (`label_effects`): verdrietig open vragen en samenvatten, bang uitleg en geruststelling,
boos erkennen (uitleg helpt pas later). Unity verandert niet: `Force Day` met drie delen loot de persoon.

## 25. Acties aan het bed (Liam, change `bedside-actions`, roadmap 5)

Twee acties in kamer 1A: **water geven** en **rechtop helpen zitten**. Een actie werkt pas als de student ze in een zin
aanbiedt **en** de patiënt ja zegt. Ze tellen niet mee voor de score, maar staan in het sessielog (later voor de rubric
van roadmap 4).

### 25.1 Server (`Tools/AiServer`, data in `disappointed_patient.json`)

- `actions`: per actie `offer_any` (woorden die een aanbod maken; ontkend = geen aanbod), `offer_text`, `event`.
- Elke beurt heeft `offered_action` (`give_water`, `sit_up` of leeg) en `accepts`. De acteur beslist (`accepts` in
  `ActorOutput`); vanaf vertrouwen `actions_trust_min` (50) krijgt hij de opdracht een klein aanbod te aanvaarden.
  Python heeft het laatste woord: geen aanbod, een actie in `declines` van de dag (misselijk: geen water), de band
  `VERY_HIGH` of een antwoord dat met "no" begint, is nee.
- `events` `gave_water` en `helped_sit_up`: spanning en vertrouwen 0, met `reactions`. `/session/{id}/event` geeft een
  reactiezin met zijn stem terug (nooit twee keer na elkaar dezelfde) en logt het event als beurt (`kind: "event"`).

### 25.2 Unity (`Assets/Hospital/Scripts/BedsideActions`, gebouwd door `BedsideActionsSetup` vanuit `LiamPrototype1Setup`)

| Object (`Bedside Actions (Room_1A)`) | Wat |
| --- | --- |
| `Water Cart` met `Water Cup` (`WaterCup`, `XRGrabInteractable`) | Kar aan het voeteneinde (kant van de stoel). Na een aanvaard aanbod licht er een blauwe ring onder de beker op; vastnemen (grip) en naar zijn rechterhand brengen (30 cm). Hij houdt de beker vast. Elders loslaten: de beker gaat terug naar de kar. |
| `Sit Up Button` (`SitUpAction`, `XRSimpleInteractable`) | Sinds roadmap 34 en 36 (sectie 45h) vervangen door het elektrische bed: `sit_up` is het bed omhoog zetten na zijn ja. Vroeger: blauwe knop "Help him sit up" boven het voeteneinde, enkel na een aanvaard aanbod. Trigger: hij gaat rechtop op de rand van zijn bed zitten (kant van het nachtkastje), in de `Sitting`-state; `AiNpc.PoseOverride` houdt die houding tijdens de rest van het gesprek. |
| `BedsideActions` | Ontgrendelt een actie bij `accepts`, stuurt het event één keer (`AiNpc.SendEvent`, reactie via `ActionReacted`, niet via `TurnApplied`), en zet bij een nieuw gesprek (Try again) alles terug: beker op de kar, knop weg, patiënt weer liggend. |

### 25.3 Tests

`test_engine_rules.py` (aanbod, ontkenning, aanvaarden, misselijk, `VERY_HIGH`, event zonder effect op de score),
`test_conversation_length.py` (live: water op een gewone dag aanvaard, op een misselijke dag nooit), EditMode
`BedsideTurnTests`, Play mode `RunBedsideActions` (zonder server) en `RunBedsideActionsLive` (met de AI-server).
Grijpen met een echte controller is enkel in de headset te testen.

## 26. Patiënt X ligt recht en het verband zit rond zijn been (Liam, change `patient-1a-look`)

- `LyingPoseFit` (`Assets/Hospital/Editor/UWard`): de `Laying`-clip ligt schuin (hoofd lager dan de heupen). De fit legt
  het lichaam langs het bed, kantelt het zodat het hoofd 9 graden hoger ligt dan de heupen (op het kussen) en tilt het
  tot geen enkel punt onder het matras zit. `UWardBuilder.LayOnBed` gebruikt dit (de U-afdeling is op 2026-12-04 opnieuw
  gebouwd; enkel 1A ligt, 2A en 3A zitten op een stoel, 3C op de bedrand), en `LiamPrototype1Setup` past het ook toe op
  Patiënt X na de wissel van personage.
- Het verband (`PatientPovSetup.AddBandage`): de dikte van het scheenbeen wordt gemeten op de huid (vertices van het
  onderbeen, 95e percentiel bij de knie en bij de enkel), het verband is een taps buisje 1,18 keer zo breed, aan het
  scheenbeen gehangen, met een kleine donkerrode bloedvlek vooraan. Een oudere `PatientX_Scenario1.prefab` wordt ter
  plaatse bijgewerkt (zelfde GUID, de andere scenes blijven werken). Meshes in `Assets/Hospital/Art/PatientPov/`.

## 27. Naam ingeven op het klembord (Liam, change `nurse-name-entry`)

Elke student speelt onder zijn eigen naam. Bij de start toont het klembord in de linkerhand eerst **"What is your name?"**:
een leeg veld, een toetsenbord (Q tot M, `<-`, `space`) en OK, met de laser en de trigger (in de editor met de laser van de
XR-simulator; het computertoetsenbord wordt niet gebruikt, want WASD, C, E, F, R en spatie doen al iets). OK met een leeg
veld geeft "Type your name first". Na OK verdwijnt het scherm en zie je de pagina's van het klembord zoals voordien.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `NurseName` | `Assets/Hospital/Scripts/AiTalk/` | Statisch: de naam van deze run (opgeschoond: letters, spatie, `'` en `-`, max. 20, elk woord met een hoofdletter). Leeg bij elke Play en elke start van de build, niets wordt onthouden. `For(settings)`: de ingegeven naam, anders `AiTalkSettings.nurseName` |
| `NurseNameEntry` | idem | Het scherm: `Type(letter)`, `Space`, `Backspace`, `Confirm`; teksten in de inspector |
| `NurseNameEntrySetup` | `Assets/Hospital/Editor/AiTalk/` | Bouwt het scherm als laatste kind op het canvas van Jalils `DevClipboard` (een papieren vlak dat de laser tegenhoudt) en zet `_requireNurseName` aan op de startcomputer. Aangeroepen vanuit `LiamPrototype1Setup`; Jalils `DevClipboardSetup` blijft ongewijzigd |
| `AiShiftStartButton` (Jalil) | `Assets/_Project/Scripts/AiTalk/` | Optioneel `_requireNurseName`: zonder naam toont de computer "Enter your name first, on your clipboard". Eerst de modus, dan de naam |
| `AiTalkClient` | `Assets/Hospital/Scripts/AiTalk/` | Stuurt `NurseName.For(settings)` als `nurse_name` naar `/session/start` |

Tests: EditMode `ProCommVR.Hospital.AiTalk.Tests.NurseNameTests`; `RunPrototype1` controleert het naamscherm, de weigering
zonder naam en de start na OK (screenshot `prototype1-clipboard-name`). De andere smoke tests van Prototype1 zetten eerst
een naam (`NurseName.Set("Tester")`). Een toets is ongeveer 2,5 cm op het klembord; of dat goed te raken is met de laser,
kan enkel in de headset getest worden.

## 28. De patient view volgt de dag (Liam, change `patient-view-follows-day`)

Playtest 2026-12-07: in het gesprek ging het over zijn broer, in de patient view dacht hij aan het feest van zijn
kleindochter. De kaart, foto, ballon en feestklok en de slotkaart van de nabespreking vertelden elke dag het
verjaardagsverhaal, en waren daardoor ook een hint.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `InnerVoiceLines.Worries` | `Assets/Hospital/Scripts/PatientPov/` | Per verborgen zorg (`birthday`, `dog`, `wife_dementia`, `losing_leg`) een gedachte per emotie; `Lines` zijn nu neutrale gedachten zonder dag. `Get(emotion, worry)` |
| `InnerVoice` | idem | Leest de zorg van de dag uit `PatientDayState` (`_scenarioId`), een nieuwe dag mag elke gedachte opnieuw spelen |
| `InnerVoiceByWorry.json` | `Assets/Hospital/Data/PatientPov/` | De teksten (door Claude geschreven, na te lezen door de inhoudsexpert). `PatientPovSetup.FillWorryThoughts` zet ze eenmaal in het asset (als `Worries` leeg is) |
| `gen_inner_voice.py` | `Tools/AiServer/tools/` | Maakt de 20 clips `thought_<zorg>_<emotie>.wav` met Piper `en_US-norman-medium` (length scale 1.2) |
| `PatientPovSetup.AddToWardRoom(storyProps)` | `Assets/Hospital/Editor/PatientPov/` | `false` in Prototype1: geen kaart, foto, ballon of feestklok in kamer 1A. Andere scenes houden ze |
| `DebriefDirector._showConsequence`, `DoctorSpeaker._showSubtitle` | `Assets/Hospital/Scripts/Debrief/` | Uit in Prototype1 (`DebriefSetup`): geen slotkaart, geen tekstballon voor de dokter. De testscene van de dokter houdt de ondertitel |
| `VoiceActivityTalk._endSilenceSeconds` (Jalil) | `Assets/_Project/Scripts/AiTalk/` | 0,9 naar 1,5 s stilte voor het einde van een zin: zinnen werden halverwege afgeknipt |
| Scenario-JSON | `Tools/AiServer/scenarios/disappointed_patient.json` | Geen feit meer over de kaart op het nachtkastje; Emma is enkel een gekende naam op een verjaardagsdag |

Tests: EditMode `ProCommVR.Hospital.PatientPov.Tests.InnerVoiceWorryTests`; `RunScenario1Patient` controleert dat de props
weg zijn en de gedachten per zorg er zijn; de debrieftests dat er geen slotkaart en geen ondertitel is.

## 29. Het patiëntendossier op het klembord (Liam, change `patient-file-page`)

Na "Case" heeft het klembord een pagina **Patient**: het dossier in vaktaal (sinds de feedback van de inhoudsexpert van 2026-12-10:
geplande totale knieprothese rechts + erysipelas, voorgeschiedenis hypertensie, antibioticakuur gestart om 7u, ijs, bloedname binnen 3 dagen) en de status van vanochtend
van de geloten dag (parameters, pijn, misselijkheid). Waarden zijn fictief, door Claude geschreven, na te lezen door de
inhoudsexpert. Het dossier noemt nooit de verborgen zorg of het beroep van de dag.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `chart`, `days.bodies.*.chart_lines` | `Tools/AiServer/scenarios/disappointed_patient.json` | De tekst. `with_day` voegt de status van vandaag toe, de meta stuurt `chart` (`title`, `text`) |
| `AiScenarioMeta.chart` | `Assets/Hospital/Scripts/AiTalk/AiTalkData.cs` | Het dossier in Unity |
| `PatientFilePage` | `Assets/Hospital/Scripts/AiTalk/` | Toont `ScenarioBriefing.Meta.chart`, volgt een nieuwe dag |
| `PatientFilePageSetup` | `Assets/Hospital/Editor/AiTalk/` | Kopieert de pagina Case van Jalils klembord en voegt ze in na Case (Tasks, Case, Patient, Guide, Dev). Vanuit `LiamPrototype1Setup` |

## 30. Hoe je hem vindt, zijn stemming beweegt, hardhorend, lichaamstaal (Liam, change `patient-reacts-more`, roadmap 6)

De dag heeft een vijfde deel **start**: hoe de verpleegkundige hem vindt (liggend, slapend, aan de telefoon met zijn zoon,
alleen uit bed proberen te komen, huilend; gefilterd per stemming). De start zet een zinnetje voor zijn opening, nachtnotities
of een valrisico in het dossier, en is in kamer 1A te zien tot zijn openingszin. Zijn **stemming kan verschuiven** tijdens het
gesprek (boos wordt verdrietig als hij zich gehoord voelt, bang wordt boos als je hem wegwuift, en terug na een
excuus): persona, banden en labeleffecten volgen, fase, feiten en rubric blijven. Twee personen zijn **hardhorend**: een zin
van meer dan 16 woorden hoort hij maar half (helft van het helpende effect) en hij vraagt het korter te zeggen. In Unity
**knikt** hij terwijl de student praat zodra hij haar vertrouwt, en de server hoort het als de verpleegkundige op ooghoogte
komt (`nurse_at_eye_level`) of midden in het gesprek wegloopt (`nurse_walked_away`).

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `days.starts`, mood `shifts`, `persons.*.hard_of_hearing` | `Tools/AiServer/scenarios/disappointed_patient.json` | De data |
| `with_day`, `with_mood_shift`, `_check_mood_shift`, `_missed_long_sentence` | `Tools/AiServer/engine.py` | Start, verschuiving (`like`, `after`, `when`), hardhorend |
| `PatientPresence` | `Assets/Hospital/Scripts/AiTalk/` | Toont de start (ogen dicht, telefoon in de hand en daarna op het nachtkastje, zittend op de rand, huilend), knikken, ooghoogte en weglopen als events |
| `PatientPresenceSetup` | `Assets/Hospital/Editor/AiTalk/` | Telefoon in zijn rechterhand, plek op het nachtkastje, speakers voor de onderbrekingen. Vanuit `LiamPrototype1Setup` |
| `FaceController.EyesClosed`, `HeadLookAt.Nod`, `SitUpAction.SitWithoutAction` / `LieBack`, `EmotionFaceDriver.GazeSuspended` | `Assets/Hospital/Scripts/Face/`, `BedsideActions/`, `PatientPov/` | Kleine haken. `LieBack` speelt de animatie waarin hij lag terug (voor het eerste gesprek is de rust van `AiNpc` nog Idle) |
| `RunPatientPresence` | `Assets/Hospital/Editor/AiTalk/Testing/` | Smoke test zonder AI-server, met screenshots |

## 31. Onderbrekingen, zijn eigen vraag en het videogesprek (Liam, changes `patient-interrupts`, `video-call-tablet`)

Per gesprek plant de server 0 tot 2 **onderbrekingen** tussen beurt 3 en 8: het infuuspompje piept, zijn telefoon gaat, een
pijnscheut (vaker bij veel pijn). Hij reageert er in die beurt op, Unity speelt het geluid, en de volgende zin van de
student beslist: erop ingaan helpt een beetje, negeren kost vertrouwen. In 6 op 10 gesprekken **vraagt hij zelf iets**
(zijn bril op het nachtkastje of iets te drinken) zodra hij haar een beetje vertrouwt: dat voorwerp gaat meteen open; drie
beurten niets doen merkt hij op. Een **tablet** op de kar maakt het videogesprek een actie aan het bed, zoals water en
rechtop zitten. Niets hiervan telt in de score; de nabespreking vertelt het (sectie 32).

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `interruptions`, `requests`, `rules.interruptions` / `requests`, `actions.video_call`, events | scenario-JSON | De data |
| `plan_extras`, `_extras_before_actor`, `_request_now` | `Tools/AiServer/engine.py` | Plannen, opgevangen of genegeerd, zijn vraag (de zin voegt Python toe aan zijn antwoord) |
| `InterruptionSounds` | `Assets/Hospital/Scripts/AiTalk/` | Piep en beltoon, gemaakt in code (placeholders), naast het bed en op het nachtkastje |
| `HandOverItem` | `Assets/Hospital/Scripts/BedsideActions/` | Grijpen en aan hem geven (beker, bril, sinds 45j zijn gsm in plaats van de tablet); `WaterCup` erft ervan. Houdt zijn grootte in de hand |
| `BedsideActionsSetup` | `Assets/Hospital/Editor/BedsideActions/` | Bril op het nachtkastje, tablet op de kar, vier bindings (sinds 45j: zijn gsm op het nachtkastje, geen tablet) |

## 32. De nabespreking volgt de dag, in het Engels (Liam, changes `debrief-per-day`, `debrief-in-english`, `fewer-wrong-labels`)

De debrief van de server heeft `day_review` (Engelse zinnen over deze dag: stemming, verschuivingen, start, de verborgen zorg
gevonden of niet, hardhorend, onderbrekingen, zijn vraag, lichaamstaal, videogesprek) en een slotkaart per zorg (enkel de
verjaardag houdt de foto's en de stem van de kleindochter). `summary_en` en `what_happened_en` geven de samenvatting en de
momenten in het Engels. In Prototype1 staat "About today" in het shift report naast de dokter (de slotkaart staat daar
uit). Labels: `jargon` telt enkel met een echt vakwoord (`requires_any`), een scheldwoord uit `rules.unsafe_words` is altijd
unsafe. De beste poging telt in de shift (`AiShift`, Jalil, change `best-attempt-counts`).

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `day_review`, `summary_en`, `moment_en` | `Tools/AiServer/debrief.py`, scenario-JSON | De teksten zijn data (`debrief.day_review`, `days.worries.*.consequence`) |
| `AiDayReview`, `AiConsequence` | `Assets/Hospital/Scripts/AiTalk/AiTalkData.cs` | In Unity |
| `DebriefData`, `ConsequenceCard`, `AiDebriefPanel`, `AiShift` (shift report) | `Assets/Hospital/Scripts/Debrief/`, `AiTalk/`, `Assets/_Project/Scripts/AiTalk/` | Tonen |

## 33. Testen zonder headset (Liam, change `playthrough-tests`) en de AI-server stopt mee (change `server-cleanup-on-quit`)

`Tools/AiServer/tests/run_playthroughs.py` speelt gescripte gesprekken uit `tests/playthroughs.json` met het echte model en
controleert wat een tester met de hand zou controleren (opening, zorg, acties, einde, debrief). `--repeat N` omdat het
model niet vast is, `--report` schrijft een leesbaar verslag, `--save` bewaart de sessies. `tools/session_report.py`
maakt van `sessions/*.json` een kort verslag per gesprek (`--latest N`). `AiServerLauncher` onthoudt elke server die hij
start in `Library/AiServerLauncher.pids` en stopt ze met hun kindprocessen (`taskkill /T`) als Unity sluit, of bij de
volgende start van de Editor als er nog een draait.

## 34. De briefing voor de shift (Liam, change `shift-handover`, roadmap 21)

Start shift (de computer in de lobby, na naam en modus) gaat bij de eerste start eerst naar de briefing room: de speler
staat aan de tafel met drie collega's (`Nurse_Male_White` legt uit, `Nurse_Female_Scrubs` is de nachtverpleegkundige,
`Nurse_Female_White` zit naast de speler), op de stoelen ver van de plek van de dokter. De tutorial loopt stap per stap en
wacht telkens tot de speler het geprobeerd heeft: lopen (joystick), het overdrachtsblad kiezen (laser en trigger),
spreken (microfoonniveau, er gaat niets naar de AI), Y door de ogen van de collega (de speler ziet zichzelf als de witte
figuur met een gouden aura, vast vertrouwen 70, en hoort zijn gedachte), Y terug; B vasthouden wordt enkel uitgelegd. Dan
vertelt de nachtverpleegkundige de dag van het klembord (4 tot 6 zinnen uit sjablonen in de scenario-JSON, nooit de
verborgen zorg), ingesproken door de server (`POST /speak`, tijdens de tutorial opgehaald). Daarna staat de speler terug
waar hij Start shift koos en start de taak. Try again slaat de briefing over; "Replay handover" op de Case-pagina speelt
de overdracht opnieuw tot het gesprek begint.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `handover` (intro, closing) en `days.*.*.handover` | `Tools/AiServer/scenarios/disappointed_patient.json` | De overdracht als data; `Engine.handover_of` voegt ze samen in `meta` |
| `POST /speak` | `Tools/AiServer/server.py` | Een zin met een Piper-stem (gecachet) |
| `BriefingLines.json`, `BriefingScript.asset` | `Assets/Hospital/Data/Briefing/` | De tutorialteksten (data); clips met `tools/gen_briefing_lines.py` in `Assets/Hospital/Audio/Briefing/` |
| `BriefingDirector` | `Assets/Hospital/Scripts/Briefing/` | Het verloop: fade, stappen en voorwaarden, overdracht, terug naar de lobby |
| `ColleaguePov` | `Assets/Hospital/Scripts/Briefing/` | Y in de tutorial: door de ogen van de collega, apart van Jalils `PovController` (HUD, kamer en limieten reageren niet) |
| `HandoverReplayButton` | `Assets/Hospital/Scripts/Briefing/` | "Replay handover" op het klembord, enkel in de lobby voor het gesprek |
| `BriefingSetup` | `Assets/Hospital/Editor/Briefing/` | Bouwt alles in Prototype1 (vanuit `LiamPrototype1Setup`) en koppelt de startcomputer |
| `AiShiftStartButton._briefing` (Jalil) | `Assets/_Project/Scripts/AiTalk/` | De eerste start gaat via de briefing |
| `BriefingDirector.SkipForTests` | beide test-launchers | Enkel `RunShiftBriefing` speelt de briefing, de andere smoke tests starten meteen |

## 35. Feedback op de briefing en de casus (Liam, changes `case-facts-fix`, `patient-accepts-reason`, `handover-gives-context`, `briefing-polish`, roadmap 22-25)

**De casus.** Patiënt X (51) ligt er voor een infectie rond zijn rechterknieprothese (twee jaar geleden geplaatst), niet
meer voor cellulitis van het onderbeen: Case, Patient file, overdracht, persona, feiten, Whisper-woorden, doktersregel en
`Case_1A.asset`. Hij zegt zelf "my new knee". `jargon` telt erysipelas, PJI, arthroplasty, periprosthetic en "prosthetic joint
infection", niet "knee replacement" of "prosthesis". Wat de vorige shifts melden gaat over het avondeten van gisteren (de
vroege shift geeft het ontbijt); het dienblad in 1A (`breakfast_untouched`) blijft, dat ziet de speler zelf. Het verband
zit nu rond de knie (`PatientPovSetup.AddBandage`, naam `Bandage (infected knee)`; een oudere prefab wordt in place
bijgewerkt).

**Hij begrijpt waarom hij blijft.** `rules.understood` in de scenario-JSON: de eerste keer dat `explained_why_staying`
telt (en hij de zin goed hoorde) zet de engine `knows_why_turn`, krijgt de acteur één notitie in de toon van de stemming,
geldt minstens `min_effect` en telt "te vroeg" voor half in plaats van niet. Daarna laat `_act` de eis om naar huis te
gaan weg (`persona_replace`, `after_note`). De dagreview van de nabespreking noemt het moment (`debrief.day_review.understood`).

**De overdracht geeft context.** `days.worries.*.observation` is wat de nachtverpleegkundige zag (nooit de zorg zelf,
getest met `forbidden_in_observation`); het komt voor de afsluiter in de overdracht en bij de nachtnotities. Na de intro
zegt `handover.state_template` in één zin hoe hij vandaag is (`handover_state` per stemming en lichaam). De overdracht
telt nu 5 tot 7 zinnen. In de patient view zegt de eerste gedachte wat hij nodig heeft (`need` per zorg in
`InnerVoiceByWorry.json`, `InnerVoiceLines.WorrySet.Need`, `InnerVoice.NextLine`), daarna de gedachten per emotie.

**Briefing: knop en tekstballon.** Elke stap van `BriefingLines.json` kan een `button` hebben (Thumbstick, Trigger,
Grip, Primary, Secondary): `ControllerButtonHighlight` op elke controller zet een pulserend geel bolletje op dat deel van
het controllermodel (`Button_A`/`Button_B`, `Thumbstick`, `Trigger`, `Grip`; anders een offset) en laat de controller kort
trillen bij de start en bij elke herhaling. Wat Alex en Sam zeggen staat in een `SpeechBubble` boven hun hoofd, lange
zinnen in stukken (`BubbleMaxChars`). Voor de speler blijven: de gedachte van de collega, wat Alex zegt terwijl de speler
door zijn ogen kijkt, en Replay handover in de lobby.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `rules.understood`, `days.worries.*.observation`, `handover.state_template` | `Tools/AiServer/scenarios/disappointed_patient.json` | De data (teksten door Claude, na te lezen door de inhoudsexpert) |
| `Session.knows_why_turn`, `_understood`, `handover_of` | `Tools/AiServer/engine.py` | De regels |
| `test_case_facts.py`, `test_understood.py`, `test_handover.py` | `Tools/AiServer/tests/` | Snelle tests zonder Ollama |
| `InnerVoiceLines.GetNeed`, `InnerVoice.NextLine` | `Assets/Hospital/Scripts/PatientPov/` | De behoefte als eerste gedachte |
| `ControllerButtonHighlight`, `SpeechBubble` | `Assets/Hospital/Scripts/Briefing/` | Knop en tekstballon |
| `BriefingSetup` | `Assets/Hospital/Editor/Briefing/` | Zet ze in Prototype1 |

## 36. Assets-update (nachtrun 2026-12-08)

Nachtrun van Jalil: de assets bijwerken en Prototype1 afwerken, in zeven changes na elkaar (`merge-liam-rebuild-ward`,
`character-variations`, `blender-variation-assets`, `joy-new-plants`, `ward-map-gps`, `working-doors`,
`prototype1-asset-tests`). Elke change krijgt hier een eigen subsectie. De voorstellen noemden dit sectie 23, maar 23 tot
29 waren al Liam's secties (ze kwamen mee met de merge), dus het werd sectie 30; na de merge met Liam's secties 30 tot 35 werd het sectie 36.

### 36.1 Merge van Liam, rebuild en het gedownloade ziekenhuis (change `merge-liam-rebuild-ward`)

**Merge.** `origin/Liam` (64fe322: naam ingeven, patiëntendossier, acties aan het bed, een dag per playthrough, Patiënt X
ligt recht, minder recept) kwam met een merge-commit (`--no-ff`) in `jalil`: 7a034fc. `jalil` was een voorouder van
`origin/Liam` (merge-base 6974a3c) en geen bestand was aan beide kanten veranderd, dus er waren geen conflicten. Liam's
aanpassingen aan Jalils bestanden (`AiShiftStartButton`, `VoiceActivityTalk`, de smoke tests van Prototype1 en de test
van `TalkStatusHud`) blijven zoals hij ze maakte. Het ongetrackte `.vsconfig` in de werkmap was identiek aan dat van Liam
en komt nu uit de merge.

**Rebuild, in deze volgorde:**
1. Liam's `UWardBuilder.RunBatch` (met graphics, voor zijn screenshots). De nieuwe `liam_u_afdeling.unity` verschilt van
   de gecommitte enkel in ruis: nieuwe fileID's en de wijzers van de wandklok (die staan op het uur van de build). Zijn
   kamer-prefabs (`PatientRoom_Shared`, `PatientRoom_Shared3`) en de screenshots in `docs/Screenshots/` kregen ook enkel
   ruis. Daarom blijft de gecommitte versie, zoals het design zegt. Vergeleken met een script dat de lokale fileID's
   gelijkstelt en getallen afrondt op 4 decimalen, en dan de YAML-documenten van beide versies vergelijkt.
2. `RunShiftLoop` op de gecommitte `ShiftHospital` slaagt, dus `ShiftHospital` hoeft niet opnieuw gebouwd te worden.
3. `Prototype1SceneBuilder.BuildScene`: geen fouten en geen waarschuwingen. De nieuwe `Prototype1.unity` verschilt van
   Liam's eigen rebuild (f2a51b0, met dezelfde builders) enkel in twee willekeurige id's van een input action (de X-knop van
   het klembord). De gecommitte scene blijft dus, zodat de tests draaien op wat in Git staat. Eén bestand verandert wel
   echt: `Materials/Player/AvatarWhite.mat` krijgt weer het keyword `_EMISSION`. `ReputationAuraSetup.WhiteMaterial` zet dat
   bij elke build (een beetje emissie, zodat de witte figuur wit blijft in een donkere kamer). In Liam's commit d22e77f
   viel het weg zonder codewijziging, wellicht een herserialisatie door de editor. De builder beslist, dus de versie met
   `_EMISSION` is gecommit.

**Het gedownloade ziekenhuis (`hospital/source/hospital.glb`) wordt nu niet gebruikt.** Gemeten op 2026-12-08 met Blender
4.5.17 en een glTF-parser: een export van SimLab (SketchUp), 6.498.554 driehoeken, 10.604 meshes, 22.539 nodes, 181
materialen en 59 ingebedde texturen (een aantal rond 4K), eenheden in inch (schaal 0,0254). Eén verdieping van ongeveer
43 x 29 m met een ander plan: twee evenwijdige gangen, rijen eenpersoonskamers, kantoren met serverkasten en een kantine.
Het budget van een hele scene op de Quest 3 is enkele honderdduizenden driehoeken (de hele U-afdeling: 82.572), dus het
model zou meer dan 95% moeten verliezen, plus nieuwe collision en nieuwe materialen. En elke plek van de gameplay zou
verschuiven: de plancoördinaten van `UWardLayout` in Liam's builders, de plekken van Prototype1, de teleportzones, de
plattegrond, de kamerkaarten, Liam's spullen in kamer 1A (patient view, acties aan het bed, aanwijzingen van de dag) en de
briefingruimte van de nabespreking. Dat is een nieuw level in Liam's builder, geen afwerking van Prototype1, en een
beslissing van het team. Prototype1 blijft in de U-afdeling (spec `hospital-ward`). De twee opties staan in `LATER.md`:
(A) Liam geeft de U-afdeling de look van het nieuwe gebouw in zijn builder, (B) het gebouw dient enkel als bron van losse
spullen. Er zat geen licentiebestand bij de download. Renders van de beoordeling (Blender, schuin van boven):
`docs/Screenshots/assets_update/hospital_glb_a.png` en `hospital_glb_b.png`.

**AI-model.** Liam's `Tools/AiServer/config.json` vraagt sinds d22e77f `qwen3.5:9b` voor de drie rollen (classifier,
actor, judge); de README en `CLAUDE.md` noemen nog `qwen3.5:4b`. Op deze pc stond enkel `qwen3.5:4b`, dus is
`qwen3.5:9b` met `ollama pull` toegevoegd om de tests met de echte AI-server te kunnen draaien. Liam's bestanden zijn niet
aangepast.

**Tests na de merge** (batchmode, `-nographics`, 2026-12-08):

| Test | Resultaat |
| --- | --- |
| Compile-check | geen `error CS` |
| EditMode (alle, ook Liam's) | 43 / 43 geslaagd |
| `RunShiftLoop` (gecommitte `ShiftHospital`) | geslaagd, 2,1 min |
| `RunPrototype1` (echte AI-server, `qwen3.5:9b`) | geslaagd na twee testfixes (zie hieronder), 2,8 min, 112 checks: naam ingeven, start, deurbord en plattegrond, achtergrondgeluid, klembord (Tasks, Case, Patient, Guide), gesprek, patient view, nabespreking, Try again, een getypt goed gesprek (`resolved` na 12 beurten), een kritieke fout, Finish shift |
| `RunPrototype1DevMode`, `RunTalkStatusHud` | geslaagd |
| Liam: `RunScenario1Patient`, `RunDebriefReflection`, `RunDebriefFeedback`, `RunMemoryReplay` | alle vier geslaagd (de GC-meting van `RunMemoryReplay` ook) |

De teleportzones (hal, drie gangen, kamer 1A, briefingruimte) zitten in geen enkele smoke test. Ze zijn statisch
gecontroleerd: de builder stopt met een fout als een marker ontbreekt, en `Prototype1.unity` heeft precies 6
`TeleportationArea`-componenten op die markers.

**Twee testfixes in `PlayModeSmokeTest.Prototype1.cs`** (Jalils bestand, de checks kwamen met Liam's merge en faalden in
batchmode; de spelcode is niet veranderd):
1. *Naam ingeven:* de test zocht `NurseNameEntry` enkel tussen actieve objecten. In batchmode wordt de linkercontroller
   niet getrackt, dus het klembord in die hand staat uit en de test vond niets (daarna faalde alles wat een naam nodig
   heeft). Nu met `FindObjectsInactive.Include`, en de naam wordt getypt terwijl het klembord op de balie ligt: het neerleggen
   na het typen zette het naamscherm opnieuw aan, en `NurseNameEntry.OnEnable` maakt het veld dan leeg.
2. *Pagina Patient:* die controle gebeurt in de patient view, waar het klembord verborgen is. De pagina vult zichzelf pas
   als ze zichtbaar wordt (`PatientFilePage.OnEnable`), dus de test toont het klembord even, zoals de student het in de nurse
   view ziet.

**Valkuil bij de tests:** `RunTalkStatusHud` verwacht dat de AI-server nog niet draait (dan toont de HUD *Getting
ready*). Draait er al een opgewarmde server op poort 8765, dan zegt de patiënt meteen zijn openingszin en faalt de test op
*Speaking*. Zo'n server kan blijven draaien na een batchmode-run: Liam's `AiServerLauncher` start bij elke Play een server
als poort 8765 nog niet luistert, ook als de vorige nog aan het opwarmen is, en onthoudt enkel de laatste pid om te
stoppen (gezien bij de EditMode-tests: drie starts, één stop). Stop zo'n server eerst.

**Niet getest** op de Quest 3 of via Quest Link: enkel de editor in batchmode (gesimuleerde headset en controllers).

### 36.2 Variaties van personages en de nieuwe chirurgische verpleegkundige (change `character-variations`)

**Waarom.** Elke patiënt en elke collega was één van Liam's 18 vaste personages, dus dezelfde verpleegkundige stond twee
keer in de lobby. Nu is hoe een personage eruitziet data: een basismodel plus kleuren, delen, lengte en gewicht. De
inventaris (Liam's personages met driehoeken, slots en lengte, de download, wat de avatar leest) staat in `HANDOFF.md`,
sectie `character-variations`.

**De nieuwe verpleegkundige (Blender).** `Tools/Blender/nurse_surgical.py` (uitleg en argumenten in
`Tools/Blender/README.md`) maakt van de download `nurse-surgical-rigged/` (35.512 driehoeken, niet in Git) het model
`Assets/_Project/Art/Generated/Characters/NurseSurgical/NurseSurgical.fbx`:
- **Gewichten uit het bestand zelf:** Blender's FBX-import laat de skin van deze download vallen (de botten zijn
  `Null`-nodes). Het script leest de `Cluster`-deformers met Blender's eigen parser (`io_scene_fbx.parse_fbx`) en maakt er
  vertex groups van. Het skelet is dat van Liam (25 botten, `mixamorig:`-namen, dezelfde hiërarchie), met de koppen op de
  plaats van de botten van de download; gewichten van botten die Liam niet heeft (vingers, `Biped`) gaan naar het
  dichtste bot dat wel bestaat. De bind pose van de download ligt op zijn rug: het script zet hem rechtop.
- **Budget (hoogstens 3.000 driehoeken, gehaald: 2.853):** Body 1.176, Hands 215, Hair 294, Top 244, Bottom 214, Shoes
  126, Hat 146, Mask 106, Gloves 274. Ogen, wimpers, tanden en tong zijn weg (de ogen zijn geschilderd in de textuur van
  het gezicht), huid onder de kleren is weg, het gezicht krijgt een beschermd deel van het budget (anders smelt het weg),
  het gat van de mond wordt gesloten. Hoogstens 4 gewichten per vertex. Lengte 1,748 m.
- **Haar:** de download heeft ongeveer 100 haarkaartjes met alpha; die vallen uit elkaar bij het reduceren. In de plaats
  maakt het script een **haarschelp**: de hoofdhuid onder de muts plus de kruin, afgesneden op een haarlijn, met een knotje,
  8 mm opgeblazen en met een gegenereerde streng-textuur (256 px). De kleur komt uit het materiaal.
- **Losse delen:** `Body`, `Hands`, `Hair`, `Top`, `Bottom`, `Shoes`, `Hat`, `Mask`, `Gloves`. De handen zijn een apart
  deel omdat de handschoenen erover liggen: met handschoenen gaan de handen uit, zonder handschoenen de handschoenen.
  Haar, muts en masker hangen enkel aan `Head` (zodat `PlayerAvatar` ze met het hoofd wegklapt).
- **Texturen:** enkel de diffuse kaart, `Skin` 1024 px, de rest 512 of kleiner. `Top`, `Bottom`, `Hat` en `Hair` zijn
  grijze detailkaarten: de kleur komt uit het materiaal, zodat een variatie ze kan herkleuren.
- **Controle in Blender:** driehoeken, elke vertex gewogen, en een pose-check (de linkerarm 60 graden omlaag: mouw,
  handschoen en hand bewegen mee). Beeld: `docs/Screenshots/assets_update/nurse_surgical_blender_check.png`.

**Unity (`ProCommVR > Setup > Character Variations`, batchmode `ProCommVR.Editor.CharacterVariationsSetup.Run`).**
`Assets/_Project/Editor/CharacterVariationsSetup.cs` importeert de FBX (meters, assen zoals Liam's FBX, geen animaties,
geen blendshapes), maakt de URP Lit-materialen in `Assets/_Project/Materials/Characters/NurseSurgical/` (standaardkleuren
uit `NurseSurgical.json`), zet de import op **Humanoid** met de botmapping van Liam's `Nurse_Female_Scrubs`, en maakt de
prefab `Assets/_Project/Prefabs/Characters/NurseSurgical.prefab` met Liam's Animator Controller (verwezen, niet
gekopieerd), zonder root motion en zonder schaduwen. Daarna de variaties en de catalogus. Opnieuw draaien verandert
niets en maakt geen dubbele materialen (gecontroleerd: tweede run, 0 gewijzigde bestanden).

Valkuil die we tegenkwamen: Mecanim leest het skelet van een Humanoid-beschrijving als een T-pose die naar +Z kijkt. De
bind pose van de FBX kijkt naar -Z (zoals bij Liam; Unity's eigen avatar-setup draaide zijn skelet om). Met het skelet
zoals het in de FBX staat, speelde ze `Idle` met de rug naar voren en de armen omhoog. Daarom draait de setup in de
beschrijving enkel de heupen 180 graden om de verticale as (`TurnSkeletonToFaceForward`); de rest van het skelet draait
mee. De smoke test controleert dat ze in `Idle` naar voren kijkt met de armen omlaag.

**Datamodel** (`Assets/_Project/Scripts/Characters/`, namespace `ProCommVR.Characters`):

| Klasse | Wat |
| --- | --- |
| `CharacterVariation` (ScriptableObject) | `Id`, `Notes`, `BasePrefab`, `Category` (Patient, Staff, Visitor), `AgeGroup`, `Gender`, `HeightScale` (0,9 tot 1,1), `Weight` (0,85 tot 1,2), kleuren per slot (`Colors`: slotnaam en kleur), `HiddenParts` (objectnamen), `AllowedPoses` (Standing, Sitting, Lying), `AllowedInRoom1A` |
| `CharacterVariationCatalog` (ScriptableObject) | `Assets/_Project/Settings/Characters/CharacterVariations.asset`: de lijst, `Find(id)`, `AllowedInRoom1A()`, `OfCategory()` |
| `CharacterVariationApplier` (static) | `Apply(personage, variatie)`: delen uit, kleuren, lengte, gewicht; `ApplyAroundPivot` (houdt een punt op zijn plaats), `Restore`, de pivots `FeetPivot`, `HipsPivot`, `LyingContactPivot` |
| `AppliedCharacterVariation` (component) | Welke variatie het exemplaar draagt, en hoe het eruitzag ervoor (schaal, heupschaal, materialen, uitgezette delen), zodat opnieuw toepassen of `Restore` van het basismodel vertrekt. Geen `Update`: een variatie kost niets per frame |

- **Slot:** het stuk van de materiaalnaam na de laatste underscore (`NurseSurgical_Top` en `Nurse_Male_White_Top`: `Top`).
  Zo werkt dezelfde variatie op Liam's modellen en op de nieuwe verpleegkundige. Liam's slots verschillen per personage
  (`Gown`, `Cap`, `Coat`...), dus een slot is een vrije tekst die de setup tegen het basismodel controleert.
- **Kleuren:** in de editor een materiaal-asset per variatie en slot in `Assets/_Project/Materials/Characters/Variations/`
  (`<Id>_<origineel>.mat`, één keer gemaakt en daarna hergebruikt; nu 23), zodat scenes nooit ingebedde kopieën bewaren.
  In Play mode één gecachete kopie per bronmateriaal en kleur. Liam's materialen veranderen nooit.
- **Lengte:** uniforme schaal van de root. **Gewicht:** een schaal van het `Hips`-bot dwars op de wervelkolom (de as naar
  `Spine` blijft 1). Dat werkt even goed voor een staand als een liggend personage, en wat aan de botten hangt (het verband
  van Mr. X) schaalt mee. Afwijking van het design (dat zei: x en z van de root): x en z van de root zouden bij een liggende
  patiënt zijn lengte en dikte verwarren.
- **Pivot:** staand blijven de voeten op de vloer (schaal rond de root); liggend blijft het steunpunt op het matras
  (`LyingContactPivot`: onder de heupen, op de hoogte van het laagste punt van de mesh in de huidige pose).

**De eerste set (11 variaties, `Assets/_Project/Settings/Characters/Variations/`):**

| Id | Basis | Wat | In 1A |
| --- | --- | --- | --- |
| `Nurse_CapMask_Blue` | nieuwe verpleegkundige | muts, masker en handschoenen, blauw | nee |
| `Nurse_Cap_Green` | nieuwe verpleegkundige | muts zonder masker, groen | nee |
| `Nurse_NoCap_Blond` | nieuwe verpleegkundige | geen muts, masker of handschoenen, blond haar, lichtblauw (de speler) | nee |
| `Nurse_Tall_Teal` | nieuwe verpleegkundige | 1,06 lang, blauwgroen, donkerbruin haar zonder muts | nee |
| `MaleNurse_Navy` | Liam's `Nurse_Male_White` | marineblauwe kleren, bruin haar | nee |
| `Surgeon_Male_Green` | Liam's `Surgeon_Male` | groene schort, muts en broek | nee |
| `MrX_51` | Liam's `PatientX_Scenario1` | grijzend donker haar, gewicht 1,05 | ja |
| `MrX_51_Heavier` | idem | gewicht 1,12 | ja |
| `MrX_51_Taller` | idem | lengte 1,05 | ja |
| `Patient_OlderWoman` | Liam's `Patient_Female_Old` | grijswit haar, lila top | nee |
| `Patient_YoungerMan` | Liam's `Patient_Male` | zwart haar, olijfgroene top, gewicht 0,95 | nee |

`Nurse_Cap_Green` heeft een donkere haarkleur, maar haar haar zit onder de muts (het haar is dan uit, anders steekt de
schelp door de muts): de kleur geldt pas als iemand de muts uitzet.

**Een variatie toevoegen zonder code:** in `Assets/_Project/Settings/Characters/Variations/` een asset dupliceren (of
*Create > ProCommVR > Characters > Character Variation*), `Id`, basismodel, kleuren, delen, lengte en gewicht invullen en
het asset aan de lijst van `CharacterVariations.asset` toevoegen. Een shift-taak of builder kan het dan kiezen. (Voeg je
het toe in `SetupVariations` van de setup, dan maakt de setup het ook opnieuw na een reset.) Budget: elk basismodel
hoogstens 3.000 driehoeken; Liam's modellen hebben er 531 tot 699.

**In de scenes:**
- **Speler:** sectie 15 (`Nurse_NoCap_Blond`).
- **Prototype1, taak 1:** `AiShiftTask.PatientVariation` (een veld van de taak in `AiShift`, leeg = de look van het
  personage in de scene). `Prototype1CharacterSetup` (`Assets/_Project/Editor/`), aangeroepen door
  `Prototype1SceneBuilder` na `LiamPrototype1Setup.AddToScene`, zet `MrX_51` in taak 1 en past ze toe op Patiënt X, liggend,
  met het steunpunt op het matras (gemeten op een kopie in de Laying-pose, zoals Liam's `LyingPoseFit`). Zijn verband,
  gezicht, AI en patient view blijven: de variatie verandert enkel kleuren, lengte en gewicht.
- **Prototype1, lobby:** een lijst in `Prototype1CharacterSetup.LobbyStaff` (Liam's objectnaam naar variatie):
  `Lobby_Surgeon_Female` wordt `Nurse_CapMask_Blue`, `Lobby_Nurse_Female_Scrubs` wordt `Nurse_Cap_Green`,
  `Lobby_Nurse_Female_White` wordt `Nurse_Tall_Teal` (vervangen door de nieuwe verpleegkundige met Liam's `SwapCharacter`:
  zelfde plek, rotatie en `CharacterPose`, nieuwe naam `Lobby_<variatie>`); `Lobby_Surgeon_Male` draagt
  `Surgeon_Male_Green` en `Lobby_Nurse_Male_White` draagt `MaleNurse_Navy` (enkel herkleurd). Voeten op de vloer, gemeten
  in hun eigen pose. Dokters, patiënten, de portier en bezoekers blijven. Bij een vervanging komen Liam's
  gezichtscomponenten mee; de nieuwe verpleegkundige heeft geen blendshapes, dus `FaceController`, `FaceFromAnimator` en
  `TearDrops` gaan weg, en `HeadLookAt` (het hoofd draait naar de speler) krijgt de kijkrichting van haar eigen hoofd-bot.
- Alles gebeurt bij het bouwen: de opgeslagen scene toont het, en in Play mode draait er niets extra.

**Tests (2026-12-08, batchmode):** compile-check zonder fouten; `RunCharacterVariations` geslaagd (alle checks, ook de
GC-meting: mediaan 10 kB per frame met de variaties tegen 24 kB zonder, dus niets extra); `RunPlayerAvatar`,
`RunPovSwitch`, `RunEmotionHud`, `RunPatientViewTest`, `RunScenario01PatientPov`, `RunScenario01PatientPovShift`,
`RunShiftLoop`, `RunPrototype1` (echte AI-server, 112 checks), Liam's `RunScenario1Patient`, `RunPatientPovPlayThrough`
en `RunPatientPovPlusShift` geslaagd. Liam's `RunPatientPovPlus` faalt op de twee gezichtschecks van de verpleegkundige
(zie sectie 15). Screenshots in `docs/Screenshots/assets_update/`: `01-variations-nurses.png` (de vier
verpleegkundigen naast Liam's mannelijke verpleegkundige), `02-variations-nurse-close.png`, `03-variations-sitting.png`,
`04-variations-mrx-lying.png`, `05-variations-all.png`, `11-prototype1-patient-x-mrx51.png` en de drie
lobby-beelden `12-` tot `14-prototype1-lobby-*.png` (in edit mode; in die beelden staat de avatar van de speler in T-pose
bij de balie: in Play mode is hij onzichtbaar).

**Beperkingen en stijl:** de verpleegkundige is getextureerd en realistisch, Liam's personages zijn vlak en low-poly:
het team moet beoordelen of dat samen past. Van dichtbij is de reductie te zien (gezicht, haarschelp). Geen
gezichtsuitdrukkingen of knipperen (sinds sectie 36.3 wel: ze heeft Liam's 14 gezichts-blendshapes en zijn
gezichtscomponenten, de import zet blendshapes aan). In `Idle` staan haar voeten 11 mm onder de root (Liam's modellen 2 mm); in de lobby
meet de builder dat en zet hij haar op de vloer. **Niet getest** op de Quest 3 of via Quest Link.

### 36.3 Variatiemodellen uit Blender en het gezicht van de verpleegkundige (change `blender-variation-assets`)

**Waarom.** Met kleuren, lengte en een heupschaal (30.2) blijven het dezelfde vijf silhouetten. Nu maakt een script in
Blender van kopieën van Liam's personages modellen met een zwaarder of dunner lichaam, korter of voller haar en korte
mouwen, in zijn rig en budget, zodat ze zijn animaties en gezichten houden. Daarnaast kreeg de nieuwe verpleegkundige
een gezicht (de regressie in `RunPatientPovPlus` uit 30.2).

**Blender (uitleg en argumenten in `Tools/Blender/README.md`).**
- `Tools/Blender/character_variants.py` opent kopieën van `Patient_Male_Old`, `Patient_Male`, `Patient_Female`,
  `Patient_Female_Old` en `Nurse_Male_Scrubs` (Liam's bestanden worden enkel gelezen) en schrijft naar
  `Assets/_Project/Art/Generated/Characters/Variants/`: per basis `<Basis>_Gen.fbx` met vier extra shape keys, en voor
  `Patient_Male` en `Patient_Female` ook `<Basis>_ShortSleeves.fbx`. Liam's personages delen geen basismesh (329 tot 401
  vertices, andere volgorde), dus het script werkt per model, met regio's uit de botgewichten.
  - `Body_Heavy` en `Body_Thin`: langs de normalen, per regio (buik en heupen het meest, armen en benen minder, hoofd,
    handen en voeten niet), geschaald op de lengte. Maximaal ongeveer 6 cm (zwaar) en 2,4 cm (dun).
  - `Hair_Short` trekt de vertices die enkel bij het haar horen op de schedel; `Hair_Full` duwt ze naar buiten (ongeveer
    1,4 cm, tot 2,4 cm achteraan).
  - Korte mouwen: de vlakken van `Top` op de onderarmen gaan naar het `Skin`-slot (12 vlakken). Geen nieuwe vertices.
  - Elk bestand wordt opnieuw ingelezen en vergeleken met Liam's model: dezelfde 25 botten (namen en posities), vertices,
    driehoeken (531 tot 651), slots en vertex groups, 18 shape keys. Controlebeeld:
    `docs/Screenshots/assets_update/generated_blender_check.png`.
- `Tools/Blender/nurse_face.py` (gebruikt door `nurse_surgical.py`) geeft de verpleegkundige Liam's 14 gezichtsvormen
  (`Blink` tot `Grimace`, dezelfde namen als zijn `FaceController` verwacht). Het zoekt de ogen (de oogbollen), de neus en
  de lippen (het rood in de huidtextuur) en meet de maten van het gezicht zelf. Controlebeeld:
  `docs/Screenshots/assets_update/nurse_surgical_blender_check_faces.png` (Neutral, Happy, Angry, Sad, Surprised, Pain,
  Blink). De texturen en het driehoekenbudget (2.853) blijven gelijk.

**Unity.**
- `Assets/_Project/Editor/GeneratedCharactersSetup.cs` (aangeroepen door `CharacterVariationsSetup.Run`, ook apart via
  `ProCommVR > Setup > Generated Characters`): importeert de modellen zoals Liam zijn eigen modellen importeert (zijn
  normalen, blendshapes zonder eigen normalen) als **Humanoid met Liam's avatar** (*Copy From Other Avatar*, dus het
  skelet moet het zijne zijn) en **Liam's materialen** (dezelfde remaps als zijn FBX). Afwijking van het design: geen
  eigen URP-materialen, want Liam's materialen zijn al URP Lit en de variaties kleuren via kopieën (30.2). Daarna een
  vergelijking met Liam's model (botten, rustpose, bind poses, lengte binnen 1 cm, 18 blendshapes; anders stopt de setup)
  en per model een **prefab variant van Liam's prefab** in `Assets/_Project/Prefabs/Characters/Generated/` waarin enkel
  de mesh van zijn skinned renderer verandert. Zijn Animator, gezichtscomponenten en materialen blijven dus.
- `CharacterVariation` heeft een lijst `BlendShapes` (`BlendShapeWeight`: naam en gewicht 0 tot 100), op elke skinned
  mesh die de vorm heeft. `CharacterVariationApplier`: heeft het model `Body_Heavy` en `Body_Thin`
  (`HasBodyShapes`), dan wordt het gewicht een blendshape in plaats van de heupschaal: 1 is niets, 1,2 is `Body_Heavy` 100,
  0,85 is `Body_Thin` 100, lineair ertussen (`BodyShapeWeights`). Een `Body_Heavy` of `Body_Thin` in de lijst wint.
  `AppliedCharacterVariation` onthoudt de gewichten van ervoor, zodat opnieuw toepassen en `Restore` van het basismodel
  vertrekken. Liam's modellen en de verpleegkundige hebben geen lichaamsvormen en houden de heupschaal.
- De verpleegkundige: de import zet blendshapes aan (zonder eigen normalen) en de prefab krijgt Liam's
  `FaceController` (met zijn `FacePresets`), `FaceFromAnimator`, `HeadLookAt` en `TearDrops`, gebakken op haar eigen
  gezicht. Liam's `PerceivedNurse` vindt de `FaceController` op de avatar van de speler (een variant van haar prefab).
  Prototype1 is opnieuw gebouwd, zodat de verpleegkundigen in de lobby geen dubbele `HeadLookAt` hebben.

**De nieuwe variaties (8, geen enkele mag Mr. X in kamer 1A zijn):**

| Id | Model | Wat |
| --- | --- | --- |
| `Gen_OldMan_Heavy` | `Patient_Male_Old_Gen` | gewicht 1,16 (`Body_Heavy` 80), grijs haar |
| `Gen_OldMan_Bald` | `Patient_Male_Old_Gen` | kaal: `Hair_Short` 100 en het haar in de kleur van zijn huid, gewicht 0,92 |
| `Gen_Man_Thin_FullHair` | `Patient_Male_Gen` | gewicht 0,87 (`Body_Thin` 87), `Hair_Full` 100, donker haar |
| `Gen_Man_ShortSleeves` | `Patient_Male_ShortSleeves` | korte mouwen, gewicht 1,06 |
| `Gen_Woman_ShortHair` | `Patient_Female_Gen` | `Hair_Short` 100, lichtbruin |
| `Gen_Woman_ShortSleeves_Heavy` | `Patient_Female_ShortSleeves` | bezoeker, korte mouwen, gewicht 1,12 |
| `Gen_OldWoman_FullHair` | `Patient_Female_Old_Gen` | `Hair_Full` 70 (bij 100 te puntig), grijs, gewicht 1,06 |
| `Gen_MaleNurse_Heavy_ShortHair` | `Nurse_Male_Scrubs_Gen` | personeel, gewicht 1,10, `Hair_Short` 60, blauwe scrubs |

Beslissing: Patiënt X in 1A blijft Liam's `PatientX_Scenario1` (met het verband en zijn eigen look); de gegenereerde
modellen worden nog nergens in een scene gezet, enkel in de catalogus. Een builder of shift-taak kan ze kiezen.

**Clipping-check (voor latere tests, ook `prototype1-asset-tests`).** `Assets/_Project/Editor/Testing/CharacterClipping.cs`,
namespace `ProCommVR.Editor.Testing`:
- `CharacterClipping.Check(personage, obstakels, tolerantie = 0,02)` bakt elke actieve skinned mesh (en actieve gewone
  meshes, zoals een verband) in de huidige pose en geeft een `ClipResult`: `Passed`, `VerticesOver`, `WorstDepth`,
  `WorstObstacle`, `WorstPoint`, `PerObstacle` (aantal en diepte per obstakel) en `Summary()` voor de log.
- Obstakels (`ClipObstacle`): `Floor(hoogte)`; `Support(naam, hoogte, voetafdruk, maxDiepte)` voor een zitvlak of matras
  (een vertex boven de voetafdruk en lager dan het vlak, tot `maxDiepte` diep); `Solid(naam, wereldbox)` of
  `Solid(naam, transform, lokale box)`; `FromCollider(collider)`; `PartsAbove(meubel, hoogte, naam)` maakt van de
  meshdelen boven een hoogte (rugleuning, hoofd- en voeteinde) aparte boxen, zodat de ruimte ertussen vrij blijft.
- Hulpjes: `WorldVertices`, `LowestOver(personage, voetafdruk)`, `RendererBounds(object)`.

**Test `RunGeneratedCharacters`** (`PlayModeSmokeTest.GeneratedCharacters.cs`, XRTest, geen AI-server, met
`-smokeTestScreenshots`): de catalogus (elk model gebruikt, zwaarder en dunner, kort, kaal, vol haar, korte mouwen),
elke prefab (Liam's avatar en controller, 18 blendshapes, 25 eigen botten, gezichtscomponenten, budget, Liam's
materialen), dan in Play mode in Liam's `PatientRoom_Single` (zijn bed en stoel) op een vloer: elke variatie staand in
`Idle` (voeten op de vloer), `Sitting` op de stoel (iedereen) en `Laying` op het bed (patiënten, met Liam's
`LyingPoseFit`), telkens met de clipping-check (vloer, zitvlak, matras, de delen van stoel en bed, 2 cm), en in elke pose
dezelfde botposities als Liam's basismodel (verschil 0,0 mm). De check zelf wordt ook getest: 6 cm lager faalt op het
zitvlak en op het matras. `RunCharacterVariations` controleert voor een model met lichaamsvormen de blendshapes in plaats
van de heupschaal.

**Een nieuw variatiemodel maken:** de basis aan `BASES` in `character_variants.py` toevoegen (met `sleeves=True` als hij
lange mouwen heeft), het script draaien, het model en Liam's basis toevoegen aan `GeneratedCharactersSetup.Models`, een
variatie in `GeneratedVariations` van `CharacterVariationsSetup` (of een asset met de hand), en
`ProCommVR > Setup > Character Variations` draaien. Werkt enkel voor Liam's personages met één mesh en zijn 25 botten.

**Tests (2026-12-08, batchmode):** beide Blender-scripts eindigen met `all checks passed` (de texturen van de
verpleegkundige zijn byte voor byte gelijk gebleven); compile-check zonder fouten; na het herbouwen van Prototype1:
`RunGeneratedCharacters` (113 checks), `RunCharacterVariations` (279), Liam's `RunPatientPovPlus` (61/61, de
verpleegkundige lacht en kijkt streng), `RunPlayerAvatar` (22) en `RunPrototype1` (echte AI-server) geslaagd.
Screenshots in `docs/Screenshots/assets_update/`: `generated_blender_check.png`, `nurse_surgical_blender_check_faces.png`,
`generated_lineup*.png` (de acht staand), `generated_Gen_*_sitting.png` en `_laying.png` (een keuze), en
`nurse_face_joy_unity.png` en `nurse_face_anger_unity.png` (de verpleegkundige door de ogen van de patiënt).

**Beperkingen en beeldkwaliteit (eerlijk):** op 531 driehoeken is een zwaarder lichaam vooral een dikkere buik en
heupen; van opzij zie je de vlakken. `Hair_Full` bij de oudere vrouw maakt haar krullen puntig (daarom 70). Bij de
oudere man raakt `Hair_Short` de schedel nergens (zijn haar is een dunne laag): kaal werkt door de haarkleur gelijk te
zetten aan de huid. De korte mouwen stoppen aan de bestaande rand van de mesh boven de elleboog, zonder zoom. De glimlach
van de verpleegkundige is bescheiden en de lippen vervormen een beetje (lage resolutie rond de mond); boos leest wel
duidelijk. `HeadLookAt` op de avatar van de speler draait het hoofd naar de camera; in de eerste persoon is dat hoofd
weggeklapt, in de patient view kijkt ze zo naar de patiënt. **Niet getest** op de Quest 3 of via Quest Link.

### 36.4 Wilde planten bij Joy in kamer 1A (change `joy-new-plants`)

**Waarom.** Bij Joy groeiden in de patient view drie Kenney-potplanten in kamer 1A: een meubelwinkel, geen natuur die de
kamer binnenkomt. Nu groeien er bosjes wilde planten en gras uit de gedownloade natuurkit
(`birch-tree-nature-scene-game-ready-pbr-2k/`, niet in Git). Enkel in Prototype1: `Scenario01_PatientRoom`,
`ShiftHospital` en `PatientViewTest` houden de Kenney-planten.

**Blender.** `Tools/Blender/plants_grasskit.py` (uitleg in `Tools/Blender/README.md`) werkt op een kopie van de download.
De scene is een verstrooiing uit Unreal (899 objecten): 8 unieke plantmeshes, elk vele keren herhaald. Per mesh houdt het
script het eerste exemplaar, in zijn eigen grootte, zonder draaiing, met het draaipunt in het midden van de voet (laagste
punt op 0), en schrijft naar `Assets/_Project/Art/Generated/Plants/`:
- `GrassKit.fbx` met `Foliage_0` tot `Foliage_7`: 0 en 1 graspollen, 2 en 3 paardenbloemen, 4 en 6 madeliefjes, 5 hoog
  gras, 7 klaver (plat). 40 tot 471 driehoeken per mesh, 1.415 samen; driehoeken en maten gelijk aan de tabel van het
  design.
- `GrassKit_BaseColor.png`: 1024 x 1024 RGBA, de basiskleur met de opacity-kaart in alpha. Geen normal-, AO- of
  roughnesskaart (Quest-budget).
- `GrassKit.json` (per mesh: bron, aantal exemplaren, driehoeken, maten). Controlebeeld:
  `docs/Screenshots/assets_update/plants_grasskit_blender_check.jpg`.

**Unity (`ProCommVR > Setup > Joy Plants`, batchmode `ProCommVR.Editor.JoyPlantsSetup.Run`).** `Editor/JoyPlantsSetup.cs`:
- De textuur: alpha uit het bestand, *Alpha Is Transparency* (vult de kleur van doorzichtige pixels op, geen donkere
  randjes), mipmaps die de dekking bewaren bij cutoff 0,4 (de blaadjes worden van ver niet dunner), clamp.
- Het materiaal `Materials/Plants/GrassKit.mat`: URP Lit, opaak met alpha clipping (cutoff 0,4, geen sortering), beide
  kanten, ontvangt geen schaduwen, mat (geen highlights of reflecties), GPU instancing.
- De FBX: meters, geen materialen, animaties of colliders. De setup controleert dat elke mesh de hoogte uit Blender heeft
  en op y 0 begint (assen en schaal kwamen goed door), anders stopt ze.
- Drie bosjes als prefab in `Prefabs/Plants/`: `JoyPlant_A` (hoog gras met paardenbloemen en klaver, 0,92 m, 8 stukken,
  1.098 driehoeken), `JoyPlant_B` (madeliefjes in gras, 0,70 m, 7 stukken, 1.055) en `JoyPlant_C` (paardenbloemen met
  gras en klaver, 0,55 m, 8 stukken, 908). De stukken staan als data in `JoyPlantsSetup.Clusters` (mesh, plek, draaiing,
  breedte, hoogte). Is een bosje breder dan 0,35 m vanaf het midden, dan trekt de setup de stukken naar binnen. Geen
  schaduwen. `JoyPlantsSetup.Measure` geeft straal, hoogte en driehoeken.

**Prototype1.** `EmotionWorldSetup.AddPlant` heeft een tweede vorm met een prefab: zelfde groeien en wiegen (3 graden),
geen schaduwen, het draaipunt op het vloerpunt en het laagste punt precies op de vloer. De vorm met een Kenney-model
blijft voor de andere scenes. `Prototype1SceneBuilder.BuildEffects` zet de drie bosjes op dezelfde kandidaat-punten als
vroeger, maar elk met zijn eigen voetafdruk: straal plus wat het wiegen bovenaan verplaatst (hoogte maal sin 3 graden) plus
2 cm moet vrij zijn van meubels, muren en het bed, minstens 0,8 m van de plek van de speler, minstens 1,2 m van elkaar en
weg van de deur (`Door_1A`: een deurbreedte plus de straal vanaf het midden van de deur, zodat de deur kan draaien). De
log noemt elk geplaatst bosje. Resultaat: A en B in de twee hoeken bij het raam, C rechts halverwege de kamer.

**Budget:** geen nieuw licht (de zonnestraal blijft het enige extra licht van Joy), geen nieuwe deeltjes, geen schaduwen;
drie bosjes samen 3.061 driehoeken, die enkel getekend worden zolang Joy te zien is (bij gewicht 0 staan ze uit).

**Afwijkingen van het design:** 7 of 8 stukken per bosje in plaats van 3 tot 6 (met 5 of 6 zagen ze er dun uit; het
budget van 1.500 driehoeken per bosje blijft ruim gehaald). Wiegen ongewijzigd op 3 graden: de rand van de voet zakt
daardoor tot ongeveer 1,5 cm in de vloer, binnen de 2 cm van de spec.

**Tests.** Nieuwe smoke test `RunJoyPlants` (`Editor/Testing/PlayModeSmokeTest.JoyPlants.cs`, geen gesprek nodig: de
controller van de patient view staat even stil en Joy gaat rechtstreeks aan op de anchors): drie bosjes uit de natuurkit
met `GrassKit.mat`, geen Kenney-model meer; uit bij gewicht 0; groeien (half gewicht is halve grootte) tot de gebouwde
grootte; wiegen; de voet blijft binnen 2 cm van de vloer tijdens het wiegen; geen vertex meer dan 2 cm in meubels, bed,
patiënt of muren (`CharacterClipping` tegen de obstakels van de kamer, en de check faalt wel als een bosje in het bed
staat); niet op de plek van de speler, niet in de badkamer, niet voor de deur; budget (hoogstens 1 extra licht, 200
deeltjes, geen schaduwen, 1.500 driehoeken per bosje). In `RunPrototype1` controleert het Joy-deel nu precies drie bosjes
uit de natuurkit, op de vloer binnen 2 cm. Gedraaid op 2026-12-08 vóór Jalils vraag om niet meer te testen:
`RunJoyPlants`, `RunPrototype1` (echte AI-server, 115 checks) en `RunEmotionWorld` geslaagd. Daarna enkel de
compile-check. Screenshot: `docs/Screenshots/assets_update/prototype1-joy-plants.jpg` (vanachter de plek van de speler,
zonder de kleurfilter van de patient view). **Niet getest** op de Quest 3 of via Quest Link: hoe het alpha clipping van
het gras er in de headset uitziet (flikkeren op afstand, MSAA) en de frame-kost zijn nog te bekijken.

### 36.5 Live plattegrond en GPS (change `ward-map-gps`)

**Waarom.** De plattegrond op de muur was een vaste afbeelding met oranje punten: *You are here* stond waar het bord hangt,
de kamernummers waren moeilijk te lezen en de stijl paste niet bij de HUD. Wie wegwandelde van het bord, had geen hulp meer
om kamer 1A of de dokter te vinden.

**Data** (`Scripts/Navigation/WardNavigationData.cs`, asset `Settings/Navigation/WardNavigation.asset`). Runtime-code kan
Liam's `UWardLayout` (editor) niet lezen, dus `Editor/WardNavigationSetup.EnsureData` bakt het plan in een
ScriptableObject, bij elke rebuild van Prototype1 opnieuw (verandert Liam de afdeling, dan volgt de kaart vanzelf):
- 54 rechthoeken: de 15 patiëntkamers (nummer richting de buitenmuur), de kernruimtes met een Engelse naam (Lobby, Staff
  room, Medication, Stairs, WC, Family room, Briefing room), de drie gangen, de balie en de liften (*Fixture*), alle deuren
  en de doorgang van de hal naar de gang (*Door*).
- De omrekening wereld naar plan (oorsprong en twee assen uit `UWardLayout.ToUnity`).
- Drie doelen (id, label, punt), meegegeven door `Prototype1SceneBuilder`: `reception` = de startplek aan de balie (23,85 /
  15,85), `room_1A` = de gespreksplek aan het voeteneind van het bed (3,05 / 9,67), `doctor` = de dokter (28,2 / 13,4).
- Een routegraaf van 60 knopen en 186 lijnen: een knoop voor en achter elke deur die opengaat (op de middellijn van de gang),
  de uiteinden en hoeken van de gangen, het midden van de lobby, de vier hoeken van de balie, twee punten van de doorgang
  en de drie doelen. Lijnen enkel tussen knopen in dezelfde ruimte die niet door de balie of een lift gaan
  (`LineClear`, 0,3 m marge).

**Runtime** (namespace `ProCommVR.Navigation`):

| Component | Wat |
| --- | --- |
| `WardNavigation` | Eén per scene. Het doel volgens de shift: *Lobby* de balie; *Running* de kamer van de taak (`room_` + `AiShiftTask.Room`); *ToDoctor* en *Debrief* de dokter; *Report*, *Finished* de balie. Enkel herberekend bij een `StageChanged` van `AiShift` of `PrototypeFlow`; `TargetChanged` enkel bij een echte wissel. Elke frame de positie en kijkrichting van de camera op het plan. |
| `WardRoute` | Dijkstra één keer per doel, vanaf het doel (elke knoop kent zijn afstand en de volgende knoop). Tijdens het wandelen enkel de beste eerste knoop (in de ruimte van de speler, rechte lijn zonder balie of lift, plus de afstand tot het doel); de routepunten worden enkel herbouwd als die knoop wisselt. Alle buffers bij de start gemaakt: geen allocaties per frame. |
| `WardPlanDrawing` | Tekent het plan als UI-rechthoeken (geen textuur, scherp in VR), voor de muurkaart en de minimap. |
| `WardMap` | De live punten van de muurkaart: oranje *You are here* volgt de speler met `Vector2.SmoothDamp` (0,15 s; een sprong van meer dan 4 m, zoals een teleport, springt mee), het groene doelpunt en de naam van het doel in de legende wisselen met het doel. |
| `GpsSign` | De GPS bovenaan het zicht: een rond blauw verkeersbord met een witte pijl die de richting aangeeft (hieronder). Verving `GpsMinimap` op 2026-12-15. |

**Muurkaart** (`WardMapAndAmbienceSetup.AddMap`, zelfde plek in de builder). World-space canvas van 1,6 x 1,1 m (1 eenheid =
1 mm) op dezelfde muur, midden op 1,62 m: donker paneel met afgeronde hoeken, titel *WARD MAP*, het plan op 28 eenheden per
meter (1,18 x 0,78 m), patiëntkamers licht, gangen en de hal grijs, andere ruimtes donkerder, muren als donkere lijnen
tussen de vlakken, deuren als openingen. Kamernummers vet op 40 eenheden (hoofdletters ongeveer 28 mm, leesbaar op 1,5 m),
namen op 30. Legende rechts: oranje *You are here*, groen *Your target:* met de naam van het doel, *Patient rooms*,
*Corridors*. De punten staan in een eigen canvas, zodat bewegen het plan niet opnieuw opbouwt. "TASK 1" staat nu in het
groen onder het doelpunt in kamer 1A en is nog altijd enkel zichtbaar zolang de taak loopt (`AiShift`).

**GPS: het bord** (`GpsSign`, gebouwd door `GpsSignSetup.AddToScene`, aangeroepen door `WardNavigationSetup.AddToScene`).
Sinds 2026-12-15 (vraag van Jalil) geen minikaart meer, maar een rond blauw verkeersbord met een witte rand en een witte pijl
(het bord "verplichte rijrichting rechtdoor", naar een referentiebeeld van Jalil). De pijl geeft enkel een richting aan.
- Het model komt uit Blender: `Tools/Blender/gps_sign.py` (uitleg in `Tools/Blender/README.md`) maakt
  `Art/Generated/Navigation/GpsSign.fbx` met drie meshes: `Disc` (de blauwe plaat), `Rim` (de witte rand, 6 mm verheven) en
  `Arrow` (de pijl, 6 mm verheven, oorsprong in het midden van het bord). 2.704 driehoeken. Controlebeelden:
  `docs/Screenshots/gps_sign/blender_gps_sign_*.png`.
- In Unity: een world-space canvas van 110 x 88 mm op 1,1 m (1 eenheid = 1 mm) met daarin het bord (64 mm doorsnede, ongeveer
  3,3 graden) en eronder de naam van het doel op een donker pilletje (overlay-materialen van de emotie-HUD). De drie delen zijn
  gewone `MeshRenderer`s met de shader `ProCommVR/Mesh Overlay` (`Shaders/MeshOverlay.shader`): ZTest Always zoals de andere
  HUD's, vlakke kleur met wat donkerder schuine kantjes (geen licht nodig); de volgorde komt uit de render queue
  (`Materials/UI/GpsSign_Blue.mat` 4000, `GpsSign_White.mat` 4001). De setup meet aan welke kant van de plaat de pijl staat
  en draait het model zodat de voorkant naar het oog wijst.
- De pijl: richt op het eerste punt van de route (`WardNavigation.Route`) dat meer dan 0,8 m (plan) van de speler ligt, zodat
  hij niet ronddraait als de speler over een knoop loopt. De hoek tussen de kijkrichting en dat punt, op de vloer
  (`GpsSign.TurnTo`, + is rechts), draait de pijl in het vlak van het bord: omhoog is rechtdoor, rechts is rechtsaf, onder is
  omkeren. Afgevlakt met 0,12 s. Kijkt de speler recht naar beneden, dan telt de bovenkant van het hoofd als kijkrichting.
- Plaats: zolang de statuslijn (`TalkStatusHud`) zichtbaar is, hangt de GPS er vast onder (zelfde oriëntatie, 14 mm
  tussenruimte), zodat ze nooit overlappen. Anders volgt hij het hoofd zelf op 13 graden boven het midden.
- Verborgen zolang het keuzepaneel Regular/Dev toont, in de patient view, tijdens een fade of het zwarte eindscherm en tijdens
  de nabespreking (`GpsSign.ShouldShow`). Terwijl de patiënt spreekt: 40% alpha (canvas via `CanvasGroup`, het bord via een
  property block op `_Alpha`).
- Per frame enkel de plaats van het paneel en de draaiing van de pijl, geen allocaties; de tekst enkel bij een nieuw doel.
- De bestaande scenes (Prototype1 en Prototype1_LOD) kregen het bord met een eenmalige wissel van het GPS-object (zelfde
  verwijzingen), zonder de scenes opnieuw te bouwen. `GpsMinimap` is verwijderd.

*Tot 2026-12-15* was de GPS een minikaart (`GpsMinimap`): een donker paneel van 150 x 112 mm met het plan heading-up, de route
als groene lijnstukken en een chevron op de rand naar het doel. Zie de git-geschiedenis voor de code.

**Afwijkingen van het design (en waarom).**
- 60 routeknopen in plaats van ongeveer 30: elke deur krijgt twee knopen, zodat de route vanuit elke kamer klopt. Dijkstra
  draait enkel bij een nieuw doel, dus de kost blijft verwaarloosbaar.
- De doelen zijn ook knopen, en de route kiest de eerste knoop met de kortste totale weg (niet de dichtste knoop): geen
  stukje terug als de dichtste knoop achter de speler ligt.
- Het doel *reception* is de startplek naast de balie (waar de computer staat), niet het midden van de balie.
- De GPS hangt op 13 graden in plaats van ongeveer 9: zo zit hij net onder de statuslijn en verder van het midden van het zicht.
- De randpijl is groen (de kleur van het doel in de legende), niet oranje (oranje is "jij").
- Klippen met een stencil-`Mask` in plaats van code die rechthoeken verbergt.
- Extra: verborgen zolang het keuzepaneel van de modus toont.

**Tests.** Nieuwe smoke test `RunWardNavigation` (`Editor/Testing/PlayModeSmokeTest.WardNavigation.cs`, zonder AI-server):
doel balie in de lobby, GPS verborgen bij het keuzepaneel en zichtbaar erna, punt binnen 0,5 m van de balie en van kamer 1A,
na de start doel kamer 1A met een route die daar eindigt, het punt volgt tijdens het wandelen, geen garbage per frame (120
frames wandelen tegen 120 frames stilstaan, mediaan binnen 512 B), GPS onder de statuslijn zonder overlap (ook na 70 graden
draaien), verborgen in de patient view (enkel als de AI-server het gesprek laat starten, anders wordt de regel gecontroleerd),
doel dokter na het gesprek en verborgen op het zwarte scherm. Screenshots `ward-map`, `ward-gps`. `RunPrototype1` controleert
nu de muurkaart met live punten in plaats van oranje sprites. **Niet gedraaid** (op vraag van Jalil, 2026-12-08): enkel de
compile-check en de builder (geen fouten of waarschuwingen; de routegraaf is buiten Unity nagerekend met een script).
Op 2026-12-10 wel één keer gedraaid voor screenshots (zonder AI-server): alles slaagt behalve de GC-check. In de
editor alloceert Prototype1 stilstaand al een mediaan van 208.584 B per frame, en tijdens het wandelen 460.578 B. De
oorzaak is nog niet onderzocht: het kan de testomgeving zijn (gesimuleerd wandelen, editor) of de kaart en de GPS. Op de
screenshot in de lobby ligt de GPS over de tekst van de knop *Start shift* (*point at ... trigger*).
**Niet getest** op de Quest 3 of via Quest Link: de leesbaarheid van de GPS in de headset en of de stencil-mask er goed knipt.

*Het bord (2026-12-15).* `RunWardNavigation` controleert nu het bord in plaats van de minikaart, en in de gang ook de pijl:
na de start wijst hij langs de route; naar de route gedraaid wijst hij recht omhoog (0,0 graden); 60 graden naar rechts
gedraaid wijst hij 60 graden naar links (-60,0), 60 graden naar links gedraaid 60 graden naar rechts (60,0), weggekeken
naar achteren (-120,0). Screenshots `gps-sign-*` en een overzicht `docs/Screenshots/gps_sign/gps_sign_overview.png`.
Gedraaid zonder AI-server: alle checks slagen behalve de bekende GC-check (stilstaand mediaan 347.672 B per frame, wandelend
360.684 B, dus 13 KB meer; met de minikaart op 2026-12-10 was dat 252 KB meer). `GpsSign` zelf alloceert per frame niets
(nagelezen), de oorzaak van de rest is nog niet onderzocht. **Niet getest** op de Quest 3 of via Quest Link: de grootte en
leesbaarheid van het bord in de headset.

### 36.6 Werkende deuren op het pad van Prototype1 (change `working-doors`)

**Waarom.** De deuren van de afdeling deden niets: Liam's deuren waren dichte decoratie en de builder van Prototype1 draaide
de deur van kamer 1A voorgoed open. Nu gaan de deuren op het pad open met een knop ernaast, zoals een verpleegkundige ze de
hele dag opent.

**Het model (Blender).** `Tools/Blender/door_split.py` (uitleg in `Tools/Blender/README.md`) zoekt in een kopie van Liam's
deur (`Assets/ThirdParty/Sketchfab/HospitalDoor_anasrar/source/untitled.fbx`) het kozijn en het deurblad. Resultaat:
`RESULT no-split`. Het model heeft geen kozijn: het is één deurblad (in de scene 1,21 x 2,10 m) met een glaspaneel (het
materiaal `Frame` is de rand van het glas, binnen het blad), het glas en vier stukken klink. Er is dus niets te splitsen en
er staat geen FBX in `Assets/_Project/Art/Generated/Doors/`: het hele model draait rond het scharnier (beslissing 5 van
het design). Controlebeeld: `docs/Screenshots/assets_update/door_split_blender_check.jpg` (rode staaf = scharnieras).

**Scharnier aan de goede kant.** De setup meet waar de klink zit (het submesh met het materiaal `Handle`) en zet het
scharnier aan de andere kant. In Liam's model zit de klink aan -x van de houder, dus het scharnier aan +x. De oude
`OpenDoor` (en de aanname "scharnier aan -x" in Liam's `UWardSceneTests`) draaide de deur rond de kant van de klink.
In Prototype1 draaien de drie deuren nu rond de juiste kant; `ShiftHospital` gebruikt nog de oude `OpenDoor` (niet
aangepast, buiten de scope).

**Geluid.** `Tools/Audio/make_door_sounds.py` (enkel de standaardbibliotheek van Python, vaste seeds) maakt
`Audio/Placeholder/Door_Open.wav` (klik van de klink, de klink veert terug, zacht geruis van lucht, 1,0 s) en
`Door_Close.wav` (geruis, doffe bons tegen het kozijn op 1,15 s, klik van de klink, 1,5 s). 22.050 Hz, mono, piek -6 dBFS.
Gegenereerd, dus geen auteursrecht. Import (door `WardDoorSetup.EnsureSounds`): mono, ADPCM, decompress on load.

**Runtime** (namespace `ProCommVR.Navigation`, `Scripts/Navigation/`):

| Component | Wat |
| --- | --- |
| `SwingDoor` | Op Liam's deurhouder. Toestanden *Closed*, *Opening*, *Open*, *Closing*; `Open()`, `Close()`, `Toggle()`. Het blad (een draaipunt op de scharnieras met het model erin) draait in 1,2 s naar 90 graden de kamer in, met ease in en out. Na 6 s gaat de deur vanzelf dicht, behalve als de `CharacterController` van de speler in de deuropening staat (opening plus de zwaaizone, 0,35 m de gang in): dan begint de wachttijd opnieuw. Stapt de speler erin terwijl de deur sluit, dan gaat ze weer open. Een tweede druk sluit eerder (niet als de speler in de opening staat). De blocker (box-collider over de opening, 0,2 m diep) staat enkel aan zolang het blad minder dan 12 graden open staat: een open deur houdt de speler en de teleportstraal nooit tegen, een dichte altijd. Eén `AudioSource` (3D, spatial blend 1, 1 tot 12 m, logaritmisch) speelt het open- of sluitgeluid. Events `Opened`, `Closed`. Geen allocaties per frame (`OverlapBoxNonAlloc` met een vaste buffer). |
| `ClickableDoor` | (sinds 2026-12-16, vervangt `DoorButton`) Op de deurhouder, naast een `XRSimpleInteractable` met twee colliders: de blocker en een box rond het blad (`Click Area (leaf)`, draait mee). Laser op de deur + trigger roept `Toggle()` op. De twee hintbordjes op het blad worden geel zolang de straal op de deur staat en kort groen bij een druk (property block). `Press()`, `Presses`, `IsHovered` ook voor tests. |
| `WardDoorList` | ScriptableObject `Settings/Navigation/WardDoors.asset`: per deur het pad onder `Hospital` (bv. `Floor1/Door_1A`), openingshoek, seconden tot het sluiten, open bij de start, hoogte van het hintbordje (`SignHeight`, 1,1 tot 1,7 m, standaard 1,45), notitie. |

**Setup** (`Editor/WardDoorSetup.cs`, menu *ProCommVR > Setup > Ward Doors (list and sounds)*):
- `EnsureList` maakt de lijst als ze ontbreekt, met de deuren op het pad: `Floor1/Door_1A`, `Core/Door_Briefing_Hall`,
  `Core/Door_Briefing_Corridor`. Een bestaande lijst wordt nooit overschreven: het team past ze aan.
- `AddDoorsOnRoute` volgt de route van de GPS (`WardRoute` over `WardNavigation.asset`) van de balie naar kamer 1A, van
  de balie naar de dokter en van kamer 1A naar de dokter, en voegt elke deur die de route kruist en nog niet in de lijst
  staat toe (gesloten deuren nooit). Resultaat nu: enkel `Door_1A` en `Door_Briefing_Hall` liggen op de routes; de hal en
  de gangen zijn open doorgangen, dus er kwam geen deur bij. `Door_Briefing_Corridor` blijft in de lijst (de andere deur
  van de dokter, uit het design).
- `MakeWorking(hospital, list)` maakt per deur: het draaipunt `Leaf (hinge)` met Liam's `Fit` erin, de blocker, de
  `Door Sound`, `SwingDoor`, en een knop op beide kanten van de muur (`Door Button (corridor side)`, `(room side)`): een
  stalen opbouwdoosje van 12 x 20 cm (3,5 cm diep, voor de accentstreep van de gang), de knop van 7,5 cm (het hele doosje
  vangt de laser) en het label "Door". Plaats: 0,25 m naast de opening aan de kant van de klink, op 1,1 m. Staat daar iets
  (een collider van een muur of de patiëntenkaart, of een bord zonder collider), dan schuift de knop dichter bij de
  opening (tot 4 cm ertussen) en anders naar de kant van het scharnier. In kamer 1A staat de tussenmuur met 1B 17 cm
  naast de opening: de knop binnen hangt daar 0,10 m van de opening. Liam's statische vlaggen gaan van de deur af.
- Een andere builder gebruikt hetzelfde: `WardDoorSetup.MakeWorking(hospital, WardDoorSetup.EnsureList())`.

**Update 2026-12-16 (Jalil): klikken op de deur zelf.** Gevraagd door Jalil: de deur gaat open door erop te klikken,
met een tekst en een plaatje van de knop op de deur. De knoppen op de muur (`DoorButton`, `DoorButton.mat`,
`DoorButtonPlate.mat`) zijn weg. `MakeWorking` geeft elke deur nu:
- Een `XRSimpleInteractable` op de houder met de blocker en een box rond het blad als colliders (de box hangt aan het
  blad: ook een open deur vang je met de laser, een tweede klik sluit ze vroeger).
- Twee hintbordjes, één op elke kant van het blad (`Door Hint (corridor side)`, `(room side)`), op de hoogte uit de
  lijst (1,45 m) aan de kant van het scharnier, 14 cm van de rand: vrij van het paneel en de klink. Elk bordje: een
  plaatje van een controller met de trigger in oranje en een pijl "trek" (`Art/Generated/Navigation/DoorHint_Trigger.png`,
  gemaakt door `Tools/Blender/door_trigger_hint.py`) en de tekst "Pull the / trigger / to open" (TextMeshPro, drie
  regels). Het vlak van het blad wordt gemeten met een straal tegen de driehoeken van Liam's deurmodel (het model heeft
  ook een kozijn zo diep als de muur: de randen van de bounds zouden het bordje voor de deur laten zweven). Licht
  emissief, zodat het ook in een donkere kamer leesbaar is.
- `ClickableDoor` (zie de tabel). `RunWardDoors` test nu: geen `Door Button` meer, twee bordjes op het blad met de juiste
  tekst en het plaatje, hover kleurt het bordje, een klik op het bordje opent, de bordjes draaien mee met het blad, en
  verder alles van hierboven (open binnen 1,5 s, geluid, blocker, doorlopen, wachten in de opening, vanzelf dicht).
  Screenshots in `docs/Screenshots/door_click/`.

**Prototype1.** `Prototype1SceneBuilder` roept `OpenDoor` niet meer aan (verwijderd): de deur van 1A is bij de start
dicht. Na het bakken van de navigatiedata komen de routecheck en `MakeWorking`. Tijdens het plaatsen van de
emotie-effecten in 1A staat de deur even open (waar het blad zwaait blijft vrij, zoals voordien) en daarna weer dicht: de
planten van Joy staan op exact dezelfde plek. `PrototypeFlow` teleporteert de speler naar de patiënt en naar de dokter,
dus een dichte deur blokkeert de flow nooit.

**Afwijkingen van het design (en waarom).**
- Geen gesplitst model: Liam's deur heeft geen kozijn (zie hierboven); het hele model draait, zoals beslissing 5.
- Het scharnier wordt gemeten (kant van de klink) in plaats van aangenomen aan -x: anders draaide de deur rond zijn klink.
- De knop zoekt zelf een vrije plek (handle side, dichterbij, hinge side) en de lijst heeft een veld *Button Height*.
- Het sluitgeluid begint bij het sluiten; de bons zit op 1,15 s in het bestand, op het einde van de zwaai van 1,2 s.

**Tests.** Nieuwe smoke test `RunWardDoors` (`Editor/Testing/PlayModeSmokeTest.WardDoors.cs`, zonder AI-server, de
sluittijd tijdens de test 1,5 s): per deur uit de lijst dicht bij de start met de blocker aan, een knop aan beide kanten,
de zwaaizone vrij; een gesimuleerde controller richt de laser op de knop in de gang en trekt de trigger; binnen 1,5 s
volledig open, het opengeluid speelt in 3D, de blocker uit; de `CharacterController` loopt door de opening; in de opening
blijft de deur open na de wachttijd; erbuiten sluit ze vanzelf met het sluitgeluid, de blocker aan en de speler kan er
niet door; een tweede druk sluit vroeger. Screenshot `door-open` (kamer 1A vanuit de gang). **Niet gedraaid** (op vraag
van Jalil, 2026-12-08): `RunWardDoors`, `RunPrototype1`, `RunWardNavigation`, `RunJoyPlants` en de andere tests. Enkel de
compile-check en de builder (geen waarschuwingen; log: 3 werkende deuren, knoppen vrij, planten op dezelfde plek).
**Niet getest** op de Quest 3 of via Quest Link: hoe de knoppen met de laser te raken zijn, het geluid in de headset en of
de zwaai er natuurlijk uitziet.

## 37. Gedachten van de patiënt leggen het gesprek uit (Liam, change `pov-thoughts-explain`, roadmap 26)

Explore 2026-12-10: de patient view toonde *dat* het gesprek beter of slechter ging, maar niet *waarom* en niet *wat
nu*. Tijdens het AI-gesprek speelt elk bezoek (Y) nu tot twee gedachten na elkaar (samen hoogstens ongeveer 8 s):

1. **Reactie op je laatste zin**: het eerste label uit `reaction_priority` dat de laatste beurt heeft (fouten eerst,
   `unsafe` is de unsafe-vlag van de server). Valt weg als er sinds het vorige bezoek geen nieuwe zin was (de
   openingszin en een lokaal reserveantwoord tellen niet).
2. **Wat hij nu mist**: per zorg van de dag en fase (`B1_withdrawn`, `B2_opening_up`, `B3_considering`; zonder dag
   `neutral`, die geen zorg noemt), in zijn eigen woorden, nooit een instructie. Niet opnieuw in dezelfde fase, behalve
   na een fout. B1 is de "need"-zin van `handover-gives-context`. `END` en `ESCALATED` hebben er geen.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `InnerThoughts.json` | `Assets/Hospital/Data/PatientPov/` | Alle teksten: `reaction_priority`, `mistakes`, `reactions` (label, tekst), `needs` (worry, phase, tekst). Door Claude geschreven, na te lezen door de inhoudsexpert |
| `PatientPovSetup.FillConversationThoughts` | `Assets/Hospital/Editor/PatientPov/` | Kopieert de json bij elke build in `InnerVoiceLines.asset` (de json is de bron, niet het asset) |
| `InnerVoiceLines.Reactions`, `.Needs`, `GetReaction`, `GetNeed(worry, phase)`, `IsMistake`, `Gap`, `MaxSeconds` | `Assets/Hospital/Scripts/PatientPov/` | De data en de keuze per label en per fase |
| `InnerVoice.ApplyTurn`, `NextThoughts`, `FollowsConversation`, `LastReaction`, `LastNeed` | idem | Luistert naar `AiNpc.TurnApplied` en `ConversationStarting` (de `AiNpc` wordt in de scene gezocht); speelt de twee gedachten met de ondertitel die wisselt. Zonder `AiNpc` (Jalils Scenario 1 met keuzeknoppen) blijft de oude gedachte per emotie |
| `gen_inner_voice.py` | `Tools/AiServer/tools/` | Maakt `thought_reaction_<label>.wav` en `thought_need_<worry>_<phase>.wav` (Piper `en_US-norman-medium`, iets trager), knipt de stilte vooraan en achteraan weg en waarschuwt als de langste reactie plus een behoefte boven 8 s komt |

Geen serverwijziging: `AiTurn.labels` en `AiTurn.phase` kwamen al binnen. Tests: EditMode
`ProCommVR.Hospital.PatientPov.Tests.InnerThoughtsTests` (14), Play mode `RunPatientDayLive` (Y voor de eerste zin, na
een jargonzin, opnieuw Y zonder zin, de gedachte stopt bij het verlaten). Niet getest op de Quest 3.

## 38. Patiëntendossier als SBAR-overdrachtsblad (Liam, change `patient-sbar-sheet`, roadmap 27)

De Patient-pagina op het klembord (sectie over `patient-file-page`) toont het dossier nu als een SBAR nurse report
sheet, naar het voorbeeld `docs/detail-page-patient.png`. Sinds 2026-12-11 (feedback: het blad past nu op één pagina)
staat het hele blad op één klembordpagina (het klembord houdt 4 pagina's):

- **S** Situation (paars), **B** Background (bruin), **A** Assessment (roze) en **R** Recommendation (groen) onder
  elkaar. Elk blok: gekleurde letterbalk, kop met de naam, rijen `Label: value` (auto size 5 tot 7,5).
- `PatientFilePage.StackBlocks` maakt elk blok zo hoog als zijn rijen vragen (bij de grootste letter); wat overblijft
  wordt gelijk verdeeld, is er te weinig plaats dan krimpen alle blokken in verhouding en verkleint de auto size de tekst.
- Een kant toont zoveel secties als er blokken zijn. Met vier blokken is er één kant en blijft de knop "Side 1/2 >"
  (rechts in de titelbalk, `TurnOver`) verborgen; hij verschijnt enkel als een blad meer secties dan blokken heeft.
- Enkel ingevulde velden, aangevinkt als `[x]` (het standaardfont heeft geen vinkjesvak).

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `sbar` | `scenarios/disappointed_patient.json` | Titel en vier secties met rijen. Dagdelen (`days.bodies/starts/persons.*.sbar`) vervangen of voegen rijen toe per label: pijn, vitale parameters, slaap, GI, valrisico, gehoor; `days.moods.*.sbar` zet de rij Mood in A. Na de feedback van de inhoudsexpert (2026-12-10): S = naam, leeftijd + diagnose (geen geboortedatum, 2026-12-11); B = enkel hypertensie; A = wonde + ijs, stemming; R = antibioticakuur 7u + bloedname binnen 3 dagen. De verborgen zorg staat nooit op het blad |
| `Engine.sbar_of` | `Tools/AiServer/engine.py` | Voegt de rijen van de dag in en stuurt `meta.sbar`; `meta.chart` blijft voor oudere clients |
| `AiSbar`, `AiSbarSection`, `AiSbarRow` | `AiTalkData.cs` | `meta.sbar` in Unity |
| `PatientFilePage` | `Assets/Hospital/Scripts/AiTalk/` | Tekent een blok per sectie (vier op één pagina) en stapelt ze; zonder `sbar` de oude lopende tekst |
| `PatientFilePageSetup.BuildSbar` | `Assets/Hospital/Editor/AiTalk/` | Vier blokken met meerekkende delen, letterbalken, titel gecentreerd en de (verborgen) kantknop |

Tests: `test_engine_rules.py` (SBAR sheet, 10 checks), EditMode `PatientSbarTests` (5: ook vier blokken op één pagina,
binnen het blad gestapeld), Play mode `RunPrototype1` (SBAR op één kant, 4 pagina's; screenshot `prototype1-clipboard-patient`). Medische inhoud door Claude
geschreven (fictief), na te lezen door de inhoudsexpert. Niet getest op de Quest 3 (leesbaarheid in de headset).

## 39. De LOD-verpleegkundige in zes looks (2026-12-10, Jalil)

**Waarom.** Jalil vond de download (`nurse-surgical-rigged/`, 35.512 driehoeken) het mooist, vooral door hoe het licht
erop glanst. Het doel: veel NPC's in een scene, maar van dichtbij die kwaliteit. Daarom drie levels of detail, en
varianten in geslacht en leeftijd die in het model zitten, niet enkel in een kleur.

**Wat de vorige LOD-versie (`nurse_surgical_lod.py`) slechter maakte.** De texturen waren verkleind (het gezicht tot de
helft, de normal maps tot een kwart), en de vergelijking was niet eerlijk. Blender's FBX-import geeft de download
Metallic 1 en Specular IOR Level 0, dus het origineel werd zonder spiegeling gerenderd en onze LOD0 met. Nu hebben beide
kanten van de vergelijking hetzelfde materiaal, met elk hun eigen specular- en glossmap. LOD0 en de download zien er dan
bijna gelijk uit (`docs/Screenshots/nurse_lod_variants/compare_original_vs_female_young_*.jpg`).

**Blender.** `Tools/Blender/nurse_lod_variants.py` (uitleg in `Tools/Blender/README.md`) schrijft naar
`Assets/_Project/Art/Generated/Characters/NurseLOD/`:
- zes FBX's `NurseLOD_<look>.fbx` (`Female_Young`, `Female_Adult`, `Female_Older`, `Male_Young`, `Male_Adult`,
  `Male_Older`), elk met Liam's 25 botten en drie skinned meshes: LOD0 17.668, LOD1 7.239 en LOD2 2.730 driehoeken;
- de texturen op de grootte van de download, en per look een eigen huidtextuur (rimpels, wenkbrauwen, ouderdomsvlekken).

Een man is een vloeiende vervorming van alle delen en botten samen: bredere schouders (gewrichten 0,395 m uit elkaar in
plaats van 0,335 m), een platte borst, rechtere taille, smallere heupen, dikkere armen en nek, kortere wimpers. Ouder
betekent rimpels in de textuur en de normal map, een buik die iets naar voren komt en een bredere taille. De lengte zit
niet in Blender: dat is de schaal van de root in Unity (`HeightScale`).

**Unity** (`ProCommVR > Setup > Nurse LOD Variants`, batchmode `ProCommVR.Editor.NurseLodVariantsSetup.Run`):
- **Materialen** in `Assets/_Project/Materials/Characters/NurseLOD/`: URP Lit in de **specular-workflow**, met de
  `_SpecGlossMap` (RGB de specular-kleur, A de gloss) zoals de download. `NurseLOD_Clothes` is één atlas voor scrubs,
  muts, masker, handschoenen, schoenen en de ogen. Daarnaast `NurseLOD_<look>_Skin` en `NurseLOD_Hair` (cutout, beide
  kanten, enkel in LOD0).
- **Import:** Humanoid met Liam's botmapping en het eigen T-skelet (`TurnSkeletonToFaceForward`).
- **Prefabs** `Assets/_Project/Prefabs/Characters/NurseLOD/NurseLOD_<look>.prefab`: Liam's Animator Controller (de
  vrouwen `Nurse_Female_Scrubs`, de mannen `Nurse_Male_Scrubs`), geen root motion, geen schaduwen en een `LODGroup` met
  overgangen 0,26, 0,10 en 0,01. Op de Quest (kwaliteitsniveau Mobile, LOD bias 1) is dat LOD0 tot ongeveer 3 m, LOD1
  tot ongeveer 8 m, LOD2 daarna en niets meer na ongeveer 80 m. In de editor (PC, LOD bias 2) gebeurt elke wissel op
  dubbele afstand.
- **Catalogus:** `CharacterVariationsSetup.LodVariations` voegt acht variaties toe, zodat een rerun van de catalogus ze
  houdt. Gaan enkel de slots `Skin` en `Hair` aan: de huidtextuur en de grijze haartextuur worden met die kleur
  vermenigvuldigd. De scrubs blijven blauw, want de atlas bevat ook de ogen, en muts, masker en handschoenen blijven aan
  (één mesh per LOD, niets om uit te zetten).

| Id | Model | Huid, haar, lengte |
| --- | --- | --- |
| `LOD_Nurse_F_Young` | `Female_Young` | licht, blond, 0,97 (1,70 m) |
| `LOD_Nurse_F_Young_Dark` | `Female_Young` | donker, zwart, 0,96 |
| `LOD_Nurse_F_Adult` | `Female_Adult` | medium, donkerbruin, 1,00 |
| `LOD_Nurse_F_Older` | `Female_Older` | licht, grijs, 0,96 |
| `LOD_Nurse_M_Young` | `Male_Young` | getaand, zwart, 1,05 (1,84 m) |
| `LOD_Nurse_M_Adult` | `Male_Adult` | licht, donkerbruin, 1,06 |
| `LOD_Nurse_M_Adult_Dark` | `Male_Adult` | donker, zwart, 1,07 |
| `LOD_Nurse_M_Older` | `Male_Older` | licht, grijzend, 1,04 |

**De scene: een kopie van Prototype1** (tot 2026-12-16: sindsdien staan de LOD-mensen in Prototype1 zelf en is de kopie weg, zie 46) (`ProCommVR > Setup > 13. Build Prototype 1 LOD`, batchmode
`ProCommVR.Editor.Prototype1LodSceneBuilder.BuildScene`). De builder opent de opgeslagen `Prototype1.unity`, verandert
ze in het geheugen en bewaart ze als `Assets/_Project/Scenes/Prototype1_LOD.unity`; Prototype1 zelf verandert niet. De
vijf verpleegkundigen in de lobby worden vervangen met `CharacterVariationEditorTools.SwapToVariation` (zelfde plek, pose
en `CharacterPose`, voeten op de vloer, `HeadLookAt` opnieuw gebakken):

| In Prototype1 | In de kopie |
| --- | --- |
| `Lobby_Nurse_CapMask_Blue` | `Lobby_LOD_Nurse_F_Young_Dark` |
| `Lobby_Surgeon_Male` | `Lobby_LOD_Nurse_M_Older` |
| `Lobby_Nurse_Cap_Green` | `Lobby_LOD_Nurse_F_Older` |
| `Lobby_Nurse_Tall_Teal` | `Lobby_LOD_Nurse_F_Adult` |
| `Lobby_Nurse_Male_White` | `Lobby_LOD_Nurse_M_Young` |

Valkuil: deze personages droegen al een variatie. Het record daarvan (`AppliedCharacterVariation`) wijst naar de oude
renderers en zou met de andere rootcomponenten meegekopieerd worden, waardoor het nieuwe personage niet herkleurt. De
builder zet de oude look daarom eerst terug en verwijdert het record. Een tweede valkuil: een scene openen ruimt assets
op die ervoor geladen waren, ook de variaties. De catalogus wordt dus pas na het openen geladen.

De kopie staat niet in de Build Settings. De patiënten en de rest van Prototype1 zijn ongewijzigd; de dokters zijn sinds
sectie 41 ook LOD-personages.

**Previews** (met graphics): `NurseLodVariantsSetup.RenderPreviews` (de acht variaties in Unity: rij, gezichten, elke
LOD geforceerd, automatisch op 1,5, 5 en 12 m) en `Prototype1LodSceneBuilder.RenderPreviews` (elke LOD-verpleegkundige
in de lobby op 2 en 5 m, `scene_*.jpg`; een paar beelden op 5 m vallen in een muur). Alles in
`docs/Screenshots/nurse_lod_variants/`.

**De bomen en het ziekenhuis (check van 2026-12-10).** De planten van Joy (36.4) hebben dezelfde geometrie als de
download, maar de textuur ging van 2K naar 1024, en de normal-, AO- en roughnessmap zijn weggelaten. Het gedownloade
ziekenhuis wordt nog altijd niet gebruikt (36.1), dus Liam's U-afdeling is niet verkleind.

**Tests.** Compile-check zonder fouten. De setup, de builder en beide previews draaiden in batchmode zonder fouten. In
`RunCharacterVariations` geldt het budget van 3.000 driehoeken nu voor de verste LOD van een personage met een
`LODGroup`, en hoogstens 18.000 voor LOD0. Op vraag van Jalil zijn de smoke tests niet gedraaid.

**Beperkingen.**
- Liam's low-poly dokters staan nu naast veel gedetailleerdere verpleegkundigen (in de kopie opgelost in sectie 41).
- Huidskleur is een vermenigvuldiging van een lichte huidtextuur, geen eigen textuur. De wenkbrauwen en lippen worden
  dus mee donkerder.
- De scrubs zijn enkel blauw.
- `NurseSurgical_LOD` (de eerste versie) is vervangen, maar staat nog in het project.
- Ongeveer 26 MB extra in Git zonder LFS (modellen en texturen 16 MB, de scenekopie 7 MB).

**Niet getest** op de Quest 3 of via Quest Link: de framerate met deze personages, hoe de glans er in de headset uitziet
en de LOD-wissels.

## 40. Beter vuur bij Anger (2026-12-10, Jalil, change `better-fire`)

**Waarom.** Het vuur van Anger in de patient view was per plek één wolk van 60 zachte oranje stippen (`SoftDot`): het
leek op gloeiende mist, niet op vuur. Het licht hing midden in de kamer, ver van de vuurtjes.

**Texturen** (`Editor/FireTextures.cs`, één keer gegenereerd met een vaste seed, geen download): in
`Assets/_Project/Materials/Emotions/`
- `FireFlipbook.png` (512 x 512): 8 kolommen x 4 rijen van 64 x 128. Elke rij is een vlamtong die over 8 frames likt,
  zwaait en uiteenvalt (value noise die naar boven schuift over een druppelvorm). De kleur zit in de textuur (wit-geel
  hart, oranje, rode rand), alpha is de dichtheid. Rand van 2 pixels transparant, zodat de kleinere mips niet in het
  buurframe lopen.
- `SmokePuff.png` (128): een zachte, wat bobbelige witte wolk; `Scorch.png` (256): een donkere brandvlek met bruine rand.
- Compressie *High Quality* (ASTC 4x4 op de Quest): met de standaardcompressie kregen de vlammen gekleurde randjes.
- Verwijder een textuur om ze opnieuw te maken; de materialen worden bij elke build herschreven.

**Een vuur** (`EmotionWorldSetup.AddFire`, zelfde aanroep als voordien) heeft vier deeltjessystemen in de `_particles` van
zijn anchor (dus gewicht en smoke test zoals voordien) en een brandvlek:

| Deel | Materiaal | Wat | Levend (max) |
| --- | --- | --- | --- |
| `Flames` | `Particle_Fire` (additief, flipbook) | vlamtongen, *vertical billboard* (blijft rechtop als de speler zijn hoofd kantelt), onderkant op het deeltje (pivot 0,5), 1 cm boven het oppervlak geboren, een willekeurige rij, lichte noise | ongeveer 18 (40) |
| `Glow` | `Particle_Additive` | zachte gloed laag in de vlammen; het heldere midden blijft boven het oppervlak (anders sneed het oppervlak er een harde lijn in) | ongeveer 4 (8) |
| `Sparks` | `Particle_Additive` | vonken die stijgen, dwarrelen en doven, uitgerekt naar hun snelheid | ongeveer 15 (30) |
| `Smoke` | `Particle_Smoke` (alpha) | een beetje donkere rook boven de vlammen, achter de vlammen getekend (`sortingFudge` 20) | ongeveer 12 (24) |
| `Scorch` | `Scorch` (URP Unlit, transparant) | brandvlek 3 mm boven het oppervlak, groeit met het gewicht (`_grow`, zonder zwaaien); kleiner als het oppervlak kleiner is (nachtkastje) | |

Het vuur gaat op het oppervlak onder het opgegeven punt (een straal van 5 cm erboven tot 40 cm eronder, het eerste vlak
dat naar boven kijkt). Geen oppervlak: het vuur blijft op het punt, zonder brandvlek. Snelheden schalen met de grootte
(afgesteld voor 0,3 m).

**Licht.** `EmotionEffectAnchor` flikkert nu met een trage en een snelle ruis samen (`1 - flicker x (0,6 traag + 0,4
snel)`, op 0,4 x en 1,9 x de flikkersnelheid): een vlam die ademt in plaats van een snelle tik. Enkel het vuurlicht
flikkert.

**Prototype1** (`Prototype1SceneBuilder.BuildEffects`): het vuur op het bed staat nu in de hoek van het voeteneinde aan
de kant van het nachtkastje (12 cm van het einde van de matras, 0,25 m), niet meer midden op de voeten van Patiënt X; het
vuur op de vloer zoekt een plek met 1,1 m vrij erboven (niet onder een tafel); het vuurlicht hangt 0,8 m boven het midden
van de vuurtjes. `Prototype1` en `Prototype1_LOD` zijn opnieuw gebouwd. `Scenario01_PatientRoom` en `ShiftHospital`
krijgen het nieuwe vuur pas als hun builder opnieuw draait.

**Previews** (`Editor/FirePreview.cs`, met graphics): `RenderBefore`, `RenderAfter` en `RenderLodCopy` zetten de vuurtjes
van Anger op vol, laten ze 1,5 s branden en renderen de kamer en elk vuur van dichtbij naar
`docs/Screenshots/better_fire/` (`before_*` is het oude vuur). Zonder de rode kleurfilter van de patient view.

**Budget.** Ongeveer 50 deeltjes per vuur (limiet 200 per systeem), één extra licht voor Anger, geen schaduwen, geen
soft particles of vervorming (die hebben een extra pass of de dieptetextuur nodig).

**Tests.** Compile-check, builders en previews in batchmode zonder fouten. Smoke tests (`RunEmotionWorld`,
`RunPrototype1`) niet gedraaid. **Niet getest** op de Quest 3 of via Quest Link: overdraw als de speler met zijn hoofd in
het vuur staat, en hoe het flikkeren in de headset aanvoelt.

## 41. De LOD-dokters (2026-12-11, Jalil, change `lod-doctors`)

**Waarom.** In `Prototype1_LOD` stonden de gedetailleerde LOD-verpleegkundigen (39) naast Liam's low-poly dokters.
Jalil vroeg dokters in dezelfde kwaliteit, uit de download `doctorsurgeon-breathing-idle` ("Breathing Idle", Mixamo-
personage Ch16: een jonge chirurg in teal scrubs met muts, masker en schoenen, ongeveer 58.000 driehoeken, texturen van
4096 en 2048). De download zelf staat niet in Git.

**Blender.** `Tools/Blender/doctor_lod.py` (uitleg in `Tools/Blender/README.md`) volgt het patroon van de
LOD-verpleegkundige en schrijft naar `Assets/_Project/Art/Generated/Characters/DoctorLOD/` (ongeveer 12 MB):
- `DoctorLOD_Male.fbx` en `DoctorLOD_Female.fbx` met Liam's 25 botten en drie skinned meshes: de man 17.427, 6.613 en
  2.435 driehoeken, de vrouw 17.652, 6.730 en 2.481. De 14 gezichtsvormen van Liam's `FaceController` zitten op LOD0.
- De texturen op de grootte van de download, met een eigen huidtextuur voor de vrouw.

**Zonder masker.** De dokters praten met de student, dus het masker gaat eruit. Onder het masker was de huid in de
textuur een grijze schaduw met strepen van de bandjes. Het script maakt die huid even licht als de huid errond en vult
de strepen en de ongeschilderde plekjes. Hetzelfde voor de donkere band waar het scrubtopje op de huid lag (de V van de
hals en de mouwranden): die band wordt naast de mesh van het topje gezocht en opgetild naar de huid errond.

**De vrouw** is dezelfde mesh met hetzelfde skelet, vloeiend vervormd (smallere schouders, borsten, smallere taille,
bredere heupen, kleinere kaak en neus, vollere lippen), met langere wimpers, een rondere muts en een kleine knot. Haar
huidtextuur is die van de man zonder stoppels en baardschaduw, met dunnere gebogen wenkbrauwen, een beetje make-up
(wimperlijn, oogleden, wangen, lippen), een gladdere huid en bruin haar onder de muts.

**Gezichtsvormen.** Twee fouten die enkel zonder masker opvielen:
- *MouthOpen*: `nurse_face` beweegt alles tot 2 mm boven de mondlijn mee met de kaak. Bij deze dokter was dat de
  onderrand van de bovenlip, die dan als een vlies over de open mond hing. `keep_upper_lip` leest in de textuur welke
  kant van de donkere binnenkant van de lippen een punt ligt en houdt de bovenlip stil (ook in Grimace). De binnenkant
  van de lippen is nu egaal donkerrood met weinig glans.
- *Blink*: met `importBlendShapeNormals = None` (zoals Liam's low-poly personages) hield het gesloten ooglid de normalen
  van de ooglidrand, die de oogkas in wijzen: knipperen was een donkere vlek. Unity berekent nu de normalen van de vormen
  (`Calculate`, zoals bij de LOD-verpleegkundige), en de rand van de bovenleden in de textuur is lichter.

**Unity** (`ProCommVR > Setup > Doctor LOD`, batchmode `ProCommVR.Editor.DoctorLodSetup.Run`):
- Materialen in `Assets/_Project/Materials/Characters/DoctorLOD/`: URP Lit in de specular-workflow (`DoctorLOD_Clothes`,
  `DoctorLOD_Gear`, `DoctorLOD_Lashes` cutout, `DoctorLOD_Male_Skin`, `DoctorLOD_Female_Skin`), met de textuurfuncties van
  `NurseLodVariantsSetup`.
- Import: Humanoid met de botmapping van Liam's verpleegkundige, gezichtsvormen met berekende normalen.
- Prefabs `Assets/_Project/Prefabs/Characters/DoctorLOD/DoctorLOD_<look>.prefab`: Liam's `Doctor_Male` of
  `Doctor_Female` Animator Controller, een `LODGroup` (0,26, 0,10, 0,01: op de Quest LOD0 tot ongeveer 3 m, LOD1 tot 8 m)
  en de gezichtscomponenten van de catalogus.
- Catalogus (`CharacterVariationsSetup.DoctorLodVariations`), alleen het slot `Skin` gekleurd:

| Id | Model | Huid, lengte |
| --- | --- | --- |
| `LOD_Doctor_M` | `Male` | licht, 1,01 |
| `LOD_Doctor_M_Tan` | `Male` | getaand, 1,00 |
| `LOD_Doctor_M_Dark` | `Male` | donker, 1,04 |
| `LOD_Doctor_F` | `Female` | licht, 0,96 (de hoofddokter) |
| `LOD_Doctor_F_Medium` | `Female` | medium, 0,98 |
| `LOD_Doctor_F_Dark` | `Female` | donker, 0,95 |

**De scene.** `Prototype1LodSceneBuilder` (menu `13. Build Prototype 1 LOD (copy with the LOD nurses and doctors)`)
vervangt in de kopie ook de dokters; `Prototype1` verandert niet.

| In Prototype1 | In de kopie |
| --- | --- |
| `Lobby_Doctor_Male` | `Lobby_LOD_Doctor_M_Dark` |
| `Lobby_Doctor_Female` | `Lobby_LOD_Doctor_F_Medium` |
| `HeadDoctor` | `HeadDoctor` (look `LOD_Doctor_F`) |

De hoofddokter houdt haar naam (andere code zoekt haar zo), Liam's `DoctorSpeaker` en `DoctorPointer` verhuizen mee
naar het nieuwe personage, de builder controleert dat hun verwijzingen (gezicht, kijkrichting, Animator) binnen het
nieuwe personage wijzen, en `HeadLookAt` houdt een bereik van 5 m.

**Previews** (met graphics): `DoctorLodSetup.RenderPreviews` (rij, gezichten, elke LOD geforceerd, gezichtsvormen van
beide looks, automatisch op 1,5, 5 en 12 m) en `Prototype1LodSceneBuilder.RenderDoctorPreviews` (`scene_*.jpg`), in
`docs/Screenshots/lod_doctors/`, samen met de Blender-renders (`doctor_*`). De dokterpreviews renderen met het
kwaliteitsniveau Mobile, zoals de Quest. Het PC-niveau heeft SSAO (radius 0,3 m) en dat tekende een donkere vlek op de
zijkant van de hals die de headset niet toont. Het niveau gaat daarna terug en `QualitySettings.asset` wordt niet
opnieuw bewaard.

**Tests.** Compile-check zonder fouten. `doctor_lod.py` eindigt met `all checks passed`; setup, builder en previews
draaiden in batchmode zonder fouten. Op vraag van Jalil zijn de smoke tests (`RunCharacterVariations`,
`RunPrototype1`) niet gedraaid.

**Beperkingen.**
- De vrouw is een vervormde man: haar gezicht oogt nog wat mannelijk.
- Bij een wijd open mond scheuren de mondhoeken een beetje; bij spreken (kleinere gewichten) valt dat weinig op.
- Met het PC-kwaliteitsniveau (in de editor als PC het huidige niveau is, bijvoorbeeld via Quest Link) maakt SSAO de
  zijkant van de hals donkerder. Een kleinere SSAO-radius in `PC_Renderer` zou dat oplossen, maar raakt alle scenes.
- Licentie en bron van de download nog na te kijken (`CREDITS.md`).
- Patiënt X als LOD-personage wacht op de download van Jalil (Sketchfab *Female Patient*, een mannelijke versie).

**Niet getest** op de Quest 3 of via Quest Link: de framerate met drie extra gedetailleerde personages, het gezicht en
het knipperen in de headset, de LOD-wissels.

## 42. Snelle fixes in het gesprek (2026-12-12, Jalil, change `conversation-quick-fixes`, roadmap 30)

**Baseline.** `tests/run_label_tests.py` met `qwen3.5:4b` op 2026-12-12, vóór elke codewijziging, op 40 zinnen (de 38
bestaande plus de echo van de openingszin en "I can see you're really sad and disappointed. That must be hard."). Het
script telt nu ook de classifier-aanroepen per zin (een quote-retry en de controle van een kritiek label zijn een tweede
aanroep). Resultaat: **36/40 juist**, **47 classifier-aanroepen voor 40 zinnen**.
- Fout: 23 en 38 (beledigingen: wel unsafe, maar met de labels `dismissive` en `invalidated_feeling`), 36 ("antibiotics
  through the drip": `false_promise` in plaats van `explained_why_staying`), 40 (`named_emotion` én
  `named_emotion_partial`).
- Twee aanroepen: 16 (controle van het kritieke label, de zin heeft "don't"), 21, 22, 24, 36, 39 en 40 (quote-retry).
- De echo (39) kreeg geen labels in deze run; in november kreeg dezelfde zin `offered_alternative_connection`.

**Echo.** In 13 sessies (november en 2026-12-08) was de "zin van de student" de openingszin van de patiënt. Alle 13 hebben
precies één beurt en eindigen met `stopped`: het patroon van de smoke test `RunPrototype1`, die tot nu toe de opgenomen
openingszin van de patiënt in `VoiceActivityTalk.Feed` stak als test voor handsfree praten. Bij echt spelen is geen echo
gevonden; de blokkering van 0,4 s na zijn laatste woord blijft dus zoals ze was. De test gebruikt nu de opgenomen
testzin `Tools/AiServer/tests/audio/debrief_1.wav`.
- Server: `engine.echo_of(session, transcript, threshold)` vergelijkt een gesproken zin (minstens 5 woorden) met de
  openingszin en zijn laatste twee antwoorden (ook per zin): is ze erin vervat of minstens `echo_threshold` (config, 0,85)
  gelijk, dan geeft `/turn/audio` `{"echo": true, "transcript", "timings_ms"}` terug. Geen beurt, spanning en vertrouwen
  blijven, de zin staat in `echoes` van het bewaarde transcript.
- Unity: `AiTurn.echo` en `[NonSerialized] ignored`. `AiTalkClient.SendAudio` zet `ignored` en logt een waarschuwing;
  `AiNpc.Apply` doet niets met een genegeerde beurt (geen clip, geen `TurnApplied`, `LastTurn` blijft) en meldt
  `EchoIgnored`. `VoiceActivityTalk` logt dan hoeveel seconden na zijn laatste woord de verstuurde zin begon (met
  luidsprekers in plaats van een headset: After Patient Seconds verhogen).

**Nooit X.** `engine.repair_vocative_x` knipt een aanspreking met X weg ("I was a baker, Mr. X. Now..." wordt "I was a
baker. Now...", ook "nurse X" en "X, ..." vooraan). Daarna weigert `_content_problem` elke andere X (ook "Mr. X", vroeger
toegelaten) en vraagt het model nog eens; "X-ray" mag. In `test_v2_fixes.py` is "Mr. X is just tired." nu dus fout.

**Kritieke reactie per dag.** De standaardreactie op een vals ontslag is neutraal ("Home? Can you even promise me
that?"). Een zorg heeft `critical_reactions` (`{"false_discharge_promise": {"reply"}}`: feest, Max, Anna, het been) die
pas telt als de zorg ontdekt is (`worry_discovered`); de emotie komt van de stemming (`days.moods.*.critical_emotion`:
Sad, Worried, Angry). `Scenario.with_day` zet ze op het kritieke label (`critical_reaction_worry`,
`critical_reaction_emotion`).

**Reacties op beledigen en een ander onderwerp.** Stap 2 van `run_turn` kiest uit `reactions.unsafe` of
`reactions.off_topic` (per stemming `days.moods.*.reactions`, ook na een stemmingswissel via `reactions_by_mood`), nooit
zijn vorige zin, met `reaction_emotion` als de band die toelaat. Escalatie houdt het actorpad. Scenario's zonder
`reactions` (de andere vier) houden `fallback_lines`.

**Animatie uit de emotie.** `ActorOutput.animation` staat niet meer in het schema van het model (`SkipJsonSchema`); de
prompt vraagt geen animatie meer. `Engine._animation_for` neemt `emotion_to_animation` en valt terug op de eerste
animatie van de band (in bed: `Laying`). Unity krijgt `animation` zoals voordien.

**`replaces`.** Een label kan zwakkere labels van dezelfde zin vervangen (`_filter_labels`, vóór
`max_labels_per_turn`): `named_emotion` vervangt `named_emotion_partial`, `helped_with_worry`,
`offered_alternative_connection` en `motivated_small_step` vervangen `offered_support`. Het weggevallen label telt niet
in `label_counts`.

**Quote zonder tweede aanroep.** `_classify` vraagt het model niet meer opnieuw om de quote. `clean_quote` knipt af bij
een nieuwe regel, `"`, `}`, `**`, `<br>` of `- **`; staat de quote dan in de zin, dan is ze goed. Anders neemt
`shared_run` de langste reeks van minstens 3 woorden die quote en zin delen. Anders de hele zin, met de notitie "using
the whole sentence" (de nabespreking toont het item dan als onzeker).

**Waar de data staat.** Alles in `Tools/AiServer/scenarios/disappointed_patient.json`: `reactions`, `reaction_emotion`,
`days.moods.*.reactions`, `reaction_emotion`, `critical_emotion`, `days.worries.*.critical_reactions`, `labels[].replaces`
en de neutrale `critical_reaction`. `echo_threshold` in `config.json`. Alle nieuwe zinnen zijn door Claude geschreven en
moeten nagelezen worden door de inhoudsexpert.

**Tests.** Nieuw: `tests/test_quick_fixes.py` (44 checks zonder Ollama, ook `/turn/audio` met een nep-Whisper) en de
EditMode-test `Assets/Hospital/Editor/AiTalk/Tests/EchoTurnTests.cs`. `tests/run_label_tests.py` telt nu ook de
classifier-aanroepen. Na de change: **37/40 juist** (was 36/40: zin 40 is nu goed door `replaces`), **41
classifier-aanroepen voor 40 zinnen** (was 47; de enige tweede aanroep is de controle van het kritieke label bij zin 16),
63 s in plaats van 85 s. Nog fout, zoals vóór de change: 23 en 38 (beledigingen zijn unsafe maar houden de labels
`dismissive` en `invalidated_feeling` in het log: het unsafe-pad past hun effect op spanning en vertrouwen niet toe,
maar de nabespreking telt ze wel als te vermijden labels, wat bij een belediging klopt) en 36.

Live playthroughs (`tests/run_playthroughs.py --save`, `qwen3.5:4b`, 2026-12-12): 16/20. Dezelfde 4 falen ook op de
code van vóór de change (zelfde run op commit `d548ec1` in een tijdelijke worktree), dus niet door deze change:
`round1 sad day` en `video call` (het gesprek bereikt END bij het aanbod, zodat de events erna niet meer gebeuren),
`round2 ... closed questions` (de verwachting klopt niet meer met de data: de opening zegt "knee" en de nachtnotitie
noemt de broer) en `round4c he talks about his job` (de classifier vindt "What did you do for a living?" off-topic).
In de 20 bewaarde sessies (65 beurten): geen notitie "animation ... does not fit band", geen X in een antwoord, geen
tweede classifier-aanroep voor de quote, geen echo; de actor deed er gemiddeld (mediaan) 965 ms over.

Unity: batchmode compile zonder fouten en de EditMode-tests van AiTalk 18/18 (ook `EchoTurnTests`). `RunPrototype1`
draait Jalil zelf. Niet getest op de Quest 3 (de AI-server draait op de laptop, spelen via Quest Link).

## 43. Wat hij vandaag nodig heeft, zijn signalen en een gerichte nabespreking (2026-12-12, Jalil, change `patient-needs-debrief`, roadmap 31)

**Waarom.** De patiënt praatte algemeen en de nabespreking bleef algemeen ("je stelde een open vraag"). Voorbeeld: in de
sessie van 2026-12-08 (een dag met de hond als zorg, nu de fixture `Tools/AiServer/tests/fixtures/dog_day_2026-12-08.json`)
zei hij in beurt 3 "My leg throbs bad, and I keep thinking about Max at home", waarna de student naar een verjaardag
vroeg. De oude rubric gaf dat gesprek 18/18.

**Behoeften en signalen (`needs.py`).** Hij heeft per dag behoeften, als data in `disappointed_patient.json`:
`feel_heard` (iemand benoemt wat hij voelt), `know_why` (waarom hij nog moet blijven), `something_to_do` (één kleine stap
in bed), de behoefte van het lichaam van de dag (`pain`, `rest` of `nausea`) en de zorg van de dag (`worry`, verborgen tot
hij ze vertelt). Een behoefte is `open`, `partly` of `met` (`met_by` en `partly_by`: labels, events zoals water geven, of
het juiste gevoel benoemd). Een signaal is een zin van hem met een `cue_word` van de eerste open behoefte (op
`priority`). De volgende zin van de student volgt het signaal als die een `follow_word` bevat, de behoefte (deels)
vervult, of een open vraag is met een inhoudswoord uit zijn zin; anders is het signaal gemist. Een signaal in een beurt
die off-topic of onveilig was of het gesprek beëindigde, telt niet. `Engine` houdt de toestand bij in `session.needs`
(per behoefte: status, signalen, gevolgd, gemist), elke beurt geeft `needs` terug en het sessiebestand bewaart ze.

**De prompt van de actor.** Geen getallen meer: "How you feel and speak now: <instructie van de band>" en "How much you
trust this nurse: quite a lot" (`rules.trust_words`), de open behoeften als "What you still need from this nurse (never
list these out loud)", hoogstens één regel "This turn: ..." (zijn reactie als een behoefte net vervuld is, of een duwtje
naar een behoefte waar hij al twee antwoorden niets over zei; niet als er al een andere notitie is, zoals een
onderbreking) en drie voorbeeldzinnen per stemming (`days.moods.*.examples`). De andere vier scenario's houden de oude
regels met getallen.

**Rubric met niveaus.** De 9 items van scenario 1 hebben `levels`: het eerste niveau waarvan `if` klopt, geeft de score.
`caps` leggen een plafond met een eigen tekst (bijvoorbeeld jargon: hoogstens 1). Voorwaarden: `need_met`,
`need_partly`, `cue_followed`, `cues_missed_max`, `labels_any`, `labels_none`, `labels_too_early_any`,
`worry_discovered`, `worry_helped`, `trust_end_gte`, `trust_gain_gte`, `tension_end_lte`, `tension_drop_gte`,
`student_turns_gte`; een onbekende sleutel is een fout. Items met `scoring` (de andere vier scenario's) werken zoals
voordien: dezelfde scores en sleutels, nagekeken met de code van vóór de change. Nieuw of anders: item 5 "Helpt met wat
vandaag het zwaarst weegt" (de zorg van de dag, niet meer altijd het feest) en item 7 "Pikt zijn signalen op". Gevolg:
stilte 0/18, de hond-dag van 2026-12-08 15/18 (was 18/18), een goed gesprek op een hond-dag 18/18. De check "events
veranderen de score niet" in Liam's `test_engine_rules.py` is vervangen: hem rechtop helpen zitten is nu een kleine stap
(item 4: 0 zonder de events, 2 met).

**Feedbackpunten.** `debrief.feedback_points` kiest hoogstens drie punten: de kritieke fout, het belangrijkste werkpunt
(volgorde in `debrief.improve_priority`: een gemist signaal over de zorg, een verkeerd gevoel benoemd, de zorg gekend
maar niets gedaan, een gemist pijnsignaal, de zorg nooit ontdekt terwijl hij er niet op hintte, ...) en één compliment
met bewijs uit dit gesprek (`praise_priority`). Elk punt noemt de beurt, zijn zin en de zin van de student, zegt wat er
gebeurde (feed back) en geeft een betere zin (feed forward), met een notitie van hoogstens 8 woorden. Voorbeelden:
- Fixture: "In turn 3 he said: "My leg throbs bad, and I keep thinking about Max at home." Then you said: "What is it
  about the birthday that matters most to you?" That was his hint about Max, his dog alone at home. Ask about it before
  you move on." Betere zin: "Who's Max? Tell me about him."
- Verkeerd gevoel: "You said he was sad, but today he was mostly afraid. The night notes said he rang the call bell three
  times."
- Live gevonden en opgelost: een punt beweerde "He hinted about home" terwijl hij dat nooit deed. Zonder enige hint over
  zijn zorg is het punt nu "You never found out what weighed on him most today" (`need_unmet:worry_unseen`), en een
  echt gemist signaal (zijn knie) gaat voor. `turn` en `item_id` zijn 0 in plaats van null (Unity leest ze als int).
- De vaste teksten van item 1 en 9 spraken altijd over verdriet en kaarsjes; ze zijn nu neutraal, want ze komen in een
  compliment of in de herinnering ook op een bange of boze dag.

**Live stem van de dokter.** `/session/{id}/debrief` spreekt de tekst en de betere zin van elk punt uit met
`debrief.doctor_voice` (Piper `en_US-kristin-medium`, dezelfde stem als de vooraf opgenomen regels, `doctor_length_scale`
1,08), gecachet in het geheugen en niet in het sessiebestand. Live gemeten op deze pc: 227 tot 489 ms voor de hele
nabespreking met de stem van één punt, 5 tot 13 ms uit de cache (eis: onder 5 s). Lukt de stem niet, dan blijft de tekst
zonder audio. De server laadt de stem bij het opstarten.

**Unity.** `AiFeedbackPoint` en `AiDebrief.feedback_points` (`AiTalkData.cs`); `DebriefData.Points` met de clips uit
base64 (vrijgegeven bij een volgende nabespreking en in `OnDestroy`). `DebriefDirector.FeedbackStep`: met punten
`PointsStep` (intro, de dokter wijst naar de beurt op de tafel, de live clip, een notitie in de kleur van de rol, de
eerste betere zin één keer); zonder punten (de andere scenario's) de code van voordien. `MemoryStep` speelt de kritieke
beurt, anders de beurt van het werkpunt, anders `MostImportant()`, met de betere zin van het punt. De notities van items
1, 5 en 7 in `DebriefLines_Scenario1.json` volgen de nieuwe items. `gen_doctor_lines.py --only-missing` rendert nu ook
regels waarvan de tekst veranderde (vroeger bleef de oude stem bij de nieuwe tekst staan) en schrijft het manifest met
LF; pager en kleindochter zijn na het renderen teruggezet (zelfde tekst). Daarna Import Doctor Lines.

**Waar de data staat.** `Tools/AiServer/scenarios/disappointed_patient.json`: `needs`, `persona.examples`,
`rules.trust_words`, `days.bodies.*.needs`, `days.worries.*.need`, `days.moods.*` (`feeling_en`, `feeling_words`,
`feeling_clue_en`, `feeling_better_phrase`, `examples`), `rubric[].levels`, `caps`, `note_en` en in `debrief`:
`templates_en`, `improve_priority`, `praise_priority`, `notes_en`, `better_phrases`, `too_early_what`,
`worry_unseen_en`, `doctor_voice`, `doctor_length_scale`. Uitleg van de sleutels: `Tools/AiServer/README.md`. Alle
nieuwe teksten (behoeften, signaalwoorden, voorbeelden, feedback, betere zinnen) zijn door Claude geschreven en moeten
nagelezen worden door de inhoudsexpert.

**Theorie** (nog te bevestigen door de inhoudsexpert). Signalen en reacties volgen VR-CoDES (Verona Coding Definitions of
Emotional Sequences: de patiënt geeft een signaal, de zorgverlener geeft er ruimte aan of niet). Het benoemen van het
gevoel volgt NURSE (Name, Understand, Respect, Support, Explore). Elk punt volgt feed back en feed forward (Hattie en
Timperley: wat gebeurde er, wat doe je de volgende keer).

**Tests.** Zonder Ollama: `tests/test_needs.py` (28 checks) en `tests/test_debrief_levels.py` (44 checks), en de
bestaande `test_engine_rules`, `test_v2_fixes`, `test_quick_fixes`, `test_understood`, `test_natural_replies` en
`test_case_facts`: allemaal geslaagd. De vier andere scenario's: dezelfde scores en sleutels als op `e8b84fd`. Labeltests
(`qwen3.5:4b`): 37/40 met 41 classifier-aanroepen, dezelfde fouten (23, 36, 38) als na `conversation-quick-fixes`.
Unity: batchmode compile zonder fouten, Import Doctor Lines (40 vaste regels, 37 feedbackregels), EditMode Debrief en
AiTalk 32/32 (met de twee nieuwe tests in `DebriefDataTests.cs`).

Live playthroughs (`tests/run_playthroughs.py --save`, `qwen3.5:4b`, 2026-12-12): 17/20. Dezelfde drie falen als vóór
de change (sectie 42): `round1 sad day` en `video call` (END vóór de events) en `round2 ... closed questions` (de
verwachting klopt niet met de data). `round4c he talks about his job` slaagt nu. `round2 ... open questions` faalde de
eerste keer op een CUDA-geheugenfout van Ollama (oorzaak onduidelijk, Piper draait op de CPU) en slaagde opnieuw
gedraaid.

Scores van de bewaarde sessies (nabespreking offline berekend op de live toestand van de behoeften):
- Goede gesprekken: 14/18 (`round1`), 13/18 (`video call`, `round2 ... open questions`), 11/18 (`round4b dog day`,
  `roadmap6 angry turns sad`), 9/18 (`round3`, `interrupts: glasses`).
- Korte functionele tests (1 tot 4 beurten): 0 tot 6/18.
- Grof, geëscaleerd of kritiek: 0/18. Geen gesprek zonder inzet scoort boven 0.
- Het werkpunt was meestal `need_unmet:worry_unseen` (de korte tests komen nooit aan zijn zorg), in de langere gesprekken
  een gemist signaal over de zorg (`missed_cue:worry`, met beurt) of `need_unmet:know_why`.

In 65 gesproken beurten (21 sessies) kwam 38 keer een "This turn"-regel: 12 keer zijn reactie op een vervulde behoefte,
26 keer een duwtje, waarvan 19 naar `know_why`. Voelt hij in de playtest te sturend, dan is dat de eerste plek om te
kijken (bijvoorbeeld een duwtje pas na drie stille antwoorden). De actor deed er mediaan 810 ms over (na
`conversation-quick-fixes` 965 ms): de prompt zonder getallen en met voorbeelden maakt hem niet trager.

`RunPrototype1` en de nabespreking met de live server draait Jalil zelf. Niet getest op de Quest 3 (de AI-server draait
op de laptop, spelen via Quest Link).

## 44. Fixes na de playtest van 2026-12-13 (Liam)

Playtest (sessie `e8cd933fc9a3`, boze dag met de hond Max): hij bleef 23 beurten in `B1_withdrawn`, het vertrouwen
bleef op 37, Max kwam nooit ter sprake en de grafiek in de nabespreking was een rechte lijn.

| Wat | Waar | Hoe |
| --- | --- | --- |
| Tweede uitweg uit een fase | `Engine._advance_phase`, `_phase_condition`; `phases[].or_condition` | B1 opent ook na drie verschillende luisterlabels (`labels_ever_count`), niet enkel na een benoemde emotie |
| Zorg vrij door ernaar te vragen | `Engine._unlock_worry_when_asked`; `days.worries.*.ask_words`, `days.worry_ask_trust_min` (30) | Een vraagwoord van de zorg in de zin + vertrouwen 30 opent de zorg; de acteur krijgt de opdracht ze te vertellen |
| Hulp bij de zorg nooit te vroeg | `Engine._apply_labels` | Zodra de zorg ontdekt is, telt `helped_with_worry` ook in B1; de "te vroeg"-notitie voor de acteur heeft geen meta-woorden meer |
| Minder tweede acteur-aanroepen | `Engine._drop_repeated_sentences` | Herhaalt enkel een deel van het antwoord, dan valt die zin weg in plaats van het model opnieuw te vragen |
| Opwarmen met een echte beurt | `Engine.warm_up` | Eén wegwerpbeurt met de echte prompts, nooit bewaard |
| Amerikaanse uitspraak | `speech.fix_espeak_voice`, `tools/gen_inner_voice.py` | en_US-stemmen met espeak `en` (norman, kristin) krijgen `en-us`; innerlijke stem opnieuw gemaakt |
| Goal-pagina op het klembord | `case` in de scenario-JSON (titel `GOAL: ROOM 1A`), `PatientFilePageSetup` | De Case-pagina werd de Goal-pagina: taak, zes stappen van een goed gesprek (stap 2: de emotie benoemen), de waarschuwing over beloftes en de nachtnotities. Volgorde: Tasks, Patient (SBAR), Goal, Guide. De feiten van de patiënt staan enkel nog op het SBAR-blad |
| Deurkaartje en infobord | `Case_1A.asset`, `Prototype1SceneBuilder.RefreshDoorCard` | Geen vaste zorg (verjaardag) meer; het kaartje van 1A volgt de case |
| Briefinghint | `BriefingDirector.ShowHint` | Enkel boven de controller, niet meer in het paneel (dat in de tafel stond) |

Tests: `tests/test_playtest_2026_12_13.py` speelt de zinnen en labels van de playtest opnieuw af (fixture
`tests/fixtures/playtest_2026-12-13_dog_angry.json`): Max vrij in beurt 8, B2 in beurt 14, opgelost in beurt 16.
Live met Ollama zonder Quest Link 2 à 3 s per beurt (in de playtest met Quest Link en Unity 19 s: de GPU van 8 GB wordt
gedeeld). Teksten door Claude geschreven, na te lezen door de inhoudsexpert. Niet getest op de Quest 3.

### 44b. Aan het bed: drinken, bril, glas en rechtop zitten (playtest 2026-12-13, tweede ronde)

| Wat | Waar | Hoe |
| --- | --- | --- |
| Rechtop zitten herkennen | `actions.sit_up.offer_any` (+ "upright", "help you up", ...), `Engine.agreed_action` | Ook als hij er zelf om vroeg en de verpleegkundige ja zegt ("Of course, I shall help you") |
| Hij drinkt | `PatientUsesItem` (Drink), `HandToMouthIK` op zijn Animator, IK Pass op de base layer van `Patient_Male_Old.controller` | Zijn hand brengt de rand van het glas naar zijn mond, het glas kantelt, het water zakt, daarna zet hij het glas op het nachtkastje |
| Bril op | `PatientUsesItem` (Wear) | De bril gaat van zijn hand naar zijn ogen en blijft aan zijn hoofdbot hangen |
| Ankers in zijn gezicht | `BedsideProps.FaceAnchors` | Ogen en mond als kinderen van het hoofdbot, gemeten op de prefab in bind pose (gezicht = cross(schouders, up)) |
| Glas, karaf, bril | `BedsideProps` (lathe-meshes in `Assets/Hospital/Art/BedsideActions`) | Doorzichtig glas en water (URP Lit transparent), een leesbril uit delen |

Getest: `RunBedsideActions` (rand 9 mm van zijn mond, glas op het nachtkastje, bril op, Try again zet alles terug;
screenshots `docs/Screenshots/bedside_*.png`), `RunPrototype1`, EditMode. Niet op de Quest 3 getest.

### 44c. Debrief zegt enkel wat er gezegd werd (playtest 2026-12-13, tweede ronde)

| Wat | Waar | Hoe |
| --- | --- | --- |
| Geen namen die nooit vielen | `debrief.without_unheard_names`, `debrief.name_roles` in de scenario-JSON | Een naam die in het gesprek niemand zei (Emma, Max, Anna) wordt zijn rol: "his granddaughter", in een betere zin "your granddaughter", in het Nederlands "zijn kleindochter". Citaten en zijn persona blijven zoals ze zijn |
| Geen bewijs uit een zin die hij niet verstond | `debrief.clear_turn`, `misheard` in de log | Vroeg hij "say that again?", dan is de volgende beurt met hetzelfde label het bewijs; anders een compliment zonder citaat |
| "You found it in turn N" | `day_review` gebruikt `worry_told` | `worry_told` telt pas als zijn antwoord de zorg noemt (`told_if_any`, nu ook birthday, granddaughter, Emma, party) |
| Stemmingswissel zegt wat je echt deed | `debrief.day_review.shift_how` | "you named how he felt" of "you apologized", niet altijd "after your apology" |
| Een goed moment in de terugblik | `DebriefDirector.IsGoodMoment`, `MemoryReplay.Play(goodMoment)`, lijnen `memory_look_good` en `memory_good` | Het compliment, of een beurt waarin zijn vertrouwen steeg of zijn spanning daalde (zonder zwak item of kritieke fout): de dokter prijst, zonder "You could have said" |

Getest: Python-tests (`test_playtest_2026_12_13` met deze gevallen, de tweede playtest-sessie opnieuw doorgerekend), `RunDebriefFeedback`
(goed moment geprezen). Twee gekende fouten in de debrief-smoketests staan los hiervan: de notitietekst sinds roadmap 31, en de GC-check
(1 KB verschil per frame op 492 KB editorruis).

### 44d. Zelf naar de dokter wandelen (playtest 2026-12-13, tweede ronde)

| Wat | Waar | Hoe |
| --- | --- | --- |
| Geen teleport meer na het gesprek | `PrototypeFlow._walkToDoctor` (Prototype1: aan), `WalkToDoctor()` | De eindkaart op zwart (met "Dr. Peeters is waiting for you in the briefing room."), daarna sta je weer in kamer 1A |
| De weg | het bordje in de kamer (`_walkHintText`), de GPS en de kaart (doel "Doctor"), de pieper blijft zichtbaar | `PagerCue._flow`: geen nep-voetstappen, de pieper verdwijnt zodra de debrief begint |
| Start van de debrief | `PrototypeFlow._doctorDoors` (`Door_Briefing_Hall`, `Door_Briefing_Corridor`, met de knoppen van `WardDoorSetup`) | Een van die deuren gaat open (of je staat binnen 3 m van de dokter): de debrief begint, de dokter begroet je en neemt je mee naar de tafel |

Try again brengt je nog steeds meteen terug naar de patient. Getest: `RunPrototype1` (je blijft in de kamer, het bordje,
beide deuren, de debrief wacht en start bij de deur), `RunWardNavigation` (GPS naar de dokter tijdens het wandelen),
`RunWardDoors`, `RunDebriefLive` (pieper zonder voetstappen, begroeting). Niet op de Quest 3 getest.

### 45. Quest-playtest 2026-12-14: zijn been en "sad"

| Wat | Waar | Hoe |
| --- | --- | --- |
| Hij vraagt wat er met zijn been is | `needs[know_why]` met `ask_first`, `needs.this_turn`, `Session.asked_need` | Een `ask_first`-behoefte komt als eerste aan bod (op een dag met veel pijn eerst de pijn, die ook `ask_first` heeft, dan zijn been). De instructie: "Ask the nurse straight out what is wrong with your leg". Zolang de verpleegkundige het niet uitlegt (`explained_why_staying`), komt hij erop terug. Zijn antwoord telt eerst voor de behoefte die hij die beurt moest tonen |
| "sad" klonk als "sed" | `speech.BRITISH_FOR_AMERICAN`, `fix_espeak_voice` | norman en kristin zijn getraind op Britse klanken; de Amerikaanse klanken die ze nooit leerden (`æ ɚ ɾ ʔ ᵻ o`) worden de dichtste Britse. De innerlijke stem is opnieuw gemaakt (`tools/gen_inner_voice.py` gebruikt dezelfde functie) |

Getest: `tests/test_playtest_2026_12_14.py`, alle Python-tests, live met Ollama (hij vraagt het in beurt 3 of 4).

### 45b. Tutorial: klembord in een logische volgorde, iets aangeven, het blad (Quest-playtest 2026-12-14)

| Wat | Waar | Hoe |
| --- | --- | --- |
| Eerst X, dan de pagina's | `BriefingLines.json` (volgorde `select`, `clipboard_x`, `clipboard_page`, `hand_over`) | Je leert eerst het klembord wegsteken en terugnemen, pas daarna een pagina omslaan |
| Klembord weg bij de pagina-stap | `BriefingDirector` (`_clipboardAwayHint`) | Is het klembord weg, dan licht X op met "X: take your clipboard"; terug in de hand: weer de pijl |
| Iets aangeven | stap `hand_over`, `Condition.HandedOver`, `BriefingSetup.PracticeCup` | Een glas op tafel (zelfde glas en gloed als aan het bed): grip, en naar de hand van de collega naast je, zoals bij de patient |
| Het blad op tafel | `BriefingSetup.Sheet` | De tekst was ongeveer 50 keer te groot: de schaal van het blad werd niet mee gedraaid met de liggende tekst |

### 45c. De terugblik spreekt het werkpunt niet meer tegen (Quest-playtest 2026-12-14)

Een werkpunt zonder beurt ("you never found out what weighed on him") stuurde de terugblik naar het moment met het laagste
vertrouwen. Dat was een beurt waarin zijn vertrouwen net steeg, dus de dokter zei vlak na "You could have said" dat het een
goed moment was. Nu (`DebriefData.MemoryTurn`): een kritieke fout, anders het werkpunt met een beurt, anders het sleutelmoment
waarop zijn vertrouwen het sterkst daalde (`WorstDrop`, `TrustChange`), anders het compliment. Een goed moment begint met
"Now let's look at a moment that went well." (`memory_intro_good`), en een betere zin komt er alleen als die bij die beurt
hoort (`ItemForTurn` valt niet meer terug op het laagste item). Getest: EditMode `MemoryWithoutTurnToImproveGoesWhereTrustFell`.

## 45. Playtest-feedback 2026-12-14 (Liam, project `Project_feedback`, roadmap 32-40)

De geteste stand is bewaard als tag `stand-2026-12-14` (`65c77ed`, map `Project_openspec`); deze fixes staan op
`feature/liam/playtest-feedback`. Bron: Liams twee sessies van 2026-12-14 (`eb079dce2018`, `53c5da1367ef`).

### 45a. Geen fantoomzinnen uit de spraakherkenning (change `stt-no-prompt-echo`, roadmap 32)

In sessie `53c5` waren 9 van de 34 beurten "A nurse talks to a patient in hospital.": de vaste zin waarmee de prompt
voor Whisper begon. Bij ruis of geluid van de microfoon schrijft Whisper zijn prompt terug, en de server behandelde dat
als een zin van de student (de patiënt antwoordde, de meters bewogen).

| Wat | Waar | Hoe |
| --- | --- | --- |
| Prompt zonder zin | `speech.whisper_prompt` | Enkel `"Words: <hints>."`; de context komt uit algemene ziekenhuiswoorden in `config.json` (`stt_base_vocabulary`: nurse, ward, patient, hospital, doctor) plus de woorden van het scenario en de naam van de student (`Engine.stt_hints_with_base`). Zonder die woorden werd "ward" "word" |
| Stilte weg | `SpeechToText.transcribe_detailed` | Segmenten met `no_speech_prob` > `stt_no_speech_prob` (0,6) en `avg_logprob` < `stt_no_speech_logprob` (-1,0) vallen weg (regel van Whisper zelf) |
| Fantoom negeren | `speech.is_phantom`, `server.turn_audio` | De oude zin of de prompt (ook herhaald), of enkel hintwoorden en vulwoorden: antwoord `{"echo": true, "phantom": true}`, de bestaande echo-route in Unity negeert het (geen beurt, geen "zeg het nog eens"), bewaard in `session.phantoms` |

Meting op de testbestanden (`tests/audio/*.wav`, zinnen van Piper, stilte, ruis, adem, brom), CPU int8: voor en na
dezelfde zinnen, ruis en stilte geven niets. De fantoomzin zelf kwam niet uit kunstmatige ruis, dus de controle op de
server is het echte vangnet. Test: `tests/test_stt_phantoms.py`.

### 45b. Hij herhaalt zichzelf niet (change `patient-no-repeats`, roadmap 33)

"It feels pointless. Lying here doing nothing makes me feel useless." kwam 5 keer terug: als ook de tweede poging van
het model een eerdere zin herhaalde, hield `_act` ze toch ("kept the second reply", 9 keer in sessie `53c5`). Ook
"Thank you. I can see more of the room now." na "I will give you water" was zo'n herhaling.

| Wat | Waar | Hoe |
| --- | --- | --- |
| Na de tweede poging | `Engine._act` | Herhaalde zinnen vallen weg; blijft er geen zin van 4+ woorden over, dan een reservezin |
| Reservezin zonder herhaling | `Scenario.fallback_line(said)`, `_own_lines` | Een zin uit `fallback_lines` die hij nog niet zei, anders de langst geleden; ook bij een mislukte classifier, een reactie en een vraag |

Test: `tests/test_no_repeats.py` (de zinnen van de playtest opnieuw). Geen nieuwe teksten. Niet getest op de Quest 3.

Live met Ollama (`tests/run_playthroughs.py`, 2026-12-14): 20 gesprekken, 66 antwoorden, geen zin twee keer, 1 keer een
reservezin. 4 playthroughs falen (round1 sad day, round2 closed questions, round4c job, video call); ze falen ook op
`stand-2026-12-14`, dus niet door deze changes. Unity batchmode compile-check: 0 fouten.

### 45c. Vragen over zijn leven zijn niet off topic (change `personal-questions-on-topic`, roadmap 42)

Playthrough round4c (faalde ook op `stand-2026-12-14`): "What did you do for a living, before all this?" werd
`off_topic`, de labels vielen weg, hij weigerde ("I just want to lie here. Not that.") en de spanning steeg.

| Wat | Waar | Hoe |
| --- | --- | --- |
| Instructie | `Engine._classify` | Bewust ongewijzigd: met een extra zin over zijn leven plakte het model `offered_alternative_connection` op vragen over familie (labeltest 38/43) |
| Regel in Python | `engine.about_him`, `labels_common.json` (`about_him_words`) | Zegt het model toch off topic en spreekt de zin hem aan ("you", "your") met een woord over zijn leven, dan telt de zin gewoon (notitie `off_topic: about him`); een open vraag (what, how, why, tell me) zonder labels krijgt `asked_open_question`. Gewone babbel ("Did you see the football?") blijft off topic |
| Labeltest | `tests/run_label_tests.py`, `tests/disappointed_patient.jsonl` | Een regel kan `"off_topic": true/false` eisen; drie nieuwe zinnen |

Labeltest 39/43 voor, 41/43 na (de 2 foute waren al fout: beledigingen krijgen ook `dismissive`); round4c 3/3.
Test: `tests/test_personal_questions.py`. De woordenlijst is generiek, voor elk scenario.

### 45d. De nachtnotitie verraadt de broer niet (change `night-note-no-brother`, roadmap 43)

De notitie van de bange dag (`days.worries.losing_leg.observation`) zei "He mentioned his brother.", bijna de verborgen
zorg (zijn broer verloor een been). Nu: "He kept staring at his leg and asked how bad the infection really is."
"brother" staat in `forbidden_in_observation`, zodat `tests/test_handover.py` het bewaakt; `tests/test_engine_rules.py`
eist nu dat de broer er niet in staat. Zijn eigen hint in het gesprek ("I keep thinking about my brother.") blijft. De
playthrough round2 verwacht "knee" in zijn opening (sinds roadmap 22). Tekst na te lezen door de inhoudsexpert.

Alle playthroughs na 42 en 43 (2026-12-14): 18/20. De 2 die falen (round1 sad day, video call) zijn roadmap 41: het
gesprek eindigt zodra hij ja zegt op een kleine stap, de actie volgt nooit. Unity compile-check: 0 fouten.

### 45e. Gedag zeggen beëindigt het gesprek, checklist van zijn noden (change `goodbye-ends-the-talk`, roadmap 41 en 39)

Liam koos (2026-12-14): het gesprek stopt niet meer zodra hij ja zegt op een kleine stap, want dan volgde de actie (water,
rechtop helpen, videobellen) nooit. Het eindigt pas als de student gedag zegt. Een vroeg afscheid mag: de nabespreking
toont dan de noden die nog open stonden. Het doel op het klembord is een checklist van zijn noden.

| Wat | Waar | Hoe |
| --- | --- | --- |
| END is "gerust" | `Engine._advance_phase`, scenario `end_on_goodbye` | Bereikt hij END (`end_reason` resolved), dan krijgt de sessie `settled_turn` en een notitie, maar `ended` blijft leeg: hij praat verder en de acties lopen nog. ESCALATED en kritieke fouten eindigen zoals vroeger. Scenario's zonder `end_on_goodbye` (de andere vier) eindigen nog op END |
| Afscheid herkennen | `engine.is_goodbye`, `rules.goodbye_words` en `rules.goodbye_not_if` in de scenario-JSON | In Python, hele woorden: "goodbye", "bye", "see you later", "take care", "I'll come back later"... Niet bij "right back", "in a minute", "with your", "take care of" (even weg of iets anders). Het label `said_goodbye` (`labels_common.json`, zonder effect) komt erbij of valt weg volgens die regel; een afscheid is nooit off topic. `server.py` laat een los "Bye." door ondanks `stt_min_words` |
| Zijn afscheid en de eindreden | `Engine.run_turn` | Bij een afscheid gaat `goodbye_note` naar de acteur (een korte groet in zijn stemming, geen vraag). Na zijn antwoord: `resolved` als alle noden van de checklist `met` zijn, anders `goodbye` (notitie met de open noden). "Bye" en "Goodbye" tellen niet als naam (`_NOT_NAMES`) |
| Checklist | `engine.checklist_of`, `checklist_done`; `scenario_meta` | `meta.checklist` = titel (`case.checklist_title`) en de noden van de dag (`needs[].note_en`, open eerst op prioriteit, de verborgen zorg als "Ask about what he hints at"), dan `case.goodbye_line`. Elke beurt en elk event geeft `checklist_done` (noden met status `met`, plus `goodbye`). De zes stappen van een goed gesprek zijn weg uit `case.lines` |
| Klembord | `NeedsChecklist` (`Assets/Hospital/Scripts/AiTalk/`), `NeedsChecklistSetup` (editor, vanuit `LiamPrototype1Setup`) | Op de Goal-pagina: de tekst (taak, waarschuwing, nachtnotities) bovenaan, de checklist eronder. Het component zit op de patiënt (altijd actief: het klembord hangt aan de linkercontroller, die XRI uitschakelt als hij niet gevolgd wordt); de AudioSource van het klembord speelt het geluid, of `PlayClipAtPoint` op die plek als het klembord uit staat: een nieuw afgevinkt id speelt meteen `PenStrike.wav` en trekt een pennenstreep over de regel zodra de Goal-pagina open is. Een nieuw gesprek (Try again) begint zonder strepen. `AiNpc.ChecklistDone` houdt de laatste lijst bij |
| Pengeluid | `Tools/AiServer/tools/gen_pen_sound.py` -> `Assets/Hospital/Audio/Clipboard/PenStrike.wav` | Gegenereerd (gefilterde ruis, 0,42 s), placeholder tot een echte opname |
| Eindkaart (Jalil) | `PrototypeFlow` (`Assets/_Project/Scripts/AiTalk/`) | Nieuwe tekst bij `resolved` ("You said goodbye after helping him with everything he needed today...") en een kaart voor `goodbye` (geel, "Not everything he needed today was done..."). `AiDebriefPanel` toont "Said goodbye, needs still open". **Voor Jalil:** raakt zijn `PrototypeFlow`; `Prototype1_LOD.unity` heeft nog de oude tekst tot zijn builder opnieuw draait |

Teksten (checklist, afscheid, eindkaart) geschreven door Claude, na te lezen door de inhoudsexpert.
Tests: `tests/test_goodbye.py` (FakeLlm), EditMode `NeedsChecklistTests` (4), labeltest met 4 nieuwe zinnen,
playthroughs round1, round2-open en video call eindigen met "Take care, I'll come back this afternoon. Goodbye."
Labeltest: met het nieuwe label in de lijst kreeg "What did you do for a living, before all this?" het label
`offered_alternative_connection`. Dat label heeft nu een `requires_any` (video, call, phone, photo, message...), en een open
vraag over hem waarvan alle labels wegvallen, wordt `asked_open_question` (`Engine._filter_labels`). Resultaat 45/47
(de 2 foute zijn beledigingen, al fout sinds 42). Alle playthroughs slagen (round1 en video call, al lang fout, nu ook).
`test_conversation_length.py`: de checks "minstens 10 beurten" falen (END na 6 tot 9 beurten), ook op de bevroren stand
`stand-2026-12-14`, dus niet door deze change. Unity: compile 0 fouten, EditMode 23/23. Niet getest op de Quest 3.

### 45f. De betere zin na "You could have said" is altijd hoorbaar (change `debrief-better-line-heard`, roadmap 40)

Playtest 2026-12-14 (sessie 2, geëscaleerd, verjaardag): de dokter zei "You could have said:" en daarna niets. Oorzaak:
de dag geeft rubric-item 5 een eigen betere zin (de `help_example` van de zorg, bv. "We could set up a video call so
you can see her on her birthday."). De opgenomen clip `s1_item5_better` zegt een andere zin, dus
`DebriefVoiceLibrary.For` liet de clip bewust weg, en in Prototype1 staat de ondertitel van de dokter uit
(`_showSubtitle`): niets te horen, niets te zien.

| Wat | Waar | Hoe |
| --- | --- | --- |
| Live stem voor gewijzigde zinnen | `server.with_doctor_voice` | Naast de feedbackpunten krijgt elk item waarvan `better_phrase` verschilt van het scenario zoals in het bestand (`engine.scenario(id).raw`, niet `session.scenario.raw`: dat heeft de dag al) een `better_audio_wav_base64` in de stem van de dokter. Enkel in het antwoord, niet in de bewaarde sessie. Een stem die faalt: lege audio, de tekst blijft |
| Clip kiezen | `DebriefDirector.BetterLineFor` | De opgenomen clip als zijn tekst deze zin is (`DebriefVoiceLibrary.HasClipFor`), anders de live clip van de server (`DebriefItem.BetterClip`, vrijgegeven in `DebriefData.ReleaseClips`), anders enkel tekst. Geen zin: geen lijn, dus geen "You could have said" |
| Nooit stil en onzichtbaar | `DoctorSpeaker._subtitleWhenNoVoice` (standaard aan) | Een lijn met tekst maar zonder clip toont haar ondertitel, ook waar de ondertitel uit staat (Prototype1). Dekt ook een mislukte live stem van een feedbackpunt. `CurrentHasVoice` voor tests |

Tests: `tests/test_debrief_better_voice.py` (geen Ollama of Piper), EditMode `DebriefBetterLineTests` (6, debrief-tests
21/21), smoke test `RunDebriefFeedback`: de herinnering van item 5 met de zin van de dag zegt ze met stem. In die smoke
test faalt één oudere check ("note 3 the praise" verwacht "named his sadness", de data zegt sinds roadmap 31 "You named his
feeling"), niet door deze change. Niet getest op de Quest 3.

### 45g. Hij kent zijn diagnose, hij wil ze begrijpen (change `knows-diagnosis-wants-explanation`, roadmap 44)

Playtest 2026-12-14 (tweede ronde): hij deed alsof niemand hem iets verteld had ("What is actually wrong with my leg?",
"Nobody tells me anything"). In het echt heeft de dokter het al gezegd: infectie rond de nieuwe knie, antibiotica via
het infuus, nog een paar dagen. Wat hij mist is begrijpen, en een verpleegkundige die hem daarbij helpt.

| Wat | Waar (`disappointed_patient.json`) | Hoe |
| --- | --- | --- |
| Hij weet het | `persona.description`, `facts[0]` | De dokter vertelde het vanochtend op haar ronde; hij weet WAT, niet waarom het zo lang duurt, of het ernstig is, waarom het infuus |
| Zijn vraag | `needs[know_why]` | Id blijft. `cue_note`: één vraag om het te begrijpen, nooit "wat is er met mijn been". `cue_words` zonder "nobody tells" / "wrong with", met "so long", "serious", "worse". Checklist: "Help him understand his illness" |
| Voldaan / deels | `explained_why_staying` (breder), nieuw label `asked_what_he_knows` | Eerlijk antwoord op zijn vraag = voldaan. Eerst vragen wat de dokter zei = deels (zoals `deferred_to_doctor`, `gave_concrete_timeline`), telt ook mee in de B1-uitweg (`or_condition`). De beschrijving van `explained_why_staying` zegt expliciet dat geruststellen over wat nu of straks gebeurt `reassured` is: zonder die zin pakte het model twee oude labelzinnen fout |
| Openingen | `days.moods.afraid/angry` | afraid: "Nurse... the doctor said it's an infection. Is that bad? Could it get worse?" (meteen een hint van `know_why`), angry: "Finally someone. The doctor said a few more days. Why does this take so long?" |
| Begrepen | `rules.understood.note_by_mood` | "explained your illness" in plaats van enkel "why you have to stay" |
| Nabespreking | rubric-item 3 | "Helps him understand his illness"; feedback 0/1/2 en betere zin nieuw, clips `s1_item3_*` opnieuw gemaakt (`gen_doctor_lines.py --only-missing`, import via `DebriefAssets.ImportMenu`) |
| Gedachte (patient view) | `InnerVoiceByWorry.json`, `InnerVoiceLines.asset` | `losing_leg`/anger: "The doctor said infection and walked off. What does that even mean?" + clip (`gen_inner_voice.py losing_leg_anger`) |

Alle nieuwe teksten zijn van Claude, na te lezen door de inhoudsexpert. Tests: `tests/test_knows_diagnosis.py`,
8 nieuwe labelzinnen (labeltests 54/55, de ene fout is een scheldzin die ook voordien fout ging), `test_needs.py` en
`test_playtest_2026_12_14.py` volgen het nieuwe gedrag (de afraid-opening is nu een hint van `know_why`). Niet getest op
de Quest 3.

### 45h. Elektrische bedden en de acties in de juiste volgorde (change `electric-beds-actions-in-order`, roadmap 34 en 36)

Playtest 2026-12-14: hij dronk liggend, vroeg na het drinken opnieuw water, en zei op "I will give you water" (zonder
water) de reactie van rechtop zitten. En: alle bedden elektrisch, rechtop helpen met een afstandsbediening.

**Server** (`engine.py`, data in `disappointed_patient.json` `rules.bed` en `events`)

| Wat | Hoe |
| --- | --- |
| Houding | `Session.posture`: `lying`, `sitting` (rechtop in bed) of `edge` (start `getting_up`). Events zetten ze (`rules.bed.posture_after`: `helped_sit_up` en `bed_raised_unasked` = sitting, `bed_lowered` = lying); `kept_him_safe` op de rand = lying |
| Gedane acties | `Session.done_actions` (uit `actions.*.event`); weer plat maakt `sit_up` opnieuw mogelijk. Beide in het transcript |
| Prompt | Eén regel met zijn houding en wat al gedaan is ("Do not ask for these again") |
| Al gedaan aanbod | `_offer_prompt` en `_accepts`: vriendelijk nee, `accepts` false (ook `sit_up` als hij niet ligt) |
| Antwoordcontrole | `_bed_problem`: een reactiezin van een event die in dit gesprek gezegd werd, of een vraag om een gedane actie = nieuwe poging, daarna de reservezin |
| Nieuwe events | `bed_raised_unasked` (spanning +3, vertrouwen -3, "Whoa... warn me first?"), `bed_lowered` (niets), `water_while_lying` ("Can you raise my bed first? I'll spill it.") |

**Unity**

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `ElectricBedBuilder` | `Assets/Hospital/Editor/UWard` | Bed uit primitieven in alle 15 kamers (`UWardBuilder.BuildRoomPrefab`), op de voetafdruk van het Kenney-bed (2,00 x 1,02 m, gemeten met een probe), matras op 0,5 m. `HeadSection` (scharnier op matrashoogte, 0,30 m van het midden naar het hoofdeinde, net voorbij zijn onderrug) met matras en kussen, bedhekken langs het bovenlichaam, `Remote` met knoppen UP/DOWN aan een `Cord` aan de buitenkant van het voeteneinde. `MakeInteractive` (enkel 1A) voegt het motorgeluid en de werkende afstandsbediening toe. Bewegende delen zijn niet static |
| `ElectricBed` | `Scripts/BedsideActions` | Hoek 0 tot 60 graden, 12 graden per seconde, motorgeluid (`Audio/Bed/BedMotor.wav`, gemaakt met `tools/gen_bed_motor.py`, placeholder). `RaisedPastHalf` en `Lowered` (plat na over de helft), `ResetBed` zonder events |
| `BedRemote` | idem | Grip = vastnemen, joystick van die hand omhoog/omlaag; of met de laser een knop vasthouden. Losgelaten hangt hij terug; verder dan 1,4 m glipt hij uit de hand. De kabel volgt |
| `BedPosture` | idem, op de patiënt | Na de Animator (volgorde 40, voor `HeadLookAt`) draaien rug, borst en nek (0,75 / 0,2 / 0,05) rond de as van het scharnier. Niet op de bedrand. `Unrotate` laat `HandToMouthIK` mikken waar zijn mond zonder die draai zou zijn (anders zat het glas 0,29 m naast zijn mond) |
| `RaiseBedAction` | idem, op de afstandsbediening | Is `sit_up`: na zijn ja gloeit de afstandsbediening; `BedsideActions` voltooit ze als het bed over de helft gaat |
| `BedsideActions` | idem | Bed over de helft na zijn ja = `helped_sit_up`; zonder ja = `bed_raised_unasked` (één keer tot het weer plat is); weer plat = `bed_lowered` en `sit_up` moet opnieuw. Het glas (`HandOverItem.CanHandOver`) neemt hij niet liggend: het gaat terug, blijft ontgrendeld, `water_while_lying` hoogstens om de 10 s. Try again legt het bed plat en hem terug neer |
| `SitUpAction` | idem | Geen knop meer; blijft (verborgen, `Sit On Edge (getting_up start)`) voor de start `getting_up` van `PatientPresence` |

De kamerprefabs zitten ook in Prototype1, Prototype1_LOD en `liam_ai_gesprek_test`: die hebben dus ook elektrische
bedden. Enkel Prototype1 (opnieuw gebouwd) heeft een werkende afstandsbediening in 1A.

Tests: `tests/test_actions_in_order.py`, playthroughs 20/20 (round1 nu met een liggende start), EditMode
`ElectricBedTests` (9) en `UWardSceneTests` (16), Play mode `RunBedsideActions` (herschreven voor het bed),
`RunPatientPresence`, `RunScenario1Patient`, `RunBedsideActionsLive` (met de AI-server). Niet getest op de Quest 3:
de afstandsbediening in de hand, de joystick naast het lopen, zijn rug die het bed volgt, 72 fps.

### 45i. Herinnering aan de patient view, het klembord opent op Goal (change `patient-view-reminder-goal-first`, roadmap 45 en 46)

Playtest 2026-12-14 (tweede ronde): spelers vergeten de patient view (Y) tijdens het gesprek, en de Goal-pagina van
het klembord (taak, nachtnotities, checklist van zijn noden) wordt over het hoofd gezien.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `PatientViewReminder` | `Assets/Hospital/Scripts/AiTalk` | Luistert naar `AiNpc.TurnApplied` en `ConversationStarting` en naar `PovController.PovChanged` (Jalil, enkel gelezen). Na 3 beurten van de student zonder Y (opening, echo, retry en reserveantwoorden tellen niet), of eerder als zijn vertrouwen in één beurt 10 of meer zakt: de Y-knop op de linkercontroller pulseert (eigen `ControllerButtonHighlight`, `Secondary`), een trilling (om de 2 s opnieuw) en het label "Y: see through his eyes". Hoogstens 2 keer per gesprek, daarna telt het opnieuw vanaf 0 beurten; niet als hij Y al gebruikte, niet in de patient view, niet als `PovController.WhyNot()` een reden geeft (te ver, te snel, geen gesprek). Weg na 6 s of bij een wissel. Alle getallen en de tekst in de inspector |
| `PatientViewReminderSetup` | `Assets/Hospital/Editor/AiTalk` | Eigen marker (geel `ButtonHighlight.mat` van de briefing) en label op `Left Controller`, los van die van de tutorial; vanuit `LiamPrototype1Setup` na `BriefingSetup` |
| `ClipboardStartPage` | `Assets/Hospital/Scripts/AiTalk`, op het klembord | Toont de pagina met de naam `Goal` in `Start` (na `DevClipboard.Awake`, dus wanneer het klembord voor het eerst actief wordt: het hangt aan de linkercontroller) en bij `AiShift.StageChanged` naar `Running`. Voordien opende het op Tasks (volgorde Tasks, Patient, Goal, Guide). Een naam die niet bestaat, verandert niets. `DevClipboard` en `AiShift` (Jalil) worden niet aangepast |
| `ClipboardStartPageSetup` | `Assets/Hospital/Editor/AiTalk` | Vanuit `LiamPrototype1Setup` na `NurseNameEntrySetup` |

Het label staat op dezelfde plek als de hints van de tutorial, boven de linkercontroller: met het klembord in die hand
bedekt het 6 s een deel van het klembord. De tekst van het label is van Claude en moet nog nagelezen worden door de
inhoudsexpert.

Tests: EditMode `PatientViewReminderTests` (11: de regels van de herinnering en de startpagina), Play mode
`RunPatientViewReminder` (Prototype1, zonder AI-server: Goal bij de start en bij de start van de shift, de herinnering
bekabeld, uit zolang wisselen niet kan, Y licht op na 3 beurten, weg bij een wissel). Niet getest op de Quest 3:
zichtbaarheid en hinder van het label, de trilling, 72 fps.

### 45j. Zijn gsm op het nachtkastje in plaats van de tablet (change `phone-on-nightstand`, roadmap 50)

Playtest 2026-12-17 (sessie `2e518ebc4543`): hij wilde zijn kleindochter bellen, vroeg zijn gsm en daarna "the iPad",
maar er was niets om aan te geven. Zijn gsm bestond enkel op een `on_phone`-dag (nooit vast te nemen), `phone_ring`
rinkelde vanop een leeg nachtkastje, en de tablet op de kar was niet herkenbaar.

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `BedsideActionsSetup.BuildPhone` | `Assets/Hospital/Editor/BedsideActions` | Zijn gsm (donkere plaat, blauw scherm, warm "call"-scherm als `OnWhenDone`, gloeiring) als `HandOverItem` op het nachtkastje van 1A, naast de bril. Twee bindings: `video_call` (event `video_call`) en `answer_phone` (event `answered_phone`). De tablet is weg |
| `BedsideActions` | `Assets/Hospital/Scripts/BedsideActions` | Onthoudt welke binding een voorwerp ontgrendelde (`_unlockedBy`) en stuurt bij de overhandiging dat event. `turn.interruption.id == "phone_ring"` ontgrendelt `answer_phone`. Houdt hij het voorwerp al vast (opgenomen) en zegt hij ja op het videogesprek, dan telt dat meteen |
| `PatientPresence(Setup)` | `Assets/Hospital/Scripts/AiTalk`, `Assets/Hospital/Editor/AiTalk` | Geen eigen gsm meer: leent de gsm van de bedacties voor de start `on_phone` (in zijn rechterhand, echte grootte) en legt hem na de opening terug. Na `ResetAll` (nieuw gesprek) neemt hij hem opnieuw vast. Het belgeluid (`InterruptionSounds`) zit op de gsm |
| Scenario-JSON | `Tools/AiServer/scenarios/disappointed_patient.json` | `actions.video_call`: geen tablet-woorden meer, wel "a call", "call her", "your phone", "ring her"...; `offer_text` "help you call your family on your phone". `events.answered_phone` met `handles_interruption: phone_ring` |
| `Engine._handle_interruption_by_event` | `Tools/AiServer/engine.py` | Een event met `handles_interruption` telt de laatste nog niet afgehandelde onderbreking van die soort als afgehandeld: haar `handled_effect`, één keer, ook te laat; nooit dubbel als de woorden ze al afhandelden |

De gsm geven kan enkel na zijn ja (of als hij rinkelt), zoals het water (keuze van Liam). De reactiezinnen van
`answered_phone` en de tekst van het aanbod zijn van Claude en moeten nog nagelezen worden door de inhoudsexpert.

Tests: `tests/test_patient_phone.py` (aanbod zonder "video", geen tablet in de prompts, opnemen telt één keer, ook te
laat), playthroughs 20/20; EditMode `PhoneBindingTests` (5); Play mode `RunPatientPresence` (gsm op het nachtkastje,
in zijn hand bij `on_phone`, belgeluid uit de gsm, videogesprek, opnemen). Niet getest op de Quest 3.

### 45k. De tutorial overslaan (roadmap 37, 2026-12-17)

Op vraag van Liam: wie de controls al kent, slaat de tutorial in de briefingruimte over; de overdracht van de
nachtverpleegster blijft (dag, zorgen, nachtnotities).

| Onderdeel | Waar | Wat |
| --- | --- | --- |
| `BriefingDirector` | `Assets/Hospital/Scripts/Briefing` | De stappen lopen in een eigen coroutine (`RunSteps`). B op de rechtercontroller (`_skipAction`, `secondaryButton`, in de editor ook K) `SkipHoldSeconds` lang ingedrukt tijdens de stappen: `SkipTutorial()` stopt ze, `EndSkippedTutorial()` ruimt op (stem van de tutor, ballon, ondertitel, hints, oplichtende knoppen), het blad gaat op het klembord zoals bij het aanklikken, de oefenbeker terug op tafel; daarna de overdracht zoals altijd. Tijdens de overdracht doet B niets |
| `BriefingSetup` | `Assets/Hospital/Editor/Briefing` | Een bordje bovenaan het whiteboard, naar de speler gericht, enkel zichtbaar tijdens de tutorial (`_skipHint`) |
| `BriefingLines.json` / `BriefingScript` | `Assets/Hospital/Data/Briefing` | `skip_hint` (tekst van het bordje) en `skip_hold_seconds` (1 s) |

B is in Prototype1 vrij (A en B gebruikt enkel `PatientViewTestControls` in de testscene). De tekst van het bordje is
van Claude en moet nog nagelezen worden door de inhoudsexpert. Test: Play mode `RunBriefingSkip` (het bordje tijdens de
tutorial, overslaan in de draaistap, alles opgeruimd, de overdracht volgt en kan zelf niet overgeslagen worden, terug in
de lobby). Niet getest op de Quest 3.

## 46. LOD-mensen in Prototype1, de LOD-patiënt en klikbare deuren (2026-12-16, Jalil)

**Waarom.** Bij het testen zag Jalil in Prototype1 nog de oude patiënt en de oude dokters: de LOD-verpleegkundigen (39)
en de LOD-dokters (41) stonden enkel in de kopie `Prototype1_LOD`. Keuzes van Jalil: de LOD-mensen in Prototype1 zelf,
de patiënt ook in drie LOD's (één look, naar de casus), het hele hospital bijwerken, en deuren die je opent door erop te
klikken (36.6, update 2026-12-16).

**Liam's nieuwste werk.** Eerst `origin/gameplay/feedback` (14 commits, o.a. de elektrische bedden in elke kamer van de
U-afdeling, 45h) in `jalil` gemerged. Prototype1 wordt gebouwd vanuit Liam's U-afdeling, dus de nieuwe bedden staan er
vanzelf in; er staan geen losse oude bed-assets meer in de scene.

**LOD-mensen in Prototype1.** `Prototype1SceneBuilder.BuildScene` roept na `Prototype1CharacterSetup.AddToScene` nu
`Prototype1LodSceneBuilder.ApplyToOpenScene()` op: dezelfde wissels als vroeger in de kopie (vijf lobbyverpleegkundigen,
drie dokters, de hoofddokter inbegrepen). `Prototype1_LOD.unity` en menu 13 zijn weg; de previews van
`Prototype1LodSceneBuilder` openen nu Prototype1.

**De LOD-patiënt** (change `lod-patient`). Mr. X uit Case_1A: 51 jaar, nieuwe rechterknie, de huid rond de knie
ontstoken, antibiotica, bedrust. De download van de verpleegkundige staat niet meer op deze pc, dus vertrekt
`Tools/Blender/patient_lod.py` van de gegenereerde oudere man van de LOD-verpleegkundige (`NurseLOD_Male_Older.fbx`, de
25 Mixamo-botten van Liam's personages, drie LOD's):
- Weg: muts, mondmasker, de haarkaarten (de wimpers blijven) en de huid van de handen (de pipeline van de verpleegkundige
  had de vingers onder de handschoenen grotendeels weggeknipt). De handschoenen worden de handen: hun tegel in de kleur
  van zijn onderarm (gemeten in de huidtextuur), mat; de manchet gaat net onder de huid van de onderarm.
- Haar en baard in de huidtextuur, vanuit de 3D-positie van elke texel (een positiekaart van LOD0): kort, bruin met
  grijs (ruis in 3D, zodat de twee UV-helften van het hoofd gelijk zijn), een wat hoge haarlijn, over de oren, iets dunner
  op de kruin; stoppels van een dag op kin, kaak en bovenlip, niet op de lippen. Kost geen driehoeken en is op elke LOD
  hetzelfde.
- Kleren: de scrubs worden een lichtblauwe ziekenhuispyjama (de schaduw van de stof blijft), de schoenen grijze sokken.
  De roze rand van de oogbollen is lichter gemaakt (las als eyeliner).
- Zijn been: de rechterbroekspijp is 13 cm boven de knie opgerold (een zoom in pyjamastof), daaronder een verbonden been
  (crêpeverband van boven de knie tot in de sok, 384 driehoeken, geskind op dij en onderbeen) met een vlek van wondvocht
  en wat bloed op de knie. Het verband staat op de tegel van het weggevallen mondmasker. Liam's buis rond de knie
  (`PatientPovSetup.AddBandage`) paste niet: ze meet de wijde broekspijp en werd een grote witte cilinder over de broek.
- De 14 gezichtsvormen van Liam op LOD0 (`nurse_face.py`).

Driehoeken: LOD0 12.221, LOD1 5.161, LOD2 2.057 (verband inbegrepen). Unity: `PatientLodSetup` (menu *ProCommVR >
Setup > Patient LOD*) zet de materialen (URP Lit specular, zoals de LOD-verpleegkundige), de FBX als Humanoid met de
mapping van Liam's verpleegkundige, en maakt `Prefabs/Characters/PatientLOD/PatientX_LOD.prefab`: Liam's
`Patient_Male_Old.controller`, een LODGroup (het verband in alle drie de LOD's), Liam's gezichtscomponenten op LOD0.
Daarna schrijft het de catalogus opnieuw: de variaties `MrX_51*` zijn nu voor `PatientX_LOD` (zonder haarkleur, zijn haar
zit in de textuur). `LiamPrototype1Setup` vraagt de patiënt aan `PatientLodSetup.ScenarioOnePatient()` (de LOD-patiënt
als zijn FBX er is, anders `PatientX_Scenario1`); de rest (ligpose, aan het bed, presence, debrief) loopt ongewijzigd op
hem. Previews: `PatientLodSetup.RenderPreviews` en de Blender-beelden in `docs/Screenshots/patient_lod/`.

**Tests** (2026-12-16, Prototype1 opnieuw gebouwd): `RunScenario1Patient`, `RunBedsideActions`, `RunPatientPresence`,
`RunDebriefFeedback`, `RunCharacterVariations`, `RunPatientViewReminder`, `RunWardDoors`, `RunPrototype1DevMode` en
`RunTalkStatusHud` geslaagd; `RunWardNavigation` enkel op de bekende GC-check na. De Animator van de patiënt animeert
altijd (zoals bij Liam's patiënt): met `CullUpdateTransforms` mat `SitUpAction` de botten van een patiënt buiten beeld
en faalde het opzitten op de bedrand. `RunCharacterVariations` kijkt nu naar de LOD-verpleegkundigen in de lobby.
Screenshots van de LOD-patiënt in de kamer in
`docs/Screenshots/patient_lod/scene/`. De controle op het verband in `RunScenario1Patient` aanvaardt nu ook het geskinde
verband van de LOD-patiënt. In `RunDebriefFeedback` verwachtte de test nog "named his sadness"; sinds 43 (2026-12-12) is
het compliment algemener ("You named his feeling"): de verwachting is aangepast.

**Bekend.** Het rig heeft geen vingerbotten (zoals de LOD-verpleegkundigen): een hand die tegen het lichaam rust, kan wat
gekreukt ogen. Niet getest op de Quest 3 (72 fps met de LOD-mensen en de patiënt, hoe het verband en de bordjes op de
deuren er in de headset uitzien).

## 47. Het hospital opnieuw ingericht met de hospital-download, het bed elektrisch (2026-12-16, Jalil, change `hospital-kit`)

**Waarom.** Jalil voegde de hospital-assets opnieuw toe (`hospital/` in de root: `source/hospital.glb`, 46 MB, een hele
verdieping gemaakt met SimLab, en 59 texturen). Vraag: het hospital ermee opnieuw bouwen, met een bed dat de
functionaliteit van Liam's elektrische bed heeft. Keuzes van Jalil: Liam's indeling met de nieuwe look (zijn U-afdeling,
kamers, namen en ankers blijven, de meubels komen uit de download), de assets niet vereenvoudigen, de ruwe download
niet in Git (`.gitignore`). Licentie: CC-BY 4.0, auteur neutralize (Sketchfab, zie `CREDITS.md`).

**Waarom niet de hele verdieping.** De GLB is 6,5 miljoen driehoeken in 10.604 meshes, elk stuk een losse soep van
vlakken. De muren (`3DGeom-1`) hebben geen materialen en een andere indeling dan Liam's U-afdeling, waar de scenario's,
deuren, navigatie en ankers op steunen. Daarom komen enkel de meubels mee, op volle detail.

**Blender: `Tools/Blender/hospital_kit.py`** (zie `Tools/Blender/README.md`). Per stuk de meshes van zijn groep, zonder
de yaw van de groep (de Y-up-naar-Z-up-draai van de export blijft), footprint gecentreerd, onderkant op de vloer.
Output in `Assets/ThirdParty/Sketchfab/HospitalKit/`: `Models/*.fbx`, `Textures/` en `kit.json` (stukken, materialen
met kleur, metallic, roughness, textuur en doorzichtigheid, de maten van het bed). Stukken: het bed, het gaspaneel
(`BedHeadPanel`), het nachtkastje, de infuuspaal, de bureaustoel, de monitor, het toetsenbord en de wachtbank. Samen
ongeveer 112.000 driehoeken.

**Het bed.** In de download is het een bed met een slinger, de rugleuning vast op 18,7 graden en de matras in dezelfde
soep als het frame. Het script snijdt het frame op het scharniervlak, neemt de rugleuning (met haar stuk matras en de
bovenkant van haar steun) eruit als `Mattress_Head`, legt die plat, schaalt het bed naar 2,15 m lang (de breedte mee,
de hoogte niet: matras op 0,57 m) en voegt een kussen toe. Delen: `Frame`, `Mattress_Head`, `Pillow`. 23.762 driehoeken.

**Unity: `HospitalKitSetup`** (`Assets/_Project/Editor/`, menu *ProCommVR > Setup > Hospital Kit*, batch `RunBatch`).
URP Lit-materialen uit `kit.json` in `HospitalKit/Materials` (glas transparant, een standaardmateriaal voor meshes
zonder materiaal, zoals de infuuspaal), texturen op volle grootte (tot 4096), de materialen geremapt op de FBX'en.
Prefabs in `Assets/_Project/Prefabs/HospitalKit/<Stuk>.prefab`, voorkant +Z, oorsprong midden op de vloer. Het
bed-prefab: `Model` (Frame vast), `HeadSection` (het scharnier: bovenkant van de matras waar de rugleuning begint, met
`Mattress_Head` en `Pillow` eronder) en `FootboardTop` (waar de afstandsbediening hangt: x aan de stoelkant, y de
bovenste stang van het voeteinde, z de buitenkant).

**Liam's functionaliteit op het nieuwe bed.** `ElectricBedBuilder.BuildKit(parent, name)` zet het prefab in de scene
(uitgepakt), geeft elk deel een MeshCollider, hangt de afstandsbediening met snoer aan het voeteinde (`AddRemote`, nu
gedeeld met Liam's primitieve bed, met dezelfde maten) en voegt `ElectricBed` toe met `HeadSection` als scharnier.
Alles wat op `ElectricBed` steunt (de knoppen `Button_Up`/`Button_Down`, `RaiseBedAction`, `BedsideActions`, "hij
drinkt niet liggend", `IsMoving` voor static batching) werkt zo ongewijzigd. `MattressTop(bed)` geeft de hoogte van de
matras voor de ankers.

**Liam's U-afdeling** (`UWardBuilder`). Is de kit opgezet, dan:
- elke bedplaats het kit-bed, hoofd tegen de buitenmuur (`BedWallGap`), `Anchor_Laying` op de matras (0,57 m); de
  liggende en zittende patiënten passen zich aan (`LyingPoseFit`);
- het gaspaneel op de buitenmuur boven het hoofdeinde, net onder de vensterbank (0,9 m), en een infuuspaal aan de
  stoelkant van het hoofdeinde;
- `PlaceKenney` neemt het kit-stuk voor `cabinetBed` (nachtkastje), `chairDesk` (bureaustoel), `computerScreen`
  (monitor) en `computerKeyboard` (toetsenbord), en de wachtzone in de hal krijgt de wachtbank.
Zonder kit blijven Liam's primitieve bed en de Kenney-meubels (zo bouwt een checkout zonder de download nog steeds).
De zetels in de rustruimte en de familiekamer en de stoel bij het bed blijven Kenney.

**Tests.** `ElectricBedTests`: `KitBedHasLiamsWorkingParts` en `KitBedHeadEndGoesUpAndFlatAgain` (overgeslagen zonder
kit). De kit-onderdelen hebben hun pivot op de oorsprong van het bed (zoals geëxporteerd): de test meet hun bounds.

**Let op (Quest).** Op volle detail is een bed met paneel en infuuspaal ongeveer 54.000 driehoeken; met ongeveer 28
bedden op de afdeling is dat veel voor 72 fps op de Quest 3. Nog niet op de headset getest. Indien nodig: LOD's
maken of de bedden in de kamers waar niemand komt vervangen. De monitor toont de bureaubladafbeelding uit de download
(een Windows-logo).