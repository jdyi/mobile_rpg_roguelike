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
