# Glasswake

A fantasy party roguelike for Unity 6. Open [Glasswake.unity](Assets/Scenes/Glasswake.unity) and press **Play**. The game uses landscape orientation.

## Play

- Move with WASD, the arrow keys, or the touch pad. Random encounters occur as you walk. The minimap shows your position across the entire region.
- Ren leads the expedition. Recruits follow his trail and join the next fight. Up to four members travel together. Assign reserves to companion slots or move equipment between characters in **Party and gear**.
- Choose **Attack**, a character skill, or **Guard** for every living party member. Press **1**, **2**, or **3**, or use the on-screen buttons. For a fight with multiple enemies, pick a target by number or from the enemy panel. **Esc** steps back during planning.
- Actions resolve one at a time in speed order, with a small initiative roll each round. Accuracy affects the chance to land attacks and unlocks extra hits. Guard resolves first, cuts incoming damage, and restores focus. A **!** flags a boss's special round.
- Each of the four waves has three minutes of active exploration and combat. The clock pauses for rewards, party management, and camp. At zero, the boss cutscene takes over, including during a wild encounter.
- Each win awards XP, gold, and one pick from four cards. Existing recruits gain a rank when picked again. Spend gold at camp after each boss.

## Add content

The [content catalog](Assets/Resources/Glasswake/Catalog.json) defines characters, equipment, enemies, and regions. Battle rules live in [PartyBattle.cs](Assets/Glasswake/PartyBattle.cs), and progression and reward odds live in [RunCatalog.cs](Assets/Glasswake/RunCatalog.cs).

- Add a character to `rewards` with a unique ID, category `Recruit`, family, tier, stat bonuses, speed, accuracy, and a supported skill. `starter` defines Ren separately. Add a style to `CAST` or `CREATURES` in the art generator to give a recruit directional and battle poses.
- Add gear with category `Equipment` and slot `Blade`, `Ward`, or `Sigil`. Define its price, tier, stats, icon, and `wornArt`. Items with `iconStyle` get individual icons. The worn atlas `gear_<wornArt>_<tier>.png` follows the same pose grid as the character.
- Add a `Relic` slot item with an `aura` containing both benefits and penalties. Only active holders contribute their aura, and each unique equipped relic contributes once.
- Add a `Skill` reward with a `teaches` definition specifying `damage` (`Melee` or `Magic`), `cost` in Focus, `scaling` in percent, and the animation effect. `power`, `hits`, healing, Break pressure, and a status are optional. A lesson belongs permanently to the member selected on the reward screen.
- Gear effects specify `trigger`, `kind`, and `amount`. Status effects also specify `status` and `rounds`. See the catalog for examples of warding on Guard, healing when hit, extra Break on skills, and Focus on Break.
- Add normal enemies to a wave's `encounters`. `encounterSize` caps how many can appear together. Each wave has one boss, a map, a battle backdrop, and an entry tile. Bosses can trigger a special such as `Ward`, `Drain`, or `Renew` on a configured round interval.
- Maps use 12×12-pixel tiles. The map PNG dimensions must match its `_terrain.txt` grid. `g`, `p`, and `b` represent grass, road, and a walkable bridge. Other tiles block movement. The four included maps are each 128×96 tiles, with animated accents for each region.

The draft shows recruits, gear, and skill lessons in one four-card row. Levels 1–2 guarantee two recruit picks, and levels 3–5 guarantee one. The first region and levels below 5 cap at Rare, Epic unlocks at level 7 in the second region or later, and Legendary unlocks at level 11 in the third region or later. Average active-party Luck adjusts the chance of rarities already unlocked. Draft and camp cards show the selected member's changes, including party-wide relic modifiers. The Waystone camp stocks gear.

Break gauges show remaining stability. A broken fighter takes increased damage and loses their next turn. Guard restores stability and blocks special ailments. The enemy list shows the target and ailment for upcoming boss specials. Open **Battle help** for the full status reference.

Click or tap an enemy sprite or entry to set the target, or press Tab. Attack uses the marked target. **Skills** opens the active member's techniques, and **Auto** plans turns while preserving the usual combat resolution. Bosses gain Ward and power at half HP and use their specials more often.

Damage uses the matching Melee or Magic stat multiplied by the attack or skill's scaling, adds flat damage bonuses, and then applies Damage %. Magic uses half the target's Armor unless the skill ignores it. Crit Chance applies to attacks and skills. Dodge applies to normal enemy attacks, HP Regen heals at round start, and Life Steal uses damage actually dealt. Speed determines initiative and Accuracy affects basic attacks. Open **Party and gear → Stats** to see the resulting numbers.

## Pixel art

[Art/Source](Art/Source) keeps the original party illustrations. The generator draws the low-resolution party and creature sprites, castles, field props, terrain, and arenas. The [World atlases](Art/Source/World) retain source art for items and some enemies. [ImageGen prompts](Art/Source/World/Prompts.md)

Party animation sheets use eight columns of 28×35 frames. Rows are down, up, side, attack, skill, guard, hit, fallen, and battle idle. Right-facing movement mirrors the side strip. Enemies have their own idle, windup, strike, and recoil poses. Effects and numbers land on the strike beat.

Run `python Art/DrawGlasswake.py` to regenerate the [sprites, arenas, maps, and collision grids](Assets/Resources/Glasswake/Pixel). Use `python Art/DrawGlasswake.py --cast-only` to regenerate the cast, animation sheets, equipment, and combat effects. New PNGs should use point filtering and uncompressed import settings.

## Unity MCP

The Unity package is pinned to MCP for Unity 10.3.0. Codex uses the streamable HTTP endpoint `http://127.0.0.1:8080/mcp`. On another machine, install Python and uv, then register the endpoint.

```powershell
codex mcp add unity --url http://127.0.0.1:8080/mcp
```

Open **Window → MCP for Unity**, choose **HTTP Local**, and start the server with the project open in a licensed Unity Editor. Use a fresh Codex session after registering the endpoint. [MCP for Unity installation guide](https://github.com/CoplayDev/unity-mcp/blob/beta/website/docs/getting-started/install.md)
