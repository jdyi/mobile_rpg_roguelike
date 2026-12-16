using System;
using System.Collections.Generic;
using System.Linq;

namespace Glasswake
{
    public sealed partial class PartyBattle
    {
        private readonly Dictionary<PartyMember, (EnemySlot Target, int Round, int Power)> charges = new();
        private readonly Dictionary<EnemySlot, (PartyMember Owner, int Through, int Power, int Pressure)> traps = new();
        private readonly Dictionary<PartyMember, (SkillDefinition Skill, int Round)> previousSkills = new();
        private readonly Dictionary<PartyMember, (int Round, int Power)> bankedPower = new();

        private void AdvanceTacticRound()
        {
            secondaryHits.Clear();
            foreach (var enemy in pairMarks.Keys.Where(enemy => enemy.Health <= 0 || pairMarks[enemy].Through < Round).ToArray())
                pairMarks.Remove(enemy);
            foreach (var enemy in traps.Keys.Where(enemy => enemy.Health <= 0 || traps[enemy].Through < Round).ToArray())
                traps.Remove(enemy);
            foreach (var member in charges.Keys.Where(member => member.Health <= 0 || charges[member].Round < Round).ToArray())
                charges.Remove(member);
            foreach (var member in bankedPower.Keys.Where(member => member.Health <= 0 || bankedPower[member].Round < Round).ToArray())
                bankedPower.Remove(member);
        }

        private SkillDefinition EchoProfile(PartyMember member, SkillDefinition skill) =>
            skill?.Delayed == DelayedTactic.Echo && previousSkills.TryGetValue(member, out var last) && last.Round == Round - 1
                ? last.Skill : skill;

        private void ApplyBankedPower(PartyMember member, GearResolution gear)
        {
            if (!bankedPower.TryGetValue(member, out var bank) || bank.Round != Round) return;
            bankedPower.Remove(member);
            gear.Power += bank.Power;
            gear.Notes.Add(member.Name + " spends " + bank.Power + " banked power.");
            GrantWard(member, gear.BankWard, gear);
        }

        private void ResolveDelayedStrike(PartyMember member, SkillDefinition command, SkillDefinition profile, EnemySlot enemy, GearResolution gear)
        {
            if (command == null) return;
            switch (command.Delayed)
            {
                case DelayedTactic.Charge:
                    charges[member] = (enemy, Round + 1, 8 + member.Power(DamageType.Magic) / 2 + gear.ChargePower);
                    gear.Notes.Add(member.Name + " will hit again with storm magic next round.");
                    break;
                case DelayedTactic.SetTrap when enemy.Health > 0:
                    traps[enemy] = (member, Round + 1, 7 + member.Power(DamageType.Magic) / 2, gear.TrapPressure);
                    gear.Notes.Add("A trap waits for " + enemy.Definition.name + "'s next action.");
                    break;
                case DelayedTactic.BankPower:
                    bankedPower[member] = (Round + 1, 9);
                    gear.Notes.Add(member.Name + " banks 9 power for the next round.");
                    break;
                case DelayedTactic.Echo when profile != command:
                    RestoreFocus(member, gear.EchoFocus);
                    break;
            }
            if (command.Delayed != DelayedTactic.Echo)
                previousSkills[member] = (command, Round);
        }

        private string ReleaseCharge(PartyMember member, out object target, out BattleImpact impact)
        {
            var charge = charges[member];
            charges.Remove(member);
            var enemy = charge.Target.Health > 0 ? charge.Target : Enemies.First(foe => foe.Health > 0);
            target = enemy;
            int damage = DelayedDamage(enemy, charge.Power);
            impact = new BattleImpact(MotionPose.Skill, "omen", damage, sound: "Lightning");
            return member.Name + "'s storm hits " + enemy.Definition.name + " for " + damage + ".";
        }

        private string SpringTrap(EnemySlot enemy, out int damage)
        {
            damage = 0;
            if (!traps.Remove(enemy, out var trap)) return "";
            int venom = trap.Owner.Character.id == "mira" && trap.Owner.BondActive ?
                enemy.State.Strength(CombatStatus.Poison) * 3 : 0;
            damage = DelayedDamage(enemy, trap.Power + venom);
            var gear = new GearResolution();
            if (trap.Owner.Health > 0 && trap.Pressure > 0)
                ApplyPressure(trap.Owner, enemy, trap.Pressure, gear);
            return "The trap hits " + enemy.Definition.name + " for " + damage + "." + (venom > 0 ? " Venom +" + venom + "." : "") + Notes(gear) + " ";
        }

        private static int DelayedDamage(EnemySlot enemy, int power)
        {
            int damage = Math.Min(enemy.Health, enemy.State.Absorb(MitigateStrike(enemy, power, DamageType.Magic, false, 0)));
            enemy.Health -= damage;
            return damage;
        }
    }
}
