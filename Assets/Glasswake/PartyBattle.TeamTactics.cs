using System;
using System.Collections.Generic;
using System.Linq;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private readonly Dictionary<EnemySlot, PartyMember> secondaryHits = new();
        private readonly Dictionary<EnemySlot, (PartyMember Member, int Through)> pairMarks = new();

        private void PrepareTeamStrike(PartyMember member, SkillDefinition skill, EnemySlot enemy, GearResolution gear)
        {
            if (skill?.Team == TeamTactic.FollowSecondary &&
                secondaryHits.TryGetValue(enemy, out var previous) && previous != member)
            {
                gear.Power += 7 + gear.FollowPower;
                gear.Notes.Add(member.Name + " follows " + previous.Name + "'s hit.");
            }
            if (skill?.Team == TeamTactic.FinishPair &&
                pairMarks.TryGetValue(enemy, out var mark) && mark.Member != member)
            {
                pairMarks.Remove(enemy);
                gear.Power += 12;
                gear.Pressure += 3;
                gear.Notes.Add(member.Name + " completes Crosscut with " + mark.Member.Name + ".");
                GrantWard(member, gear.PairWard, gear);
            }
        }

        private void ResolveTeamStrike(PartyMember member, SkillDefinition skill, EnemySlot enemy, GearResolution gear)
        {
            if (run.IsSecondary(member)) secondaryHits[enemy] = member;
            switch (skill?.Team)
            {
                case TeamTactic.SetPair when enemy.Health > 0:
                    pairMarks[enemy] = (member, Round + 1);
                    gear.Notes.Add(member.Name + " primes Crosscut for a teammate.");
                    break;
                case TeamTactic.RelayFocus:
                    var recipients = run.Active.Where(ally => ally != member && run.IsSecondary(ally) &&
                        ally.Health > 0 && Focus(ally) < ally.MaxFocus).ToArray();
                    var recipient = pending.FirstOrDefault(turn => !turn.StatusTick && recipients.Contains(turn.Member))?.Member ??
                        recipients.OrderBy(ally => focus[ally]).FirstOrDefault();
                    if (recipient == null) break;
                    int gained = Math.Min(recipient.MaxFocus - Focus(recipient), 1 + gear.RelayExtra);
                    RestoreFocus(recipient, gained);
                    gear.Notes.Add(recipient.Name + " gains " + gained + " Focus from the relay.");
                    break;
                case TeamTactic.RedirectSpecial when enemy.Health > 0 && !Broken(enemy):
                    var marked = OriginalSpecialTarget(enemy);
                    if (marked == null || marked == member || !pending.Any(turn => !turn.StatusTick && turn.Enemy == enemy)) break;
                    markedTargets[enemy] = member;
                    gear.Notes.Add(member.Name + " redirects " + enemy.Definition.special + " away from " + marked.Name + ".");
                    GrantWard(member, gear.RedirectWard, gear);
                    break;
            }
        }
    }
}
