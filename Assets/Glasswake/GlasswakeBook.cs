using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private static readonly string[] BookTabs = { "Cast", "Gear", "Bestiary", "Secrets", "Records" };
        private static readonly string[] Secrets =
        {
            "Rainbow Slime", "Phoenix Mantle", "Blood Knight Crest", "Astral Lens", "Flashover", "Turn theft"
        };
        private static readonly string[] Hints =
        {
            "Three slimes at Lv. 10+.", "Wear three fire pieces together.",
            "Wear two Blood Nail pieces and reach Blood Nail rank 3.", "Wear three wands or magic items across the party.",
            "Finish a burning target with Flashover Sigil.", "Delay a foe while Hasted with First Light Rapier."
        };

        private void Grant(string id, PartyMember member)
        {
            var item = run.Entry(id);
            if (run.OwnedEquipment.Contains(item)) return;
            run.Apply(item, member);
            run.journey.discoveries.Add(item.name);
            report += "  ·  " + item.name;
        }

        private void SettleDiscoveries(FoeDefinition[] foes)
        {
            var journal = run.journey;
            foreach (var foe in foes)
                if (!journal.discoveries.Contains(foe.name)) journal.discoveries.Add(foe.name);
            if (boss) Grant(new[] { "hart_seed", "red_key", "dawn" }[run.Wave], run.Leader);
            if (journal.dungeon == 1)
                Grant(journal.challenge switch { "Monster nest" => "pyre", "Sunken vault" => "star_form", _ => "receipt" }, run.Leader);
            if (journal.eggHatch > 0 && journal.eggHatch <= run.BattlesWon)
            {
                journal.eggHatch = 0;
                run.Leader.inherited.magic += 8;
                report += "  ·  Prism egg hatched! Magic +8";
            }
            run.CheckEvolutions(Grant);
            RememberDiscoveries();
        }

        private void RememberDiscoveries()
        {
            var journey = run.journey;
            var known = run.OwnedEquipment.Select(item => item.name)
                .Concat(run.Active.Select(member => member.Character.name)).Concat(journey.discoveries);
            foreach (var name in known)
                if (!roster.found.Contains(name)) roster.found.Add(name);
            if (journey.longestChain > 0 && !roster.found.Contains("Flashover")) roster.found.Add("Flashover");
            if (journey.thefts > 0 && !roster.found.Contains("Turn theft")) roster.found.Add("Turn theft");
            roster.peakDamage = Math.Max(roster.peakDamage, journey.peakDamage);
            roster.longestChain = Math.Max(roster.longestChain, journey.longestChain);
            roster.thefts = Math.Max(roster.thefts, journey.thefts);
            roster.recordHp = Math.Max(roster.recordHp, journey.recordHp);
            rosterDirty = true;
        }

        private void RecordJourney(bool victory)
        {
            RememberDiscoveries();
            roster.sunrise = victory;
            var builds = run.Active.SelectMany(member => member.Gear.Values).Where(item => !string.IsNullOrEmpty(item.build))
                .GroupBy(item => item.build).OrderByDescending(group => group.Count()).Take(2)
                .Select(group => catalog.FindBuild(group.Key).name);
            var path = string.Join(" + ", builds);
            if (run.Active.Any(member => member.Character.fusionOnly)) path = "Rainbow Slime  ·  " + path;
            roster.history.Insert(0, $"{(victory ? "Victory" : "Defeat")}  ·  {run.Leader.Name} Lv. {run.Leader.Level}  ·  {run.BattlesWon} wins  ·  {path}");
            if (roster.history.Count > 50) roster.history.RemoveAt(roster.history.Count - 1);
        }

        private void ChooseVow()
        {
            var panel = Modal("Gate vows");
            ui.Label("Pick one blessing for your entire party. The other is lost at this gate.",
                49, 91, 879, 68, 22, Muted, TextAnchor.MiddleCenter, parent: panel);
            void Commit(bool power)
            {
                if (phase != Phase.Camp || (run.journey.vows & (1 << run.Wave)) != 0) return;
                run.journey.vows |= 1 << run.Wave;
                foreach (var ally in run.Active)
                {
                    if (power) ally.inherited.damagePercent += 15;
                    else
                    {
                        ally.inherited.health += 12;
                        if (ally.Health > 0) ally.Health += 12;
                    }
                }
                Open(Phase.Camp);
            }
            ui.Picture("item_brightstone", 149, 170, 190, 184, panel);
            ui.Picture("item_heart_seed", 633, 170, 190, 184, panel);
            ui.Action("Fury  ·  +15% damage", 45, 365, 400, 67, () => Commit(true), true, panel);
            ui.Action("Shelter  ·  +12 Max HP", 535, 365, 400, 67, () => Commit(false), true, panel);
            ui.Action("Decide later", 348, 485, 284, 54, CloseBattleHelp, parent: panel);
        }

        private void ShowBook(int tab, int page)
        {
            var panel = Modal("Collection book");
            for (int i = 0; i < BookTabs.Length; i++)
            {
                int section = i;
                ui.Action(BookTabs[i], 32 + i * 184, 85, 178, 47, () => ShowBook(section, 0), section == tab, panel);
            }
            var rows = new List<(string Art, string Text, bool Found)>();
            if (tab < 2)
            {
                foreach (var item in catalog.AllRewards.Where(x => tab == 0 ? x.Recruit : x.Equipment).OrderBy(x => x.name))
                {
                    bool known = item == catalog.starter || roster.found.Contains(item.name) || unlocked.Contains(item.id);
                    string hint = item.Recruit ? (item.requirement ?? item.family) : item.exclusive ? "Explore gates and secrets" : catalog.FindBuild(item.build)?.name ?? item.SlotLabel;
                    rows.Add((item.art, known ? item.name + "  ·  " + (item.Equipment ? item.ItemSummary : item.detail) : "???  ·  " + hint, known));
                }
            }
            else if (tab == 2)
            {
                foreach (var wave in catalog.waves)
                foreach (var foe in wave.encounters.Concat(wave.encounters.Select(foe => foe.AsMimic())).Concat(wave.specials.Select(site => site.foe)).Append(wave.boss).Append(wave.alternate))
                {
                    bool known = roster.found.Contains(foe.name);
                    rows.Add((foe.art, wave.region + "  ·  " + (known ? foe.name + "   " + foe.special : "???"), known));
                }
            }
            else if (tab == 3)
            {
                for (int i = 0; i < Secrets.Length; i++)
                {
                    bool known = roster.found.Contains(Secrets[i]);
                    rows.Add(("house_key", (known ? Secrets[i] : "???") + "  ·  " + Hints[i], known));
                }
            }
            else
            {
                rows.Add(("house_key", $"Best hit {roster.peakDamage}  ·  Longest chain {roster.longestChain} jumps  ·  Turns stolen in one run {roster.thefts}  ·  Max HP {roster.recordHp}", true));
                rows.AddRange(roster.history.Select(line => ("item_lesson_stone", line.Replace(" / ", " · "), true)));
            }
            const int count = 6;
            int pages = Math.Max(1, (rows.Count + count - 1) / count);
            int y = 148;
            foreach (var row in rows.Skip(page * count).Take(count))
            {
                ui.Box(32, y, 915, 54, BattleRow, panel);
                ui.Picture(row.Art, 42, y + 2, 49, 49, panel).color = row.Found ? Color.white : Ink;
                ui.Label(row.Text, 108, y, 824, 54, 17, row.Found ? Cream : Muted, parent: panel);
                y += 58;
            }
            ui.Action("Previous", 32, 515, 160, 48, () => ShowBook(tab, page - 1), parent: panel).interactable = page > 0;
            ui.Label($"{page + 1} of {pages}", 196, 515, 120, 48, 18, Cream, TextAnchor.MiddleCenter, parent: panel);
            ui.Action("Next", 320, 515, 160, 48, () => ShowBook(tab, page + 1), parent: panel).interactable = page + 1 < pages;
            ui.Action("Close", 760, 515, 185, 48, CloseBattleHelp, true, panel);
        }
    }
}
