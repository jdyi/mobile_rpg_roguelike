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
        public int expeditions;
        public string lastExpedition;
        public int[] counts = new int[Enum.GetValues(typeof(RosterMilestone)).Length];
        public string[] characters = Array.Empty<string>();

        public int Count(RosterMilestone milestone) => counts[(int)milestone];

        public string[] Complete(RunCatalog catalog, string id, int[] milestones)
        {
            if (id == lastExpedition) return Array.Empty<string>();
            lastExpedition = id;
            expeditions++;
            for (int i = 0; i < counts.Length; i++) counts[i] += milestones[i];
            var earned = catalog.Leaders.Where(leader => leader != catalog.starter && !characters.Contains(leader.id) &&
                expeditions >= leader.unlockRuns && Count(leader.UnlockMilestone) >= leader.unlockCount &&
                Count(leader.UnlockCompanion) >= leader.unlockWithCount).Select(leader => leader.id).ToArray();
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
            unlocked.UnionWith(roster.characters);
        }

        private bool LeaderUnlocked(RewardDefinition leader) => leader == catalog.starter || unlocked.Contains(leader.id);

        private void CompleteExpedition(bool victory)
        {
            if (roster.lastExpedition != run.Id)
            {
                var milestones = new int[roster.counts.Length];
                milestones[(int)RosterMilestone.Battle] = run.BattlesWon;
                milestones[(int)RosterMilestone.Gate] = run.Wave + (victory ? 1 : 0);
                milestones[(int)RosterMilestone.Treasure] = openedHouses.Count;
                milestones[(int)RosterMilestone.Rest] = restedHouses.Count;
                milestones[(int)RosterMilestone.HealthSupplies] = collectedSupplies.Count(site => site.health > 0);
                milestones[(int)RosterMilestone.ManaSupplies] = collectedSupplies.Count(site => site.mana > 0);
                milestones[(int)RosterMilestone.Elite] = clearedSpecials.Count;
                milestones[(int)RosterMilestone.Victory] = victory ? 1 : 0;
                run.EarnedLeaders = roster.Complete(catalog, run.Id, milestones);
                unlocked.UnionWith(run.EarnedLeaders);
                rosterDirty = true;
                if (run.EarnedLeaders.Length > 0) sounds.Unlock();
            }
            Open(victory ? Phase.Victory : Phase.Defeat);
        }

        private RewardDefinition NextLeader() => catalog.Leaders.Where(leader => !LeaderUnlocked(leader))
            .OrderBy(leader => Mathf.Max(0, leader.unlockRuns - roster.expeditions))
            .ThenBy(leader => Mathf.Max(0, leader.unlockCount - roster.Count(leader.UnlockMilestone)) +
                Mathf.Max(0, leader.unlockWithCount - roster.Count(leader.UnlockCompanion)))
            .FirstOrDefault();

        private void DrawRosterResults(float y)
        {
            var earned = catalog.Leaders.Where(leader => run.EarnedLeaders.Contains(leader.id)).ToArray();
            ui.Frame(263, y, 754, 82, earned.Length > 0 ? Gold : Rule, Panel);
            if (earned.Length > 0)
            {
                ui.Label("NEW CHARACTERS", 277, y + 6, 188, 21, 15, Gold, bold: true);
                ui.Label("Available next expedition", 277, y + 30, 183, 40, 15, Cream);
                float slotWidth = Mathf.Min(76, 536f / earned.Length);
                for (int i = 0; i < earned.Length; i++)
                {
                    var leader = earned[i];
                    float x = 465 + i * slotWidth;
                    ui.Picture(leader.art, x + (slotWidth - 45) * .5f, y + 4, 45, 47);
                    ui.Label(leader.name.Split(',')[0], x, y + 50, slotWidth, 25, 14, Cream, TextAnchor.MiddleCenter);
                }
            }
            else if (NextLeader() is { } next)
            {
                ui.Label("ROSTER PROGRESS", 277, y + 6, 193, 23, 15, Gold, bold: true);
                ui.Label(next.name.Split(',')[0] + "  /  " + ExpeditionsLabel(next), 277, y + 31, 718, 20, 17, Cream);
                ui.Label(Objective(next.UnlockMilestone, next.unlockCount) + "      " + Objective(next.UnlockCompanion, next.unlockWithCount),
                    277, y + 54, 718, 20, 15, Muted);
            }
            else ui.Label("All expedition leaders unlocked", 277, y + 20, 718, 40, 20, Mint);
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
            var selected = selectedLeader;
            bool available = LeaderUnlocked(selected);
            Header("NEW EXPEDITION", "Choose your lead", $"{leaders.Count(LeaderUnlocked)} / {leaders.Length} unlocked");
            ui.Frame(32, 111, 474, 512, Gold, Panel);
            ui.Box(56, 132, 426, 268, Ink);
            ui.Picture(selected.art, 137, 140, 267, 250);
            ui.Label(selected.name, 56, 407, 430, 44, 30, Cream, bold: true);
            var preview = new PartyMember(selected, 1);
            string role = preview.MaxFocus == 0 ? "Mana caster" : preview.MaxMana == 0 ? "Focus fighter" : "Focus and Mana";
            ui.Label(role + "  /  " + preview.BaseSkill.name, 58, 458, 423, 30, 18, Mint);
            ui.Label($"{preview.MaxHealth(1)} HP    {preview.MaxMana} Mana    {preview.MaxFocus} Focus", 58, 490, 423, 30, 17, Cream);
            ui.Label(selected.detail, 58, 523, 423, 42, 16, Muted, TextAnchor.UpperLeft);
            if (available)
                ui.Label(preview.BaseSkill.ScalingText, 58, 573, 423, 32, 16, Mint, bold: true);
            else
            {
                ui.Label(ExpeditionsLabel(selected), 58, 570, 423, 19, 16, Gold, bold: true);
                ui.Label(Objective(selected.UnlockMilestone, selected.unlockCount), 58, 588, 423, 17, 15, Cream);
                ui.Label(Objective(selected.UnlockCompanion, selected.unlockWithCount), 58, 604, 423, 17, 15, Cream);
            }
            for (int i = 0; i < leaders.Length; i++)
            {
                var leader = leaders[i];
                bool open = LeaderUnlocked(leader);
                float x = 529 + i % 4 * 180;
                float y = 111 + i / 4 * 173;
                var card = ui.Action("", x, y, 167, 157, () => { selectedLeader = leader; Open(Phase.Roster); });
                card.name = "Preview " + leader.name.Split(',')[0];
                if (selected == leader) ui.Frame(0, 0, 167, 157, Gold, Panel, card.transform);
                var portrait = ui.Picture(leader.art, 27, 7, 113, 101, card.transform);
                if (!open && selected != leader) portrait.color = new Color(.90f, .92f, .97f, .88f);
                ui.Label(leader.name.Split(',')[0], 8, 106, 151, 24, 19, Cream, TextAnchor.MiddleCenter, true, card.transform);
                ui.Label(open ? "Unlocked" : "Locked", 8, 130, 151, 20, 14, open ? Mint : Gold, TextAnchor.MiddleCenter, parent: card.transform);
            }
            ui.Action("Back", 33, 646, 154, 49, () => Open(rosterReturn));
            var next = NextLeader();
            if (next != null)
                ui.Label("Closest unlock   /   " + next.name.Split(',')[0] + "   ·   " + ExpeditionsLabel(next),
                    203, 644, 695, 25, 16, Gold, TextAnchor.MiddleLeft);
            ui.Label("Roster progress is applied when an expedition ends.",
                203, next == null ? 646 : 671, 695, 25, 16, Muted, TextAnchor.MiddleLeft);
            var enter = ui.Action(available ? "Cross the threshold" : "Character locked", 925, 646, 322, 49, null, available);
            enter.interactable = available;
            enter.onClick.AddListener(() =>
            {
                if (LeaderUnlocked(selectedLeader)) StartCoroutine(EnterCastleGreen(enter));
            });
        }

        private string ExpeditionsLabel(RewardDefinition leader) =>
            $"Finish expeditions   {Mathf.Min(roster.expeditions, leader.unlockRuns)} / {leader.unlockRuns}";

        private string Objective(RosterMilestone milestone, int target)
        {
            string objective = milestone switch
            {
                RosterMilestone.Battle => "Win battles",
                RosterMilestone.Gate => "Defeat gate bosses",
                RosterMilestone.Treasure => "Open cottage chests",
                RosterMilestone.Rest => "Rest at cottages",
                RosterMilestone.HealthSupplies => "Collect HP bottles",
                RosterMilestone.ManaSupplies => "Collect Mana bottles",
                RosterMilestone.Elite => "Defeat optional monsters",
                _ => "Win expeditions"
            };
            return $"{objective}   {Mathf.Min(roster.Count(milestone), target)} / {target}";
        }
    }
}
