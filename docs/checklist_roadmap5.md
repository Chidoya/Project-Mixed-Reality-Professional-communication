# Testchecklist roadmap 5 (dag per playthrough, acties aan het bed, patiënt in 1A)

Voor de changes `varied-patient-day`, `bedside-actions` en `patient-1a-look` (`ARCHITECTURE.md` secties 24 tot 26).
Vink af wat werkt; noteer bij wat niet werkt wat je zag (en de dag uit de console, bv. `day angry+nauseous+dog`).

## 0. Voorbereiding

- [ ] Branch `feature/liam/bed-acties` (worktree `Project_openspec`) of `Liam` na de push, geopend in Unity 6000.3.9f1.
- [ ] Scene `Assets/_Project/Scenes/Prototype1.unity` open (staat al opnieuw gebouwd; anders menu
      `ProCommVR > Setup > 12. Build Prototype 1`).
- [ ] `Assets/Hospital/Data/AiTalkSettings.asset`: `Nurse Name` = je eigen naam, `Force Day` leeg (= willekeurig).
- [ ] Play: de AI-server start vanzelf (eerste keer even wachten op "the patient is getting ready").

## 1. De dag op het klembord (lobby)

- [ ] De case op het klembord heeft onderaan **Night shift notes** met 2 of 3 regels (bv. "Refused breakfast.",
      "Pain 7/10 at 6 am.").
- [ ] De notities noemen de stemming niet letterlijk (geen "sad", "afraid", "angry") en verraden de verborgen zorg niet
      (geen hond, Anna, broer).
- [ ] Bij de doelen staat "Find out what worries him most today and look for a way to help" en
      "Say what you see in him: sad? afraid? frustrated?" (niet meer de verjaardag als oplossing).
- [ ] De verjaardag van zijn kleindochter staat nog altijd in de case.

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

- De U-afdelingsscene zelf (`liam_u_afdeling`) is niet opnieuw gebouwd: daar liggen de patiënten van 1B, 2A en 3A nog
  schuin. Prototype1 gebruikt de nieuwe ligpositie al. Opnieuw bouwen kan met `ProCommVR > Hospital > Build U-Afdeling`.
- In `RunPrototype1` falen soms twee microfoonchecks als de laptopmicrofoon geluid opvangt; `RunMemoryReplay` faalt soms
  op de onstabiele GC-meting in de editor.
- Teksten van de stemmingen, zorgen, nachtnotities en reacties zijn door Claude geschreven: na te lezen door de
  inhoudsexpert.
