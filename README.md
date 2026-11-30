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

- Add a character to `rewards` with a unique ID, category `Recruit`, family, tier, stat bonuses, speed, accuracy, and a supported skill. `starter` defines Ren separately. To use one original illustration across all views, set `fixedPose` and add `<art>.png` under `Art/Source`. Characters with directional artwork use `_front`, `_back`, and `_side` frames in the pixel art folder, with optional `_walk` frames.
- Add gear with category `Equipment` and slot `Blade`, `Ward`, or `Sigil`. Define its price, tier, stat bonuses, and icon. A worn sprite atlas named `gear_<art>_<tier>.png` can supply six 48×60 frames in front idle, front walk, back idle, back walk, side idle, and side walk order. Atlas frames share the character canvas, so equipment follows the pose automatically.
- Add normal enemies to a wave's `encounters`. `encounterSize` caps how many can appear together. Each wave has one boss, a map, a battle backdrop, and an entry tile. Bosses can trigger a special such as `Ward`, `Drain`, or `Renew` on a configured round interval.
- Maps use 12×12-pixel tiles. The map PNG dimensions must match its `_terrain.txt` grid. `g`, `p`, and `b` represent grass, road, and a walkable bridge. Other tiles block movement. The four included maps are each 128×96 tiles, with animated accents for each region.

The draft uses player level in place of Brotato's shop wave. Levels 1–2 reserve two recruit slots, levels 3–5 reserve one, and eligible slots after the guarantee roll at 35%. Owned-character and shared-family weights apply to recruits, and gear and recruit rarity use the classic zero-Luck shop thresholds. [Brotato shop mechanics](https://brotato.wiki.spellsandguns.com/Shop)

## Pixel art

[Art/Source](Art/Source) supplies the original party illustrations. The selected portraits appear in recruit offers, equipment screens, and battle idle poses. [The World atlases](Art/Source/World) supply the upgraded terrain, castle, props, arenas, monsters, items, and matching side and rear views. [ImageGen prompts](Art/Source/World/Prompts.md)

Party animation sheets use four frames per row on a 56×70 canvas. The rows are down, up, side, attack, skill, guard, hit, and fallen. Right-facing movement mirrors the left-facing strip. The battle renderer plays windup, strike, and recovery as enemies and party members take their turns. Skill effects and floating numbers follow their targets.

Run `python Art/DrawGlasswake.py` to regenerate the [sprites, arenas, maps, and collision grids](Assets/Resources/Glasswake/Pixel). Use `python Art/DrawGlasswake.py --cast-only` to regenerate the cast, animation sheets, equipment, and combat effects. New PNGs should use point filtering and uncompressed import settings.

## Unity MCP

The Unity package is pinned to MCP for Unity 10.3.0. Codex uses the streamable HTTP endpoint `http://127.0.0.1:8080/mcp`. On another machine, install Python and uv, then register the endpoint.

```powershell
codex mcp add unity --url http://127.0.0.1:8080/mcp
```

Open **Window → MCP for Unity**, choose **HTTP Local**, and start the server with the project open in a licensed Unity Editor. Use a fresh Codex session after registering the endpoint. [MCP for Unity installation guide](https://github.com/CoplayDev/unity-mcp/blob/beta/website/docs/getting-started/install.md)
