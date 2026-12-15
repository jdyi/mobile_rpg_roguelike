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
                distance = distance, encounterAt = encounterAt, autoBattle = autoBattle, fieldElapsed = fieldElapsed,
                layouts = layouts.Select(entry => entry.Value.Capture(entry.Key)).ToArray(),
                boss = screen == Phase.Omen ? site == null : boss, chestDraft = chestDraft,
                house = currentHouse == null ? null : ExpeditionCheckpoint.HouseKey(wave, currentHouse),
                special = site == null ? null : ExpeditionCheckpoint.SpecialKey(wave, site),
                openedHouses = layouts.SelectMany(entry => entry.Value.Houses.Where(openedHouses.Contains)
                    .Select(house => ExpeditionCheckpoint.HouseKey(catalog.waves[entry.Key], house))).ToArray(),
                restedHouses = layouts.SelectMany(entry => entry.Value.Houses.Where(restedHouses.Contains)
                    .Select(house => ExpeditionCheckpoint.HouseKey(catalog.waves[entry.Key], house))).ToArray(),
                collectedSupplies = layouts.SelectMany(entry => entry.Value.Supplies.Where(collectedSupplies.Contains)
                    .Select(supply => ExpeditionCheckpoint.SupplyKey(catalog.waves[entry.Key], supply))).ToArray(),
                clearedSpecials = layouts.SelectMany(entry => entry.Value.Specials.Where(clearedSpecials.Contains)
                    .Select(monster => ExpeditionCheckpoint.SpecialKey(catalog.waves[entry.Key], monster))).ToArray(),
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
            var savedLayouts = (saved.layouts ?? Array.Empty<FieldLayoutData>()).ToDictionary(entry => entry.wave);
            var loadedRegion = new RegionMap(wave, legacyLayout: !savedLayouts.TryGetValue(restoredRun.Wave, out var currentLayout) ||
                currentLayout.version == 0);
            var restoredLayouts = new Dictionary<int, FieldLayout>();
            for (int i = 0; i <= restoredRun.Wave; i++)
            {
                var area = catalog.waves[i];
                savedLayouts.TryGetValue(i, out var data);
                if (data != null && (data.houses?.Length != area.houses.Length || data.specials?.Length != area.specials.Length ||
                    data.supplies == null || data.supplies.Any(site => site == null)))
                    throw new InvalidDataException("The saved region layout is incomplete.");
                restoredLayouts.Add(i, new FieldLayout(area, data));
            }
            var layout = restoredLayouts[restoredRun.Wave];
            loadedRegion.PlaceCottages(layout.Houses);
            var house = layout.Houses.SingleOrDefault(site => ExpeditionCheckpoint.HouseKey(wave, site) == saved.house);
            var special = layout.Specials.SingleOrDefault(site => ExpeditionCheckpoint.SpecialKey(wave, site) == saved.special);
            if ((screen == Phase.House || saved.chestDraft) && house == null ||
                (screen is Phase.Omen or Phase.Battle) && !string.IsNullOrEmpty(saved.special) && special == null)
                throw new InvalidDataException("The saved encounter or cottage is missing.");

            var entries = catalog.AllRewards.ToDictionary(entry => entry.id);
            var restoredOffers = saved.offers?.Select(id => entries[id]).Where(entry => !entry.Recruit || restoredRun.CanRecruit(entry) || entry.fusionOnly && restoredRun.CanFuseSlimes).ToArray()
                ?? Array.Empty<RewardDefinition>();
            if (screen == Phase.Draft && !saved.chestDraft && restoredOffers.Length < (saved.offers?.Length ?? 0))
                restoredOffers = restoredOffers.Concat(RewardDraft.Roll(restoredRun, new System.Random(), restoredRun.Leader.Level,
                    restoredOffers, special != null)).Take(4).ToArray();
            var restoredLessons = saved.campLessons?.Select(id => entries[id]).ToArray();
            var restoredPurchases = saved.campPurchases?.Select(id => entries[id]).ToArray() ?? Array.Empty<RewardDefinition>();
            FoeDefinition[] foes = null;
            if (screen == Phase.Battle)
            {
                foes = saved.boss ? new[] { restoredRun.Gate } : special != null ? new[] { special.foe }
                    : saved.foes?.Select(name => name.StartsWith("Mimic ", StringComparison.Ordinal)
                        ? wave.encounters.Single(foe => foe.name == name.Substring(6)).AsMimic()
                        : wave.encounters.Single(foe => foe.name == name)).ToArray();
                if (foes == null || foes.Length is < 1 or > Expedition.FormationLimit)
                    throw new InvalidDataException("The saved enemy formation is invalid.");
            }

            run = restoredRun;
            random = new System.Random();
            region = loadedRegion;
            currentHouse = house;
            specialFight = special;
            layouts.Clear();
            foreach (var entry in restoredLayouts) layouts.Add(entry.Key, entry.Value);
            openedHouses.Clear();
            clearedSpecials.Clear();
            restedHouses.Clear();
            collectedSupplies.Clear();
            var visited = new HashSet<string>(saved.openedHouses ?? Array.Empty<string>());
            var defeated = new HashSet<string>(saved.clearedSpecials ?? Array.Empty<string>());
            var rested = new HashSet<string>(saved.restedHouses ?? Array.Empty<string>());
            var gathered = new HashSet<string>(saved.collectedSupplies ?? Array.Empty<string>());
            foreach (var (index, sites) in layouts)
            {
                var area = catalog.waves[index];
                openedHouses.UnionWith(sites.Houses.Where(site => visited.Contains(ExpeditionCheckpoint.HouseKey(area, site))));
                clearedSpecials.UnionWith(sites.Specials.Where(site => defeated.Contains(ExpeditionCheckpoint.SpecialKey(area, site))));
                restedHouses.UnionWith(sites.Houses.Where(site => rested.Contains(ExpeditionCheckpoint.HouseKey(area, site))));
                collectedSupplies.UnionWith(sites.Supplies.Where(site => gathered.Contains(ExpeditionCheckpoint.SupplyKey(area, site))));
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
            bedContact = false;
            fieldElapsed = Mathf.Max(0, saved.fieldElapsed);
            remaining = Mathf.Clamp(saved.remaining, 0, catalog.waveSeconds + wave.specials.Length * SpecialTimeBonus);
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
            offers = screen == Phase.Draft ? RewardDraft.EnsureUseful(run,
                RewardDraft.IncludeFusion(run, restoredOffers.Distinct().ToArray()), run.Leader.Level, random) : restoredOffers;
            campLessonOffers = restoredLessons;
            campPurchases.Clear();
            campPurchases.UnionWith(restoredPurchases);
            campSkills = saved.campSkills && campLessonOffers != null;
            gearRecipient = run.Leader;
            pendingEquip = null;

            if (screen == Phase.Battle) PlayEncounter(foes, boss, special, saved.battleSeed);
            else if (screen == Phase.Omen) BeginOmen(special?.foe ?? run.Gate, special);
            else Open(screen);
        }
    }
}
