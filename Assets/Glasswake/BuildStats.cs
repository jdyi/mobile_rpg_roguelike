using System;
using UnityEngine;

namespace Glasswake
{
    public enum DamageType { Melee, Magic }
    public enum CombatResource { Focus, Mana, HP }

    internal static class ResourceRules
    {
        public static bool IsValid(string value) => string.IsNullOrEmpty(value) || value is "Focus" or "Mana" or "HP";
        public static CombatResource Parse(string value) => value switch
        {
            "Mana" => CombatResource.Mana,
            "HP" => CombatResource.HP,
            _ => CombatResource.Focus
        };
    }
    public enum TurnTactic { None, Delay, AdvanceSecondary, ActLast, InterruptSpecial }
    public enum ElementTactic { None, SpreadBurn, Shatter, ChainMarked, DetonatePoison }
    public enum BreakTactic { None, Sweep, CashIn, PunishRecovery }
    public enum TeamTactic { None, FollowSecondary, RedirectSpecial, RelayFocus, SetPair, FinishPair }
    public enum DelayedTactic { None, Charge, SetTrap, Echo, BankPower }

    [Serializable]
    public struct BuildStats
    {
        public int health, melee, magic, damagePercent, armor, speed, accuracy, luck, crit, dodge, regen, lifeSteal;

        public static BuildStats operator +(BuildStats a, BuildStats b) => new()
        {
            health = a.health + b.health, melee = a.melee + b.melee, magic = a.magic + b.magic,
            damagePercent = a.damagePercent + b.damagePercent, armor = a.armor + b.armor, speed = a.speed + b.speed,
            accuracy = a.accuracy + b.accuracy, luck = a.luck + b.luck, crit = a.crit + b.crit,
            dodge = a.dodge + b.dodge, regen = a.regen + b.regen, lifeSteal = a.lifeSteal + b.lifeSteal
        };

        public static BuildStats operator -(BuildStats a, BuildStats b) => a + new BuildStats
        {
            health = -b.health, melee = -b.melee, magic = -b.magic, damagePercent = -b.damagePercent,
            armor = -b.armor, speed = -b.speed, accuracy = -b.accuracy, luck = -b.luck, crit = -b.crit,
            dodge = -b.dodge, regen = -b.regen, lifeSteal = -b.lifeSteal
        };

        public string Changes(string empty = "No stat change")
        {
            var text = new System.Collections.Generic.List<string>(6);
            void Append(string name, int value, bool percent = false)
            {
                if (value != 0) text.Add(value.ToString("+0;-0") + (percent ? "%" : "") + " " + name);
            }
            Append("Max HP", health); Append("Melee", melee); Append("Magic", magic); Append("Damage", damagePercent, true);
            Append("Armor", armor); Append("Speed", speed); Append("Accuracy", accuracy); Append("Luck", luck);
            Append("Crit", crit, true); Append("Dodge", dodge, true); Append("Regen", regen); Append("Leech", lifeSteal, true);
            return text.Count == 0 ? empty : string.Join("  ·  ", text);
        }
    }

    [Serializable]
    public sealed class SkillDefinition
    {
        public string name, damage, effect, status, turnTactic, elementTactic, breakTactic, teamTactic, delayedTactic, resource;
        public int cost, scaling, power, pressure, hits = 1, healing, strength, rounds, splash, extraTargets;
        public bool pierce, guard, spreadStatus;
        public DamageType Type => damage == "Magic" ? DamageType.Magic : DamageType.Melee;
        public CombatResource Resource => ResourceRules.Parse(resource);
        public string ScalingStat => Resource == CombatResource.HP ? "Max HP" : Type == DamageType.Magic ? "Magic" : "Melee";
        [NonSerialized] public TurnTactic Tactic;
        [NonSerialized] public ElementTactic Element;
        [NonSerialized] public BreakTactic Break;
        [NonSerialized] public TeamTactic Team;
        [NonSerialized] public DelayedTactic Delayed;
        public int BreakDamage => hits + 1 + pressure;
        public string ScalingText => DescribeScaling(scaling);
        public string DescribeScaling(int coefficient) => (hits > 1 ? hits + "x " : "") + coefficient + "% " + (Resource == CombatResource.HP ? "of " : "") + ScalingStat + (power == 0 ? "" : " + " + power) + "  /  " + cost + " " + Resource +
            (extraTargets > 0 ? "  /  Splash +" + extraTargets : "");

        public void Validate(string id)
        {
            if (string.IsNullOrWhiteSpace(name) || damage is not ("Melee" or "Magic") || cost < 1 ||
                !ResourceRules.IsValid(resource) || Resource == CombatResource.Focus && cost > 3 ||
                scaling <= 0 || hits <= 0 || hits > 3 || string.IsNullOrWhiteSpace(effect) ||
                extraTargets < 0 || extraTargets >= Expedition.FormationLimit || splash < 0 || splash > 100 ||
                (splash > 0) != (extraTargets > 0) || spreadStatus && (splash == 0 || string.IsNullOrEmpty(status)) ||
                (!string.IsNullOrEmpty(turnTactic) && (!Enum.TryParse(turnTactic, out Tactic) ||
                    !Enum.IsDefined(typeof(TurnTactic), Tactic) || Tactic == TurnTactic.None)) ||
                (!string.IsNullOrEmpty(elementTactic) && (!Enum.TryParse(elementTactic, out Element) ||
                    !Enum.IsDefined(typeof(ElementTactic), Element) || Element == ElementTactic.None)) ||
                (!string.IsNullOrEmpty(breakTactic) && (!Enum.TryParse(breakTactic, out Break) ||
                    !Enum.IsDefined(typeof(BreakTactic), Break) || Break == BreakTactic.None ||
                    Break == BreakTactic.Sweep && splash == 0)) ||
                (!string.IsNullOrEmpty(teamTactic) && (!Enum.TryParse(teamTactic, out Team) ||
                    !Enum.IsDefined(typeof(TeamTactic), Team) || Team == TeamTactic.None)) ||
                (!string.IsNullOrEmpty(delayedTactic) && (!Enum.TryParse(delayedTactic, out Delayed) ||
                    !Enum.IsDefined(typeof(DelayedTactic), Delayed) || Delayed == DelayedTactic.None)) ||
                (!string.IsNullOrEmpty(status) && (!Enum.TryParse(status, out CombatStatus parsed) ||
                    !Enum.IsDefined(typeof(CombatStatus), parsed) || rounds <= 0 || strength <= 0)))
                throw new InvalidOperationException("Invalid skill for " + id);
        }

        public static SkillDefinition Base(string name) => name switch
        {
            "Mend" => new() { name=name, damage="Magic", cost=1, scaling=60, healing=9, effect="heal" },
            "Bulwark" => new() { name=name, damage="Melee", cost=1, scaling=100, power=2, effect="ward", guard=true },
            "Pierce" => new() { name=name, damage="Melee", cost=1, scaling=100, power=4, pressure=1, effect="pierce", pierce=true },
            "Volley" => new() { name=name, damage="Melee", cost=1, scaling=60, hits=2, effect="volley" },
            "Sap" => new() { name=name, damage="Magic", cost=1, scaling=110, pressure=1, status="Weaken", strength=3, rounds=2, effect="omen" },
            "Spore" => new() { name=name, damage="Magic", cost=1, scaling=105, status="Poison", strength=3, rounds=2, effect="omen" },
            "Frostbite" => new() { name=name, damage="Magic", cost=1, scaling=105, pressure=1, status="Chill", strength=4, rounds=2, effect="pierce" },
            "Rally" => new() { name=name, damage="Melee", cost=1, scaling=100, power=3, status="Haste", strength=4, rounds=2, effect="ward" },
            _ => new() { name="Cleave", damage="Melee", cost=1, scaling=140, power=2, effect="cleave", splash=42, extraTargets=2 }
        };
    }

    public static class DamageRules
    {
        public static int Scale(int power, int scaling, int bonus, int damagePercent) =>
            Mathf.Max(1, Mathf.RoundToInt((power * scaling / 100f + bonus) * Mathf.Max(.15f, 1 + damagePercent / 100f)));

        public static int Mitigate(int damage, int armor) => Mathf.Max(1, Mathf.RoundToInt(damage *
            (armor >= 0 ? 15f / (15 + armor) : 1 + Mathf.Min(15, -armor) / 15f)));
    }
}
