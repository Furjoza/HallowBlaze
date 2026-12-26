# Board generation data contract

M4.2 defines initial data, M4.3 adds an independent ordinary-board validator, and M4.4
connects a single-candidate model-first generator to production presentation. The engine-free
`HallowBlaze.Core.Generation` assembly uses board primitives/state, addressed PCG32 RNG,
stable travel identity, and the existing turn contracts and Shambler planner. M4.5 adds
bounded retries, authored fallbacks and recovery diagnostics under generation version 2.
M4.6 adds test-only daily/milestone seed sweeps and detached aggregate diagnostics.
This remains the first ordinary family, not final balance.

## M7.15 Fixed-Value Food

M7.15 introduced `ordinary.board.v1/4`. The existing item-count budgets
remain unchanged: normal 2-5, opening 3-4/2-3/1-2. The catalog selects food identity, never
a random reward: berries +5, food +10, carrot +15, soda +20, as documented in
[GameDesignContract.md](GameDesignContract.md#261-current-fixed-food-rewards).
The original prefabs supply artwork, not gameplay rewards. Automatic collection resolves
once before the central action cost and uses the existing gain feedback.

Saved versions 1-3 retain their original allowed IDs, seeded layouts and rewards. Imported
legacy-RNG runs remain legacy/1. All versions 3-4 retain the bounded entry-safety witness.
No save schema or world topology changes are involved.

## M7.16 Medical Supply

M7.16 published `ordinary.board.v1/5`, adding the separate `medical`
family with 0-1 `legacy.aid` kits per board. The existing AidKit prefab is used only for
presentation. A kit is not Food and movement cannot apply it; conscious use follows
[the current medical contract](GameDesignContract.md#262-current-first-aid-use).
Food item counts/rewards, obstacle pressure and enemy rules are unchanged.

Versions 1-4 retain their original allowed content and deterministic layouts. Version 5
keeps the entry-safety validator and retry/fallback gates. Zero supply remains legal;
the new family is not a mandatory route resource or an inventory unlock.

## M7.22 Guarded Berries

M7.22 published `ordinary.board.v1/6`. Each `ordinary.berries` item is placed
on a distinct existing blocking `legacy.wall` bush with an approach from reachable ground.
The obstacle count, reserved path and Food count/reward bands are unchanged. The current
manual/axe clearing rules remove the bush; only subsequent entry collects the fixed +5 Food.
The independent validator rejects unguarded or inaccessible berries in candidates and fallbacks.
Saved versions 1-5 retain their exact layout algorithms, addresses and seeds; version 6 uses
its own addressed stream. The graph, landmark version and save schema are unchanged.

## M5.12 Ordinary Ground Stones

New ordinary segments publish `ordinary.board.v1/7`. The existing catalog registers
`consumable.stone` on the Item layer with resource family `stones`, no Food reward and a
separate inclusive count band of `0..2`. Each spawn is one stone; carried piles still hold
`1..5`. The generic resource loop chooses reachable, walkable, unoccupied cells and supplies
the existing stable entity/item IDs and initial manifest. There is no second loot generator.
Zero-count families remain absent from the sparse initial manifest. Both authored fallback
topologies honor positive requested stone minima without replacing food or medicine.

Food bands remain normal `2..5` and Day-1 opening `3..4` / `2..3` / `1..2`; medical supply
remains `0..1`. Existing fixed rewards, guarded berries, enemy rules, entry-safety validation
and mandatory tool-free routes are unchanged. Stone supply is optional, not exit admission.

`BoardManager` creates a sprite-only pebble sized to `0.3` world units from the existing
build-included boulder artwork, without instantiating the boulder or its colliders/scripts.
The normal ground binding assigns quantity one and the existing run/board-local identity.
Collection uses the sole conscious pickup/coordinator flow, not automatic rewards or grants.

The world publishes version 7 only for new ordinary legs. Address compatibility retains saved
ordinary versions `1..6` and the former single-board opening, while imported legacy RNG keeps
`legacy.board.v1/1`. Continue and new-board materialization do not refill carried stacks.
No world topology, landmark version, save schema, checkpoint or player-profile reset changes.

## M7.6 Bounded Entry Safety

The original day-four screenshot has no recovered run address, initial resources or command
history. It is not an exact reproduction. An authored corner with enemies at `(2,0)` and
`(2,1)`, player `(0,0)`, and a wall at `(0,2)` passes the old first-command check but has no
surviving four-command escape at 10 HP / 20 Food. A separate deterministic production-v2
diagnostic was found at `series-run-188`, root seed `94`, `leg.1`,
`road.west-grove-ridge`, `segment.west-grove-ridge.stretch`, Day 9, board seed `2125458236`.
It fails the declared four-command criterion, not a proof that all later solutions fail.
Neither fixture is represented as the owner's lost run or an unsafe real player save.

`ordinary.board.v1/3` requires a witness through the real `TurnController`, `TurnResolver`
and initial locked Shambler plans/cadence. At most four accepted Move/Wait commands must
reach Manhattan distance three from the spawn or a surviving exit. Production validation
uses one HP and five Food: the witness cannot rely on tanking damage, optional tools or
mandatory food. Initial terrain, actors, automatic food and accepted/rejected costs are
the actual rule inputs. Rejected commands do not consume a turn or create search edges.
The deterministic depth-first tree has at most 780 controller calls; there is no timeout
that can be confused with a proof of safety. No witness means `EntryEscapeHorizon`
rejection, not a whole-board `NoSolution` result. This conservative horizon can reject
otherwise survivable longer openings; it does not promise survival after arbitrary choices,
below five starting Food, on subsequent turns, or through the campaign.

The existing eight-attempt/two-fallback pipeline validates each candidate and fallback with
the same versioned rule. The safety check copies state, does not share gameplay/cosmetic RNG,
and cannot alter the input blueprint, saved address or run. EditMode accepts the synthetic
narrow surviving fixture. PlayMode executes a separate production Day-4 witness with
view/model and retained-intent parity.

M7.6 published ordinary version 3. Saved ordinary versions 1/2 retain their own address,
seed, selection algorithm and initial plans against the newer publication; imported legacy
RNG also retains legacy version 1 on future ordinary legs. Landmark generation is unchanged.
No save/profile format changes, resets or silent repairs of old pinned boards are performed.
Any requested treatment of a recovered unsafe real save requires a separate owner decision.

The predeclared milestone gate was 10,000 boards twice, zero invalid boards, at most 1%
fallbacks and 300 seconds per pass. Both passes had zero invalid boards and zero fallbacks,
in 34.18 / 33.64 seconds, with identical fingerprint
`b34eb98ddcd6d17e9451199e8d9fc2c4f2f3b38b4504425efaab810a1c47969b`.
The focused synthetic retry/fallback test separately forces safety rejection and checks the
same selected safe fallback twice. Owner smoke of the synthetic case remains open at M7.8.

## Ownership and construction

- `BoardBlueprint` is an immutable initial ordinary 8x8 board with inclusive coordinates
  `0..7` on each axis. Its full `BoardAddress` carries run, leg, directed edge, stable
  segment, day, configuration identity/version, and board seed.
- `BoardGenerationConfig` is a detached immutable description of generation targets
  and allowed content. Its ID/version must match the address.
- `Entities` contains the initial terrain, obstacle, item, and actor layer entries,
  including their spawn positions. Immutable existing entity definitions are reused.
- `Start` is derived from exactly one player actor. `Exits` is the sorted set of
  positions marked by `IsExit`; it cannot contain duplicates or overlap the start.
  The legacy terrain/item pair at one exit position denotes one logical exit and both
  entities remain in the blueprint. Same-layer occupancy conflicts are always rejected.
- `CreateState()` builds an independent mutable `BoardState`. Subsequent moves, removals,
  and pickups cannot alter the initial blueprint, its fingerprint, or its resource counts.
  Generic spawn metadata remains on the blueprint; `BoardState` does not gain inventory,
  profile knowledge, or a second travel owner.

Construction rejects null inputs, unsupported bounds, duplicate entity IDs, layer-cell
conflicts, missing/duplicate player actors, missing exits, start/exit overlap, invalid
item bindings, and mismatched configuration identity. It deliberately does not prove
reachability, tactical fairness, catalog resolution, or compliance with budget targets.
M4.3 validates static reachability, catalogs, budgets, and the supported opening rules;
M4.4 generates and presents only a validated blueprint. Construction and raw-candidate validation
share one structural rule implementation rather than competing checks.

## M6.1 Authored Landmark Templates

`HallowBlaze.Core.Generation.Landmarks` adds an engine-free authoring path over the same
`BoardBlueprint` and `BoardState`. It does not invoke the ordinary generator, add a second
occupancy model, resolve puzzle goals, or grant rewards. M6.1 supports the existing 8x8 bounds;
larger authored boards are not silently squeezed into this format.

`LandmarkTemplateJson.Deserialize(json, catalog)` reads schema v1 against an externally supplied
`BoardValidationCatalog`. It returns an immutable `LandmarkTemplate` with a stable template ID,
positive content version, explicit generation configuration, at least one named variant and at
least two named outcomes, including a mandatory goal. It rejects duplicate/unknown fields,
incorrect field casing, scalar coercion, unsupported schemas, duplicate IDs, invalid layer/content
references, inconsistent item/family/source bindings, invalid board structure and missing goals.
Malformed input fails before publication; it is not repaired or replaced by ordinary generation.
JSON errors identify their field path; layout/goal errors include template and variant identity.

### Authoring Schema

The complete loadable example is [sanity-template.json](../Assets/GameData/Landmarks/sanity-template.json).
Every field below is required unless marked optional. Integers are Int32; IDs/names must be
nonblank strings without surrounding whitespace. Lists are explicit, including empty item or
resource-budget lists. Property names, layer names and textual identities are case-sensitive.

| Object | Fields | Contract |
| --- | --- | --- |
| Root | `schemaVersion`, `templateId`, `templateVersion`, `configuration`, `variants`, `outcomes` | Authoring schema 1; template identity is independent of any world node or segment. |
| Configuration | `id`, `version`, `pathLength`, `branchPoints`, `obstacleCount`, `enemyCount`, `maximumConcurrentThreats`, `minimumSafeStartMoves`, `allowedContentIds`, `resourceBudgets` | Existing `BoardGenerationConfig` contract; each range has integer `minimum`/`maximum`. Configuration ID/version must match the eventual `BoardAddress`. |
| Resource budget | `resourceFamilyId`, `itemCount` | Known family and the existing inclusive item-count range, not resource restoration amounts. |
| Variant | `id`, `entities`, `items`; optional `plates`, `gates` | Distinct stable ID; explicit detached layout and terrain-ID link bindings. No rotation, random selection or procedural puzzle creation is inferred. |
| Entity | `id`, `layer`, `contentId`, `x`, `y` | Board-local entity ID and exact existing catalog definition for `Terrain`, `Obstacle`, `Item` or `Actor`; no serialized traits, prefab or Unity ID. |
| Item | `instanceId`, `entityId`, `itemDefinitionId`, `resourceFamilyId`, `initiallyObservable`; optional nullable `sourceId` | Same generic spawn/binding rules as ordinary blueprints. A fixed source must resolve to this definition. |
| Outcome | `id`, `name`, `exitEntityId`, `optional`; optional nullable `requiredToolDefinitionId`, `guaranteedToolInstanceId` | Names a result and a distinct walkable terrain-exit marker present in every variant. It is not a solution script or an automatic reward grant. |

All public collections are read-only snapshots. Variant/outcome keys, rather than array indices,
identify content; the blueprint normalizes entity/item order. Repeated construction with the
same inputs is deterministic and does not consume gameplay or cosmetic RNG. Blueprint hashing
retains every address field and is still the existing comparison encoding, not portable replay.

### Goals And Tool Guarantees

An optional outcome may declare a required tool without promising it. A mandatory outcome may
not depend on random loot: a declared tool requirement must identify one concrete initial
`BoardItemSpawn` by `guaranteedToolInstanceId` in **every** permitted variant. Its definition must
match the requirement, resolve to the `tools` family, be allowed and initially observable. Its
cell must be statically reachable from the start without a tool, blocking obstacle or prior exit.
Merely naming a tool, claiming a source, or putting it behind its own exit is not a guarantee.
This static check ignores actor pressure and is not proof of tactical survival or puzzle solvability.

Structural template validation uses the existing blueprint rules. It does not prove target-budget
compliance or dynamically solve gates, boulders and plates. The open sanity fixture also passes
the ordinary `BoardValidator`, including tool-free exit reachability and its explicit budgets.
M6.2/M6.3 own mechanical rules; M6.4 owns meaningful costs/rewards and executed outcomes;
M6.5/M6.6 own solving and curated variants. The two sanity declarations are:

| Outcome ID | Working name | Terrain goal | Requirement |
| --- | --- | --- | --- |
| `arrival.safe` | Safe arrival | Entity `2`, cell `(6,6)` | Mandatory, tool-free |
| `arrival.alternate` | Alternate arrival | Entity `3`, cell `(6,1)` | Optional, tool-free |

These are plumbing examples, not two validated final puzzle solutions or accepted balance.

### Segment Assignment And Compatibility

[sanity-world.json](../Assets/GameData/Landmarks/sanity-world.json) is a separate authoring fixture,
not a replacement for the published prototype world. Its five directed roads contain eight boards
in total. The fifth inbound road contains an ordinary entry segment and final landmark segment
`segment.sanity.day5.arrival`; the destination already has `placeKind: landmark`.

[sanity-placement.json](../Assets/GameData/Landmarks/sanity-placement.json) uses authoring schema 1
with required `worldDefinitionId`, `worldVersion`, `segmentId`, `templateId`, `templateVersion`
and `variantId`. `DeserializePlacement(json, world, template)` validates both publication versions,
an existing source and landmark destination, final inbound segment, matching generation
configuration and a permitted variant. Node IDs, ordinal positions and `day % 5` never route to a
landmark. The assignment does not add an extra day or mark arrival before the final board ends.

`placement.CreateBoard(actualAddress)` rejects a different edge/segment/configuration and returns
`LandmarkBoard`: template ID/version, variant ID and the ordinary blueprint with the exact full
address. `LandmarkBoard.CreateState()` builds independent runtime state with explicit pressure
links; `Blueprint.CreateState()` alone does not install those bindings. M6.4 connects the actual
resolved exit to a named persistent result for the production template described below.

M6.1 adds no run/profile DTO fields, migration, reset or mid-board save. Existing run v4 travel
data round-trips the fixture's active segment/configuration/seed and reconstructs the same board
against the same frozen placement. M6.4 adds compatible run v5 selection/outcome fields as
described below; M6.6 pins new random selections and reuses them on load.
Do not change a published mapping/layout under the same generation contract. The authoring
fixture is not registered with `GameManager`, the scene bootstrap or ordinary fallback selection.

## Radio Tower Landmark

M6.4 initially published one authored `landmark.radio-tower` template, content version `1`, variant `base`:
[layout](../Assets/GameData/Landmarks/radio-tower-template.json) and
[assignment](../Assets/GameData/Landmarks/radio-tower-placement.json).
It replaces only `segment.ridge-radio-tower.arrival`, the fifth and final board of
`road.ridge-radio-tower` in `world-1/1`. The four inbound approach boards remain ordinary v2;
all intended atlas routes reach this edge on day five. No day/modulo test or extra travel day
selects the landmark. The earlier sanity fixture remains separate.

M6.6 adds `east-guard` and `north-push` without changing the old `base` object or saved
selection contract. The diagram and original route table below describe `base`; the
[current variant matrix and pending human gate](Validation/M6.6.md) cover all three layouts.

### Layout

Coordinates use the same lower-left grid origin as commands. `#` is absent/nonwalkable terrain,
not a destructible obstacle. Entity IDs and content are explicit in the template, not inferred
from this diagram.

```text
     x 0 1 2 3 4 5 6 7
  y
  7    # # # # # # # #
  6    # . . X # # # #
  5    # . . . # R Y #
  4    # . . . G W . #
  3    # . B A # # Z #
  2    # . . . # # # #
  1    # P T # # # # #
  0    # # # # # # # #
```

| Marker | Content / Meaning |
| --- | --- |
| `P` | Player `(1,1)`, entity `1` |
| `B` | Shared pushable `landmark.boulder`, entity `10` |
| `A` | Plate entity `127`, link `A`, `Boulders` pressure only |
| `G` | Gate entity `136`, link `A`, `All`; initially closed |
| `W` | Shared clearable `legacy.wall`, entity `11`; three manual actions or one axe use |
| `Z` | Shared `ordinary.shambler.10`, entity `2`, retained intent and alternating rest |
| `T` | Optional `axe.basic`, spawn `radio-tower.axe`, source `source.radio-tower.axe` |
| `R` | Ration entity `21`, spawn `radio-tower.rations`, definition `landmark.radio-tower.rations`, source `source.radio-tower.rations` |
| `X` | Mandatory `tower.arrival`, terrain exit `151` at `(3,6)` |
| `Y` | Optional `tower.supplies`, terrain exit `146` at `(6,5)` |

### Routes And Costs

The exact test notation is `N/E/W/S` for cardinal moves, `P` for the adjacent boulder interaction,
`C` for one manual clearing action, `T` for conscious axe pickup, and `A` for axe use on the wall.
These are ordinary commands submitted to the same `TurnController`, including live zombie phases.
They are developer documentation, not a separate in-game input language.

| Result / Route | Command Sequence | Accepted Actions / Food Cost | Charges | Concrete Reward | Food From 100 |
| --- | --- | --- | --- | --- | --- |
| `tower.arrival`, tool-free western bypass | `NNNNNEE` | 7 / 7 | 0 | None | 93 |
| `tower.supplies`, tool-free manual route | `NNPNEECCCENE` | 12 / 12 | 0 | One ration, +20 Food | 108 |
| `tower.supplies`, optional axe route | `TNNPNEEAENE` | 11 / 11, including pickup | 1 axe use | Same single ration, +20 Food | 109 |

The ration is collected by the existing item effect before the action cost, never by the
arrival callback. Picking up the axe is optional and uses the ordinary two-slot comparison/
replacement flow. Manual clearing emits shared strength-1 noise per action; the axe emits
strength-6 noise, and pushing uses the existing strength-4 profile. Costs and retained intent
are exposed through the existing picker/intent UI; plate/gate labels show their link, pressure,
combination and current state. Exit labels name the radio tower and supplies. There is no
landmark-only movement, reward command, zombie behavior, latch or minigame.

The western bypass never needs a tool, gate, clearing action or loot. The mandatory exit has
two approaches, `(2,6)` and `(3,5)`, so one abandoned boulder cannot seal both. Tests include
`NEP` followed by `WNNNEE`, and the upper-boundary mistake `NEPPP` followed by `EN`.
The optional supply route can be forfeited by bad pushes; the mandatory objective remains
available. Death/starvation cannot emit success, record an outcome or visit the destination.
The tested costs are working authored balance, not a human playtest verdict or an exhaustive
proof against every bad command sequence. The bounded M6.5 solver below proves paths from
specified inputs; M6.6 still owns the variant/playtest gate.

### Validation And Persistence

Strict authoring schema 1 now accepts optional `plates` (`terrainId`, `linkId`, `occupants`)
and `gates` (`terrainId`, `linkId`, `rule`) arrays. Absence means empty for old templates;
explicit null, unknown/case-variant/numeric rules, wrong terrain and orphan/duplicate links
are rejected. Every outcome has a distinct terrain-exit ID. `LandmarkBoard.Validate` retains
ordinary catalog, resource, opening and topology checks; only static `UnreachableExit` errors
for explicitly optional outcomes are exempt. Mandatory exits retain static tool-free reachability.
Executable command sequences, not that exemption, demonstrate the optional route.

Run schema v5 adds required `activeLandmark` (nullable) and `completedLandmarks`. Records contain
the full `BoardAddress`, template ID/version, variant ID and completed outcome ID (null only for
an active selection). Profile schema remains v2. Readers retain v1-v4 migrations, resources,
equipment, RNG and travel identity and initialize empty landmark state; there is no reset.

The selection is saved before board presentation. The optional ground tool is allocated from
that boundary's existing run allocator; Continue recreates the same instance without equipping
or refilling it. No mutable board, gate state, animation or ground-tool snapshot is persisted.
An unsupported/missing content identity fails startup rather than rerolling or substituting art.
Failure while composing a board restores its tool allocator and previous player view position.

The actual resolver exit maps to exactly one outcome. `RouteTravelService` saves the result and
final travel arrival atomically. A failed run write restores both records, leaving resolved board
effects intact for retry. Profile `Visited`/`Traversed` discovery follows the committed run history;
failed profile writes use existing arrival reconciliation without replaying the run save, turn
or reward. Duplicate/stale/unresolved/foreign results are rejected. Starting a new run clears
landmark state, not profile knowledge.

The exact named publication upgrade preserves already-saved legacy v1 and ordinary v1/v2
generation at this arrival segment. Those active legs keep their old layouts, seeds and RNG;
they are not silently converted to the new puzzle. Newly started inbound legs use the authored
identity. Published world/node/edge/segment IDs and world version remain unchanged.

`RadioTowerLandmark` is a build-included Resources asset referencing the two JSON files and
the existing boulder/plate/gate prefabs plus one visual-only axe prefab. The explicit Unity menu
`HallowBlaze/Authoring/Rebuild Radio Tower References` rebuilds only these references and axe art
through AssetDatabase/PrefabUtility. Normal tests/gameplay never run the authoring operation.

## M6.5 Bounded Landmark Solver

[LandmarkSolver](../Assets/Scripts/Core/Generation/Landmarks/LandmarkSolver.cs) is an offline
BFS over concrete domain owners, not production hint AI. Supply the selected `LandmarkBoard`,
its nonterminal `BoardState`, matching active run, player ID, and exact Shambler states with
already retained plans. Concrete ground axes must already have run-allocated identities.
Supply the authoritative enemy catalog and the same `ObstacleClearingRules` used by production.
The solver does not allocate equipment, select variants, modify the template, or replan initial
intents. Construction captures the caller's state; later caller mutations and repeated solves
do not modify the captured root.

Each attempted edge owns a `BoardState.Clone`, independently restored run resources/equipment
and independent Shambler states. Rest is reconstructed through existing cadence operations
on the new enemy only; the original immutable retained intent is then locked unchanged.
Each branch uses a fresh real `TurnController`, `TurnResolver`, shared option queries and
`EnemyBatchTurnPhases`. Candidate order is North, East, West, South, Wait, available interactions,
available axe actions, then all conscious pickup/replacement choices in query order. Rejected
candidates never enter the search graph or the returned path. Other exits, death and starvation
are terminal leaves, not intermediate states on a path to the selected exit.

### Model And Equality Boundary

The closed model covers current movement/Wait and Food costs, automatic and explicit food,
single boulder pushes, linked plates/gates, manual wood clearing, axe use, two equipment slots,
conscious axe pickup/exchange, and catalog-resolved current Shambler rules. It accepts no arbitrary
effect callbacks or environment phase. Listeners/unmapped enemy rules, shovel equipment, caches,
pits, unsupported interactive content and unbound non-food items fail explicitly instead of
being silently simulated as simpler mechanics. Missing/inconsistent rosters, retained plans,
tool ownership, run identity and authored gate bindings are invalid input. The player cannot
already occupy an exit at the supplied nonterminal boundary.

[LandmarkSolverStateKey](../Assets/Scripts/Core/Generation/Landmarks/LandmarkSolverStateKey.cs)
captures detached structural values: bounds/player identity, Health/Food/status, ordered slots
and charges/allocator, entity IDs/definitions/positions, obstacle work, ground tool identity/source,
plate/gate definitions and current states, and sorted enemy identity/damage/cadence with every
retained-intent field. Equal independently constructed keys share a hash; equality compares the
whole structure, so collisions cannot merge distinct states. Keys are local to one fixed template,
rule set and frozen travel context, not portable cross-rules state identities.

Noise still emits, ages and clones through real domain rules, but is intentionally absent from
the reachability key: supported Shambler rules never read noise. Listener inputs and arbitrary
noise-dependent effects are rejected. Frozen travel/landmark records are copied, not mutated or
rehashed per turn. Presentation-only pending transition events do not affect reachability.
Adding a new causal mechanic requires explicit model/key/tests work; this is not M8.7 capture,
hashing or replay, and it does not introduce a persistence dependency or save-schema change.

### Budgets And Results

Default limits per requested outcome are **50,000 admitted nonterminal states**, **32 accepted
commands** and **10,000 ms**. The state count includes the root, excludes terminal leaves and
never exceeds the supplied state cap. `ExpandedStates` counts dequeued states. Time is checked
before expansion and before/after each bounded synchronous controller attempt; it is cooperative,
not an OS watchdog or a latency SLA. Zero milliseconds deliberately tests an immediate stop.

`Solved` carries a shortest accepted-command path. `NoSolution` means all reachable modeled
nonterminal states were exhausted. `StateLimit`, `DepthLimit` and `TimeLimit` are incomplete
searches, never evidence of impossibility. Failures retain template/version/variant, outcome and
the full `BoardAddress` including seed, visited/expanded counts and elapsed time. The minimal
negative fixture is the authored `landmark.solver-test/1/blocked`, seed 64, in the owning tests;
it exhausts rather than timing out. This does not automatically minimize arbitrary future puzzles.

`SolutionPath` is an ordered read-only list of local decisions. Call each step's `CreateCommand`
against the equivalent fresh board/run/player, then resolve once with the real controller.
Pickup decisions are rebound to the current exact ground snapshot and slot preconditions;
using stale object references from a different board would violate ordinary pickup validation.
There is no command codec, exported trace, save snapshot, runtime recorder or player-facing UI.

### Measured Radio Tower Paths

Final focused Unity 6000.3.21f1 validation on 2026-10-21 used template `landmark.radio-tower/1/base`,
run `solver-tower`, root/board seed 64, day 5, initial Health/Food 100, damage-10 Shambler 2 and
the published clearing rules. Timings are observed single-run wall times, not deterministic outputs.
`T`, `P`, `A`, `C` and cardinal letters retain the meanings in the layout table above.

| Requested Outcome / Input | Accepted Path | Visited / Expanded | Elapsed | Final Food |
| --- | --- | --- | --- | --- |
| `tower.arrival`, optional ground axe present | `NNNNNEE` | 219 / 114 | 218 ms | 93 |
| `tower.supplies`, optional ground axe present | `TNNPNEEAENE` | 1838 / 1364 | 606 ms | 109 |
| `tower.supplies`, axe absent and slots empty | `NNPNEECCCENE` | 1324 / 1035 | 357 ms | 108 |

Tests discover these paths rather than feeding the intended routes to BFS, then execute each
decision on independent owners through the production rule catalog/controller. Repeated searches
match status, path and visited/expanded counts; elapsed time is not compared. Required arrival
uses no tool; the optional supply path also has a checked manual alternative. This proves these
starting fixtures have solutions within budget, not that every possible player mistake is recoverable
or that humans understand the costs. M4.9 and M6.6 retain their human gates.

## M6.6 Curated Landmark Variants

The published ordinal variant set is `base`, `east-guard`, `north-push`. Each explicitly authors
all placements; floor topology, exit identities, rewards and shared rules are unchanged.
`east-guard` moves the Shambler to `(6,4)` and axe to `(2,2)`; `north-push` moves the boulder
to `(3,4)`. There is no random per-entity shuffle or variant-only mechanic.

`LandmarkPlacement.SelectVariant(address, runSeed)` uses an independent `landmark-variant-v1`
PCG32 stream addressed by world/template identity and the complete board address. One draw
indexes ordinal-sorted variant IDs, independent of JSON enumeration and cosmetic randomness.
The API returns a decision; it does not mutate/persist Session state. Production uses an
existing `RunState.ActiveLandmark` first, otherwise selects and checkpoints through the current
travel service before publication/input. Continue never rerolls an existing selection. Run v5,
profile v2, old `base/1`, world/node/edge/segment IDs and ordinary generation remain compatible.
The expanded set intentionally applies only to new unpinned decisions, not saved selections.

All three variants solve both actual outcomes within the M6.5 budgets with and without the axe,
then execute those found commands on fresh owners. Arrival remains seven tool-free moves.
Supply paths cost 11/12 commands for base/east-guard with/without the axe and 13/14 for north-push;
each receives +20 Food, and axe paths spend one charge. The shortest east-guard axe path takes
10 HP damage: shortest command count does not mean least damage. A separate reduced geometric
enumeration confirms mandatory-exit reachability from all reached nonterminal boulder/wood
states (428, 428 and 248 respectively), not survival under arbitrary mistakes/resource depletion.

The [M6.6 protocol and evidence](Validation/M6.6.md) contain the exact seed vector, paths,
costs, model limits and isolated session preparation. Technical tests passed; participants and
sessions were zero at preparation. On 2026-11-12 the owner recorded Done/Proceed for M6.6
using two external testers and separate owner participation, with the missing protocol-specific
measurements and further recruitment waived. This limited-sample acceptance is not a measured
comprehension rate or human coverage of every variant; the original evidence remains unchanged.

## M6.7 Visual Board Editor Contract

The initial design and delivery history below are retained for compatibility evidence. The
owner-approved [M6.9e shared workflow](#m69e-unified-board-authoring) supersedes their pending
ordinary-format/assignment prerequisites and landmark-only limitations for the isolated Editor.
It does not publish new campaign content or change the existing schema-1 Radio Tower policy.

This section records the small-editor design contract; M6.8a/b implement its initial
landmark document/window subset, not test-play or publication. It follows the accepted
[board/route direction](GameDesignContract.md#board-authoring-and-route-assignments---accepted-direction-2026-11-03)
without duplicating validators, the resolver or world graph. M4.9/M6.6 have
owner-recorded Proceed; M7 is closed with M7.21/M7.26 Deferred. None of those decisions or
recruitment is reopened. The current Radio Tower template, assignment and Resources references
remain read-only, including during future authoring exercises.

### Segment Authoring Amendment - 2026-11-16

The owner chose exact segment assignments rather than a pool per route for the first workflow. This extends the initial
final-landmark-only delivery plan under the
[accepted hierarchy and assignment amendment](GameDesignContract.md#segment-scoped-authoring---accepted-amendment-2026-11-16).
It changes future M6.9/M6.10 scope, not the accepted M6.8 implementation, schemas or evidence.
The [2026-11-22 amendment](GameDesignContract.md#segment-map-pools-and-resource-balance---accepted-amendment-2026-11-22)
extends future segment sources to explicit pools; the initial exact-assignment evidence below
is retained and route-wide pools remain excluded.

| Owner | Responsibility | Not its identity or responsibility |
| --- | --- | --- |
| Biome | Shared visual palette, allowed terrain/content types and accepted biome rules; several routes reference it | Not a route, map pool or per-run mutable board |
| Directed route | Stable edge ID, display name, endpoints, biome reference and ordered stable segments | Display name, biome name and list position are not save keys |
| Segment | Stable addressable position in that route; exact generation config or explicit authored assignment | A special board does not require a landmark node or a new day |
| Board template | Versioned local grid/content and explicit variant, independent of where it is used | No copied route topology or shared mutable runtime state |
| Assignment | Exact world/version/segment -> template/version/variant binding | No route-wide random pool or implicit publication on Save |

A biome is resolved from the route and checked against the selected segment configuration and
template catalog. M8.2 supplies the actual biome definitions; before that, use the explicitly
supported prototype catalog, not invented biome assets or catalog entries. Several named routes
can share that catalog/biome without sharing segment IDs. Cross-biome route transitions are
outside this initial scope. The requirement for mechanically distinct slice biomes is unchanged.

Both ordinary and landmark boards ultimately use the real blueprint/runtime/turn owners. An
ordinary single-exit board must be authorable without fake landmark outcomes, and may occupy
an intermediate segment or the final segment of a non-landmark route. A landmark retains its
existing multi-outcome, final-inbound-landmark contract. A special ordinary encounter is just
an authored segment using supported mechanics; it does not broaden the solver or add rules.
The current `LandmarkPlacement` and `SelectLandmark` guards must not be weakened to implement it.

The implementation is deliberately staged:

1. M6.9a/b implement isolated local testing of the existing landmark format and preserve all
  current storage, lifecycle, recovery and owner-usability gates.
2. M6.9c is a documentation prerequisite: define the ordinary-board/assignment encoding,
  exact reader/writer compatibility, exit semantics, palette resolution and any player-save
  implications. Decide reuse versus an explicitly versioned extension from source evidence;
  do not invent a second incompatible board engine or silently reinterpret landmark schema 1.
  Freeze exact closed source/test paths before ordinary support becomes Ready.
3. M6.9d implements that accepted contract in the existing document/window/local-test workflow.
  Existing schema-1 files remain lossless; unknown future data remains non-transformable.
4. M6.10 adds the common segment chooser, exact-version publication lookup and isolated travel
  tests for both board kinds. No production campaign publication is included.

Example, not new campaign data: two named routes in the same forest biome may each keep their
normal generated segments, while one route's middle segment explicitly uses a bridge template
and its final ordinary segment uses another template. No bridge mechanic, asset or actual route
is created by this example. One template can serve compatible segments on both routes, each
with an independent address/state. Names and artwork alone never establish compatibility.

### Editor Implementation Anchors

This table records the initial schema-1 implementation boundaries. The versioned shared-board
extension is specified in M6.9e below; schema-1 rules in this table remain unchanged.

| Existing owner | Verified boundary and consequence |
| --- | --- |
| [LandmarkTemplateJson](../Assets/Scripts/Core/Generation/Landmarks/LandmarkTemplateJson.cs) | Runtime retains strict schema-1 readers only, rejecting unknown/duplicate/miscased fields, coercion and unknown schemas. The Editor-only M6.8a writer below emits the same schema and verifies it through these unchanged readers. |
| [LandmarkTemplate and LandmarkBoard](../Assets/Scripts/Core/Generation/Landmarks/LandmarkTemplate.cs) | Fixed 8x8 blueprint, named variants, at least two distinct exit outcomes and at least one mandatory outcome. Construction checks structure, links and mandatory tool guarantees; it does not run every budget/topology check. |
| [BoardValidator](../Assets/Scripts/Core/Generation/Validation/BoardValidator.cs) and [PlateGateValidator](../Assets/Scripts/Core/Board/State/PlateGateLayout.cs) | Reuse catalog/occupancy/start/exit/budget/opening checks and exact pressure-link rules. `LandmarkBoard.Validate` suppresses only static `UnreachableExit` for explicitly optional exits. |
| [LandmarkPlacement](../Assets/Scripts/Core/Generation/Landmarks/LandmarkPlacement.cs) | Requires the final segment of an existing directed edge whose destination has `placeKind: landmark`, matching configuration ID/version and a known variant. `EdgeId` is derived from segment membership. |
| [GameManager](../Assets/Scripts/GameManager.cs), [BoardManager](../Assets/Scripts/BoardManager.cs) and [RadioTowerLandmark](../Assets/Scripts/Presentation/Runtime/RadioTowerLandmark.cs) | Bootstrap and views currently recognize only the named Radio Tower configuration/Resources asset. Placement JSON alone does not register another template. New content needs the explicitly bounded M6.9a/M6.10a adapters below. |
| [BlueprintBoardRuntimeComposer](../Assets/Scripts/Presentation/Runtime/BlueprintBoardRuntimeComposer.cs) | Existing shared runtime seam checks full request identity, exact entity/view parity, catalog and plate/gate bindings before planning. It is not an isolated game launcher. |
| [BoardAddressFactory](../Assets/Scripts/Core/Session/BoardAddressFactory.cs) and [RouteTravelService](../Assets/Scripts/Core/Session/RouteTravelService.cs) | Saved legs retain segment configurations; compatibility upgrades are explicitly named, not a generic authored-publication registry. Landmark selection/completion is final-segment-only. Do not bypass either guard. |

### Editor Supported Data Matrix

The delivered M6.8 authors only the schema-1 landmark subset below. Ordinary-board support
waits for M6.9c/d; the planned extension is not a claim that the current palette/codec accepts it.
The canvas is exactly **8x8**,
coordinates **0.0 through 7.7**, with X east/right and Y north/up. Display `x.y`, never `row.column`;
JSON still stores separate integer `x` and `y`. Missing terrain is impassable void, not implicit
floor. There are no width/height fields, resize, rotation or larger-board conversion.

The authoritative initial palette is exactly `RadioTowerLandmark.CreateCatalog()`; its ten
definitions are reused, not cloned into new gameplay definitions. Existing sprite/prefab previews
are read-only and identified by content ID, never by sprite names or Unity InstanceID.

| Layer / data | Editable v1 entries | Constraints / excluded behavior |
| --- | --- | --- |
| Terrain | `legacy.floor`, `ordinary.exit-terrain`, `landmark.plate`, `landmark.gate` | Exit is terrain, not a decorative Exit prefab. Plate/gate is one terrain occupant, not an overlay on a second floor entity. |
| Actor | `legacy.player`, `ordinary.shambler.10` | Exactly one player per variant. Enemy damage/cadence comes from the existing catalog; no per-instance rule or intent editing. |
| Obstacle | `legacy.wall`, `landmark.boulder` | Existing manual/axe clearing and single-boulder pushing; no wall HP, custom work/noise or physics settings. |
| Item | `axe.basic`, `landmark.radio-tower.rations` | Require `BoardItemSpawn` metadata. Rations restore the catalog's 20 Food; axe charges come from `ToolContentCatalog`, not an invented JSON field. |
| Item properties | `instanceId`, `entityId`, `itemDefinitionId`, `resourceFamilyId`, nullable/absent `sourceId`, `initiallyObservable` | Families are `tools`/`food`. Fixed sources are only `source.radio-tower.axe` and `source.radio-tower.rations`, bound to their existing definitions; `sourceId: null` permits an untracked spawn. A source is not the run-allocated tool instance ID. |
| Pressure links | `terrainId`, `linkId`, `occupants: Actors/Boulders/ActorsOrBoulders`; gate `rule: All/Any` | Use existing plate/gate definitions and validator. No arbitrary trigger, latch, script or reward callback. |
| Template properties | Every configuration field in the schema table above; all variants, entities, item bindings and outcomes | Preserve all variants, not only the selected tab. Outcomes expose ID/name, terrain exit ID, optional flag and existing tool/guarantee fields. No outcome reward field exists. |
| Not supported | Listeners, damage-20 enemies, shovel, caches/pits, medical/ordinary supply catalogs, custom sources/content, arbitrary board dimensions | Their existence elsewhere in the game does not imply support by this template catalog, composer or solver. Refuse editable import; do not replace them with a supported element. |

One entity per layer/cell does not mean one entity total per cell: floor plus player, item or
obstacle is meaningful. Blocking starts, missing terrain and illegal links still fail the owning
validators. The UI must not invent a stricter all-layers occupancy rule or allow a second actor
because the sprites appear separate.

### Editor Document Lifecycle

Keep two independent documents, each with its own path, saved fingerprint, dirty marker and
undo history:

| Document | Persisted identity / content | Not stored here |
| --- | --- | --- |
| Template | Existing schema-1 `templateId` + positive `templateVersion`, configuration, all variants and outcomes | World, route, node, day, assignment or run state. Entity IDs are board-local and may recur in another variant/board. |
| Assignment | Existing landmark schema-1 `worldDefinitionId`, `worldVersion`, `segmentId`, `templateId`, `templateVersion`, `variantId`; ordinary encoding is defined by M6.9c before implementation | No new `assignmentId` or redundant `edgeId` field. The composite `(worldDefinitionId, worldVersion, segmentId)` is the placement key; template/version/variant is its value. Route names and biome labels come from world/catalog data, not copied assignment metadata. File names and chooser indices are not identity. |

1. **Create:** New opens a blank 8x8 in-memory template with a user-confirmed new textual
  template/configuration identity and version 1, one `base` variant, empty entities/items and
  empty outcomes. It is deliberately incomplete, with visible missing-start/outcome errors;
  no Radio Tower layout or assignment is copied or activated. New/Open/Close first resolves
  each dirty document with Save / Discard / Cancel. Failed Save cancels the navigation.
2. **Paint:** Choose a layer/content swatch and click a cell to place; choose erase and click
  to remove on the active layer only. Select mode and keyboard cell navigation inspect without
  painting. Inspector edits coordinates, stable IDs and supported properties. New entities get
  a document-local unused positive ID; move/property edits preserve it. Existing IDs are never
  renumbered. Start placement moves the existing start when present, rather than duplicating it.
3. **Inspect and undo:** Display every occupied layer, selected `x.y`, entity/content ID and
  linked item/plate/gate/outcome fields. Variant selection is not a mutation. Each place, erase,
  move or property commit is one undo unit; deleting referenced data explicitly lists dependent
  bindings/outcomes and requires an undoable confirmed removal or cancellation. No silent cascade
  or relinking. Undo/redo restores IDs, bindings and dirty state relative to the saved fingerprint.
  Drag-and-drop is optional and must use the same operations; it is not a separate feature gate.
4. **Check:** Run the validation sequence below for every variant. Invalid intermediate edits
  remain editable/undoable in memory. Save is disabled until schema and authoritative board
  validation pass; a blank document cannot masquerade as a runtime-loadable draft. Closing an
  invalid dirty draft offers Discard / Cancel, not a pretend successful Save.
5. **Save draft:** Save writes only that document. Save As changes the destination, not IDs or
  assignments. An unchanged protected published example opens read-only; use an explicit Fork
  to set a new template/configuration identity and clear assignment association before editing.
  Save As is not Fork and cannot overwrite a published template, the current Radio Tower files,
  world data or Resources references. Save never writes the other dirty document implicitly.
6. **Assign:** Select an existing directed route by display name, `from node -> to node`, edge ID
  and resolved biome/catalog, then a segment from its ordered list displaying ordinal and stable ID.
  The chooser is grouped/filterable by biome without creating or editing routes. Select an exact saved
  template/version/variant. Saving this assignment draft does not activate it. An unsaved template
  must be saved explicitly first, or assignment save is cancelled; never persist a dangling reference.
7. **Activate and test:** Explicitly review/activate the assignment in an isolated publication
  catalog and travel-test its snapshot. A local template test may be run before assignment.
  Campaign activation is a separate compatibility gate, never a side effect of Save or Test.

Opening is transactional: parse/validate a candidate before replacing the current document.
On malformed JSON, newer schema, unknown/duplicate fields, unsupported content or failed read,
keep the current document and original bytes; show a read-only diagnostic view of the rejected
file. Disable transforming Save and Save As for that file, rather than dropping unknown data.
Known optional-field absence versus explicit null is retained, including omitted `plates`/`gates`
and nullable source/tool fields. Preserve every known root/configuration/outcome/variant field,
including hidden variants and list entries not currently selected. No single-variant projection.

The writer uses structured JSON, fixed schema-field order and ordinal variant/outcome/content/
family/instance ordering; entity and terrain bindings use numeric ID order. Retain optional-field
presence and exact typed values; whitespace/member ordering need not match the original. Repeated
saves of equivalent documents must be byte-identical UTF-8, without consuming RNG. Decode the
candidate again with the existing reader and compare the full document before replacing a file.
Check the target's saved content fingerprint immediately before replacement; external changes
require Reload / Save As / Cancel, never last-writer-wins. Stage to a sibling temporary file,
flush, validate, then atomically replace/move on the same volume. Cancellation, permissions,
disk-full or replacement failure leaves the previous target, in-memory data, dirty state and
undo history intact; report the exact path/cause and allow retry. No direct truncate-and-write.

### Editor Validation And Placement Policy

Diagnostics contain severity, original validator code/message, template/version/variant and
JSON field path or entity ID with `x.y` where known. Clicking a row selects that cell/property;
document-wide errors stay document-wide. Do not invent a coordinate for an unknown-field error.

1. Use strict `LandmarkTemplateJson` decoding with the external palette catalog, retaining raw
  field paths. M6.8a forwards the first reader/constructor failure, including the owning
  structural code/cell when provided. The current reader constructs its template internally
  and the catalog exposes no public raw-definition enumeration, so a pre-construction aggregate
  through the raw `BoardValidator` overload is not available at this boundary. Do not duplicate
  decoding/catalog rules or widen runtime APIs to pretend otherwise. If structure fails, do not
  run downstream rules against a partially constructed board; fix/revalidate the reported error.
2. Construct `LandmarkTemplate` and each addressed `LandmarkBoard`; use `PlateGateValidator`
  and `LandmarkBoard.Validate(catalog)`. Do not treat ordinary optional-exit `UnreachableExit`
  as a landmark failure, or suppress any other error. Check all variants, not just the active tab.
3. The owning checks cover exactly one start, executable terrain exits, distinct outcome exit
  IDs present in every variant, bounds/layer occupancy/entity IDs, item instance/entity/family/
  source bindings, allowed content, plate/gate terrain and link membership, budgets/topology/
  initial threats, plus mandatory tool guarantees. Names alone do not create rewards or tools.
  Validation is neither a solver result nor proof of survival after every bad command.
4. For an assignment, load the exact world/template versions, derive unique segment/edge
  membership and validate against the resolved biome/content catalog. Use `DeserializePlacement`
  for existing landmarks and the M6.9c/d ordinary adapter for ordinary boards; the latter is not
  available in delivered M6.8. Detect duplicate/conflicting placement keys
  across the proposed catalog, missing artifacts/variants and generation-identity mismatches.
  No automatic repair, topology edit, configuration rewrite or ordinary-generator substitution.

| Placement | Planned support after the amendment | Required execution evidence |
| --- | --- | --- |
| Final segment, destination `landmark`, matching config/version | Existing landmark data contract; activation waits for M6.10a | Exact fixed variant checkpointed, then `CreateBoard(actualAddress)` and the real composer/travel path. No call to `SelectVariant` for new editor assignments. |
| Ordinary final segment to a non-landmark destination | Supported only after M6.9c/d and M6.10a | Single-exit blueprint through the ordinary adapter; final exit commits arrival/day/observations exactly once. Never change `placeKind` or invoke landmark selection. |
| Ordinary intermediate segment, including on a route ending at a landmark | Supported only after M6.9c/d and M6.10a | Exit advances one segment through real scene reload without arrival/day/observation commit; exact next board and the same isolated root are retained. Landmark APIs remain final-only. |
| Landmark template on an intermediate or non-landmark final segment | Unsupported | Refuse rather than reinterpret outcomes, suppress mandatory checks or weaken final-landmark guards. |
| Missing/foreign segment, mismatched biome/catalog/version/config or duplicate key | Invalid | Refuse before writing/activating anything. |
| Unassigned segment | Existing generation unchanged | Ordinary/legacy versions, RNG and intermediate/final arrival semantics remain owned by current travel. |
| One template on two compatible segments of its board kind | Supported after the corresponding adapter and M6.10a, using distinct composite placement keys | Separate full addresses, fresh state/tool allocation/links; mutation on one board cannot affect the other. Include two named routes sharing one biome/catalog, ordinary intermediate/final cases and compatible final landmark cases in external fixtures. |

The production world currently has only one inbound Radio Tower edge; it cannot demonstrate
all reuse cases by itself. External fixtures supply existing compatible routes/segments to the
chooser; the editor itself never creates, reorders or draws routes. Compatibility is board-kind
specific; an ordinary template is not a substitute for a final landmark's outcomes.

### Editor Publication And Version Policy

The baseline below describes exact assignments. Future segment pools extend the lookup to an
immutable pool publication and a retained per-leg exact selection under the 2026-11-22 amendment;
they do not relax old-version retention, atomic activation or player-save protection.

Existing landmark authoring schema stays **1**, independent of world version, template content
version, configuration version and current player run/profile schemas (**v6/v2**). M6.9c must
define ordinary encoding and prove whether these formats can remain unchanged; if not, require
an explicit versioned extension/migration before code. No schema change is implemented here.
New editor metadata belongs
to Editor session/recovery state, not extra runtime JSON fields. A future schema change requires
an explicit reader/writer migration contract and tests; do not silently bump schemas on Open.

Draft files live at user-selected non-published locations. An activation action displays the
target world/version, route endpoints/edge/ordered segment, template/version/variant, every
affected file/reference and validation result. It stages an immutable catalog candidate and
swaps its active pointer only after all referenced documents validate. Multi-file failure
activates nothing; retry is explicit. Draft assignment removal/undo changes no active catalog.
Active removal/replacement requires the same publication review and retention rules.

Published template/configuration identity pairs are immutable: layout, variants, outcome names,
item/source IDs and rewards cannot change beneath an existing key. A revised layout gets a new
template content version and a new matching generation publication identity; retain the old
artifacts and mapping for saved legs. Incrementing only `templateVersion` cannot protect a leg
that has not yet checkpointed `ActiveLandmark`. Registry lookup must retain `(world, segment,
saved configuration ID/version) -> template/version/explicit variant`, and an existing saved
landmark selection takes precedence over any new default. The same exact-version lookup applies
to authored ordinary segments after M6.9c/d, including already active and not-yet-visited segments;
do not store an ordinary selection in `ActiveLandmark`. A conflicting or missing old mapping
is a hard failure, never reroll or fallback. No segment reorder, save reset or schema migration
is implicit in publication.

**Initial activation target is the isolated authoring catalog only.** Campaign activation must
refuse until M6.10a demonstrates append-only old-version lookup and `BoardAddressFactory`
compatibility for every affected saved leg, including an unvisited later segment of an active
leg and the pre-landmark-selection checkpoint. The current Radio Tower publication always
remains outside this tool's write targets. No production manifest/world/Resources file is
authorized by M6.8-M6.10; enabling real campaign content is a later explicitly scoped content
publication using those same tested rules, not a hidden checkbox or approval inferred from
the absence of a local save file. Never inspect/rewrite real saves to make activation succeed.

For v1, retain the sandbox's complete world/publication snapshot in its Editor recovery context
and resume that sandbox against the same snapshot. A newer incompatible configuration/world
requires a separate sandbox context/root; it cannot replace an active context's publication.
M6.10a must demonstrate safe refusal of that replacement, not extend the named compatibility
exceptions in `BoardAddressFactory`. A future real-campaign upgrade across those boundaries
requires a separately authorized compatibility prerequisite; it is not hidden in this loader.

### Editor Isolated Test-Play

The baseline below uses an explicitly selected variant. Planned pool tests instead capture the
seed-selected exact entry for every pooled segment before Start, retaining that same plan across
reloads; they do not reroll variants or alter the delivered fixed-assignment workflow.

Test captures a validated immutable copy of all template/assignment data and explicit variant,
world, full address, seed, rules and starting Health/Food/equipment. Show the selected inputs;
never use a cosmetic RNG stream or reroll a variant. Preserve the live document, selection,
dirty fingerprint and undo history in Editor-owned recovery state before domain reload/play.
Editing later cannot mutate the running snapshot; runtime pushes/pickups never modify the draft.

M6.9a must add the missing launch boundary before M6.9b presents a Test button. The existing
`GameManager.PersistenceRootOverride` is an internal test hook, not a supported launcher; it
does not override the serialized world, fixed Radio Tower loader or `PlayerPrefs.HighScore`.
Use an explicit Editor-only launch context, injected **before** bootstrap/store construction,
with a unique external temporary root and an isolated world/publication snapshot. Route all
profile/run operations through that root and suppress or sandbox PlayerPrefs/high-score writes;
test mode must not update real audio/settings preferences either. Do not read/copy the real
profile or offer real Continue. Refuse launch unless isolation is established. Do not use a
reflection-based production launcher or restore real files after temporarily overwriting them.

Compose through the real blueprint adapter, `BoardRuntime`, controller/resolver, item/tool
allocation, intents and presenters. Install pressure bindings before planning; a naked
`Blueprint.CreateState()` is insufficient. M6.9a/b local testing uses a minimal isolated compatible
final-landmark world. M6.9d adds an ordinary single-exit local fixture without landmark outcomes;
assigned testing in M6.10 uses the selected existing edge, resolved biome/catalog and ordered segments.
No hand-built second rules engine or replacement of normal travel completion is allowed.

If Play Mode is already running, require Stop / Cancel before replacing it. Use the current
Editor only. A controlled gameplay-scene reload between sandbox route segments is a continuation,
not session termination: dispose the previous board runtime/presenters while retaining the same
isolated root and immutable world/publication snapshot. The next bootstrap must revalidate that
session's ownership/isolation before any store construction or board input. No outgoing scene
callback may revoke the context needed by the next segment. Prove intermediate exit -> actual
scene reload -> exact next assigned/generated board, including an authored ordinary middle
segment and the final landmark where applicable, then full cleanup on test completion.

The expected domain reload when entering Play Mode restores the captured pending launch from
Editor recovery before bootstrap. An unexpected scene switch, failed continuation, or assembly
reload during a running test terminates the sandbox rather than silently resuming it. On test
exit, launch/runtime failure, death, starvation or Stop, dispose the sandbox runtime, revoke
the launch context, restore prior Editor scene setup without saving test mutations, and reopen
the exact document/recovery state. Restore normal time/input gates; an interrupted cleanup
leaves a recoverable draft and a clearly identified temporary sandbox, never a stale context
that could redirect a later normal Continue. Reset/retest affects only that sandbox. No generated
test scene, world, profile or screenshot may leak into project data.

The optional solver command is separate from Test and invokes the existing bounded
[M6.5 solver](#m65-bounded-landmark-solver) with equivalent snapshot/run/retained intents.
Supported scope is Move/Wait, Food, food pickup, boulders, plates/gates, wood/manual clearing,
axe/use/pickup/exchange and current catalog Shambler rules. Listener, shovel, pits, caches,
arbitrary effects and unmapped content are explicitly unsupported. Keep the existing default
50,000-state / 32-command / 10,000-ms budgets. Report `Solved`, exhausted modeled `NoSolution`,
`StateLimit`, `DepthLimit`, `TimeLimit` and invalid/unsupported input distinctly. A solution must
execute on fresh real owners and reach the requested outcome; no limit result, static validation
or shortest-path witness proves general solvability, human readability or balance.

### M6.9a Isolated Runtime Boundary

Implementation accepted with independent Reviewer PASS on 2026-11-16. `BoardAuthoringTestContext` is entirely Editor-conditional
and captures a validated immutable world/template/variant plus starting run inputs. It reserves
a fresh marked directory under the external Windows temporary root, refuses existing/protected/
reparse paths and checks ownership before bootstrap. Local snapshots construct a minimal world
using the existing strict world reader; they never replace published assets or use the player's
profile. A pending launch survives expected Play Mode entry; an already running context cannot
be recovered after an assembly reload.

GameManager claims this context before stores/bootstrap, uses its world and isolated run/profile,
checkpoints the exact variant without selection RNG and passes the addressed snapshot through
the existing BoardManager/blueprint composer. Plate/gate bindings, tool allocation, intents,
costs and events remain owned by normal runtime code. Controlled travel reloads retain the same
context/root/publication; terminal cleanup revokes ownership immediately and releases the board
after the current command finishes presentation. A retained sandbox manager cannot open normal
storage after cancellation. High score and audio changes remain temporary; a later normal
bootstrap restores audio defaults without writing preferences.

The owner explicitly approved the minimal AtlasScreenController integration after the local-world
test exposed its separate production-world loader. The atlas now uses the same sandbox world/root
or refuses an ended authoring session; normal atlas behavior/appearance is unchanged. The launcher,
document/scene recovery UI and owner usability exercise still belong to M6.9b, not this boundary.

### M6.9b Local Test Workflow

The Board Editor now exposes a separate Test action and bounded Solver action for the existing
landmark schema. Test captures the validated JSON and explicit variant, seed, positive Health/Food
and optional basic axe. Saving the draft is not required. A pending/running test owns one immutable
snapshot; editing controls, keyboard shortcuts and deferred draft mutations are blocked until recovery.
Stop cancels only the launcher-owned sandbox. A fresh Test reserves a new external temporary root.
If unrelated Play Mode is running, the owner must choose Stop or Cancel; Test can be retried only
after Edit Mode returns. Compilation/import and a second pending launcher are refused.

Dirty scenes require an explicit successful save or cancellation; choosing not to save does not
authorize losing those changes. Unnamed scenes containing objects and unnamed additive setups are
refused. The launcher temporarily selects Main as the Play Mode start scene without saving it, then
restores the previous multi-scene setup, active scene and prior Play Mode start scene. Recovery keeps
the dirty document, saved fingerprint, both undo stacks, selected variant/cell, brush and local inputs
across domain reload. Failed entry, Stop and runtime revocation preserve recovery until it succeeds.
Recovery also refuses to close any scene made dirty after a pending/failed launch; Stop offers a
save/cancel decision before retrying, and scene setup is checked again after that decision. A missing
draft folder does not block in-memory recovery or restoration of the prior Play Mode start scene:
the document/history remain editable, with a diagnostic and the option to choose another safe folder.
Temporary sandbox saves remain outside the project and player profile; no test publishes assets.

Solver uses the same explicit snapshot/inputs but does not enter Play Mode or create saves. The existing
50,000-state / 32-command / 10-second defaults are unchanged. Results distinguish Solved, exhausted
NoSolution, StateLimit, DepthLimit, TimeLimit, Invalid and Unsupported. A found path is executed on fresh
board/run/enemy owners through the production controller and must emit the exact requested exit before
Solved is reported; a mismatch is ReplayFailed. No new mechanics or portable command/replay format are
introduced. The Editor assembly references only the three owner-approved existing Session/Turns modules.

Technical validation resumed on 2026-11-18: 94/94 focused graphics EditMode tests (58 document,
21 window, 15 launcher/solver including actual Edit/Play/Edit, multi-scene recovery and all review
regressions) and 16/16 graphics PlayMode isolation tests passed. The existing unexpected-window-close
test now waits for recovery with a bounded 10-second deadline instead of 30 runner iterations, without
weakening its assertions. The initial dirty-scene/folder findings and the follow-up empty unnamed
additive-scene finding are corrected. Independent Reviewer PASS on 2026-11-18 confirmed all findings
closed, with no new material defects.
M6.9b remains Active until the
owner performs create -> paint -> save -> local test -> revise -> reopen and records Accept/Revise/Defer.
This is not ordinary-board support or permission to start M6.9c/d ahead of their dependency gates.

Owner exercise feedback on 2026-11-18 exposed a usability gap: a new draft containing floor,
one player and one exit cannot enter Test because the current landmark reader requires at least
two named outcomes and a mandatory goal. This is a format/workflow limitation, not evidence that
the pictured layout is unplayable. The shared-board/generate-then-edit direction requires its own
accepted data/compatibility amendment; neither weakening landmark validation nor adding a fake
second outcome is part of the layout correction. The exercise is not accepted or complete.

The same exercise requested a taller inspector and centered workspace. The local UI correction
matches the Cell/Board/Outcomes viewport to the canvas height and centers the bounded palette,
canvas and inspector group. Narrow windows retain the stacked layout. Live Pipeline validation
passed 21/21 existing window tests, including viewport/centering assertions and native captures
at 640, 1280 and 1600 GUI-point widths; no gameplay scene or Play Mode was opened. The owner's
unsaved document and undo history were checked against an external recovery copy and preserved.
Independent Reviewer PASS on 2026-11-18 covers this UI correction only; the earlier 94/16 results
above precede it. The single-exit workflow issue remains open; no format change or owner acceptance
is implied by the layout result.

### M6.9e Unified Board Authoring

The owner approved this consolidated correction on 2026-11-18. Its current technical delivery
replaces the earlier landmark-only exercise, not the published campaign. The owner confirmed
the delivered editor's usability on 2026-11-19; that acceptance was recorded on 2026-11-20 and
remains separate from automated validation and independent code review. Two automated input
sequence tests were resolved in the bounded 2026-11-20 follow-up: both now wait for their own
window's queued actions rather than an unrelated `delayCall` marker, and both passed without
production behavior changes. This is focused technical evidence, not a rerun of every earlier
check; multi-board travel and campaign publication are not accepted by the usability verdict.

**Data and compatibility.** New and generated drafts use shared board schema 2 through
[BoardTemplateJson](../Assets/Scripts/Core/Generation/BoardTemplateJson.cs). It reuses the strict
field/content decoder, blueprint, state, bindings and production turn resolver; there is no second
game engine. A single player and a single exit are supported without a fake second outcome.
Shared exits may all be optional; only schema 1 requires a mandatory outcome. Painting unrelated
content preserves the authored optional flags.
Schema-1 Open remains lossless and keeps its strict landmark guarantees. Explicit Fork creates a
detached schema-2 draft; it never rewrites the source publication or exposes an undo path back to
its legacy policy. Unknown/duplicate fields and schemas are still rejected. Player run/profile
schemas remain v5/v2, and existing Radio Tower selection, Resources references and save identities
are unchanged.

**Painting and generation.** Supported brushes declare their content and necessary resource/exit
metadata in the same undoable document edit. Default generated exit bindings can be erased without
a confirmation dialog; custom authored references still require consent. Previews and labels use
actual source assets, not a display-name translation table. Bush01-Bush08, Shambler10/Shambler20,
Berries and Axe are source renames with preserved GUIDs; stable gameplay content IDs are unchanged.
[BoardGenerationAdapter](../Assets/Editor/BoardAuthoring/BoardGenerationAdapter.cs) calls the real
`BoardGenerationPipeline.GenerateOrdinary` with explicit seed, day/preset and reproducible authoring
address, then copies the accepted blueprint into an editable snapshot. Production generator
validation stays strict. Regenerate prepares its candidate before asking Save/Discard/Cancel and
cannot silently replace the current draft or undo history. Save/reopen and Test use the edited
snapshot, never a generator reroll.

The owner-approved species correction on 2026-11-19 names the original fruit sources
`Blueberries` and `Raspberries`, with their complete metadata/GUIDs and sprites preserved.
The palette exposes one brush per species; old duplicate IDs remain supported for reading,
painting recovery and existing assignments. Blueberries grant 10 Food and raspberries 5 Food
everywhere, including the retained legacy and Radio Tower IDs. This deliberately changes future
collections after Continue, not already accumulated Food. Save schemas, stable IDs and layout
versions are unchanged; there is no display-name alias dictionary.

**Playability.** Shared structural/catalog/binding validation does not apply generator budget,
perimeter, opening-safety or static-reachability targets to a manual layout. Test must instead prove
one actual exit with the selected starting health, food and tool. It first replays direct paths
through a fresh production controller, then uses the existing bounded solver (50,000 states per
goal, 128-command depth and one 10-second board-wide search budget). Any declared shared exit may
prove success, regardless of painting order or its legacy optional flag. An interaction-dependent
path is valid; a limit remains incomplete evidence, never `NoSolution`. A found sequence must replay
successfully before Test launches. The separate targeted Solver action retains its existing
50,000-state/32-command/10-second defaults and distinct diagnostic results.

The owner-approved 2026-11-19 UI separates `Check board` from `Play selected variant`.
Check validates document data and runs that same playability check for the selected variant,
seed, starting Health/Food and axe, without entering Play Mode, changing the draft/history or
writing saves. Its visible result distinguishes a verified exit, invalid data, no solution and
incomplete search limits. Changing the board, variant or any of those starting inputs makes the
previous result `Out of date`; a new check is required to display current evidence. Play retains
the existing launcher checks, including fresh shared-board playability verification before
entering the isolated game; a displayed previous success never bypasses those checks. The
separate `Solver Outcome` action still targets one exact exit without starting a game. The
toolbar refresh action only validates data in all variants; it is not a playability proof.
Deferred window commands execute once on `EditorApplication.update` and unsubscribe before
execution, rather than depending on `delayCall` delivery. Closing/disabling the window or
replacing its document still invalidates pending actions before they can change retained data.

**Listener variants (2026-12-09).** The `Listener` brush places an actor on shared boards only.
Sandbox play uses the existing noise-driven Listener and its locked intent. The direct replay
can still verify an exit, but the bounded solver does not model Listeners. If no direct replay
proves an exit on an otherwise valid Listener variant, `Check board` reports `Manual check
required`, not `NoSolution`. `Play selected variant` can then run that unchanged draft in the
isolated sandbox after explicit confirmation; this does not certify the board for publication.
Legacy landmark documents and the ordinary generator do not gain this brush.

**Shovel variants (2026-12-09).** On shared boards, `Shovel` and `Buried cache` occupy the
Item layer; `Diggable ground` replaces terrain and is still walkable. Cache rewards are
hidden until excavated by hand or with a shovel; a shovel starts on the ground, not in
equipment. Sandbox play uses the existing shovel charges, cache pickup, pit and noise rules.
The resource panel counts cache rewards as conditional and shovel charges as finite.
The bounded solver does not model these brushes. If direct replay does not verify an
exit, the same manual-check warning and explicit isolated-play confirmation apply.

**Exact assignments.** [BoardAssignment](../Assets/Scripts/Core/Generation/BoardAssignment.cs) schema
2 stores world ID/version, edge ID, stable segment ID, generation configuration ID/version and exact
template ID/version/variant. Edge/configuration fields are checked against the source world, not
used to invent another graph; mismatches and stale bindings fail rather than rerolling. The panel
shows route/endpoints/ID, ordered segment, biome and world, including final segments of landmark
destinations. Compatibility is explicitly limited to the existing prototype catalog and its three
supported biome keys until M8.2. A template and its assignment are separate external drafts; Save
does not publish either to the campaign. The sandbox retains the target's full real address with
fresh state per use, never a fake `ActiveLandmark`. Intermediate completion advances one segment;
ordinary final completion commits one arrival/day; a final goal landmark completes normal goal
arrival without inventing a legacy story outcome. The existing schema-1 placement path is unchanged.

**Isolation and recovery.** M6.9a/b ownership, marked external roots, dirty-scene fences, exact
Edit/Play/Edit snapshot/history recovery and production-storage refusal still apply. Recovery also
retains the assignment selection and generation inputs. The Editor context remains excluded from
compiled Player scripts. Native wide/narrow window smoke includes the active assignment controls,
painting, keyboard undo/redo and save/reopen. Technical checks and the recorded 2026-11-19 owner
acceptance are separate evidence; the same usability exercise does not need to be repeated.

The 2026-11-19 Test correction accepts one clean unnamed scene even when it contains a camera.
Unity restores that scene through the normal Play Mode round trip; the launcher must not recreate
an empty scene in its place if native restoration is unavailable. Dirty scene save/cancel checks
and refusal of unnamed additive setups remain in force. A SessionState Play-observed marker
survives domain reload, and the lifetime check resumes guarded recovery directly in Edit Mode.

### M6.10 Route Sandbox Increment

The owner authorized this next increment on 2026-11-20, after accepting the editor and resolving
the two bounded input-test failures. Implementation is separate from that recorded usability
verdict. The exact source scope and gates are in the
[route-sandbox roadmap increment](TechnicalRoadmap.md#m610-increment---one-immutable-route-sandbox).

The implemented `Play route` command captures saved shared-board assignments for the selected existing
route, previews their exact ordered segment/template/version/variant mapping, then starts at the
route's beginning only after explicit confirmation and full preflight. Unassigned ordinary
segments keep their generator; assigned middle/final segments use the immutable captured boards.
Conflicts, missing content and unsupported unassigned configurations refuse activation before a
new sandbox root exists. Scene reloads retain one publication/root and normal segment/day rules;
editing library files cannot alter an active test. The selected board and assignment must be
saved and unchanged; the preview also freezes starting inputs. Cancel leaves the draft, scenes
and context untouched. Identical board copies are allowed, but multiple saved bindings for one
segment or conflicting contents with one template/version are refused.

Final arrival ends the one-route context and triggers the same draft/scene recovery as Stop;
only its fenced diagnostic root remains. Focused EditMode 20/20 and PlayMode 15/15 passed on
2026-11-20, including real Play-domain recovery, actual three-board travel and the existing
single-board/legacy paths. Player compilation passed with the Editor context absent. Independent
review passed with no material findings; technical delivery is complete as of 2026-11-20, without
claiming a new owner usability verdict. No campaign publication,
player-save change, route editing or persistent resume after Stop is part of this increment.

**Owner travel acceptance (2026-11-22):** The owner created the first three maps, used Play route
and reported that the journey worked well. This accepts that delivered fixed-assignment travel
exercise, without claiming new automated results, pool behavior or board-balance acceptance.
The separate seed-7/Shambler10 Check board TimeLimit report remains unresolved; the successful
journey does not turn incomplete solver evidence into a proof.

### Segment Pools And Resource Panel Plan - 2026-11-22

This documentation-only revision follows the
[accepted pool and resource amendment](GameDesignContract.md#segment-map-pools-and-resource-balance---accepted-amendment-2026-11-22).
It replans remaining M6.10a/b work and adds M6.10c; none of these features is implemented by
changing the plan. The completed one-route increment above retains exact assignments and its
duplicate-binding refusal until pool support is implemented and validated.

**Pool definition and selection.** One segment has at most one authored source: a fixed exact
assignment or an explicit, nonempty versioned pool of distinct template/version/variant tuples.
Each entry has equal probability, regardless of its file name, board size or resource count.
One entry is fixed; no authored source means the existing generator. An empty configured pool,
missing entry, duplicate tuple or conflicting publication blocks activation rather than removing
the entry, changing probabilities or falling back to generation. Multiple old assignment files
remain conflicts, not implicit pool membership. Shared-board pools do not alter strict legacy
landmark/Radio Tower selection or create new routes, days or mechanics.

Before accepting a new leg, freeze its pool publication, order entries canonically and derive
one choice per pooled segment from the stable seed/run/leg/traversal/segment identities under
a versioned selection policy. Persist that full plan with the leg before runtime composition.
Retries, scene reload and Continue reuse it, including not-yet-visited segments. Generation and
cosmetic RNG streams remain unchanged. Later membership/content edits create new publications
for future legs, not new choices for an existing leg. Pin exact old selections and retain their
artifacts; missing archives fail safely. M6.10a must specify actual DTOs, algorithm and compatible
old-save handling before code, without hiding ordinary choices in `ActiveLandmark`.

**Authoring workflow.** M6.10b adds an explicit segment source selector, pool membership list,
exact candidate/variant editing, independent dirty/undo/save/reopen behavior and activation
preview. Preview shows the full candidate set, equal probabilities and the seed-selected entry
for each segment; Start uses that same captured selection plan. A preview can be cancelled or
repeated without consuming randomness. Fixed assignments stay available. The UI reuses the
current board library, route chooser, launcher and recovery boundaries rather than a second
grid editor. Saving a board alone never adds it to a pool or changes an active publication.

**Resource balance panel.** M6.10c supplies a compact side panel, with an accessible stacked
layout in narrow windows, for board/variant, selected pool and entire selected route. Use the
actual reward definitions and item/tool bindings, including current and retained content IDs;
count each spawn once. Display item counts and Food yield, nominal Health restoration and tool
instances/initial charges separately by tool definition. Keep starting Food/Health/equipment
separate from map supply. Conditional rewards, unknown definitions and stale/invalid drafts
are marked explicitly; this is not a solver, reachability guarantee or automatic balance score.

For a pool, show per-candidate supply and minimum/arithmetic-mean/maximum for one draw. For a
route, sum one draw's values per segment; never sum all alternatives into playable supply.
For example, a segment with equally likely Food yields 10 and 30 has min/mean/max 10/20/30;
adding a fixed segment with Food 5 produces route estimates 15/25/35, not 45. These are gross
authored amounts, not net gain after movement/action costs; healing reports nominal restoration,
not assumed effective healing at a particular Health. Extrema for different resources need not
occur in one combination. Reusing a template on two segments counts two independent placements;
duplicate files are not additional pool entries or extra resources.

Unassigned generated segments require the exact seed/address/configuration snapshot for concrete
totals. Without one, show those segments as unknown and the rest as a partial authored subtotal.
Do not silently omit them or invent generator averages. A frozen seed preview may show exact
selected-route supply separately from the pool estimates. Edits, undo/redo, variant switches and
membership changes refresh the panel without Play Mode, solver calls, RNG changes or writes.

**Delivery gates.** M6.10a: canonical deterministic choice, equal-probability mapping, publication
preflight, atomic pinning and old/new isolated-save compatibility. M6.10b: explicit membership
round-trip/undo and seeded multi-board travel without rerolls or active-context replacement.
M6.10c: catalog-grounded counts, hand-calculated pool/route aggregates, repeated-placement and
unknown/generated cases, plus native wide/narrow update/undo checks without changing the draft.
Exact source/test paths are frozen for each implementation ticket, not granted by this plan.
Weights, adaptive odds, no-repeat rules, production publication, balance simulation and the
separate Check board fix require their own scope.

### M6.10a - Immutable Pool Publications And Run Schema 6

The pure [publication reader/archive](../Assets/Scripts/Core/Generation/BoardPoolPublication.cs)
accepts an exact world JSON, a schema-1 route manifest and detached schema-2 shared-board JSONs,
using the existing prototype authoring catalog. It does not read a directory or activate content.
All candidates must pass the owning template, variant, catalog and segment/configuration checks,
not just the candidate selected by a particular seed. Identical duplicate template files are
idempotent; conflicting payloads under the same template/version or repeated entry tuples fail.

The manifest has exactly these root fields: `schemaVersion` (1), `publicationId`,
`publicationVersion`, `worldDefinitionId`, `worldVersion`, `edgeId` and `sources`. Each source
has `segmentId`, `generationConfigurationId`, `generationVersion`, `poolId`, `poolVersion` and
`entries`; each entry has `templateId`, `templateVersion` and `variantId`. A fixed source requires
`poolId: null`, `poolVersion: 0` and exactly one entry. A named pool requires a positive version
and at least one distinct entry. An absent source retains the supported existing ordinary
generator; an empty configured source or an unsupported unassigned configuration fails preflight.
This shared-board manifest does not relax strict schema-1 landmark placement or replace Radio Tower.

Canonical entry order is ordinal template ID, numeric template version, ordinal variant ID.
Sources are normalized by segment ID. SHA-256 hashes use canonical JSON object-property order
and retain semantically significant array order; the publication hash covers the exact world,
normalized manifest and referenced exact template hashes. Pool hashes include their identity,
version and canonical tuples with exact template hashes. Formatting, file order, duplicate
identical files and candidate UI order therefore cannot change selection or publication identity.

Selection policy `hallowblaze.segment-pool.v1/1` creates a fresh existing PCG32 addressed stream
from the root seed. `RandomStreamProvider.StreamId` length-frames, in order: policy ID, policy
version, run ID, leg ID (the traversal identity), edge ID, invariant-culture day, segment ID,
publication ID/version/hash and pool ID/version (`fixed`/0 for fixed sources). Existing
`NextInt(0, count)` uses rejection sampling for equal probability without modulo bias. A singleton
selects index zero. Generation, cosmetic and other gameplay stream cursors are never advanced.

[RouteBoardPlan](../Assets/Scripts/Core/State/RouteBoardPlan.cs) retains publication/world/policy
provenance and all selected exact template, variant, hash and source-pool values in segment order.
The optional selector on [RouteTravelService](../Assets/Scripts/Core/Session/RouteTravelService.cs)
pins this whole plan in the same checkpoint as the newly allocated leg, before any board can be
composed. Failed validation or save rolls back both; retry repeats the same traversal identity
and choices. Default callers remain unchanged and do not select pools.

Run schema 6 adds required nullable `boardSelectionPlan`; its strict DTO/mapper preserve all
previous travel, equipment, landmark and RNG data. Readers for schemas 1-5 retain their original
meaning and import no plan, including for unvisited segments. Null remains valid for generated
or legacy travel; a missing field or malformed non-null plan is not repaired. The plan survives
intro, progress and isolated save/Continue, then clears with leg completion/reset. Profile schema
2 is unchanged. No mid-board state or ordinary `ActiveLandmark` record is introduced.

The append-only in-memory `BoardPoolPublication.Archive` registers only fully preflighted
immutable publications and validates every identity/hash pair before mutation. It keeps old
versions when a new pool is registered; resolution uses the saved publication/version/hash and
refuses missing archives without a generator/newer-version fallback. Each authored resolution
creates detached board state using the current full address. Session `BoardAddressFactory`
remains the seed/address authority; callers must obtain and validate the request there.
The caller must retain and supply the exact archived world/manifest/template artifacts. No
filesystem publication writer, automatic library registration, production activation, current
launcher opt-in or persistent post-Stop Editor Continue is supplied by this foundation.

**Validation (2026-11-22):** The new pool/state/persistence/archive fixture passed 38/38, including
full preflight refusals, deterministic order/RNG isolation, old/new round-trip, actual failed
filesystem checkpoint/retry, retained unvisited choice after a newer pool publication and atomic
archive refusal. Final combined pool/DTO/storage/travel/landmark verification passed 192/192
with no skipped tests or unexpected error diagnostics. Independent Reviewer PASS found no
material issues; a frozen golden selection-policy vector remains a non-blocking coverage gap.
These are isolated domain tests, not a new pool-UI or actual pooled gameplay acceptance claim.

### M6.10b - Explicit Route Sources In The Board Editor

The existing Board Editor now has a separate **Route Sources** foldout. Choose an external
board library, create a publication with an explicit existing route and stable publication ID,
then select its segment and **Generated**, **Fixed** or **Pool** mode. A new publication starts
with explicit generated defaults; it does not infer pool membership from saved maps or multiple
old assignment files. Existing fixed-assignment Check/Play/Play route operations remain separate.

Fixed sources hold one exact saved template/version/variant. Pool sources expose compatible
exact saved candidates by their saved board filenames, version and variant. Technical IDs remain
in tooltips and preview details, not as the primary map label. The candidate popup is flat;
displayed slashes must not become Unity submenu separators. Membership and preview use the
same captured display names. Refresh or reopen an existing pool to refresh library names;
renaming a file does not change tuple identity, publication hash or seeded choice.
Pool sources include add/remove commands, entry counts and equal probabilities. Selecting
Fixed from a multi-entry pool clears that candidate set into an invalid empty fixed draft,
rather than choosing an arbitrary winner; undo restores the old set. Empty configured sources,
duplicates, missing versions/variants and incompatible candidates block Save/Start. Refresh
updates available maps but refuses changed content under an existing template/version key.
Saving/forking a board alone never changes membership. Pool undo/redo and dirty state are
independent of the grid; keyboard undo/redo and Save target the panel last clicked.
The pool also has its own Save As command and Ctrl+Shift+S route, so a conflicted or relocated
draft can be retained in a new guarded file without discarding its history.

The pool's Save/Open icons operate on its own document through the same guarded atomic store
and file fingerprints as board drafts. Source edits allocate a new publication/pool version
relative to the last saved checkpoint, including after undo into older history. The authoring
file is an Editor-only envelope with `authoringSchemaVersion: 2`, a `publication` containing
the unchanged domain schema-1 manifest, exact `worldJson` and `templateJsons` snapshots.
Its `poolVersions` ledger retains the highest saved version even after a source is removed;
recreating a pool after Generated/Save/Open cannot reuse an earlier identity/version. The reader
also accepts the initial envelope schema 1 and explicit raw manifests.
Reopen retains these artifacts instead of rebinding same-version references to current files.
Raw domain manifests may be imported explicitly against the chosen current library. Save and
activation recheck live library availability/content; external drift is reported, not substituted.
Refresh tracks live availability separately and never erases old snapshot evidence when a map
is missing, including after a failed save. A changed same-version map cannot be admitted by
removing and later restoring its file.

The panel's Play icon previews the route, publication/version/hash, all generated/fixed/pool
sources, every candidate and its equal probability, the seed-selected exact choices and starting
resources/equipment. Cancel does not write, publish or change either document. Start uses those
captured strings and cloned inputs. A stable sandbox run ID derived from the publication hash
keeps identical publication/seed previews repeatable under the existing run-addressed policy;
normal production run IDs and RNG are unchanged.

The Editor-only context pins the entire plan in its initial run before bootstrap's checkpoint
and any board composition. Generated entry and pooled middle/final boards use real gameplay
reloads, one fenced save root and exact full addresses. The root also retains the captured
world/manifest/templates for diagnostics. Final arrival revokes the context; Stop restores
scene setup plus both draft histories and never grants persistent post-Stop resume. Player
schemas remain run 6/profile 2, with no new production activation or legacy landmark records.

**Technical evidence (2026-11-23):** Native source-mode/add/keyboard undo/redo checks passed at
1280 and 640 pixels. Pool Cancel/Start/Stop and actual Edit/Play/Edit recovery passed. Real
generated -> pooled -> pooled travel passed, including an injected intermediate checkpoint
failure and retry without reroll or a second command cost, exact saved choices, independent
board state, retained tool charges and one final day commit. Adjacent fixed/shared/legacy
regressions and actual Player compilation/exclusion passed. Before the display-only naming
correction below, aggregate
verification passed 195 EditMode cases with zero failures and two explicitly skipped existing
camera/Untitled prerequisites; sandbox PlayMode passed 33/33. Independent Reviewer PASS closed
the retained-artifact, recreated-pool-version and Save As findings. Native Ctrl+Shift+S dialog
coverage and Save As with nonempty membership remain non-blocking test gaps; transaction,
conflict and replacement-root recovery are tested through the same window save API.
**Owner feedback (2026-11-23):** The owner reported that generated-entry and pooled middle/final
travel appeared to work and recognized that repeated runs with the same test seed retain the
same choices. The remaining reported issue was the candidate list showing generated technical
IDs instead of saved map names. This label correction does not change IDs, membership or RNG;
it is a display-only correction, not a new full acceptance claim.
The naming correction passed focused EditMode verification 3/3: filename/rename identity,
native 1280/640 controls and immutable preview/Cancel/Start/Stop recovery. Preview retains exact
variant IDs even when separators produce the same flat popup label. Independent Reviewer PASS
closed that separator-collision finding; the earlier gameplay gates were not rerun for this
display-only change.

**Owner acceptance (2026-11-24):** The owner confirmed that the corrected map names make sense
and the result looks sensible. Together with the earlier reported generated/pooled route
exercise, this closes M6.10b's new pool-workflow usability gate. This is not a fresh automated
run, a claim that every manual scenario was exercised, balance acceptance or production
activation. The closeout changes documentation only.
Resource aggregation M6.10c and the separate Check board TimeLimit stay open.

### M6.10c - Read-Only Resource Summary

Implementation started on 2026-11-25 at the owner's request. The existing Board Editor has a
compact **Resources** panel above the inspector, stacked below the canvas in narrow windows.
Its **Board**, **Pool** and **Route** views retain separate meanings:

- Board counts the current unsaved draft and selected variant, or the selected segment's
  captured map. When both sources exist, **Draft** and **Segment map** select the source
  explicitly; without an open draft the segment map is shown directly. A fixed source shows
  its exact saved template/version/variant, including resource details, while a pool shows
  the test seed's selected map. An uncaptured generated map remains unknown. The source and
  saved map name are labelled; inspecting a map does not open or replace a draft. Painting,
  deletion, undo/redo, variant and segment/source changes refresh the corresponding values.
- Pool counts one draw from the selected Route Sources segment's exact captured
  template/version/variant entries. It shows minimum, arithmetic mean and maximum, not the
  sum of all alternatives. Candidate details retain saved names and exact IDs in tooltips.
- Route sums one contribution per ordered segment. Fixed placements contribute once each,
  including repeated placements of the same template. Food alternatives 10/30 plus a fixed
  five produce 15/25/35. Separate resource extrema need not describe one achievable combination.

Counts come from physical entities and authoritative Food, first-aid, digging and tool
definitions, not prefab names or duplicate item/source bindings. Food is gross nominal supply;
Health is nominal restoration before caps. Hidden supply and digging-required cache rewards
are annotated. Axes count as reusable units with no charge total; finite tools retain separate
initial-charge totals. Starting Food, Health and equipment remain a separate row. Unsupported
rewards and invalid source data are explicit, never a complete zero or a stale successful result.

Generated segments start **Unknown**. The refresh icon explicitly captures their actual
production-generated snapshots for the sandbox's complete run/leg/route/segment/configuration
address and seed; repaint never generates a board. These seed-conditioned values may then
contribute to the estimate. The separately labelled seed-selected total uses the exact pool
choices shown by the existing preview. Changing the seed, world, captured templates,
membership/publication or reward definitions discards generated snapshots. Remaining known
segments are labelled a **partial authored subtotal**, never the whole route.

Saved route candidates do not silently follow the open board draft. Explicit library Refresh
continues to reject same-version content drift and reports missing saved maps while retaining
their captured evidence. Resource inspection does not refresh the filesystem library, change
history/selection/RNG, publish a test context, start Play, or write saves. It does not calculate
reachability, actual collection, effective healing, turn costs, net Food or difficulty, and
does not change the separate Check board solver.

The narrow implementation checks passed six focused EditMode cases, including native 1280/640
GUI-point captures, pointer tabs, edit/undo/redo and variant refresh, independent captured-map
supply, invalid membership recovery, missing-map warnings and seed-snapshot invalidation.
Broader regression validation and independent review are recorded in the owning
[M6.10c card](TechnicalRoadmap.md#m610c---resource-balance-panel-for-boards-segment-pools-and-routes).
Technical verification completed on 2026-11-25: 202 passed, zero failed and two explicitly
skipped existing scene prerequisites; independent re-review PASS closed both error-handling
findings. No fresh PlayMode or Player-compilation result is claimed for this Editor-only change.
The later Fixed-map display correction passed the complete live window fixture, 42/42 with
zero failures or skips, and independent read-only review PASS. This does not rerun the earlier
202-case authoring result or turn its two skipped prerequisites into passes.

**Owner acceptance (2026-11-25):** After reporting correct route recalculation and exercising
the corrected individual-map display, the owner reported that it appears to work and authorized
continuation. This closes M6.10c's practical usability gate and completes the delivered M6.10
editor/sandbox scope. It is not a measured balance verdict, a claim that every manual scenario
was exercised, production campaign activation or a fix for the separate Check board TimeLimit.
This acceptance closeout changes documentation only.

### Expedition Authoring Quick Reference

Use the Route Sketch Editor to arrange nodes, connect directed roads, and order the board
segments on each road. Save revisions outside the project. Compare paths by both road count
and board count: one road may contain several boards. Open a segment in the Board Editor to
bind a saved template and exact variant to it. Saving a template alone does not assign it to
any segment. Changing only road labels or biome choices does not change assignment identity.
After a structural edit, save a new sketch revision, choose the board library, then use
`Carry Assignments From Revision` and select the earlier sketch file. The editor copies exact
template/variant bindings only for segments that retain their directed road, configuration,
and landmark role. The report lists skipped targets; neither the old files nor existing
assignments in the new revision are overwritten.

Use `Preview Expedition` in Route Sketch to inspect the whole graph. The preview lists every
segment without a saved assignment and distinguishes generated boards from the built-in Radio
Tower landmark. `Play Expedition` uses the captured sketch and assignments, starts at the
sketch's start node, and lets the player choose roads at every arrival until the goal or death.
Refresh the preview after saving new assignments. The run and profile are isolated from normal
play. `Stop Test` ends the sandbox; use a new launch to start over. `Play Path` is still available
for a fixed itinerary. Neither mode publishes the sketch or requires a ten-day graph.

In the selected segment's inspector, enable `Teach Movement Cost` or `Teach Eating` where
the board gives the player a chance to take a step or eat. The cards appear only after a
successful turn with the matching effect, and closing a card acknowledges it in the current
profile. The prototype's first board has both options. The flags do not change saved
assignments, generation, or pool choices. For custom art, import sprites at Resources keys
`Tutorial/Movement` and `Tutorial/Food`; without them, the cards use existing game sprites.

| Shared-board element | What to account for when placing it |
| --- | --- |
| Snow, Desert, Swamp, Asphalt | Each step takes one turn. Stepping onto Desert doubles the normal Food cost. Stepping onto Snow increases footstep noise range by one; the other painted floors do not. |
| Shambler and Listener | The Listener reacts to noise. The bounded solver does not model its behavior; a direct replay can still prove an exit. |
| Ground Stone | A finite pickup. Do not count the same spawn as both starting inventory and board supply. |
| Blueberries, raspberries, carrot | Visible Food pickups worth 10, 5, and 15 Food respectively. Placed supply is not guaranteed collection. |
| Shovel, Buried cache, Diggable ground | The shovel must be picked up and has finite charges. It cannot dig on Asphalt; a blocked attempt spends no turn, Food, or charge. A cache is hidden until excavated. Diggable ground is walkable and digging can create a temporary pit. Cache rewards are conditional, not starting Food. |
| Exit | Check that at least one exit can actually be reached with the chosen starting resources. A mandatory exit cannot depend on a randomly found tool. |

`Check board` evaluates the selected variant with its current starting settings. An exit
proved by replay is stronger evidence than item counts. `Manual check required` for
unsupported Listener or shovel interactions is not a failed board or an exit guarantee;
inspect the unchanged variant in isolated play after confirming the warning. Keep gross
painted supply separate from costs, optional pickups, and unknown generated supply.

The sketch's `Road Biome` is set per direction. The A/B path comparison shows each road's
biome both when choosing the next road and beside the destination it reaches. Forest and
`Not selected` keep the default floor. Cold zone ordinary floor takes on the snow appearance
even when painted by hand. In isolated play, stepping onto this floor also increases footstep
range by one, just like stepping onto a painted Snow tile. Sound still follows walkable paths.
Tiles painted with Snow, Desert, Swamp, or Asphalt keep their own appearance. The four brushes
do not establish four route biomes, generation rules, or resource expectations. Legacy
landmark templates retain their own palette and validation rules.

In `Compare Paths`, select an origin and add one or more consecutive roads. `Play Path` ends
after the last selected road, even if it stops before the sketch goal. For example, select only
the road from Shelter to Forest Start to play its three opening boards without changing the
goal at Radio Tower. Full graph validation still applies to `Preview Expedition`. Before `Play Path`, use
`Choose Board Library` to select the library containing the saved assignments. In the preview,
check how many board visits use saved assignments, then verify the expected template and
exact variant on each intended authored segment. Repeated visits count separately. A
generated board or a built-in landmark without an assignment does not count as assigned.
The saved-board supply line counts gross Food and nominal Health from those exact variants.
Repeated visits count again. Conditional cache rewards are included and flagged; generated,
unassigned landmark, or unsupported supply is unknown, not zero. This is not a forecast of
collected supplies, effective healing, or net gain after actions.
With no library selected, the preview states that saved assignments are not included.
An intentional run without assignments is still allowed. Neither check publishes the world
or modifies player saves.

For a single directed road, choose its library and use `Preview Atlas Supply`. This does not
require a complete path or start Play Mode. `Play Path` shows the same preview for each road;
the saved route-source preview shows it for the entire pool route, not just the seed's draw.
Unlike gross saved-board supply, the atlas preview counts initially visible items by family,
not Food points or nominal healing. It ignores hidden caches. Fixed segments use their exact
saved variant, pools consider one choice per segment across all saved candidates, and supported
generated segments use their validated budgets. A band is shown only when the full range fits
it. `Possible` identifies a family whose range spans bands; `Low` can include zero. A segment
without verified bounds makes the road preview `Unknown`, not zero. With no library, the result
describes the unassigned route only. Previewing does not publish draft assignments to the atlas.

See the [content-preparation roadmap](TechnicalRoadmap.md#content-preparation-before-owner-authoring---2026-12-09)
for the status of the current preparation and its separate campaign gates.

### Manual Checks For Content Preparation

These checks cover the changes through `97dd032` on `M8/ContentPreparation`. Use a
graphics-enabled Unity Editor in Edit Mode with the Console open. Set aside about 30 minutes.
Run the checks on detached test drafts; do not edit the prototype publication, rebuild the
accepted prototype trial, or use these drafts as the final expedition.

**One fixture.** Create a new external test folder for the sketch and a separate board
library. In `HallowBlaze > Authoring > Route Sketch`, use `Copy Prototype`. Add two
temporary nodes, B and C; use an existing node as A. Set C as the goal. Create A to B with two
boards (`Cold zone`), B to C with one board (`Forest`), and B to A with one board (`Not selected`).
Set A as the path origin. In the first board of A to B, use `Target in Board Editor` and prepare
a shared board with a short, clear route to an exit. Put ordinary floor and at least one tile
painted with `Desert` next to that route so both are visible in Play Mode. Set the Board Editor's
external draft folder to the test library, save the template, and use `Save exact assignment`
for its selected variant. Leave this saved variant open in Board Editor for checks 1 and 2.
Leave the other segments unassigned.
Use the same starting settings throughout (for example seed 64, Health 100, Food/Satiety 100,
no axe). If you reuse an existing fixture, adjust the expected counts to its actual board visits.

**Unsaved Draft prompt.** In checks 1 and 2, both `Target in Board Editor` and opening a
saved entry can prompt about an unsaved assignment. Choose `Discard` only if the template
still shows `Saved` and the only pending change is the test target. This discards the pending
selection, not the saved template or assignment. If the template shows `Modified`, cancel
and resolve the board edits before continuing.

1. **Directed biomes and reopening.** In `Compare Paths`, build Path A as A to B to C and
  Path B as A to B to A to B to C. Check the biome on each choice in the next-road picker
  and on each step in both summaries. Expect `Cold zone` in both forward visits, `Forest`
  into C, and `Not selected` on the return to A, not the biome of that destination. Save
  and reopen the external sketch. Set `Origin` back to A first, then rebuild both paths
  and check each road's biome as you add it. Target the first segment of A to B in Board
  Editor and check `Road Biome: Cold zone`.
2. **Board canvas only.** On the saved variant already open in Board Editor, with the cold
  segment targeted from check 1, expect `Snow` on the canvas toolbar, white ordinary floor,
  and the same orange Desert tile.
  The inspector and cell tooltip must still identify the ordinary tile as `legacy.floor`.
  Turn off `Assign To World Segment`: the `Snow` label and white preview should disappear.
  Target the cold segment again: they should return. None of these target changes should
  mark the saved template `Modified` or change the brush selected in the palette. With the
  cold segment still targeted, open its saved assignment from `Saved Boards` in the same
  test library. Handle any `Unsaved Draft` prompt as above, including when retargeting the
  cold segment. Verify that `Play route` is enabled without saving a new assignment.
3. **Assigned variant and one road.** With the exact saved assignment open, use
  `Play selected variant`. Expect the ordinary floor to be snowy and the Desert tile to
  remain orange. Walk on both: each step takes one turn. The Desert step spends twice its
  normal Food cost. The snowy step has a one-cell larger noise budget than
  the Desert step. Use `Stop local test`, then use `Play route` from the saved
  assigned board. Check that the preview names the exact template/version and variant for
  the first board and `Generated` for the second. Start, exit the first board, and check
  that the generated second board is also snowy. Stop before starting a different test.
4. **Library, counts, and Cancel.** Clear the Route
  Sketch board library and choose `Play Path B`. Expect a missing-library notice,
  `Boards with saved assignments: 0/6`, and `Generated` at both visits to the first board of
  A to B. Cancel: Unity should stay in Edit Mode with the sketch and path unchanged. Use
  `Choose Board Library` to select the test library and open the same preview. Expect no
  missing-library notice, `2/6`, and the same exact template/version and variant at both
  visits. Check the ordered road/board list, then cancel.
5. **Transition and recovery.** With the library still selected, start Path A (three boards,
  `1/3`). Exit the two cold boards: both should be snowy. On arrival on the generated Forest
  board, ordinary floor should return to its default appearance and the run should continue
  with the resources left over from the previous road. Use `Stop Test` in Route Sketch before the
  final exit. Unity should return to Edit Mode with the same sketch, selections, and library;
  the next preview should be available without a leftover sandbox warning.

**Ordinary game control.** If isolated test player storage is already available, after
stopping the sandbox launch the existing game normally from `Menu`, without an authoring
launch command. Enter an ordinary prototype board and confirm that the cold sketch has not
changed its default floor. Otherwise mark this `Not run`; do not overwrite or reset a real
player profile. The legacy Radio Tower regression belongs to the focused team checks; it does
not require repeating the full prototype trial.

**Report.** For checks 1-5 and the ordinary game control, provide `PASS`, `FAIL`, or `Not run`.
For a failure, include the step, what actually appeared, and the sketch road/board or seed;
attach a screenshot for a visual difference or the first relevant Console error if available.
Checks 1-5 are the manual authoring gate for this package, not acceptance of biome mechanics,
the world publication, or the expedition. Compilation, focused automated regressions, and
any deferred ordinary-game control remain separate team checks.

### Editor Reference Walkthrough And Delivery Gates

The read-only M6.7 audit uses the existing
[Radio Tower template](../Assets/GameData/Landmarks/radio-tower-template.json),
[assignment](../Assets/GameData/Landmarks/radio-tower-placement.json) and
[world](../Assets/GameData/World/prototype-world.json): `world-1/1`,
`road.ridge-radio-tower`, `forest.ridge -> landmark.radio-tower`, segment 5 of 5
`segment.ridge-radio-tower.arrival`, configuration `landmark.radio-tower.board/1`,
template `landmark.radio-tower/1`, explicit assignment variant `base`. Each of `base`,
`east-guard`, `north-push` contains 29 entities, two item bindings, plate 127 and gate 136 linked
by `A`. Mandatory exit 151 is at **3.6**, optional exit 146 at **6.5**, start 1 at **1.1**.

Open must retain all three variants and the placement's exact identities. The existing live
Radio Tower still uses M6.6's pinned/random selection policy; the editor's fixed-variant policy
does not rewrite it. Saving a fork changes no placement; assigning this landmark to an earlier
segment still fails. Future ordinary boards use the M6.9c/d adapter instead; they do not relax
this landmark restriction. Selecting a valid segment cannot register new content without the
M6.10a loader prerequisite.
This audit verifies the design against existing schema/source/JSON, not an implemented UI,
new codec round-trip, live launch or a new solver run.

Implementation is sequenced as **M6.8a document/codec -> M6.8b window -> M6.9a isolated-launch
prerequisite -> M6.9b landmark local test-play -> M6.9c ordinary data contract ->
M6.9d ordinary authoring/local test -> M6.10a segment loader/publication prerequisite ->
M6.10b assignment UI/integrated acceptance**. The exact closed path lists, dependencies,
acceptance criteria and required EditMode/PlayMode/manual checks live in the corresponding
[roadmap cards](TechnicalRoadmap.md#m68---grid-painting-object-properties-and-validated-template-saves).
M6.8a/b and M6.9a are accepted. M6.9b is technically implemented and remains Active for review
and the owner's usability decision. M6.9d/M6.10 cannot become Ready until M6.9c freezes their ordinary-format
and closed-path prerequisites. The Lead implements/tests; owner exercises decide usability.

### M6.8a Document Backend

The owner authorized implementation on 2026-11-13. This stage provides a callable Editor-only
backend, not a painting window, route chooser, publisher or test launcher. The runtime readers,
rules, current Radio Tower assets and player schemas remain unchanged.

- [BoardTemplateDocument](../Assets/Editor/BoardAuthoring/BoardTemplateDocument.cs) owns one
  template or separate placement snapshot with per-document path/file fingerprint, dirty state
  and detached undo/redo. `Edit` commits one cloned change; invalid edits stay in memory and
  block `ToJson`/Save. `NewTemplate` is deliberately incomplete. `Fork` changes template and
  configuration identities; Save As does not. `CanLeave` checks explicit Save/Discard/Cancel
  consent without silently replacing a document.
- [BoardAuthoringJson](../Assets/Editor/BoardAuthoring/BoardAuthoringJson.cs) retains all known
  fields, all variants and optional absence/null. Structured, invariant UTF-8 serialization
  sorts schema fields/collections deterministically and re-decodes output through the current
  template/placement readers before a transforming save.
- [BoardAuthoringValidation](../Assets/Editor/BoardAuthoring/BoardAuthoringValidation.cs)
  adapts constructor errors and full `LandmarkBoard.Validate` reports for every constructed
  variant. Diagnostics are blocking errors, preserve original messages/codes and carry available
  field/variant/entity/cell context; no guessed coordinates or copied game rules.
- [BoardDocumentStore](../Assets/Editor/BoardAuthoring/BoardDocumentStore.cs) requires an
  explicit external draft root, separate from project and persistent player data. Project files
  and explicitly registered external publications open read-only. Only unpublished `.json`
  drafts within that root may be written; parent traversal/reparse-point paths and Windows
  device/extended-length aliases are rejected before protected-root comparisons and I/O.
  The store is currently Windows Editor-only; macOS/Linux and Player platforms are refused
  before filesystem access instead of assuming their case-sensitivity. Windows comparisons
  use handle-resolved Volume GUID paths for existing files/ancestors and append only missing
  path components, so drive letters, casing and short-name aliases cannot conceal a protected
  directory/file. SUBST, network and unresolved
  drive mappings are refused rather than assumed separate; only resolvable local volumes are
  supported on Windows. Existing parent chains are checked for reparse points before I/O.
  Existing Save As targets require consent plus their previewed byte fingerprint. A sibling
  temporary file is flushed and checked against validated bytes, target/document changes and
  cancellation are rechecked immediately before atomic installation, and only actual success
  updates the saved path/fingerprint. Conflicts/errors leave dirty data and undo history intact.

Use `OpenTemplate`/`OpenPlacement` for file-backed documents and `Save(document)` for their
current target. New/Fork/Save As supplies a target explicitly; capture an existing target's
fingerprint for its overwrite preview. A rejected Open throws before returning a candidate,
leaving the caller's current document untouched; M6.8b owns the corresponding diagnostic view
and navigation UI. Placement serialization here does not register or activate an assignment.
File-operation injection exists only for deterministic fault tests and must obey the documented
atomic-install contract. Like other Editor operations, document/save calls are synchronous;
this is not a cross-process transactional publishing service.

Focused coverage is [BoardAuthoringDocumentTests](../Assets/Tests/EditMode/BoardAuthoringDocumentTests.cs),
using external disposable directories and unchanged source fixtures. The Editor assembly is
excluded from Player compilation; no player save, scene, prefab or package is modified.

### M6.8b Visual Board Window

Open **HallowBlaze > Authoring > Board Editor** in the Windows Unity Editor. The
[window](../Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs) uses the M6.8a document/store,
the unchanged ten-entry Radio Tower catalog and existing prefab/animation sprites. It neither
opens a gameplay scene nor starts Play Mode, assigns a route or publishes a template.

Choose an external local **Draft Folder** before opening/saving files. Project templates open
read-only: use **Fork** with new template/configuration IDs to start an unpublished copy.
**New** creates an incomplete base variant; it deliberately does not invent exits, allowed
content, budgets or pressure links. **Save As** retains every identity and variant and does not
make a read-only publication writable. Only fully validated schema-1 templates can be saved.

The canvas uses horizontal X, vertical Y, north at the top and **0.0-7.7** coordinates.
Select, Paint and Erase operate on the explicit occupancy layer; the inspector displays every
occupant at a selected cell. A player-start paint moves its existing ID rather than duplicating
the start. New entities get unused IDs; replacement preserves the replaced ID. Painting an item
or pressure terrain adds its required binding with explicit editable defaults, never a new rule.
Content excluded by the configuration must first be enabled under **Board / Allowed Content**;
painting does not silently broaden the configuration.
Painting also rejects a content/active-layer mismatch instead of editing a different layer.
An accepted pointer gesture captures its mode, layer and content; subsequent keyboard/palette
changes cannot turn that already accepted paint into an erase or another brush.
Pointer selection, keyboard selection/Enter/Delete and undo/redo execute in accepted input
order through the same scheduler. A pointer's target is retained separately from the inspected
cell, so delayed property edits commit against the original entity before selection changes.

**Cell** edits IDs/positions, item identity/source/observability and pressure links/rules.
**Board** edits supported identities, ranges, allowed content and resource budgets.
**Outcomes** edits/adds/removes named exits and optional/mandatory-tool declarations. Optional
fields expose Absent / None / Value without normalizing untouched data. Referenced removal or
renaming lists affected paths and requires confirmation; the entity/bindings change atomically
in one undo record. Renaming a referenced Link ID updates its linked plate/gate bindings in the
current variant after consent; renaming a Spawn ID updates its guaranteed-tool outcome
references. Cancellation changes neither data nor history. Deletion also identifies retained
textual dependants that may need repair, rather than silently rewriting or cascading them.
Outcomes are template-wide, so changes are validated against every variant;
the editor never repairs another variant or silently rewrites its IDs. Variant/selection changes
are free and do not enter undo history. A diagnostic selects its known variant/cell/layer and
inspector section; unavailable context is not guessed.

Pointer clicks and native keyboard controls share the same operations. With canvas focus,
arrows select a cell, Enter applies the active gesture, Delete/Backspace erases its active layer,
S/P/E selects the mode, L cycles layers and 1-9/0 selects palette entries in display order.
Ctrl/Cmd+N, O, S, Shift+S and D invoke New, Open, Save, Save As and Fork; Ctrl/Cmd+Z and
Y/Shift+Z undo/redo outside text-field editing. Enter submits the New/Fork identity form and
Escape cancels it. Ctrl/Cmd+1/2/3 opens Cell/Board/Outcomes; Alt+Insert adds an outcome,
Alt+Up/Down selects one and Alt+Delete requests its confirmed removal. Toolbar commands,
pointer gestures and inspector-context changes commit pending delayed fields before executing.
All icon buttons have tooltips. Narrow windows stack
the palette/canvas/inspector in a scrollable layout instead of overlapping them.
The working group is horizontally centered with a bounded width; the scrollable inspector
uses at least the canvas height rather than a fixed short strip, including in wide windows.
Deferred actions use the originating window/document's scheduler. Disabling/closing that
window cancels its queued actions, and replacing its document invalidates old callbacks before
they can mutate a retained snapshot or refresh an already detached native view.

Open validates a candidate before asking to replace the current document; failed/unsupported
imports show a diagnostic/path and leave both the original file and current edits/history intact.
If the accepted Save changes the opening candidate's bytes, Open re-reads it before adoption,
so its in-memory data and fingerprint match that saved file.
Dirty navigation requires Save / Discard / Cancel (an invalid draft can only Discard / Cancel).
Failed or cancelled Save cannot authorize navigation. Unity's native close uses the same dirty
state; failed native save or unexpected window destruction retains/reopens the document.
Editor-owned serialized/session recovery preserves invalid snapshots, file fingerprints and
undo/redo across window/script reloads. This is session recovery, not a crash-durable draft
format, a Play Mode launcher or permission to write invalid JSON.

[BoardAuthoringWindowTests](../Assets/Tests/EditMode/BoardAuthoringWindowTests.cs) exercises
coordinates/layers/IDs, atomic dependent deletion, all-variant saves, failed IO/navigation,
clean undo/dirty redo and close/reload recovery. Its shown-window smoke sends real pointer and
keyboard events at actual 1280px/640px window widths, checks nonblank canvas-selection pixels
and saves/reopens an external disposable draft without hand-editing JSON. Unity 6000.3.21f1
graphics EditMode validation passed 21/21 window cases and 200/200 with backend/schema/validator
fixtures, including same-file Open/Save, delayed-field tab switching, textual reference consent
and keyboard-only New/Cancel/Fork/outcome operations. Deferred pointer edits refresh the native
dirty flag and diagnostics immediately; the smoke scrolls the inspector to a visible Add button.
Rapid pointer/keyboard changes, palette/layer mismatches and close/document replacement before
queued edits are covered separately. Pending field -> pointer selection -> Delete and pointer
paint -> Delete/undo sequences verify target preservation, operation order and exact undo units.
Both XML output and the Editor log are checked for hidden
lifecycle/GUI/unhandled exceptions; a Passed counter alone is insufficient.
Asynchronous UI checks wait for concrete
Editor state within a time budget, not an assumed number of test-runner frames.
Screenshots/logs/XML are external temporary evidence, not production assets. This
does not claim human usability acceptance, Play Mode, route assignment or campaign activation.
M6.8b was accepted on 2026-11-13 after all material independent-review findings were corrected
and the final 200-case gate passed. The final re-review invocation failed with the review
service's `TypeError: terminated` during a reported GitHub disruption. The Lead completed
explicit self-review under the repository fallback policy; no independent PASS is claimed for
that final candidate, and neither provider switching nor validation waiver was used.

## Generic items and initial supply

`BoardItemSpawn` binds one non-exit item-layer entity to one textual instance ID,
item-definition ID, resource-family ID, optional authored fixed-source ID, and initial
observability flag. The definition ID must match the entity's `ContentId`. Instance IDs,
entity bindings, and non-null fixed-source IDs are unique within the board. Repeated
instances of one definition must agree on the resource family. The full instance identity
is the blueprint's `BoardAddress` plus the textual instance ID; it is not a Unity ID.

`InitialResources` is derived from the spawn descriptors and sorted by ordinal family ID:

- `ItemCount` counts all initial item instances in the family, including hidden content.
- `ObservableItemCount` counts only initially observable instances. Future observation
  logic must track subsequent actual reveals; total hidden supply must not be shown as
  observed atlas knowledge.

Counts are neither Food restoration amounts nor inventory stacks. One berry bundle is
one item. Exit markers never count as items. `AutomaticFoodReward` remains only existing
compatibility data and is not extended into the final item model. This module neither
collects items nor writes resource observations, taken-source state, or profile data.

## Budget dimensions

All `GenerationRange` bounds are inclusive, nonnegative targets. Construction alone does
not prove joint feasibility; M4.3 checks a candidate's measured compliance. M4.4 generates
a candidate against these targets and explicitly rejects unsupported joint budgets.

| Field | Unit / contract | Intended pressure |
| --- | --- | --- |
| `PathLength` | Shortest required start-to-exit path in cardinal moves, ignoring actors; `1..63` | Travel/resource cost without increasing board size |
| `BranchPoints` | Traversable cells with at least three traversable cardinal neighbors, ignoring actors; `0..64` | Alternate lines and maneuvering space |
| `ObstacleCount` | Occupied obstacle-layer cells; `0..64` | Constrained movement and choke points |
| `EnemyCount` | Initial enemy actors; `0..63`, reserving one actor for the player | Threat density, never the sole difficulty control |
| `MaximumConcurrentThreats` | Upper target for distinct enemies threatening one cell in one intent phase; `0..EnemyCount.Maximum` | Overlapping readable intents |
| `MinimumSafeStartMoves` | Lower target for legal non-threatened cardinal first-step destinations; `0..4` | Opening safety and available choices |
| `AllowedContentIds` | Non-empty unique set of stable entity/item-definition IDs | Which terrain, obstacles, items, and enemy content may be combined |
| `ResourceBudgets` | One initial item-count range per stable family; each `0..64` | Available supply independent of its use-effect magnitude |

The dimensions have no automatic combined difficulty score or final balance preset.
M4.3 measures threats only in the initial intent phase, not throughout future play.
A candidate can be structurally valid while missing a target or being unreachable.

## Example

This small construction/export example is not a registered content preset, a traversable
validated board, or an accepted balance configuration. IDs are illustrative. It omits
ordinary terrain cells and therefore fails semantic validation. A later generator must
validate its own complete output.

```csharp
var config = new BoardGenerationConfig(
    "ordinary-example", 1,
    new GenerationRange(8, 24), new GenerationRange(0, 64),
    new GenerationRange(0, 0), new GenerationRange(0, 0),
    0, 1,
    new[] { "player", "exit", "item.berries" },
    new[] { new ResourceGenerationBudget("food", new GenerationRange(1, 4)) });

var address = new BoardAddress("run-1", "leg-1", "north-road", "segment-a",
    1, config.Id, config.Version, 123);

var entities = new[]
{
    new BoardEntityState(new EntityId(1),
        new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Player, "player"),
        new GridPosition(0, 0)),
    new BoardEntityState(new EntityId(2),
        new BoardEntityDefinition(BoardLayer.Terrain, new EntityKind("exit"),
            "exit", new BoardEntityTraits(true, true, false)),
        new GridPosition(7, 7)),
    new BoardEntityState(new EntityId(3),
        new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, "item.berries"),
        new GridPosition(2, 2))
};
var items = new[]
{
    new BoardItemSpawn("berries-1", new EntityId(3), "item.berries", "food")
};

var blueprint = new BoardBlueprint(address, config, entities, items);
BoardState state = blueprint.CreateState();
BoardBlueprint exported = BoardBlueprint.FromState(address, config, state, items);
bool sameInitialLayout = blueprint.Equals(exported);
```

## M4.3 validation API and ownership

`HallowBlaze.Core.Generation.Validation.BoardValidator` has two entry points:

- `Validate(blueprint, catalog)` checks an already constructed immutable layout. Passing
  a null blueprint is API misuse and throws `ArgumentNullException`.
- `Validate(address, config, entities, items, catalog)` inspects a raw candidate before
  construction. Missing inputs and structural violations become report entries rather
  than first-error exceptions. It also collects catalog failures that remain meaningful.
  Topology and opening metrics are null if structural defects prevent their calculation.

Both return `BoardValidationReport`: `IsValid`, an immutable error list, the supplied
address/config, and detached metrics. Errors have stable textual `Code`, optional
`Position`, and `Message` with full run/leg/edge/segment/day/seed/address-config/config
context when supplied. Missing metadata is explicit. Messages are sorted ordinally.
Validation uses no RNG, scene objects, physics, saves, inventory or profile mutations.
It never repairs a candidate. Its raw entry point consumes input enumerations once.

`BoardValidationCatalog` is an explicit detached input, not a global content registry
or a catalog inferred from the candidate. The caller supplies:

- authoritative `BoardEntityDefinition` values, unique by layer and content ID;
- item-definition to resource-family mappings for known non-exit item definitions;
- board-local authored fixed-source to item-definition mappings;
- enemy content to `ShamblerDefinition` mappings for the currently supported rule.

All candidate definitions must match catalog kind, layer, traits and compatibility food
reward exactly. `AllowedContentIds` is an allowlist, not proof that an ID exists. Source
IDs are optional for ordinary random items, but any supplied ID must resolve to the same
item definition. The catalog copies its inputs and rejects duplicate or dangling
registrations. M4.4 connects generation to `OrdinaryBoardContent.CreateCatalog()` and this validator.

## Validation rule catalog

Every error code below has focused executable coverage in
[BoardValidatorTests](../Assets/Tests/EditMode/BoardValidatorTests.cs).

| Codes | Rejected condition |
| --- | --- |
| `MissingAddress`, `MissingConfiguration`, `MissingEntities`, `MissingItems`, `MissingCatalog` | A required candidate/catalog input is absent; empty collections are distinct from missing collections |
| `ConfigurationMismatch` | Address configuration ID or version differs from the supplied config |
| `NullEntity`, `OutOfBounds`, `DuplicateEntity`, `LayerConflict` | Null entities, coordinates outside inclusive `0..7`, repeated entity IDs, or shared same-layer cells |
| `InvalidPlayerLayer`, `MissingStart`, `MultipleStarts`, `MissingExit`, `StartExitOverlap` | Invalid markers; terrain/item exit layers at one cell remain one logical exit |
| `NullItem`, `DuplicateItemInstance`, `DuplicateItemEntity`, `DuplicateSource` | Null or repeated generic instance/entity/source identities |
| `InvalidItemBinding`, `MissingItemSpawn`, `ItemFamilyConflict` | Orphan, wrong-layer, exit-as-item or mismatched-definition binding, missing metadata, or conflicting families for one definition |
| `UnknownAllowedContent`, `DisallowedContent`, `UnknownContent`, `ContentDefinitionMismatch` | Unknown config content, forbidden placed content, unresolved layer/ID, or altered authoritative definition |
| `UnknownItemDefinition`, `ItemResourceFamilyMismatch`, `UnknownSource`, `SourceDefinitionMismatch` | Unresolved or incorrectly associated item/family/fixed-source identities |
| `UnknownResourceFamily`, `UnbudgetedResource`, `ResourceBudget` | Unknown budget family, placed family without a budget, or initial counts outside its inclusive range |
| `BlockedStart`, `BlockedEnemySpawn` | Player/enemy spawn lacks walkable terrain or shares a blocking obstacle |
| `NonExecutableExit`, `UnreachableExit` | Exit lacks the terrain marker used by the resolver, or has no static cardinal path from the start |
| `PathLengthBudget`, `BranchPointBudget`, `ObstacleBudget`, `EnemyBudget` | A measured static dimension is outside its inclusive range; each logical exit's distance is checked separately |
| `UnbrokenPerimeter` | All 28 perimeter cells form a walkable static bypass, ignoring actors |
| `UnsupportedActor`, `UnsupportedEnemyRule` | An actor is neither player nor enemy, or a spawned enemy has no supported registered rule |
| `UnsafeEnemyStart`, `SafeStartMovesBudget`, `ConcurrentThreatBudget` | Enemy starts in orthogonal attack range, too few non-threatened legal first moves exist, or initial intent overlap exceeds its maximum |

## Metrics and known limits

- Static passability exactly follows the movement resolver's terrain/obstacle test: an
  explicit walkable terrain entry is required and an obstacle must be absent or walkable.
  Item traits and optional loot/tools never open a route. Interactable blockers are not
  assumed removable; future mechanics need explicit validation support.
- Breadth-first search ignores actors. Every distinct logical exit is required, with
  its own shortest cardinal distance (`-1` when unreachable). This is not a turn solver.
  Optional loot may remain inaccessible without invalidating an otherwise valid board.
- `ReachableCells` counts the start-connected passable component. `BranchPoints` counts
  all passable cells with at least three passable cardinal neighbors, including disconnected
  components, matching the configuration's definition. Obstacles include walkable entries.
- `MinimumEnemyStartDistance` is the nearest enemy's Manhattan distance, or null without
  enemies. Current registered Shambler attack range is one; adjacent starts are rejected.
- Each enemy uses a fresh active `ShamblerState` and the actual `ShamblerPlanner` against
  the initial board. `InitialThreatsByCell` counts distinct non-wait intents targeting a
  cell, including move's declared attack-on-player-entry condition. Conflict resolution
  does not remove these declared threats. `MaximumConcurrentThreats` is the maximum count.
- `SafeStartMoves` counts passable, unoccupied cardinal destinations not targeted by those
  initial intents. This is a conservative non-threatened-cell metric: it does not simulate
  terminal exit handling, damage, food, items, environment or later intent phases. Unknown
  actor/enemy rules reject the board and make the two opening budget metrics null, rather
  than reporting falsely safe zero-threat measurements.
- Resource counts use all initial generic instances, including hidden ones, not food
  restoration amounts or atlas observations. An absent budgeted family counts as zero.
- The perimeter rule prevents the legacy fully walkable ring; it does not score fun,
  ensure multiple meaningful tactical solutions, or prove fairness beyond these rules.
- Landmark state-space solving, later AI types, full-run resource solvability, retries,
  automatic repairs, fallback selection and large seed sweeps remain outside M4.3.

The canonical passing test board has terrain on all 64 cells, a player at `(0,0)`, terrain
exit at `(7,7)`, and one blocking obstacle at `(7,0)`. It measures path length `14`,
`63` reachable cells, `58` branch points, two safe opening moves and no threats.
The tests also contain disconnected exits, optional tool loot, multiple exits, hidden
supply, overlapping initial intents, null/duplicate IDs and coordinate extremes.

## Comparison and transitional export

Entity order is signed numeric ID order. Exit positions use X-then-Y order. Item instances,
allowed content, and resource budgets use ordinal textual order. Equality compares all
canonical bytes, not only a hash. `ContentHash` is lowercase SHA-256; `GetHashCode()` uses
its first four bytes as a little-endian signed integer. Neither uses randomized string
hashing, Unity state, current culture, or input enumeration order.

Canonical encoding starts with `hallowblaze.board-blueprint.v1`, then includes every
address field, all config targets/content sets, every entity value including legacy
traits/reward, and every item-spawn field. `BinaryWriter` writes little-endian integers,
single-byte booleans, and length-prefixed strict UTF-8 strings. Collection counts and an
explicit nullable-source flag preserve boundaries. Fixed dimensions and derived marker/
manifest values are implicit in the contract or their source data. This is an initial
layout comparison fingerprint, not a general runtime-state hash or portable replay format.

`FromState(address, config, state, items)` is the temporary exporter for an existing
authoritative board, including `BoardRuntime.BoardState`. Invoke it before gameplay to
compare initial layouts. Supply actual travel/configuration metadata and explicit generic
item descriptors; do not infer definitions/families from Food rewards or prefab names.
The exporter preserves the current legacy layered exit without counting it as supply.
It rejects non-8x8 bounds. It does not scrape a scene or alter the production generator.

Normal between-board saves still store their existing seed/configuration boundary rather
than a blueprint. M4.4 changes ordinary generation under a new explicit configuration;
save schemas, RNG algorithms, and carried inventory are unchanged. Focused data/validation coverage is in
[BoardBlueprintTests](../Assets/Tests/EditMode/BoardBlueprintTests.cs) and
[BoardValidatorTests](../Assets/Tests/EditMode/BoardValidatorTests.cs).

## M4.4 ordinary generation

`OrdinaryBoardGenerator.Generate(address, config, catalog, runSeed)` owns one candidate.
It uses a fresh `ordinary-board-v1` PCG32 stream framed with run, leg, edge, segment, day,
configuration ID/version and board seed. The run root seed also participates in derivation.
Definition enumeration is sorted by layer/content ID, and coordinates are sorted before
shuffling. Neither collection hash iteration, culture, prefab order nor cosmetic draws
can select gameplay placement. Stable textual item IDs plus the full address identify
each item instance; the resource manifest remains derived from those instances.

### Phases

1. Resolve allowed, authoritative ground, terrain exit, player, blocking obstacles,
  current enemies and generic item definitions from the detached catalog.
2. Choose a south-edge start `(x,0)` and north-edge exit `(7-x,7)`. Reserve a randomly
  interleaved monotone cardinal route plus every in-bounds first-step neighbor.
3. Fill all 64 terrain cells, replacing the exit cell with explicit exit terrain.
  Place budgeted obstacles only outside the reservation, including at least one
  blocking perimeter cell. No fully walkable 28-cell perimeter is retained.
4. Compute the start-connected passable component. Place enemies only there, off the
  exit, at Manhattan distance at least four from the player and three from each other.
  The actual validator still decides initial intent safety and concurrent threats.
5. Place budgeted item instances on reachable cells outside initial actors and the exit.
  Existing food/soda definitions map to family `food`; their automatic food rewards
  remain runtime compatibility effects, not generation counts or an inventory model.
6. Validate the raw complete candidate. A failed candidate throws
  `BoardGenerationException` with its detached report, full identity and all reasons.
  A passing candidate becomes an immutable blueprint before any view is instantiated.
7. `BoardManager` instantiates existing mapped views in an inactive staging holder.
  `BlueprintBoardRuntimeComposer` checks exact ID/count/position parity, creates state
  directly from the blueprint, and resolves enemy rules from the catalog. The exit's
  decorative marker and outer wall outside `0..7` are not authoritative resource entities.
  Publication is atomic; failure destroys staged views and restores the player pose.

### First Production Preset

`ordinary.board.v1/1` uses 8x8 bounds, shortest path `8..14`, branch points `20..58`,
two safe first steps, and `2..5` initial food-family instances. Obstacle targets are
`5..7` on days 1-3, `6..8` on days 4-6, and `7..9` afterwards. Enemy count is
`min(3, floor(log2(day)))`, with at most one enemy threatening a cell initially.
Obstacle topology, opening safety, path/branch targets and resource supply therefore
remain explicit dimensions rather than difficulty being only a zombie count.

The existing `GameManager` prefab maps both Shambler variants (10/20 HP), floor/wall
artwork and food/soda. Ordinary views may select cosmetic variants but cannot replace
an enemy rule, item definition, entity ID or cell. Missing mappings reject setup.
`BoardManager.ActiveBlueprint` exposes the accepted initial layout for inspection and
is null for legacy, failed and released boards. Runtime pickups/movement do not edit it.

### Compatibility

The prototype's 45 published stable segment IDs and order are unchanged; M4.4 published
`ordinary.board.v1/1` (M4.5 now publishes version 2, described below). Starting a current-RNG leg persists this
identity before board creation. A saved `legacy.board.v1/1` leg remains explicitly legacy,
retaining its original seed, layout algorithm and draw order across all its segments.
`BoardAddressFactory` allows only this named legacy-to-ordinary publication upgrade;
unknown IDs, future versions, foreign roads and foreign segments remain rejected.
Imported legacy-RNG runs also retain legacy configuration when starting another leg.
Checkpoint-only boards retain their previous path. No save reset or schema change occurs.

### Checked Examples

These are generated and validated test outputs, not hand-authored fallbacks. Both use
root seed `77`, board seed `42`, and run/leg/edge/segment IDs `run/leg/road/segment`.
Rows are shown north to south. `P` is the player, `E` the exit, `#` a blocking obstacle,
`Z` an enemy and `f` one food-family instance (not its restoration amount).

```text
Day 1                 Day 4
......E.              E....#..
.....f#.              ........
......##              .#.....f
........              Z#f.....
...#.f..              ........
.....#f#              ##...f..
......f#              f..#f...
.P......              ..Z.##.P
```

The day-one fingerprint is
`a9400fb48d29fcb420826b067dc62f3ebe7b4b9770006d1e0125981a0aa03b37`;
the day-four fingerprint is
`8f729f25ec47bdcc7e68242aba732eff5ea269ac6e01340901d29841c11412b0`.
The separate construction fixture freezes a golden algorithm snapshot in
[OrdinaryBoardGeneratorTests](../Assets/Tests/EditMode/OrdinaryBoardGeneratorTests.cs).

### Limits And Verification

This family reserves only monotone south-to-north routes; it is not a solver for every
joint budget accepted by `BoardGenerationConfig`. It never publishes invalid data,
silently relaxes budgets, retries indefinitely, repairs GameObjects, or writes profile/
atlas observations. Rejected candidates are explicit. M4.5 adds the retry/sub-seed/fallback
policy below; 1,000/10,000-seed gates and distribution reporting remain M4.6. Static reachability
and opening safety are not proofs of fun or full-run survival. Final biomes, landmarks,
fixed-source guarantees, hidden-item presentation and carried inventory are not added.

M4.4 removes no further production global-RNG calls: M4.1 already removed them from
`BoardManager`. Its remaining seeded `System.Random` calls are legacy-save compatibility;
`SoundManager`'s global Unity RNG remains cosmetic. The new generator/presenter uses
separate addressed streams and never reads or advances global Unity RNG.

Acceptance on 2026-10-14: generator/composer EditMode `46/46`, travel EditMode `38/38`,
startup PlayMode `21/21`, full EditMode `827/827`, and graphics-enabled full PlayMode
`115/115`, all passed with zero failed, skipped or inconclusive cases. Coverage includes
known seeds, a golden snapshot, days 1/4/10 presets, changed full address/root seed,
catalog order/culture, rejection reports, view parity/invalid bindings, initial enemy
rules/one turn controller, failure cleanup, legacy seed vectors and real Main-scene
repeated Continue. Reports/logs remain outside the project. The owner authorized
combined Lead/Developer/Reviewer work for M4.4; this was self-review, not independent review.

## M4.5 bounded generation pipeline

The engine-free pipeline lives in
[BoardGenerationPipeline](../Assets/Scripts/Core/Generation/Pipeline/BoardGenerationPipeline.cs).
`GenerateOrdinary(request)` uses at most **8 candidate calls**, followed by at most
**2 authored fallback calls** in stable priority order. The generic `Generate` API
accepts a candidate limit in `1..8` and at most eight uniquely named fallbacks, giving
an absolute maximum of 16 builder calls. Invalid limits/registrations fail before
candidate generation. The first validated result stops all remaining work.

Builders are trusted synchronous bounded project code, not sandboxed plugins. The
pipeline bounds work counts rather than attempting to interrupt an arbitrary hung
callback. Actual ordinary builders have finite board/content loops; focused tests use
a five-second NUnit timeout and explicit elapsed-time assertions. These checks are not
a production latency SLA, a large-seed performance study, or an OS-level watchdog.

### Request And Selection

`BoardGenerationRequest` copies the optional exact `BoardRequiredFeature` list and owns
the original address, configuration, catalog and run root seed. The configuration's
inclusive resource-family budgets are also binding authored supply bands. Required
features specify an immutable definition, exact position and optional stable item-source
ID with initial observability. Neither candidates nor fallbacks may change these values.
Source IDs must still resolve in the authoritative catalog. This is a generation input
contract, not atlas knowledge, a rumor UI, route-wide supply allocation or inventory.

For zero-based attempt `i`, `DeriveSubSeed` creates an independent addressed PCG32 stream:

```text
provider root = persisted run seed
purpose       = board-generation-attempt-v1
identity      = run ID, leg ID, edge ID, segment ID, day,
                configuration ID, generation version, saved board seed, attempt i
sub-seed      = first UInt32 draw, reinterpreted as signed Int32
```

Identity parts use the existing length-framed `RandomStreamProvider.StreamId` with
invariant numeric formatting. The candidate receives the sub-seed as its private root
seed while its blueprint retains the original full `BoardAddress` and configuration.
The saved seed is never replaced by a selected attempt seed; repeating the boundary
recomputes the same selection. No clock, global RNG, mutable shared cursor or prefab
ordering participates. The retained M4.4 golden layout and seed derivation are unchanged.

Every returned candidate/fallback is independently passed through `BoardValidator`
against the original request, then checked for unchanged address/configuration and all
exact required features. A structurally constructible blueprint with an unreachable exit
is still rejected. Expected `BoardGenerationException` and argument rejection become
diagnostics; unexpected implementation exceptions propagate instead of being hidden by
a successful fallback. Exhaustion returns a failed result with no blueprint. Production
setup raises an explicit startup failure before creating views or publishing a runtime.

### Authored Fallback Library

[OrdinaryBoardFallbacks](../Assets/Scripts/Core/Generation/Pipeline/OrdinaryBoardFallbacks.cs)
contains two fixed, versioned topology templates in source-controlled data tables:

1. `ordinary.southwest.v1`: player `(0,0)`, exit `(7,7)`, reserved left/top route.
2. `ordinary.southeast.v1`: the horizontally mirrored layout and route.

Both include a perimeter blocker, up to nine authored obstacle slots and three separated
enemy slots. They do not call the random generator. Definitions resolve from the original
allowed catalog. Counts use the original inclusive budget's lower bound, with at least
one perimeter blocker, and item slots are filled deterministically. This selects within
the accepted band, not a rewritten difficulty configuration. Exact fixed items are counted
before filling supply; their source identity and hidden/observable status are retained.
Conflicts with an existing authored slot, missing content, capacity overrun or impossible
combined budgets reject the template. The next template is tried once; no requirement is
silently dropped. The finite library covers current production presets, not every
theoretically constructible configuration or future landmark rule set.

Each template is independently tested for all representative production pressure bands
(days 1, 2, 4, 7 and 10). Additional fixtures enforce exact four-item supply with a hidden
fixed source, reject conflicting features/resources, and prove that a corrupted fallback
cannot be published. There is no scene repair, network content fetch or profile write.

### Diagnostics And Forced Fallback Evidence

`BoardGenerationResult` exposes `Blueprint`, `IsSuccess`, `Attempts`, `SelectedAttempt`,
`UsedFallback` and `FallbackId`. Each immutable attempt records its zero-based index,
sub-seed or fallback ID, and detached validation report. Its summary includes complete
requested address/seed/configuration and distinct concise rejection codes. Candidate
validation errors retain their original rule codes; `CandidateInput`,
`CandidateIdentityMismatch` and `RequiredFeature` cover pipeline-specific rejection.

`BoardManager.ActiveGenerationResult` retains an accepted version-2 history for the board
lifetime and clears it with the runtime. More than one candidate/any fallback emits a
recovery warning; first-attempt success does not log. Exhaustion reports the full history.
The result exposes fallback usage for future M4.6 aggregation without recording player
telemetry, creating replay files, writing profile/atlas data or adding unbounded history.

Verified forced cases:

- An always-invalid generator stops after exactly 1, 3 or 8 calls. A repeat selects the
  identical fallback and history. The maximum generic all-fail case executes exactly
  eight candidates plus eight fallback builders and returns no blueprint.
- Each real authored template is forced independently after a rejected candidate and
  passes the unchanged production budgets. For `run/leg/road/segment`, day 1, root seed
  `77`, board seed `42`, configuration `ordinary.board.v1/1`, the candidate sub-seed is
  `-1221944210`; forced missing data reports
  `MissingEntities,MissingExit,MissingItems,MissingStart`, followed by an accepted
  `ordinary.southwest.v1` or `ordinary.southeast.v1` with its full address intact.
- The PlayMode `ForcedFallbackBuildsRuntimeWithoutLosingModelData` forces eight candidate
  rejections under version 2, then selects `ordinary.southwest.v1` on the ninth builder
  call. Model/view counts and positions, both initial enemy intents and one-controller
  turn execution are preserved.
- A blocked-exit fallback fails independent semantic validation; a following good
  fallback may succeed, but an exhausted corrupt library returns no blueprint.

### Publication And Compatibility

New prototype legs persist `ordinary.board.v1/2` before board creation. All 45 stable
segment IDs, ordering and resource/topology budgets remain unchanged. Version 1 still
uses the M4.4 single-candidate path with its original root seed and fingerprint; legacy
v1 boards and imported legacy-RNG future legs retain their original algorithm too.
Named publication upgrades allow these saved identities against the new published world
without rewriting the active leg, address or seed. Future versions and downgrades remain
rejected. Normal run schemas are unchanged and do not persist a blueprint or retry cursor.

Acceptance on 2026-10-15: focused pipeline EditMode **27/27**, travel EditMode **41/41**,
startup PlayMode **23/23**, full EditMode **857/857**, and graphics-enabled full PlayMode
**117/117** passed, with zero failed, skipped or inconclusive cases. Full PlayMode includes
the real Main scene and repeated Continue. Tests/logs are external temporary artifacts;
no separate success report was added to the repository. The owner's current autonomous
instruction authorized direct implementation and self-review for M4.5; no independent
review or user-run manual smoke is claimed. M4.6 owns the seed sweeps and fallback-rate
thresholds below; M4.5 itself makes no measured frequency or final balance claim.

## M4.6 Seed Series And Measurements

The test-only [harness](../Assets/Tests/EditMode/SeedSeriesHarness.cs) and
[fixtures](../Assets/Tests/EditMode/BoardGenerationSeedSeriesTests.cs) execute the actual
`ordinary.board.v1/2` production pipeline and revalidate every result against its original
request. No runtime generator, preset, source content, world data, save or presentation
code is changed. [Testing instructions](Testing.md#m46-generation-gates) provide exact
CLI filters and external-artifact locations.

### Coverage And Gates

Thresholds were committed to the test before the first production measurement: zero
invalid boards, zero statically unreachable exits, fallback rate at most `0.01`, and
per-pass elapsed limits of 60 seconds for daily 1,000 boards / 300 seconds for milestone
10,000 boards. The harness itself caps a batch at 10,000 cases. It records time-limit
exhaustion and every unexecuted case rather than accepting a shortened sweep. The
synchronous generator is bounded by M4.5; this timer is not an OS-level interruption
mechanism for arbitrary hung code.

The daily/milestone fixtures load the current prototype registry and cover ordinary boards
on all nine edges, all 44 ordinary segment IDs and all days 1-10. M6.4's authored arrival is
not passed to the ordinary generator. The eight wholly ordinary roads retain complete
five-board synthetic legs. Five complete four-board inbound ordinary-prefix sweeps are
explicitly named `published-inbound-ordinary-prefix`; remaining samples use full ordinary
roads. Thus the current daily sample set has 196 full ordinary roads and five inbound
prefixes (1000 boards); the milestone set has 1996 full roads and five prefixes (10000).
These prefix totals do not claim to measure supply on the authored arrival. Each sample
retains the exact published generation identity. Edges cycle through the catalog and days
cycle 1-10 across traversals. Root seeds alternate `0,-1,1,-2,...`; run IDs include the
traversal number. The production `BoardAddressFactory` derives board seeds and addresses.
Both gates assert exactly 1000/10000 distinct board seeds, not only request count. Historical
measurements below used the earlier 45-board ordinary registry and are not relabeled.

Every sweep is run twice. Canonical, ordinally ordered JSON includes the input sequence,
blueprint/selection history hash, complete histograms, per-day measurements, per-segment
resource families and complete-traversal edge totals/variance. SHA-256 of that summary
must match, as must the entire deterministic summary. Elapsed time and random artifact
directory names are recorded separately and excluded from comparison.

Failed cases retain full address, root/board seed, configuration targets and allowed IDs,
exact feature/source requirements, fixture/segment identity, all concise failure reasons
and pipeline attempt history in external `failures.json`. No failing seed is filtered out
and no reroll is performed by the harness. Expected negative controls prove that corrupt
configuration, changed supply bands, dropped fixed sources, excess fallback usage and
incomplete traversals fail the gate. Every histogram retains all bins, including outliers.

### Observed Results

Measured on 2026-10-15 in headless Unity `6000.3.21f1`, on the active workspace:

| Gate | Boards Per Pass | Pass 1 | Pass 2 | Invalid / Static Softlocks / Fallbacks |
| --- | --- | --- | --- | --- |
| Daily | 1,000 | 4.62 s | 1.96 s | 0 / 0 / 0 in both |
| Milestone | 10,000 | 23.44 s | 21.17 s | 0 / 0 / 0 in both |

The daily deterministic summary hash is
`ec14cc44aeff8cd95a36cf50b87b58b0dd3feff100a3eb0e0e65bb8b1dac3bba`;
the milestone hash is
`e2175d0edfa6b6a6562c2041c3adf01bbef83927cad5e38f3bf25b5fe8eaaf83`.
All 10,000 milestone boards succeeded on candidate index zero. Observed fallback rate
was `0%` against the predeclared `1%` ceiling; this is fixture evidence, not a universal
zero-fallback guarantee. No production failing seeds or incomplete traversals were found.

Milestone distributions:

| Measurement | Minimum | Maximum | Mean |
| --- | --- | --- | --- |
| Start-connected passable cells | 46 | 59 | 56.7891 |
| Shortest required exit distance, cardinal moves | 8 | 14 | 10.9814 |
| Branch-point cells | 35 | 54 | 45.0219 |
| Obstacle occupancy / 64 | 0.078125 | 0.140625 | 0.11075 |
| Enemy actors | 0 | 3 | 1.9 |
| Safe first-step destinations | 2 | 3 | 2.7498 |
| Maximum initial concurrent threats | 0 | 1 | 0.9 |

Shortest paths have the full histogram `{8:2525, 10:2545, 12:2428, 14:2502}`. The smallest
reachable component (46 cells) occurred once and remains in the histogram, not discarded
as an outlier. Each of the 45 segment supply distributions has 222-223 observations,
food-family range `2..5`, and population variance between approximately `1.1312..1.4031`.
Observable and total supply are separately measured; production food is initially observable.

Each published road has five segments. Food-family edge totals are computed per complete
run/leg/edge traversal, not by pooling board observations. Below are independent samples
and population variance per stable edge suffix (all IDs start with `road.`):

| Edge | Samples | Minimum | Maximum | Mean | Variance |
| --- | --- | --- | --- | --- | --- |
| start-east-creek | 222 | 10 | 24 | 17.3333 | 6.2222 |
| start-west-trail | 222 | 10 | 23 | 17.3649 | 6.8624 |
| west-grove-ridge | 222 | 10 | 24 | 17.6081 | 6.0942 |
| east-quarry-ridge | 223 | 11 | 23 | 17.4978 | 6.6984 |
| ridge-radio-tower | 222 | 11 | 25 | 17.5946 | 6.8987 |
| east-creek-old-road | 223 | 11 | 23 | 17.1794 | 7.0620 |
| old-road-west-grove | 222 | 11 | 25 | 17.9414 | 6.5596 |
| west-trail-old-road | 222 | 11 | 23 | 17.2207 | 5.6945 |
| old-road-east-quarry | 222 | 11 | 24 | 17.4189 | 6.9912 |

### Authored Resource Evidence

Separate synthetic fixtures exercise eight traversals each of two- and five-segment roads
(56 boards total). Exact food bands `4..4` produce complete-traversal totals 8 and 20 with
zero variance. A hidden fixed axe source appears exactly once at its required cell per
traversal: total tool supply 1, observable tool supply 0. Source presence has its own
per-segment observation count. These fixtures use a test-only catalog and are not new
authored production content or a bag implementation. Their explicit `100%` allowed
fallback rate tests preservation, not the production gate's `1%` quality threshold.

Independent negative controls return a pipeline-successful but altered request: the
harness still catches a changed resource band or a missing source. Partial traversals
do not contribute to complete edge distributions and cause a failed batch. A separate
known-count fixture proves totals `{5,9}`, mean 7 and population variance 4. This supports
future truthful supply-band and fixed-source evidence without writing atlas knowledge.

### Recommendation And Limits

Keep the current production budgets provisionally unchanged: observed topology, opening
safety and supply are within every accepted bound, and neither rerolls nor fallback
inflated this sample. Do not infer equal tactical difficulty from the means. Current
paths are exclusively even-length and branching remains high; these facts follow the
first topology family and are not evidence of varied decision quality. Use M4.9 and
later playtests to evaluate pressure/fun before adjusting budgets. Keep the `1%` fallback
ceiling and rerun both gates whenever generation identity, definitions or targets change.

Zero static softlocks means every required exit is reachable under the validator's
terrain/obstacle rules without optional tools. It does not prove survival against all
future enemy turns, full-run food solvability, landmark state-space solvability or fun.
These tests never access the player's profile or external services. JSON/XML/logs remain
external temporary diagnostics, not replay captures or persistent gameplay telemetry.

Mechanical evidence: focused harness **9/9**, daily gate **1/1**, explicit milestone
gate **1/1**, and full EditMode **867 passed, 0 failed, 1 expected Explicit skip**. The
skipped milestone test was executed separately on the final source and passed. PlayMode
was not rerun because changes are exclusively test/diagnostic/documentation code; M4.5's
production PlayMode baseline remains unchanged. Independent Reviewer returned **PASS**
with no material findings; M4.6 was accepted on 2026-10-15 in the owning roadmap card.