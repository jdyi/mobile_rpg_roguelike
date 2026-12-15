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

Combat scenarios that use unlockable characters give their test expeditions the required roster unlocks. The resource and campaign reviews exercise the unlock requirements with a fresh profile.

Run `ExpeditionResources.cs.txt` to check the fresh roster, unlock eligibility, compatible equipment, HP and Mana spending, Focus refresh, recovery, and checkpoint migration.

Use the `review` campaign plan to play two Ren expeditions with recovery detours. It walks through the normal movement and encounter handlers, enters cottages when the party needs the bed, and checks save and resume through the field menu. It checks both results screens and then starts a third expedition with Iona leading.

Use `field-ui` with seed `5201` for the focused field and battle pass. It checks randomized reachable sites, timed recovery, walk-in cottage interactions, save and resume, the vertical command stack, the skill picker, and the timer rules for wild fights, specials, and gate bosses.

## First-expedition review

The review followed a fresh profile from the character picker through the Castle Green opening, trial encounters, post-battle rewards, and the gate bosses. Seed `5201` reproduces the route in the `review` campaign plan. The driver takes recovery detours and chooses orders and rewards through the game. It advances unused field time after the planned encounters. Use the trace to check decisions and game state.

| Finding | Change made |
| --- | --- |
| Ren could enter with a full Mana bar and wait for a drop before he could spend it. | Ren opens with Cleave for Focus and Aether Dart for Mana. Cleave handles groups. Aether Dart trades a persistent resource for single-target armor pierce. |
| The first camp route depends on knowing which supplies a party needs and which cottages still have unused beds. | The map and minimap show beds beside the cottage chest marker, with separate colors for HP and Mana supplies. Supplies can help living party members, and beds can revive fallen members. |
| A single line of reward text buried character unlocks. | The follow-up mobile review moved portraits and the unlock sound to expedition results. Unlocked cards in the picker show a signature skill and locked cards carry a lock. [Hades progression and character systems](https://www.supergiantgames.com/blog/hades-faq/) |
| A reward needs to make its playstyle legible while the player is deciding. | Recruit cards show the real signature. Skill cards show cost and scaling. Gear cards flag a piece the current party can only store. Both stages of a tracked build's lesson path can be highlighted. [Slay the Spire characters, cards, and relics](https://www.megacrit.com/press-kits/slay-the-spire/) |
| A marked special creates a better decision when the player can tell whether their current ally can act first. | Battle advice checks initiative and shows when an affordable Interrupt or Break can answer the selected foe's special. The existing Guard prompt covers targeted allies when timing favors the enemy. [Into the Breach and telegraphed attacks](https://www.subsetgames.com/itb.html) |

Characters with Focus start a battle at two of three Focus and can restore one with Guard. HP and Mana carry through victory and level-ups. Equipment that expands maximum HP changes the ceiling. Skills show their Attack, Magic, or Max HP scaling and their resource cost. HP-funded skills leave the user at one HP or more. Each cottage bed can restore the party once per expedition. Progress toward character unlocks is shared across expeditions.

The original Windows review cleared all three gates in 19 battles with 205 skills and 76 Guards. Ren reached 1/14 Mana in Sunfall, recovered to 7/14 from a trail pickup, and later returned to 14/14 by using Emberwatch House. The old roster granted Iona during that first expedition, which prompted the follow-up review below.

## Mobile usability review

The walkthrough focused on a player returning after an interruption, reading a pickup while moving, and finding out what to chase on the next run.

| Finding | Change made |
| --- | --- |
| Generic equipment icons on the ground made a recovery detour hard to plan. | Mana is a blue bottle with a diamond. HP is a green bottle with a cross. The map uses the same colors and bottle icons in the legend. A pickup reports the total the party recovered and plays the recovery sound. |
| The field had gear access without a clear way to pause and leave. | **Menu** pauses the gate timer, shows party resources and time remaining, and links to gear and the region map. **Save and return to main menu** saves the expedition. **Continue expedition** restores the saved field state. |
| A returning player needed to identify the active save before choosing an action. | The main menu shows the saved region and party level. Starting over still asks for confirmation while an expedition is active. Completed expeditions have a results shortcut and a separate new-expedition action. |
| Cottage exits depended on walking off one spot, which is easy to miss with a touch joystick. | Cottages now have a dedicated **Leave cottage** action. The walk-out route is also available. |
| Early recruit popups changed the reward pool mid-expedition and showed little long-term progress. | The first expedition counts toward goals. Recruit eligibility updates on later results screens and applies to future expeditions. Each leader needs two distinct milestones and at least two finished expeditions. Victory and defeat both close an expedition. Returning to the main menu keeps it open. |

Iona requires two finished expeditions, 16 battle wins, and two gate bosses. Other leaders combine objectives such as optional monsters, cottage chests, used beds, a particular bottle type, and full victories. Terminated expeditions apply their counters once. The new progression uses a separate profile record because earlier saves tracked lifetime activity without identifying which expeditions reached a result. The active expedition checkpoint and party still load.

The Android touch pass confirmed Iona's threshold button stayed locked and inspected both bottle types on the road south of the castle. It saved from the field menu, closed and relaunched the app, declined replacing the expedition, and continued in Castle Green with the saved party and gate timer. The Windows script compared the timer, location, battle count, and party HP and Mana after loading a serialized field checkpoint.

The Windows review cleared 27 battles and three gates in each of two expeditions. Run one awarded zero characters. Run two kept the reward pool locked through the last battle, then awarded Iona, Sable, and Orrin at results. Run three started with Iona leading and Ren eligible as a secondary character. The resource suite also checked 120 seeded drafts, an exceptional first run, duplicate result submission, a missing gate requirement, and a serialized progression profile.

## Field and battle interface review

Locked roster slots show a single lock icon. A recruit's portrait, name, and skills appear when they unlock. Each region has one HP bottle and one Mana bottle on different routes. Later random encounters use a walking threshold of 355–515 map pixels, and the opening uses 260–365. Flowers and small scenery share walkable ground. Fountains, trees, castle walls, and water keep their collision.

Flee is available during order selection in wild encounters. A retreat keeps HP, spent Mana, and the current gate time. Special encounters and gate bosses seal the exit. Defeating a special adds 30 seconds to the wave.

Each active character earns the encounter's XP on victory and tracks a separate level and XP bar. Incoming characters match the primary character's current level and start their next-level XP bar at zero. The reward screen previews the incoming level and highlights individual level-ups. Older checkpoints initialize each party member from the former shared level and XP totals.

The battle interface uses the Pixel Remaster's clear separation of commands, enemy names, and party status, Sea of Stars' visible resource readouts, and Octopath Traveler's emphasis on Break and initiative. Glasswake uses its own slate frames with brass corners, pixel command icons, portrait turn order, and a separate combat strip along the arena. [Final Fantasy I Pixel Remaster](https://store.steampowered.com/app/1173770/FINAL_FANTASY/) [Sea of Stars combat](https://blog.playstation.com/2022/07/07/a-closer-look-at-the-turn-based-combat-in-sea-of-stars/) [Octopath Traveler](https://www.square-enix-games.com/en_US/news/octopath-traveler-i-and-ii-now-available-current-console-platforms)

## Menu and pickup follow-up

The follow-up review considered how a returning player recognizes a save, how a player finds recovery at a glance, and what pressing confirm does after a run. The full map shows the actual bottle sprites at their locations. The field pause screen shows gate time beside the party header and sizes the party panel to the current formation. The title screen identifies the saved region, lead portrait and level, and gate time. After a completed run, New expedition is both the primary visible action and the default keyboard and controller action. Results explain when roster awards happen while the locked character slots stay anonymous. Crowded battles put HP beside the status line to give enemy names a full row.

The focused review verifies the field bottle assets against their resource types, checks both full-map markers, and exercises pause, gear, and save through the actual menu actions. The campaign review checks the default title-screen action after the second set of results and starts the next expedition with the newly available lead.

The Android touch pass started a fresh expedition, opened the field menu, and saved with 02:54 on the gate timer. After force-stopping and reopening the test app, the title screen showed the same saved party and timer. The replacement prompt kept the save when declined, and Continue expedition returned Ren to the castle entrance with full HP and Mana.

## Opening castle

The new keep uses a five-spire silhouette, dark teal roofs, lit lancet windows, and brass diamond banners. The title gives the keep its own valley composition and the opening camera holds the entire roofline and gate in frame. The courtyard arena repeats the keep's stone and banner details. Run `python Art/DrawGlasswake.py --opening-only` to regenerate these assets. The focused review captures the title and the first field frame. The resource suite also checks that the approach is walkable and the gate is solid.

## Field variation and cottage contacts

Each new wave places reachable cottages and special monsters near trails, with one starting bottle of each type. One extra HP bottle and one extra Mana bottle appear at separate randomized points as exploration time passes. Checkpoints save the layout, spawn progress, opened chests, used beds, and collected supplies. Older checkpoints keep their existing locations in previously visited regions. Run `python Art/DrawGlasswake.py --field-layout-only` to regenerate terrain and cottage sprites.

Entering the chest's reach opens its draft. Entering the bed's reach asks for confirmation. Canceling preserves the party's resources and leaves the bed available. Attack, Skills, and Guard are stacked vertically. Skill rows are direct selections and show their effects and costs without repeating the party panel.


## Party facing and scale review

Run the following Unity player plans at 768 by 432 with seed 5201. The visual checks use a visible player window for frame capture.

| Reproduction | Expected result | Plan |
| --- | --- | --- |
| Walk a square with four characters, retrace the last edge, then release movement. | Followers keep their last heading and take nearby walkable space at the crossing. All four remain visible at rest. | grounded-motion |
| Stand Ren beside Iona and Mira, then enter battle. | Ren's side-stance crown-to-sole height matches their average within 5%. The helmet, hat tip, and weapons are excluded. | grounded-motion |
| Draw both directions of each actor's ready, attack, skill, hit, and recovery poses. | Eyes, leading hand, and weapon point in the intended direction. The extended sleeve has continuous pixels. | cast-facing |
| Equip Ren with two weapons, wound the rightmost ally, and cast Soothe. | Both weapons follow the body scale. Ren turns toward his ally, who receives the green healing number. The enemy receives the damage number. | grounded-motion |
| Tap the eighth target, open help, and skip a reward with three seconds left. | Each Unity touchscreen tap activates one control. The reward closes and the gate opens. | touch-review |
| Replace a secondary character, save, return to the main menu, then continue. | The new character occupies the chosen slot. Party resources and expedition progress survive the interruption. | field-ui |
| Play through the final gate, then replay the first gate guarding every turn. | The first expedition reaches victory and the second reaches defeat. Contact checks compare the turn portrait, report, damage and healing numbers, and HP displays during resolution. | release-victory, release-defeat |

[Unity movement capture](../../Art/ExpeditionReview/party-facing.mp4) and [cast pose review](../../Art/ExpeditionReview/party-facing-poses.png).

## Replay review

Set `GLASSWAKE_ACCEPTANCE_PLAN` to `replay-review` for the scripted UI regression pass. It exercises a legacy-shaped checkpoint, a current checkpoint, all ten road events, mimic restoration, paid draft and camp refreshes, the workshop, a gate vow, both versions of every phase warning, Repeat, Finish and the book. This fixture clears road enemies directly to isolate event state. Use `release-victory` for real combat through all three gates. The last gate goes straight to the ending.

For the balance comparison, copy `FunReview.cs.txt` to `Assets/Editor/FunReview.cs` in an isolated project. Set `REVIEW_CSV` to an absolute output filename and launch Unity with `-batchmode -nographics -projectPath <copy> -buildTarget Win64 -executeMethod FunReview.Run -quit`. The editor log reports wins by plan and final-region pacing. The CSV includes submitted commands, offered cards, picks, chain hits and thefts. Regression checks reject duplicate or unusable full-party drafts, runaway reactions, missing earned payoffs and broken Blood Nail scaling or refunds.

### December 2026 comparison

Unity 6000.0.60f1 simulated seeds 1 through 25 at five and ten ordinary fights per region for each plan. The harness uses standard gate bosses, two available rests per region, earned draft picks, equipment purchases and automatic evolutions. It omits travel, random road events, vows, workshop services, alternate bosses and persistent victory bonuses. The manual variants use scripted skill priorities. These results measure strategies under controlled conditions, not human win rates.

| Plan | Victories out of 50 |
| --- | ---: |
| Attack only | 0 |
| Untracked | 24 |
| Fire | 44 |
| Blood Nail | 19 |
| Slime fusion | 44 |
| Turn theft | 21 |
| Break | 17 |
| Lifesteal | 27 |
| Critical hits | 22 |
| Keep all three slimes | 22 |
| Prioritize fire spells | 37 |
| Prioritize Dusk Step | 15 |

The 600 runs covered 11,431 fights. The eight main strategies from Untracked through Critical hits reached 1,936 ordinary final-region encounters. Median length fell from the previous review's six rounds and roughly 25 commands to four rounds and 16 submitted orders. This counts party commands even when automated. Fire and fusion are clear outliers. Fire finished a typical late fight in one round, while Break, Lifesteal and Blood Nail needed five.

- Fire, five fights per region, seed 1, region 3 fight 3. Hearth Spark with Phoenix Mantle and Flashover Sigil cleared eight enemies with seven jumps in one round.
- Dusk Step priority, five fights per region, seed 11, region 2 fight 5. Four turns stolen over 15 rounds. This is a separate expedition from the fire clear.
- Packaged Windows player, seed 5201. The release campaign cleared 18 battles including three gates, with 135 orders, 107 skills and 19 guards. It resumed after the first battle and ended without a final shop. Field layouts can vary between player runs.

### Leader trials balance pass

Run the packaged player with plan `leader-trials` for lock previews, all ten independent achievements in reverse order, simultaneous unlocks, duplicate settlement, missed goals, roster serialization, recruit eligibility, tracked draft draws and removing affinity gear. The tests inject single-run scores for each achievement. They do not play ten full campaigns. The editor comparison also checks Iona, Sable and Mira in combat.

The same 600 plans and seeds now cover 12,124 fights. Across 2,233 late ordinary fights in the main eight plans, medians were four rounds and 12 commands. The comparison uses a fresh roster. It measures the equipment changes separately from unlocked heroes.

| Strategy | Previous wins | Current wins out of 50 |
| --- | ---: | ---: |
| Attack only | 0 | 0 |
| Untracked | 24 | 25 |
| Fire | 44 | 44 |
| Blood Nail | 19 | 32 |
| Fusion | 44 | 40 |
| Turn theft | 21 | 27 |
| Break | 17 | 40 |
| Lifesteal | 27 | 30 |
| Critical hits | 22 | 28 |
| Keep all three slimes | 22 | 24 |
| Prioritize fire spells | 37 | 37 |
| Prioritize Dusk Step | 15 | 22 |

The fire clear on seed 1 still takes one round. The automated tempo plan stole five turns from the second gate boss in 13 rounds on seed 6 at five fights per region. The Dusk Step priority script peaked at two steals, down from four. The regression test now checks both strategies separately, requiring four steals for automated tempo and at least two for Dusk Step priority.
