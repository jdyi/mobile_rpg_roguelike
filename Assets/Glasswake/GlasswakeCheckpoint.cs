using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        [SerializeField] private bool saveExpedition;
        private string checkpointKey = "Glasswake.Expedition";
        private ExpeditionCheckpoint checkpoint;
        private string checkpointNotice;
        private float nextCheckpointAt;
        private bool suspendedFromField;

        private ExpeditionCheckpoint ReadCheckpoint()
        {
            if (!saveExpedition || !PlayerPrefs.HasKey(checkpointKey)) return null;
            try
            {
                var saved = JsonUtility.FromJson<ExpeditionCheckpoint>(PlayerPrefs.GetString(checkpointKey));
                if (saved?.version == ExpeditionCheckpoint.Format && saved.expedition != null) return saved;
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning("Could not read the saved Glasswake expedition. " + exception.Message);
            }
            checkpointNotice = "Saved expedition could not be loaded.";
            return null;
        }

        private bool SaveCheckpoint(Phase screen, FoeDefinition[] foes = null, int seed = 0)
        {
            nextCheckpointAt = Time.unscaledTime + 5;
            if (run == null) return false;
            var wave = run.CurrentWave;
            var site = screen == Phase.Omen ? approachingSpecial : specialFight;
            var saved = new ExpeditionCheckpoint
            {
                screen = (screen is Phase.Menu or Phase.Pack ? Phase.Field : screen).ToString(), expedition = run.Capture(),
                position = position, facing = facing, roomPosition = roomPosition, remaining = remaining, trail = trail.Capture(),
                distance = distance, encounterAt = encounterAt, autoBattle = autoBattle,
                boss = screen == Phase.Omen ? site == null : boss, chestDraft = chestDraft,
                house = currentHouse == null ? null : ExpeditionCheckpoint.HouseKey(wave, currentHouse),
                special = site == null ? null : ExpeditionCheckpoint.SpecialKey(wave, site),
                retreatedFrom = retreatedFrom == null ? null : ExpeditionCheckpoint.SpecialKey(wave, retreatedFrom),
                openedHouses = catalog.waves.SelectMany(area => area.houses.Where(openedHouses.Contains)
                    .Select(house => ExpeditionCheckpoint.HouseKey(area, house))).ToArray(),
                restedHouses = catalog.waves.SelectMany(area => area.houses.Where(restedHouses.Contains)
                    .Select(house => ExpeditionCheckpoint.HouseKey(area, house))).ToArray(),
                collectedSupplies = catalog.waves.SelectMany(area => area.supplies.Where(collectedSupplies.Contains)
                    .Select(supply => ExpeditionCheckpoint.SupplyKey(area, supply))).ToArray(),
                clearedSpecials = catalog.waves.SelectMany(area => area.specials.Where(clearedSpecials.Contains)
                    .Select(monster => ExpeditionCheckpoint.SpecialKey(area, monster))).ToArray(),
                foes = foes?.Select(foe => foe.name).ToArray(), battleSeed = seed, arena = battleArena,
                report = report, battleGold = battleGold, battleStartingLevels = battleStartingLevels, paidRefreshes = paidRefreshes,
                offers = RewardIds(offers), campLessons = RewardIds(campLessonOffers),
                campPurchases = RewardIds(campPurchases), campSkills = campSkills
            };
            if (!saveExpedition)
            {
                checkpoint = saved;
                return true;
            }
            try
            {
                PlayerPrefs.SetString(checkpointKey, JsonUtility.ToJson(saved));
                if (rosterDirty) PlayerPrefs.SetString(RosterKey, JsonUtility.ToJson(roster));
                PlayerPrefs.Save();
                checkpoint = saved;
                rosterDirty = false;
                return true;
            }
            catch (PlayerPrefsException exception)
            {
                Debug.LogWarning("Could not save the Glasswake expedition. " + exception.Message);
                return false;
            }
        }

        private static string[] RewardIds(IEnumerable<RewardDefinition> rewards) => rewards?.Select(item => item.id).ToArray();

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveCurrentCheckpoint();
        }

        private void OnApplicationQuit() => SaveCurrentCheckpoint();

        private void SaveCurrentCheckpoint()
        {
            // The encounter entry snapshot preserves the party before combat effects and keeps the same battle seed.
            if (phase is not (Phase.Arrival or Phase.Roster or Phase.Battle)) SaveCheckpoint(phase);
        }

        private void ConfirmNewExpedition()
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, FieldWidth, FieldHeight, new Color(Ink.r, Ink.g, Ink.b, .92f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            ui.Frame(298, 210, 684, 293, Gold, Panel, parent);
            ui.Label("Start a new expedition?", 332, 238, 616, 54, 31, Cream, bold: true, parent: parent);
            ui.Label("Starting fresh replaces the saved expedition on this device.", 332, 303, 616, 70, 20, Muted, parent: parent);
            ui.Action("Keep saved expedition", 332, 406, 297, 55, CloseBattleHelp, true, parent);
            ui.Action("Start fresh", 651, 406, 297, 55, OpenRoster, parent: parent);
        }

        private void ContinueExpedition()
        {
            var saved = checkpoint;
            if (saved == null) return;
            if (suspendedFromField && saved.screen == nameof(Phase.Field) && saved.expedition.id == run?.Id)
            {
                suspendedFromField = false;
                Open(Phase.Field);
                return;
            }
            try
            {
                RestoreExpedition(saved);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
            {
                Debug.LogWarning("Could not restore the Glasswake expedition. " + exception.Message);
                run = null;
                checkpoint = null;
                checkpointNotice = "Saved expedition could not be loaded.";
                Open(Phase.Arrival);
            }
        }

        private void RestoreExpedition(ExpeditionCheckpoint saved)
        {
            if (!Enum.TryParse(saved.screen, out Phase screen) || screen is Phase.Arrival or Phase.Roster or Phase.Menu or Phase.Pack ||
                !Enum.IsDefined(typeof(Phase), screen))
                throw new InvalidDataException("The saved screen is invalid.");
            var restoredRun = Expedition.Restore(catalog, saved.expedition, unlocked);
            var wave = restoredRun.CurrentWave;
            var loadedRegion = new RegionMap(wave);
            var house = wave.houses.SingleOrDefault(site => ExpeditionCheckpoint.HouseKey(wave, site) == saved.house);
            var special = wave.specials.SingleOrDefault(site => ExpeditionCheckpoint.SpecialKey(wave, site) == saved.special);
            if ((screen == Phase.House || saved.chestDraft) && house == null ||
                (screen is Phase.Omen or Phase.Battle) && !string.IsNullOrEmpty(saved.special) && special == null)
                throw new InvalidDataException("The saved encounter or cottage is missing.");

            var entries = catalog.AllRewards.ToDictionary(entry => entry.id);
            var restoredOffers = saved.offers?.Select(id => entries[id]).Where(entry => !entry.Recruit || restoredRun.CanRecruit(entry)).ToArray()
                ?? Array.Empty<RewardDefinition>();
            var restoredLessons = saved.campLessons?.Select(id => entries[id]).ToArray();
            var restoredPurchases = saved.campPurchases?.Select(id => entries[id]).ToArray() ?? Array.Empty<RewardDefinition>();
            FoeDefinition[] foes = null;
            if (screen == Phase.Battle)
            {
                foes = saved.boss ? new[] { wave.boss } : special != null ? new[] { special.foe }
                    : saved.foes?.Select(name => wave.encounters.Single(foe => foe.name == name)).ToArray();
                if (foes == null || foes.Length is < 1 or > Expedition.FormationLimit)
                    throw new InvalidDataException("The saved enemy formation is invalid.");
            }

            run = restoredRun;
            random = new System.Random();
            region = loadedRegion;
            currentHouse = house;
            specialFight = special;
            retreatedFrom = wave.specials.SingleOrDefault(site => ExpeditionCheckpoint.SpecialKey(wave, site) == saved.retreatedFrom);
            openedHouses.Clear();
            clearedSpecials.Clear();
            restedHouses.Clear();
            collectedSupplies.Clear();
            var visited = new HashSet<string>(saved.openedHouses ?? Array.Empty<string>());
            var defeated = new HashSet<string>(saved.clearedSpecials ?? Array.Empty<string>());
            var rested = new HashSet<string>(saved.restedHouses ?? Array.Empty<string>());
            var gathered = new HashSet<string>(saved.collectedSupplies ?? Array.Empty<string>());
            foreach (var area in catalog.waves)
            {
                openedHouses.UnionWith(area.houses.Where(site => visited.Contains(ExpeditionCheckpoint.HouseKey(area, site))));
                clearedSpecials.UnionWith(area.specials.Where(site => defeated.Contains(ExpeditionCheckpoint.SpecialKey(area, site))));
                restedHouses.UnionWith(area.houses.Where(site => rested.Contains(ExpeditionCheckpoint.HouseKey(area, site))));
                collectedSupplies.UnionWith(area.supplies.Where(site => gathered.Contains(ExpeditionCheckpoint.SupplyKey(area, site))));
            }
            position = region.CanEncounter(saved.position) ? saved.position : region.Entry;
            facing = saved.facing == Vector2.zero ? Vector2.up : saved.facing.normalized;
            if (position == saved.position && saved.trail?.Length > 0 && saved.trail.All(region.CanEncounter))
                trail.Restore(saved.trail, position);
            else trail.Stage(region, position, facing);
            cameraReady = false;
            cameraVelocity = Vector2.zero;
            walkDistance = 0;
            roomPosition = saved.roomPosition;
            roomFacing = MotionPose.Up;
            remaining = Mathf.Clamp(saved.remaining, 0, catalog.waveSeconds);
            distance = saved.distance;
            encounterAt = saved.encounterAt;
            boss = saved.boss;
            chestDraft = saved.chestDraft;
            autoBattle = saved.autoBattle;
            report = saved.report;
            battleArena = saved.arena;
            battleGold = saved.battleGold;
            battleStartingLevels = saved.battleStartingLevels ?? Array.Empty<int>();
            paidRefreshes = saved.paidRefreshes;
            offers = restoredOffers;
            campLessonOffers = restoredLessons;
            campPurchases.Clear();
            campPurchases.UnionWith(restoredPurchases);
            campSkills = saved.campSkills && campLessonOffers != null;
            gearRecipient = run.Leader;
            pendingEquip = null;

            if (screen == Phase.Battle) PlayEncounter(foes, boss, special, saved.battleSeed);
            else if (screen == Phase.Omen) BeginOmen(special?.foe ?? wave.boss, special);
            else Open(screen);
        }
    }
}
