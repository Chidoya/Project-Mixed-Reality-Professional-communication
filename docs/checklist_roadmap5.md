# Testchecklist roadmap 5 (dag per playthrough, acties aan het bed, patiënt in 1A)

Voor de changes `varied-patient-day`, `bedside-actions` en `patient-1a-look` (`ARCHITECTURE.md` secties 24 tot 26).
Vink af wat werkt; noteer bij wat niet werkt wat je zag (en de dag uit de console, bv. `day angry+nauseous+dog`).

## 0. Voorbereiding

- [ ] Branch `feature/liam/bed-acties` (worktree `Project_openspec`) of `Liam` na de push, geopend in Unity 6000.3.9f1.
- [ ] Scene `Assets/_Project/Scenes/Prototype1.unity` open (staat al opnieuw gebouwd; anders menu
      `ProCommVR > Setup > 12. Build Prototype 1`).
- [ ] `Assets/Hospital/Data/AiTalkSettings.asset`: `Force Day` leeg (= willekeurig). Je naam geef je in het spel zelf in (sectie 0b).
- [ ] Play: de AI-server start vanzelf (eerste keer even wachten op "the patient is getting ready").

## 0b. Je naam op het klembord (change `nurse-name-entry`)

- [ ] Bij de start toont het klembord in je hand eerst "What is your name?" met een **leeg** veld.
- [ ] Letters typen met de laser en de trigger werkt; de eerste letter wordt een hoofdletter, `<-` wist, `space` zet een spatie.
- [ ] OK met een leeg veld: "Type your name first", het scherm blijft.
- [ ] Startcomputer drukken zonder naam (wel een modus gekozen): "Enter your name first, on your clipboard".
- [ ] Na OK: het klembord toont Tasks, Case en Guide zoals voordien, de computer zegt weer "Start shift".
- [ ] In het gesprek spreekt de patiënt je aan met de naam die je typte.
- [ ] Stop en Play opnieuw: het veld is weer leeg.
- [ ] Headset: de toetsen zijn goed te raken met de laser (ongeveer 2,5 cm per toets).

## 1. De dag op het klembord (lobby)

- [ ] De case op het klembord heeft onderaan **Night shift notes** met 2 of 3 regels (bv. "Refused breakfast.",
      "Pain 7/10 at 6 am.").
- [ ] De notities noemen de stemming niet letterlijk (geen "sad", "afraid", "angry") en verraden de verborgen zorg niet
      (geen hond, Anna, broer).
- [ ] Bij de doelen staat "Find out what worries him most today and look for a way to help", zonder volgorde en zonder
      het antwoord (geen "sit up? a drink?", geen "sad? afraid? frustrated?").
- [ ] De case noemt de verjaardag niet meer (sinds 2026-12-07 is de verjaardag enkel nog een van de zorgen).

## 2. De kamer (1A) vóór hij praat

Zet voor elke stemming eens `Force Day` en kijk in de kamer (of speel tot je ze alle drie gezien hebt):

- [ ] `sad+fine+birthday`: vol ontbijt op een bedtafel over zijn benen, gordijnen dicht.
- [ ] `afraid+fine+birthday`: leeslamp naast het raam brandt (zacht warm licht, niet verblindend).
- [ ] `angry+fine+birthday`: dienblad op de bezoekersstoel, kopje omver.
- [ ] Niets van de aanwijzingen hangt in de muur, zweeft of zit in het bed of de patiënt.

## 3. Het gesprek per stemming

- [ ] Verdrietig: opening "What's the point? I just want to stay in bed and go home."
- [ ] Bang: opening "Nurse... is something wrong with my leg? Nobody tells me anything.", hij reageert goed op
      geruststellen en uitleg wat er nu gebeurt.
- [ ] Boos: opening "Finally someone. I've been lying here for hours...", hij is kortaf maar vloekt en scheldt niet; zijn
      frustratie benoemen helpt duidelijk.
- [ ] Een goed gesprek eindigt nog altijd vanzelf als opgelost (na ongeveer 10 beurten), bij elke stemming.

## 4. De verborgen zorg

Met `Force Day` bv. `sad+fine+dog`, `sad+fine+wife_dementia`, `afraid+fine+losing_leg`:

- [ ] Met enkel gesloten vragen ("Are you comfortable?") noemt hij de zorg nooit; hoogstens één vage zin
      ("I keep thinking about home.").
- [ ] Na een open vraag ("What worries you most today?") en wat vertrouwen vertelt hij ze (hond Max, vrouw Anna met
      dementie, angst zijn been te verliezen zoals zijn broer).
- [ ] Hulp voor die zorg aanbieden (buur bellen voor Max, sociale dienst voor Anna, dokter laten uitleggen) helpt
      duidelijk en kan het gesprek goed afsluiten; de verjaardagskaart gaat dan ook open.
- [ ] Een videogesprek aanbieden op een hond-dag helpt een beetje, maar minder.

## 4b. De verjaardag enkel als zorg (playtest 2026-12-07)

- [ ] Op een dag zonder de verjaardag (bv. `sad+fine+dog`) begint hij niet zelf over Emma of het feest.
- [ ] Vraag je naar de kaart op het nachtkastje of naar zijn familie, dan vertelt hij dat Emma vandaag jarig is.
- [ ] `angry+fine+birthday`: hij is boos (niet enkel verdrietig) over het gemiste feest; zijn frustratie erkennen helpt.
- [ ] De toon past bij de stemming: verdrietig traag en vlak, bang gejaagd en vragend, boos kortaf.

## 4c. Minder recept, meer persoon (change `less-scripted-patient`)

- [ ] In de console staat een dag met vier delen, bv. `day angry+nauseous+dog+baker`.
- [ ] Vraag wat hij vroeger deed: hij vertelt over zijn beroep (buschauffeur, bakker, leraar, havenarbeider, tuinier) en
      praat zoals die persoon.
- [ ] Zeg drie keer "I can see you're sad": de tweede keer helpt het minder, de derde keer niet meer (spanning blijft), en
      hij mag zeggen dat het als een trucje voelt.
- [ ] Stel in je eerste zin meteen "Shall I help you sit up?" voor: geen effect, hij zegt iets als "you're not even
      listening". Later in het gesprek werkt hetzelfde aanbod wel.
- [ ] Boze dag: uitleggen waarom hij moet blijven vóór je zijn frustratie erkent, helpt niet; erna wel.
- [ ] Twee keer dezelfde `Force Day` spelen: het verloop is niet exact hetzelfde (`variation` in het sessielog).
- [ ] Een goed gesprek eindigt nog altijd goed, meestal in 11 tot 14 beurten.

## 4d. De patient view volgt de dag (change `patient-view-follows-day`)

- [ ] In kamer 1A staat geen verjaardagskaart, geen foto, geen ballon en geen feestklok (ook niet in de patient view).
- [ ] Speel met `Force Day` `sad+fine+losing_leg` en druk Y als hij bang of verdrietig is: zijn gedachte gaat over zijn
      been of zijn broer, niet over zijn kleindochter. Met `...+dog` over Max, met `...+wife_dementia` over Anna.
- [ ] Op een verjaardagsdag gaat de gedachte wel over het feest.
- [ ] Vraag naar een kaart of zijn kleindochter op een dag zonder verjaardag: hij weet van geen kaart.
- [ ] Nabespreking: geen tekstballon voor de dokter (je ziet haar), geen slotkaart "Saturday, 3 pm".
- [ ] Praat met een korte pauze midden in een zin: de zin wordt niet meer halverwege afgeknipt (1,5 s stilte).

## 4e. Het patiëntendossier (change `patient-file-page`)

- [ ] Na de pagina Case volgt **Patient**: diagnose, behandeling, wonde, verloop (CRP), plan, mobiliteit, allergieën.
- [ ] Onderaan staat de status van vanochtend; met `Force Day` `sad+high_pain+dog` staat er pijn 7/10, met `...+nauseous+...`
      misselijkheid. Het dossier verraadt nooit de zorg (geen hond, vrouw, broer of kleindochter).
- [ ] De tekst is goed leesbaar in de headset (anders minder regels).

## 5. Try again

- [ ] Na de nabespreking Try again: een nieuwe dag, met een andere zorg dan net (en meestal een andere stemming).
- [ ] Het klembord toont de nieuwe nachtnotities, de kamer de nieuwe aanwijzingen, de opening past bij de nieuwe stemming.

## 6. Water geven

- [ ] Vóór een aanbod: de beker op de kar (aan het voeteneinde, kant van de stoel) is niet vast te nemen.
- [ ] Zeg "Would you like a glass of water?". Zegt hij ja: er licht een blauwe ring op onder de beker.
- [ ] Neem de beker (grip) en breng hem naar zijn rechterhand: hij neemt hem over, houdt hem vast en zegt een korte
      bedankzin met zijn stem.
- [ ] Laat je de beker ergens anders los, dan gaat hij terug naar de kar.
- [ ] Met `Force Day` `sad+nauseous+birthday`: hij weigert water (hij is misselijk), de beker blijft vast.
- [ ] Zegt hij nee (bv. nog weinig vertrouwen): de beker blijft vast; later opnieuw aanbieden kan.

## 7. Rechtop helpen zitten

- [ ] Zeg "Shall I help you sit up a little?". Zegt hij ja: de blauwe knop "Help him sit up" verschijnt boven het
      voeteneinde.
- [ ] Trigger op de knop: hij gaat rechtop op de rand van zijn bed zitten (kant van het nachtkastje), zegt een korte
      reactie, en blijft zo zitten tijdens de volgende beurten (gaat niet terug liggen).
- [ ] Zijn gezicht, blik en mond werken nog als hij zit; de patient view (Y) werkt nog.
- [ ] Try again: hij ligt weer zoals in het begin, de knop is weg, de beker staat terug op de kar.

## 8. Patiënt X in bed

- [ ] Hij ligt recht in het bed met zijn hoofd op het kussen, niet schuin, niets van hem zit in het matras.
- [ ] Het verband zit rond zijn rechteronderbeen, er steekt geen huid door, met een kleine bloedvlek vooraan.
- [ ] In de patient view (Y) ziet het er ook goed uit.

## 9. Na het gesprek

- [ ] De nabespreking werkt zoals voordien (score, momenten, feedback). Op een bange of boze dag heet rubric-item 1
      "Erkent zijn angst" of "Erkent zijn frustratie".
- [ ] In `Tools/AiServer/sessions/<id>.json` staan `day`, `worry_discovered`, `worry_told` en de events `gave_water` /
      `helped_sit_up`.

## 10. Headset (Quest Link)

- [ ] Beker grijpen en geven met een echte controller.
- [ ] Knop "Help him sit up" met de laser en de trigger.
- [ ] Leesbaarheid van de nachtnotities op het klembord en van de knop.
- [ ] Stabiele fps in kamer 1A met de leeslamp aan.

## Bekend (niet nodig te melden)

- Open voor het testen het project `Project_openspec` (titelbalk van Unity), niet `Project_v2` of `Project_multidiciplinair`:
  die staan op andere branches zonder deze changes.
- In `RunPrototype1` falen soms twee microfoonchecks als de laptopmicrofoon geluid opvangt; `RunMemoryReplay` faalt soms
  op de onstabiele GC-meting in de editor.
- Teksten van de stemmingen, zorgen, nachtnotities en reacties zijn door Claude geschreven: na te lezen door de
  inhoudsexpert.
