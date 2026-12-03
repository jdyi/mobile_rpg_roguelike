using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Glasswake
{
    [Serializable]
    public sealed class RewardDefinition
    {
        public string id, name, category, family, art, detail, slot, skill;
        public string wornArt;
        public GearEffectDefinition[] effects;
        public int tier, health, power, armor, price, speed, accuracy;
        public bool fixedPose;
        public bool Recruit => category == "Recruit";
        public string WornArt => string.IsNullOrEmpty(wornArt) ? art : wornArt;
    }

    [Serializable]
    public sealed class FoeDefinition
    {
        public string name, art, arrival, attack, special, specialEffect, specialStatus;
        public int health, power, armor, xp, gold, specialEvery, speed, evasion, stability, statusRounds;
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public string region, mapArt, arenaArt;
        public int encounterSize, entryX, entryY;
        public FoeDefinition[] encounters;
        public FoeDefinition boss;
    }

    [Serializable]
    public sealed class RunCatalog
    {
        public float waveSeconds;
        public RewardDefinition starter;
        public RewardDefinition[] rewards;
        public WaveDefinition[] waves;

        public static RunCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("Glasswake/Catalog");
            if (asset == null)
                throw new InvalidOperationException("The Glasswake catalog is missing.");
            var catalog = JsonUtility.FromJson<RunCatalog>(asset.text);
            catalog.Validate();
            return catalog;
        }

        private void Validate()
        {
            if (waveSeconds <= 0 || starter == null || !starter.Recruit ||
                waves == null || waves.Length == 0 || rewards == null)
                throw new InvalidOperationException("Configure the starter, rewards, and timed waves in the catalog.");
            var all = rewards.Append(starter).ToArray();
            if (all.Any(x => x == null || string.IsNullOrWhiteSpace(x.id) || x.tier < 1 || x.tier > 5 ||
                (x.category != "Recruit" && x.category != "Equipment") ||
                (!x.Recruit && x.slot != "Blade" && x.slot != "Ward" && x.slot != "Sigil")) ||
                all.Select(x => x.id).Distinct().Count() != all.Length ||
                rewards.Count(x => x.Recruit) < 4 || rewards.Count(x => !x.Recruit) < 4)
                throw new InvalidOperationException("Provide at least four distinct entries per reward category and valid tiers and equipment slots.");
            if (waves.Any(w => w == null || w.boss == null || w.boss.health <= 0 ||
                w.encounters == null || w.encounters.Length == 0 || w.encounters.Any(e => e == null || e.health <= 0)))
                throw new InvalidOperationException("Every wave needs a boss and at least one regular encounter.");
            foreach (var entry in all)
                foreach (var effect in entry.effects ?? Array.Empty<GearEffectDefinition>())
                    effect.Validate(entry.id);
            foreach (var foe in waves.SelectMany(w => w.encounters.Append(w.boss)))
                if (!string.IsNullOrEmpty(foe.specialStatus) &&
                    (!Enum.TryParse(foe.specialStatus, out CombatStatus status) || !CombatState.IsHarmful(status) || foe.statusRounds <= 0))
                    throw new InvalidOperationException("Invalid special status for " + foe.name);
        }
    }

    public sealed class PartyMember
    {
        public readonly RewardDefinition Character;
        public readonly Dictionary<string, RewardDefinition> Gear = new();
        public int Rank { get; internal set; } = 1;
        public int Health { get; internal set; }
        public int MaxHealth(int level) => 36 + (level - 1) * 5 + Character.health + Gear.Values.Sum(x => x.health);
        public int Attack(int level) => 8 + level + Character.power + Rank - 1 + Gear.Values.Sum(x => x.power);
        public int Defense(int level) => (level - 1) / 3 + Character.armor + Gear.Values.Sum(x => x.armor);
        public int Speed(int level) => (Character.speed > 0 ? Character.speed : 8) + (level - 1) / 2;
        public int Accuracy(int level) => (Character.accuracy > 0 ? Character.accuracy : 14) + 2 * (level - 1);
        public string Name => Character.name.Split(',')[0];

        public PartyMember(RewardDefinition character, int level)
        {
            Character = character;
            Health = MaxHealth(level);
        }
    }

    public sealed class Expedition
    {
        public const int PartyLimit = 4;
        public readonly RunCatalog Catalog;
        public readonly List<PartyMember> Members = new();
        public readonly List<PartyMember> Active = new();
        public readonly HashSet<RewardDefinition> OwnedEquipment = new();
        public PartyMember Ren => Active[0];
        public int Wave, Gold, Experience;
        public int Level { get; private set; } = 1;
        public int NextLevel => 12 + (Level - 1) * 7;
        public WaveDefinition CurrentWave => Catalog.waves[Wave];

        public Expedition(RunCatalog catalog)
        {
            Catalog = catalog;
            Active.Add(new PartyMember(catalog.starter, Level));
            Members.Add(Ren);
        }

        public PartyMember Find(RewardDefinition recruit) => Members.Find(member => member.Character == recruit);

        public string Apply(RewardDefinition reward, PartyMember recipient = null)
        {
            if (reward.Recruit)
            {
                var member = Find(reward);
                if (member != null)
                {
                    member.Rank++;
                    return member.Name + " reached rank " + member.Rank + ".";
                }
                member = new PartyMember(reward, Level);
                Members.Add(member);
                if (Active.Count < PartyLimit)
                {
                    Active.Add(member);
                    return member.Name + " joined the party.";
                }
                return member.Name + " joined the reserves.";
            }

            if (!OwnedEquipment.Add(reward))
            {
                int salvage = Mathf.Max(1, reward.price / 2);
                Gold += salvage;
                return "Duplicate sold for " + salvage + " gold.";
            }
            var wearer = recipient ?? Ren;
            int previousMaximum = wearer.MaxHealth(Level);
            Equip(reward, wearer);
            if (wearer.Health > 0)
                wearer.Health += Mathf.Max(0, wearer.MaxHealth(Level) - previousMaximum);
            return wearer.Name + " equipped " + reward.name + ".";
        }

        public bool SetFormation(int position, PartyMember member)
        {
            if (position < 1 || position > Active.Count || position >= PartyLimit || !Members.Contains(member))
                return false;
            int previous = Active.IndexOf(member);
            if (previous == 0 || previous == position) return false;
            if (position == Active.Count)
            {
                if (previous >= 0) return false;
                Active.Add(member);
            }
            else
            {
                if (previous >= 0) Active[previous] = Active[position];
                Active[position] = member;
            }
            return true;
        }

        public void Equip(RewardDefinition reward, PartyMember wearer)
        {
            if (!OwnedEquipment.Contains(reward) || !Members.Contains(wearer)) return;
            foreach (var member in Members)
            {
                if (member.Gear.TryGetValue(reward.slot, out var current) && current == reward)
                    member.Gear.Remove(reward.slot);
                member.Health = Mathf.Min(member.Health, member.MaxHealth(Level));
            }
            wearer.Gear[reward.slot] = reward;
            wearer.Health = Mathf.Min(wearer.Health, wearer.MaxHealth(Level));
        }

        public int Award(IEnumerable<FoeDefinition> foes, bool boss)
        {
            foreach (var foe in foes)
            {
                Experience += foe.xp;
                Gold += foe.gold;
            }
            int previousLevel = Level;
            while (Experience >= NextLevel)
            {
                Experience -= NextLevel;
                Level++;
            }
            foreach (var member in Members)
            {
                int restore = 8 + (Level - previousLevel) * 5;
                member.Health = boss ? member.MaxHealth(Level) : Mathf.Min(member.MaxHealth(Level), member.Health + restore);
            }
            return Level - previousLevel;
        }
    }

    public static class RewardDraft
    {
        public static RewardDefinition[] RollEquipment(Expedition run, System.Random random, int stage)
        {
            var stock = run.Catalog.rewards.Where(x => !x.Recruit && !run.OwnedEquipment.Contains(x)).ToList();
            var offers = new List<RewardDefinition>(4);
            while (offers.Count < 4 && stock.Count > 0)
            {
                int tier = RollTier(stage, random.NextDouble());
                var eligible = stock.Where(x => x.tier <= tier).ToArray();
                int availableTier = eligible.Length > 0 ? eligible.Max(x => x.tier) : stock.Min(x => x.tier);
                var pool = stock.Where(x => x.tier == availableTier).ToArray();
                var gear = pool[random.Next(pool.Length)];
                offers.Add(gear);
                stock.Remove(gear);
            }
            return offers.ToArray();
        }

        public static RewardDefinition[] Roll(Expedition run, System.Random random, int stage)
        {
            var offers = new List<RewardDefinition>(4);
            for (int i = 0; i < 4; i++)
            {
                bool recruit = IsRecruit(stage, i, random.NextDouble());
                int tier = RollTier(stage, random.NextDouble());
                var candidates = run.Catalog.rewards.Where(x => x.Recruit == recruit && !offers.Contains(x)).ToList();
                var pool = candidates.Where(x => x.tier <= tier).ToList();
                int availableTier = pool.Count > 0 ? pool.Max(x => x.tier) : candidates.Min(x => x.tier);
                pool = candidates.Where(x => x.tier == availableTier).ToList();
                if (!recruit)
                {
                    var unowned = pool.Where(x => !run.OwnedEquipment.Contains(x)).ToList();
                    if (unowned.Count > 0) pool = unowned;
                }
                double familyRoll = random.NextDouble();
                if (recruit && familyRoll < ClassCutoff(stage))
                {
                    var matching = pool.Where(x => familyRoll < .20
                        ? run.Find(x) != null
                        : run.Members.Any(y => y.Character.family == x.family)).ToList();
                    if (matching.Count > 0)
                        pool = matching;
                }
                offers.Add(pool[random.Next(pool.Count)]);
            }
            for (int i = offers.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (offers[i], offers[other]) = (offers[other], offers[i]);
            }
            return offers.ToArray();
        }

        public static bool IsRecruit(int stage, int slot, double roll)
        {
            if (stage <= 2)
                return slot < 2;
            return (stage <= 5 && slot == 0) || roll < .35;
        }

        public static double ClassCutoff(int stage) => .35 + Math.Max(0, 6 - stage) * .03;

        public static int RollTier(int stage, double roll)
        {
            if (roll < Math.Clamp((stage - 5) * .009, 0, .065)) return 5;
            if (roll < Math.Min(.24, .035 + (stage - 1) * .017)) return 4;
            if (roll < Math.Min(.46, .10 + (stage - 1) * .032)) return 3;
            if (roll < Math.Min(.75, .28 + (stage - 1) * .05)) return 2;
            return 1;
        }
    }
}
