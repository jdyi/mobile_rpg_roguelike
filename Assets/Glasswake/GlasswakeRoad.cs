using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private readonly List<(Vector2 Point, RectTransform Marker)> eventMarkers = new();
        private int ignoredStop = -1;
        private static readonly (string Name, string Icon, string Offer)[] Stops =
        {
            ("Ash shrine", "item_wild_crown", "Give up 8 Max HP to claim Wildfire Crown."),
            ("Road forge", "item_ash_sword", "Temper your leader's weapon for 35 gold. Gain 5 power in its damage type."),
            ("Hungry chest", "item_receipt", "Defeat a mimic pack for 80 gold and a skill refund relic."),
            ("Night market", "item_broken_clock", "Buy Broken Clock for 60 gold. Every third stolen turn grants a party volley."),
            ("Lost library", "item_lesson_stone", "Give up 10 seconds to rank up your leader's signature skill."),
            ("Stranded scout", "item_heart_seed", "Spend 15 seconds on a rescue. Gain 12 Max HP and 2 regeneration."),
            ("Black fountain", "item_devil", "Restore the party and accept a curse. Your leader loses 3 Armor for this run."),
            ("Sunken vault", "item_star_form", "Win three fights without resting for 80 gold and an Astral Lens."),
            ("Monster nest", "item_pyre", "Fight eight monsters for 80 gold and Funeral Pyre."),
            ("Prism egg", "rainbow_slime", "Carry the egg for three victories. It hatches into a permanent +8 Magic this run.")
        };

        private RectTransform Modal(string title)
        {
            CloseBattleHelp();
            var shade = ui.Box(0, 0, 1280, 720, new Color(.04f, .03f, .09f, .92f));
            shade.raycastTarget = true;
            rulesOverlay = shade.gameObject;
            var panel = InsetPanel(150, 66, 980, 588, shade.transform, Gold);
            ui.Label(title, 34, 22, 906, 48, 31, Cream, bold: true, parent: panel);
            return panel;
        }

        private Vector2 StopPoint(int index)
        {
            var cell = Layout.Stops[index];
            return RegionMap.CellCenter(cell.x, cell.y);
        }

        private bool Visited(int index) => (run.journey.visited & (1 << index)) != 0;

        private void DrawRoadEvents(Transform viewport)
        {
            eventMarkers.Clear();
            for (int i = 0; i < Layout.Stops.Length; i++)
            {
                if (Visited(i)) continue;
                var stop = Stops[Layout.Events[i]];
                var marker = ui.RectAt(stop.Name, 0, 0, 64, 64, viewport);
                ui.Glow(-14, -8, 92, 80, new Color(1, .76f, .19f, .7f), marker);
                ui.Picture(stop.Icon, 6, 5, 52, 52, marker);
                ui.Label((i + 1).ToString(), 45, 0, 20, 20, 17, Cream, bold: true, parent: marker);
                eventMarkers.Add((StopPoint(i), marker));
            }
        }

        private void DrawRoadMap(Transform parent, float x, float y, float width, float height)
        {
            for (int i = 0; i < Layout.Stops.Length; i++)
            {
                var stop = Stops[Layout.Events[i]];
                var point = StopPoint(i);
                float left = x + width * point.x / region.Width, top = y + height * point.y / region.Height;
                if (!Visited(i))
                {
                    ui.Box(left - 12, top - 12, 24, 24, Ink, parent);
                    ui.Label((i + 1).ToString(), left - 12, top - 12, 24, 24, 17, Gold, TextAnchor.MiddleCenter, true, parent);
                }
                ui.Picture(stop.Icon, 24, 145 + i * 104, 42, 42, parent);
                ui.Label($"{i + 1}  {stop.Name}", 24, 190 + i * 104, 222, 32, 18, Visited(i) ? Muted : Gold, bold: true, parent: parent);
            }
        }

        private bool CheckRoadEvent()
        {
            if (ignoredStop >= Layout.Stops.Length || ignoredStop >= 0 && Vector2.Distance(position, StopPoint(ignoredStop)) > 15)
                ignoredStop = -1;
            for (int i = 0; i < Layout.Stops.Length; i++)
            {
                if (Visited(i) || i == ignoredStop || Vector2.Distance(position, StopPoint(i)) > 11) continue;
                ignoredStop = i;
                ShowStop(i);
                return true;
            }
            return false;
        }

        private void ShowStop(int index)
        {
            int kind = Layout.Events[index];
            var stop = Stops[kind];
            var panel = Modal(stop.Name);
            ui.Picture(stop.Icon, 383, 85, 214, 183, panel);
            ui.Label(stop.Offer, 88, 279, 804, 98, 24, Cream, TextAnchor.MiddleCenter, parent: panel);
            var hero = run.Leader;
            bool eligible = kind switch
            {
                0 => hero.MaxHealth() > 8 && !run.OwnedEquipment.Contains(run.Entry("wild_crown")),
                1 => run.Gold >= 35 && hero.Weapons.Any(),
                3 => run.Gold >= 60 && !run.OwnedEquipment.Contains(run.Entry("broken_clock")),
                4 => remaining > 10,
                5 => remaining > 15,
                9 => run.journey.eggHatch == 0,
                _ => true
            };
            ui.Label($"{run.Gold} gold   /   {hero.MaxHealth()} Max HP   /   {Mathf.CeilToInt(remaining)} seconds left",
                65, 381, 850, 39, 19, Mint, TextAnchor.MiddleCenter, parent: panel);
            ui.Action("Leave", 70, 470, 380, 64, CloseBattleHelp, parent: panel);
            ui.Action(eligible ? "Accept" : "Unavailable", 530, 470, 380, 64, () =>
            {
                if (Visited(index) || phase != Phase.Field || !eligible) return;
                run.journey.visited |= 1 << index;
                CloseBattleHelp();
                switch (kind)
                {
                    case 0:
                        hero.inherited.health -= 8;
                        hero.Health = Math.Min(hero.Health, hero.MaxHealth());
                        Grant("wild_crown", hero);
                        break;
                    case 1: run.Gold -= 35; Temper(hero); break;
                    case 2: case 7: case 8:
                        run.journey.challenge = stop.Name;
                        run.journey.dungeon = kind == 7 ? 3 : 1;
                        StartChallengeFight();
                        return;
                    case 3: run.Gold -= 60; Grant("broken_clock", hero); break;
                    case 4: AdvanceFieldClock(10); hero.Upgrade(hero.BaseSkill); break;
                    case 5: AdvanceFieldClock(15); hero.inherited.health += 12; hero.inherited.regen += 2; break;
                    case 6: run.Rest(); hero.inherited.armor -= 3; break;
                    case 9: run.journey.eggHatch = run.BattlesWon + 3; break;
                }
                fieldNotice = stop.Name + " completed";
                Open(Phase.Field);
            }, true, panel).interactable = eligible;
        }

        private void StartChallengeFight()
        {
            int count = run.journey.challenge == "Monster nest" ? 8 : 3;
            var pool = run.CurrentWave.encounters;
            var pack = Enumerable.Range(0, count).Select(_ => pool[random.Next(pool.Length)]).ToArray();
            if (run.journey.challenge == "Hungry chest") pack[0] = pack[0].AsMimic();
            StartBattle(pack, false);
        }

        private void Temper(PartyMember member) => run.journey.tempered.Add(member.Weapons.First().id);

        private void Workshop(PartyMember member)
        {
            var panel = Modal("Waystone workshop");
            int price = 35 + 20 * run.journey.services;
            ui.Label($"{run.Gold} gold    /    Next service {price} gold", 40, 75, 885, 40, 21, Gold, parent: panel);
            for (int i = 0; i < run.Active.Count; i++)
            {
                var ally = run.Active[i];
                ui.Action(ally.Name, 40 + 227 * i, 127, 218, 49, () => Workshop(ally), member == ally, panel);
            }
            void Service(int n, string label, Action apply, bool enabled = true)
            {
                ui.Action(label, 40 + n % 2 * 455, 212 + n / 2 * 83, 440, 64, () =>
                {
                    if (run.Gold < price || panel == null || !panel.gameObject.activeInHierarchy) return;
                    run.Gold -= price;
                    run.journey.services++;
                    apply();
                    Open(phase);
                    Workshop(member);
                }, parent: panel).interactable = enabled && run.Gold >= price;
            }
            Service(0, "Max HP +15", () => { member.inherited.health += 15; member.Health += member.Health > 0 ? 15 : 0; });
            Service(1, "Magic +4", () => member.inherited.magic += 4);
            Service(2, "Melee +4", () => member.inherited.melee += 4);
            Service(3, member.Weapons.Any() ? member.Weapons.First().name + "  /  +5 " + member.AttackType : "Equip a weapon to temper", () => Temper(member), member.Weapons.Any());
            var skills = member.Skills.ToArray();
            int selected = 0;
            var next = ui.Action("Select skill", 40, 378, 440, 64, () => {}, parent: panel);
            var upgrade = ui.Action("Rank up " + skills[0].name, 495, 378, 440, 64, () =>
            {
                if (run.Gold < price || panel == null || !panel.gameObject.activeInHierarchy) return;
                run.Gold -= price;
                run.journey.services++;
                member.Upgrade(skills[selected]);
                Open(phase);
                Workshop(member);
            }, parent: panel);
            upgrade.interactable = run.Gold >= price;
            next.onClick.AddListener(() =>
            {
                selected = (selected + 1) % skills.Length;
                upgrade.GetComponentInChildren<UnityEngine.UI.Text>().text = "Rank up " + skills[selected].name;
            });
            ui.Action(phase == Phase.Camp ? "Back to camp" : "Back to menu", 300, 490, 380, 55, CloseBattleHelp, true, panel);
        }
    }
}
