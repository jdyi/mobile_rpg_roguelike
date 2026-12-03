using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Glasswake
{
    public enum Order { Attack, Skill, Guard }
    public enum MotionPose { Down, Up, Side, Attack, Skill, Guard, Hit, Fallen, BattleIdle }

    public readonly struct BattleImpact
    {
        public readonly MotionPose Pose;
        public readonly string Effect;
        public readonly int Damage;
        public readonly PartyMember Healed;
        public readonly int Recovery;

        public BattleImpact(MotionPose pose, string effect, int damage = 0, PartyMember healed = null, int recovery = 0)
        {
            Pose = pose;
            Effect = effect;
            Damage = damage;
            Healed = healed;
            Recovery = recovery;
        }
    }

    public sealed class EnemySlot
    {
        public readonly FoeDefinition Definition;
        public int Health;
        internal readonly CombatState State;

        public EnemySlot(FoeDefinition definition, int extraHealth)
        {
            Definition = definition;
            MaxHealth = definition.health + extraHealth;
            Health = MaxHealth;
            State = new CombatState(definition.stability > 0 ? definition.stability : 5);
        }

        public int MaxHealth { get; }
    }

    public sealed class PartyBattle
    {
        private sealed class Turn
        {
            public PartyMember Member;
            public EnemySlot Enemy, Target;
            public Order Order;
            public int Initiative;
            public bool StatusTick;
        }

        private sealed class GearResolution
        {
            public int Power, Pressure, Leech, Drain, Recovery;
            public readonly List<GearEffectDefinition> Inflict = new();
            public readonly List<string> Notes = new();
        }

        private readonly List<Turn> orders = new();
        private readonly Queue<Turn> pending = new();
        private readonly Dictionary<PartyMember, int> focus = new();
        private readonly Dictionary<PartyMember, CombatState> states = new();
        private readonly Dictionary<EnemySlot, PartyMember> markedTargets = new();
        private readonly HashSet<PartyMember> guarded = new();
        private readonly Expedition run;
        private readonly System.Random random;
        private readonly bool boss;
        private int selecting;

        public readonly EnemySlot[] Enemies;
        public bool Resolving { get; private set; }
        public int Round { get; private set; }
        public bool Won => Enemies.All(x => x.Health <= 0);
        public bool Lost => run.Active.All(x => x.Health <= 0);
        public PartyMember Selecting => !Resolving && selecting < run.Active.Count ? run.Active[selecting] : null;

        public PartyBattle(Expedition run, System.Random random, FoeDefinition[] foes, bool boss)
        {
            this.run = run;
            this.random = random;
            this.boss = boss;
            Enemies = foes.Select(x => new EnemySlot(x, boss ? (run.Active.Count - 1) * (17 + 5 * run.Wave) : 0)).ToArray();
            foreach (var member in run.Active)
            {
                focus[member] = 2;
                states[member] = new CombatState(6);
                ApplyGear(member, GearTrigger.BattleStart, new GearResolution());
            }
            BeginRound();
        }

        public int Focus(PartyMember member) => focus[member];
        public Order? Planned(PartyMember member) => orders.Find(x => x.Member == member)?.Order;
        public bool SpecialThisRound(EnemySlot enemy) => enemy.Definition.specialEvery > 0 && Round % enemy.Definition.specialEvery == 0;
        public string StateText(PartyMember member) => states[member].Summary();
        public string StateText(EnemySlot enemy) => enemy.State.Summary();
        public bool Broken(EnemySlot enemy) => enemy.State.Broken;
        public float StabilityFraction(EnemySlot enemy) => enemy.State.Stability / (float)enemy.State.MaxStability;
        public PartyMember MarkedTarget(EnemySlot enemy) => markedTargets.TryGetValue(enemy, out var target) && target.Health > 0 ? target : null;

        public bool Submit(Order order, EnemySlot target)
        {
            var member = Selecting;
            if (member == null || (order == Order.Skill && focus[member] <= 0)) return false;
            if (order != Order.Guard && (target == null || target.Health <= 0)) return false;
            orders.Add(new Turn { Member = member, Order = order, Target = target });
            selecting++;
            SkipFallen();
            if (selecting == run.Active.Count)
                StartResolution();
            return true;
        }

        public bool Undo()
        {
            if (Resolving || orders.Count == 0) return false;
            var previous = orders[^1];
            selecting = run.Active.IndexOf(previous.Member);
            orders.RemoveAt(orders.Count - 1);
            return true;
        }

        public void BeginRound()
        {
            Round++;
            guarded.Clear();
            orders.Clear();
            foreach (var member in run.Active.Where(x => x.Health > 0))
            {
                states[member].Expire(Round);
                ApplyGear(member, GearTrigger.RoundStart, new GearResolution());
            }
            foreach (var enemy in Enemies) enemy.State.Expire(Round);
            markedTargets.Clear();
            if (boss)
            {
                var living = run.Active.Where(member => member.Health > 0).ToArray();
                if (living.Length > 0)
                    foreach (var enemy in Enemies.Where(enemy => enemy.Health > 0 && SpecialThisRound(enemy)))
                        markedTargets.Add(enemy, living[random.Next(living.Length)]);
            }
            selecting = 0;
            Resolving = false;
            SkipFallen();
        }

        private void SkipFallen()
        {
            while (selecting < run.Active.Count && run.Active[selecting].Health <= 0)
                selecting++;
        }

        private void StartResolution()
        {
            Resolving = true;
            foreach (var member in run.Active.Where(x => x.Health > 0 && HasRoundTick(states[x], x.Health < x.MaxHealth(run.Level))))
                pending.Enqueue(new Turn { Member = member, StatusTick = true });
            foreach (var enemy in Enemies.Where(x => x.Health > 0 && HasRoundTick(x.State, x.Health < x.MaxHealth)))
                pending.Enqueue(new Turn { Enemy = enemy, StatusTick = true });
            foreach (var command in orders)
            {
                command.Initiative = Speed(command.Member.Speed(run.Level), states[command.Member]) + random.Next(5);
                if (command.Order == Order.Guard) command.Initiative += 50;
            }
            var enemyTurns = Enemies.Where(x => x.Health > 0).Select(x =>
                new Turn { Enemy = x, Initiative = Speed(x.Definition.speed, x.State) + random.Next(5) });
            foreach (var turn in orders.Concat(enemyTurns).OrderByDescending(x => x.Initiative))
                pending.Enqueue(turn);
        }

        public bool ResolveNext(out object actor, out object target, out string message, out BattleImpact impact)
        {
            while (pending.Count > 0 && !Won && !Lost)
            {
                var turn = pending.Dequeue();
                if (turn.StatusTick && (turn.Member?.Health ?? turn.Enemy.Health) > 0)
                {
                    actor = target = (object)turn.Member ?? turn.Enemy;
                    message = ResolveStatusTick(turn, out impact);
                    return true;
                }
                if (turn.Member != null && turn.Member.Health > 0)
                {
                    actor = turn.Member;
                    if (SkipBroken(actor, turn.Member.Name, states[turn.Member], out target, out message, out impact)) return true;
                    message = ResolveMember(turn, out target, out impact);
                    return true;
                }
                if (turn.Enemy != null && turn.Enemy.Health > 0)
                {
                    actor = turn.Enemy;
                    if (SkipBroken(actor, turn.Enemy.Definition.name, turn.Enemy.State, out target, out message, out impact)) return true;
                    message = ResolveEnemy(turn.Enemy, out target, out impact);
                    return true;
                }
            }
            pending.Clear();
            actor = target = null;
            message = null;
            impact = default;
            return false;
        }

        private static int Speed(int speed, CombatState state) => speed + state.Strength(CombatStatus.Haste) - state.Strength(CombatStatus.Chill);

        private static bool HasRoundTick(CombatState state, bool hurt) => state.Strength(CombatStatus.Poison) > 0 ||
            state.Strength(CombatStatus.Burn) > 0 || hurt && state.Strength(CombatStatus.Regen) > 0;

        private static bool SkipBroken(object unit, string name, CombatState state, out object target, out string message, out BattleImpact impact)
        {
            target = unit;
            message = null;
            impact = default;
            if (!state.Broken) return false;
            state.Stability = state.MaxStability;
            impact = new BattleImpact(MotionPose.Hit, "ward");
            message = name + " is broken and loses the turn.";
            return true;
        }

        private string ResolveStatusTick(Turn turn, out BattleImpact impact)
        {
            var member = turn.Member;
            var state = member != null ? states[member] : turn.Enemy.State;
            string name = member?.Name ?? turn.Enemy.Definition.name;
            int burn = state.Strength(CombatStatus.Burn), poison = state.Strength(CombatStatus.Poison);
            int health = member?.Health ?? turn.Enemy.Health;
            int damage = Math.Min(health, burn + poison);
            health -= damage;
            int maximum = member != null ? member.MaxHealth(run.Level) : turn.Enemy.MaxHealth;
            int regain = health > 0 ? Math.Min(maximum - health, state.Strength(CombatStatus.Regen)) : 0;
            if (member != null) member.Health = health + regain;
            else turn.Enemy.Health = health + regain;
            impact = new BattleImpact(damage > 0 ? MotionPose.Hit : MotionPose.Guard,
                damage > 0 ? "omen" : "heal", damage, member, regain);
            string tick = burn > 0 && poison > 0 ? "burn and poison" : burn > 0 ? "burn" : "poison";
            return (damage > 0 ? name + " takes " + damage + " from " + tick + "." : name + " regenerates.") +
                (regain > 0 ? " +" + regain + " HP." : "");
        }

        private void ApplyGear(PartyMember member, GearTrigger trigger, GearResolution result, EnemySlot enemy = null)
        {
            var state = states[member];
            foreach (var item in member.Gear.Values)
            foreach (var effect in item.effects ?? Array.Empty<GearEffectDefinition>())
            {
                if (effect.Trigger != trigger) continue;
                int amount = effect.amount;
                switch (effect.Kind)
                {
                    case GearEffect.Status: result.Inflict.Add(effect); break;
                    case GearEffect.SelfStatus: state.Apply(effect.Status, amount, effect.rounds, Round); break;
                    case GearEffect.Power: result.Power += amount; break;
                    case GearEffect.Execute: if (enemy.Health * 2 < enemy.MaxHealth) result.Power += amount; break;
                    case GearEffect.Exploit: if (enemy.State.Broken || enemy.State.Strength(CombatStatus.Exposed) > 0) result.Power += amount; break;
                    case GearEffect.Stagger: result.Pressure += amount; break;
                    case GearEffect.Focus: focus[member] = Math.Min(3, focus[member] + amount); break;
                    case GearEffect.Barrier: state.Barrier = Math.Min(24, state.Barrier + amount); break;
                    case GearEffect.Heal: result.Recovery += Recover(member, amount); break;
                    case GearEffect.Leech: result.Leech += amount; break;
                    case GearEffect.Cleanse:
                        if (state.Cleanse(amount) > 0) result.Notes.Add(member.Name + " cleanses an ailment.");
                        break;
                    case GearEffect.Drain: result.Drain += amount; break;
                }
            }
        }

        private int Recover(PartyMember member, int amount)
        {
            if (member.Health <= 0) return 0;
            int restored = Math.Min(member.MaxHealth(run.Level) - member.Health, amount);
            member.Health += restored;
            return restored;
        }

        private string ResolveMember(Turn turn, out object target, out BattleImpact impact)
        {
            var member = turn.Member;
            var state = states[member];
            if (turn.Order == Order.Guard)
            {
                guarded.Add(member);
                focus[member] = Mathf.Min(3, focus[member] + 1);
                state.Stability = Math.Min(state.MaxStability, state.Stability + 2);
                var protection = new GearResolution();
                ApplyGear(member, GearTrigger.Guard, protection);
                target = member;
                impact = new BattleImpact(MotionPose.Guard, "ward", healed: member, recovery: protection.Recovery);
                return member.Name + " guards and restores focus." + Notes(protection);
            }
            var enemy = turn.Target.Health > 0 ? turn.Target : Enemies.First(x => x.Health > 0);
            target = enemy;
            var foe = enemy.Definition;
            int power = Math.Max(1, member.Attack(run.Level) - state.Strength(CombatStatus.Weaken));
            int damage = Mathf.Max(1, power - foe.armor);
            int hits = 1;
            int extraPressure = 0;
            string note = "";
            PartyMember healed = null;
            int recovered = 0;
            bool useSkill = turn.Order == Order.Skill && focus[member] > 0;
            if (useSkill)
            {
                focus[member]--;
                switch (member.Character.skill)
                {
                    case "Mend":
                        var ally = run.Active.Where(x => x.Health > 0).OrderBy(x => x.Health / (float)x.MaxHealth(run.Level)).First();
                        recovered = Mathf.Min(ally.MaxHealth(run.Level) - ally.Health, 10 + power / 2);
                        ally.Health += recovered;
                        healed = ally;
                        damage = Mathf.Max(1, damage / 2);
                        note = " " + ally.Name + " recovers " + recovered + " HP.";
                        break;
                    case "Bulwark":
                        guarded.Add(member);
                        damage += 2;
                        break;
                    case "Pierce":
                        damage = power + 4;
                        extraPressure = 1;
                        break;
                    case "Volley":
                        hits = 2;
                        damage = Mathf.Max(2, damage * 3 / 5) * hits;
                        break;
                    case "Sap":
                        enemy.State.Apply(CombatStatus.Weaken, 3, 2, Round);
                        extraPressure = 1;
                        break;
                    case "Spore":
                        enemy.State.Apply(CombatStatus.Poison, 3, 2, Round);
                        break;
                    case "Frostbite":
                        enemy.State.Apply(CombatStatus.Chill, 4, 2, Round);
                        extraPressure = 1;
                        break;
                    case "Rally":
                        state.Apply(CombatStatus.Haste, 4, 2, Round);
                        damage += 3;
                        break;
                    default:
                        damage = damage * 3 / 2 + 2;
                        break;
                }
            }
            else
            {
                hits = 0;
                damage = 0;
                int accuracy = member.Accuracy(run.Level);
                for (int hit = 0; hit < Mathf.Min(3, 1 + accuracy / 32); hit++)
                {
                    if (random.Next(100) >= Mathf.Clamp(80 + accuracy - foe.evasion, 65, 98)) continue;
                    hits++;
                    damage += Mathf.Max(1, power + random.Next(-1, 3) - foe.armor - hit * 2);
                }
            }
            if (hits == 0)
            {
                impact = new BattleImpact(MotionPose.Attack, "miss");
                return member.Name + " misses " + foe.name + ".";
            }
            var gear = new GearResolution();
            ApplyGear(member, GearTrigger.Strike, gear, enemy);
            ApplyGear(member, useSkill ? GearTrigger.Skill : GearTrigger.Attack, gear, enemy);
            damage += gear.Power + enemy.State.Strength(CombatStatus.Exposed);
            if (enemy.State.Broken) damage += (damage + 2) / 3;
            damage = Math.Min(enemy.Health, enemy.State.Absorb(damage));
            enemy.Health -= damage;
            foreach (var status in gear.Inflict)
                if (enemy.Health > 0 && enemy.State.Apply(status.Status, status.amount, status.rounds, Round))
                    gear.Notes.Add(status.Status + " applied.");
            if (enemy.Health > 0 && enemy.State.Stagger(hits + (useSkill ? 1 : 0) + extraPressure + gear.Pressure))
            {
                gear.Notes.Add(foe.name + " breaks!");
                ApplyGear(member, GearTrigger.Break, gear);
            }
            if (gear.Drain > 0 && enemy.Health > 0)
                enemy.State.Apply(CombatStatus.Weaken, gear.Drain, 1, Round);
            gear.Recovery += Recover(member, Math.Min(damage, gear.Leech));
            if (gear.Recovery > 0)
            {
                if (healed == null || healed == member)
                {
                    healed = member;
                    recovered += gear.Recovery;
                }
                else gear.Notes.Add(member.Name + " restores " + gear.Recovery + " HP.");
            }
            string effect = useSkill ? member.Character.skill switch
            {
                "Mend" => "heal",
                "Bulwark" => "ward",
                "Pierce" => "pierce",
                "Volley" => "volley",
                "Sap" or "Spore" => "omen",
                "Frostbite" => "pierce",
                "Rally" => "ward",
                _ => "cleave"
            } : "slash";
            impact = new BattleImpact(useSkill ? MotionPose.Skill : MotionPose.Attack, effect, damage, healed, recovered);
            string action = useSkill ? " uses " + member.Character.skill + " for " : " hits for ";
            return member.Name + action + damage + (hits > 1 ? " (" + hits + " hits)." : ".") + note + Notes(gear);
        }

        private string ResolveEnemy(EnemySlot enemy, out object target, out BattleImpact impact)
        {
            var definition = enemy.Definition;
            var survivors = run.Active.Where(x => x.Health > 0).ToArray();
            var member = MarkedTarget(enemy) ?? survivors[random.Next(survivors.Length)];
            target = member;
            var state = states[member];
            bool special = SpecialThisRound(enemy);
            int damage = Mathf.Max(1, definition.power + (special ? 6 : 0) - member.Defense(run.Level) -
                enemy.State.Strength(CombatStatus.Weaken) + state.Strength(CombatStatus.Exposed));
            if (state.Broken) damage += (damage + 2) / 3;
            bool blocked = guarded.Contains(member);
            if (blocked) damage = Mathf.Max(1, damage / 4);
            damage = Math.Min(member.Health, state.Absorb(damage));
            member.Health -= damage;
            var gear = new GearResolution();
            if (damage > 0 && member.Health > 0)
            {
                if (!blocked && state.Stagger(special ? 3 : 1)) gear.Notes.Add(member.Name + " breaks!");
                ApplyGear(member, GearTrigger.Damaged, gear);
            }
            if (special && !blocked)
            {
                switch (definition.specialEffect)
                {
                    case "Ward": enemy.State.Barrier = Math.Max(enemy.State.Barrier, 7); break;
                    case "Drain": focus[member] = Mathf.Max(0, focus[member] - 1); break;
                    case "Renew": enemy.Health = Mathf.Min(enemy.MaxHealth, enemy.Health + 12); break;
                }
                if (member.Health > 0 && Enum.TryParse(definition.specialStatus, out CombatStatus status))
                {
                    int strength = status switch { CombatStatus.Chill => 5, CombatStatus.Exposed => 5, _ => 4 };
                    bool applied = state.Apply(status, strength, definition.statusRounds, Round);
                    gear.Notes.Add(applied ? member.Name + " suffers " + status + "." : member.Name + " resists " + status + ".");
                }
            }
            impact = new BattleImpact(special ? MotionPose.Skill : MotionPose.Attack,
                blocked || damage == 0 ? "ward" : special ? "omen" : "claw", damage, member, gear.Recovery);
            return (special ? definition.special : definition.attack) + " hits " + member.Name + " for " + damage + "." + Notes(gear);
        }

        private static string Notes(GearResolution gear) => gear.Notes.Count == 0 ? "" : " " + string.Join(" ", gear.Notes);
    }
}
