# Design

## Context

Bedside items follow one pattern (`BedsideActions` + `HandOverItem`): locked until his yes (`offered_action` +
`accepts`) or his own request, then a glow, grab, bring it to his hand, `Completed`, one event to the server. The tablet
of `video-call-tablet` is such an item on the cart. His phone is a prop built by `PatientPresenceSetup` under his right
hand bone, moved by `PatientPresence` to a "Phone Spot (nightstand)" after an `on_phone` opening, hidden on other days.
`InterruptionSounds` plays the ring from an AudioSource on the nightstand.

## Goals / Non-Goals

Goals: one phone, always on the nightstand, the video call and answering a ring done by handing it over, only after his
yes (or the ring). No tablet anywhere, also not in prompts.

Non-goals: a real call (faces, voices of the family), a phone in the other rooms, the student using the phone himself,
handing the phone without a yes (Liam: "alleen na zijn ja, zoals het water").

## Decisions

1. **The phone is a `HandOverItem` built by `BedsideActionsSetup`** on the nightstand of room 1A (where the glasses
   are built too), replacing the tablet: same body and screen as today's phone prop, `XRGrabInteractable`, a hint ring,
   the screen as `OnWhenDone`. Its home (captured in `Awake`) is the nightstand.
2. **`PatientPresence` borrows the phone for `on_phone`**: `PatientPresenceSetup` no longer builds a phone; it finds
   the item and passes it with his hand bone. On an `on_phone` start the phone is parented to the hand (as now); after
   the opening it goes back home through `HandOverItem.ResetAction()` (visible, locked). On other starts nothing moves:
   it is already home. The "Phone Spot (nightstand)" object goes away.
3. **Two bindings, one item.** `video_call` (event `video_call`) and `answer_phone` (event `answered_phone`) both target
   the phone. `BedsideActions` remembers which binding unlocked an item (`_unlockedBy`) and `OnCompleted` sends that
   binding's event. `OnTurn` unlocks `answer_phone` when `turn.interruption.id == "phone_ring"`.
   After a completed call or answer the phone stays in his hand with the screen lit (as the tablet did); a new
   conversation (`ResetAll`) puts it back.
4. **The ring comes from the phone**: `InterruptionSounds`' phone AudioSource is put on the phone item.
5. **Server**: `events.answered_phone` (description, reactions, tension/trust 0). `engine.apply_event` gets one rule:
   for `answered_phone`, the last `phone_ring` interruption whose `handled` is not `True` becomes handled; its
   `handled_effect` is applied (instead of the event's own effect) and a pending interruption is cleared. If the words
   already handled it, the event changes nothing more (no double effect).
6. **Offer words** for `video_call` (data, `actions.video_call.offer_any`): keep "video call", "videocall", "video
   chat", "facetime", "skype"; drop the tablet phrases; add "a call", "phone call", "call her", "call him", "call your",
   "call them", "your phone", "my phone", "ring her", "ring your". A bare "call" is not used ("call the doctor", "call
   me Sam"). `offer_text` becomes "help you call your family on your phone"; `events.video_call.description` "the nurse
   handed him his phone for a video call with his family". The rubric's `requires_any` keeps "tablet" (harmless, it only
   widens what counts as a means).

Data: scenario JSON (`Tools/AiServer/scenarios/disappointed_patient.json`) for every text and word list; the Unity
setup only builds the object and the bindings.

## Risks / Trade-offs

- "your phone" can appear in other sentences ("is that your phone?"): it only matters if he also accepts, and then
  the glow is a harmless invitation. The label test and playthroughs show whether accepts change.
- The phone in his hand after the call covers the hand pose a little; acceptable, as the tablet did.
- `phone_ring` is planned at a random turn; a student who hands it two turns later still gets "handled" (late). That
  is kinder than ignoring an action the student clearly did.

## Migration

Rebuild Prototype1 (`ProCommVR.Editor.Prototype1SceneBuilder.BuildScene`) with Unity closed. The smoke tests that
check the tablet (`RunPatientPresence`) check the phone instead.
