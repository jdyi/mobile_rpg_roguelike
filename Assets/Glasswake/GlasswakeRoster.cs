using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public enum RosterMilestone { Break, Heal, Critical, Counter, FullGate, Poison, Steal, Cascade, Freeze, CursedWin }

    [Serializable]
    internal sealed class RosterProgress
    {
        public bool sunrise;
        public int peakDamage, longestChain, thefts, recordHp;
        public List<string> found = new(), history = new();
        public int expeditions;
        public string lastExpedition;
        // Keep achievement records separate from the legacy lifetime milestone totals.
        public int[] best = new int[Enum.GetValues(typeof(RosterMilestone)).Length];
        public string[] characters = Array.Empty<string>();

        public string[] Complete(RunCatalog catalog, string id, int[] scores)
        {
            if (id == lastExpedition) return Array.Empty<string>();
            lastExpedition = id;
            expeditions++;
            for (int i = 0; i < best.Length; i++) best[i] = Math.Max(best[i], scores[i]);
            var earned = catalog.Leaders.Skip(1).Where(hero => !characters.Contains(hero.id) &&
                expeditions >= hero.unlockRuns && best[(int)hero.UnlockMilestone] >= hero.unlockCount)
                .Select(hero => hero.id).ToArray();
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
            Array.Resize(ref roster.best, Enum.GetValues(typeof(RosterMilestone)).Length);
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
                var journal = run.journey;
                var scores = new int[roster.best.Length];
                scores[(int)RosterMilestone.Break] = journal.breaks;
                scores[(int)RosterMilestone.Heal] = journal.healing;
                scores[(int)RosterMilestone.Critical] = journal.criticals;
                scores[(int)RosterMilestone.Counter] = journal.counters;
                scores[(int)RosterMilestone.FullGate] = journal.fullGates;
                scores[(int)RosterMilestone.Poison] = journal.poisoned;
                scores[(int)RosterMilestone.Steal] = journal.thefts;
                scores[(int)RosterMilestone.Cascade] = journal.longestChain;
                scores[(int)RosterMilestone.Freeze] = journal.frozen;
                scores[(int)RosterMilestone.CursedWin] = victory ?
                    run.Active.Sum(member => member.Gear.Values.Count(item => item.cursed)) : 0;
                run.EarnedLeaders = roster.Complete(catalog, run.Id, scores);
                unlocked.UnionWith(run.EarnedLeaders);
                foreach (var hero in catalog.Leaders.Where(hero => run.EarnedLeaders.Contains(hero.id)))
                    if (!roster.found.Contains(hero.name)) roster.found.Add(hero.name);
                rosterDirty = true;
                if (run.EarnedLeaders.Length > 0) sounds.Unlock();
                else sounds.Result(victory);
            }
            Open(victory ? Phase.Victory : Phase.Defeat);
        }

        private void DrawRosterResults(float y)
        {
            var earned = catalog.Leaders.Where(leader => run.EarnedLeaders.Contains(leader.id)).ToArray();
            ui.Frame(263, y, 754, 82, earned.Length > 0 ? Gold : Rule, Panel);
            if (earned.Length == 0)
            {
                ui.Label($"Expeditions finished   {roster.expeditions}", 277, y + 17, 420, 48, 20, Cream);
                ui.Label($"{catalog.Leaders.Count(LeaderUnlocked)} of {catalog.Leaders.Count()} unlocked",
                    710, y + 17, 282, 48, 19, Mint, TextAnchor.MiddleRight);
                return;
            }
            ui.Label("UNLOCKED", 277, y + 17, 124, 48, 17, Gold, bold: true);
            float width = Mathf.Min(108, 590f / earned.Length);
            for (int i = 0; i < earned.Length; i++)
            {
                float x = 410 + i * width;
                ui.Picture(earned[i].art, x + (width - 44) / 2, y + 3, 44, 45);
                ui.Label(earned[i].name.Split(',')[0], x, y + 49, width, 25, 14, Cream, TextAnchor.MiddleCenter);
            }
        }

        private void ShowTrial(RewardDefinition hero)
        {
            var panel = Modal("Unlock requirements");
            int score = Math.Min(roster.best[(int)hero.UnlockMilestone], hero.unlockCount);
            ui.Picture("lock_roster", 440, 100, 100, 106, panel);
            ui.Label(hero.requirement + " in one expedition", 30, 224, 920, 58, 27, Cream, TextAnchor.MiddleCenter, true, panel);
            ui.Label($"Best    {score} of {hero.unlockCount}", 30, 290, 920, 46, 22, Mint, TextAnchor.MiddleCenter, parent: panel);
            ui.Label($"Expeditions finished    {Math.Min(roster.expeditions, hero.unlockRuns)} of {hero.unlockRuns}",
                30, 358, 920, 48, 21, Cream, TextAnchor.MiddleCenter, parent: panel);
            ui.Action("Back", 340, 476, 300, 58, CloseBattleHelp, true, panel);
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
            Header("NEW EXPEDITION", "Choose your lead", $"{leaders.Count(LeaderUnlocked)} of {leaders.Length} unlocked");
            ui.Frame(32, 111, 474, 512, Gold, Panel);
            ui.Box(48, 126, 442, 135, Ink);
            ui.Picture(selected.art, 55, 128, 126, 130);
            var preview = new PartyMember(selected, 1);
            var stats = preview.Stats();
            ui.Label(preview.Name, 191, 137, 296, 40, 30, Cream, bold: true);
            ui.Label(preview.BaseSkill.name, 193, 182, 290, 28, 20, Gold);
            ui.Label(preview.SkillPreview(preview.BaseSkill), 193, 212, 290, 40, 16, Mint);
            string[] names = { "Max HP", "Mana", "Focus", "Melee", "Magic", "Armor", "Speed", "Accuracy",
                "Crit", "Dodge", "Damage", "Life steal", "Regen", "Luck" };
            int[] values = { preview.MaxHealth(), preview.MaxMana, preview.MaxFocus, stats.melee, stats.magic,
                stats.armor, stats.speed, stats.accuracy, stats.crit, stats.dodge, stats.damagePercent, stats.lifeSteal, stats.regen, stats.luck };
            for (int n = 0; n < names.Length; n++)
            {
                float left = 50 + n / 7 * 226, top = 275 + n % 7 * 32;
                ui.Box(left, top, 212, 30, n % 2 == 0 ? Ink : Panel);
                ui.Label(names[n], left + 9, top, 125, 30, 18, Muted);
                ui.Label(values[n].ToString() + (n >= 8 && n <= 11 ? "%" : ""), left + 130, top, 72, 30, 18, Cream, TextAnchor.MiddleRight, true);
            }
            ui.Label(preview.SkillEffect(preview.BaseSkill, selected.detail), 54, 502, 433, 42, 17, Cream);
            string trait = selected == catalog.starter ? selected.OpeningLesson.name + "   " + preview.SkillPreview(selected.OpeningLesson.teaches) :
                catalog.FindBuild(selected.affinity).name + "  ·  " + selected.bond.Changes() + "\n" + selected.BondEffect;
            ui.Label(trait ?? "", 54, 547, 433, 64, 16, Mint, bold: true);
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
                    ui.Frame(0, 0, 167, 157, Rule, Hex("202436"), trial.transform);
                    ui.Picture("lock_roster", 65, 15, 37, 39, trial.transform).name = "Locked roster slot";
                    ui.Label(leader.requirement, 7, 61, 153, 78, 17, Cream, TextAnchor.MiddleCenter, true, trial.transform);
                    continue;
                }
                var card = ui.Action("", x, y, 167, 157, () => { selectedLeader = leader; Open(Phase.Roster); });
                card.name = "Preview " + leader.name.Split(',')[0];
                if (selected == leader) ui.Frame(0, 0, 167, 157, Gold, Panel, card.transform);
                ui.Picture(leader.art, 27, 12, 113, 101, card.transform);
                ui.Label(leader.name.Split(',')[0], 8, 116, 151, 24, 19, Cream, TextAnchor.MiddleCenter, true, card.transform);
            }
            if (leaders.Any(leader => !LeaderUnlocked(leader)))
                ui.Label(roster.expeditions < 2 ? "One run per goal. Finish 2 runs to unlock heroes." : "Meet each goal in a single run.", 209, 643, 696, 54, 17, Muted, TextAnchor.MiddleCenter);
            ui.Action("Back", 33, 646, 154, 49, () => Open(rosterReturn));
            var enter = ui.Action("Cross the threshold", 925, 646, 322, 49, null, true);
            enter.onClick.AddListener(() =>
            {
                if (LeaderUnlocked(selectedLeader)) StartCoroutine(EnterCastleGreen(enter));
            });
        }

    }
}
