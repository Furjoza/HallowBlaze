# HallowBlaze Testing

## M5.12 Ordinary Ground Stones

New normal-game segments use `ordinary.board.v1/7`: `0..2` separate single-stone pickups,
unchanged food/medical bands and no starting/entry/Continue grants. Use the normal gameplay
entry point, not the isolated Stone Prototype launcher. Saved older segments stay pinned.

Focused Unity filters (write XML/logs outside the project):

- `OrdinaryBoardGeneratorTests.GroundStoneSupplyIsVersionedDeterministicAndSeparateFromFood`:
    versions 1..7, seeds 0..23, repeated output, separate manifest/counts, unoccupied placement,
    all three stone counts, and old-version equality against the pre-stone catalog.
- `BoardGenerationPipelineTests.GroundStoneFallbacksPreserveEveryResourceBand`: days 1/4/10,
    forced failed candidates and both authored fallbacks with exactly two stones.
- `PersistenceDtoTests.GroundStone`: actual new/legacy route checkpoints, generated publication,
    retained versions 1..7 and the old one-board opening, exact carried IDs/quantities/allocation.
- `WorldDefinitionTests`: frozen topology, segment registry and unchanged landmark.
- `StoneLurePresentationTests`: real production BoardManager, small nonblocking art, one-unit
    bindings, actual movement, cancel/Leave/Store/new and named piles, stale decisions, ground
    Use now, finite pocket throw, optional tool-free exit, isolated on-disk boundary Continue,
    and desktop/portrait raster. The partial-transfer case deliberately replaces a generated
    one-unit binding with a valid larger test pile; production initial pickups remain one unit.

On 2026-12-03 the current focused gates passed: generation/fallback 10/10, publication/save
compatibility 12/12, world 26/26, and the full stone PlayMode fixture 32/32 with graphics.
Real-board pixel-difference checks and bounds use 1280x720 and 360x640. PNGs are external
temporary artifacts named `HB-M512-ordinary-<width>x<height>.png`, not project assets.

Do not describe the broader baseline as fully green: the runtime regression batch was 301/310
(persistence 167/167, travel 55/55, stone domain 44/44, ordinary generator 35/44). Its nine
old food/pinned-version failures reproduced without stone registration. The pipeline fixture
was 29/30; `FallbackPreservesResourceBandAndAuthoredSource` likewise reproduced its existing
`ContentDefinitionMismatch` without stones. These unrelated expectations/rules were not changed
to make M5.12 green. No full authoring-window suite or new benchmark is required for this task.

## M5.11 Playable Stone Passage And Owner Protocol

**Status: Done, 2026-12-02. Owner verdict: Accept for the controlled prototype.** The owner
confirmed deliberate diversion and passage, legal-cell throwing, and storage into new and
existing piles. The completed isolated session records the real exit and finite costs; the
owner explained the inaudible isolated-cell variant. The initial incorrect prediction and
blocked attempt remain recorded below. This is informed single-owner evidence after feedback
and fixes, not a blind study or authorization for production supply.

### Reproducible Setup

Use the Editor menu **HallowBlaze > Stone Prototype > Start**. Saved scenes, an empty
Untitled scene, a camera-bearing Untitled scene and unsaved edits do not require a save.
The launcher refuses another play/recovery owner and requires Unity's Reload Scene option;
it never silently changes that option. It prepares the existing external
`BoardAuthoringTestContext` without opening, closing, replacing or saving any Edit Mode scene.
Unity preserves the original Editor scene setup and uses the existing Main scene as a controlled
Play Mode entry point. Before Awake, the bootstrap disables that copy's roots, including the
normal gameplay bootstrap; only after EnteredPlayMode does it create and activate the disposable
fixture scene. Original additive scenes are not started alongside it. Stop restores the original
scene contents, active scene, dirty flags and previous Play
Mode start scene. Recovery checks that state instead of reopening files or replacing Untitled
with an empty scene. A mismatch retains recovery metadata and reports an error, without
saving or closing scenes. No scene, prefab, project-setting or player-profile write is needed.
It uses the actual `LegacyBoardRuntimeComposer`, `BoardEventPresenter`, `PcCommandSource`,
inventory/hotbar/aim owners and ordinary Listener AI, not a fixture resolver or planner.
The authoring catalog is unchanged; the fixture supplies the existing Listener archetype.

Coordinates are `x.y`, horizontal then vertical. Seed 511, health 100, satiety 100, no tools:

| State | Exact initial value |
| --- | --- |
| Player | 1.2 |
| Listener | 3.2, locked Wait |
| Mandatory passage/exit | Corridor 1.2 through 6.2; exit 6.2 |
| Audible lure alcove | 3.3 |
| Legal isolated landing | 1.4; surrounded by walls, no audible route to the Listener |
| Left/right pockets | One stone each, `puzzle.left` / `puzzle.right` |
| Bag | One stone, `puzzle.bag`, anchor 0.0 |
| Ground | Three at 2.2, two at 5.2; normal explicit pickup decisions |

An automated witness throws the left stone to 3.3 with Wait, then makes five East moves,
choosing Leave at the two ground prompts. The Listener first executes its locked Wait,
then the announced step into 3.3 opens the passage. Later movement may replace the lure
using normal hearing, without retroactively changing the executed announcement. Actual
result: six paid turns, health 100, satiety 94, two carried stones, one StoneThrown and the
real exit event. This is a reproducible technical solution, not an observed owner attempt.

The same layout supports an inaudible throw to 1.4 and an audible throw followed by a newer
East footstep at 2.2. The latter replaces investigation memory only for the next plan.
Invalid landing and zero-stock commands reject for free; a selected ground Store transfers
three units to the explicitly selected pocket in one entry turn. No automatic refill occurs.

### Actual Automated Evidence

Unity 6000.3.21f1 CLI/Pipeline, external temporary reports, zero failed/skipped/inconclusive:

| Report | Actual result | Scope |
| --- | --- | --- |
| `m511-scene-edit-bootstrap.xml` | 43/43 passed | Stone mechanics, seven scene-reload guards, cancel/admission failure, four real Untitled round trips and named plus dirty-additive preservation |
| `m511-four-turns-domain-live.json` | 44/44 passed in the live aggregate | Current four-turn stone mechanics plus the existing scene checks; Pipeline retains only 17 detailed cases across domain reloads |
| `m511-collectible-piles-play-live.json` | 23/23 passed, all detailed results present | Current shared aiming, full passage, two-color raster, counted collectible piles, partial ground use and complete collection |

The new `ListenerFollowsFourTurnStoneUntilExpirationWithoutNewNoise` case also passed by
itself, 1/1, before the full EditMode run. It preserves the initial locked Wait, executes three
investigation steps toward the same noise with no fresh emissions, then loses the expired
signal. The three pocket-quantity cases now check 4 -> 3 -> 2 -> 1 -> expiry and verify that a
rejected stale command does not age the signal. The complete historical scene XML remains
available; the current live aggregate is not represented as a new complete XML report.

Earlier unchanged-production evidence remains `m511-domain-self-reviewed-final.xml`, 41/41:
the then-current StoneLure 35, ordinary production fallback/budget cases 5 and real tool-free
radio-tower fallback 1. The 2026-12-01 cursor repair changed only presentation. The 2026-12-02
owner amendment changes stone noise lifetime, leaving AI, persistence and content distribution
unchanged.

Final logs have no compiler, unhandled, reference or GUI errors. Raster checks use actual
player/enemy/floor/wall/stone-placeholder/exit art at 1280x720 and 360x640, nonblank markers
and actor viewport bounds. Captures are external (`HB-M511-puzzle-*.png`). No authoring-window,
full-suite, benchmark, production-distribution or human-readability gate is claimed.

The owner sandbox test caught an initial legacy seed request on an active leg. That path now
uses the existing addressed `BoardRequest.CreateFromRun`; the identical 22-case filter passed
after correction. The temporary sandbox log records real event snapshots and sampled walking
commands; it is not a portable replay or a fabricated observation sheet. The initial resource
grant exists only in this explicit disposable fixture and never on Continue or normal new runs.

### Editor Scene Ownership

The 2026-12-01 owner setup exposed two technical defects before gameplay began: copying an
animated prefab's empty base sprite hid the Listener, and requiring a saved/empty scene kept
blocking the launcher. The fixture now takes an existing authored animation frame and raster
checks require non-null actor sprites and nonzero bounds. No new art or prefab edit is needed.

The scene fix preserves Unity's native Edit/Play/Edit boundary. A scene's empty path does not
mean it is dirty, and an empty scene may still be dirty. Neither condition licenses discarding
contents or an automatic save. Do not call NewScene in Edit Mode to prepare a temporary play
session. BeforeSceneLoad can find loaded-but-inactive objects with FindObjectsInactive.Include;
SceneManager root enumeration and a scene.IsValid filter are not reliable isolation guards at
that stage. Create the playable fixture only after entry, when assigning its active scene works.
Use one controlled start scene: allowing original additive scenes to load independently let
their gameplay bootstrap claim the sandbox before the fixture. The existing Main asset is
borrowed read-only and its runtime roots are disabled before Awake; no permanent empty scene
or project-setting change solves that ownership problem.

Direct native smoke verified dirty Untitled plus its original Main Camera -> one Puzzle camera
in the fixture scene -> Stop -> the original active camera, empty path and dirty flag, with no
save and no remaining launch lock. The four clean/dirty x empty/default-camera real UTF cycles
passed 4/4 (`m511-scene-cycles-final.json`), including camera values and prior start scene.
The final full XML passed 43/43, including the additional named Main plus dirty unnamed additive
case, which checks that normal GameManager components stay inactive. Cancel and injected failed
Play admission retain the same objects, dirty state, prior start scene and no launch lock.
These are technical observations, not the owner's comprehension result. The temporary
EmptyScene created during setup was removed with its meta through AssetDatabase, with owner
approval, because it was only a workaround and is not required by the verified launcher.

UTF has its own save-scene preflight before test execution. Run the runner from a clean saved
scene and construct dirty/Untitled cases inside the regression; never ask an owner to save
their working scene solely for that test infrastructure. Avoid live eval/console requests
during a domain transition: a Pipeline main-thread timeout is an actual unexpected test log,
not an error to suppress with LogAssert or convert to a passed assertion. Pipeline also returned
an aggregate 42/43 while retaining only 17 detailed cases after domain reloads; the complete
batch XML identified the additive bootstrap conflict, which was corrected and rerun to 43/43.

### Owner Aiming Feedback

On 2026-12-01 the owner reported an actual enemy response to a thrown stone, but the cursor
disappeared over forbidden cells. The owner clarified that the white sideways U marks appeared
while aiming, not after impact. Render drew the cursor only when a legal landing preview
existed; the range outlines also had four vertices with loop disabled, leaving one side open.

The shared presenter now draws a larger white cursor on legal cells and an opaque gray cursor
on illegal cells, including occupied ground piles. Movement stops at board bounds instead of
losing the cursor off-board. Both Throw and Ready are disabled for illegal cells. Range and
hearing outlines are closed; accepted impact rendering is unchanged.

The existing desktop/portrait raster test now checks the actual cursor pixels at 1280x720 and
320x480 for legal, actor-occupied, stone-occupied and out-of-range cells. It also checks closed
outlines, retained selection at both board edges, disabled confirmation and unchanged saved
state/resolution count. External captures are `HB-M511-cursor-*.png`. The first expanded run
failed because the test retained its illegal selection between sizes; resetting the selection
at each size fixed that test isolation defect without weakening assertions. The focused case
and final full 22-case PlayMode filter passed after the board-boundary correction.

### Owner Color And Lifetime Tuning

On 2026-12-02 the owner requested distinct range/hearing colors and a longer signal. Legal
landing outlines are orange; hearing uses the menu-button blue accent, RGB 50/164/164
(`#32A4A4`). The white legal cursor and gray forbidden cursor remain distinct. Both raster
tests require visible orange, blue and white pixels at desktop and portrait sizes. The header
reads range, strength and lifetime from `StoneThrowQuery`, and the raster regression requires
`Noise 4/4t` rather than the old hardcoded `4/2t`.

Stone impact lifetime is now four accepted commands, excluding creation. The existing aging
order, rejected-command behavior, locked-intent execution and later-noise replacement remain
unchanged. This does not change enemy cadence: the noise-driven Listener and the pursuit/rest
Shambler retain their existing rules. The isolated Listener regression demonstrates three
consecutive investigation steps under an otherwise silent four-turn lure, not a new AI rule.

The live Editor initially failed to discover the new test before importing scripts. Zero
executed cases were not accepted as validation. After AssetDatabase.Refresh, a compiled-assembly
probe confirmed lifetime 4 and the new test method; the 1-case, 44-case aggregate and final
22-case presentation results above were obtained against that current assembly.

### Predeclared Moderation

One owner session is accepted as explicitly limited evidence. The owner has already received
the rule explanation and technical witness sequence; this is not a blind comprehension study.
Do not infer a population success rate or close historical M4.9/M6.6/M8.8 human gates.

1. Before confirming the first chosen landing, record the predicted current locked action,
    the next Listener plan and why the chosen cell is audible or inaudible. Do not reveal the
    actual result before this prediction is recorded.
2. Record actual attempts, chosen cells, spent stones/turns and whether the owner deliberately
    crossed the guarded passage. Keep failed attempts, hints and restarts separate from success.
3. Use a fresh explicit session for the inaudible/overwritten examples as needed. Record the
    owner's explanation of no reaction or the newer audible footstep, not an automated verdict.
4. Record the dated owner Accept, Revise or Defer, remaining defects and a concrete next action.
    Accept approves only this prototype; production supply/integration needs a separate scope.

### Owner Sessions And Verdict, 2026-12-02

Earlier setup was blocked by the technical defects above. The owner later reported that the
enemy followed a stone, requested the recorded aiming/lifetime corrections and confirmed that
the corrected appearance was satisfactory. The owner explicitly chose to complete the remaining
playtest rather than close M5.11 with missing observations. That appearance approval is not a
final prototype verdict.

A fresh seed-511 session started with player 1.2, Listener 3.2, locked Wait, health/satiety
100/100, three carried stones and zero paid turns. Before confirmation, the owner chose the
legal audible landing 4.2 and predicted an immediate one-cell eastward move to the stone,
because the enemy would hear it. This prediction did not distinguish the already locked Wait
from the next plan; do not retrospectively score it as correct.

After the throw, the owner reported that the enemy had not moved because its previous intent
was Wait, and that the magnifier announced the next investigation toward the landing. The
owner predicted that a subsequent Wait would execute that movement. Live state and the isolated
session event log confirm player 1.2, Listener 3.2, next Investigate step 4.2, health 100,
satiety 99, two carried stones, one accepted turn and exactly one strength-4/lifetime-4 impact.
This is a post-outcome correction based on the visible intent, not a successful initial prediction.

When asked to attempt the passage, the owner reported no sensible strategy other than going
around the rocks and tried to push a gray rock to support a throw toward 3.3. The owner explicitly
clarified that the attempted push targeted the gray rock, not a wall. The fixture uses the
`Tiles/Boulder` sprite for the collectible stone piles at 2.2 and 5.2, although both are Item-layer
pickups, not pushable obstacles. Reusing the boulder appearance therefore communicates the wrong
interaction and is an open presentation defect, not evidence that the owner misunderstood a
clearly presented puzzle. No passage success was observed. Explaining that these objects are
collectible counts as a hint for any continuation; a visually corrected restart is a separate
attempt and must not erase this blocked attempt.

The owner authorized stopping this attempt and correcting the pile appearance before another
attempt. The external archive `m511-owner-attempt-01-blocked.jsonl` preserves one actual throw,
no exit event, player 1.2, Listener 4.2, health 100, satiety 86 and two carried stones. Do not
infer an accepted-turn total from the presenter's resolution-attempt counter.

The fixture now disables each full-cell boulder renderer and composes a small cluster of
existing sprite pebbles with a numeric quantity. The number and visible pebble count follow
the authoritative ground remainder; the entire view hides when collection removes the item.
No push rule, item rule, collision, board topology or project asset changed. The new focused
PlayMode case passed 1/1; the complete presentation filter passed 23/23 with full detailed
results and refreshed desktop/portrait rasters. The subsequent owner report confirms that the
corrected flow works; automated geometry and pixel evidence are separate from that report.

In the subsequent retest, the owner withdrew the movement concern and explicitly reported
that the controls worked correctly. The owner confirmed legal-cell throwing, deliberately
drawing the enemy into the upper cell to pass beneath it, and storing stones both in a new
slot and in an existing pile. The owner judged the current behavior satisfactory. This is
post-exposure evidence after the earlier clarification and presentation repair, not a blind
success and not a correction of the initial prediction score. Exact final quantities, costs,
attempt count and an exit event must come from the session record, not from this statement.

The completed session is preserved externally as `m511-owner-completed-session.jsonl`. It
starts from the declared three-stone state. One pocket throw lands at 3.3; the initial locked
Wait executes before the next investigation. On entry to 2.2, Store transfers three stones
into a new main-grid pile at 1.0. On entry to 5.2, Store merges two stones into that same
identity, reaching quantity five. The real ExitReached event ends at player 6.2, Listener 3.3,
health 100, satiety 94 and seven carried stones: 3 initial - 1 thrown + 3 collected + 2 collected.
There are six paid actions in that completed sequence. The earlier movement concern was
withdrawn by the owner after the pickup-decision flow was clarified; no input fix was required.
The intermediate non-completing session is not merged into this successful sequence or erased
from the record. No overall attempt count or population success rate is inferred.

For the isolated 1.4 variant, the owner explained that sound does not pass through the walls.
In this layout that is the relevant causal explanation: the surrounding walls leave no acoustic
route to the Listener. The overwritten-noise variant remains covered by automation; no separate
human observation of that variant is claimed. The initial prediction remains incorrect, followed
by a correct post-outcome reading of the locked Wait and next investigation.

The owner's explicit judgment that the behavior works correctly and is satisfactory is recorded
as **Accept, 2026-12-02**, limited to the controlled prototype and the evidence above. Deliberate
passage, the corrected interaction and the inaudible explanation are now owner-confirmed. The
participant already knew the rule explanation and had received pickup clarification; this is
not blind comprehension evidence. No remaining prototype defect was reported at acceptance.
Native scene preservation and the aiming correction are covered separately above.
Independent review remains unavailable after the concrete service
failure recorded under M5.10; the prior Lead self-review is not an independent PASS. The owner's
collectible-versus-pushable presentation finding has an implemented and self-reviewed correction,
and the subsequent owner report confirms the corrected interaction. The earlier
saved/empty-scene guard was superseded by native
scene-copy ownership, not bypassed by granting permission to discard unsaved contents.
Human acceptance closes M5.11 only. Optional production supply/integration requires a separately
approved scope and supply policy; normal runs, generators and mandatory exits remain unchanged.

## M5.10 Shared Stone Aiming And Pile Presentation

Validated on 2026-11-30 with explicit Lead self-review after the review service failed. This increment adds no
normal-run supply, scene/prefab change, gameplay rule or persisted aim state.

- One board-owned `StoneAimPresenter` serves the existing pocket, paid bag and ground
    Use now flows. Legal cells and the selected hearing footprint come from `StoneThrowQuery`;
    ground aiming projects the existing entry command rather than using the old player cell.
- Selection, preview, Ready and cancellation are free. Ready freezes the targeted pocket
    snapshot for one ordinary primary; standalone Throw uses Wait. Bag confirmation stages
    one action and Finish remains the only paid exit. Ground confirmation uses one entry turn.
- The action bar shows pile quantity, selected cell, range, noise strength/lifetime, one
    consumed stone and central satiety cost. Range outlines, selected-cell squares and the
    retained intent glyph remain distinct without audio. Accepted impact rings follow the
    recorded `StoneThrownEvent.Noise`; cosmetic recovery never emits another signal.
- Inventory and hotbar show stone quantities. Split/merge edits only the draft; partial Store
    previews the explicitly selected destination's received units and ground remainder.
    A fresh bag selection clears unfinished transfer mode. Stone previews invent no healing
    or satiety restoration and never allocate authoritative split identities.
- Aiming owns only the existing Interaction flag and retains its bag/pickup parent owner.
    Closing-frame ownership prevents confirmation from also becoming an ordinary Wait;
    external modal flags survive cancellation, disabling and disposal.

Final Unity 6000.3.21f1 graphics-enabled CLI PlayMode batch (`-silent-crashes`), external
temporary report `m510-self-reviewed-final.xml`: **83/83 passed**, 0 failed/skipped/inconclusive.

| Covered identities | Actual passed cases |
| --- | --- |
| `StoneLurePresentationTests` | 17 |
| `InventoryUiPresentationTests` | 35 |
| `InventorySessionPresentationTests` | 7 |
| `QuickPocketPresentationTests` | 11 |
| `GroundPickupPresentationTests` | 10 |
| Production pause Controls, Day/backpack Escape and pickup Escape lifecycle cases | 3 |

The new cases compare preview/event footprints, exact stock/cost and one resolution; exercise
both animation modes, two ordered bag throws, explicit split and partial Store, ground Use
now, ready-plus-move, stale stock, rapid confirmation, external modal/disable/dispose and
canceled animated replay. The real Listener/intent presenter smoke retains the visible locked
Wait while aiming, executes that scheduled action on impact, then displays and executes the
next investigation. Free reopening/cancel does not replan it.

Raster checks render existing assets at 1280x720 and 320x480, require nonblank range/footprint
pixels and keep action buttons inside the canvas. Captures are external (`HB-M510-aim-*.png`).
Final compiler, unhandled, reference and GUI diagnostic scans are clean. The automated Editor
smoke is not a human comprehension result: interactive manual smoke and the owner's moderated
playtest are **Not run**. M5.11 must provide its own playable three-stone puzzle and actual verdict.
No authoring-window, full-suite, production-rollout or benchmark gate is claimed.

The configured independent reviewer invocation failed with `TypeError: terminated`
(client request `5475daf1-fa3c-404f-810e-008b51ce48b8`); no independent review result exists and
no provider/model substitution or repeated invocation was used. Lead self-review corrected
native uGUI Submit retargeting a keyboard-moved cursor, the selected identity after a full
merge, and pile controls during discard confirmation. The final gate includes both Submit
event orders and conservation/confirmation regressions; no material finding remains open.

## M5.9 Stone Piles And Atomic Throw Mechanics

Technical candidate on 2026-11-30; shared aiming/pile controls and the playable owner puzzle
belong to M5.10/M5.11, not this domain/persistence increment. The accepted rules are in
[GameDesignContract.md](GameDesignContract.md#121-stone-lure-prototype---owner-decisions).

- `ItemInstanceState.Quantity` is immutable and positive. Only `consumable.stone` admits
    1..5 units in one 1x1 placement or one pocket; ordinary items remain quantity 1.
- Pocket proposals capture quantity, inventory revision, source cell and landing. One unit
    resolves before the validated ordinary primary; a later audible step can replace the lure.
- Bag proposals retain the existing two-action budget and one cost. Two targeted uses may
    consume two units of the same pile. Explicit merge/split operations are sequenced between
    actions, conserve quantities, and create fresh split IDs only on accepted commit.
- Ground proposals capture quantity and pickup revision. Use now selects its target from
    the post-entry position, emits entry noise before impact and leaves unspent units on the
    same ground identity. Store fills only its explicit pile up to five and leaves any excess;
    no global automatic merge or fallback anchor is used. Discard destroys the whole pile.
- `StoneThrowQuery` and `BoardState.PreviewNoise` share the real emission footprint. Aiming
    changes no emission ID, hearing, quantity, revision, RNG or enemy intent. Rejection is free.
- Run schema 9 requires `inventory.splitSequence` and each item's `quantity`; v1-v7 still
    restore empty inventory, and v8 restores existing identities with quantity 1/sequence 0.
    Historical DTOs/mappers and profile schema 2 are unchanged. Strict token/range/content
    validation rejects malformed piles; the existing isolated backup recovery rules remain.
- Normal new runs receive no stones. Ordinary travel retains quantities and Continue uses
    the existing committed checkpoint without a refill or exact-turn resume. Trusted content
    registration alone adds no drop, generation change, scene or starting-supply grant.

Focused Unity 6000.3.21f1 CLI batch, `-nographics -silent-crashes`, external temporary reports:

| Gate | Actual result | Covered identities |
| --- | --- | --- |
| `m59-runtime-final.xml` | 448/448 passed, 0 failed/skipped/inconclusive | StoneLure, InventoryState/Turn, QuickPocket, GroundPickup, PersistenceDto/Storage, BoardNoise/NoiseTurn, ListenerNoiseMemory/Turn |
| `m59-play-final.xml` | 22/22 passed, 0 failed/skipped/inconclusive | InventorySession, QuickPocket, real menu Continue with a stored consumable, death restart, both victory actions |

An initial new Listener test expected an investigation after arriving beside an occupied
source, where the accepted rule correctly plans Wait. Its geometry was corrected to test
replacement before arrival; the identical filter then passed 139/139. Initial PlayMode was
21/22 because one unchanged assertion expected writer 8; the owner authorized that single
expectation update to 9, retaining draft-exclusion and exact ownership assertions. Final logs
have no compiler, unhandled, reference or GUI errors. No authoring-window, full-suite,
production-distribution, graphics-readability, human-playtest or portable-replay gate is claimed.

Independent review identified an allocation-consistency gap in the initial 444/444 candidate:
a v9 split ID could exceed its recorded high-water mark. The reader now rejects that document;
three boundary cases and Continue -> discard -> next split verify that a consumed identity is
not reused. Focused correction passed 209/209 before the final 448/448 and 22/22 reruns above.

## M10.7a PC Inventory UI And Available Route Context

Technical candidate validated on 2026-11-29. The owner approved this child scope only:
usable backpack, hotbar, pickup and already available route context. Full M10.7 acceptance,
M8.4 historical resource observations, M8.5 fixed-source knowledge and moderated human
comprehension feedback remain pending. No supply, domain rule, save schema, scene,
prefab, package or project-setting change is part of this delivery.

### Pickup Default-Focus Follow-Up (2026-11-29)

The owner reported that the PC flow works and identified inconsistent remembered pickup
focus across board boundaries. The final explicit decision is to focus `Use now` on every
new pickup opening, not remember the last action for a board or run. This supersedes the
briefly proposed run-wide focus preference; no such preference or save field was added.

`InventoryScreenPresenter.Refresh` resets pickup focus only when the modal becomes visible.
Later refreshes preserve deliberate keyboard/mouse navigation inside that open modal.
The refresh guard prevents nested `OnEnable`/`OnSelect` callbacks from consuming opening
initialization before EventSystem completes selection. Blocked panels do not enable their
focus owner; initialization waits until the modal regains exclusive input ownership.
Unavailable Use falls back to the neutral first grid cell, never another consuming command.
Store still requires a new explicit anchor. Opening/focusing never resolves a turn; Space
confirms through the existing handler and retains the existing closing-frame input block.
Bag focus, action costs, item names, shared menu navigation and domain APIs are unchanged.

Baseline: clean `ee7fdda4318150b187c88a6bb4ccd87d3b8df170` on `M10/7/UiAcceptance`.
Closed scope: existing inventory screen, its PlayMode fixture and the two owning documents.
Unity 6000.3.21f1 CLI batch PlayMode, no authoring-window tests or interactive Editor:

- `default-focus.xml`: **3/3 PASS** after Store, Leave or grid focus, cancel/reopen and a
    recreated board screen; opening changes no run state, retains no Store anchor and Space
    applies Use exactly once.
- `leave-reentry-focus.xml`: **1/1 PASS** for actual Leave, movement away and reentry on the
    same ground identity, followed by default Use confirmed with Space.
- `pickup-focus-review-final.xml`: **46/46 PASS**, zero failed/skipped/inconclusive: full
    InventoryUi 34, GroundPickup 10 and two production Day/Escape/pause lifecycle cases.
    Actual D3D11 raster checks and previous same-frame/hotbar/Store-target regressions remain
    included. Final log has no compiler, unhandled, reference, GUI or reentrant-selection errors.
- Initial follow-up review found an animated Store reentrancy path despite the earlier
    `pickup-focus-reviewed.xml` **43/43 PASS**. The corrected `animated-store-focus.xml`
    passed **1/1** using actual animated Store through Space, disabled focus during replay,
    a second ground item and default Use confirmed once; the replay-only initial probe is
    not used as acceptance evidence for reopening focus.
- `focus-boundaries-fixed.xml`: **3/3 PASS** for animated Store, unavailable Use and a
    blocked external modal. Its initial **2/3** run exposed focus being cleared on blocked
    panel activation; disabling the focus owner before activation fixed the same cases.

Evidence: `%TEMP%/HB-PickupFocus-609488eb181b4af8981c7d948acc9e94`.
Independent read-only re-review returned **PASS** on 2026-11-29, explicitly closing the
animated Store finding and validating the focus guard/ownership boundaries. All four
candidate hashes were unchanged during review; only these acceptance records changed
afterward. Owner usability feedback does not accept parent M10.7's missing M8.4/M8.5 route
knowledge or the M10.8 release gate.

### Input And Ownership

| Input | Result | Ownership/cost |
| --- | --- | --- |
| B or bottom B button while walking | Open the detached 3x3 bag/two-pocket draft | Idle live board only; forget pending quick selection; opening/repacking is free |
| Mouse cell/pocket selection; keyboard Tab/Shift+Tab, menu navigation and Enter/Space | Select one item, then choose its fixed-orientation destination | Same guarded draft methods; no rotation, stacking or automatic repacking |
| Use | Stage one exact owned item effect | Removed from draft only; ordered two-action budget includes Use and Discard |
| Discard, then Destroy/Keep | Confirm permanent destruction, or abandon the confirmation | Opening/canceling confirmation is free; pending confirmation disables Finish |
| Finish | Submit the complete immutable proposal | Exactly one turn and pre-effect cost tier, including no-op; only accepted result changes run ownership |
| Escape in backpack | Cancel pending discard, otherwise retain the bag and show Finish cost | No free bag cancellation and no simultaneous production pause |
| 1/2 or left/right hotbar button | Select, replace or clear one exact quick-pocket snapshot | Free selection; never automatically retarget; no quick modifier for bag Finish |
| Pickup opens, then Use/Store/Leave/Cancel | Use now is initially focused on every opening; confirm the captured primary and exact incoming item | No remembered action or Store anchor; Store needs explicit legal placement; quick+Store may fill the freed pocket; Cancel is free |

The old IMGUI debug selectors are removed. `BoardEventPresenter` owns one transient uGUI
inventory screen; its draft owner and existing pickup/quick presenters remain the command
authorities. Submit, external modal, setup, Day, route, terminal and disposal gates do not
grant an alternate mutation path. Stale Finish rebases the still-open draft and clears its
obsolete selection/actions. Disposal abandons presentation state without inventory commit.
Hotbar buttons accept pointer clicks but disable menu navigation and ignore native uGUI
Submit. Walking Space belongs only to Wait; B/1/2 remain explicit keyboard entry points.
Closing modal input is held through LateUpdate, not replayed into walking in the same frame.

### Displayed-Value Sources

| Visible value/state | Owning source |
| --- | --- |
| 3x3 cells, fixed footprint, pockets, names/art | Immutable `InventoryPlacement` plus trusted `InventoryContent.Items`; existing prefab sprites read by production adapter |
| Bag preview and invalid-placement reason | `InventoryDraft.Inventory`, exact survivor repack through trusted inventory validation; detached hover proposal |
| Pickup capacity/ghost and Store availability | `GroundPickupPresenter.AvailableInventory`, frozen quick projection, `GroundPickupOption` and explicit selected anchor |
| Persistent Store target and button caption | Exact `GroundPickupPresenter.Placement`; independent from hover ghost or a rejected subsequent anchor |
| Incoming item's applied gain/waste after quick use | `GroundPickupPresenter.ResourcesBeforeChoice` projects the frozen quick effect first; ground effect then caps against those resources |
| 0/2..2/2 action counter and discarded/used item disappearance | Ordered `InventoryDraft.Actions`; `InventorySessionPresenter.TryStage` |
| Current/projected health, satiety, applied gain and cap waste | Run resources/rules, trusted consumable effects and ordered `ResourceGain` projection; aggregate waste uses `long` |
| Finish/next-action cost and starvation warning | `ActionCostPolicy` sampled from current run before restoration; preview subtracts it after all staged effects |
| Accepted resources/ownership | Existing resource, `InventoryItemAction`, `InventoryCommitted`, `QuickItemUsed` and ground-pickup events replayed through the board presenter |
| One selected quick pocket | Transient exact pocket/instance/definition snapshot in `QuickPocketPresenter`; never persisted or substituted |
| Left / Tool 1 / Tool 2 / Right | Run pocket placements and generic `ToolSlots`; catalog names and finite remaining uses, no reusable axe charge counter |
| Route length/clue | Inspectable atlas snapshot plus matching known world edge board count; undiscovered edges remain filtered |
| Route need/capacity/pockets/tools | Current run resource rules/cost, occupied main-grid footprint area and exact pocket/tool state; visible beside route choices |
| Resource observations / fixed sources | Explicit `Unrecorded` / `Unknown`, not fabricated ranges, guarantees or discovery; no M8.4/M8.5 writes |

### Accessibility And Evidence

- Native keyboard focus and actual uGUI submit events exercise the same buttons as mouse
    input. Focus returns through the existing `KeyboardMenuFocus` owner. Scroll input reaches
    the viewport rather than being swallowed by a hover `EventTrigger`.
- Selection uses a textual `>` marker, invalid/fitting placement uses `Blocked`/`Fits`,
  warnings and disabled states include text; meaning is not carried by color alone.
  Starvation has a separate fixed line, so invalid-edit feedback cannot hide it. Store has
  a persistent textual target and matching button caption independent from hover feedback.
- Grid/pocket geometry is stable. Finish, action buttons, discard confirmation and warning
    stay outside the scrolling item viewport. No animation is required to understand a draft.
- Raster tests render actual production berry sprites and generated text through a real
    camera/RenderTexture. They check viewport containment, visible glyphs, label word widths
    and nonblank pixels rather than accepting an empty canvas.
- Inventory screenshots: `%TEMP%/HB-M107a-{empty,full,invalid,two-actions,pickup}-1280x720.png`,
    `HB-M107a-full-640x480.png`, `HB-M107a-full-320x640.png`. Quick selection:
    `HB-M107a-quick-hotbar-1280x720.png`. Hotbar desktop/portrait:
    `%TEMP%/HB-M52-HUD-{1280x720,320x640}.png`. Route raster series:
    `%TEMP%/HB-M725-routes-{2,3}-{width}x{height}.png` at the existing atlas test sizes.
    Narrow feedback states: `%TEMP%/HB-M107a-{pickup-target,starvation-error}-320x640.png`.
- Automated geometry, screenshots and event assertions are technical evidence, not a human
    readability/comprehension verdict. Final art polish, controller/mobile design and full
    route-history/source states are not claimed.

### Validation

Unity 6000.3.21f1 via Unity CLI batchmode, `-force-d3d11 -silent-crashes`, no interactive
Editor or authoring-window tests. Fresh XML/logs are outside the repository in
`%TEMP%/HB-M107a-21f2f0a4ed0440d69b60ca6931a6f50e`.

- `ui-play-final-r4.xml`: **87/87 passed**, zero failed/skipped/inconclusive. Includes
    InventoryUi 27, AtlasScreen 5, ToolHud 5, InventorySession 7, QuickPocket 11,
    GroundPickup 9, OrderedPresentation 9, Shovel 3, ToolPickup 4, six actual production
    lifecycle/layout/Continue/menu/pause cases and the contextual input-hint contract.
- `context-graphics-final.xml`: **25/25 passed** and `ui-play-scoped-final.xml`:
    **75/75 passed** before review. The final 80-case run supersedes those results for the
    first review changes; the final 85-case run also includes the second-round corrections.
- The new UI tests cover detached repacking, ordered capped previews/overflow, invalid
    footprints, third action rejection, stale Finish, no-op cost, discard confirmation,
    keyboard/mouse submission, full-bag quick+Store, native focus, real Day/HUD ownership,
    real production Escape/pause and raster states at desktop/short/portrait sizes.
- Initial independent review returned four required corrections: same-frame Space leaking
    from Finish to Wait, ground-item cap preview omitting the frozen quick effect, short-window
    atlas inspector clipping, and partially overlapping 1x2 movement toggling selection instead.
    GUI completion now retains its input block until LateUpdate; direct programmatic pickup
    API semantics stay unchanged. Preview matches quick-then-ground resolver events. Compact
    atlas reserves at least 64 px for full detail rows at 640x480 and 320x480. Clicking a
    selected item's non-anchor cell attempts the legal new anchor, not deselection.
- Focused correction reports: `review-input-frame.xml` **3/3**, `review-pickup-cap.xml`
    **1/1**, `review-overlap-placement.xml` **1/1**, `review-atlas-layout.xml` **1/1**, all PASS.
    The intermediate integrated `ui-play-review-fixed.xml` was **77/80**, exposing three
    programmatic pickup callers affected by placing the frame hold too low. Moving the hold
    to the uGUI handler restored all existing cases; the identical final 80-case gate passed.
- Re-review closed all four original findings, then required three adjacent corrections:
    edit errors hiding starvation, ghost versus committed Store-target ambiguity, and the
    hotbar warning ignoring selected quick restoration. The independent warning and Store
    target now remain visible; hotbar uses the same exact quick-effect projection before
    cost. New regressions cover error+warning with legal Finish, valid target followed by
    invalid click/hover then actual Store, and food/medicine/no selection at satiety 1.
    `review-warning-independent.xml`, `review-store-target.xml` and
    `review-hotbar-warning.xml` each passed **1/1**. `review-feedback-raster.xml` passed
    **9/9**, including both new narrow feedback states. The final integrated 85-case gate
    covers these same final sources. No domain behavior or programmatic pickup API changed.
- Third review closed the preceding seven findings and found a walking hotbar native-Submit
    collision: a previously clicked pocket/B could receive Space in addition to gameplay.
    Pointer-only hotbar buttons now ignore menu Submit and cannot take navigation focus.
    `review-hotbar-submit-fixed.xml` passed **2/2**, covering pointer/select/Submit before and
    after gameplay sampling, food at satiety 1, and clicked B followed by Finish and Space on
    the next frame. Each Space resolves exactly one intended turn without retoggling food or
    reopening the bag. The first probe failed because its fixture lacked an EventSystem before
    any modal opened; the fixture now creates and disposes that test-only owner. Final **87/87**
    covers the actual final source, superseding `ui-play-reviewed-candidate.xml` **85/85**.
- Earlier probes exposed fixture day/Transform mismatches, an unavailable LINQ call,
    portrait legend/header geometry and a one-pixel narrow hotbar label shortage. Corrected
    locally and rerun; no pixel threshold, domain rule or rejection assertion was weakened.
- A broader `ui-play-final.xml` run was **93/97 passed**, not PASS: four unchanged
    `PlayModeInfrastructureTests` cases (`SupportedFoodRewardsBeforeCostAndSynchronizesHud`,
    both `FullSatietyWasteAndTieredCostReachHud` variants and
    `AnimationModesHaveSameSodaPickupHudWithInstantStepsSilent`) still expect automatic eating
    on movement without confirming the M10.5 pickup decision. The fixture is identical to
    baseline HEAD; no baseline A/B execution was performed. This broader suite was not repaired
    or claimed green. The final scoped gate includes its owning input-hint test, not these
    obsolete-flow assertions.
- CLI licensing warnings occurred alongside the completed 97-case run; fresh XML, not
    those warnings, established its four assertion failures. The final required gate passed.

Final independent read-only review returned **PASS** on 2026-11-29, explicitly closing all
eight material findings across the correction rounds. All 19 frozen candidate hashes were
unchanged during that review; only these two acceptance records changed afterward.
The reviewed technical candidate may be published with explicit owner UI/comprehension
feedback still **PENDING**. This does not accept the child or full M10.7, M8.4/M8.5 or M10.8.
No full-suite, Editor-authoring, content/economy, benchmark, mid-board save or portable replay
gate is claimed.

## M10.6 Quick-Pocket Composite Turns

`QuickPocketCommand` wraps one immutable primary snapshot, its player source cell,
the expected inventory revision and exactly one `QuickItemUse` (pocket, instance and
definition IDs). A malformed list remains representable so the central resolver rejects
two items, duplicate references, null/empty payloads or nested quick/bag commands before
mutation. Zero modifiers use the ordinary unwrapped command. No effect or trusted item
definition comes from the caller.

### Supported Primary Matrix

| Primary | Admission | Complete accepted result |
| --- | --- | --- |
| Move without a ground decision | Existing bounds/terrain/obstacle/actor validation | One pocket use, move, selected cost and normal movement noise |
| Wait | Live player/run | One pocket use and Wait; never an independently resolved free use |
| Interact | Current shared action query must accept the exact target/action | One effect/work step and cost; legacy collect/first-aid entry restrictions remain enforced |
| UseTool | Current exact slot/instance/charges/target/action validation | One tool effect and its existing zero-or-one charge cost; no extra quick-use phase |
| PickupTool | Existing conscious equipment-transfer snapshot | Original generic tool exchange/ownership, still separate from consumable pockets |
| GroundPickup (Move / final cache interaction or tool) | Complete exact ground snapshot, Use/Store/Leave and any placement must validate | Pocket removal plus any Store addition commit inventory once; Store may explicitly fill the freed pocket |
| ManageInventory / nested quick / unknown primary | Not supported | Cost-free rejection; a normal bag session does not inherit a pending quick selection |

The 56-case domain matrix covers both pockets, all 14 concrete primary/ground-choice
variants above, and accepted versus invalidated-primary snapshots. The other 31 cases
cover detached payloads, movement rejection, 20 malformed/incompatible proposals,
consecutive pockets, caps and starvation/exit ordering.

### Event And Commit Chronology

1. Sample the action-cost tier and initial satiety before any restoration. Validate live
    player/run, one supported primary, exact pocket/instance/definition, revision and source
    cell, eligibility and trusted effect. An exhausted inventory revision cannot advance.
2. Reuse the existing primary validation before consumption. A ground decision additionally
    checks its player/item positions, identity, inventory and pickup revisions, choice and
    complete proposed Store layout after the selected item is removed. Invalid placement
    cannot move, excavate, spend a tool charge, or consume the pocket item.
3. Within the synchronous accepted primary path, commit the final inventory once and apply
    the trusted quick effect. Emit `QuickItemUsedEvent` with actual applied/wasted restoration,
    followed by `InventoryCommittedEvent`. For quick+Store, that layout already includes the
    exact incoming ground identity; no intermediate inventory is published.
4. Emit primary effects (movement/Wait/interaction/tool/equipment and optional exact ground
    transfer), followed by its existing tool charge and one preselected `ActionCostApplied`.
    Existing noise, cache/pit and plate/gate event contracts are preserved. The transient
    pickup sequence advances only for an accepted ground decision, not for quick use alone.
5. The unchanged controller checks immediate starvation/exit, executes the single retained
    hostile batch and environment, checks terminal state, and plans once. Exit/starvation
    still suppress later phases. Presentation replays only the accepted result.

`InventoryRevision` advances exactly once, including quick+Store, so duplicate submit is
stale. Two quick items cannot pass the count check, even if both identities are legal or
the same item is listed twice. Nesting cannot evade the limit in either envelope direction.

### Explicit State Evidence

| Scenario | Before | After |
| --- | --- | --- |
| Left `food` / `berry`, eat 10 + Wait | Health 95, Satiety 100, revision 0, both pockets occupied | Health 95, Satiety 109, revision 1, only left consumed; one cost 1 |
| Fresh right `medicine`, heal 10 + Move | Health 95, Satiety 100, revision 0 | Health 100, Satiety 99, applied 5/wasted 5, one move/cost |
| Consecutive left then right + Wait | Both same exact identities, revision 0 | Two ordinary turns, revision 2, Satiety 107; second cost samples the now-sated tier |
| Quick+Store with full grid and both pockets | Existing left `food`, exact bound ground item | Same ground identity replaces consumed left item, 11 total carried items, one inventory commit/cost/controller call |
| Production berry + Wait + real locked attack | Health 95, Satiety 100, `legacy.food` left | Health 85, Satiety 104, actual gain 5, one attack; both animation modes |
| Production medicine + Wait + real locked attack | Health 95, Satiety 100, `legacy.aid` right | Health 90, Satiety 99, actual gain 5/waste 5, one attack; both animation modes |

For every invalidated primary and malformed payload the tests compare the complete run
serialization, board entities, inventory ownership, pickup revision, cache work and/or
active noise snapshots as relevant, with no events, turn or later phase. The tool snapshot
includes charges; final-cache rejection does not reveal a reward. The full-bag presentation
test verifies the same authoritative inventory object remains untouched during preview.

Selection/replacement/clearing are free and limited to an idle live board. The minimal
mouse selector permits only one pocket; final hotbar/key/focus design belongs to M10.7.
Pause, setup, other modals and replay block selection/submission. Pickup freezes the selected
snapshot and uses an immutable projected layout for capacity preview. Cancel abandons the
primary without consumption; a domain result forgets the selected snapshot, including stale
rejection or accepted replay failure. It is never automatically replaced with a new item.
Disposal releases only owned presentation state. Existing schema-v8 save/load tests prove
that a selected modifier is not persisted and only completed ownership is saved at the
existing boundaries. No mid-board snapshot or portable replay extension is claimed.

### Validation

Actual Unity 6000.3.21f1 checks on 2026-11-27, noninteractive batchmode with `-nographics`:

- `quick-runtime-final.xml`: **381/381 passed**, zero failed/skipped/inconclusive. Includes
  QuickPocket 87, GroundPickup 35, InventoryTurn 37, Movement 16, Interaction 63, Shovel 28,
  ToolPickup 26, Controller 44, PresentationPipeline 33 and ResourceRules 12.
- `quick-play-final.xml`: **46/46 passed**, zero failed/skipped/inconclusive. Includes
  QuickPocket 11, GroundPickup 9, InventorySession 7, OrderedPresentation 9, Shovel 3,
  ToolPickup 4 and three production Continue/menu/pause lifecycle cases.

XML/log evidence is outside the repository in `%TEMP%/HB-M106-d4df6e33483b4a69901e70a6238397c1`.
Earlier probes caught incorrect test API names, an unallocated fixture tool ID, a missing
test import and a cost assertion addressed to feedback rather than the authoritative result;
each was corrected locally and the same focused checks rerun. No production rule or
assertion was weakened to hide them. No full-suite, authoring-window, visual/human M10.7
acceptance, generation distribution, benchmark or portable replay claim is made.
Independent read-only review returned `PASS` on 2026-11-27 without material findings.
Source and metadata hashes remained unchanged during review; only these acceptance
records were updated afterward. This does not accept future M10.7/human/replay gates.

## M10.5 Atomic Ground Pickup

The production command entry points now open a board-owned `GroundPickupPresenter` before
submitting a movement or final cache-work intent. The modal observes state only. Cancel
abandons the entire pending primary intent for free; it does not move the player or reveal
the cache. Confirm submits one `GroundPickupCommand` through the existing coordinator and
central resolver. There is no suspended half-resolved movement or excavation.

### Availability And Placement

| Option | Available when | Accepted ownership change |
| --- | --- | --- |
| Use now | Exact trusted definition/effect exists, the instance is not already carried, and the run can act; capacity is irrelevant | Remove exactly that ground binding/entity, apply its capped effect, report actual gain/waste |
| Store | Same content/identity checks, inventory revision can advance, and the explicitly selected fixed-orientation grid/pocket anchor fits | Remove the ground entity, retain the same instance/definition in the chosen container, advance inventory revision once |
| Leave | Exact primary/player/item/revision snapshots are still current | Finish the primary action; retain the same immutable ground instance and entity |
| Cancel | The modal has not submitted its command | No movement, work, charge, item, cost or hostile phase |

The query reports missing-content/duplicate-ownership, exhausted revision and no-legal-placement
reasons. Full and fragmented bags do not disable legal Use. At a resource cap, deliberate Use
still consumes the item and exposes the wasted amount. Store never selects a best anchor,
rotates an item, repacks existing items, or replaces equipment. The modal previews occupied
cells and allows only a chosen legal anchor; two side pockets remain separate whole-item slots.

### Atomic Transfer Chronology

1. Validate the live run/player and select the satiety cost tier before any consumable effect.
2. Recompute the primary query, including movement or interaction/tool preconditions. Match
    the player source position, item entity/position/instance/definition, inventory revision,
    and transient board pickup revision. Validate choice, trusted effect and complete proposed
    Store addition. No authoritative mutation has occurred.
3. Commit the movement, or the final cache work. A cache produces one predicted concrete
    reward and binds that exact identity before transfer. Earlier manual work steps do not
    produce a pickup decision. Invalid Store cannot reveal a cache or spend a shovel charge.
4. Advance the transient pickup sequence once, including Leave. Store commits inventory
    once; Use/Store remove one exact ground entity/binding. Leave retains both. Apply a
    prevalidated Use effect, then emit `GroundPickupResolvedEvent` with exact identity and
    capped resource accounting. Item removal also emits `ItemCollectedEvent`.
5. For a tool primary, spend its one validated charge. Apply the one preselected action cost
    and existing movement/interaction/tool noise. The existing controller owns terminal
    priority and the single locked-hostile/environment/planning opportunity.
6. Replay accepted events once. Rapid input and other modal owners remain blocked. A stale
    rejection closes the obsolete pickup snapshot without retargeting it. Scene disposal
    releases only pickup ownership and tolerates Unity destroying its view before the manager.

Standing or Wait does not trigger a new prompt. Moving off and reentering observes the same
ground instance but produces a fresh decision. The board pickup sequence prevents replaying
the original Leave after returning to its original source cell. Carried Discard remains the
M10.4 destruction operation and never adds an item to the board. Tool pickup/replacement
retains the separate M5.6 equipment flow.

Legacy `collect` and `use-first-aid` options are disabled with `Entry required`, including
at distance zero after Leave. Raw and forged interaction composites cannot bypass that
domain restriction. Only an interaction that produces a new cache reward may complete
its decision without movement. Escape keeps pickup input ownership through its closing
frame so the same edge cannot also open production pause.

### Identity And Compatibility Evidence

The runtime content adapter publishes existing food, medicine and shovel-ration IDs with
explicit effect IDs and existing restoration values. Initial carried footprints are fixed
1x1 eligible items, including the contract's 1x1 berry bundle. It adds no supply, generation
rolls, equipment or balance amounts. New-run construction and `FileSystemSaveStore` share
this same trusted content, so stored production items can be read by Continue.

Identity uses the persisted run ID, completed day count, traversal sequence, active segment
index and deterministic board entity ID, not Unity object identity or a random allocator.
The visual fixture demonstrates:

| State | Ground instance | Player / resources | Ownership |
| --- | --- | --- | --- |
| Before confirmation | `pickup-presentation.ground.0.0.0.9` | 0.0 / Satiety 100 | Ground only; preview is free |
| Accepted Leave | Same exact identity | 1.0 / Satiety 99 | Ground only; one move and cost |
| Off tile, reentry preview | Same exact identity | 0.0 / Satiety 98 | Ground only; the second entry is still unsubmitted |
| Accepted Store in runtime test | Same exact identity | 1.0 / one additional selected cost | Carried only, one inventory revision increment |

The PlayMode reload fixture actually reconstructs a runtime from the saved entry and
observes the same ground identity, then stores it and round-trips its exact identity and
container through schema v8. This is existing entry/checkpoint rollback, not a mid-board
snapshot promise: unsaved moves/choices are rolled back together with unsaved inventory.
M9.1 and portable replay M9.7 remain deferred; no new save schema or replay format is added.

O-003's pre-inventory automatic-food transition is now replaced by section 27.6. Both
`AutomaticFoodCompatibility` and `CacheRewardCompatibility` are removed. The retained
`AutomaticFoodReward` content field still describes historical generation/content values;
the resolver no longer uses it to collect or restore automatically. Neighboring tests now
submit explicit decisions. Existing `legacy.food` is still worth 5, not 10.

### Validation

Actual Unity 6000.3.21f1 scoped checks on 2026-11-26 and 2026-11-27:

- `pickup-runtime-reviewed.xml`: **488/488 passed**, zero failed/skipped/inconclusive across
  pickup, movement, interactions, shovel, equipment, turns, presentation gates, resources,
    inventory and schema-v8 DTO/storage fixtures. This includes 35 focused pickup cases.
- `pickup-play-reviewed.xml`: **35/35 passed**, zero failed/skipped/inconclusive, including
  modal/reentry/reload, real hostile response in both animation modes, bag regression,
    shovel/tool regression, ordered replay/cancellation, actual Main Continue, actual menu
    Continue with a carried item, production Escape/pause handlers and a left revealed ration.
- `pickup-solver-final.xml`: **39/39 passed**, zero failed/skipped/inconclusive, for the
    existing bounded solver and three explicitly selected backend Check Board methods.
    A corridor with Satiety 2 requires food on its first of three moves; both direct checking
    and bounded search reproduce conscious Use through fresh real-controller replay.
- `pickup-visual-evidence.xml`: **1/1 passed** in noninteractive D3D11 batchmode. Existing
  sprites rendered nonblank Leave and reentry board states to `%TEMP%/HB-M105-leave.png`
  and `%TEMP%/HB-M105-reentry-preview.png`; the log records the matching instance ID.
  These are camera-rendered board states, not a screenshot of the IMGUI modal itself.

XML/log evidence is outside the repository in `%TEMP%/HB-M105-12a8a45f20da4e23b9dba0f668defa8a`.
An earlier synchronous animated save fixture deadlocked and was stopped, then corrected
and rerun; it produced no XML and is not a passing result. The owner explicitly authorized
removing its sole generated `InitTestScene2b09109d-ea0c-41b6-a63e-ffdcca60dfaf.unity`/`.meta`
pair. The final PlayMode run also caught and verified the scene-disposal null guard.
No full-suite, authoring-window, generation-distribution, benchmark or final M10.7 UI acceptance
claim is made. Success evidence does not waive the remaining M10 human/release gates.

The first independent review required three corrections: menu storage lacked the trusted
item catalogue, legacy consumable interactions bypassed entry-only retry, and pause did
not honor pickup's cancel-frame block. All three were repaired with focused regressions
and the final 488/35 gates above. The owner explicitly authorized the two additional menu
adapter/lifecycle-test paths. The second review verified those fixes and found the existing
Check Board solver still used raw movement without consumable bindings. The owner authorized
five solver/adapter/test paths to repair that compatibility regression without window changes.
The adapter now supplies trusted content/bindings; search generates conscious Use/Leave,
copies the run inventory context/state, and preserves exact pickup proposals during replay.
The structural key includes carried ownership/binding state and pickup-sequence exhaustion;
ordinary sequence values are irrelevant to reachability because proposals are always fresh.
This is not a new backpack planner: Store, bag management and quick-use search remain outside
the existing solver's declared model. Final independent review returned `PASS` on 2026-11-27
and explicitly confirmed all four findings resolved. Source/metadata hashes remained unchanged
during review; only these acceptance records were subsequently updated. Earlier 486/32 results
do not validate later corrections.

## M10.4 Atomic Backpack Session

`ManageInventoryCommand` uses the existing `TurnResolver`, `TurnController` and presentation
coordinator. It adds no save schema, automatic checkpoint, production item catalogue, pickup,
quick-use wrapper, B binding, grid UI or hotbar. Final player-facing presentation belongs to
M10.7. The minimal `BoardEventPresenter.InventoryDisplay` adapter is available to isolated
test/debug callers on an active board; it grants no items and does not bypass lifecycle gates.

### Payload And Ownership

| Payload | Meaning / authority |
| --- | --- |
| `ExpectedRevision` | Exact revision observed at draft opening; no-op acceptance also makes it stale |
| `Actions[0..2]` | Ordered immutable `InventoryItemAction(Use/Discard, instanceId)`; every target must be currently owned and unique |
| `FinalLayout` | Exactly all survivors, each once, as `InventoryLayoutEntry(instanceId, containerId, column, row)` |
| `containerId` | Exact `main-grid`, `left-pocket` or `right-pocket`; pockets require anchor 0.0 |
| Definitions / effects | Resolved only from run-owned `InventoryContent`; the command cannot provide or replace a definition |
| `InventoryDraft` | Detached transient proposal; staging/repacking never mutates resources, inventory or revision |

The payload copies its sequences and exposes read-only collections of immutable values.
Repacking is a whole-layout proposal, so swaps do not require a collision-free intermediate
state. No action can add/rename an instance, target another actor, affect the board or create
a ground item. Both Use and Discard permanently remove the selected carried identity; only
Use applies its trusted restoration. Legal Use at the cap still consumes the item and reports
its wasted amount under the M10.2 effect contract.

### Validation And Commit Chronology

1. Existing run/player validation rejects terminal, zero-resource or missing-player state.
    The resolver samples the satiety cost tier once before any item effect.
2. Validate expected revision, nonnull sequences, at most two actions and available revision
    space. Validate every action kind, currently owned target and unique action identity.
3. Resolve required effects and calculate ordered capped gains/waste using local projected
    resources. Validate the exact survivor set, all anchors, unique ownership and compatibility.
    No authoritative mutation occurs in these validation steps.
4. Commit the validated final inventory once using `TryCommitInventory`; advance revision
    exactly once, including no-op. Apply the already validated restoration effects in payload
    order. Synchronous controller ownership excludes external mutations during resolution.
5. Emit ordered `InventoryItemActionEvent` facts (Use/Discard, exact instance/definition,
    effect/resource and applied/wasted accounting), then one `InventoryCommittedEvent` with
    the final layout/new revision, then one `ActionCostAppliedEvent` using the preselected tier.
6. Apply the existing immediate starvation check. A nonterminal result executes one locked
    hostile phase, one environment phase and existing next-intent planning. Immediate terminal
    results stop later phases under O-002; no item grants an extra opportunity or replans an intent.
7. Presentation replays the accepted facts once. Applied resource gains stay separate from
    the later cost/damage. Its gate remains held until replay or recovery finishes; presentation
    failure cannot refund, repeat or reopen an accepted bag transaction.

| Action mix | Removed items | Resource effects | Final layout / turn |
| --- | --- | --- | --- |
| None | None | None | Arbitrary valid repack or no-op; revision +1, one cost/hostile opportunity |
| Use | One | One capped effect | Every other instance exactly once; same single turn |
| Discard | One | None | Every other instance exactly once; no ground entity; same single turn |
| Use, Use | Two distinct | Both in submitted order, with per-item waste | All survivors exactly once; same single turn |
| Use, Discard | Two distinct | First effect only | Same single turn |
| Discard, Use | Two distinct | Second effect only | Same single turn |
| Discard, Discard | Two distinct | None | Same single turn |

The action-mix fixture starts at health 95/satiety 100 with three 1x1 test berries, each +10.
It explicitly expects `99 + 10 * numberOfUses` satiety, unchanged health, `3 - actionCount`
survivors at their requested anchors, revision 1 and exactly one hostile/environment/planning
call for every mix. Separate real-Shambler scenarios use food +50 and medicine up to +10:
health 95 -> 100 -> 90 after one announced attack, satiety 100 -> 150 -> 149 with cost 1;
the next bag no-op pays 2 and the announced enemy rest does not become another attack.

### Rejection And Modal Matrix

| Attempt | Result / unchanged authority |
| --- | --- |
| Old expected revision / repeated accepted payload | `StaleInventory`; no event, item, resource, turn or later-phase change |
| Third/duplicate/null/unsupported action or foreign target | `InvalidInventory`; the first valid action cannot leak an effect |
| Null/missing/extra/duplicate survivor, foreign identity or removed target in final layout | `InvalidInventory`; no implicit loss/substitution |
| Overlap, out-of-bounds, unknown container, incompatible pocket or nonzero pocket anchor | `InvalidInventory`; original layout and resources retained |
| Missing required effect | Cannot enter trusted run inventory; restore/content validation rejects without mutation, and resolver never substitutes an effect |
| Revision `Int32.MaxValue` | `InvalidInventory`; no wrap, effect or cost |
| Terminal, zero-resource or missing-player state | Existing `InvalidState`; no revival or post-terminal command |
| Quick use / a primary command inside a bag payload | Not part of this sealed payload; no modifier or nested command dispatch exists in M10.4 |
| Movement/Wait/interaction while bag is open | Independent `Inventory` input block; no coordinator invocation |
| Pause, other modal or pending replay during Finish | Blocked; unrelated input ownership stays intact |
| Stale Finish | Draft stays open and rebases to current run, with cleared staged actions; not a free close |
| Canceled before resolution | No command/cost; unfinished draft remains open |
| Rapid Finish while resolving/replaying or after accepted close | Blocked; one controller invocation only |
| Board/terminal/presenter disposal | Lifecycle-only draft disposal; removes only its own input block and grants no gameplay close shortcut |

`InventorySessionPresenter.TryOpen()` is free, but it has no normal Cancel/Close API.
`FinishAsync()` is the normal exit even for no-op. `Dispose()` is reserved for lifecycle
teardown, not a free inventory action. Opening and Finish both recheck live input permission.
Items repacked into pockets cannot be used through another submission until the complete
turn and its replay release the shared gate. M10.6 owns the actual quick-use path.

### Validation And Limits

On 2026-11-26 Unity 6000.3.21f1 passed **454/454** scoped runtime EditMode cases (inventory
commands/model, resource rules, turn contracts/controller, movement, interactions, tool pickup,
shared gate/replay, DTO and filesystem store) and **10/10** required PlayMode cases: seven new
bag adapter cases plus three real Main Continue/terminal ownership cases. Both final reports
have zero failures/skips/inconclusive results; final compiler/unhandled-error checks were clear.
All invocations used `-nographics -silent-crashes`, and all XML/logs are outside the project.
Save tests use isolated temporary directories. Schema v8 round-trip and backup recovery preserve
the committed post-turn state; saving during a detached draft contains only the unchanged run.

A broader presentation probe was **12/14**, not PASS. The unchanged
`OrderedBoardPresentationTests.AnimationOnOff_HasIdenticalFinalViewsHudAndGate_AndBlocksRapidInput`
and `CancellationDuringMove_SnapsAllViewsAndHudWithoutApplyingAnotherTurn` expect satiety 109
from legacy Food, while the unchanged mapping uses the accepted RaspberryFoodReward 5 and
therefore produces 104. The fixture and catalog/composer files were byte-identical to the
recorded M10.3 baseline; the legacy movement/reward path is unchanged. This is source evidence,
not a separately executed baseline A/B test. Their stale assertions were not edited in M10.4.
The final required-scope report is separate and does not turn that broader probe into a pass.
No full-suite, authoring-window, graphical/pixel, manual UI or portable-replay acceptance is
claimed. Human/release gates and M10.5-M10.8 remain separate.

## M10.3 Inventory Persistence

Run schema `8` extends the resource-aware v7 boundary. Historical card references to the
then-current writer describe their acceptance date; the current writer is v8. Profile
schema remains `2`. No player data is used by inventory tests, and no board snapshot,
pending command, modal draft, profile inventory or replay format is added.

### Ownership And Field Map

| Domain authority | Schema v8 path | Validation / reconstruction |
| --- | --- | --- |
| `RunState.InventoryRevision` | `inventory.revision` | Required nonnegative Int32; restore does not increment it |
| `Inventory.Placements[].Item.InstanceId` | `inventory.items[].instanceId` | Unique stable textual run-local identity, ordinal comparison |
| `ItemInstanceState.DefinitionId` | `inventory.items[].definitionId` | Exact lookup in trusted `InventoryContent.Items`; no substitution |
| Main-grid ownership and anchor | `inventory.mainGrid[].instanceId`, `.column`, `.row` | Exactly one owner per instance; trusted fixed footprint covers cells inside 3x3 without overlap |
| Left pocket | `inventory.leftPocket` | Required explicit null or one owned instance ID; eligible width 1, height 1-3 |
| Right pocket | `inventory.rightPocket` | Same independent rule; cannot duplicate any other owner |
| `InventoryContent.Items` / `.Effects` | Not serialized | Caller supplies immutable trusted content; footprint, eligibility and required effect resolve from it |
| Run identity, seed, status, RNG | Existing v7 fields | Existing stable identity, supported version and terminal-state rules retained |
| Health, satiety, resource rules | Existing `health`, `satiety`, `resourceRules` | All caps, threshold, costs and rule version retained; no second `food` resource |
| Two tool slots and allocator | Existing `toolSlots`, `toolInstanceSequence` | Remain separate; identities and charges are never inferred from bag contents |
| Travel, intro, landmarks, pinned plan | All existing v7 travel/landmark/selection fields | Exact existing mapping; no reroll, arrival or presentation side effect on load |

The `items` list and grid anchors are written in ordinal instance-ID order. Pocket names
are stable textual JSON fields, not serialized enum ordinals. Cell occupancy is derived
from trusted definitions; unused instances, foreign references and duplicate ownership
are invalid. Definitions/effects and immutable values may be shared; restored instances,
inventory snapshots and collections are detached. DTO mutation cannot mutate a run.

`RunState.TryCommitInventory(expectedRevision, placements, out diagnostic)` is an owning
commit primitive, not an inventory command or permission to grant arbitrary items from UI.
The future resolver must validate action budgets, transfer provenance and effects first.
Every accepted commit, including an identical or empty layout, advances once. Stale,
invalid, terminal/zero-resource and exhausted-revision attempts mutate nothing and spend
no resources or turn. Revision `Int32.MaxValue` can be restored but cannot advance or wrap.
Only a new-run reset starts an empty inventory at revision zero. The dedicated restore
API validates a complete save boundary before mutation and does not replay a commit.

### Migration And Recovery

| Input / failure | Result | Preservation guarantee |
| --- | --- | --- |
| Run v1-v6 | Empty grid, empty pockets, revision 0 | Existing legacy resource clamping/RNG/travel/tool migration retained; profile untouched |
| Run v7 | Empty grid, empty pockets, revision 0 | Custom resources/rules and every v7 boundary field retained |
| Valid v8 | Exact items, owners, anchors and revision | Both tool slots, resource rules and retained travel/selection state survive |
| Missing/null/wrong-typed fields, overflow, invalid geometry or ownership | Controlled `PersistenceDataException`; store may return explicit `Recovered` from a valid backup | No partially restored run and no mixed inventory; no file rewrite on load |
| Missing definition or required effect | `MissingInventoryContent`; store returns `Corrupt` without backup substitution | A newer bag cannot be silently replaced with an older/empty bag; both files untouched |
| Unknown future run schema | `UnsupportedFutureSchema` | No older backup substitution or file rewrite |
| Failure before atomic replace | `IoError`; old complete boundary remains | Inventory, revision, resources and tools all come from the pre-change snapshot |
| Failure after atomic replace | `IoError`; new complete boundary may remain | All fields come from the post-change snapshot; backup still contains the complete old boundary |
| New-game snapshot/replace failure | Existing two-file rollback restores previous current/backup pairs | Profile and run remain coherent; temporary files cleaned |
| Continue / new run | Continue keeps the committed boundary; new run starts empty | Unsaved inventory revisions do not leak into Continue or the new run; profile knowledge retained |

`RunStateConfiguration`, the explicit-content deserialization overloads and
`FileSystemSaveStore(inventoryContent: ...)` accept `InventoryContent`. The default is
intentionally empty: M10.3 does not publish carried items or replace automatic food pickup.
Nonempty writes are refused before touching files if the store could not read their item
or effect references. Content authors must retain stable definition/effect semantics or
provide an explicit future migration; definitions are not trusted merely because they
arrived in a save. No missing-content reset, item removal or neutral consumable fallback
is performed. Existing unknown-tool retention is unchanged.

### Synthetic Example

This complete save contains only synthetic identities, no player data. Supply
`PersistenceDtoTests.InventoryTestContent()` to load it: `test.meal` is a fixed 2x1 item
and `test.drink` is an eligible 1x2 pocket item; both require `test.restore`. Those are
test definitions, not a newly activated production content catalogue.

```json
{
    "schemaVersion": 8,
    "runId": "sample-run",
    "runSeed": 103,
    "completedDayCount": 0,
    "reachedCheckpointNodeId": "start",
    "traversalSequence": 0,
    "health": 75,
    "satiety": 110,
    "status": "active",
    "toolSlots": [null, null],
    "travelHistory": [],
    "activeLeg": null,
    "randomAlgorithmId": "hallowblaze.pcg32",
    "randomAlgorithmVersion": 1,
    "toolInstanceSequence": 0,
    "activeLandmark": null,
    "completedLandmarks": [],
    "boardSelectionPlan": null,
    "resourceRules": {
        "version": 1, "maximumHealth": 100, "maximumSatiety": 200,
        "normalSatietyThreshold": 100, "normalActionCost": 1, "satedActionCost": 2
    },
    "inventory": {
        "revision": 12,
        "items": [
            {"instanceId": "grid", "definitionId": "test.meal"},
            {"instanceId": "left", "definitionId": "test.drink"},
            {"instanceId": "right", "definitionId": "test.drink"}
        ],
        "mainGrid": [{"instanceId": "grid", "column": 1, "row": 1}],
        "leftPocket": "left",
        "rightPocket": "right"
    }
}
```

### Focused Evidence

On 2026-11-26, Unity 6000.3.21f1 passed 327/327 scoped runtime EditMode cases and 3/3
PlayMode ownership/real-Main-Continue/terminal cases, headless with `-nographics
-silent-crashes`. The runtime filter covered inventory, RunState, session/lifecycle,
route legs, DTO/store, M1 ownership, landmarks and only the saved-plan/migration methods
of `BoardPoolPublicationTests`. No authoring-window, graphics or full-suite acceptance
is claimed. All final cases executed without failures, skips or inconclusive results;
compiler and unhandled-error checks were clear. Reports remain outside the project.

Inventory evidence includes seven journey/terminal boundaries; all v1-v7 migrations;
26 malformed/unresolved cases; explicit DTO property coverage; 25 full-bag DTO copies;
10 full-bag file/Continue cycles; pre/post replace interruption; missing-content no-fallback;
two-file new-game rollback; separate tool charges; reset/profile isolation; accepted no-op,
stale retry and revision exhaustion. M10.4 owns actual command/turn/hostile-phase tests.
M9.1 must include committed inventory if mid-board snapshots are later implemented;
M9.7 remains deferred and adds no hash/replay dependency here.

## M4.9 And M6.6 Owner Acceptance - 2026-11-12

Both human gates are Done with owner-recorded Proceed. The owner accepts the available
questionnaire/playtest feedback from two external testers and separate owner participation,
and waives further recruitment, the original 5-8-person minimum and missing protocol-specific
measurements. The owner is not a third independent tester. No case scores, completed formal
cohort or human coverage of every landmark variant is inferred. The dated decisions in
[M4.9](Validation/M4.9.md) and [M6.6](Validation/M6.6.md) supersede their historical Pending
statements below; the protocols, raw responses and technical results retain their original
meaning. Existing M7 closeout and M7.21/M7.26 deferrals are unchanged. This documentation-only
acceptance adds no Unity test run or implementation authorization for another card.

## M7 Owner-Directed Closeout - 2026-11-12

The owner instructed that M7.21 and M7.26 may wait and the rest should be finalized.
The current roadmap records M7 as closed with those two explicit deferrals, not as an
unconditional release PASS or a claim that all originally planned manual checks occurred.

| Scope | Current decision | Retained limitation |
| --- | --- | --- |
| M7.8 and M7.17 | Done on existing technical evidence and owner-directed closeout | No new integrated manual smoke, actual OS-window resize, medical, portrait, terminal-reader or specific checkpoint verdict was supplied |
| M7.20 Controls | Done; focused 21/21, final live PlayMode 252/252 and independent technical recheck PASS retained | Owner desktop/narrow inspection remains Not run |
| M7.24 miss audio | Done; focused 30/30, live PlayMode 252/252 and independent technical review PASS retained | Actual owner listening remains Not run |
| M7.21 directional art | Deferred, not implemented or accepted | Current horizontal mirroring remains unchanged |
| M7.26 missing atlas | Deferred with unresolved P0 risk | No confirmed cause or repair; passing atlas probes do not close the incident |

The unperformed manual checks are accepted limitations for this M7 closeout only. Dated
evidence and pending/revise statements below describe their original checkpoints and are
superseded only as acceptance status, not as observations. The unrecovered original
corner-trap seed remains unrecovered. No human measurements or additional listening,
visual or Unity-test results are invented by this decision.

The accepted runtime candidate is unchanged from the reviewed Controls commit `e956a30`,
which includes the earlier miss-audio commit `c688bbd`. Its final live report is
`%TEMP%/HB-M720-reviewed-live.xml` (252/252, 2026-11-11 22:24:20Z-22:26:45Z).
This documentation-only closeout requires structure, local-link, status/limitation and
scope checks; Unity tests are not rerun for a documentation status change. The existing
automatic SENTIS define difference is preserved and excluded from the documentation commit.

Separate M4.9/M6.6 acceptance records are outside this change; consult their owning records
for the current decisions. This M7 closeout adds no human measurements, starts no
stones/authoring tools/M8/M10, changes no gameplay or save compatibility, and does not alter
the failed-state evidence required when M7.26 is resumed. Independent closeout review passed
on 2026-11-12.

## M7.20 Contextual Controls Layout

The owner authorized autonomous continuation on 2026-11-11, with visual inspection later.
Walking, Interaction and Menus remain the existing three contexts, populated exclusively
from `PcInputBindings`. A stationary keyboard diagram sits beside the scrollable action
list on desktop and above it on narrow layouts. Every binding is pointer- and keyboard-
selectable. Its marked row and emphasized key outlines share selection; other context keys
remain visible in a secondary color. No runtime binding or gameplay input owner changed.

The revised pause regression first failed on the prior diagram's ownership by the scrolling
content. After the change, all contexts exercise per-row selection, matching key emphasis,
pointer hover, retained row identity/focus and visible selection after desktop/narrow resize.
The owning pause fixture passed 19/19. Existing real-main-menu and production-pause Controls
tests passed 2/2, rendering every context at 1280x720, 320x480 and 480x640 and checking text
fit, key coverage, nonblank pixels, final-row reachability and safe focus return. The final
combined focused run passed 21/21 after the selected-row visibility correction. Its fresh
report is outside the project at `%TEMP%/HB-M720-final-focused.xml`; reused render evidence
is `%TEMP%/HB-M713-<context>-<width>x<height>.png`.

An initial live focused run used the pre-import assembly and is not evidence for the new
assertions. The next live run failed in Unity Test Framework's `PlayModeRunTask` and
`ExitPlayModeTask` without exporting XML. Only the Lead-opened Editor was stopped; batchmode
then compiled the on-disk sources and produced the expected red and final green reports.
No test expectation was relaxed. That failed runner left one new `InitTestScene` asset/meta
pair. After the owner's scoped cleanup question returned autonomous-decision authority,
both files were copied to `%TEMP%/HB-M720-runner-artifact` with matching SHA-256, then only
that pair was removed through `AssetDatabase.DeleteAsset`; no baseline asset was removed.
Final full live graphics PlayMode passed 252/252 with zero failures/skips/inconclusive and
the expected Controls, actual-atlas and production attack identities. The fresh XML is
`%TEMP%/HB-M720-live-final.xml` (2026-11-11 22:09:49Z-22:11:57Z), covering the initial
candidate before the review correction below.

Independent review found that row-level `EventTrigger` intercepted wheel and drag events
before the parent `ScrollRect`. The new pointer-routing regression first failed with the
row as the scroll receiver. A transient helper implementing only selection and pointer-enter
now leaves wheel and the full drag lifecycle to the parent. The same test passed and reaches
the final row by wheel events originating over the row, without assigning scroll position.
The complete focused suite after that correction passed 21/21; its current XML is
`%TEMP%/HB-M720-reviewed-focused.xml`. Final full live revalidation passed 252/252, with
zero failures/skips/inconclusive and the expected Controls, actual-atlas and attack cases;
`%TEMP%/HB-M720-reviewed-live.xml` records 2026-11-11 22:24:20Z-22:26:45Z. GameView focus
was restored during that run without changing gameplay or assertions. Independent technical
recheck passed on 2026-11-11. Owner desktop/narrow inspection is Not run. M7.8 and M7.17
remained open at that checkpoint; the 2026-11-12 owner-directed closeout governs their
current acceptance status without adding a manual result.

## M7.24 Executed Attack Miss Audio

The production-prefab regression first failed because `Enemy.PresentAttack` only created
an audio source for hits. Both existing enemy prefabs now reference the existing authored
`scavengers_enemy1.aif` for misses, separately from the unchanged LightInjury hit clips.
Only replay of a resolved attack requests the outcome-specific cue; no damage, mechanical
noise, turn, RNG, save, animation-off audio policy or audio import settings changed.

The extended `ProductionEnemyAttackReplaysAuthoredAnimation` checks both prefabs and both
animation modes, separate hit/miss request counts, distinct clips with non-silent samples,
mute before/during playback and re-enabling sound, cancellation before/during replay,
synchronization, deactivation and disposal. The complete owning presentation fixture passed
30/30. Batchmode full PlayMode executed 252 tests: 250 passed; the two unchanged
`MenuOpeningExitsShowTheActualAtlas` variants cannot yield `WaitForEndOfFrame` in batchmode.
The final full live graphics PlayMode passed 252/252, with zero failures/skips/inconclusive,
including both actual-atlas variants and the production hit/miss/rest tests. The existing
live report exporter recorded 2026-11-11 20:13:55Z-20:16:11Z. Reports remain outside the
project under `%TEMP%/HB-M724-96b249d0e84b400098af8eaf61f09d06`; the final result is
`live-playmode.xml`. Independent technical review passed on 2026-11-11.

Actual owner listening is Not run. Automated sample/playback assertions are not a listening
verdict and did not accept M7.8, M7.17 or the unresolved M7.26 incident at that technical
checkpoint. The 2026-11-12 closeout accepts the listening limitation; it does not fix M7.26.

## M7.26 Missing Opening Atlas Investigation

The owner reported no atlas after the third opening board on 2026-11-11. PlayMode had ended
before inspection, so the failed live state and its cause were not captured. This incident
is not claimed fixed. M7.17 was Revise at that checkpoint; on 2026-11-12 the owner deferred
M7.26 and closed the remaining M7 scope with that unresolved risk explicitly retained.

The previous `EveryOpeningBoundaryContinuesWithoutRerollRefillOrEarlyChoice` test asserted
route-choice state without checking the actual atlas. It now also requires a persistent
production atlas, visibility only at the third boundary, an active/interactable canvas and
two legal route buttons. The focused probe passed.

`MenuOpeningExitsShowTheActualAtlas` starts through the production menu using keyboard
activation, traverses all three generated boards through player commands and event replay,
and verifies the actual atlas, two legal options, focus and no implicit new leg/day. A
framebuffer check requires visible selected-route pixels and saves external screenshots as
`%TEMP%/HB-atlas-opening-<False|True>.png`. The same test exits to the menu and resumes the
arrived checkpoint through Continue, requiring the atlas and choices again. Both animation
variants passed with fresh Unity XML at `%TEMP%/HB-atlas-opening-check-final2.xml`
(2026-11-11 18:28:14Z-18:28:27Z, 2/2). Earlier extensions of the probe failed because its
caller omitted the scene load after `ExitToMenu`; that test setup was corrected without
weakening the visibility/Continue requirements.

Read-only checkpoint inspection confirmed completed opening progress at `forest.start`,
one completed day and no active leg. A smoke run using only an external temporary copy of
the two save files also displayed the atlas, four known places, three roads, two choices
and focus on the first route. No road was committed and the original save files were not
used as test persistence. This supports Continue as a recovery probe, not a confirmed fix
for the original missing view.

The final owning-fixture run passed 42/42 with no failures, skips or inconclusive results;
fresh XML at `%TEMP%/HB-atlas-opening-lifecycle.xml` records 2026-11-11
18:30:58Z-18:32:21Z and all three atlas probes. Original profile/run SHA-256 fingerprints
were unchanged after the isolated smoke. No production implementation changed. The known
Unity-generated `SENTIS_ANALYTICS_ENABLED` token is handled under the repository exception;
temporary runner build settings returned to baseline.

Required next evidence is the failed live state or another deterministic reproducer.
Leave PlayMode running on recurrence; inspect the active scene, atlas existence/canvas,
route-choice state, selected object and fresh console before restarting or resetting data.
Do not accept the incident solely because the automated probes are green.

## M7.25 Route Focus And Destination Preview

Owner smoke on 2026-11-11 reported working menu/Controls, opening, legend access, interaction
selection, resource pickups and satisfactory existing audio. The current legend fits its
panel, so absent scrolling is expected rather than a failure. The owner requested clearer
route-button focus and a map-space destination cue because clue names did not make direction
clear. M7.17 remained Revise at that checkpoint for the retest and an explicit owner verdict; unreported individual
medical, narrow-layout, terminal-reader and checkpoint cases are not claimed manually tested.

Continue worked for an earlier active save. After Destination reached, Won finalization
persists the profile and removes the ended run save, so Continue is correctly unavailable.
This is independent of the number of discovered nodes/roads. Terminal Restart preserves the
profile; New Game explicitly replaces it. No Continue/save change is part of M7.25.
Route-resource quantities remain M8.3/M8.4, not a newly discovered pickup defect or fabricated
atlas total. At that checkpoint, M7.24 miss audio and M8.5 source knowledge remained deferred.

Route preview now pairs an amber selected option with dark text, bold weight, an outline and
a non-color selection mark; alternatives use a dark background and light text. Pointer hover
sets the same focus that Enter would confirm. The known directed road and its destination are
highlighted, retaining the current-place cue; the map reveals the destination without travel.
A separate destination frame uses a slow two-second opacity pulse only when atlas animations
are enabled. With animations off it is fully visible and static. Neither mode scales text,
controls or map nodes. Prior markers are removed on selection changes and lifecycle boundaries.

The expanded existing route-order regression first failed on the prior implementation because
the focused road left its destination unhighlighted. It now checks both input orderings,
keyboard and pointer, exact active/inactive button states, correct destination, static/pulsed
frame behavior, no draft travel and the unchanged explicitly committed edge ID. The existing
layout test covers one/two/five alternatives at 1280x720 and 320x480, checks visible selected
background pixels and saves external images as `%TEMP%/HB-M725-routes-<count>-<size>.png`.
Focused atlas checks passed 4/4 with fresh Unity XML. Full graphics PlayMode on 2026-11-11
executed 250 tests: 249 passed and the unchanged
`EnemyIntentPresentationTests.Legend_MatchesSymbolsWithoutSubmittingCommands` failed on
an exact ScrollRect endpoint assertion after End: expected 0, actual -1.18285186E-07.
The isolated unchanged test reproduced the same result; no filters or assertions were
changed in that initial attempt. The failed full report is external at
`%TEMP%/tmp65b7572a.tmp` (Unity XML, 17:42:31Z-17:44:12Z). On 2026-11-11 the owner approved
extending the closed scope to the legend test: Home and End still have to reach their
respective endpoints, now within 1e-6 normalized-position tolerance. Actual overflow,
key consumption and domain-state assertions remain. Production legend code and test
filters are unchanged. The corrected focused test passed 1/1 with fresh XML. The final
full graphics PlayMode rerun passed 250/250, with zero failures/skips/inconclusive and
expected atlas/legend/terminal identities verified in fresh XML outside the project
(`%TEMP%/tmp7d5bc663.tmp`, 2026-11-11 17:54:30Z-17:56:15Z). Independent review passed on
2026-11-11 after inspecting the implementation, approved endpoint assertions and fresh reports.
Automated rendering does not replace the owner's route-readability verdict.

## M7.23 Shared Atlas And Keyboard Follow-Up

The owner accepted additional W/S menu navigation on 2026-11-09: W/A select the previous
control, S/D the next; arrows and Tab/Shift+Tab remain. In the contextual picker, A/D join
Q/E and left/right for objects, W/S join up/down and Tab/Shift+Tab for per-object actions.
Only explicit confirmation resolves a turn. The selected option text, numbered target and
diamond outline share `InteractionPresenter.SelectionColor`, the authored menu selected
color `(150, 200, 200, 255)`; unselected targets remain white squares.

L toggles the enemy-intent legend on an idle board. Page Up/Down and Home/End scroll it;
blocked and duplicate samples are discarded, and an L/movement chord cannot produce a move.

The standalone Field Notes reader no longer exists. N or the book opens the shared atlas
without observing exits, changing knowledge or selecting travel. Known nodes and roads have
mouse and keyboard controls; the former MAP KEY area contains their knowledge-filtered
details. Observations opens the profile-owned fact list in the same inspector, retaining
distinct icons, full text, provenance and neutral missing-definition entries. Reading owns
its independent input block and closing holds it through the frame. Required route choice
and the final atlas cannot be cancelled as voluntary reading.

Only the transient current-board discovery queue is cleared when leaving the board. Saved
facts, deduplication and discovery counts remain. Death/new run preserve profile knowledge;
explicit New Game still replaces the profile. There is no DTO/schema or generator change.
M8.3 route-family clues and M8.4 structured resource observations remain Planned. M8.4 is
min/max/count for completed visits, not a promised average; the current inspector cannot
invent berry totals or treat unrecorded resources as zero. Miss audio is deferred to M7.24.

Focused checks reuse `AtlasScreenTests`, `FieldNotesPresentationTests`,
`EnemyIntentPresentationTests`, `AxePresentationTests`, `OrderedBoardPresentationTests` and
`GameSessionLifecycleTests`. They exercise all known map controls and reject unknown IDs,
keep inspection save/turn-free, preserve explicit route identity, cover modal/scene/death/reset
lifecycle and render desktop/narrow pixel evidence. Atlas text uses fixed pixel sizes, a
pannable map and a scrollable inspector; resizing preserves the selected knowledge entry.
`PlayModeInfrastructureTests.WriteLiveTestReport` arms one official Unity Test Framework
XML outside the project across a live PlayMode domain reload. Final acceptance requires a
fresh report with expected identities, nonzero execution and zero failures, then review.
Automated input/rendering is not the owner's physical-key or visual/listening verdict.

On 2026-11-10 the final graphics PlayMode regression passed 250/250 with a fresh XML,
zero failures/skips and the expected atlas, interaction, legend, knowledge and production
lifecycle test identities. Focused atlas checks passed 4/4 and knowledge checks 7/7; the final
desktop/portrait render recheck passed 2/2. Independent review found terminal focus ownership,
retained final-atlas visibility and production death-popup gaps. All three were corrected;
the expanded lifecycle fixture passed 40/40 before the final full regression. It opens reading
through the production N sampler after victory, confirms facts without restarting, closes with
N/Escape/X, restores terminal actions and the map, and checks an unread popup through actual
health/starvation `HandleBoardOutcome` paths and subsequent reading. Independent recheck passed
on 2026-11-10 after inspecting the corrected code, diff and fresh reports.
M7.17 still requires the owner's retest; no visual/listening acceptance is inferred here.

## M7.9 Three-Board Opening

Fresh New Game and post-death runs use exactly three ordered boards on
`road.shelter-warm-up`, from `shelter.warm-up` to `forest.start`, all on Day 1.
The content revision is encoded in new stable segment IDs, not a profile/world reset or
a schema change. World `world-1`/1, profile schema 2 and run schema 4 remain unchanged.

| Board | Segment ID | Generation | Food items | Obstacles | Enemies |
| --- | --- | --- | --- | --- | --- |
| 1 | `segment.shelter-warm-up.v2.entry` | `ordinary.board.v1`/3 | 3-4 | 5-7 | 0 |
| 2 | `segment.shelter-warm-up.v2.stretch` | `ordinary.board.v1`/3 | 2-3 | 6-8 | 0 |
| 3 | `segment.shelter-warm-up.v2.arrival` | `ordinary.board.v1`/3 | 1-2 | 7-9 | 1 existing Shambler |

All stages retain the ordinary 8-14-move path target and version-3 bounded entry-safety
validation. Food budgets count existing food/soda items, not Food restored. Initial
100 Health/100 Food and no automatic tool grant are unchanged. Stage presets apply only
to these exact Day 1 edge/segment/version identities; old ordinary configurations retain
their prior budgets. The complete address still includes run, leg, edge, segment, day,
generation identity and deterministic seed. No random opening-length roll is introduced.

Boards 1 and 2 checkpoint the next segment and supplies without completing a day,
discovering `forest.start` or publishing choices. Board 3 alone commits Day 1, history and
arrival; the first selected road begins Day 2 and the earliest Radio Tower remains Day 6.
Pending/Consumed intro, rollback, duplicate/foreign outcome rejection and terminal ordering
use the existing travel mechanism. Continue restores each exact entry checkpoint, not
transient mid-board costs or rewards, and never replays a consumed Day intro.

Compatibility is deliberately narrow: saved `segment.shelter-warm-up.day1` on the named
Day 1 road keeps its one-board list and ordinary versions 1/2/3 or legacy version 1. Both
active-address validation and completed-history reconciliation recognize that historical
publication against the exact new three-segment catalogue. The old board is generated by
its original profile, finishes once and records one completed board, never three. Other
unknown IDs/versions/counts still reject. Existing `forest.start` checkpoints, other roads,
selected landmarks, resources and profile knowledge are not reset or prepended.

`WorldDefinitionTests` covers publication, historical versions, rejected foreign content,
all three durable boundaries and Day 2. `RouteLegTests` includes three-segment save-failure
rollback/duplicate tests. `EveryOpeningBoundaryContinuesWithoutRerollRefillOrEarlyChoice`
uses real Main reloads at each entry, compares addresses/layout hashes/Health/Food and
requires exactly one published choice. `OldOneBoardOpeningContinuesAndFinishesWithoutExtraBoards`
executes the retained old layout through its real exit. The integrated opening fixture
executes all three generated boards in both animation modes; menu-only traversal fixtures
remain combat-free so random enemy occupancy cannot obscure menu/reset assertions.
`ThreeBoardOpeningSupplyAndSafetyRepeatForOneHundredRuns` checks 100 complete openings,
300 boards twice, exact staged budgets, entry safety and equal deterministic summaries;
its artifacts are outside the project under `%TEMP%/HB-M46-*`.

The existing production seed selector previously relied on the one-board edge to fill
any requested count. With lengths three and five it could loop at an unfillable remainder;
that first full run was stopped, not counted as evidence. The selector now checks reachable
remainders while retaining complete traversals, all 47 published ordinary segment IDs and
ten day strata. The corrected daily 1000-board repeated series passed.

On 2026-11-04 final EditMode passed 1258 tests with the existing Explicit 10k milestone
skip, graphics PlayMode passed 234/234, world/compatibility checks passed 26/26 and the
opening series had zero invalid boards or fallbacks. Both 300-board runs produced
`1007f917b3b838806727e6511b59d7891b017a2e2d6045508ea4e6577d72d141`.
Independent review passed. Physical-key, audio and live-window owner acceptance
remained M7.17 at that checkpoint; the original M7.8/M4.9/M6.6 human gates were then open.
Later owner decisions in their owning records govern the current acceptance status.

## M7.10 Geographical Route Choices

The atlas orders complete exit-option objects by authoritative `WorldDirection`, never by
destination name, atlas discovery or incoming enumeration. Its left-to-right matrix is
`west`, `northwest`, `southwest`, `north`, `south`, `northeast`, `east`, `southeast`, then
unrecognized directions. Equal ranks use ordinal stable edge ID. Direction and clue stay
attached to the exact ID submitted to the existing route command; neither destination
identity nor undiscovered topology is added to labels. In particular the published
`northwest`/`northeast` choice now puts west on the left.

A single option is centered; two occupy the same horizontal row. Additional alternatives
extend that row in a clipped, pointer-scrollable viewport rather than becoming a misleading
second west/east row. Arrows/Tab visit the visual order and reveal newly focused options;
resize reveals retained focus, but unchanged focus does not undo manual scrolling. Text
keeps a readable pixel size and names the actual direction without color-only cues.
Revealing changed focus synchronizes its outline and stops pointer-scroll inertia, so the
selected option remains visible in subsequent frames after keyboard takeover.
Disabled controls are skipped; empty legal-choice lists remain empty. Focus never commits.
Reopening rebuilds the same deterministic order without changing saved route identity.

`AtlasScreenTests` covers reversed inputs, every cardinal/diagonal rank and unrecognized
directions, ordinal ties, unchanged input, matching clue/edge submission, free keyboard
browsing, single/two/five alternatives, disabled controls and manual-scroll retention.
Graphics checks measure focused bounds and full label height at 1280x720 and 320x480,
require nonblank pixels and save `%TEMP%/HB-M710-routes-<count>-<size>.png`.
On 2026-11-04 full graphics PlayMode passed 232/232; the final atlas checks after the
manual-scroll and inertia corrections passed 4/4. These injected-edge/render-target checks do not claim
physical-key or live-window human acceptance, which remains M7.17. No graph, save schema,
route ID, travel cost, scene or prefab changes are involved.

## M7.19 Owner Smoke Follow-Up

**Superseded details (2026-11-06):** M7.22 corrects three M7.19 interpretations. At that publication,
menu/route aliases were A/D and arrows, not W/S; M7.23 later accepts W/S as additional aliases.
Fresh ordinary/6 berries are on a real blocking
bush and require existing manual/axe clearing before +5 Food collection on entry. Movement
noise lasts only its own turn; interaction/tool noise and full authored audio are unchanged.
The owner explicitly kept tool-source discovery/atlas icons in the existing M8.5 order.
The dated 2026-11-05 evidence below remains historical, not the current rule for these details.

On 2026-11-05 the owner completed the entire game using only the keyboard. The verdict is
**Revise**, not acceptance: the report also identified menu focus/hover, Controls placement
and clipping, floating berries, planar sprite rotation, full-Health medical wording, missing
A/S route keys, misunderstood step audio/noise, terminal dead-end and missing axe-source marker.

The bounded repair removes the added focus frame, restores visible tint/hover, centers Controls
and preserves scrolling/lifetime, renders a cosmetic berry bush, uses free left/right sprite
mirroring, explains unavailable first aid and supports A/S plus W/D in menus/routes. Full
authored step audio is restored; instant steps remain silent and cancellation/recovery/disposal
stop only their owned cue. The explicit world goal now finalizes Won with retryable persistence,
retains the final atlas, and offers existing keyboard Restart/Menu without erasing profile
knowledge. The terminal bar is removed before menu/new-run transitions.

Final graphics PlayMode passed 248/248, including fresh XML identities and the two added
host/ancestor deactivation cases. Main/pause Controls tests verify actual selected scroll tint,
centering, all contexts, text bounds and the last binding at desktop/narrow sizes. Terminal
tests cover desktop/portrait bounds, keyboard actions, profile/statistics preservation, ended-run
deletion, cleanup/focus return and final-save failure/retry. Independent review and the focused
recheck passed. Automated rendering/playback is not an owner visual/listening verdict.

M7.20 tracks the separately requested Controls redesign; M7.21 tracks proper directional art.
The owner clarified that the lingering mechanical step-noise footprint, not the audio clip,
was the original concern. Its requested lifetime remains unresolved and the domain rule is
unchanged. The axe's stable source ID exists, but profile source discovery and atlas markers
are still M8.5; the absent marker is recorded rather than represented by a cosmetic fake.
These were explicit follow-ups and M7.17 remained Revise at that checkpoint pending owner
decisions and retest; the 2026-11-12 closeout governs its current acceptance status.

## M7.22 Clarified Berry, Input and Noise Rules

`VersionSixBerriesRequireAccessibleBlockingBushes` checks deterministic supply, real blocking
`legacy.wall` bushes, existing clearing support, approachable positions and validator acceptance
over 100 seeds. `GuardedBerryValidationAlsoAppliesToFallbacks` corrupts a berry placement and
requires rejection, then forces each authored fallback through the same independent validator.
Historical catalogs/layouts 1-5 and serialized route addresses/seeds remain covered separately.

`ProductionFoodVarietiesCollectOnceWithExactHudGains` covers old version 4 and guarded version 6
with both animation modes. Blocked berry entry spends nothing, cannot move or grant Food,
and the picker cannot collect through the bush. Existing manual work removes the actual
obstacle while retaining the berry; synchronization cannot restore the bush. Entry then grants
the original fixed +5 once. Carrot behavior is unchanged. Continue rebuilds versions 1-6.

Atlas tests exercise A/D and arrows, assert that W/S are absent/ignored, and retain the free
browse-versus-confirm boundary. `NoiseTurnTests` checks movement lifetime 1 through actual
controller phases: the signal exists in the emitting turn, rejected input does not age it,
and the next accepted enemy phase sees it expired. Prototype interaction remains strength 4,
lifetime 2. Immutable noise snapshots and custom shared-lifetime profiles remain supported.
These tests use isolated saves. Owner visual acceptance remains the M7.17 retest; M8.5 is
explicitly deferred in its existing order rather than silently included in this repair.

Final validation on 2026-11-06: EditMode 1301 passed with one expected Explicit skip;
graphics PlayMode 250/250; the explicit 10,000-seed series repeated twice with zero invalid
boards/fallbacks and identical fingerprint `175600ac1f6a5091858ae2090f93866d3a501bb62d7b9cf602437e9aa7248a0f`.
Independent review passed. The world comparison against the baseline confirms that only
the 47 ordinary segment versions changed; landmark and topology are identical.

## M7.13 Illustrated Controls

The main menu offers Controls directly; the legacy Help -> Controls action opens the same
read-only view. Pause offers its own Controls entry. The modal retains the parent menu and
focus, and never resumes gameplay when it closes. Its Escape closing frame is consumed before
pause can handle another Escape. Entries retain visual/navigation order; settings and save
semantics are unchanged. No scene, prefab or package modification is required.

Walking, Interaction and Menus context tabs show a keyboard diagram and associated functions.
`PcInputBindings.GetHints` reads actual movement bindings, F/Q/E/Space constants, picker
aliases and menu keys; it does not read profile discoveries or world topology. Active keys
have both color and heavier borders, the selected context has an underline, and functions
are always listed as text. Focus uses the controls' own selection colors without an extra frame;
the keypad Enter alias has its own labeled keycap. Free visual facing is explicitly distinct from Wait;
interaction Q/E selects objects and Space confirms. Per-object actions and replacement slots,
Notes, pause, route activation, sliders and scrolling have their actual compatible aliases.

The diagram uses fixed-size type and structured keycaps, not a screenshot with stale labels.
At widths below 960 pixels it stacks above a single keyboard-scrollable binding list. Context
changes and resize rebuild labels at measured heights. Keyboard focus reaches Back, context
tabs and the scroll region; Page Up/Down/Home/End scroll without a pointer. No animation is
required. Viewing/changing context does not submit, mutate or persist gameplay.
The modal uses an independent fullscreen canvas so host-panel placement/scaling cannot offset
it. The owning menu lifetime still closes it. Main-menu Controls tints its text like its neighbors.

`ControlsHintsMatchTheImplementedContextualKeys` verifies binding parity.
`PauseControlsCanOpenAndCloseWithKeyboardOnly` verifies tabs, narrow scroll, focus return,
same-frame Escape suppression and zero costs. Production scene checks
`MainControlsDiagramAndContextsStayReadable` and `ProductionPauseControlsPreservesRunAndFocus`
cover both menu entries, all contexts, text bounds, diagram key coverage, actual nonblank
pixels, return focus and unchanged full run serialization/resolver counts. Representative
renders use 1280x720, 320x480 and 480x640 at `%TEMP%/HB-M713-<context>-<size>.png`.
The tests resize render targets/layouts and inject keyboard edges; they do not claim physical
keyboard or OS-window owner acceptance, which remains open in M7.17.

## M7.18 / M7.19 Cosmetic Facing

The 2026-11-05 owner smoke rejected planar 90-degree sprite rotation. An isolated Q edge now
faces left by horizontal mirroring and E faces right; repeated selection of the same facing
does not rotate or spin. Proper directional artwork is the future M7.21 task. The transient
child SpriteRenderer follows the root Animator's current
sprite, color and sorting; the authoritative root, Rigidbody2D and colliders never rotate.
The authored renderer is retained for animation and restored when this component disables.
Movement animation preserves cosmetic facing; WASD/arrows still produce absolute grid moves.
Facing resets on board reconstruction and is absent from all run/profile/board persistence.

The current player's full idle walking gate admits facing changes. Interaction, pause, Notes,
setup/Day, replay, terminal, disposal and replaced views block and discard the edge.
Q+E does nothing. Movement/Wait/F/N/Escape takes priority over facing in the same sample.
Held keys without another key-down edge do not spin; repeated sampling of one frame cannot
change facing twice or defer a blocked change. No TurnCommand, resolver, RNG or domain-state
reference exists in `PlayerVisualFacing`.

`VisualFacingTurnsOnlyAnIsolatedCosmeticPivot` verifies left/right flip, identity rotation, frame/hold,
chords and unchanged actor/collider transform. `VisualTurnsDoNotResolveAgeNoiseOrReplanEnemies`
compares forty turns with serialized run state, entity positions, retained Listener intent,
noise identity/lifetime and the next emission ID; resolution count stays zero. Interaction
E selects without rotating. `ProductionVisualTurnsAreVisibleFreeAndGated` captures four real
alternating Main facings, checks changed pixels and fixed actor transforms, modal/replay/terminal
gates, preserved nonzero facing through an absolute move and a normally costed Wait.
Representative production renders are in `%TEMP%/HB-M718-facing-{1|3}.png`.
These are graphics/injected-edge checks; integrated physical-key owner acceptance is M7.17.

## M7.12 Contextual Interaction Keys

`PcInputBindings` is the shared source for command keys, modal selection and subsequent
visual-facing/Controls work. Interaction entry and normal-command suppression both use F;
E no longer opens a draft. Opening retains an unselected draft: browsing and confirmation
are separate. Objects are ordered by Y, X and stable entity ID; actions on one object retain
their explicit query/action/slot order. A refresh retains the same valid object/action/slot,
never substitutes an unavailable action, and cancels a nested comparison rather than replacing it.

| Context / edge | Effect | Command / cost |
| --- | --- | --- |
| Idle F, including F + a normal command key | Open draft, or stay idle when empty/blocked | None; normal command sampling suppresses F |
| Draft or replacement F / Escape | Cancel the complete draft | None; block remains through closing frame |
| Draft Q / E, left / right | Previous / next object, deterministic wraparound | None; never rotates |
| Draft Tab / Shift+Tab, down / up | Next / previous explicit action on that object | None |
| Replacement Q/E, arrows, Tab/Shift+Tab | Select a specific occupied slot | None |
| Draft Space / Enter / keypad Enter | Confirm the selected complete action, or enter explicit replacement | At most one existing resolver invocation; accepted effects use normal costs |
| Ambiguous navigation + confirmation or opposite navigation | No selection/action | None |
| Repeated sample in the same frame / held key with no new down edge | No second toggle/action | None |
| Stale target/tool, pause, terminal, disposed/replaced board | Reject free or refuse input through the existing gates | No accepted turn/resource/noise effect |

`AxePresentationTests.ContextualKeysChooseManualOrToolWithoutLeakingWait` and
`ContextualManualSpaceResolvesOneWorkAction` execute production picker inputs and verify
single resolution, actual obstacle progress, Food/charge and emitted-noise counts.
`ToolPickupPresentationTests` covers multiple objects, stable refresh, wraparound, nested
F cancellation, same-frame ownership, empty/stale/modal/disposed cases and pointer parity.
`PlayModeInfrastructureTests.InteractionEntrySuppressesNormalCommandButIdleEDoesNot`
guards every source-level opening/suppression migration. Full PlayMode is the integration gate.
Idle Q/E visual behavior is implemented separately in M7.18; human physical-key acceptance
remains M7.17, not a claimed outcome of injected-key tests.

## M7.11 Keyboard Menu Ownership

`KeyboardMenuFocus` owns navigation only for the top visible menu. Focus is a persistent
white outline, not hover or color alone. Tab/Shift+Tab and arrows traverse active,
interactable controls; Enter/keypad Enter/Space activate the existing UI submit handler.
Left/right adjust a focused slider. Text editing retains its native keys; Tab leaves the
field. Page Up/Page Down/Home/End scroll the focused region. Navigation reveals selected
rows inside a scroll viewport. Disabled controls and invisible CanvasGroups are skipped.
Opening and closing frames cannot submit the same keyboard edge to another menu.

| Screen / actions | Keys and focus owner | Exit / return |
| --- | --- | --- |
| Main: New Game, Continue, Help, Settings, local results, Quit | `PanelScript` + `KeyboardMenuFocus`; disabled Continue skipped | Existing explicit actions; root has no implicit Quit |
| Help, Authors, Donate, legacy Controls, local results, record form | Same owner; text field keeps editing keys | Back button or Escape invokes the existing Back action; retained valid focus on reopen |
| Main settings: music/sound and Back | `SettingsPanelController` installs the same panel policy | Existing Back action or Escape; settings semantics unchanged |
| Pause: Resume, Settings, Exit to Menu | `PauseMenuController` + menu focus | Escape/Resume; existing deferred gameplay-input release |
| Pause settings | Separate menu focus; audio buttons use their existing actions | Escape/Back; parent focus retained |
| Route choice / atlas | `AtlasScreenController` + menu focus; arrows/Tab browse, Enter/Space submit the focused edge | Choice commits only through the existing route action; zero-exit final atlas has no fabricated route or cancel |
| Field Notes: known entries, list and detail regions, Close | `FieldNotesPresenter` + menu focus; N opens; both scroll regions are focusable | N/Escape/Close; returns to book and holds the gameplay gate through the frame |
| Interaction / tool pickup / replacement | Board-owned `InteractionPresenter`; current F/Q/E/Space and per-object action policy is defined above under M7.12; selected action scrolls into view | Free cancellation and delayed interaction-gate release |
| Death: Restart, Menu; post-death Notes | Terminal canvas owns focus; Notes temporarily owns the top context | Explicit existing actions only; terminal focus ends when a run starts |

Focused graphics PlayMode coverage: `PauseMenuTests`, `FieldNotesPresentationTests`,
`AtlasScreenTests`, `ToolPickupPresentationTests`, and
`GameSessionLifecycleTests.KeyboardMenuSceneFocusAndBackArePointerFree` /
`KeyboardTerminalFocusBelongsToVisibleActions`. The scene tests navigate production Menu
and inspect production terminal controls without a pointer; the component tests exercise
disabled/empty controls, nested ownership, pause/resume, scrolling layouts, replacement,
resource preservation and disposal. Saves use isolated temporary directories.
`KeyboardContinueRouteChoiceCannotBeStolenByEmptyTerminalPanel` verifies real Main Continue
at a route checkpoint. Pause disable cases close both views before unlocking gameplay.
Picker scrolling measures actual rendered row/viewport bounds, including wrapped replacement
rows. `PickerRevealsRetainedRowAfterViewportShrinks` renders Game View with an active camera
and shrinks the panel without changing selection; geometry changes reveal the retained row
again, while unchanged geometry does not override manual scrolling.
These are automated keyboard-handler/scene checks, not a claim of human physical-key or
OS-window testing. The complete owner keyboard/visual acceptance remains in M7.17.

## M7.8 Integrated Repair Gate

**Status (2026-10-30):** Technical validation passed; owner visual/audio/live-window
resize verdict **Not run / Pending**. M7.1-M7.7 are independently reviewed fixes, not owner
acceptance of the complete milestone. M4.9 and M6.6 human gates also remain open. No M8
authorization or original screenshot-seed reconstruction follows from these automated checks.

| Report / requirement | Reproduction and owning repair | Automated evidence | Remaining owner check |
| --- | --- | --- | --- |
| First choice follows the first playable day | M7.1 automatic warm-up leg; old checkpoints unchanged | Lifecycle opening/death/retry/Continue cases and integrated real-command opening | Confirm first playable flow and Day readability |
| Flash, white areas, residual board/legend | M7.2 world visibility and full-viewport clear ownership | `BoardViewportClearsOutsideTheGameplayCamera`, `ProductionLayerPixelsStayCleanAcrossResizeAndBoards`; tinted consecutive boards and overlay pixels | Observe real-window transitions without flashes/residue |
| Notes duplicate label / blinking book | M7.3 parented hover hints and stable control visual state | `FieldNotesPresentationTests`, including real busy/hover/control lifetime and portrait bounds | Hover and move repeatedly; inspect book and close hints |
| Step audio and mechanical noise | M7.19 restores full authored audio; M7.22 limits the domain step signal to its emitting turn without changing interaction/tool noise | Infrastructure audio ownership and NoiseTurnTests phase/lifetime/rejection checks | Listen to restored clips and inspect the one-turn footprint |
| Lost Food/Health `+X` | M7.5 applied gains survive accepted-turn replay and free rejection, clear at next accepted replay/boundaries | Infrastructure food/health/rejection tests; integrated actual restore, rejection and food reward feedback | Inspect gain readability through a complete turn |
| Suspected corner entry trap | M7.6 explicit synthetic trap plus retained v2 diagnostic; new v3 bounded real-rule witness | Validator trap/narrow/fallback tests, published 1000-board audit, explicit 10k x2, production Day-4 witness | Smoke clearly labeled synthetic case; original seed/resources/history still missing |
| Board/resource alignment and clipping | M7.7 symmetric viewport, fixed resource frames, shared legend/discovery slot | `ProductionBoardAndResourceHudStayCenteredAndFit`: four aspect ratios, two boards, long gains, glyph/raster/control bounds and durable discovery | Actual OS-window resize and visual inspection at desktop/portrait |
| Combined opening / later board / overlays / Continue | M7.8 regression only, no production expansion | `IntegratedRepairOpeningOverlaysAndContinueStayCoherent`, both animation modes, isolated persistent profile/run | Complete production smoke and explicit Accept or Revise |

The integrated fixture fixes run identity/seed, executes real commands to leave the generated
enemy-free warm-up, checks the first persisted route and Day 2, then executes the real bounded
entry witness with unchanged health. It checks rejected-command cost/sound/feedback, actual
restoration and food gain feedback, distinct food/step cues, repeated Notes/legend use and
production overlay captures. Continue restores the same pinned address and board-entry
checkpoint resources without replaying Day; committed profile knowledge survives. Board
progress remains transient by the existing checkpoint contract. This is not full tactical
completion of every later board. Fact feedback is injected at the recorder boundary, not
represented as an actual pit command. Existing separate mechanics tests execute that command.

Run final gates sequentially with the existing Unity CLI against this exact project, using
external temporary XML/log paths and no second Editor. Inspect each fresh XML for identity,
nonzero execution, zero failures and expected Explicit skip; run the milestone explicitly.

```powershell
unity test D:/Repos/HallowBlaze/HallowBlaze --mode EditMode --output "$env:TEMP/HB-M78-editmode.xml" -- -nographics -logFile "$env:TEMP/HB-M78-editmode.log"
unity test D:/Repos/HallowBlaze/HallowBlaze --mode PlayMode --output "$env:TEMP/HB-M78-playmode.xml" -- -logFile "$env:TEMP/HB-M78-playmode.log"
unity test D:/Repos/HallowBlaze/HallowBlaze --mode EditMode --filter HallowBlaze.Tests.EditMode.BoardGenerationSeedSeriesTests.Milestone10000SeedsHaveNoInvalidBoardsAndRepeatExactly --output "$env:TEMP/HB-M78-10000.xml" -- -nographics -logFile "$env:TEMP/HB-M78-10000.log"
```

For owner smoke, use isolated playtest storage, never reset or overwrite the real profile.
Start from the warm-up, leave via actual commands, choose a route, visit later boards/days,
and repeatedly open/close legend and Notes, including an unacknowledged discovery notice.
Resize the real window between desktop, wide and portrait sizes; inspect all resources,
suffixes, controls and board edges. Listen with sound enabled, disabled and animation off.
Also inspect the clearly labeled synthetic entry case; do not label it screenshot #3.
Record date, build/commit, sizes, observed issues and explicit **Accept** or **Revise**.
Until that evidence exists M7.8 stays Active and M7 is not complete. Automated captures are
render-target evidence, not a substitute owner verdict or a human survey session.

**Actual final automated results (2026-10-30):** Full EditMode passed 1247 tests with zero
failures and the existing Explicit 10k skip; full graphics PlayMode passed 206/206, including
the integrated case in both animation modes. The separately selected milestone passed
10,000 boards twice with zero invalid/fallbacks, unchanged predeclared 1% fallback and
300-second limits, 34.81 / 34.55 seconds and identical fingerprint
`b34eb98ddcd6d17e9451199e8d9fc2c4f2f3b38b4504425efaab810a1c47969b`.
Fresh XML/log evidence is outside the project at
`%TEMP%/HB-M71-resume-20261029/m78-{integrated|editmode|playmode|10000}.{xml|log}`.
Independent read-only review passed the technical candidate on 2026-10-30. This verdict
accepts the test implementation and evidence checkpoint only, not the full M7.8 owner gate.
No human visual/audio verdict, actual OS-window resize, survey response or recovered original
day-four seed is claimed. Those omissions continue to block final M7 acceptance.

## M7.7 Centered Board And Resource HUD

The gameplay viewport and Food/Health group share horizontal center `windowWidth / 2`.
For widths at least 800 px the left and right reservations are both 224 px. Narrower
windows use symmetric 56 px side reservations for the Notes book, plus a 160 px bottom
legend area. All sizes reserve the existing 68 px top equipment band and an 80 px resource
band below gameplay. The camera fits the unchanged authoritative board bounds into the
remaining area; the old authored overscan is not retained during gameplay. Its original
rect/size are restored when the board presentation ends.

The resource group is centered, at most 720 px wide, with 8 px outer padding. Its fixed
64 px content area uses two columns at widths at least 600 px, otherwise two 32 px rows.
Labels retain the prototype font at a fixed size of 14, centered and wrapped, without
viewport-dependent best-fit font scaling. Gain feedback does not resize the frames.
Legend placement excludes the union of the board and resource bounds. No scene/prefab,
grid coordinate, board identity, run value or gain-lifetime change is part of this repair.
Committed discovery feedback uses the legend's free panel rectangle. Opening the informational
legend temporarily obscures feedback without acknowledging or dropping the discovery queue;
closing it or ending the board restores unacknowledged feedback. Notes modal ownership is
unchanged. This shared slot prevents the previous notification from covering the portrait board.

`GameSessionLifecycleTests.ProductionBoardAndResourceHudStayCenteredAndFit` captures the
real scene at 1280x720, 1920x720, 320x480 and 320x640, across two consecutive boards.
It checks the shared center, complete board bounds (at least 160 px), long Int32 totals,
the accumulated `+137438953408` suffix, generated glyph/word/height bounds, nonblank label
pixels, digit-count frame stability and no overlap with tools, Notes or the open legend.
The fixture injects an observation at the production recorder boundary, asserts real isolated
profile persistence and visible feedback, then cycles Notes and legend, resize and board end.
It does not claim to execute a pit command in that layout case; the existing Field Notes
suite separately covers actual pit/axe/Listener presentation and discovery.
Before/after files are outside the project:
`%TEMP%/HB-M77-layout-before-<width>x<height>.png` and
`%TEMP%/HB-M77-layout-after-board<0|1>-<width>x<height>.png`.
The before test failed with a 112 px desktop offset and labels outside portrait screens.
Existing layer tests also cycle Day, Notes and tinted boards with animation on/off.

These are explicitly resized render targets with production layout calls, not a claim
of manual OS-window resizing or owner visual acceptance. Live-window resize and visual/audio
smoke remain required at M7.8. Use the lifecycle CLI command below without `-nographics`.

## M7.2 Presentation Boundaries

The production lifecycle fixture covers the initial Day, consumed-intro Continue, overlay
cancellation, first route choice and scene reload. Graphics cases additionally exercise
1280x720, 320x480 and 320x640 render targets with two distinctly tinted consecutive boards
and animation enabled/disabled. Captures remain outside the project at
`%TEMP%/HB-M72-{Day|Notes|Board}-<width>x<height>.png`.

| State | World | Resource HUD | Board Controls | Field Notes |
| --- | --- | --- | --- | --- |
| Setup / Day | Hidden by the original camera's zero culling mask | Hidden | Hidden | Closed and unavailable |
| Gameplay / legend | Visible | Visible | Visible; legend is informational | Available |
| Notes modal | Behind the opaque Notes canvas | Behind Notes | Legend closed; legend and tool controls hidden | Owns only its modal input block |
| Route choice | Hidden | Hidden | Disposed or hidden | Closed and unavailable |
| Death / terminal | Hidden | Hidden | Disposed or hidden | Available after death with its existing profile lifetime |
| Leaving Main | Scene owns its original mask again | Scene-owned | Disposed | Closed and unavailable |

The original camera previously continued to draw the player during Day and cleared only its
reduced viewport. A scene-owned, no-object full-viewport clear camera now clears the complete
display first using the original camera's authored background color. It does not alter the
board geometry, viewport reservations, save data or gameplay camera color. A magenta previous
frame regression proves that reserved margins are overwritten rather than retaining pixels.
Board boundaries close/dispose overlays and cancel the previous delayed Day callback.

Run the graphics fixture through Unity CLI, without `-nographics`:

```powershell
unity test D:/Repos/HallowBlaze/HallowBlaze --mode PlayMode --filter HallowBlaze.Tests.PlayMode.GameSessionLifecycleTests --output "$env:TEMP/HB-M72-lifecycle.xml" -- -logFile "$env:TEMP/HB-M72-lifecycle.log"
```

Inspect fresh XML identities, nonzero executed counts and failures. These tests reproduce
mechanisms in the production scene; they do not reconstruct the owner's historical frames
or replace the explicit M7.8 owner visual/audio smoke gate.

## M6.6 Curated Landmark Variants

[Protocol, variant/cost matrix and actual evidence](Validation/M6.6.md) separate technical
validation from human evidence. The human gate was accepted by the owner with a limited-sample
exception on 2026-11-12; it is not a scored v1 cohort. Three authored variants solve both outcomes
with and without the axe. Focused coverage includes addressed selection/order independence,
stable golden vectors, old saved selections, checkpoint-before-presentation, failure rollback,
Continue without reroll/extra writes, all outcome branches and the bounded geometric softlock audit.

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.LandmarkTemplateTests;HallowBlaze.Tests.EditMode.LandmarkSolverTests;HallowBlaze.Tests.EditMode.RadioTowerLandmarkTests;HallowBlaze.Tests.EditMode.LandmarkProgressTests' --output "$env:TEMP/HB-M66-domain-current.xml" -- -nographics -logFile "$env:TEMP/HB-M66-domain-current.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.LandmarkProduction --output "$env:TEMP/HB-M66-production-current.xml" -- -logFile "$env:TEMP/HB-M66-production-current.log"
unity test $project --mode EditMode --output "$env:TEMP/HB-M66-editmode-current.xml" -- -nographics -logFile "$env:TEMP/HB-M66-editmode-current.log"
unity test $project --mode PlayMode --output "$env:TEMP/HB-M66-playmode-current.xml" -- -logFile "$env:TEMP/HB-M66-playmode-current.log"
```

Run sequentially against this exact project with no other Editor. Inspect fresh XML for expected
identities, nonzero counts and results. Do not add `-nographics` to the PlayMode capture gate.
On 2026-10-21 the final production group passed **7/7**, full EditMode passed **1237 with zero
failures and the one existing Explicit 10000-seed skip**, and full graphics PlayMode passed
**188/188**. No compile errors were reported. The code suites preceded the authorized removal
of Unity's generated analytics define; only that token and Markdown changed afterward.

All three variants have neutral before and moderator-only gate-after captures at desktop/portrait
sizes, plus a tested explicit exporter for isolated pinned profile/run boundaries. The exporter
does not launch gameplay or redirect the player's storage: follow the protocol's isolation
preflight, use a fresh temporary session per attempt, and never overwrite the real profile.
Captures and automated execution do not count as sessions. The owner authorized direct work and
self-review, not an independent verdict. At technical preparation, M6.6 was Active with no human
participants and M4.9 was Pending. Their later owner-recorded Proceed decisions are summarized
above and do not turn these automated checks into participant evidence.

## M6.5 Bounded Landmark Solver

[LandmarkSolverTests](../Assets/Tests/EditMode/LandmarkSolverTests.cs) checks real-controller
paths, not a second movement or enemy engine. The [model, budgets and measured paths](BoardGeneration.md#m65-bounded-landmark-solver)
define the exact supported scope. Both published outcomes are solved dynamically within
50,000 states / 32 accepted commands / 10 seconds and executed on fresh owners. The supply
outcome is also solved without an axe. Repeated searches compare paths and state counts,
not elapsed time. A minimal authored blocked variant must return exhaustive `NoSolution`;
state, depth and time caps have separate incomplete results.

The fixture covers structural equality across independent snapshots, constant-hash collisions,
causal-field mutation and key immutability, caller isolation before/after construction, retained
Wait/Rest copying without initial replanning, terminal exits, starvation on an exit, invalid
budgets, unsupported equipment and missing enemy catalog. Pickup path execution rebinds to
the exact ground snapshot on the fresh board rather than weakening stale-command validation.

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter HallowBlaze.Tests.EditMode.LandmarkSolverTests --output "$env:TEMP/HB-M65-focused.xml" -- -nographics -logFile "$env:TEMP/HB-M65-focused.log"
unity test $project --mode EditMode --output "$env:TEMP/HB-M65-editmode.xml" -- -nographics -logFile "$env:TEMP/HB-M65-editmode.log"
```

Run sequentially and inspect fresh XML for fixture identities and nonzero passing counts.
Acceptance on 2026-10-21: focused **26/26 Passed**, full EditMode **1225 passed, zero failed,
one pre-existing Explicit 10000-seed milestone skip**. Source compiled without new editor
diagnostics. PlayMode was not rerun: only the offline tool/tests/docs changed, not runtime
composition, scenes, UI or saves. The owner authorized direct replacement of the failed local
attempt followed by validation and self-review; no independent review verdict is claimed.
Run v5/profile v2 and M8.7 Deferred remain unchanged. At the M6.5 closeout M4.9 was Pending
and M6.6 was Planned; the later owner-authorized M6.6 work is recorded above.

## M6.4 Radio Tower

The production [radio tower layout, paths and costs](BoardGeneration.md#radio-tower-landmark)
are validated against actual authored JSON, shared rules and real prefab references.
`RadioTowerLandmarkTests` executes both outcomes, manual/axe supply alternatives, free rejected
movement, two bad-push fallbacks, zombie death and starvation. It rejects malformed pressure
links, ambiguous exit bindings and missing special prefab references; named old-arrival
publication upgrades retain their original addresses/generators. `LandmarkProgressTests`
checks v5 round-trip, v4 migration, corrupt records, reset, atomic selection/arrival rollback
and exactly-once retry without resource replay. Existing persistence suites still cover v1-v4,
isolated corrupt-file backup recovery and unsupported future schemas.

Production PlayMode cases named `BoardRuntimeStartupTests.LandmarkProduction_*` run actual
`GameManager`/`BoardManager` startup, Continue, both resolver exits, selection/run/profile save
failures, duplicate rejection and terminal starvation against isolated temporary storage.
Real prefab/animation captures at 1280x720 and 320x640 check sprite references, missing scripts,
label bounds and nonblank/changed pixels for closed/open gates. Images remain outside the
project at `%TEMP%/HB-M64-<closed|open>-<width>x<height>.png`.

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.RadioTowerLandmarkTests;HallowBlaze.Tests.EditMode.LandmarkProgressTests' --output "$env:TEMP/HB-M64-domain.xml" -- -nographics -logFile "$env:TEMP/HB-M64-domain.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.LandmarkProduction --output "$env:TEMP/HB-M64-production.xml" -- -logFile "$env:TEMP/HB-M64-production.log"
```

Run sequentially and inspect fresh XML identities/counts/results, then full EditMode and
graphics PlayMode for persistence/lifecycle integration changes. The ordinary 1000-seed gate
now covers 44 ordinary segment IDs; the four-board inbound ordinary prefix is explicitly
reported separately from complete ordinary roads. It does not substitute an ordinary layout
for the authored arrival. The existing 10000-seed milestone remains Explicit, not an M6.4 gate.
Run v5/profile v2 are the current persistence versions. There is still no mid-board snapshot.
M6.4 acceptance used owner-authorized self-review, not independent review or human playtest
evidence; it neither closes M4.9 nor implements M6.5's bounded state-search solver.

## M6.3 Plates And Gates

The [plate/gate contract](GameDesignContract.md#141-plate-and-gate-rules) is implemented by
immutable `PressurePlateDefinition`/`GateDefinition` bindings and board-owned snapshots.
Plates use exact walkable non-exit `landmark.plate` terrain; gates use `landmark.gate`
terrain whose runtime walkability equals `GateState.IsOpen`. Published bindings are fixed
for that board; moving or removing the bound terrain is rejected without mutation.

| Rule | Pressure / Open State |
| --- | --- |
| `Actors` | Any actor, including player, Shambler and Listener, presses the plate |
| `Boulders` | Only an authored blocking interactive `landmark.boulder` presses it |
| `ActorsOrBoulders` | Either supported category presses it; items and arbitrary obstacles never count |
| `All` | Every plate sharing the exact link ID must be pressed |
| `Any` | At least one matching plate must be pressed |
| Several gates on one link | Each independently applies its explicitly declared `All`/`Any` rule |
| Actor or boulder leaves | Pressure and every affected gate recompute inside the successful mutation |
| Closing over an existing occupant | No damage, displacement or removal; new entry is blocked |
| Invalid link/content or duplicate binding | Reject composition/publication without changing the run or board |

`PlateGateValidator` rejects null/duplicate/missing/wrong-content bindings, unbound authored
plate/gate terrain and orphan links on either side. Diagnostics use stable IDs; link-only
diagnostics are ordinal. Both composers validate before publishing or planning initial
intents. Legacy descriptors expose link and pressure/combination data; blueprint composition
accepts explicit entity-ID bindings. The ordinary static blueprint validator remains in
force: this card neither proves dynamic puzzle solutions nor activates a production landmark.
M6.4 owns full authored content integration and M6.5 owns dynamic solving.

`TryAdd`, `TryRemove`, `TryMove` and atomic `TryPush` update pressure/gates before returning.
Unchanged pressure/walkability emits no transition, including boulder-to-player handover.
Changed plates precede changed gates in terrain-ID order within each mutation. The turn
layer consumes those committed snapshots once, after the causal effect:

```text
Move: EntityMoved -> [PressurePlateChanged...] -> [GateChanged...] -> [automatic food] -> ActionCostApplied -> [Noise] -> [terminal]
Push: InteractionPerformed -> BoulderPushed -> [PressurePlateChanged...] -> [GateChanged...] -> ActionCostApplied -> Noise -> [terminal]
Enemy: EntityMoved -> [PressurePlateChanged...] -> [GateChanged...] -> [trap/investigation feedback] -> next locked actor
Environment: effects and immediate state recomputation -> remaining plate/gate events -> terminal check -> next planning
```

No extra cost, tool charge, turn, noise or RNG is introduced by a gate transition. A closed
destination turns a retained Shambler move or Listener investigation into `EntityWaited`,
never a replan. Fresh path and noise-emission queries use new walkability immediately;
previously emitted noise footprints stay immutable. Rejected entry preserves Food, HP,
noise/pit lifetimes and event buffers. Starvation retains pressure/gate effects but skips
later phases. Clone copies bindings, immutable snapshots and undelivered transitions into
independent collections.

`PlateGateView` reads the exact event snapshot, even for an intermediate open state when
the final model is already closed. Setup/recovery reads authoritative snapshots instead.
The two visual-only prefabs (`Assets/Prefabs/Tiles/PressurePlate.prefab` and
`Assets/Prefabs/Tiles/Gate.prefab`) have no physics; four bitmap states differ by shape as
well as color. Labels expose stable link, pressure category, combination and open/closed
state with cell-constrained dimensions. The explicit Editor menu
`HallowBlaze/Authoring/Rebuild Plate Gate Views` rebuilds only their sprites/prefabs through
Unity APIs; normal gameplay and test setup never invoke it.

Run sequentially from the active Unity project, with graphics for PlayMode:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.PlateGateTests;HallowBlaze.Tests.EditMode.PlateGatePrefabTests;HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests' --output "$env:TEMP/HB-M63-state.xml" -- -nographics -logFile "$env:TEMP/HB-M63-state.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.PlateGatePresentationTests --output "$env:TEMP/HB-M63-presentation.xml" -- -logFile "$env:TEMP/HB-M63-presentation.log"
```

Coverage includes actor/boulder entry/exit, every category, All/Any and multiple gates,
atomic handover, clone, free rejection, gate closure between enemies, Listener, path/hearing,
environment/terminal ordering, invalid links in both composers, initial pressure, both
animation modes, rapid input, historical snapshots and cancellation recovery. Real-prefab
captures with text bounds/pixel checks at 1280x720 and 320x640 are written outside the project
as `%TEMP%/HB-M63-<closed|open>-<width>x<height>.png`. Require fresh nonzero XML, zero failures,
full EditMode and full graphics PlayMode. Run v4/profile v2 and published generators/scenes
are unchanged. These automated checks do not close the M4.9 human gate.

## M6.2 Boulder Pushing

Only the exact `BoulderPushAction.Definition` (`landmark.boulder`, blocking interactive
obstacle) opts into `push-boulder`. Both runtime composers use the same interaction catalog
and resolver. The old opt-in `push` hook remains target-only for compatibility; it is not
the boulder action. Neither contextual feedback nor axe/shovel strength is a push alternative.
Published generators and scenes do not acquire new placements through this card.

`BoardState.CanPush` is a pure preflight. `TryPush` checks the complete operation before
replacing both immutable snapshots and actor/obstacle indices. The player advances into the
boulder's former cell and the boulder moves exactly one cardinal cell away. No view, physics,
RNG, resource charge or later phase participates in that commit.

| Condition | Result |
| --- | --- |
| Existing player and explicitly supported adjacent cardinal boulder | Eligible for remaining checks |
| Missing participant, wrong layer, diagonal or same-cell target | Reject, unchanged state |
| Destination outside bounds or coordinate overflow | Reject, unchanged state |
| Terrain missing, non-walkable or an exit under the boulder or its destination | Reject, unchanged state |
| Actor or item on the boulder's current cell | Reject; no collision or collection on player advance |
| Any obstacle, actor or item at the destination | Reject; no chain, crushing or automatic collection |
| Both terrain cells walkable non-exits and required layers empty | Commit both positions atomically |
| Walkable authored plate-like terrain | Same occupancy rule; no plate activation or gate behavior before M6.3 |
| Captured target moved/disappeared, or destination became blocked after preview | Reject without cost, noise aging or later phases |
| Picker cancel or repeated confirm without a new selection | No additional command or cost |

The resolver applies the shared ordinary action-cost policy once (currently one Food),
spends no tool charge, and emits the existing interaction noise (strength 4, lifetime 2)
from the advanced player's cell against the new occupancy. Player-phase event order is:

```text
InteractionPerformed -> BoulderPushed -> ActionCostApplied -> Noise -> [PlayerStarved]
```

`BoulderPushedEvent` carries both origins and destinations as one grouped effect, not two
independent moves. Existing pre-command noise/pit aging and terminal handling remain
controller-owned. If nonterminal, locked enemies, environment and next planning run once
in their existing order. A retained enemy step into the moved boulder emits `EntityWaited`
without replanning; a fresh path query immediately reads the new occupancy/player cell.
Starvation retains the committed push but skips later phases. Rejection preserves resources,
entity snapshots, noise lifetimes and enemy opportunities.

The presenter interpolates both registered views with one shared progress value, or snaps
both with animations disabled. Replay cancellation recovers both from committed state;
it does not refund or resolve again. The one-cell `Assets/Prefabs/Tiles/Boulder.prefab`
contains only Transform and SpriteRenderer. Its PNG and metadata are Unity-authored;
`HallowBlaze/Authoring/Rebuild Boulder View` is an explicit opt-in Editor operation, never
normal gameplay or test setup. The domain never infers rules from this sprite or prefab.

Run focused checks sequentially from the active Unity project, with graphics for PlayMode:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.BoulderPushTests;HallowBlaze.Tests.EditMode.BoulderPrefabTests;HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests' --output "$env:TEMP/HB-M62-state.xml" -- -nographics -logFile "$env:TEMP/HB-M62-state.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.BoulderPushPresentationTests --output "$env:TEMP/HB-M62-presentation.xml" -- -logFile "$env:TEMP/HB-M62-presentation.log"
```

Coverage includes all four directions, bounds/overflow, missing/blocked terrain, actors/items,
single-chain rejection, clone ownership, stale/replayed commands, cost/noise/terminal ordering,
immediate path queries, retained enemy blocking, both composers, synchronized animation,
rapid input, independent modal ownership and cancellation recovery. Real-sprite pixel/framing
checks write before/after captures outside the project as
`%TEMP%/HB-M62-push-<before|after>-<width>x<height>.png` at 1280x720 and 320x640.
Require full EditMode and graphics PlayMode plus fresh nonzero XML with zero failures.
Run v4/profile v2 are unchanged; there is no mid-board save or M4.9 human verdict. The M6.2
matrix describes unbound terrain; explicitly bound M6.3 plates/gates now add the transitions
documented above without changing the push's movement, legality or action cost.

## M6.1 Landmark Authoring

The engine-free template loader uses externally supplied `BoardValidationCatalog` definitions;
it never infers traits from names, reads a prefab or mutates the active run/profile. See the
[schema and sanity fixture](BoardGeneration.md#m61-authored-landmark-templates) for fields,
two named goal declarations, the mandatory-tool guarantee and the deferred activation boundary.

Run the focused data and compatibility gate from the active Unity project:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.LandmarkTemplateTests;HallowBlaze.Tests.EditMode.BoardBlueprintTests;HallowBlaze.Tests.EditMode.WorldDefinitionTests' --output "$env:TEMP/HB-M61-structural.xml" -- -nographics -logFile "$env:TEMP/HB-M61-structural.log"
```

Cases compare authored and ordinary blueprints, state export/reconstruction and immutable input
ownership. Invalid schemas/types/casing, duplicate keys/IDs, unresolved content/goals, foreign
placements and configuration drift reject before publication. A mandatory tool must be a concrete,
matching, observable and statically accessible spawn in every allowed variant, without crossing
an exit first. An optional tool-dependent outcome remains legal without a guarantee. This check
does not solve a future dynamic puzzle or claim tactical survival.

The separate fixture world passes graph validation for five edge-based days with eight boards;
the final road has an ordinary entry and a landmark arrival segment. The test uses actual
`RunState` travel and `BoardAddressFactory`, then current run v4 JSON round-trip to reconstruct the
same fixture blueprint/template/variant. The open fixture passes the existing board validator
with two tool-free exits and explicit budgets. Published world/generator content and run/profile
schemas remain unchanged. Named outcomes are declarations, not persisted completion results;
M6.4 owns activation and its compatible outcome-save boundary, M6.5/M6.6 solving and playtests.

Full EditMode protects the shared generation assembly and its unchanged ordinary-board encoding;
graphics PlayMode protects existing runtime composition and gameplay. Require fresh nonzero XML
with zero failures, not only a CLI completion line. No M4.9 human result is inferred from this gate.

## M5.7 Field Notes

The immutable authored registry is `Assets/GameData/Facts/Resources/SystemFacts.json`.
`FactKnowledge` owns observation-to-profile discovery outside Unity/UI, while
`FactDiscoveryRecorder` checkpoints only new facts before releasing feedback. Failed checkpoints
retain pending events for a subsequent observation or explicit commit retry. Profile v2/run v4
are unchanged; pre-existing axe/pit IDs become notes without another discovery notification.

| Stable ID | Required Presented Observation | Title / Text | Icon / Source System |
| --- | --- | --- | --- |
| `AXE_CREATES_LOUD_NOISE` | Actual axe `NoiseEvent` after its footprint/feedback, not manual clearing or preview | **A loud shortcut**: The axe clears soft wood quickly, but its loud noise travels farther than working by hand. | `axe` / Tools / Noise |
| `PIT_TRAPS_SHAMBLER` | Actual `ShamblerTrappedEvent` after pit/hold feedback, not pit creation | **Held by the ground**: A Shambler that steps into a pit waits there until the pit expires. The pit causes no damage. | `pit` / Shovel / Shambler |
| `LISTENER_FOLLOWS_NOISE` | `ListenerInvestigatedEvent` after the preceding actual movement; blocked/expired/losing-initiative Wait emits none | **Following the sound**: The Listener follows a heard noise toward its source. Its announced step stays fixed; a new sound can change the next plan. | `hearing` / Listener / Noise |

These are mechanical observations, not M7.5 tool-source sightings or atlas location knowledge.
The reader displays only profile-owned entries, with a neutral placeholder for a missing
definition and no unknown checklist/count/percentage. Reading or selecting an unknown ID never
discovers anything. The book control (or `N`) opens notes; close/`Escape` releases only their own
input owner after the current frame. Discovery feedback persists until acknowledged, queues later
discoveries and remains readable with animations disabled. It hides behind the open reader and
returns after closing. Death and a new run retain notes; explicit New Game resets them.

Run sequentially from the active project, with a graphics device for the UI gate:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.FactKnowledgeTests;HallowBlaze.Tests.EditMode.PersistenceDtoTests;HallowBlaze.Tests.EditMode.PersistenceStorageTests;HallowBlaze.Tests.EditMode.ListenerTurnTests' --output "$env:TEMP/HB-M57-state.xml" -- -nographics -logFile "$env:TEMP/HB-M57-state.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.FieldNotesPresentationTests --output "$env:TEMP/HB-M57-notes-play.xml" -- -logFile "$env:TEMP/HB-M57-notes-play.log"
```

Tests cover typed triggers, idempotency, unknown/missing projections, isolated checkpoint
failure/retry, pre-Field-Notes v2 saves and round-trip/new-run/death retention. Production
`GameManager`/composer/presenter scenarios cover actual axe/pit/Listener replay versus preview or
unpresented execution, independent interaction/pause ownership, free reading, queued feedback,
animation parity and New Game replacement. Render checks include text bounds, distinct bitmap
icons and nonblank pixels at 1280x720 and 320x480; captures are written outside the project as
`%TEMP%/HB-M57-notes-<width>x<height>.png`. Full EditMode and graphics PlayMode remain required.
Read fresh nonzero XML; CLI completion alone is not PASS. This does not close M4.9's human gate.

## M5.6 Conscious Tool Pickup

Only concrete board-owned tools enter the equipment picker; movement never collects them.
An accepted pickup fills the first free generic slot. With full equipment, opening the comparison
and selecting a slot are free drafts; only confirmed `Replace` submits a complete command.
The old tool remains at the original ground binding with the same ID and charges, without
inheriting the incoming authored source ID. `Leave`, Escape, cancellation, stale choices and
full-slot refusal preserve ground/equipment without cost. Preview/pickup allocates no new ID,
spends no charge and never refills a depleted tool. O-003 automatic food remains reward-before-cost.

Run focused verification sequentially from the active Unity project root:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.ToolPickupTests;HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests' --output "$env:TEMP/HB-M56-domain.xml" -- -nographics -logFile "$env:TEMP/HB-M56-domain.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.ToolPickupPresentationTests --output "$env:TEMP/HB-M56-view.xml" -- -logFile "$env:TEMP/HB-M56-view.log"
```

Domain cases cover first-free and full-slot transfer, exact source/instance identity, stale and
round-trip replay, duplicate/unallocated/already-equipped bindings, invalid targets, clone,
depleted tools, single noise/cost, authored traits, isolated run save round-trip and unchanged
automatic food. Composition covers both legacy descriptors and explicit blueprint/source bindings.
PlayMode uses the production picker/coordinator and checks comparisons, independent input blocks,
free cancellation/Leave, rapid confirmation, stale replacement, animation parity and actual scene
unload followed by save/reload and HUD recomposition. Pixel checks render current ground/equipment
labels at 960x540 and 320x640, writing `%TEMP%/HB-M56-exchange-<width>x<height>.png` outside the project.
These captures cover the ground/HUD, not the IMGUI modal itself; modal labels and behavior are
checked through the real picker. Full EditMode and graphics-enabled PlayMode remain regression gates.
Require fresh nonzero XML with zero failures, not only a CLI completion message.

Run schema v4 and profile schema v2 are unchanged. Ground instances remain transient board state;
no mid-board save system, source knowledge, consumable modal, bag/pockets or generic discard/drop
is implemented here. This automated gate does not replace M4.9 human prediction/readability evidence.

## M5.5 Shovel

Marked `legacy.buried-food` caches require three manual actions or one shovel use. Completion
creates one concrete `shovel.cache-ration` item with a source entity and stable board-local
instance ID before the pre-M9 compatibility adapter collects it. Food +10 precedes action cost;
overflow rejects before work, reveal or charge mutation. The same reward can remain ground
state without changing its identity when immediate transfer is disabled.

Only explicitly authored `LegacyBoardContentKind.DiggableGround` / `shovel.diggable` terrain
supports pits. Published generator configurations do not place this new content automatically.
A fresh visible pit retains four subsequent accepted commands; pre-command pits age before
enemy execution, never on rejection. Actual Shambler entry holds it until expiry without damage.
An already announced Wait still executes when the pit expires. Player and Listener movement
remain unaffected, so the exit never requires a shovel. Creation alone grants no knowledge;
only ordered presentation of `ShamblerTrappedEvent` records `PIT_TRAPS_SHAMBLER`.

Run focused checks sequentially against the active project:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.ShovelTests;HallowBlaze.Tests.EditMode.BoardStateTests;HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests' --output "$env:TEMP/HB-M55-domain.xml" -- -nographics -logFile "$env:TEMP/HB-M55-domain.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.ShovelPresentationTests --output "$env:TEMP/HB-M55-view.xml" -- -logFile "$env:TEMP/HB-M55-view.log"
```

The graphics gate exercises both cache routes and animation modes, visible work/lifetime/charge
labels, ordered observation, isolated profile/run round-trips and reset. Pixel-checked real-sprite
captures are written outside the project as `%TEMP%/HB-M55-cache.png` and `%TEMP%/HB-M55-pit.png`.
Full EditMode and graphics PlayMode also protect the existing axe, Listener, picker and lifecycle
paths. Require fresh nonzero XML with zero failures. These automated checks do not close M4.9's
human prediction/readability gate. Pits and uncollected cache rewards remain transient board state;
run schema v4 and profile schema v2 are unchanged.

## M4.8 Listener

**Rule:** The Listener remembers the latest noise audible at emission and takes the announced
shortest-path step toward its fixed source while that signal is active; otherwise it waits.

The [accepted rule](GameDesignContract.md#1132-accepted-listener-rule---m48) specifies event-time
hearing, emission-ID tie-breaking, lifetime and blocked-step semantics. Memory belongs to
`BoardState`, not a view or a save DTO. Source actors need not remain present. Planning is read-only;
new noise cannot replace a locked opportunity. Investigation is not an unannounced attack, including
when a player occupies its next cell. No player knowledge, perception RNG or hidden alert state is used.

| Example | Announced / actual outcome |
| --- | --- |
| No audible noise, even next to the player | Target-free Wait; no pursuit or attack |
| Older loud event followed by a quieter audible event | Higher emission ID becomes the remembered source |
| New event is outside the Listener's footprint | Previous heard target remains unchanged |
| Listener moves into an older footprint after emission | No retroactive hearing |
| Equal shortest routes toward a source | North, East, West, South first-step priority |
| New noise after an investigation was announced | Execute the old fixed step; new source controls next planning |
| Source actor leaves or is removed | Keep the original source cell while the event is active |
| Signal expires before execution or step becomes occupied/impassable | Consume the opportunity as Wait, without replanning |
| Latest signal expires while an older event remains active | Forget the target; never revive the older event |
| Several actors claim one destination | Ascending actor ID executes first; later actors see live occupancy |
| Player command is rejected, or terminates before enemy phase | Do not consume or replace the retained intent |

The production runtime accepts explicit `LegacyBoardContentKind.Listener` descriptors without a
damage variant, producing stable `enemy.listener` actors and initial Wait intents. `Enemy1` and
`Enemy2` remain Shamblers; published ordinary/legacy generation configurations are unchanged.
The intent display publishes both archetypes in the same actor-ID order. An investigation shows
a magnifier at the immediate step and a linked diamond at the heard source. Both remain frozen
until replay/recovery completes; expiration and board lifetime boundaries clear them normally.

Run focused verification from the Unity project root:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter 'HallowBlaze.Tests.EditMode.(ListenerNoiseMemoryTests|ListenerTests|ListenerTurnTests)' --output "$env:TEMP/HB-M48-domain.xml" -- -nographics -logFile "$env:TEMP/HB-M48-domain.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.ListenerPresentationTests --output "$env:TEMP/HB-M48-view.xml" -- -logFile "$env:TEMP/HB-M48-view.log"
```

The PlayMode scenario uses the real composer, controller and event presenter: an adjacent
interaction emits noise, the initial Listener Wait executes, Investigate is shown before input,
and the player then leaves while the Listener moves to the exact previously announced step.
Both animation modes check source/step markers, rejection stability, resource costs, expiration
and disposal. Full EditMode and graphics-enabled PlayMode remain regression gates for Shambler
paths/cadence/attacks, mixed initiative and presentation. Keep fresh XML/log output outside the
project. M4.9 human prediction/playtests and M8.7 portable replay are not claimed by these tests.

## M4.7 Domain Noise

Propagation rule: emission freezes a board-local immutable `BoardNoise` footprint. The source
is always audible; each orthogonal step costs one strength point, including detours. A reached
cell requires existing walkable terrain and no impassable obstacle. Missing/non-walkable ground
and impassable obstacles are excluded and stop that path; walkable obstacles, actors and items
do not block. A breadth-first search finds every cell within the inclusive path budget, with
coordinate-sorted output and no random hearing roll. Later terrain changes never recompute
that event's footprint. `NoiseEvent.Noise`, the active `BoardState` snapshots and debug display
share these immutable cells; future Listener code must use `IsAudible`, not a new distance rule.

`ActionNoiseProfile` is immutable configuration. The production prototype uses movement strength
**2**, interaction strength **4**, and lifetime **2**. Movement emits at its resulting cell;
interaction emits at the actor's cell. Wait is silent, and zero in either configured strength
suppresses that action's emission. Standalone `TurnResolver` defaults remain silent unless
configured. These prototype values are not axe balance or Listener behavior.

After an accepted player phase, `TurnController` ages only noise present before that command,
before executing locked enemy intents and planning the next batch. Newly emitted noise retains
its full lifetime. Thus lifetime 2 survives the emitting command and one subsequent accepted
command, then expires on the next accepted command. Rejection and blocked input do not age or
emit noise and do not change costs. An accepted terminal action still emits before the terminal
event. Old event/snapshot values remain immutable while active state receives aged replacements.
Clone copies the emission sequence and owns independent collections; each fresh board starts
empty. Noise is not added to save DTOs or carried to another board.

The board-owned debug view draws a thin outline at every audible cell plus `S<strength>` and
`T<remaining>` at the source. It reads snapshots only, without gameplay mutation or audio, and
is refreshed at noise replay, recovery and command completion (including silent Wait). Terminal,
replacement and disposal close its lifetime. Existing scenes, prefabs and audio assets are unchanged.

Run focused gates from the Unity project root, with one Unity process at a time:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter HallowBlaze.Tests.EditMode.BoardNoiseTests --output "$env:TEMP/HB-M47-model.xml" -- -nographics -logFile "$env:TEMP/HB-M47-model.log"
unity test $project --mode EditMode --filter HallowBlaze.Tests.EditMode.NoiseTurnTests --output "$env:TEMP/HB-M47-turns.xml" -- -nographics -logFile "$env:TEMP/HB-M47-turns.log"
unity test $project --mode PlayMode --filter HallowBlaze.Tests.PlayMode.NoisePresentationTests --output "$env:TEMP/HB-M47-view.xml" -- -logFile "$env:TEMP/HB-M47-view.log"
```

The visual gate needs graphics, so do **not** add `-nographics` to its command. It compares
displayed cells with hearing queries, exercises production replay/Wait/disposal, and renders
strengths **1 / 3 / 5** side by side. Pixel checks require a nonempty image in every panel. The
test output prints `%TEMP%/HB-M47-visual-<unique-id>/noise-strengths-1-3-5.png`; this screenshot is
external evidence, not a source asset. Full EditMode and graphics-enabled PlayMode also guard
the existing command gate, resource costs, intent execution, animation parity and terminal flow.
Require a fresh nonzero passed XML report with the expected test identity, not only CLI success.

## M4.6 Generation Gates

Current generation automation uses Unity CLI against the active project, not the old
M0.7 paths below. Follow `AGENTS.md` and the `unity-validate` skill for Editor connection
diagnosis. Use one Unity process at a time; no package or Editor-version change is needed.

From the Unity project root, run the default daily 1,000-board gate:

```powershell
$project = (Get-Location).Path
unity test $project --mode EditMode --filter HallowBlaze.Tests.EditMode.BoardGenerationSeedSeriesTests.Daily1000SeedsHaveNoInvalidBoardsAndRepeatExactly --output "$env:TEMP/HB-M46-daily.xml" -- -nographics -logFile "$env:TEMP/HB-M46-daily.log"
```

Run the explicitly selected 10,000-board gate before a generation milestone:

```powershell
unity test $project --mode EditMode --filter HallowBlaze.Tests.EditMode.BoardGenerationSeedSeriesTests.Milestone10000SeedsHaveNoInvalidBoardsAndRepeatExactly --output "$env:TEMP/HB-M46-milestone.xml" -- -nographics -logFile "$env:TEMP/HB-M46-milestone.log"
```

Both tests generate the entire series twice, compare deterministic summaries and hashes,
and persist both runtime measurements outside the project. Thresholds are fixed in the
test before execution: **0 invalid boards, 0 statically unreachable exits, at most 1%
fallbacks**, and **60 seconds / 300 seconds per daily / milestone pass**, respectively.
The daily gate runs in the ordinary EditMode suite. The milestone gate is NUnit `Explicit`
and must have its own fresh nonzero passed result; an expected skip in a full-suite run
does not satisfy milestone acceptance.

For focused verification of the measurement/failure recorder, use the fixture filter
`HallowBlaze.Tests.EditMode.SeedSeriesHarnessTests`. It tests known histograms and population
variance, independent repeated runs/culture, corrupt configs, threshold and timeout failures,
complete versus partial route totals, authored resource bands and fixed sources. Expected
negative-control reports contain deliberately invalid cases; they are not production failures.

The tests print external `%TEMP%/HB-M46-<unique-id>` directories. Each contains:

- `summary.json`: runtime, deterministic fingerprint, all histograms, counts, segment supply,
  whole-traversal edge totals/variance, builder selection and rejection-code counts;
- `failures.json`: every rejected or unexecuted case, including full address/seed/configuration,
  root seed, exact requirements, fixture/segment identifiers, reasons and attempt history.

Require a fresh Unity XML report with the expected test identity, executed count greater
than zero and no failures. Keep reports outside the project; do not commit generated JSON,
XML or logs. There is no player profile, save or external-service access in these tests.
For measured results, fixture coverage and limits, see
[M4.6 seed series](BoardGeneration.md#m46-seed-series-and-measurements).

## M0.7

Projekt używa Unity `6000.3.21f1` i Unity Test Framework `1.6.0`.

Zestawy testów:

- `Assets/Tests/EditMode/HallowBlaze.Tests.EditMode.asmdef`
- `Assets/Tests/PlayMode/HallowBlaze.Tests.PlayMode.asmdef`

Oba zestawy są oznaczone jako Unity Test Assemblies. EditMode działa w Edytorze; PlayMode może działać w Edytorze i w celu testowym Playera.

Test Runner może wyświetlać ten sam zestaw testów w więcej niż jednym widoku platformy. Standardowy NUnit `[Test]` może być wyświetlany w drzewie PlayMode oraz EditMode; nazwa zestawu identyfikuje jego właściciela. Widok Playera to osobny cel wykonania, nie osobna kopia testów.

## Unity Test Runner

Uruchamiaj każdą platformę testową w osobnym procesie Unity. Nie uruchamiaj dwóch instancji Unity dla tego projektu jednocześnie.

Po każdej komendzie trzeba sprawdzić `$LASTEXITCODE` i nie uruchamiać następnej instancji, zanim poprzednia się zakończy.

Z katalogu głównego repozytorium:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Unity.exe'
$project = 'E:\Repos\HallowBlaze\HallowBlaze'
& $unity -batchmode -nographics -projectPath $project -runTests -testPlatform editmode -testResults "$project\Temp\TestResults\M0.7-EditMode.xml" -logFile "$project\Temp\TestResults\M0.7-EditMode.log"
```

```powershell
& $unity -batchmode -nographics -projectPath $project -runTests -testPlatform playmode -testResults "$project\Temp\TestResults\M0.7-PlayMode.xml" -logFile "$project\Temp\TestResults\M0.7-PlayMode.log"
```

Dla filtrowanych testów infrastruktury użyj:
```powershell
& $unity -batchmode -nographics -projectPath $project -runTests -testPlatform editmode -testResults "$project\Temp\TestResults\M0.7-EditModeInfrastructure.xml" -logFile "$project\Temp\TestResults\M0.7-EditModeInfrastructure.log" -testFilter "HallowBlaze.Tests.EditMode.EditModeInfrastructureTests.EditModeAssemblyLoads"
```

```powershell
& $unity -batchmode -nographics -projectPath $project -runTests -testPlatform playmode -testResults "$project\Temp\TestResults\M0.7-PlayModeInfrastructure.xml" -logFile "$project\Temp\TestResults\M0.7-PlayModeInfrastructure.log" -testFilter "HallowBlaze.Tests.PlayMode.PlayModeInfrastructureTests.PlayModeAssemblyLoads"
```

## Build Playera dla M0.7

```powershell
& $unity -batchmode -nographics -projectPath $project -buildWindows64Player "$project\Build\M0.7Validation\HallowBlaze.exe" -logFile "$project\Temp\TestResults\M0.7-PlayerBuild.log" -quit
```

## Ścieżki logów i XML dla M0.7

- Log EditMode: `Temp/TestResults/M0.7-EditMode.log`
- XML EditMode: `Temp/TestResults/M0.7-EditMode.xml`
- Log PlayMode: `Temp/TestResults/M0.7-PlayMode.log`
- XML PlayMode: `Temp/TestResults/M0.7-PlayMode.xml`
- Log infrastruktury PlayMode: `Temp/TestResults/M0.7-PlayModeInfrastructure.log`
- XML infrastruktury PlayMode: `Temp/TestResults/M0.7-PlayModeInfrastructure.xml`
- Log infrastruktury EditMode: `Temp/TestResults/M0.7-EditModeInfrastructure.log`
- XML infrastruktury EditMode: `Temp/TestResults/M0.7-EditModeInfrastructure.xml`
- Log Playera: `Temp/TestResults/M0.7-PlayerBuild.log`
- Wykonanie: `Build/M0.7Validation/HallowBlaze.exe`

## Sprawdzenie buildu

```powershell
$LASTEXITCODE # Oczekiwany: 0
Get-ChildItem -Path "$project\Build\M0.7Validation" -Recurse -File | Measure-Object # Oczekiwany: liczba wszystkich plików builda > 0
Get-ChildItem -Path "$project\Build\M0.7Validation" -Recurse -File -Filter "HallowBlaze.Tests*.dll" | Measure-Object # Oczekiwany: count HallowBlaze.Tests*.dll = 0
```
