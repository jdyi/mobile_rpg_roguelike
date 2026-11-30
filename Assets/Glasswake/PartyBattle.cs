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
        public int Ward;

        public EnemySlot(FoeDefinition definition, int extraHealth)
        {
            Definition = definition;
            MaxHealth = definition.health + extraHealth;
            Health = MaxHealth;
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
        }

        private readonly List<Turn> orders = new();
        private readonly Queue<Turn> pending = new();
        private readonly Dictionary<PartyMember, int> focus = new();
        private readonly HashSet<PartyMember> guarded = new();
        private readonly Expedition run;
        private readonly System.Random random;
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
            Enemies = foes.Select(x => new EnemySlot(x, boss ? (run.Active.Count - 1) * (17 + 5 * run.Wave) : 0)).ToArray();
            foreach (var member in run.Active)
                focus[member] = 2;
            BeginRound();
        }

        public int Focus(PartyMember member) => focus[member];
        public Order? Planned(PartyMember member) => orders.Find(x => x.Member == member)?.Order;
        public bool SpecialThisRound(EnemySlot enemy) => enemy.Definition.specialEvery > 0 && Round % enemy.Definition.specialEvery == 0;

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
            foreach (var command in orders)
            {
                command.Initiative = command.Member.Speed(run.Level) + random.Next(5);
                if (command.Order == Order.Guard) command.Initiative += 50;
            }
            var enemyTurns = Enemies.Where(x => x.Health > 0).Select(x =>
                new Turn { Enemy = x, Initiative = x.Definition.speed + random.Next(5) });
            foreach (var turn in orders.Concat(enemyTurns).OrderByDescending(x => x.Initiative))
                pending.Enqueue(turn);
        }

        public bool ResolveNext(out object actor, out object target, out string message, out BattleImpact impact)
        {
            while (pending.Count > 0 && !Won && !Lost)
            {
                var turn = pending.Dequeue();
                if (turn.Member != null && turn.Member.Health > 0)
                {
                    actor = turn.Member;
                    message = ResolveMember(turn, out target, out impact);
                    return true;
                }
                if (turn.Enemy != null && turn.Enemy.Health > 0)
                {
                    actor = turn.Enemy;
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

        private string ResolveMember(Turn turn, out object target, out BattleImpact impact)
        {
            var member = turn.Member;
            if (turn.Order == Order.Guard)
            {
                guarded.Add(member);
                focus[member] = Mathf.Min(3, focus[member] + 1);
                target = member;
                impact = new BattleImpact(MotionPose.Guard, "ward");
                return member.Name + " guards and restores focus.";
            }
            var enemy = turn.Target.Health > 0 ? turn.Target : Enemies.First(x => x.Health > 0);
            target = enemy;
            var foe = enemy.Definition;
            int power = member.Attack(run.Level);
            int damage = Mathf.Max(1, power - foe.armor);
            int hits = 1;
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
                        break;
                    case "Volley":
                        hits = 2;
                        damage = Mathf.Max(2, damage * 3 / 5) * hits;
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
            if (enemy.Ward > 0)
            {
                damage = Mathf.Max(1, damage - enemy.Ward);
                enemy.Ward = 0;
            }
            enemy.Health = Mathf.Max(0, enemy.Health - damage);
            string effect = useSkill ? member.Character.skill switch
            {
                "Mend" => "heal",
                "Bulwark" => "ward",
                "Pierce" => "pierce",
                "Volley" => "volley",
                _ => "cleave"
            } : "slash";
            impact = new BattleImpact(useSkill ? MotionPose.Skill : MotionPose.Attack, effect, damage, healed, recovered);
            string action = useSkill ? " uses " + member.Character.skill + " for " : " hits for ";
            return member.Name + action + damage + (hits > 1 ? " (" + hits + " hits)." : ".") + note;
        }

        private string ResolveEnemy(EnemySlot enemy, out object target, out BattleImpact impact)
        {
            var definition = enemy.Definition;
            var survivors = run.Active.Where(x => x.Health > 0).ToArray();
            var member = survivors[random.Next(survivors.Length)];
            target = member;
            bool special = SpecialThisRound(enemy);
            int damage = Mathf.Max(1, definition.power + (special ? 6 : 0) - member.Defense(run.Level));
            bool blocked = guarded.Contains(member);
            if (blocked) damage = Mathf.Max(1, damage / 4);
            member.Health = Mathf.Max(0, member.Health - damage);
            if (special && !blocked)
            {
                switch (definition.specialEffect)
                {
                    case "Ward": enemy.Ward = 7; break;
                    case "Drain": focus[member] = Mathf.Max(0, focus[member] - 1); break;
                    case "Renew": enemy.Health = Mathf.Min(enemy.MaxHealth, enemy.Health + 12); break;
                }
            }
            impact = new BattleImpact(special ? MotionPose.Skill : MotionPose.Attack,
                blocked ? "ward" : special ? "omen" : "claw", damage);
            return (special ? definition.special : definition.attack) + " hits " + member.Name + " for " + damage + ".";
        }
    }
}
