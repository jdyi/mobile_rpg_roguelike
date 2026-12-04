using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public enum RosterMilestone { Battle, Gate, Treasure, Rest, Supplies, Elite, Victory }

    [Serializable]
    internal sealed class RosterProgress
    {
        public int[] counts = new int[Enum.GetValues(typeof(RosterMilestone)).Length];
        public string[] characters = Array.Empty<string>();
    }

    public sealed partial class GlasswakeGame
    {
        private const string RosterKey = "Glasswake.Roster";
        private readonly HashSet<string> unlocked = new();
        private RosterProgress roster;
        private RewardDefinition selectedLeader;
        private Phase rosterReturn;
        private RewardDefinition[] recentlyUnlocked = Array.Empty<RewardDefinition>();
        private GameObject rosterUnlockView;
        private float rosterUnlockUntil;

        private void LoadRoster()
        {
            if (saveExpedition && PlayerPrefs.HasKey(RosterKey))
            {
                try { roster = JsonUtility.FromJson<RosterProgress>(PlayerPrefs.GetString(RosterKey)); }
                catch (ArgumentException) { roster = null; }
            }
            roster ??= new RosterProgress();
            Array.Resize(ref roster.counts, Enum.GetValues(typeof(RosterMilestone)).Length);
            unlocked.UnionWith(roster.characters ?? Array.Empty<string>());
        }

        private bool LeaderUnlocked(RewardDefinition leader) => leader == catalog.starter || unlocked.Contains(leader.id);

        private bool RosterUnlockVisible => recentlyUnlocked.Length > 0 && Time.unscaledTime < rosterUnlockUntil;

        private bool RecordRosterMilestone(RosterMilestone milestone)
        {
            int count = ++roster.counts[(int)milestone];
            var earned = catalog.Leaders.Where(leader => leader.unlock == milestone.ToString() &&
                count >= leader.unlockCount && unlocked.Add(leader.id)).ToArray();
            if (saveExpedition)
            {
                try
                {
                    roster.characters = unlocked.ToArray();
                    PlayerPrefs.SetString(RosterKey, JsonUtility.ToJson(roster));
                    PlayerPrefs.Save();
                }
                catch (PlayerPrefsException exception)
                {
                    Debug.LogWarning("Character progress could not be saved. " + exception.Message);
                }
            }
            if (earned.Length == 0) return false;
            if (!RosterUnlockVisible) recentlyUnlocked = Array.Empty<RewardDefinition>();
            if (recentlyUnlocked.Length == 0) sounds.Unlock();
            recentlyUnlocked = recentlyUnlocked.Concat(earned).ToArray();
            rosterUnlockUntil = Time.unscaledTime + 7f;
            return true;
        }

        private void DrawRosterUnlock()
        {
            if (rosterUnlockView != null) Destroy(rosterUnlockView);
            if (!RosterUnlockVisible) return;
            var (x, y, width) = phase switch
            {
                Phase.Draft => (535, 96, 472),
                Phase.Field => (371, 599, 538),
                Phase.House => (371, 538, 538),
                Phase.Victory => (371, 552, 538),
                _ => (0, 0, 0)
            };
            if (width == 0) return;
            var frame = ui.Box(x, y, width, 47, Ink);
            rosterUnlockView = frame.gameObject;
            frame.name = "Character unlocked";
            ui.Box(0, 0, width, 2, Gold, frame.transform);
            var portraits = recentlyUnlocked.TakeLast(4).ToArray();
            for (int i = 0; i < portraits.Length; i++)
                ui.Picture(portraits[i].art, 7 + 35 * i, 3, 35, 42, frame.transform);
            float labelX = 12 + 35 * portraits.Length;
            var names = string.Join(", ", portraits.Select(leader => leader.name.Split(',')[0]));
            ui.Label("Character unlocked   /   " + names, labelX, 4, width - labelX - 5, 21, 17, Gold, bold: true, parent: frame.transform);
            ui.Label("Available as a secondary now or as a lead next expedition", labelX, 23, width - labelX - 5, 19, 13, Cream, parent: frame.transform);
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
            ui.Label(selected.detail, 58, 526, 423, 52, 17, Muted, TextAnchor.UpperLeft);
            ui.Label(available ? preview.BaseSkill.ScalingText : UnlockDescription(selected),
                58, 576, 423, 30, 16, available ? Mint : Gold, TextAnchor.MiddleLeft, true);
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
            var next = leaders.Where(leader => !LeaderUnlocked(leader))
                .OrderBy(leader => leader.unlockCount - roster.counts[(int)Enum.Parse<RosterMilestone>(leader.unlock)])
                .FirstOrDefault();
            if (next != null)
                ui.Label("Next unlock   /   " + next.name.Split(',')[0] + "   ·   " + UnlockDescription(next),
                    203, 644, 695, 25, 16, Gold, TextAnchor.MiddleLeft);
            ui.Label("Unlocked leaders you leave behind can join as secondary characters.",
                203, next == null ? 646 : 671, 695, 25, 16, Muted, TextAnchor.MiddleLeft);
            var enter = ui.Action(available ? "Cross the threshold" : "Character locked", 925, 646, 322, 49, null, available);
            enter.interactable = available;
            enter.onClick.AddListener(() =>
            {
                if (LeaderUnlocked(selectedLeader)) StartCoroutine(EnterCastleGreen(enter));
            });
        }

        private string UnlockDescription(RewardDefinition leader)
        {
            var milestone = Enum.Parse<RosterMilestone>(leader.unlock);
            int target = leader.unlockCount;
            string objective = milestone switch
            {
                RosterMilestone.Battle => target == 1 ? "Win a battle" : $"Win {target} battles",
                RosterMilestone.Gate => target == 1 ? "Defeat a gate boss" : $"Defeat {target} gate bosses",
                RosterMilestone.Treasure => target == 1 ? "Open a cottage chest" : $"Open {target} cottage chests",
                RosterMilestone.Rest => "Rest in a cottage bed",
                RosterMilestone.Supplies => $"Collect {target} trail supplies",
                RosterMilestone.Elite => target == 1 ? "Defeat an optional monster" : $"Defeat {target} optional monsters",
                _ => "Finish an expedition"
            };
            return $"{objective} to unlock.   {roster.counts[(int)milestone]} / {target}";
        }
    }
}
