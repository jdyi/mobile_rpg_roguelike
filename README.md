# Glasswake

A fantasy party roguelike for Unity 6. Open [Glasswake.unity](Assets/Scenes/Glasswake.unity) and press **Play**. The game uses landscape orientation.

## Play

- Move with WASD, the arrow keys, the touch pad, or a controller. Wild encounters occur as you walk. Tap the minimap to see the entire region, including gear cottages, lesson cottages, and special enemies. Walk up into a cottage doorway to enter and down through the doorway to leave. Each cottage has a one-time chest.
- Ren leads the expedition. Up to three secondary characters follow him. Recruiting at capacity lets you replace a secondary character. Move equipment between characters in **Party and gear**.
- Choose **Attack**, a character skill, or **Guard** for every living party member. Press **1**, **2**, or **3**, or use the on-screen buttons. Pick a target from the enemy panel or cycle with **Tab**. **Esc** steps back during planning.
- On a keyboard, use the arrow keys or **Tab** to highlight menu choices and **Enter** or **Space** to confirm. **Esc** closes a menu overlay. In the field, **M** opens the map and **P** opens the party and gear screen.
- On a controller, use the D-pad to highlight menu choices and the bottom face button to confirm. The right face button closes an overlay or steps back during battle planning. In the field, Start opens the map and Select opens the party and gear screen.
- The portrait strip shows initiative order. Guard resolves early, cuts damage, and restores Focus. A **!** flags an upcoming enemy special.
- Skills list their base Break damage. Empty an enemy's Break meter to make it miss its next action. Battle prompts explain Break in the opening fights and flag when the selected teammate can Guard against a special.
- The run has three waves with three minutes of exploration each. The timer pauses during fights, and a wild victory costs 10 seconds. The gate boss appears at zero. Walk into a marked special enemy to trigger an optional fight for extra XP, gold, and better loot.
- Keep your XP and gold whether you choose a reward or skip the draft. The Team row shows each member's level gains. Take or buy gear and skill lessons, then choose a teammate or keep them in **Party and gear** for later. Fallen party members return at 1 HP after a win. Refresh the reward cards or camp stock for an increasing gold cost.
- The end-of-run recap shows your team level, battle wins, special wins, and opened chests. Use **Plan a build** to choose what the reward system should look for in your next expedition.
- Glasswake saves the expedition on this device. Use **Continue expedition** after reopening the game. An interrupted fight restarts from the moment you entered it. Pending rewards and camp purchases are kept.

## Add content

The [content catalog](Assets/Resources/Glasswake/Catalog.json) defines characters, equipment, enemies, and regions. Battle rules live in [PartyBattle.cs](Assets/Glasswake/PartyBattle.cs), and progression and reward odds live in [RunCatalog.cs](Assets/Glasswake/RunCatalog.cs).

- Add a character to `rewards` with a unique ID, category `Recruit`, family, tier, stat bonuses, speed, accuracy, and a supported skill. `starter` defines Ren separately. Add a style to `CAST` or `CREATURES` in the art generator to give a recruit directional and battle poses.
- Add gear with category `Equipment` and slot `Blade`, `Ward`, or `Sigil`. Define its price, tier, stats, icon, and `wornArt`. Items with `iconStyle` get individual icons. The worn atlas `gear_<wornArt>_<tier>.png` follows the same pose grid as the character.
- Add a `Relic` slot item with an `aura` containing both benefits and penalties. Only active holders contribute their aura, and each unique equipped relic contributes once.
- Add a `Skill` reward with a `teaches` definition specifying `damage` (`Melee` or `Magic`), `cost` in Focus, `scaling` in percent, and the animation effect. `power`, `hits`, healing, Break pressure, and a status are optional. Lessons in the pack are unassigned until a teammate learns them. Camp prices default to the lesson's tier and can be set with `price`.
- Gear effects specify `trigger`, `kind`, and `amount`. Status effects also specify `status` and `rounds`. See the catalog for examples of warding on Guard, healing when hit, extra Break on skills, and Focus on Break.
- Add normal enemies to a wave's `encounters`. Each wave also defines a gate boss, stationary `specials`, and `houses` with tile coordinates. The generator places cottages and checks that doors and special enemies are reachable. `terrainArenas` maps encounter terrain to battle backdrops.
- Maps use a 128×96 grid of 12×12-pixel tiles. The map PNG dimensions must match the `_terrain.txt` grid. `g`, `p`, and `b` represent walkable grass, road, and bridge tiles.

The draft shows recruits, gear, and skill lessons in one four-card row. Levels 1–2 guarantee two recruit picks, and levels 3–5 guarantee one. The first region and levels below 5 cap at Rare, Epic unlocks at level 7 in the second region or later, and Legendary unlocks at level 11 in the third region or later. Average active-party Luck adjusts the chance of rarities already unlocked. The assignment window shows each member's equipment changes, including party-wide relic modifiers. The Waystone camp stocks gear and skill lessons.

Enemy Break gauges show remaining stability. A broken enemy takes increased damage and loses its next action. Guard blocks special ailments, and the enemy panel shows upcoming specials and their targets. Open **Battle help** for the full status reference.

Click or tap an enemy sprite or entry to set the target, or press Tab. Attack uses the marked target. **Skills** opens the active member's techniques, and **Auto** plans turns while preserving the usual combat resolution. Bosses gain Ward and power at half HP and use their specials more often.

Damage uses the matching Melee or Magic stat multiplied by the attack or skill's scaling, adds flat damage bonuses, and then applies Damage %. Magic uses half the target's Armor unless the skill ignores it. Crit Chance applies to attacks and skills. Dodge applies to normal enemy attacks, HP Regen heals at round start, and Life Steal uses damage actually dealt. Speed determines initiative and Accuracy affects basic attacks. Open **Party and gear → Stats** to see the resulting numbers.

## Pixel art

[Art/Source](Art/Source) keeps the original party illustrations. The generator draws the low-resolution party and creature sprites, castles, field props, terrain, and arenas. The [World atlases](Art/Source/World) retain source art for items and some enemies. [ImageGen prompts](Art/Source/World/Prompts.md)

Party animation sheets use eight columns of 28×35 frames. Rows are down, up, side, attack, skill, guard, hit, fallen, and battle idle. Right-facing movement mirrors the side strip. Enemies have their own idle, windup, strike, and recoil poses. Effects and numbers land on the strike beat.

The art exporter requires Python and NumPy. Run `python Art/DrawGlasswake.py` to regenerate the [sprites, arenas, maps, and collision grids](Assets/Resources/Glasswake/Pixel). Use `--cast-only` for characters, enemies, equipment, and combat effects. Run `python Art/VerifyExpeditionArt.py` to check the selected portraits, pose grids, and equipment attachments. New PNGs should use point filtering and uncompressed import settings.

## Unity MCP

The Unity package is pinned to MCP for Unity 10.3.0. Codex uses the streamable HTTP endpoint `http://127.0.0.1:8080/mcp`. On another machine, install Python and uv, then register the endpoint.

```powershell
codex mcp add unity --url http://127.0.0.1:8080/mcp
```

Open **Window → MCP for Unity**, choose **HTTP Local**, and start the server with the project open in a licensed Unity Editor. Use a fresh Codex session after registering the endpoint. [MCP for Unity installation guide](https://github.com/CoplayDev/unity-mcp/blob/beta/website/docs/getting-started/install.md)
