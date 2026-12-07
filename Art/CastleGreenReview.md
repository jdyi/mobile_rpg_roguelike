# Castle Green art review

In Unity, choose **Glasswake → Play Castle Green art review**. Walk away from the gate with Ren and Iona. After 42 map pixels of travel, their first ordinary encounter is a Bramble Slime in the courtyard. Both characters use the normal battle commands. Stop Play mode to leave the rehearsal. The rehearsal keeps its roster and expedition in memory.

## Approved Ren 18

The current rehearsal uses the auburn-haired traveler with the blue scarf and brown jacket. The original board is [RenSelection.png](Source/RenSelection.png). Its 256 × 224 crop begins at (570, 846). Ren's starting field idle, battle idle, and portraits use the extracted texture directly. His other poses use a 32 × 28 grid. Iona's copper ponytail, split red coat, and long spear distinguish her beside Ren. The first rehearsal victory offers the Ashwood Sword so its reward card and equipped appearance can be inspected together.

Run `python -B Art/DrawRen18.py` to rebuild the textures. The `approved-ren18` acceptance plan exports the live sprite texture, a native-size screen exposure, and sequential gameplay frames. The archived recording was captured in the Windows Unity player at 768 × 432. Recheck both its texture and its screen pixels with `python -B Art/VerifyRen18.py --bound Art/Ren18Review/unity-idle.png --unity Art/Ren18Review/unity-native.png`.

View the [native-size comparison](Ren18Review/compare.png) and [playable sequence](Ren18Review/castle-green.mp4).

## Iona 06, Mira 02 and Rumble 07

The three approved foregrounds come directly from the [selection sheet](Source/ApprovedCast/Selection.png). Their portraits and starting idle poses preserve the original RGB values. Each character has a separate source sheet for walking, attack, skill, guard, hit and defeat. Iona and Mira have wider contact frames so their spear and staff can extend without shrinking the character. The remaining party, enemies, landmarks, interiors, battle scenes and items are built from the [production sheets](Source/ApprovedCast).

The Windows acceptance plan `expedition-formation` stages all four approved characters facing eight enemies. `visual-polish` records their grounded walk cycle and captures the rounded field menu, special encounter lighting, classic boss art and reward cards. `expedition-art` records a seeded expedition from the title screen through results using the normal encounter, reward, equipment, and boss handlers.

The Hollowhart, Red Gatekeeper and Midnight Sun use the detailed designs from the bottom row of the [original monster sheet](Source/World/monsters.png). Run `python -B Art/DrawGlasswake.py --cast-only` to regenerate the walking and reward textures and the five-frame boss strips. The `field-loadout` acceptance plan checks the boss sprites, region maps, gate message and two-weapon loadout behavior.

The `gate-specials` plan captures warnings and contact frames for Rootbreaker, Crimson Oath and Total Eclipse. It checks the number of threatened allies, the effect of Guard on damage, and protection from Crimson Oath's Ward and Total Eclipse's Burn.

Watch the [seven-second party clip](ExpeditionReview/approved-party.mp4) to see the four travel together and take individual combat actions. The [eight-enemy formation](ExpeditionReview/eight-enemies.png) shows their silhouettes at the 768 × 432 gameplay resolution. The [boss impact frame](ExpeditionReview/boss-special.png) captures an enemy special as it lands.

The [full expedition recording](ExpeditionReview/expedition.mp4) runs 7 minutes 21 seconds from the title screen to the [victory screen](ExpeditionReview/results.png). The automated player won 25 encounters across three regions with 395 orders. The driver advances unused field time. The party clip above includes the subsequent walking-loop fix.

## Earlier motion studies

The numbered motion studies retain the earlier rehearsal art and its dimensions.

- Draw the face once per facing. Ren uses dark violet hair and a blue tunic. Iona uses copper hair, a tied ponytail and a lance. Preserve the dark eye clusters when adding gear.
- Fit each actor frame into 28 × 35 pixels and keep the boot baseline at row 32. Each row contains eight frames. In order, the rows are front walk, back walk, side walk, attack, skill, guard, hit, fallen and idle. The engine mirrors the side walk.
- For attacks, draw the ready pose in column 0, anticipation in column 1, contact in column 2 and recovery in column 3. Damage resolves on contact. Keep the grip aligned with the existing gear layer and provide an unarmed atlas for equipped blades.
- Draw the five slime frames as rest, breath, crouch, extension and recoil. Keep the flower and eyes readable through each change of shape.
- Keep the courtyard's feet and shadows below the horizon. The 320 × 128 image leaves room for the turn order and timer. Keep the uppermost pixel row clear because wider camera framing can extend that row.
- Export using point filtering, clamp wrapping, disabled mipmaps and the supplied Unity metadata. Review at phone size with combat controls visible.

Run `python -B Art/CastleGreenStyle.py` from the project root to regenerate the ten preview textures. The acceptance player's `castle-art` plan walks the party into the encounter, submits skills and captures gameplay frames. The preview textures are prefixed or infixed with `review_` so their originals can be compared during approval.
