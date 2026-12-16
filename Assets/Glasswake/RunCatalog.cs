using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Glasswake
{
    [Serializable]
    public sealed class RewardDefinition
    {
        public string id, name, category, family, art, detail, slot, skill;
        public string gearFamily, wornArt, build, unlock, requirement, openingLesson;
        public GearEffectDefinition[] effects;
        public BuildStats stats, aura, secondary, bond;
        public int rosterOrder;
        public string affinity;
        public string BondEffect => id switch
        {
            "lancer" => "Breaking a foe gives the party 4 Ward.",
            "healer" => "Excess healing grants other allies up to 6 Ward.",
            "mira" => "Traps gain 3 power per point of Poison.",
            _ => ""
        };
        public SkillDefinition teaches, signature;
        [NonSerialized] public RewardDefinition OpeningLesson;
        public int tier, health, power, armor, price, speed, accuracy, mana, unlockCount, unlockRuns;
        public bool fusionOnly, exclusive, cursed;
        public bool extendedStrike, portraitIdle, fixedPose, sourcePose, directionalSourcePose, noFocus;
        public int headgearDrop;
        public bool Recruit => category == "Recruit";
        public bool Equipment => category == "Equipment";
        public bool Lesson => category == "Skill";
        public bool Relic => Equipment && slot == "Relic";
        public bool Item => Equipment && slot is ("Sigil" or "Relic");
        public bool Weapon => Equipment && slot == "Blade";
        public string BodyPart => id switch
        {
            "iron_grip" or "focus_brace" or "dodge_wrap" => "Arms",
            "rally_sash" or "reserve_buckle" => "Waist",
            "woven_slippers" => "Feet",
            "marrow_vest" or "padded_vest" or "bloodward" or "desperate_ward" => "Body",
            _ => "Off hand"
        };
        public string SlotLabel => Weapon ? WeaponType + " weapon" : Item ? "Item" : "Equipment · " + BodyPart;
        public DamageType WeaponType => WornArt == "wand" ? DamageType.Magic : DamageType.Melee;
        public int ShopPrice => price > 0 || !Lesson ? price : tier switch { 1 => 10, 2 => 18, 3 => 27, 4 => 37, _ => 48 };
        public string WornArt => string.IsNullOrEmpty(wornArt) ? art : wornArt;
        public BuildStats Modifiers => stats + new BuildStats { health = health, melee = power, armor = armor };
        public const int AttackScaling = 60;
        public string WeaponScaling => $"Stronger with {WeaponType}";
        public string StatLine
        {
            get
            {
                if (!Relic) return Modifiers.Changes("");
                string changes = aura.Changes("");
                return changes.Length == 0 ? "" : "Party  " + changes;
            }
        }
        public string ItemSummary => string.Join("  ·  ", new[] { Weapon ? WeaponScaling : null, StatLine, detail }
            .Where(part => !string.IsNullOrEmpty(part)));
        public string ActivationText => string.Join("  ·  ", (effects ?? Array.Empty<GearEffectDefinition>())
            .Where(effect => effect.cost > 0).Select(effect => $"{effect.Trigger} costs {effect.cost} {effect.Resource}"));

        internal RosterMilestone UnlockMilestone => Enum.Parse<RosterMilestone>(unlock);
    }

    [Serializable]
    public sealed class BuildGuide
    {
        public string id, name, family, plan, skills, lesson, starterGear, followUpLesson, fusionResult;
        public string[] ingredients;
        public bool Fusion => !string.IsNullOrEmpty(fusionResult);
    }

    [Serializable]
    public sealed class FoeDefinition
    {
        public string name, art, arrival, attack, special, specialEffect, specialStatus, specialDamage;
        public string specialPattern;
        public int health, power, armor, xp, gold, specialEvery, speed, evasion, stability, statusRounds;
        public bool sourcePose;

        public FoeDefinition AsMimic()
        {
            var copy = (FoeDefinition)MemberwiseClone();
            copy.name = "Mimic " + name;
            copy.health += health / 2;
            copy.attack = "Snap";
            copy.speed += 3;
            return copy;
        }
    }

    [Serializable]
    public sealed class FieldEncounter
    {
        public int x, y;
        public FoeDefinition foe;
        public Vector2 Position => RegionMap.CellCenter(x, y);
    }

    [Serializable]
    public sealed class HouseSite
    {
        public string name;
        public int x, y;
        public bool lessons;
        public Vector2 Door => RegionMap.CellCenter(x, y + 2);
        public Vector2 Foot => new(Door.x, Door.y - 6);
    }

    [Serializable]
    public sealed class SupplySite
    {
        public int x, y, mana, health;
        public float appearsAt;
        public Vector2 Position => RegionMap.CellCenter(x, y);
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public string region, mapArt, arenaArt, bossMusic, fieldMusic;
        public string[] terrainArenas;
        public int encounterSize, entryX, entryY;
        public FoeDefinition[] encounters;
        public FoeDefinition boss, alternate;
        public FieldEncounter[] specials;
        public HouseSite[] houses;
        public SupplySite[] supplies;

        public string ArenaFor(EncounterTerrain terrain) => terrainArenas != null && (int)terrain < terrainArenas.Length &&
            !string.IsNullOrEmpty(terrainArenas[(int)terrain]) ? terrainArenas[(int)terrain] : arenaArt;
    }

    [Serializable]
    public sealed class RunCatalog
    {
        public float waveSeconds;
        public RewardDefinition starter;
        public RewardDefinition[] rewards;
        public BuildGuide[] builds;
        public WaveDefinition[] waves;
        public static readonly string[] BuildFamilies = { "Elements", "Survival", "Initiative", "Break", "Party coordination", "Delayed effects" };
        public IEnumerable<RewardDefinition> Leaders => rewards.Where(entry => entry.Recruit && !string.IsNullOrEmpty(entry.unlock))
            .OrderBy(entry => entry.rosterOrder).Prepend(starter);
        public IEnumerable<RewardDefinition> AllRewards => rewards.Append(starter);
        public BuildGuide FindBuild(string id) => Array.Find(builds, guide => guide.id == id);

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
                (!x.Recruit && !x.Equipment && !x.Lesson) ||
                (x.Equipment && x.slot is not ("Blade" or "Ward" or "Sigil" or "Relic")) ||
                (x.Lesson && x.teaches == null)) ||
                all.Select(x => x.id).Distinct().Count() != all.Length ||
                rewards.Count(x => x.Recruit && x.tier == 1) < 4 || rewards.Count(x => x.Equipment && x.tier == 1) < 4)
                throw new InvalidOperationException("Provide at least four distinct entries per reward category and valid tiers and equipment slots.");
            if (builds == null || builds.Length < 24 || BuildFamilies.Any(family => !builds.Any(build => build?.family == family)) ||
                builds.Any(x => x == null || string.IsNullOrWhiteSpace(x.id) || !BuildFamilies.Contains(x.family) ||
                string.IsNullOrWhiteSpace(x.plan) ||
                x.Fusion && (x.ingredients == null || x.ingredients.Length != 3 || x.ingredients.Distinct().Count() != 3 ||
                    !x.ingredients.All(id => rewards.Any(item => item.Recruit && !item.fusionOnly && item.id == id)) ||
                    !rewards.Any(item => item.fusionOnly && item.id == x.fusionResult)) ||
                !x.Fusion && (rewards.Count(item => item.Equipment && item.build == x.id) < 2 ||
                rewards.Where(item => item.Equipment && item.build == x.id).Select(item => item.slot).Distinct().Count() < 2) ||
                !string.IsNullOrEmpty(x.lesson) && !rewards.Any(item => item.Lesson && item.id == x.lesson) ||
                !string.IsNullOrEmpty(x.followUpLesson) && (x.followUpLesson == x.lesson ||
                    !rewards.Any(item => item.Lesson && item.id == x.followUpLesson)) ||
                !string.IsNullOrEmpty(x.starterGear) && !rewards.Any(item => item.Equipment && item.id == x.starterGear &&
                    item.build == x.id && item.tier <= 2)) ||
                builds.Select(x => x.id).Distinct().Count() != builds.Length ||
                rewards.Any(x => x.Equipment && !string.IsNullOrEmpty(x.build) && (x.tier == 1 || FindBuild(x.build) == null)) ||
                rewards.Any(x => x.Equipment && x.tier == 1 && x.effects?.Length > 0))
                throw new InvalidOperationException("Each build needs two compatible pieces of specialist equipment. Common gear grants stats only.");
            if (waves.Any(w => w == null || w.boss == null || w.boss.health <= 0 || w.encounterSize < 1 ||
                w.encounters == null || w.encounters.Length == 0 || w.encounters.Any(e => e == null || e.health <= 0) ||
                w.specials == null || w.specials.Any(e => e == null || e.foe == null || e.foe.health <= 0) ||
                w.houses == null || w.houses.Any(h => h == null || string.IsNullOrWhiteSpace(h.name))))
                throw new InvalidOperationException("Every wave needs a gate boss and valid regular encounters, field encounters, and houses.");
            if (!Leaders.Select(x => x.rosterOrder).SequenceEqual(Enumerable.Range(0, Leaders.Count())) ||
                Leaders.Skip(1).Any(x => FindBuild(x.affinity) == null))
                throw new InvalidOperationException("Each locked leader needs a unique position and a valid build.");
            foreach (var entry in all)
            {
                if (entry.Recruit && (entry.mana < 0 || entry.noFocus && entry.mana < 2))
                    throw new InvalidOperationException("Invalid resource pools for " + entry.id);
                if (!string.IsNullOrEmpty(entry.unlock) && (!entry.Recruit || entry.unlockRuns < 2 ||
                    entry.unlockCount < 1 || string.IsNullOrWhiteSpace(entry.requirement) ||
                    !Enum.IsDefined(typeof(RosterMilestone), entry.unlock)))
                    throw new InvalidOperationException("Invalid character unlock for " + entry.id);
                if (string.IsNullOrEmpty(entry.signature?.name)) entry.signature = null;
                if (entry.signature != null)
                {
                    entry.signature.Validate(entry.id);
                    if (!entry.Recruit || !new PartyMember(entry, 1).Supports(entry.signature.Resource, entry.signature.cost))
                        throw new InvalidOperationException("Unsupported signature resource for " + entry.id);
                }
                if (entry.Lesson) entry.teaches.Validate(entry.id);
                if (!string.IsNullOrEmpty(entry.openingLesson))
                {
                    entry.OpeningLesson = rewards.FirstOrDefault(lesson => lesson.Lesson && lesson.id == entry.openingLesson);
                    if (!entry.Recruit || entry.OpeningLesson == null ||
                        !new PartyMember(entry, 1).Supports(entry.OpeningLesson.teaches.Resource, entry.OpeningLesson.teaches.cost))
                        throw new InvalidOperationException("Unsupported opening lesson for " + entry.id);
                }
                foreach (var effect in entry.effects ?? Array.Empty<GearEffectDefinition>())
                    effect.Validate(entry.id);
            }
            foreach (var wave in waves)
            {
                wave.supplies ??= Array.Empty<SupplySite>();
                if (wave.supplies.Any(site => site == null || site.mana < 0 || site.health < 0 || (site.mana > 0) == (site.health > 0)) ||
                    wave.supplies.Select(site => (site.x, site.y)).Distinct().Count() != wave.supplies.Length)
                    throw new InvalidOperationException("Invalid trail supplies for " + wave.region);
            }
            foreach (var foe in waves.SelectMany(w => w.encounters.Concat(w.specials.Select(e => e.foe)).Append(w.boss)))
                if (!string.IsNullOrEmpty(foe.specialStatus) &&
                    (!Enum.TryParse(foe.specialStatus, out CombatStatus status) || !CombatState.IsHarmful(status) || foe.statusRounds <= 0))
                    throw new InvalidOperationException("Invalid special status for " + foe.name);
        }
    }

    public sealed class PartyMember
    {
        public readonly RewardDefinition Character;
        public readonly Dictionary<string, RewardDefinition> Gear = new();
        public readonly List<RewardDefinition> Lessons = new();
        public readonly SkillDefinition BaseSkill;
        private readonly Expedition expedition;
        public int Rank { get; internal set; } = 1;
        public int Level { get; private set; }
        public int Experience { get; internal set; }
        public int NextLevel => 12 + (Level - 1) * 7;
        public int Health { get; internal set; }
        public int Mana { get; internal set; }
        public bool Automatic;
        public bool Has(string id) => Gear.ContainsKey("Item:" + id) || Gear.Values.Any(item => item.id == id);
        internal int BonusHealth => inherited.health + Gear.Values.Sum(item => item.Modifiers.health);
        internal void Upgrade(SkillDefinition skill) => bonusRanks[skill.name] = bonusRanks.GetValueOrDefault(skill.name) + 1;
        internal BuildStats inherited;
        // Preview the combined hit before the target's defense and situational effects.
        private int BaseDamage(SkillDefinition skill, int coefficient)
        {
            int power = skill.Resource == CombatResource.HP ? MaxHealth() : Power(skill.Type);
            return DamageRules.Scale(power, coefficient * skill.hits, skill.power, Stats().damagePercent);
        }

        private int NextScaling(SkillDefinition skill) =>
            Mathf.RoundToInt(skill.scaling * (1 + .2f * SkillRank(skill)));

        public string SkillPreview(SkillDefinition skill, bool learning = false)
        {
            if (skill.Delayed == DelayedTactic.Echo) return $"Repeat last skill   {skill.CostText}";
            int scale = learning ? NextScaling(skill) : Scaling(skill);
            if (skill.healing > 0) return $"Heal up to {skill.HealAmount(Power(skill.Type), scale)} HP   {skill.CostText}";
            return $"{BaseDamage(skill, scale)} base damage   {skill.CostText}";
        }

        public string SkillEffect(SkillDefinition skill, string text)
        {
            if (skill.healing <= 0) return text;
            return "Heal one ally." + (skill.status == "Resolve" ? " You gain Resolve." : "");
        }

        public string LessonEffect(RewardDefinition lesson)
        {
            var skill = lesson.teaches;
            if (skill.Delayed == DelayedTactic.Echo) return lesson.detail;
            int scaling = NextScaling(skill);
            if (skill.healing > 0)
                return $"Heals the chosen ally for up to {skill.healing} HP plus {scaling}% of your Magic." +
                    (skill.status == "Resolve" ? " You gain Resolve." : "");
            string amount = $"{scaling * skill.hits}% of your {skill.ScalingStat}";
            if (skill.power > 0) amount += $" plus {skill.power}";
            string hit = skill.hits > 1 ? $"Hits {skill.hits} times for {amount} in total." : $"Deals {amount} as damage.";
            return (hit + " " + lesson.detail).TrimEnd();
        }

        public string UpgradePreview(SkillDefinition skill)
        {
            if (SkillRank(skill) == 0 || skill.Delayed == DelayedTactic.Echo) return SkillPreview(skill, true);
            if (skill.healing > 0)
            {
                int magic = Power(skill.Type);
                return $"Healing {skill.HealAmount(magic, Scaling(skill))} to {skill.HealAmount(magic, NextScaling(skill))} HP";
            }
            return $"Base damage {BaseDamage(skill, Scaling(skill))} to {BaseDamage(skill, NextScaling(skill))}";
        }
        internal int extraMana, extraFocus;
        internal readonly Dictionary<string, int> bonusRanks = new();
        public int SkillRank(SkillDefinition skill) => Skills.Any(known => known.name == skill.name) ? 1 + bonusRanks.GetValueOrDefault(skill.name) : 0;
        public int Scaling(SkillDefinition skill) => Mathf.RoundToInt(skill.scaling * (1 + .2f * bonusRanks.GetValueOrDefault(skill.name)));
        public int MaxMana => Character.mana + extraMana;
        public int MaxFocus => (Character.noFocus ? 0 : 3) + extraFocus;
        public bool Supports(CombatResource resource, int cost) => resource switch
        {
            CombatResource.Mana => MaxMana >= cost,
            CombatResource.Focus => MaxFocus >= cost,
            _ => true
        };
        internal BuildStats BaseStats()
        {
            return inherited + Character.Modifiers + new BuildStats
            {
                health = 36 + (Level - 1) * 5, melee = 8 + Level + Rank - 1, magic = 6 + Level + Rank - 1,
                armor = (Level - 1) / 3, speed = (Character.speed > 0 ? Character.speed : 8) + (Level - 1) / 2,
                accuracy = (Character.accuracy > 0 ? Character.accuracy : 14) + 2 * (Level - 1), crit = 5
            };
        }
        public bool BondActive => !string.IsNullOrEmpty(Character.affinity) &&
            Gear.Values.Any(item => item.build == Character.affinity);
        public BuildStats Stats()
        {
            var stats = BaseStats();
            if (Character.fusionOnly)
            {
                stats.melee = stats.melee * 2 / 3;
                stats.magic = stats.magic * 2 / 3;
                stats.armor = stats.armor * 2 / 3;
                stats.speed = stats.speed * 2 / 3;
            }
            foreach (var item in Gear.Values) stats += item.Modifiers;
            if (expedition == null) return stats;
            foreach (var weapon in Weapons)
            {
                int bonus = expedition.journey.tempered.Count(id => id == weapon.id) * 5;
                if (weapon.WeaponType == DamageType.Magic) stats.magic += bonus;
                else stats.melee += bonus;
            }
            if (BondActive) stats += Character.bond;
            stats += expedition.RelicStats;
            if (expedition.IsSecondary(this)) stats += expedition.SecondaryStats;
            if (Has("glass")) stats.armor = 0;
            return stats;
        }
        public int MaxHealth() => Mathf.Max(1, Stats().health);
        public int Attack() => Stats().melee;
        public int Power(DamageType type) => type == DamageType.Magic ? Stats().magic : Attack();
        public int Defense() => Stats().armor;
        public int Speed() => Stats().speed;
        public int Accuracy() => Stats().accuracy;

        internal void GainExperience(int amount)
        {
            Experience += amount;
            while (Experience >= NextLevel)
            {
                Experience -= NextLevel;
                Level++;
            }
        }
        public IEnumerable<SkillDefinition> Skills
        {
            get
            {
                yield return BaseSkill;
                if (Character.OpeningLesson != null) yield return Character.OpeningLesson.teaches;
                foreach (var lesson in Lessons) yield return lesson.teaches;
            }
        }
        public bool CanLearn(RewardDefinition lesson) => lesson.Lesson && Supports(lesson.teaches.Resource, lesson.teaches.cost);
        public bool CanEquip(RewardDefinition reward) => reward.Equipment &&
            (reward.id != "lonely" || expedition != null && expedition.Members.Count <= 2 && (expedition.Active.Count == 0 || expedition.Leader == this)) &&
            (reward.effects?.All(effect => Supports(effect.Resource, effect.cost)) ?? true);
        public IEnumerable<RewardDefinition> Weapons => Gear.Where(entry => entry.Value.Weapon)
            .OrderBy(entry => entry.Key).Select(entry => entry.Value);
        public DamageType AttackType => Weapons.FirstOrDefault()?.WeaponType ?? DamageType.Melee;
        public string EquipKey(RewardDefinition reward)
        {
            if (reward.Item) return "Item:" + reward.id;
            if (!reward.Weapon) return "Equipment:" + reward.BodyPart;
            if (Gear.TryGetValue("Blade", out var first) && first != reward && Gear.GetValueOrDefault("Blade2") != reward)
                return "Blade2";
            return Gear.GetValueOrDefault("Blade2") == reward ? "Blade2" : "Blade";
        }
        public RewardDefinition ReplacedBy(RewardDefinition reward) => Gear.GetValueOrDefault(EquipKey(reward));
        public string Name => Character.name.Split(',')[0];

        public PartyMember(RewardDefinition character, int level, Expedition expedition = null)
        {
            Character = character;
            Level = level;
            this.expedition = expedition;
            BaseSkill = character.signature ?? SkillDefinition.Base(character.skill);
            if (character.signature == null && character.noFocus)
            {
                BaseSkill.resource = "Mana";
                BaseSkill.cost = 2;
            }
            Health = MaxHealth();
            Mana = MaxMana;
        }
    }

    public sealed class Expedition
    {
        public const int PartyLimit = 4;
        public const int FormationLimit = 8;
        public readonly RunCatalog Catalog;
        public readonly List<PartyMember> Members = new();
        public readonly List<PartyMember> Active = new();
        public readonly HashSet<RewardDefinition> OwnedEquipment = new();
        public readonly HashSet<RewardDefinition> StoredLessons = new();
        private readonly List<FoeDefinition> encounterBag = new();
        private readonly IReadOnlyCollection<string> unlocked;
        internal string Id { get; private set; } = Guid.NewGuid().ToString("N");
        internal string[] EarnedLeaders = Array.Empty<string>();
        private int encounterWave = -1;
        private int openingWins;
        public PartyMember Leader => Active[0];
        public PartyMember Ren => Leader;
        public BuildGuide TrackedBuild { get; set; }
        public int Wave, Gold;
        internal Journey journey = new();
        public int Capacity => Leader.Has("lonely") ? 2 : PartyLimit;
        public FoeDefinition Gate => journey.alternate ? CurrentWave.alternate : CurrentWave.boss;
        public void CheckEvolutions(Action<string, PartyMember> grant)
        {
            foreach (var member in Active)
            {
                if (member.Gear.Values.Count(item => item.build == "fire") >= 3) grant("phoenix_form", member);
                if (member.Gear.Values.Count(item => item.build == "blood_nail_path") >= 2 &&
                    member.SkillRank(Entry("blood_nail").teaches) >= 3) grant("knight_form", member);
                journey.recordHp = Math.Max(journey.recordHp, member.MaxHealth());
            }
            if (Active.SelectMany(member => member.Gear.Values).Count(item => item.Modifiers.magic > 0) >= 3)
                grant("star_form", Active.OrderByDescending(member => member.Stats().magic).First());
        }

        internal RewardDefinition Entry(string id) => Catalog.rewards.Single(item => item.id == id);
        public int BattlesWon { get; private set; }
        public WaveDefinition CurrentWave => Catalog.waves[Wave];
        public int OpeningFightsLeft => Wave == 0 ? Math.Max(0, 2 - openingWins) : 0;
        public int Pressure(float remaining) => Mathf.FloorToInt((Catalog.waveSeconds - Mathf.Clamp(remaining, 0, Catalog.waveSeconds)) / 30);
        public int FoeLevel(int pressure)
        {
            int expectedLevel = 4 + Wave * 4 + pressure / 2;
            int overleveled = Mathf.Max(0, Leader.Level - expectedLevel);
            return 1 + Wave + pressure + (overleveled + 1) / 2;
        }

        public FoeDefinition[] RollEncounter(System.Random random, int pressure)
        {
            int sizeLimit = Math.Min(FormationLimit, Active.Count * 2);
            int max = Math.Clamp(CurrentWave.encounterSize + Active.Count - 2 + Wave + pressure / 2, 1, sizeLimit);
            if (OpeningFightsLeft > 0) max = Math.Min(max, openingWins + 1);
            int count = random.Next(Math.Max(1, max - 2), max + 1);
            if (encounterWave != Wave)
            {
                encounterBag.Clear();
                encounterWave = Wave;
            }
            var foes = new FoeDefinition[count];
            for (int i = 0; i < count; i++)
            {
                if (encounterBag.Count == 0) encounterBag.AddRange(CurrentWave.encounters);
                int choice = random.Next(encounterBag.Count);
                foes[i] = encounterBag[choice];
                encounterBag.RemoveAt(choice);
            }
            return foes;
        }
        public BuildStats RelicStats
        {
            get
            {
                BuildStats stats = default;
                foreach (var relic in Active.SelectMany(member => member.Gear.Values).Where(gear => gear.Relic))
                    stats += relic.aura;
                return stats;
            }
        }
        public int Luck => Mathf.RoundToInt((float)Active.Average(member => member.Stats().luck));
        public BuildStats SecondaryStats
        {
            get
            {
                BuildStats stats = default;
                foreach (var relic in Active.SelectMany(member => member.Gear.Values).Where(gear => gear.Relic))
                    stats += relic.secondary;
                return stats;
            }
        }
        public bool IsSecondary(PartyMember member) => Active.IndexOf(member) > 0;

        public Expedition(RunCatalog catalog, RewardDefinition leader = null, IReadOnlyCollection<string> unlocked = null)
        {
            Catalog = catalog;
            this.unlocked = new HashSet<string>(unlocked ?? Array.Empty<string>());
            leader ??= catalog.starter;
            if (!catalog.Leaders.Contains(leader) || leader != catalog.starter && !this.unlocked.Contains(leader.id))
                throw new InvalidOperationException("This character is unavailable as a leader.");
            Active.Add(new PartyMember(leader, 1, this));
            Members.Add(Leader);
        }

        public bool CanRecruit(RewardDefinition reward) => reward.Recruit && !reward.fusionOnly && Find(reward) == null &&
            (reward == Catalog.starter || string.IsNullOrEmpty(reward.unlock) || unlocked.Contains(reward.id));

        internal ExpeditionData Capture() => new()
        {
            wave = Wave, gold = Gold, battlesWon = BattlesWon, journey = journey,
            openingWins = openingWins, trackedBuild = TrackedBuild?.id, hasManaBalances = true, hasMemberProgress = true,
            id = Id, earnedLeaders = EarnedLeaders, recruitUnlocks = unlocked.ToArray(),
            members = Members.Select(member => new MemberData
            {
                character = member.Character.id, health = member.Health, rank = member.Rank, mana = member.Mana,
                level = member.Level, experience = member.Experience, inherited = member.inherited,
                automatic = member.Automatic, extraMana = member.extraMana, extraFocus = member.extraFocus,
                skillRanks = member.bonusRanks.Select(pair => new SavedSkillRank { skill = pair.Key, bonus = pair.Value }).ToArray(),
                gear = member.Gear.OrderBy(entry => entry.Key).Select(entry => entry.Value.id).ToArray(),
                lessons = member.Lessons.Select(item => item.id).ToArray()
            }).ToArray(),
            formation = Active.Select(member => member.Character.id).ToArray(),
            equipment = OwnedEquipment.Select(item => item.id).ToArray(),
            storedLessons = StoredLessons.Select(item => item.id).ToArray(),
            encounterBag = encounterWave == Wave ? encounterBag.Select(foe => foe.name).ToArray() : Array.Empty<string>()
        };

        internal static Expedition Restore(RunCatalog catalog, ExpeditionData data, IReadOnlyCollection<string> unlocked = null)
        {
            if (data == null || data.wave < 0 || data.wave >= catalog.waves.Length || !data.hasMemberProgress && data.level < 1 ||
                data.members == null || data.members.Length is < 1 or > PartyLimit || data.formation == null ||
                data.formation.Length != data.members.Length || !catalog.Leaders.Any(leader => leader.id == data.formation[0]))
                throw new InvalidDataException("The expedition checkpoint has an invalid level or party.");

            var rewards = catalog.AllRewards.ToDictionary(item => item.id);
            var run = new Expedition(catalog, unlocked: string.IsNullOrEmpty(data.id) ? unlocked : data.recruitUnlocks)
            {
                Wave = data.wave, Gold = data.gold, journey = data.journey ?? new Journey(),
                BattlesWon = data.battlesWon, openingWins = data.openingWins, encounterWave = data.wave,
                TrackedBuild = catalog.FindBuild(data.trackedBuild), EarnedLeaders = data.earnedLeaders ?? Array.Empty<string>()
            };
            run.journey.tempered ??= new List<string>();
            run.journey.discoveries ??= new List<string>();
            if (!string.IsNullOrEmpty(data.id)) run.Id = data.id;
            run.Active.Clear();
            run.Members.Clear();
            run.OwnedEquipment.UnionWith(data.equipment.Select(id => rewards[id]));
            run.StoredLessons.UnionWith(data.storedLessons.Select(id => rewards[id]));
            run.encounterBag.AddRange(data.encounterBag.Select(name => run.CurrentWave.encounters.Single(foe => foe.name == name)));

            var party = new Dictionary<string, PartyMember>();
            foreach (var saved in data.members)
            {
                int level = data.hasMemberProgress ? saved.level : data.level;
                if (level < 1) throw new InvalidDataException("A character in the checkpoint has an invalid level.");
                var member = new PartyMember(rewards[saved.character], level, run) { Rank = saved.rank, Health = saved.health, inherited = saved.inherited, Automatic = saved.automatic, extraMana = saved.extraMana, extraFocus = saved.extraFocus };
                member.Experience = Math.Clamp(data.hasMemberProgress ? saved.experience : data.experience, 0, member.NextLevel - 1);
                if (data.hasManaBalances) member.Mana = Math.Clamp(saved.mana, 0, member.MaxMana);
                foreach (var item in saved.gear.Select(id => rewards[id]).Where(member.CanEquip))
                    member.Gear[member.EquipKey(item)] = item;
                foreach (var lesson in saved.lessons.Select(id => rewards[id]))
                {
                    if (member.CanLearn(lesson)) member.Lessons.Add(lesson);
                    else if (!member.Skills.Contains(lesson.teaches)) run.StoredLessons.Add(lesson);
                }
                foreach (var rank in saved.skillRanks ?? Array.Empty<SavedSkillRank>())
                    member.bonusRanks[rank.skill] = rank.bonus;
                party.Add(saved.character, member);
                run.Members.Add(member);
            }
            if (data.formation.Distinct().Count() != party.Count)
                throw new InvalidDataException("The expedition checkpoint has duplicate party positions.");
            run.Active.AddRange(data.formation.Select(id => party[id]));
            run.ClampHealth();
            return run;
        }

        private BuildGuide SlimeRecipe => Catalog.FindBuild("slime_fusion");
        internal RewardDefinition FusionReward => Catalog.rewards.Single(entry => entry.id == SlimeRecipe.fusionResult);
        internal int FusionLevel => Active.Where(member => SlimeRecipe.ingredients.Contains(member.Character.id)).Max(member => member.Level);
        public bool CanFuseSlimes => !Active.Any(member => member.Character.fusionOnly) &&
            SlimeRecipe.ingredients.All(id => Active.Any(member => member.Character.id == id && member.Level >= 10));

        public PartyMember FuseSlimes()
        {
            if (!CanFuseSlimes) return null;
            var donors = Active.Where(member => SlimeRecipe.ingredients.Contains(member.Character.id)).ToArray();
            int slot = Active.IndexOf(donors[0]);
            var rainbow = new PartyMember(FusionReward, FusionLevel, this);
            rainbow.inherited = donors.Aggregate(default(BuildStats), (sum, member) => sum + member.BaseStats()) - rainbow.BaseStats();
            rainbow.extraMana = donors.Sum(member => member.MaxMana) - rainbow.MaxMana;
            rainbow.extraFocus = donors.Sum(member => member.MaxFocus) - rainbow.MaxFocus;
            rainbow.Experience = donors.Where(member => member.Level == rainbow.Level).Max(member => member.Experience);
            foreach (var lesson in donors.SelectMany(member => member.Lessons).Distinct())
            {
                if (rainbow.SkillRank(lesson.teaches) == 0) rainbow.Lessons.Add(lesson);
                rainbow.bonusRanks[lesson.teaches.name] = donors.Max(member => member.SkillRank(lesson.teaches)) - 1;
            }
            foreach (var group in donors.SelectMany(member => member.Gear.Values).GroupBy(item => item.Weapon ? "Blade" : rainbow.EquipKey(item)))
            {
                var best = group.OrderByDescending(item => item.tier).ThenByDescending(item => item.ShopPrice)
                    .ThenByDescending(item => Math.Max(item.Modifiers.melee, item.Modifiers.magic)).ThenBy(item => item.id, StringComparer.Ordinal).First();
                rainbow.Gear[group.Key] = best;
            }
            Active.RemoveAll(donors.Contains);
            Members.RemoveAll(donors.Contains);
            Active.Insert(slot, rainbow);
            Members.Add(rainbow);
            rainbow.Health = Math.Min(rainbow.MaxHealth(), donors.Sum(member => member.Health));
            rainbow.Mana = donors.Sum(member => member.Mana);
            ClampHealth();
            return rainbow;
        }

        public PartyMember Find(RewardDefinition recruit) => Members.Find(member => member.Character == recruit);

        public bool CanAcquire(RewardDefinition reward) => reward.Equipment ? !OwnedEquipment.Contains(reward) :
            reward.Lesson && !StoredLessons.Contains(reward) && Active.Any(member => member.CanLearn(reward));

        public bool Acquire(RewardDefinition reward)
        {
            if (!CanAcquire(reward)) return false;
            return reward.Lesson ? StoredLessons.Add(reward) : OwnedEquipment.Add(reward);
        }

        public bool Teach(RewardDefinition reward, PartyMember member)
        {
            if (!Active.Contains(member) || !member.CanLearn(reward) || !StoredLessons.Remove(reward)) return false;
            if (member.SkillRank(reward.teaches) > 0)
                member.Upgrade(reward.teaches);
            else member.Lessons.Add(reward);
            return true;
        }

        public string Apply(RewardDefinition reward, PartyMember recipient = null)
        {
            var wearer = recipient != null && Members.Contains(recipient) ? recipient : Ren;
            if (reward.Lesson)
            {
                if (!wearer.CanLearn(reward)) return wearer.Name + " cannot use " + reward.name + ".";
                Acquire(reward);
                if (!Teach(reward, wearer)) return reward.name + " could not be taught.";
                return wearer.Name + " gained " + reward.name + " rank " + wearer.SkillRank(reward.teaches) + ".";
            }
            if (reward.Recruit)
            {
                if (!CanRecruit(reward)) return reward.name + " is unavailable.";
                if (Active.Count >= Capacity) return "Choose a secondary character to replace.";
                var member = new PartyMember(reward, Leader.Level, this);
                Members.Add(member);
                Active.Add(member);
                member.Health = member.MaxHealth();
                return member.Name + " joined as a secondary character.";
            }

            if (!OwnedEquipment.Add(reward))
            {
                int salvage = Mathf.Max(1, reward.price / 2);
                Gold += salvage;
                return "Duplicate sold for " + salvage + " gold.";
            }
            return Equip(reward, wearer) ? wearer.Name + " equipped " + reward.name + "."
                : reward.name + " stored in the pack.";
        }

        public PartyMember ReplaceRecruit(RewardDefinition reward, PartyMember leaving)
        {
            if (!CanRecruit(reward) || Find(reward) != null || !IsSecondary(leaving) || Active.Count != Capacity) return null;
            var incoming = new PartyMember(reward, Leader.Level, this);
            int slot = Active.IndexOf(leaving);
            Active[slot] = incoming;
            Members[Members.IndexOf(leaving)] = incoming;
            incoming.Health = incoming.MaxHealth();
            ClampHealth();
            return incoming;
        }

        public bool SetFormation(int position, PartyMember member)
        {
            if (position < 1 || position >= Active.Count || !IsSecondary(member))
                return false;
            int previous = Active.IndexOf(member);
            if (previous == position) return false;
            (Active[previous], Active[position]) = (Active[position], Active[previous]);
            ClampHealth();
            return true;
        }

        public bool Equip(RewardDefinition reward, PartyMember wearer, RewardDefinition replaceWeapon = null)
        {
            if (!OwnedEquipment.Contains(reward) || !Members.Contains(wearer) || !wearer.CanEquip(reward)) return false;
            if (replaceWeapon != null && (!reward.Weapon || !wearer.Weapons.Contains(replaceWeapon))) return false;
            string slot = wearer.EquipKey(replaceWeapon ?? reward);
            foreach (var member in Members)
            {
                string equipped = member.Gear.FirstOrDefault(pair => pair.Value == reward).Key;
                if (equipped != null) member.Gear.Remove(equipped);
            }
            wearer.Gear[slot] = reward;
            ClampHealth();
            return true;
        }

        public bool Unequip(RewardDefinition reward, PartyMember wearer)
        {
            if (!Members.Contains(wearer) || wearer.ReplacedBy(reward) != reward) return false;
            wearer.Gear.Remove(wearer.EquipKey(reward));
            ClampHealth();
            return true;
        }

        private void ClampHealth()
        {
            foreach (var member in Members) member.Health = Mathf.Min(member.Health, member.MaxHealth());
        }

        public void Award(IEnumerable<FoeDefinition> foes, bool boss) => Award(foes, boss, out _, out _);

        public bool NeedsRest => Active.Any(member => member.Health < member.MaxHealth() || member.Mana < member.MaxMana);

        public void Rest()
        {
            foreach (var member in Active)
            {
                member.Health = member.MaxHealth();
                member.Mana = member.MaxMana;
            }
        }

        public bool UseSupplies(SupplySite site) => UseSupplies(site, out _, out _);

        public bool UseSupplies(SupplySite site, out int healthRestored, out int manaRestored)
        {
            healthRestored = manaRestored = 0;
            foreach (var member in Active.Where(member => member.Health > 0))
            {
                int health = Math.Min(member.MaxHealth() - member.Health, site.health);
                int mana = Math.Min(member.MaxMana - member.Mana, site.mana);
                member.Health += health;
                member.Mana += mana;
                healthRestored += health;
                manaRestored += mana;
            }
            return healthRestored > 0 || manaRestored > 0;
        }

        public void Award(IEnumerable<FoeDefinition> foes, bool boss, out int gainedXp, out int gainedGold)
        {
            gainedXp = gainedGold = 0;
            int count = 0;
            foreach (var foe in foes)
            {
                count++;
                gainedXp += foe.xp;
                gainedGold += foe.gold;
            }
            if (count > 0) BattlesWon++;
            if (count > 0 && !boss && OpeningFightsLeft > 0) openingWins++;
            if (count > 1 && !boss) gainedXp = gainedXp * (count + 3) / (2 * count + 2);
            Gold += gainedGold;
            foreach (var member in Active) member.GainExperience(gainedXp);
        }
    }

    public static class RewardDraft
    {
        public static int RefreshCost(int wave, int paidRefreshes)
        {
            int number = wave + 1;
            int increase = Math.Max(1, number * 2 / 5);
            return number * 3 / 4 + (paidRefreshes + 1) * increase;
        }

        public static RewardDefinition[] RollEquipment(Expedition run, System.Random random, int stage,
            IReadOnlyCollection<RewardDefinition> previous = null) => RollSupplies(run, random, stage, previous, lessons: false);

        public static RewardDefinition[] RollLessons(Expedition run, System.Random random, int stage,
            IReadOnlyCollection<RewardDefinition> previous = null) => RollSupplies(run, random, stage, previous, lessons: true);

        private static RewardDefinition[] RollSupplies(Expedition run, System.Random random, int stage,
            IReadOnlyCollection<RewardDefinition> previous, bool lessons)
        {
            int cap = TierCap(stage, run.Wave);
            var stock = run.Catalog.rewards.Where(x => !x.exclusive && x.tier <= cap && run.CanAcquire(x) && (lessons ? x.Lesson : x.Equipment) &&
                (previous == null || !previous.Contains(x))).ToList();
            var offers = new List<RewardDefinition>(4);
            var tracked = lessons ? TrackedLesson(run, stock) : TrackedGear(run, stock, random);
            if (tracked != null)
            {
                offers.Add(tracked);
                stock.Remove(tracked);
            }
            while (offers.Count < 4 && stock.Count > 0)
            {
                int tier = RollTier(stage, random.NextDouble(), run.Luck, run.Wave);
                var eligible = stock.Where(x => x.tier <= tier).ToArray();
                int availableTier = eligible.Length > 0 ? eligible.Max(x => x.tier) : stock.Min(x => x.tier);
                var pool = stock.Where(x => x.tier == availableTier).ToArray();
                var supply = pool[random.Next(pool.Length)];
                offers.Add(supply);
                stock.Remove(supply);
            }
            return offers.ToArray();
        }

        public static string Pairing(Expedition run, RewardDefinition reward)
        {
            if (reward.Recruit || !run.CanAcquire(reward)) return null;
            foreach (var guide in run.Catalog.builds)
            {
                bool lesson = reward.id == guide.lesson || reward.id == guide.followUpLesson;
                if (!lesson && reward.build != guide.id) continue;
                foreach (var member in run.Active)
                {
                    if (lesson && member.CanLearn(reward))
                    {
                        var gear = member.Gear.Values.FirstOrDefault(item => item.build == guide.id);
                        if (gear != null) return gear.name;
                    }
                    if (reward.Equipment && member.CanEquip(reward))
                    {
                        var known = member.Lessons.Append(member.Character.OpeningLesson).FirstOrDefault(item =>
                            item != null && (item.id == guide.lesson || item.id == guide.followUpLesson));
                        if (known != null) return known.name;
                    }
                }
            }
            return null;
        }

        private static RewardDefinition BuildDiscovery(Expedition run, RewardDefinition[] available, System.Random random)
        {
            var options = available.Where(entry => Pairing(run, entry) != null).ToArray();
            if (options.Length == 0 && run.BattlesWon == 1)
            {
                // A fresh solo run can try the offered tactic in the very next fight.
                options = available.Where(entry => entry.Lesson && entry.tier == 1 &&
                    run.Catalog.builds.Any(guide => guide.lesson == entry.id) &&
                    entry.teaches.Team == TeamTactic.None && entry.teaches.Tactic != TurnTactic.AdvanceSecondary).ToArray();
            }
            return options.Length == 0 ? null : options[random.Next(options.Length)];
        }

        public static RewardDefinition[] Roll(Expedition run, System.Random random, int stage,
            IReadOnlyCollection<RewardDefinition> previous = null, bool elevated = false)
        {
            var offers = new List<RewardDefinition>(4);
            var available = run.Catalog.AllRewards.Where(entry => !entry.exclusive && entry.tier <= TierCap(stage, run.Wave) &&
                (!entry.Recruit || run.CanRecruit(entry)) &&
                (!entry.Lesson || run.CanAcquire(entry)) &&
                (previous == null || !previous.Contains(entry))).ToArray();
            var partner = run.TrackedBuild == null ? null : available.FirstOrDefault(entry =>
                entry.Recruit && entry.affinity == run.TrackedBuild.id);
            var trackedGear = TrackedGear(run, available, random);
            var trackedLesson = TrackedLesson(run, available);
            var ingredient = run.TrackedBuild?.Fusion == true && run.Capacity == Expedition.PartyLimit && !run.Active.Any(member => member.Character.id == run.TrackedBuild.fusionResult)
                ? available.FirstOrDefault(entry => run.TrackedBuild.ingredients.Contains(entry.id)) : null;
            var discovery = trackedLesson == null ? BuildDiscovery(run, available, random) : null;
            int luck = run.Luck;
            for (int i = 0; i < 4; i++)
            {
                if (i == 0 && partner != null && random.NextDouble() < (run.Active.Count < run.Capacity ? .6 : .22))
                {
                    offers.Add(partner);
                    continue;
                }
                if (i == 0 && ingredient != null)
                {
                    offers.Add(ingredient);
                    continue;
                }
                if (i == 2 && discovery != null && !offers.Contains(discovery))
                {
                    offers.Add(discovery);
                    continue;
                }
                if (i == 2 && trackedLesson != null && !offers.Contains(trackedLesson))
                {
                    offers.Add(trackedLesson);
                    continue;
                }
                if (i == 3 && elevated)
                {
                    var premium = available.Where(entry => entry.Equipment && entry.tier >= 2 &&
                        !run.OwnedEquipment.Contains(entry) && !offers.Contains(entry)).ToArray();
                    if (premium.Length > 0)
                    {
                        int best = premium.Max(x => x.tier);
                        var selection = premium.Where(x => x.tier == best).ToArray();
                        offers.Add(trackedGear != null && selection.Contains(trackedGear)
                            ? trackedGear : selection[random.Next(selection.Length)]);
                        continue;
                    }
                }
                if (i == 3 && trackedGear != null && !offers.Contains(trackedGear) &&
                    !offers.Any(x => x.Equipment && x.build == run.TrackedBuild.id && !run.OwnedEquipment.Contains(x)))
                {
                    offers.Add(trackedGear);
                    continue;
                }
                bool recruit = run.Active.Count == run.Capacity
                    ? !offers.Any(card => card.Recruit) && random.NextDouble() < .12
                    : IsRecruit(stage, i, random.NextDouble());
                int tier = RollTier(stage, random.NextDouble(), luck, run.Wave);
                var remaining = available.Where(entry => !offers.Contains(entry)).ToArray();
                bool lesson = !recruit && (i == 2 && stage <= 2 || random.NextDouble() < .27);
                var candidates = remaining.Where(entry => recruit ? entry.Recruit : lesson ? entry.Lesson && entry.tier <= tier : entry.Equipment).ToList();
                if (candidates.Count == 0) candidates = remaining.Where(entry => entry.Equipment).ToList();
                if (candidates.Count == 0) candidates = remaining.ToList();
                if (candidates.Count == 0) break;
                var pool = candidates.Where(x => x.tier <= tier).ToList();
                int availableTier = pool.Count > 0 ? pool.Max(x => x.tier) : candidates.Min(x => x.tier);
                pool = candidates.Where(x => x.tier == availableTier).ToList();
                if (pool[0].Equipment)
                {
                    var unowned = pool.Where(x => !run.OwnedEquipment.Contains(x)).ToList();
                    if (unowned.Count > 0) pool = unowned;
                }
                double familyRoll = random.NextDouble();
                if (recruit && familyRoll < ClassCutoff(stage))
                {
                    var matching = pool.Where(x => run.Members.Any(y => y.Character.family == x.family)).ToList();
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
            var cards = IncludeFusion(run, offers.ToArray());
            return EnsureUseful(run, cards, stage, random, previous);
        }

        internal static RewardDefinition[] EnsureUseful(Expedition run, RewardDefinition[] cards, int stage,
            System.Random random, IReadOnlyCollection<RewardDefinition> previous = null)
        {
            if (run.Active.Count == run.Capacity)
            {
                var useful = run.Catalog.rewards.Where(entry => !entry.exclusive && entry.tier <= TierCap(stage, run.Wave) &&
                    run.CanAcquire(entry) && !cards.Contains(entry) && (entry.Lesson || run.Active.Any(member => member.CanEquip(entry))))
                    .OrderByDescending(entry => previous == null || !previous.Contains(entry))
                    .ThenByDescending(entry => Pairing(run, entry) != null).ThenBy(_ => random.Next()).ToList();
                while (cards.Length < 4 && useful.Count > 0)
                {
                    cards = cards.Append(useful[0]).ToArray();
                    useful.RemoveAt(0);
                }
                int recruits = 0;
                for (int i = 0; i < cards.Length && useful.Count > 0; i++)
                {
                    if (cards[i].fusionOnly || cards[i].Recruit && ++recruits <= 1 || run.CanAcquire(cards[i]) && (cards[i].Lesson || run.Active.Any(member => member.CanEquip(cards[i])))) continue;
                    cards[i] = useful[0];
                    useful.RemoveAt(0);
                }
            }
            return cards;
        }

        internal static RewardDefinition[] IncludeFusion(Expedition run, RewardDefinition[] cards)
        {
            if (!run.CanFuseSlimes || cards.Contains(run.FusionReward)) return cards;
            return cards.Take(3).Append(run.FusionReward).ToArray();
        }

        private static RewardDefinition TrackedGear(Expedition run, IEnumerable<RewardDefinition> candidates, System.Random random)
        {
            if (run.TrackedBuild == null) return null;
            var matches = candidates.Where(x => x.Equipment && x.build == run.TrackedBuild.id &&
                !run.OwnedEquipment.Contains(x)).ToArray();
            var starter = Array.Find(matches, item => item.id == run.TrackedBuild.starterGear);
            return starter ?? (matches.Length == 0 ? null : matches[random.Next(matches.Length)]);
        }

        private static RewardDefinition TrackedLesson(Expedition run, IEnumerable<RewardDefinition> candidates)
        {
            var guide = run.TrackedBuild;
            if (guide == null) return null;
            var relevant = candidates.Where(entry => entry.Lesson && (entry.id == guide.lesson || entry.id == guide.followUpLesson) &&
                !run.Active.Any(member => member.Lessons.Contains(entry))).ToArray();
            return Array.Find(relevant, entry => entry.id == guide.lesson) ??
                Array.Find(relevant, entry => entry.id == guide.followUpLesson);
        }

        public static bool IsRecruit(int stage, int slot, double roll)
        {
            if (stage <= 2)
                return slot < 2;
            return (stage <= 5 && slot == 0) || roll < .35;
        }

        public static double ClassCutoff(int stage) => .35 + Math.Max(0, 6 - stage) * .03;

        private static int TierCap(int stage, int wave) =>
            wave == 0 || stage < 5 ? 2 : wave >= 2 && stage >= 11 ? 5 : stage >= 7 ? 4 : 3;

        public static int RollTier(int stage, double roll, int luck = 0, int wave = 0)
        {
            int cap = TierCap(stage, wave);
            double multiplier = Math.Clamp(1 + luck / 100d, .35, 2.2);
            if (cap >= 5 && roll < Math.Min(.11, (.012 + (stage - 11) * .005) * multiplier)) return 5;
            if (cap >= 4 && roll < Math.Min(.25, (.044 + (stage - 7) * .013) * multiplier)) return 4;
            if (cap >= 3 && roll < Math.Min(.47, (.10 + (stage - 5) * .019) * multiplier)) return 3;
            if (roll < Math.Min(.71, (.105 + Math.Max(0, stage - 1) * .026) * multiplier)) return 2;
            return 1;
        }
    }
}
