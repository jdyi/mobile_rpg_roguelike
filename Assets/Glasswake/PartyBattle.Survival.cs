using System;
using System.Collections.Generic;
using System.Linq;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private readonly HashSet<EnemySlot> enemyActionsSpent = new();
        private readonly HashSet<PartyMember> interceptors = new();
        private readonly Dictionary<PartyMember, int> guardCounters = new();

        private PartyMember OriginalSpecialTarget(EnemySlot enemy)
        {
            if (!SpecialThisRound(enemy)) return null;
            if (markedTargets.TryGetValue(enemy, out var member) && member.Health > 0) return member;
            return string.IsNullOrEmpty(enemy.Definition.specialPattern) ? null :
                run.Active.FirstOrDefault(ally => ally.Health > 0);
        }

        private PartyMember FindInterceptor(PartyMember target, HashSet<PartyMember> available) =>
            run.Active.FirstOrDefault(member => member != target && member.Health > 0 && available.Contains(member));

        private PartyMember PreviewSpecialTarget(EnemySlot enemy)
        {
            var marked = OriginalSpecialTarget(enemy);
            if (marked == null || interceptors.Count == 0) return marked;
            var available = new HashSet<PartyMember>(interceptors);
            foreach (var turn in pending)
            {
                var foe = turn.Enemy;
                if (turn.StatusTick || foe == null || foe.Health <= 0 || Broken(foe)) continue;
                var target = OriginalSpecialTarget(foe);
                if (target == null) continue;
                var protector = FindInterceptor(target, available);
                if (foe == enemy) return protector ?? marked;
                if (protector != null) available.Remove(protector);
            }
            return marked;
        }

        private void GrantWard(PartyMember member, int amount, GearResolution gear)
        {
            var state = states[member];
            int gained = Math.Min(24 - state.Barrier, amount);
            if (gained <= 0) return;
            state.Barrier += gained;
            gear.Notes.Add(member.Name + " gains " + gained + " Ward.");
        }

        private static int CounterStrike(EnemySlot enemy, int power)
        {
            if (power <= 0) return 0;
            int damage = Math.Min(enemy.Health, enemy.State.Absorb(DamageRules.Mitigate(power, enemy.Armor)));
            enemy.Health -= damage;
            return damage;
        }
    }
}
