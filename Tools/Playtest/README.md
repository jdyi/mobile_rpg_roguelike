# Glasswake packaged campaign checks

Use an isolated copy of the tracked Unity project. Copy `CampaignDriver.cs.txt` and `CampaignPlans.cs.txt` into `Assets/Glasswake/` and `BuildAcceptance.cs.txt` into `Assets/Editor/`, dropping the final `.txt` extension. The text extensions keep the harness out of ordinary builds. The Android acceptance package uses `com.glasswake.acceptance` so it can be installed alongside the regular playtest app.

Set `GLASSWAKE_AUDIT_OUTPUT` to the absolute player executable or APK path. Run Unity in batch mode with `-projectPath <isolated copy> -buildTarget Win64 -executeMethod BuildGlasswakeAcceptance.Run -quit`, or use `-buildTarget Android` for the APK. Unity can use its configured Android SDK, JDK, and NDK. Set `ANDROID_SDK_ROOT`, `GLASSWAKE_AUDIT_JDK`, and `GLASSWAKE_AUDIT_NDK` when using external Android tools.

- Windows. Run `Glasswake.exe -glasswake-acceptance 3709 -screen-fullscreen 0`. Optionally set `GLASSWAKE_ACCEPTANCE_OUTPUT` to an absolute output directory in the launch environment.
- Android. After installing the APK, resolve the launch activity with `adb shell cmd package resolve-activity --brief com.glasswake.acceptance`. Start that activity with `adb shell am start -n <resolved component> --es glasswakeAcceptance 3709`. Dismiss the Android full-screen introduction if it appears.

The check uses the campaign's collision, encounter, action resolution, loot, camp, and replay handlers. It fast-forwards unused field time through the same countdown and uses scripted movement and battle orders. Combat animation and boss introductions run in real time. It accepts no rewards or wins outside the game rules. Output is written to the chosen directory or to the `acceptance` folder in Unity's persistent-data directory. The log also streams to the Unity player log. A successful run records all three gate wins, `VICTORY`, and `PASS`, with captures of battle, each gate reward, the ending, and the second expedition.

To record a build expedition, set `GLASSWAKE_ACCEPTANCE_PLAN` on Windows or add `--es glasswakePlan <id>` to the Android activity launch. The six plans are `ember`, `bulwark`, `signal`, `fault`, `relay`, and `reserve`. Use a distinct seed for each. The driver acquires starter rewards, pivots in the first camp, and records contact outcomes with round numbers. A plan passes only if the early tactic and a post-pivot boss payoff both resolve before victory.

Run BuildTactics.cs.txt with Unity MCP's execute_code tool in Play Mode to check starter builds across 288 deterministic drafts.

Run `InitiativeTactics.cs.txt` with Unity MCP's execute_code tool to check four turn-order skills, four item interactions, and 384 seeded opening drafts. The checks submit orders through `PartyBattle` and inspect the resulting queue, combat messages, and effects.

Run `ElementTactics.cs.txt` the same way to check four elemental tactics, five interactions, and 384 opening drafts. The cases exercise payoff timing, target selection, status consumption, and the transition from starter lesson to follow-up.

Run `SurvivalTactics.cs.txt` to check four survival tactics, four interactions, and 384 opening drafts. The cases verify effective healing and Ward caps, an interception against two queued specials, and one counter per Guard.

Run `BreakTactics.cs.txt` to check four Break tactics, five interactions, and 384 opening drafts. The cases check nearby targets, bounded Focus refunds, the cost of spending Break, and the recovery window.

Run `TeamTactics.cs.txt` and `DelayedTactics.cs.txt` to check four party tactics and four delayed tactics with their item pairings. Each suite exercises 384 opening drafts. The cases verify intent redirection, capped Focus, consuming Crosscut, and the round boundaries for charges, traps, echoes, and banked power.

Run `CrossFamilyTactics.cs.txt` for twenty named combinations between families and `GearSynergies.cs.txt` for fourteen additional gear and skill interactions. Together with the family suites these cover sixty interactions. Run `BuildBalance.cs.txt` for six comparisons that check where damage, defense, turn order, or party resources make a different choice pay off.

Run `ExpeditionResources.cs.txt` to check the fresh roster, unlock eligibility, compatible equipment, HP and Mana spending, Focus refresh, recovery, and checkpoint migration.

Use the `review` campaign plan to play a fresh Ren expedition with recovery detours. It walks through the field through the normal movement and encounter handlers and enters cottages when the party needs the bed.

## First-expedition review

The review followed a fresh profile from the character picker through the Castle Green opening, trial encounters, post-battle rewards, and the gate bosses. Seed `5201` reproduces the route in the `review` campaign plan. The driver takes recovery detours and chooses orders and rewards through the game. It advances unused field time after the planned encounters. Use the trace to check decisions and game state.

| Finding | Change made |
| --- | --- |
| Ren could enter with a full Mana bar and wait for a drop before he could spend it. | Ren opens with Cleave for Focus and Aether Dart for Mana. Cleave handles groups. Aether Dart trades a persistent resource for single-target armor pierce. |
| The first camp route depends on knowing which supplies a party needs and which cottages still have unused beds. | The map and minimap show beds beside the cottage chest marker, with separate colors for HP and Mana supplies. Supplies can help living party members, and beds can revive fallen members. |
| An early recruit changes several later fights, but a single line of reward text buried the first character unlock. | Newly unlocked characters have portraits and a distinct sound. The picker previews each signature and highlights the next reachable milestone. Iona can join a draft on the same win that unlocks her. The selected card's gold outline keeps the lock label readable on a dark background. [Hades progression and character systems](https://www.supergiantgames.com/blog/hades-faq/) |
| A reward needs to make its playstyle legible while the player is deciding. | Recruit cards show the real signature. Skill cards show cost and scaling. Gear cards flag a piece the current party can only store. Both stages of a tracked build's lesson path can be highlighted. [Slay the Spire characters, cards, and relics](https://www.megacrit.com/press-kits/slay-the-spire/) |
| A marked special creates a better decision when the player can tell whether their current ally can act first. | Battle advice checks initiative and shows when an affordable Interrupt or Break can answer the selected foe's special. The existing Guard prompt covers targeted allies when timing favors the enemy. [Into the Breach and telegraphed attacks](https://www.subsetgames.com/itb.html) |

Characters with Focus start a battle at two of three Focus and can restore one with Guard. HP and Mana carry through victory and level-ups. Equipment that expands maximum HP changes the ceiling. Skills show their Attack, Magic, or Max HP scaling and their resource cost. HP-funded skills leave the user at one HP or more. Each cottage bed can restore the party once per expedition. Progress toward character unlocks is shared across expeditions.

The Windows review cleared all three gates in 19 battles with 205 skills and 76 Guards. The expedition used trail recovery and slept in Willow House, Woodcutter's Cabin, and Emberwatch House. A fresh roster produced Iona's unlock and recruitment on the third win, and the replay started with Iona leading and Ren eligible to recruit. Ren reached 1/14 Mana in Sunfall, recovered to 7/14 from a trail pickup, and later returned to 14/14 by using Emberwatch House.
