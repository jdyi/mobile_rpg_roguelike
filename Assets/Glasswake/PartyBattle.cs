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
        public readonly string Effect, Sound;
        public readonly int Damage;
        public readonly PartyMember Healed;
        public readonly int Recovery;
        public readonly int CounterDamage;
        public readonly int Hits;
        public readonly EnemySlot[] ChainTargets;
        public int ChainHits => ChainTargets?.Length ?? 0;
        public readonly bool StoleTurn, Critical;
        public readonly int Breaks;
        public readonly PartyMember[] Affected;

        public BattleImpact(MotionPose pose, string effect, int damage = 0, PartyMember healed = null, int recovery = 0,
            int counterDamage = 0, int hits = 1, PartyMember[] affected = null, EnemySlot[] chainTargets = null, bool stoleTurn = false, bool critical = false, int breaks = 0, string sound = null)
        {
            Pose = pose;
            Effect = effect;
            Sound = sound;
            Damage = damage;
            Healed = healed;
            Recovery = recovery;
            CounterDamage = counterDamage;
            Hits = hits;
            ChainTargets = chainTargets;
            StoleTurn = stoleTurn;
            Critical = critical;
            Breaks = breaks;
            Affected = affected;
        }
    }

    public sealed class EnemySlot
    {
        public readonly FoeDefinition Definition;
        public int Health;
        internal readonly CombatState State;

        public EnemySlot(FoeDefinition definition, int level, int formationSize, int extraHealth, int formationIndex = 0,
            int extraStability = 0, int openingRelief = 0)
        {
            Definition = definition;
            Level = level;
            FormationIndex = formationIndex;
            int growth = level - 1;
            float swarm = Math.Max(0, formationSize - 2);
            float healthScale = 1 - openingRelief * .09f;
            MaxHealth = Mathf.RoundToInt((definition.health * 1.16f * healthScale + growth * 5) / (1 + swarm * .105f)) + extraHealth;
            Power = Math.Max(2, Mathf.RoundToInt((definition.power * 1.12f + growth * 1.2f) / (1 + swarm * .21f)) -
                (openingRelief > 0 ? 1 : 0));
            Armor = definition.armor + growth / 3;
            Speed = definition.speed + growth / 2;
            Health = MaxHealth;
            int stability = (definition.stability > 0 ? definition.stability : 5) + growth / 3 + extraStability - (int)swarm / 2;
            State = new CombatState(Math.Max(2, stability));
        }

        public int Level { get; }
        public int MaxHealth { get; private set; }
        internal void ScaleWildHealth(float scale) => Health = MaxHealth = Math.Max(1, Mathf.RoundToInt(MaxHealth * scale));
        public int Power { get; }
        public int Armor { get; }
        public int Speed { get; }
        public int FormationIndex { get; }
    }

    public sealed partial class PartyBattle
    {
        private sealed class Turn
        {
            public PartyMember Member, Patient;
            public EnemySlot Enemy, Target;
            public Order Order;
            public SkillDefinition Skill;
            public int Initiative;
            public bool StatusTick, ChargeRelease;
        }

        private sealed class GearResolution
        {
            public int Power, Pressure, Leech, Drain, Recovery, Hits, ArmorPierce, Riposte, CancelWard, OverflowWard, LeechWard, CashWard;
            public int FollowPower, RelayExtra, PairWard, RedirectWard, ChargePower, TrapPressure, EchoFocus, BankWard;
            public int CascadePower, Breaks;
            public List<EnemySlot> ChainTargets;
            public bool DelayBurning, CanSteal, StoleTurn, StartedHasted;
            public readonly Dictionary<CombatStatus, int> Mastery = new();
            public readonly List<GearEffectDefinition> Inflict = new();
            public readonly List<string> Notes = new();
        }

        private readonly Dictionary<PartyMember, int> fireCasts = new(), bloodPayments = new(), thefts = new();
        private readonly Dictionary<PartyMember, Turn> previousOrders = new();
        public bool CanRepeat => Selecting != null && previousOrders.TryGetValue(Selecting, out var order) &&
            (order.Order != Order.Skill || CanUse(Selecting, order.Skill));
        public bool CanFinish => !boss && run.journey.dungeon == 0 && Selecting != null && Round > 1 &&
            Enemies.Where(e => e.Health > 0).Sum(e => e.Health + e.State.Barrier) <=
            run.Active.Where(m => m.Health > 0 && !Planned(m).HasValue).Sum(m => Math.Max(1, m.Power(m.AttackType) / 3));

        public bool Finish()
        {
            if (!CanFinish) return false;
            foreach (var enemy in Enemies) enemy.Health = 0;
            return true;
        }

        public void RepeatRound()
        {
            while (CanRepeat)
            {
                var prior = previousOrders[Selecting];
                var target = prior.Target;
                if (target != null && target.Health <= 0)
                    target = Enemies.Where(enemy => enemy.Health > 0).OrderBy(enemy => enemy.Health).FirstOrDefault();
                if (!Submit(prior.Order, target, prior.Skill, prior.Patient?.Health > 0 ? prior.Patient : null)) break;
            }
        }

        private readonly List<Turn> orders = new();
        private readonly Queue<Turn> pending = new();
        private readonly Dictionary<object, int> initiativeRolls = new();
        private readonly Dictionary<PartyMember, int> focus = new();
        private readonly Dictionary<PartyMember, CombatState> states = new();
        private readonly Dictionary<EnemySlot, PartyMember> markedTargets = new();
        private readonly HashSet<EnemySlot> enraged = new();
        private readonly HashSet<PartyMember> guarded = new();
        private readonly Expedition run;
        private readonly System.Random random;
        private readonly bool boss;
        private int selecting;

        public readonly EnemySlot[] Enemies;
        public bool Resolving { get; private set; }
        public object Acting { get; private set; }
        public int Round { get; private set; }
        public bool Won => Enemies.All(x => x.Health <= 0);
        public bool Lost => run.Active.All(x => x.Health <= 0);
        public PartyMember Selecting => !Resolving && selecting < run.Active.Count ? run.Active[selecting] : null;

        public PartyBattle(Expedition run, System.Random random, FoeDefinition[] foes, bool boss, int pressure = 0)
        {
            this.run = run;
            this.random = random;
            this.boss = boss;
            int level = run.FoeLevel(pressure);
            int excessLevel = level - (1 + run.Wave + pressure);
            int extraHealth = boss ? (run.Active.Count - 1) * (16 + 6 * run.Wave) + excessLevel * 8 : 0;
            int extraStability = boss ? Math.Max(0, run.Wave - 1) : 0;
            int openingRelief = boss ? 0 : run.OpeningFightsLeft;
            Enemies = foes.Select((x, index) => new EnemySlot(x, level, foes.Length, extraHealth, index, extraStability, openingRelief)).ToArray();
            if (!boss && run.Wave > 0)
            {
                float scale = run.Wave == 1 ? .86f : .68f;
                foreach (var enemy in Enemies) enemy.ScaleWildHealth(scale);
            }
            foreach (var member in run.Active)
            {
                focus[member] = Math.Min(2, member.MaxFocus);
                states[member] = new CombatState();
                ApplyGear(member, GearTrigger.BattleStart, new GearResolution());
            }
            BeginRound();
        }

        public int Focus(PartyMember member) => focus[member];
        public bool CanUse(PartyMember member, SkillDefinition skill) => CanPay(member, skill.Resource, skill.cost);

        private bool CanPay(PartyMember member, CombatResource resource, int amount) => resource switch
        {
            CombatResource.Mana => member.Mana >= amount,
            CombatResource.HP => member.Health > amount,
            _ => Focus(member) >= amount
        };

        private void Pay(PartyMember member, CombatResource resource, int amount)
        {
            switch (resource)
            {
                case CombatResource.Mana: member.Mana -= amount; break;
                case CombatResource.HP:
                    member.Health -= amount;
                    if (member.Has("crimson_engine")) bloodPayments[member] = Math.Min(10, bloodPayments.GetValueOrDefault(member) + 1);
                    break;
                default: focus[member] -= amount; break;
            }
        }

        private void RestoreFocus(PartyMember member, int amount) =>
            focus[member] = Math.Min(member.MaxFocus, focus[member] + amount);
        public Order? Planned(PartyMember member) => orders.Find(x => x.Member == member)?.Order;
        public string PlannedAction(PartyMember member)
        {
            var turn = orders.Find(entry => entry.Member == member);
            if (turn == null) return null;
            string action = turn.Skill?.name ?? turn.Order.ToString();
            if (turn.Patient != null) return action + " on " + turn.Patient.Name;
            if (turn.Skill != null && TargetsAlly(member, turn.Skill)) return action;
            return turn.Target == null || Enemies.Length == 1 ? action : $"{action} #{turn.Target.FormationIndex + 1}";
        }

        public bool Enraged(EnemySlot enemy) => enraged.Contains(enemy);
        public bool SpecialThisRound(EnemySlot enemy) => !interruptedSpecials.Contains(enemy) && !enemyActionsSpent.Contains(enemy) &&
            enemy.Definition.specialEvery > 0 &&
            (Round + enemy.FormationIndex) % (Enraged(enemy) ? Math.Max(2, enemy.Definition.specialEvery - 1) : enemy.Definition.specialEvery) == 0;
        public string StateText(PartyMember member) =>
            (states[member].Summary() + (charges.ContainsKey(member) ? "  Charging" : "") +
                (bankedPower.TryGetValue(member, out var bank) && bank.Round == Round ? "  Power banked" : "")).Trim();
        public string StateText(EnemySlot enemy, bool showBreak = true) =>
            (enemy.State.Summary(showBreak) + (Recovering(enemy) ? "  Recovering" : "") +
                (traps.ContainsKey(enemy) ? "  Trapped" : "") + (pairMarks.ContainsKey(enemy) ? "  Crosscut" : "")).Trim();
        public bool Broken(EnemySlot enemy) => enemy.State.Broken;
        public int BreakLeft(EnemySlot enemy) => enemy.State.Stability;
        public float StabilityFraction(EnemySlot enemy) => enemy.State.Stability / (float)enemy.State.MaxStability;
        public PartyMember MarkedTarget(EnemySlot enemy) => PreviewSpecialTarget(enemy);
        public bool Threatened(PartyMember member) => Enemies.Any(enemy =>
            SpecialTargets(enemy).Contains(member));

        public IEnumerable<PartyMember> SpecialTargets(EnemySlot enemy)
        {
            if (enemy.Health <= 0 || Broken(enemy) || !SpecialThisRound(enemy)) yield break;
            var primary = MarkedTarget(enemy);
            if (primary == null) yield break;
            yield return primary;
            foreach (var ally in SecondarySpecialTargets(enemy, primary))
                yield return ally;
        }

        private IEnumerable<PartyMember> SecondarySpecialTargets(EnemySlot enemy, PartyMember primary)
        {
            var others = run.Active.Where(member => member.Health > 0 && member != primary);
            return enemy.Definition.specialPattern switch
            {
                "roots" => others.OrderBy(member => Math.Abs(run.Active.IndexOf(member) - run.Active.IndexOf(primary))).Take(1),
                "eclipse" => others,
                _ => Enumerable.Empty<PartyMember>()
            };
        }
        internal bool CanActBefore(PartyMember member, EnemySlot enemy) => Initiative(member) >= Initiative(enemy);
        public IEnumerable<object> UpcomingTurns()
        {
            if (Resolving)
                return pending.Where(turn => !turn.ChargeRelease && (turn.Member?.Health ?? turn.Enemy.Health) > 0)
                    .Select(turn => (object)turn.Member ?? turn.Enemy);
            return run.Active.Where(x => x.Health > 0).Cast<object>().Concat(Enemies.Where(x => x.Health > 0))
                .OrderByDescending(Initiative);
        }

        private int Initiative(object unit)
        {
            if (unit is PartyMember member)
            {
                var command = orders.Find(turn => turn.Member == member);
                if (command?.Skill?.Tactic == TurnTactic.ActLast) return int.MinValue;
                return Speed(member.Speed(), states[member]) + initiativeRolls[member] + (command?.Order == Order.Guard || command?.Skill?.guard == true ? 50 : 0);
            }
            var enemy = (EnemySlot)unit;
            return Speed(enemy.Speed, enemy.State) + initiativeRolls[enemy];
        }

        public bool Submit(Order order, EnemySlot target) => Submit(order, target, null);

        public bool Submit(Order order, EnemySlot target, SkillDefinition skill, PartyMember patient = null)
        {
            var member = Selecting;
            if (member == null) return false;
            if (order == Order.Skill)
            {
                skill ??= member.BaseSkill;
                if (!CanUse(member, skill) || !member.Skills.Contains(skill)) return false;
            }
            if (target == null && order == Order.Skill && TargetsAlly(member, skill))
                target = Enemies.FirstOrDefault(enemy => enemy.Health > 0);
            if (order != Order.Guard && (target == null || target.Health <= 0 || !Enemies.Contains(target))) return false;
            if (patient != null && (order != Order.Skill || !TargetsAlly(member, skill) ||
                patient.Health <= 0 || !run.Active.Contains(patient))) return false;
            orders.Add(new Turn { Member = member, Order = order, Target = target, Skill = skill, Patient = patient });
            selecting++;
            SkipFallen();
            if (selecting == run.Active.Count)
                StartResolution();
            return true;
        }

        public bool Undo() => Undo(out _);

        public bool Undo(out EnemySlot target)
        {
            target = null;
            if (Resolving || orders.Count == 0) return false;
            var previous = orders[^1];
            target = previous.Target;
            selecting = run.Active.IndexOf(previous.Member);
            orders.RemoveAt(orders.Count - 1);
            return true;
        }

        public void BeginRound()
        {
            Round++;
            AdvanceTacticRound();
            guarded.Clear();
            interruptedSpecials.Clear();
            enemyActionsSpent.Clear();
            guardCounters.Clear();
            interceptors.Clear();
            previousOrders.Clear();
            foreach (var order in orders) previousOrders[order.Member] = order;
            orders.Clear();
            foreach (var member in run.Active.Where(x => x.Health > 0))
            {
                states[member].Expire(Round);
                if (member.Has("devil")) member.Health = Math.Max(1, member.Health - Mathf.CeilToInt(member.MaxHealth() * .05f));
                ApplyGear(member, GearTrigger.RoundStart, new GearResolution());
            }
            foreach (var enemy in Enemies) enemy.State.Expire(Round);
            markedTargets.Clear();
            initiativeRolls.Clear();
            if (boss)
            {
                foreach (var enemy in Enemies.Where(enemy => enemy.Health > 0 && enemy.Health * 2 <= enemy.MaxHealth))
                    if (enraged.Add(enemy)) enemy.State.Barrier = Math.Max(enemy.State.Barrier, 5 + run.Wave * 2);
            }
            var living = run.Active.Where(member => member.Health > 0).ToArray();
            foreach (var member in living) initiativeRolls.Add(member, random.Next(5));
            foreach (var enemy in Enemies.Where(x => x.Health > 0))
            {
                initiativeRolls.Add(enemy, random.Next(5));
                if (living.Length > 0 && SpecialThisRound(enemy))
                    markedTargets.Add(enemy, enemy.Definition.specialPattern == "oath"
                        ? living.OrderBy(member => member.Health / (float)member.MaxHealth()).First()
                        : living[random.Next(living.Length)]);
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
            foreach (var member in run.Active.Where(x => x.Health > 0 &&
                (HasRoundTick(states[x], x.Health < x.MaxHealth()) || x.Health < x.MaxHealth() && x.Stats().regen > 0)))
                pending.Enqueue(new Turn { Member = member, StatusTick = true });
            foreach (var enemy in Enemies.Where(x => x.Health > 0 && HasRoundTick(x.State, x.Health < x.MaxHealth)))
                pending.Enqueue(new Turn { Enemy = enemy, StatusTick = true });
            foreach (var member in run.Active.Where(member => member.Health > 0 &&
                charges.TryGetValue(member, out var charge) && charge.Round == Round))
                pending.Enqueue(new Turn { Member = member, ChargeRelease = true });
            foreach (var command in orders) command.Initiative = Initiative(command.Member);
            var enemyTurns = Enemies.Where(x => x.Health > 0).Select(x =>
                new Turn { Enemy = x, Initiative = Initiative(x) });
            foreach (var turn in orders.Concat(enemyTurns).OrderByDescending(x => x.Initiative))
                pending.Enqueue(turn);
        }

        public bool PreviewNext(out object actor, out MotionPose pose, out object facingTarget)
        {
            actor = null;
            facingTarget = null;
            pose = MotionPose.BattleIdle;
            if (Won || Lost) return false;
            foreach (var turn in pending)
            {
                if ((turn.Member?.Health ?? turn.Enemy.Health) <= 0) continue;
                actor = (object)turn.Member ?? turn.Enemy;
                if (turn.ChargeRelease) pose = MotionPose.Skill;
                else if (turn.StatusTick)
                {
                    var state = turn.Member != null ? states[turn.Member] : turn.Enemy.State;
                    pose = state.Strength(CombatStatus.Burn) + state.Strength(CombatStatus.Poison) > 0
                        ? MotionPose.Hit : MotionPose.Guard;
                }
                else if (turn.Member != null)
                    pose = turn.Order switch
                    {
                        Order.Guard => MotionPose.Guard,
                        Order.Skill when CanUse(turn.Member, turn.Skill) => MotionPose.Skill,
                        _ => MotionPose.Attack
                    };
                else pose = Broken(turn.Enemy) ? MotionPose.Hit
                    : SpecialThisRound(turn.Enemy) ? MotionPose.Skill : MotionPose.Attack;
                if (turn.Member != null && !turn.StatusTick && !turn.ChargeRelease)
                {
                    var skill = pose == MotionPose.Skill ? EchoProfile(turn.Member, turn.Skill) : null;
                    facingTarget = skill?.healing > 0 ? HealingRecipient(turn) :
                        turn.Target?.Health > 0 ? turn.Target : turn.Target == null ? null : Enemies.First(e => e.Health > 0);
                }
                return true;
            }
            return false;
        }

        private readonly HashSet<EnemySlot> poisoned = new(), frozen = new();

        public bool ResolveNext(out object actor, out object target, out string message, out BattleImpact impact)
        {
            Acting = null;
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
                    actor = Acting = turn.Member;
                    message = turn.ChargeRelease ? ReleaseCharge(turn.Member, out target, out impact) : ResolveMember(turn, out target, out impact);
                    var journal = run.journey;
                    journal.breaks += impact.Breaks;
                    if (impact.Critical) journal.criticals++;
                    foreach (var enemy in Enemies)
                    {
                        if (enemy.State.Strength(CombatStatus.Poison) > 0 && poisoned.Add(enemy)) journal.poisoned++;
                        if (enemy.State.Strength(CombatStatus.Frozen) > 0 && frozen.Add(enemy)) journal.frozen++;
                    }
                    return true;
                }
                if (turn.Enemy != null && turn.Enemy.Health > 0)
                {
                    actor = Acting = turn.Enemy;
                    if (SkipBroken(actor, turn.Enemy.Definition.name, turn.Enemy.State, out target, out message, out impact))
                        recoveringFoes.Add(turn.Enemy);
                    else
                    {
                        recoveringFoes.Remove(turn.Enemy);
                        message = ResolveEnemy(turn.Enemy, out target, out impact);
                    }
                    if (impact.CounterDamage > 0) run.journey.counters++;
                    enemyActionsSpent.Add(turn.Enemy);
                    return true;
                }
            }
            pending.Clear();
            actor = target = null;
            message = null;
            impact = default;
            return false;
        }

        private static int Speed(int speed, CombatState state) => speed + state.Strength(CombatStatus.Haste) -
            Math.Max(state.Strength(CombatStatus.Chill), state.Strength(CombatStatus.Frozen));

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
            int maximum = member != null ? member.MaxHealth() : turn.Enemy.MaxHealth;
            int regeneration = state.Strength(CombatStatus.Regen) + (member != null ? Math.Max(0, member.Stats().regen) : 0);
            if (member != null && member.Has("hollow")) regeneration /= 4;
            int regain = health > 0 ? Math.Min(maximum - health, regeneration) : 0;
            if (member != null) member.Health = health + regain;
            else turn.Enemy.Health = health + regain;
            impact = new BattleImpact(damage > 0 ? MotionPose.Hit : MotionPose.Guard,
                damage > 0 ? "omen" : "heal", damage, member, regain, sound: burn > 0 ? "Burn" : "Poison");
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
                // A heal can trigger the caster's skill bonuses, never an on-hit effect or its cost.
                if (trigger == GearTrigger.Skill && enemy == null && effect.Kind is not
                    (GearEffect.OverflowWard or GearEffect.SelfStatus or GearEffect.Barrier or GearEffect.EchoFocus)) continue;
                if (effect.cost > 0)
                {
                    if (!CanPay(member, effect.Resource, effect.cost)) continue;
                    Pay(member, effect.Resource, effect.cost);
                    result.Notes.Add($"{item.name} spends {effect.cost} {effect.Resource}.");
                }
                int amount = effect.amount;
                switch (effect.Kind)
                {
                    case GearEffect.Status: result.Inflict.Add(effect); break;
                    case GearEffect.SelfStatus: state.Apply(effect.Status, amount, effect.rounds, Round); break;
                    case GearEffect.Power: result.Power += amount; break;
                    case GearEffect.Execute: if (enemy.Health * 2 < enemy.MaxHealth) result.Power += amount; break;
                    case GearEffect.Exploit:
                        if (effect.Status == 0 ? enemy.State.Broken || enemy.State.Strength(CombatStatus.Exposed) > 0
                            : enemy.State.Strength(effect.Status) > 0) result.Power += amount;
                        break;
                    case GearEffect.Stagger:
                        if (effect.Status == 0 || enemy.State.Strength(effect.Status) > 0) result.Pressure += amount;
                        break;
                    case GearEffect.Focus: RestoreFocus(member, amount); break;
                    case GearEffect.Barrier: state.Barrier = Math.Min(24, state.Barrier + amount); break;
                    case GearEffect.Heal: result.Recovery += Recover(member, amount); break;
                    case GearEffect.Leech: result.Leech += amount; break;
                    case GearEffect.Cleanse:
                        if (state.Cleanse(amount) > 0) result.Notes.Add(member.Name + " cleanses an ailment.");
                        break;
                    case GearEffect.Drain: result.Drain += amount; break;
                    case GearEffect.Mastery: result.Mastery[effect.Status] = result.Mastery.GetValueOrDefault(effect.Status) + amount; break;
                    case GearEffect.ArmorPierce: result.ArmorPierce += amount; break;
                    case GearEffect.FlurryPower: if (result.Hits > 1) result.Power += amount; break;
                    case GearEffect.FlurryPressure: if (result.Hits > 1) result.Pressure += amount; break;
                    case GearEffect.Riposte: result.Riposte += amount; break;
                    case GearEffect.SecondaryFocus:
                        foreach (var secondary in run.Active.Skip(1).Where(x => x != member && x.Health > 0))
                            RestoreFocus(secondary, amount);
                        result.Notes.Add("Secondary characters gain focus.");
                        break;
                    case GearEffect.LastStand:
                        if (member.Health * 2 <= member.MaxHealth()) result.Power += amount;
                        break;
                    case GearEffect.LastWard:
                        if (member.Health * 2 <= member.MaxHealth()) state.Barrier = Math.Min(24, state.Barrier + amount);
                        break;
                    case GearEffect.BurningSkillPower:
                        if (enemy.State.Strength(CombatStatus.Burn) > 0) result.Power += amount + member.Stats().magic / 2;
                        break;
                    case GearEffect.BurnCascade: result.CascadePower += amount; break;
                    case GearEffect.StealTurn: result.CanSteal = result.StartedHasted; break;
                    case GearEffect.DelayBurning: result.DelayBurning = true; break;
                    case GearEffect.AfterFoes:
                        if (FoesHaveActed) result.Power += amount;
                        break;
                    case GearEffect.CancelWard: result.CancelWard += amount; break;
                    case GearEffect.AdvanceOnBreak: AdvanceSecondary(member, result); break;
                    case GearEffect.OverflowWard: result.OverflowWard += amount; break;
                    case GearEffect.LeechWard: result.LeechWard += amount; break;
                    case GearEffect.GuardCounter:
                        guardCounters[member] = guardCounters.GetValueOrDefault(member) + amount;
                        result.Notes.Add(member.Name + " readies a counter.");
                        break;
                    case GearEffect.Intercept:
                        if (interceptors.Add(member)) result.Notes.Add(member.Name + " readies an interception.");
                        break;
                    case GearEffect.CashWard: result.CashWard += amount; break;
                    case GearEffect.RecoveryPower:
                        if (Recovering(enemy)) result.Power += amount;
                        break;
                    case GearEffect.FollowPower: result.FollowPower += amount; break;
                    case GearEffect.RelayExtra: result.RelayExtra += amount; break;
                    case GearEffect.PairWard: result.PairWard += amount; break;
                    case GearEffect.RedirectWard: result.RedirectWard += amount; break;
                    case GearEffect.ChargePower: result.ChargePower += amount; break;
                    case GearEffect.TrapPressure: result.TrapPressure += amount; break;
                    case GearEffect.EchoFocus: result.EchoFocus += amount; break;
                    case GearEffect.BankWard: result.BankWard += amount; break;
                }
            }
        }

        public bool TargetsAlly(PartyMember member, SkillDefinition skill) => EchoProfile(member, skill)?.healing > 0;

        private PartyMember HealingRecipient(Turn turn) => turn.Patient?.Health > 0 ? turn.Patient :
            run.Active.Where(x => x.Health > 0)
            .OrderBy(x => x.Health / (float)x.MaxHealth()).First();

        private int Recover(PartyMember member, int amount)
        {
            if (member.Health <= 0) return 0;
            int restored = Math.Min(member.MaxHealth() - member.Health, member.Has("hollow") ? amount / 4 : amount);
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
                int before = Focus(member);
                RestoreFocus(member, 1);
                var protection = new GearResolution();
                ApplyGear(member, GearTrigger.Guard, protection);
                target = member;
                impact = new BattleImpact(MotionPose.Guard, "ward", healed: member, recovery: protection.Recovery);
                return member.Name + (Focus(member) > before ? " guards and restores focus." : " guards.") + Notes(protection);
            }
            var enemy = turn.Target.Health > 0 ? turn.Target : Enemies.First(x => x.Health > 0);
            target = enemy;
            var foe = enemy.Definition;
            var stats = member.Stats();
            var command = turn.Order == Order.Skill && CanUse(member, turn.Skill) ? turn.Skill : null;
            var skill = EchoProfile(member, command);
            bool replaying = skill != command;
            var type = skill?.Type ?? member.AttackType;
            int power = Math.Max(1, (skill?.Resource == CombatResource.HP ? member.MaxHealth()
                : type == DamageType.Magic ? stats.magic : stats.melee) - state.Strength(CombatStatus.Weaken));
            int hits = skill?.hits ?? 0;
            var weaponHits = new List<(DamageType Type, int Bonus)>(2);
            int weakened = state.Strength(CombatStatus.Weaken);
            PartyMember healed = null;
            int recovered = 0;
            if (skill != null)
            {
                Pay(member, command.Resource, command.cost);
            }
            else
            {
                int accuracy = stats.accuracy;
                foreach (var weaponType in member.Weapons.Select(weapon => weapon.WeaponType).DefaultIfEmpty(DamageType.Melee))
                {
                    if (random.Next(100) >= Mathf.Clamp(80 + accuracy - foe.evasion, 55, 98)) continue;
                    weaponHits.Add((weaponType, random.Next(-1, 3)));
                }
                hits = weaponHits.Count;
            }
            if (hits == 0)
            {
                impact = new BattleImpact(MotionPose.Attack, "miss");
                return member.Name + " misses " + foe.name + ".";
            }
            var gear = new GearResolution { Hits = hits, StartedHasted = state.Strength(CombatStatus.Haste) > 0 };
            if (skill?.healing > 0)
            {
                ApplyGear(member, GearTrigger.Skill, gear);
                healed = HealingRecipient(turn);
                target = healed;
                int amount = skill.HealAmount(power, member.Scaling(skill));
                recovered = Recover(healed, amount);
                run.journey.healing += recovered;
                int excess = (healed.Has("hollow") ? amount / 4 : amount) - recovered;
                GrantWard(healed, Math.Min(gear.OverflowWard, excess), gear);
                if (member.Character.id == "healer" && member.BondActive && excess > 0)
                    foreach (var ally in run.Active)
                        if (ally.Health > 0 && ally != healed) GrantWard(ally, Math.Min(6, excess), gear);
                if (skill.status == "Resolve" && state.Apply(CombatStatus.Resolve, skill.strength, skill.rounds, Round))
                    gear.Notes.Add(member.Name + " gains Resolve.");
                ResolveDelayedStrike(member, command, skill, enemy, gear);
                impact = new BattleImpact(MotionPose.Skill, "heal", healed: healed, recovery: recovered, hits: 0);
                string castName = replaying ? $"{command.name} ({skill.name})" : skill.name;
                return $"{member.Name} uses {castName} to heal {healed.Name} for {recovered} HP." + Notes(gear);
            }
            int initialBurn = enemy.State.Strength(CombatStatus.Burn);
            ApplyGear(member, GearTrigger.Strike, gear, enemy);
            ApplyGear(member, skill != null ? GearTrigger.Skill : GearTrigger.Attack, gear, enemy);
            if (skill?.guard == true)
            {
                guarded.Add(member);
                ApplyGear(member, GearTrigger.Guard, gear);
            }
            var element = command?.Element ?? ElementTactic.None;
            int elementalSetup = PrepareElementStrike(element, enemy, gear);
            bool cashBreak = PrepareBreakStrike(command?.Break ?? BreakTactic.None, enemy, gear);
            PrepareTeamStrike(member, command, enemy, gear);
            ApplyBankedPower(member, gear);
            if (command?.Tactic == TurnTactic.ActLast && FoesHaveActed)
            {
                gear.Power += 8;
                gear.Notes.Add("The final strike gains 8 power.");
            }
            stats.damagePercent += 10 * bloodPayments.GetValueOrDefault(member);
            int multiplier = member.Has("lonely") ? 3 : 1;
            if (type == DamageType.Melee && member.Has("glass")) multiplier *= 3;
            if (skill != null)
            {
                if (member.Has("hollow")) multiplier *= 2;
                if (type == DamageType.Magic && member.Has("devil")) multiplier *= 2;
                if (skill.name == "Blood Nail" && member.Has("bottomless")) hits += Math.Max(0, member.BonusHealth / 20);
                if (skill.status == "Burn" || initialBurn > 0)
                {
                    int cast = fireCasts[member] = fireCasts.GetValueOrDefault(member) + 1;
                    if (member.Has("second_sun") && cast % 3 == 0) multiplier *= 2;
                }
            }
            int rawDamage, damage;
            if (skill != null)
            {
                rawDamage = DamageRules.Scale(power, member.Scaling(skill) * hits, skill.power + gear.Power, stats.damagePercent);
                rawDamage *= multiplier;
                if (Enraged(enemy) && foe.specialPattern == "oath" && previousOrders.TryGetValue(member, out var last) &&
                    last.Skill == command && !enemy.State.Broken)
                {
                    rawDamage = Math.Max(1, rawDamage / 2);
                    gear.Notes.Add("Mirror stance halved the repeat.");
                }
                if (replaying) rawDamage = Math.Max(1, rawDamage * 70 / 100);
                damage = MitigateStrike(enemy, rawDamage, type, skill.pierce, gear.ArmorPierce);
            }
            else
            {
                rawDamage = damage = 0;
                for (int strike = 0; strike < weaponHits.Count; strike++)
                {
                    var hit = weaponHits[strike];
                    int weaponPower = Math.Max(1, (hit.Type == DamageType.Magic ? stats.magic : stats.melee) - weakened);
                    int rawStrike = DamageRules.Scale(weaponPower, RewardDefinition.AttackScaling, hit.Bonus + (strike == 0 ? gear.Power : 0), stats.damagePercent);
                    rawStrike *= member.Has("lonely") ? 3 : 1;
                    if (hit.Type == DamageType.Melee && member.Has("glass")) rawStrike *= 3;
                    rawDamage += rawStrike;
                    damage += MitigateStrike(enemy, rawStrike, hit.Type, false, gear.ArmorPierce);
                }
            }
            bool critical = random.Next(100) < Mathf.Clamp(stats.crit, 0, 50);
            if (critical)
            {
                damage += (damage + 1) / 2;
                ApplyGear(member, GearTrigger.Critical, gear, enemy);
            }
            if (enemy.State.Broken) damage += (damage + 2) / 3;
            damage = Math.Min(enemy.Health, enemy.State.Absorb(damage));
            enemy.Health -= damage;
            if (skill != null && Enum.TryParse(skill.status, out CombatStatus condition))
            {
                bool harmful = CombatState.IsHarmful(condition);
                if ((!harmful || enemy.Health > 0) &&
                    (harmful ? enemy.State : state).Apply(condition, skill.strength + gear.Mastery.GetValueOrDefault(condition), skill.rounds, Round))
                    gear.Notes.Add(condition + (harmful ? " applied." : " gained."));
            }
            foreach (var status in gear.Inflict)
                if (enemy.Health > 0 && enemy.State.Apply(status.Status, status.amount + gear.Mastery.GetValueOrDefault(status.Status), status.rounds, Round))
                    gear.Notes.Add(status.Status + " applied.");
            ResolveTurnTactic(member, command, enemy, gear);
            if (cashBreak) SpendBreak(member, enemy, gear);
            else ApplyPressure(member, enemy, (skill?.BreakDamage ?? 1) + gear.Pressure, gear);
            if (gear.Drain > 0 && enemy.Health > 0)
                enemy.State.Apply(CombatStatus.Weaken, gear.Drain, 1, Round);
            // Starter gear opens a second target without duplicating status, theft or kill triggers.
            int cleave = skill?.name switch
            {
                "Low Cut" when member.Has("break_axe") => 60,
                "Dusk Step" when gear.StartedHasted && member.Has("tempo_blade") => 75,
                "Blood Nail" when member.Has("marrow_vest") => 45,
                _ => 0
            };
            int splashDamage = skill != null && (skill.extraTargets > 0 || cleave > 0) ?
                ResolveSplash(member, skill, enemy, rawDamage, gear, command.Break == BreakTactic.Sweep, cleave) : 0;
            splashDamage += ResolveElementStrike(element, elementalSetup, enemy, rawDamage, gear);
            if (member.Has("phoenix_form") && skill?.status == "Burn")
                initialBurn = Math.Max(initialBurn, skill.strength + gear.Mastery.GetValueOrDefault(CombatStatus.Burn));
            if (enemy.Health == 0 && initialBurn > 0 && gear.CascadePower > 0)
                splashDamage += IgniteCascade(enemy, rawDamage, initialBurn, gear);
            splashDamage += ResolveRelics(member, enemy, command, initialBurn, damage, replaying, gear);
            ResolveTeamStrike(member, command, enemy, gear);
            ResolveDelayedStrike(member, command, skill, enemy, gear);
            int lifeSteal = Mathf.FloorToInt((damage + splashDamage) * Mathf.Clamp(stats.lifeSteal, 0, 45) / 100f);
            if (skill?.name == "Blood Nail" && enemy.Health == 0 && !replaying) lifeSteal += 6;
            if (skill?.name == "Blood Nail" && member.Has("knight_form")) lifeSteal += damage * 15 / 100;
            int stolen = Recover(member, Math.Min(damage + splashDamage, gear.Leech) + lifeSteal);
            gear.Recovery += stolen;
            if (gear.LeechWard > 0 && stolen > 0)
            {
                var ally = run.Active.Where(candidate => candidate != member && candidate.Health > 0)
                    .OrderByDescending(Threatened).ThenBy(candidate => candidate.Health / (float)candidate.MaxHealth()).FirstOrDefault();
                if (ally != null) GrantWard(ally, Math.Min(gear.LeechWard, stolen), gear);
            }
            if (gear.Recovery > 0)
            {
                healed = member;
                recovered = gear.Recovery;
            }
            string effect = skill?.effect ?? (type == DamageType.Magic ? "pierce" : "slash");
            impact = new BattleImpact(skill != null ? MotionPose.Skill : MotionPose.Attack, effect, damage, healed, recovered, hits: hits,
                chainTargets: gear.ChainTargets?.ToArray(), stoleTurn: gear.StoleTurn, critical: critical, breaks: gear.Breaks,
                sound: skill?.Element switch
                {
                    ElementTactic.ChainMarked => "Lightning",
                    ElementTactic.DetonatePoison => "Poison",
                    ElementTactic.SpreadBurn => "Burn",
                    ElementTactic.Shatter => "Chill",
                    _ => skill?.status
                });
            string action = command != null ? " uses " + command.name + (replaying ? " (" + skill.name + ")" : "") + " for "
                : hits == 2 ? " strikes twice for " : " hits for ";
            var damageTypes = weaponHits.Select(hit => hit.Type).Distinct().ToArray();
            string damageKind = damageTypes.Length > 1 ? "mixed" : damageTypes.DefaultIfEmpty(type).First().ToString().ToLowerInvariant();
            string result = member.Name + action + damage + (critical ? " critical " : " ") + damageKind + " damage to " + foe.name + ".";
            if (recovered > 0) result += " " + healed.Name + " recovers " + recovered + " HP.";
            return result + Notes(gear);
        }

        private static int MitigateStrike(EnemySlot enemy, int raw, DamageType type, bool pierce, int extraPierce)
        {
            int armor = type == DamageType.Magic ? enemy.Armor / 2 : enemy.Armor;
            return DamageRules.Mitigate(raw, pierce ? 0 : Math.Max(0, armor - extraPierce)) + enemy.State.Strength(CombatStatus.Exposed);
        }

        private int ResolveSplash(PartyMember member, SkillDefinition skill, EnemySlot primary, int power, GearResolution gear, bool sweep, int cleave)
        {
            int index = Array.IndexOf(Enemies, primary);
            var nearby = Enemies.Where(x => x != primary && x.Health > 0)
                .OrderBy(x => Math.Abs(Array.IndexOf(Enemies, x) - index)).Take(cleave > 0 ? 1 : skill.extraTargets);
            int damage = 0, count = 0;
            foreach (var enemy in nearby)
            {
                int hit = Math.Min(enemy.Health, enemy.State.Absorb(MitigateStrike(enemy, power * (cleave > 0 ? cleave : skill.splash) / 100,
                    skill.Type, skill.pierce, gear.ArmorPierce)));
                enemy.Health -= hit;
                damage += hit;
                count++;
                if (enemy.Health > 0 && skill.spreadStatus && Enum.TryParse(skill.status, out CombatStatus status) &&
                    CombatState.IsHarmful(status))
                    enemy.State.Apply(status, Math.Max(1, (skill.strength + gear.Mastery.GetValueOrDefault(status)) / 2), skill.rounds, Round);
                if (sweep)
                    ApplyPressure(member, enemy, Math.Max(1, (skill.BreakDamage + gear.Pressure) / 2), gear);
            }
            if (count > 0) gear.Notes.Add("Splash hits " + count + " for " + damage + " total.");
            return damage;
        }

        public (Order Order, EnemySlot Target, SkillDefinition Skill) AutoOrder(PartyMember member)
        {
            var target = Enemies.Where(enemy => enemy.Health > 0)
                .OrderByDescending(enemy => enemy.State.Broken).ThenBy(enemy => enemy.Health).First();
            if (Threatened(member) || member.MaxFocus > 0 && Focus(member) == 0 && member.Health * 3 < member.MaxHealth())
                return (Order.Guard, null, null);
            bool needsHeal = run.Active.Any(ally => ally.Health > 0 && ally.Health * 5 < ally.MaxHealth() * 3);
            var stats = member.Stats();
            if (member.Has("flashover"))
            {
                var lit = Enemies.Where(foe => foe.Health > 0 && foe.State.Strength(CombatStatus.Burn) > 0)
                    .OrderBy(foe => foe.Health).FirstOrDefault();
                if (lit != null) target = lit;
                else
                {
                    var spark = member.Skills.FirstOrDefault(option => option.status == "Burn" && CanUse(member, option));
                    if (spark != null) return (Order.Skill, target, spark);
                }
            }
            if (member.Has("tempo_blade") && states[member].Strength(CombatStatus.Haste) > 0)
            {
                var delay = member.Skills.FirstOrDefault(option => option.Tactic == TurnTactic.Delay && CanUse(member, option));
                var victim = Enemies.Where(foe => foe.Health > 0 && !Broken(foe) && CanActBefore(member, foe))
                    .OrderByDescending(foe => foe.Health).FirstOrDefault();
                if (delay != null && victim != null) return (Order.Skill, victim, delay);
            }
            if (needsHeal)
            {
                var heal = member.Skills.Where(option => CanUse(member, option) && TargetsAlly(member, option))
                    .OrderByDescending(option => EchoProfile(member, option).healing).FirstOrDefault();
                if (heal != null) return (Order.Skill, target, heal);
            }
            var skill = member.Skills.Where(option => CanUse(member, option) && !TargetsAlly(member, option))
                .OrderByDescending(option => DamageRules.Scale(option.Resource == CombatResource.HP ? member.MaxHealth()
                    : option.Type == DamageType.Magic ? stats.magic : stats.melee,
                    member.Scaling(option) * option.hits, option.power, stats.damagePercent) + option.pressure * 2 +
                    (Enemies.Count(enemy => enemy.Health > 0) > 2 ? option.splash / 8 : 0) -
                    option.cost * 2).FirstOrDefault();
            return skill == null ? (Order.Attack, target, null) : (Order.Skill, target, skill);
        }

        private string ResolveEnemy(EnemySlot enemy, out object target, out BattleImpact impact)
        {
            string trap = SpringTrap(enemy, out int trapDamage);
            if (enemy.Health <= 0)
            {
                target = enemy;
                impact = new BattleImpact(MotionPose.Hit, "omen", trapDamage);
                return trap.TrimEnd();
            }
            if (SkipBroken(enemy, enemy.Definition.name, enemy.State, out target, out string skipped, out impact))
            {
                recoveringFoes.Add(enemy);
                impact = new BattleImpact(MotionPose.Hit, "omen", trapDamage);
                return trap + skipped;
            }
            var definition = enemy.Definition;
            var survivors = run.Active.Where(x => x.Health > 0).ToArray();
            var marked = OriginalSpecialTarget(enemy);
            var interceptor = marked != null ? FindInterceptor(marked, interceptors) : null;
            var member = interceptor ?? marked ?? survivors[random.Next(survivors.Length)];
            target = member;
            var state = states[member];
            bool special = SpecialThisRound(enemy);
            string pattern = special ? definition.specialPattern : null;
            var stats = member.Stats();
            if (!special && stats.dodge > 0 && random.Next(100) < Mathf.Clamp(stats.dodge, 0, 40))
            {
                var counter = new GearResolution();
                ApplyGear(member, GearTrigger.Dodge, counter);
                int returned = CounterStrike(enemy, counter.Riposte);
                impact = new BattleImpact(MotionPose.Attack, "miss", counterDamage: returned);
                return trap + member.Name + " dodges " + definition.attack + "." +
                    (returned > 0 ? " Counter for " + returned + "." : "") + Notes(counter);
            }
            bool magic = special && definition.specialDamage != "Melee";
            bool fury = Enraged(enemy);
            int specialPower = pattern switch
            {
                "oath" => 16 + run.Wave,
                "eclipse" => 7 + run.Wave,
                _ => boss ? 10 + run.Wave : Math.Max(2, 5 - Enemies.Length / 2)
            };
            int raw = Math.Max(1, enemy.Power + (special ? specialPower : 0) + (fury ? 4 + run.Wave : 0) - enemy.State.Strength(CombatStatus.Weaken));
            if (fury && definition.specialPattern == "eclipse") raw += Math.Min(15, Round * 2);
            int damage = DamageRules.Mitigate(raw, magic ? stats.armor / 2 : stats.armor) + state.Strength(CombatStatus.Exposed);
            bool blocked = guarded.Contains(member);
            if (blocked) damage = Mathf.Max(1, damage / 4);
            damage = Math.Min(member.Health, state.Absorb(damage));
            member.Health -= damage;
            var gear = new GearResolution();
            if (interceptor != null)
            {
                interceptors.Remove(interceptor);
                gear.Notes.Add(interceptor.Name + " shields " + marked.Name + " from the special.");
            }
            if (damage > 0 && member.Health > 0)
                ApplyGear(member, GearTrigger.Damaged, gear);
            if (fury && !blocked && definition.specialPattern == "roots")
            {
                focus[member] = Math.Max(0, focus[member] - 1);
                gear.Notes.Add("Roots drain Focus.");
            }
            if (special && !blocked)
            {
                switch (definition.specialEffect)
                {
                    case "Ward":
                        enemy.State.Barrier = Math.Max(enemy.State.Barrier, pattern == "oath" ? 14 : 7);
                        if (pattern == "oath") gear.Notes.Add("The Gatekeeper raises 14 Ward.");
                        break;
                    case "Drain": focus[member] = Mathf.Max(0, focus[member] - 1); break;
                    case "Renew": enemy.Health = Mathf.Min(enemy.MaxHealth, enemy.Health + 12); break;
                }
                if (member.Health > 0 && Enum.TryParse(definition.specialStatus, out CombatStatus status))
                {
                    int strength = status switch { CombatStatus.Chill => 5, CombatStatus.Exposed => 5, _ => 4 };
                    bool applied = state.Apply(status, strength + (fury ? 2 : 0), definition.statusRounds, Round);
                    gear.Notes.Add(applied ? member.Name + " suffers " + status + "." : member.Name + " resists " + status + ".");
                }
            }
            int retaliation = 0;
            if (blocked && member.Health > 0 && guardCounters.Remove(member, out int counterPower))
            {
                retaliation = CounterStrike(enemy, counterPower);
                if (retaliation > 0) gear.Notes.Add(member.Name + " counters for " + retaliation + ".");
            }
            var affected = pattern == null ? null : new List<PartyMember> { member };
            foreach (var ally in special ? SecondarySpecialTargets(enemy, member) : Enumerable.Empty<PartyMember>())
            {
                if (enemy.Health <= 0) break;
                affected?.Add(ally);
                var collateral = states[ally];
                bool guards = guarded.Contains(ally);
                int force = DamageRules.Mitigate(raw * (pattern == "eclipse" ? 3 : 2) / 5, ally.Defense() / 2);
                int dealt = Math.Min(ally.Health, collateral.Absorb(guards ? Math.Max(1, force / 4) : force));
                ally.Health -= dealt;
                if (dealt > 0 && ally.Health > 0)
                {
                    var reaction = new GearResolution();
                    ApplyGear(ally, GearTrigger.Damaged, reaction);
                    gear.Notes.AddRange(reaction.Notes);
                    if (!guards && pattern == "eclipse" && collateral.Apply(CombatStatus.Burn, 3, 2, Round))
                        gear.Notes.Add(ally.Name + " burns.");
                }
            }
            impact = new BattleImpact(special ? MotionPose.Skill : MotionPose.Attack,
                pattern ?? (blocked || damage == 0 ? "ward" : special ? "omen" : "claw"), damage, member, gear.Recovery,
                retaliation, affected: affected?.ToArray());
            return trap + (special ? definition.special : definition.attack) + " hits " + member.Name + " for " + damage +
                (magic ? " magic." : " melee.") + Notes(gear);
        }

        private static string Notes(GearResolution gear) => gear.Notes.Count == 0 ? "" : " " + string.Join(" ", gear.Notes);
    }
}
