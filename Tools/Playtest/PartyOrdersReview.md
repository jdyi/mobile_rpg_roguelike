# Glasswake expedition QA

Reviewed the Win64 Unity player at 768 × 432 with Unity 6000.0.60f1. The campaign driver starts at the title screen, issues party orders, collects rewards, visits camp, saves and resumes an expedition, and fights the gates. It advances the field clock between encounters. Touch coverage uses Unity Input System events.

## Party targeting

| Severity | Reproduction | Observed on ae044d7 | Correction |
| --- | --- | --- | --- |
| Major | With Ren and Rumble fighting eight Bramble Slimes, choose #8, queue Aether Dart, select #1 for Rumble, then undo. | Control returned to Ren with #1 selected. Retrying the same move could hit a different enemy. | Undo restores the enemy from the canceled order. A canceled Guard has no enemy and preserves the current selection. |
| Minor | Open Skills on #8, queue the spell, and read Ren's party row. | The picker said “Bramble Slime” and the order summary said “Skill.” Neither distinguished the intended target. | The picker shows the formation number. The party row names the queued move and target during planning. |
| Minor | Immediately reopen Skills after undoing a newly queued order. | The previous order's input delay discarded the tap although Skills appeared available. | A successful Undo clears that delay so the replacement order can be entered immediately. |

The regression scenario is named `order-review` in the acceptance driver. It reopens Skills immediately after Undo, recasts Aether Dart, submits the secondary character's order and checks the target at impact.

## Auto Battle

A wounded Mira with full Mana chose Guard against an ordinary enemy because her Focus was zero. Mana-only characters always have zero Focus. The recovery decision now checks that the character has a Focus pool. The separate defensive response to a telegraphed special still applies.

The `mana-auto` regression exercises three decisions at one-quarter health. Against an ordinary attack Mira can cast with Mana and use a basic attack with an empty Mana pool. Against a telegraphed special she can Guard.

## Campaign observations

- On the corrected build, seed 5201 reached victory after 19 battles across all three gates. The party issued 231 orders, including 173 skills and 51 Guards.
- Seed 6133 reached the third region after two gate victories. The party fell in an ordinary encounter. The victory-only harness marked this as a failed victory expectation. The run reached the defeat screen.
- A separate guard-only run reached defeat at the first gate. Field and touch scenarios covered saving and resuming, timed bottles, cottage loot and rest, fleeing wild encounters, the special encounter time bonus, replacing a secondary character, and skipping a reward when the gate timer expires.

[Unity capture of Ren's queued spell and target](../../Art/ExpeditionReview/queued-party-order.png)
