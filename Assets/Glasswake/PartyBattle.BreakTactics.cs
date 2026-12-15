using System.Collections.Generic;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private readonly HashSet<EnemySlot> recoveringFoes = new();

        private bool Recovering(EnemySlot enemy) =>
            enemy.Health > 0 && !enemy.State.Broken && recoveringFoes.Contains(enemy);

        private bool PrepareBreakStrike(BreakTactic tactic, EnemySlot enemy, GearResolution gear)
        {
            if (tactic == BreakTactic.PunishRecovery && Recovering(enemy))
            {
                gear.Power += 8;
                gear.Notes.Add("Punishes " + enemy.Definition.name + " during recovery.");
            }
            if (tactic != BreakTactic.CashIn || !enemy.State.Broken) return false;
            gear.Power += 12;
            return true;
        }

        private void ApplyPressure(PartyMember member, EnemySlot enemy, int pressure, GearResolution gear)
        {
            if (enemy.Health <= 0 || !enemy.State.Stagger(pressure)) return;
            gear.Breaks++;
            gear.Notes.Add(enemy.Definition.name + " breaks!");
            ApplyGear(member, GearTrigger.Break, gear);
            if (member.Character.id == "lancer" && member.BondActive)
            {
                foreach (var ally in run.Active)
                    if (ally.Health > 0) GrantWard(ally, 4, gear);
            }
        }

        private void SpendBreak(PartyMember member, EnemySlot enemy, GearResolution gear)
        {
            enemy.State.Stability = enemy.State.MaxStability;
            recoveringFoes.Remove(enemy);
            gear.Notes.Add("Spent " + enemy.Definition.name + "'s Break for 12 power.");
            GrantWard(member, gear.CashWard, gear);
        }
    }
}
