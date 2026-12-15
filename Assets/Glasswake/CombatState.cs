using System;
using System.Collections.Generic;
using System.Linq;

namespace Glasswake
{
    public enum CombatStatus { Burn = 1, Poison, Chill, Weaken, Exposed, Regen, Haste, Resolve, Frozen }
    public enum GearTrigger { BattleStart = 1, RoundStart, Attack, Strike, Skill, Guard, Break, Damaged, Critical, Dodge }
    public enum GearEffect
    {
        Status = 1, SelfStatus, Power, Execute, Exploit, Stagger, Focus, Barrier, Heal, Leech, Cleanse, Drain,
        Mastery, ArmorPierce, FlurryPower, FlurryPressure, Riposte, SecondaryFocus, LastStand, LastWard,
        DelayBurning, AfterFoes, CancelWard, AdvanceOnBreak,
        OverflowWard, LeechWard, GuardCounter, Intercept, CashWard, RecoveryPower,
        FollowPower, RelayExtra, PairWard, RedirectWard, ChargePower, TrapPressure, EchoFocus, BankWard, BurnCascade, StealTurn, BurningSkillPower
    }

    [Serializable]
    public sealed class GearEffectDefinition
    {
        public string trigger, kind, status, resource;
        public int amount, rounds, cost;
        public CombatResource Resource => ResourceRules.Parse(resource);
        [NonSerialized] public GearTrigger Trigger;
        [NonSerialized] public GearEffect Kind;
        [NonSerialized] public CombatStatus Status;

        public void Validate(string item)
        {
            if (!Enum.TryParse(trigger, out Trigger) || !Enum.IsDefined(typeof(GearTrigger), Trigger) ||
                !Enum.TryParse(kind, out Kind) || !Enum.IsDefined(typeof(GearEffect), Kind) || amount <= 0 ||
                !ResourceRules.IsValid(resource) || cost < 0 || Resource == CombatResource.Focus && cost > 3 ||
                ((Kind is GearEffect.Status or GearEffect.SelfStatus) &&
                 (!Enum.TryParse(status, out Status) || !Enum.IsDefined(typeof(CombatStatus), Status) || rounds <= 0 ||
                    CombatState.IsHarmful(Status) != (Kind == GearEffect.Status))) ||
                ((Kind == GearEffect.Mastery || (Kind is GearEffect.Exploit or GearEffect.Stagger) && !string.IsNullOrEmpty(status)) &&
                 (!Enum.TryParse(status, out Status) || !CombatState.IsHarmful(Status))) ||
                ((Kind is GearEffect.Power or GearEffect.Execute or GearEffect.Exploit or GearEffect.Stagger or GearEffect.Status or GearEffect.Drain
                    or GearEffect.Leech or GearEffect.Mastery or GearEffect.ArmorPierce or GearEffect.FlurryPower or GearEffect.FlurryPressure or GearEffect.LastStand
                    or GearEffect.DelayBurning or GearEffect.AfterFoes or GearEffect.CancelWard) &&
                 Trigger is not (GearTrigger.Attack or GearTrigger.Strike or GearTrigger.Skill)) ||
                (Kind is GearEffect.BurnCascade or GearEffect.StealTurn or GearEffect.BurningSkillPower) && Trigger != GearTrigger.Skill ||
                Kind == GearEffect.DelayBurning && amount != 1 ||
                Kind == GearEffect.AdvanceOnBreak && (Trigger != GearTrigger.Break || amount != 1) ||
                (Kind is GearEffect.OverflowWard or GearEffect.LeechWard or GearEffect.CashWard or GearEffect.RecoveryPower
                    or GearEffect.FollowPower or GearEffect.RelayExtra or GearEffect.PairWard or GearEffect.RedirectWard
                    or GearEffect.ChargePower or GearEffect.TrapPressure or GearEffect.EchoFocus or GearEffect.BankWard) &&
                    Trigger is not (GearTrigger.Strike or GearTrigger.Skill or GearTrigger.Attack) ||
                (Kind is GearEffect.GuardCounter or GearEffect.Intercept) && Trigger != GearTrigger.Guard ||
                Kind == GearEffect.Intercept && amount != 1)
                throw new InvalidOperationException("Invalid gear effect for " + item + ": " + trigger + "/" + kind);
        }
    }

    internal sealed class CombatState
    {
        private readonly Dictionary<CombatStatus, (int Strength, int Through)> statuses = new();
        public readonly int MaxStability;
        public int Stability, Barrier;
        public bool Broken => MaxStability > 0 && Stability == 0;

        public CombatState(int stability = 0) => MaxStability = Stability = stability;

        public int Strength(CombatStatus status) => statuses.TryGetValue(status, out var effect) ? effect.Strength : 0;

        public int Consume(CombatStatus status)
        {
            int strength = Strength(status);
            statuses.Remove(status);
            return strength;
        }

        public bool Apply(CombatStatus status, int strength, int rounds, int round)
        {
            if (IsHarmful(status) && Strength(CombatStatus.Resolve) > 0)
            {
                statuses.Remove(CombatStatus.Resolve);
                return false;
            }
            statuses.TryGetValue(status, out var old);
            statuses[status] = (Math.Max(old.Strength, strength), Math.Max(old.Through, round + rounds));
            return true;
        }

        public void Expire(int round)
        {
            foreach (var status in statuses.Where(x => x.Value.Through < round).Select(x => x.Key).ToArray())
                statuses.Remove(status);
        }

        public int Cleanse(int count)
        {
            var harmful = statuses.Keys.Where(IsHarmful).Take(count).ToArray();
            foreach (var status in harmful) statuses.Remove(status);
            return harmful.Length;
        }

        public bool Stagger(int damage)
        {
            if (MaxStability == 0 || Broken) return false;
            Stability = Math.Max(0, Stability - damage);
            return Broken;
        }

        public int Absorb(int damage)
        {
            int absorbed = Math.Min(damage, Barrier);
            Barrier -= absorbed;
            return damage - absorbed;
        }

        public string Summary(bool showBreak = true)
        {
            var parts = new List<string>();
            if (showBreak && MaxStability > 0) parts.Add(Broken ? "BROKEN" : "Break " + Stability + " of " + MaxStability);
            if (Barrier > 0) parts.Add("Ward " + Barrier);
            parts.AddRange(statuses.Keys.OrderBy(x => x).Select(x => x.ToString()));
            return string.Join("  ", parts);
        }

        public static bool IsHarmful(CombatStatus status) => status is CombatStatus.Burn or CombatStatus.Poison or
            CombatStatus.Chill or CombatStatus.Weaken or CombatStatus.Exposed or CombatStatus.Frozen;
    }
}
