using System;
using System.Linq;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private static int PrepareElementStrike(ElementTactic element, EnemySlot enemy, GearResolution gear)
        {
            switch (element)
            {
                case ElementTactic.SpreadBurn:
                    return enemy.State.Strength(CombatStatus.Burn);
                case ElementTactic.ChainMarked:
                    return enemy.State.Strength(CombatStatus.Exposed);
                case ElementTactic.Shatter:
                    int ice = enemy.State.Consume(CombatStatus.Frozen);
                    if (ice == 0) return enemy.State.Strength(CombatStatus.Chill);
                    gear.Power += ice + 4;
                    gear.Pressure += 2;
                    gear.Notes.Add(enemy.Definition.name + "'s ice shatters.");
                    return 0;
                case ElementTactic.DetonatePoison:
                    int poison = enemy.State.Consume(CombatStatus.Poison);
                    if (poison == 0) return 0;
                    gear.Power += poison * 3;
                    gear.Notes.Add("Detonates " + poison + " Poison for " + poison * 3 + " power.");
                    return 0;
                default:
                    return 0;
            }
        }

        private int IgniteCascade(EnemySlot source, int strikePower, int burn, GearResolution gear)
        {
            int total = 0;
            int power = strikePower * 4 / 5 + burn + gear.CascadePower;
            while (true)
            {
                var next = Enemies.Where(foe => foe.Health > 0)
                    .OrderBy(foe => Math.Abs(foe.FormationIndex - source.FormationIndex)).FirstOrDefault();
                if (next == null) break;
                int damage = Math.Min(next.Health, next.State.Absorb(MitigateStrike(next, power,
                    DamageType.Magic, false, gear.ArmorPierce)));
                next.Health -= damage;
                total += damage;
                (gear.ChainTargets ??= new System.Collections.Generic.List<EnemySlot>()).Add(next);
                if (next.Health > 0) break;
                source = next;
                power += gear.CascadePower;
            }
            if (gear.ChainTargets != null) gear.Notes.Add($"Flashover hits {gear.ChainTargets.Count} more for {total}.");
            return total;
        }

        private int ResolveElementStrike(ElementTactic element, int setup, EnemySlot primary, int power, GearResolution gear)
        {
            if (setup == 0) return 0;
            if (element == ElementTactic.Shatter)
            {
                if (primary.Health > 0 && primary.State.Apply(CombatStatus.Frozen, setup + 2, 2, Round))
                {
                    primary.State.Consume(CombatStatus.Chill);
                    gear.Notes.Add(primary.Definition.name + " freezes for two rounds.");
                }
                return 0;
            }

            var neighbours = Enemies.Where(enemy => enemy != primary && enemy.Health > 0)
                .OrderBy(enemy => Math.Abs(enemy.FormationIndex - primary.FormationIndex));
            if (element == ElementTactic.SpreadBurn)
            {
                int spread = neighbours.Take(2).Count(enemy => enemy.State.Apply(CombatStatus.Burn, Math.Max(1, setup / 2), 2, Round));
                if (spread > 0) gear.Notes.Add("Burn spreads to " + spread + " nearby foes.");
                return 0;
            }

            int damage = 0, hits = 0;
            foreach (var enemy in neighbours.Where(enemy => enemy.State.Strength(CombatStatus.Exposed) > 0).Take(2))
            {
                int hit = Math.Min(enemy.Health, enemy.State.Absorb(MitigateStrike(enemy, power / 2,
                    DamageType.Magic, false, gear.ArmorPierce)));
                enemy.Health -= hit;
                damage += hit;
                hits++;
            }
            if (hits > 0) gear.Notes.Add("Lightning arcs through " + hits + " Exposed foes for " + damage + " total.");
            return damage;
        }
    }
}
