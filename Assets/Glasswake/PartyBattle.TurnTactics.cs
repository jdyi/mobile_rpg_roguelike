using System;
using System.Collections.Generic;
using System.Linq;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private readonly HashSet<EnemySlot> interruptedSpecials = new();

        private readonly Dictionary<EnemySlot, int> lastTheft = new();

        private bool FoesHaveActed => !pending.Any(turn => !turn.StatusTick && turn.Enemy?.Health > 0);

        private void ResolveTurnTactic(PartyMember member, SkillDefinition skill, EnemySlot enemy, GearResolution gear)
        {
            if (enemy.Health > 0 && (skill?.Tactic == TurnTactic.Delay ||
                gear.DelayBurning && enemy.State.Strength(CombatStatus.Burn) > 0))
            {
                var slot = pending.FirstOrDefault(turn => !turn.StatusTick && turn.Enemy == enemy);
                if (slot != null && gear.CanSteal && !Broken(enemy) &&
                    (!boss || !lastTheft.TryGetValue(enemy, out int last) || Round - last > 1))
                {
                    // Replace the queued action itself. Round ticks and the user's skill cost are independent.
                    slot.Enemy = null;
                    slot.Member = member;
                    slot.Order = Order.Attack;
                    slot.Target = enemy;
                    enemyActionsSpent.Add(enemy);
                    lastTheft[enemy] = Round;
                    gear.StoleTurn = true;
                    gear.Notes.Add(member.Name + " steals " + enemy.Definition.name + "'s turn for a weapon attack.");
                }
                else if (MovePendingTurn(turn => turn.Enemy == enemy, toFront: false))
                    gear.Notes.Add(enemy.Definition.name + " will act last this round.");
            }

            if (skill?.Tactic == TurnTactic.AdvanceSecondary)
                AdvanceSecondary(member, gear);

            if (skill?.Tactic != TurnTactic.InterruptSpecial || enemy.Health <= 0 || enemy.State.Broken ||
                !SpecialThisRound(enemy) || !pending.Any(turn => !turn.StatusTick && turn.Enemy == enemy)) return;

            interruptedSpecials.Add(enemy);
            gear.Notes.Add(enemy.Definition.special + " interrupted. " + enemy.Definition.name + " will use a normal attack.");
            if (gear.CancelWard > 0)
            {
                states[member].Barrier = Math.Min(24, states[member].Barrier + gear.CancelWard);
                gear.Notes.Add(member.Name + " gains " + gear.CancelWard + " Ward.");
            }
        }

        private void AdvanceSecondary(PartyMember member, GearResolution gear)
        {
            if (MovePendingTurn(turn => turn.Member != null && turn.Member != member && run.IsSecondary(turn.Member), toFront: true))
                gear.Notes.Add(pending.Peek().Member.Name + " moves to the front of the queue.");
        }

        private bool MovePendingTurn(Predicate<Turn> matches, bool toFront)
        {
            var turns = pending.ToList();
            int index = turns.FindIndex(turn => !turn.StatusTick && !turn.ChargeRelease &&
                (turn.Member?.Health ?? turn.Enemy.Health) > 0 && matches(turn));
            int destination = toFront ? 0 : turns.Count - 1;
            if (index < 0 || index == destination) return false;
            var moved = turns[index];
            turns.RemoveAt(index);
            turns.Insert(destination, moved);
            pending.Clear();
            foreach (var turn in turns) pending.Enqueue(turn);
            return true;
        }
    }
}
