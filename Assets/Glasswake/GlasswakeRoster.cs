using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public enum RosterMilestone { Battle, Gate, Treasure, Rest, HealthSupplies, ManaSupplies, Elite, Victory }

    [Serializable]
    internal sealed class RosterProgress
    {
        public bool sunrise;
        public int peakDamage, longestChain, thefts, recordHp;
        public List<string> found = new(), history = new();
        public int expeditions;
        public string lastExpedition;
        public int[] counts = new int[Enum.GetValues(typeof(RosterMilestone)).Length];
        public string[] characters = Array.Empty<string>();

        public int Count(RosterMilestone milestone) => counts[(int)milestone];

        public RewardDefinition Next(RunCatalog catalog) =>
            catalog.Leaders.Skip(1).FirstOrDefault(hero => !characters.Contains(hero.id));

        public string[] Complete(RunCatalog catalog, string id, int[] milestones, string leadId)
        {
            if (id == lastExpedition) return Array.Empty<string>();
            lastExpedition = id;
            expeditions++;
            for (int i = 0; i < counts.Length; i++) counts[i] += milestones[i];
            var next = Next(catalog);
            if (next == null || expeditions < next.unlockRuns ||
                catalog.Leaders.ElementAt(next.rosterOrder - 1).id != leadId) return Array.Empty<string>();
            // Ren's introductory goal spans expeditions. Later trials must be completed in one run.
            var scores = next.rosterOrder == 1 ? counts : milestones;
            if (scores[(int)next.UnlockMilestone] < next.unlockCount ||
                scores[(int)next.UnlockCompanion] < next.unlockWithCount) return Array.Empty<string>();
            var earned = new[] { next.id };
            characters = characters.Concat(earned).ToArray();
            return earned;
        }
    }

    public sealed partial class GlasswakeGame
    {
        private const string RosterKey = "Glasswake.Roster.Progression2";
        private readonly HashSet<string> unlocked = new();
        private RosterProgress roster;
        private RewardDefinition selectedLeader;
        private Phase rosterReturn;
        private bool rosterDirty;

        private void LoadRoster()
        {
            if (saveExpedition && PlayerPrefs.HasKey(RosterKey))
            {
                try { roster = JsonUtility.FromJson<RosterProgress>(PlayerPrefs.GetString(RosterKey)); }
                catch (ArgumentException) { roster = null; }
            }
            roster ??= new RosterProgress();
            Array.Resize(ref roster.counts, Enum.GetValues(typeof(RosterMilestone)).Length);
            roster.characters ??= Array.Empty<string>();
            roster.found ??= new List<string>();
            roster.history ??= new List<string>();
            unlocked.UnionWith(roster.characters);
        }

        private bool LeaderUnlocked(RewardDefinition leader) => leader != null && (leader == catalog.starter || unlocked.Contains(leader.id));

        private void CompleteExpedition(bool victory)
        {
            if (roster.lastExpedition != run.Id)
            {
                RecordJourney(victory);
                var milestones = new int[roster.counts.Length];
                milestones[(int)RosterMilestone.Battle] = run.BattlesWon;
                milestones[(int)RosterMilestone.Gate] = run.Wave + (victory ? 1 : 0);
                milestones[(int)RosterMilestone.Treasure] = openedHouses.Count;
                milestones[(int)RosterMilestone.Rest] = restedHouses.Count;
                milestones[(int)RosterMilestone.HealthSupplies] = collectedSupplies.Count(site => site.health > 0);
                milestones[(int)RosterMilestone.ManaSupplies] = collectedSupplies.Count(site => site.mana > 0);
                milestones[(int)RosterMilestone.Elite] = clearedSpecials.Count;
                milestones[(int)RosterMilestone.Victory] = victory ? 1 : 0;
                run.EarnedLeaders = roster.Complete(catalog, run.Id, milestones, run.Leader.Character.id);
                unlocked.UnionWith(run.EarnedLeaders);
                foreach (var hero in catalog.Leaders.Where(hero => run.EarnedLeaders.Contains(hero.id)))
                    if (!roster.found.Contains(hero.name)) roster.found.Add(hero.name);
                rosterDirty = true;
                if (run.EarnedLeaders.Length > 0) sounds.Unlock();
            }
            Open(victory ? Phase.Victory : Phase.Defeat);
        }

        private void DrawRosterResults(float y)
        {
            var earned = catalog.Leaders.Where(leader => run.EarnedLeaders.Contains(leader.id)).ToArray();
            ui.Frame(263, y, 754, 82, earned.Length > 0 ? Gold : Rule, Panel);
            if (earned.Length > 0)
            {
                ui.Label("NEW CHARACTER", 277, y + 6, 188, 21, 15, Gold, bold: true);
                ui.Label("Lead or recruit next run", 277, y + 30, 183, 40, 15, Cream);
                float slotWidth = Mathf.Min(76, 536f / earned.Length);
                for (int i = 0; i < earned.Length; i++)
                {
                    var leader = earned[i];
                    float x = 465 + i * slotWidth;
                    ui.Picture(leader.art, x + (slotWidth - 45) * .5f, y + 4, 45, 47);
                    ui.Label(leader.name.Split(',')[0], x, y + 50, slotWidth, 25, 14, Cream, TextAnchor.MiddleCenter);
                }
            }
            else if (catalog.Leaders.Any(leader => !LeaderUnlocked(leader)))
            {
                ui.Label("ROSTER PROGRESS", 277, y + 6, 193, 23, 15, Gold, bold: true);
                ui.Label($"Expeditions finished   {roster.expeditions}", 277, y + 32, 253, 28, 17, Cream);
                var next = roster.Next(catalog);
                ui.Action("Next unlock  /  " + next.name.Split(',')[0], 566, y + 16, 418, 50, () => ShowTrial(next));
            }
            else ui.Label("All expedition leaders unlocked", 277, y + 20, 718, 40, 20, Mint);
        }

        private static string TrialMetric(RosterMilestone metric) => metric switch
        {
            RosterMilestone.Battle => "Battles won",
            RosterMilestone.Gate => "Gate bosses defeated",
            RosterMilestone.Treasure => "Cottage chests opened",
            RosterMilestone.Rest => "Cottages rested at",
            RosterMilestone.HealthSupplies => "Green bottles collected",
            RosterMilestone.ManaSupplies => "Blue bottles collected",
            RosterMilestone.Elite => "Special encounters won",
            _ => "Expeditions won"
        };

        private void ShowTrial(RewardDefinition hero)
        {
            var previous = catalog.Leaders.ElementAt(hero.rosterOrder - 1);
            var next = roster.Next(catalog);
            var panel = Modal("Unlock " + hero.name);
            bool intro = hero.rosterOrder == 1;
            ui.Picture(hero.art, 36, 124, 264, 264, panel);
            ui.Label("Lead with " + previous.name.Split(',')[0], 328, 91, 610, 46, 27, Gold, bold: true, parent: panel);
            ui.Label(intro ? $"Across expeditions   /   {Math.Min(hero.unlockRuns, roster.expeditions)} of {hero.unlockRuns} finished" :
                "Complete both goals in one expedition.", 328, 144, 604, 41, 20, Muted, parent: panel);
            void Objective(RosterMilestone metric, int target, int y)
            {
                string score = intro ? $"{Math.Min(target, roster.Count(metric))} / {target}" : target.ToString();
                ui.Label(TrialMetric(metric), 328, y, 435, 44, 22, Cream, parent: panel);
                ui.Label(score, 765, y, 145, 44, 23, Gold, TextAnchor.MiddleRight, true, panel);
            }
            Objective(hero.UnlockMilestone, hero.unlockCount, 202);
            Objective(hero.UnlockCompanion, hero.unlockWithCount, 252);
            ui.Label(hero.skill + "   /   " + hero.detail, 328, 315, 592, 86, 19, Cream, parent: panel);
            ui.Label("Equip any " + catalog.FindBuild(hero.affinity).name + " piece for " + hero.bond.Changes() + "\n" + hero.BondEffect,
                38, 397, 906, 75, 20, Mint, TextAnchor.MiddleCenter, true, panel);
            ui.Label(next == hero ? "Earn at results. Lead or recruit from the next expedition." :
                "Unlock " + next.name.Split(',')[0] + " first. Trials open in order.", 38, 479, 678, 70, 19, Muted, parent: panel);
            ui.Action("Back", 744, 485, 188, 58, CloseBattleHelp, true, panel);
        }

        private void OpenRoster()
        {
            rosterReturn = phase;
            selectedLeader = run != null && LeaderUnlocked(run.Leader.Character) ? run.Leader.Character : catalog.starter;
            Open(Phase.Roster);
        }

        private void DrawRoster()
        {
            ui.Picture("arrival", 0, 0, 1280, 720, preserveAspect: false);
            ui.Box(0, 0, 1280, 720, new Color(Ink.r, Ink.g, Ink.b, .94f));
            var leaders = catalog.Leaders.ToArray();
            if (!LeaderUnlocked(selectedLeader)) selectedLeader = catalog.starter;
            var selected = selectedLeader;
            Header("NEW EXPEDITION", "Choose your lead", $"{leaders.Count(LeaderUnlocked)} / {leaders.Length} unlocked");
            ui.Frame(32, 111, 474, 512, Gold, Panel);
            ui.Box(56, 132, 426, 268, Ink);
            ui.Picture(selected.art, 137, 140, 267, 250);
            ui.Label(selected.name, 56, 407, 430, 44, 30, Cream, bold: true);
            var preview = new PartyMember(selected, 1);
            string role = preview.MaxFocus == 0 ? "Mana caster" : preview.MaxMana == 0 ? "Focus fighter" : "Focus and Mana";
            ui.Label(role + "  /  " + preview.BaseSkill.name, 58, 458, 423, 30, 18, Mint);
            ui.Label($"{preview.MaxHealth()} HP    {preview.MaxMana} Mana    {preview.MaxFocus} Focus", 58, 490, 423, 30, 17, Cream);
            ui.Label(selected.detail, 58, 519, 423, 42, 16, Muted, TextAnchor.UpperLeft);
            string trait = selected == catalog.starter ? preview.BaseSkill.ScalingText :
                catalog.FindBuild(selected.affinity).name + " gear  /  " + selected.bond.Changes() + "\n" + selected.BondEffect;
            ui.Label(trait, 58, 565, 423, 50, 16, Mint, bold: true);
            var next = roster.Next(catalog);
            for (int i = 0; i < leaders.Length; i++)
            {
                var leader = leaders[i];
                bool open = LeaderUnlocked(leader);
                float x = 529 + i % 4 * 180;
                float y = 111 + i / 4 * 173;
                if (!open)
                {
                    var trial = ui.Action("", x, y, 167, 157, () => ShowTrial(leader));
                    trial.name = "Trial " + leader.id;
                    ui.Frame(0, 0, 167, 157, next == leader ? Gold : Rule, Hex("202436"), trial.transform);
                    ui.Picture(leader.art, 35, 4, 97, 94, trial.transform).color = new Color(.48f, .5f, .64f);
                    ui.Picture("lock_roster", 110, 58, 35, 37, trial.transform).name = "Locked roster slot";
                    ui.Label(leader.name.Split(',')[0], 6, 99, 155, 27, 19, Cream, TextAnchor.MiddleCenter, true, trial.transform);
                    ui.Label(next == leader ? "View challenge" : "After " + leaders[i-1].name.Split(',')[0],
                        4, 126, 159, 23, 15, next == leader ? Gold : Muted, TextAnchor.MiddleCenter, parent: trial.transform);
                    continue;
                }
                var card = ui.Action("", x, y, 167, 157, () => { selectedLeader = leader; Open(Phase.Roster); });
                card.name = "Preview " + leader.name.Split(',')[0];
                if (selected == leader) ui.Frame(0, 0, 167, 157, Gold, Panel, card.transform);
                ui.Picture(leader.art, 27, 7, 113, 101, card.transform);
                ui.Label(leader.name.Split(',')[0], 8, 106, 151, 24, 19, Cream, TextAnchor.MiddleCenter, true, card.transform);
                ui.Label("Unlocked", 8, 130, 151, 20, 14, Mint, TextAnchor.MiddleCenter, parent: card.transform);
            }
            if (next != null)
                ui.Action("Unlock " + next.name.Split(',')[0] + "  /  View goals", 532, 646, 368, 49, () => ShowTrial(next));
            ui.Action("Back", 33, 646, 154, 49, () => Open(rosterReturn));
            var enter = ui.Action("Cross the threshold", 925, 646, 322, 49, null, true);
            enter.onClick.AddListener(() =>
            {
                if (LeaderUnlocked(selectedLeader)) StartCoroutine(EnterCastleGreen(enter));
            });
        }

    }
}
