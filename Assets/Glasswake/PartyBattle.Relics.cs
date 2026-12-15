using System;
using System.Linq;
using System.Collections.Generic;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private int ResolveRelics(PartyMember member, EnemySlot enemy, SkillDefinition command,
            int burn, int damage, bool replaying, GearResolution gear)
        {
            int extra = 0;
            if (damage > 0 && (burn > 0 && member.Has("wild_crown") ||
                command?.status == "Burn" && member.Has("phoenix_form")))
            {
                foreach (var other in Enemies.Where(x => x != enemy && x.Health > 0))
                    other.State.Apply(CombatStatus.Burn, Math.Max(3, burn), 2, Round);
                gear.Notes.Add("Wildfire spreads.");
            }
            if (enemy.Health == 0 && burn > 0 && member.Has("pyre"))
            {
                foreach (var other in Enemies.Where(x => x.Health > 0))
                {
                    int hit = Math.Min(other.Health, other.State.Absorb(enemy.MaxHealth * 2 / 5));
                    other.Health -= hit;
                    extra += hit;
                }
                gear.Notes.Add($"Pyre blasts the formation for {extra}.");
            }
            if (enemy.Health == 0 && command != null && !replaying && member.Has("receipt"))
            {
                if (command.Resource == CombatResource.HP) member.Health = Math.Min(member.MaxHealth(), member.Health + command.cost);
                else if (command.Resource == CombatResource.Mana) member.Mana = Math.Min(member.MaxMana, member.Mana + command.cost);
                else RestoreFocus(member, command.cost);
                gear.Notes.Add("Cost refunded.");
            }
            if (!gear.StoleTurn) return extra;
            int count = thefts[member] = thefts.GetValueOrDefault(member) + 1;
            if (member.Has("borrowed"))
            {
                var ally = run.Active.Skip(1).FirstOrDefault(x => x != member && x.Health > 0);
                if (ally != null) states[ally].Apply(CombatStatus.Haste, 6, 2, Round);
            }
            // Bonus orders are attacks. Only skills can trigger another theft.
            if (count % 3 == 0 && member.Has("broken_clock"))
            {
                foreach (var ally in run.Active.Where(x => x.Health > 0))
                    pending.Enqueue(new Turn { Member = ally, Target = enemy, Order = Order.Attack });
                gear.Notes.Add("Broken Clock grants a party volley.");
            }
            return extra;
        }

        public string PhaseWarning(EnemySlot foe)
        {
            if (!Enraged(foe)) return "";
            return foe.Definition.specialPattern switch
            {
                "roots" => "Deep roots  ·  Guard against Focus drain",
                "oath" => "Mirror stance  ·  Vary your skills",
                "eclipse" => "Darkening sky  ·  Break to stop rising power",
                _ => ""
            };
        }
    }
}
