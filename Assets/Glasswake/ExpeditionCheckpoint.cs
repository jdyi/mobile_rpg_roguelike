using System.Collections.Generic;
using System;
using UnityEngine;

namespace Glasswake
{
    [Serializable]
    internal sealed class ExpeditionCheckpoint
    {
        public const int Format = 1;
        public int version = Format;
        public ExpeditionData expedition;
        public string screen, report, arena;
        public Vector2 position, facing, roomPosition;
        public Vector2[] trail;
        public float remaining, distance, encounterAt, fieldElapsed;
        public FieldLayoutData[] layouts;
        public bool boss, chestDraft, autoBattle, campSkills;
        public int battleSeed, battleGold, paidRefreshes;
        public int[] battleStartingLevels;
        public string house, special;
        public string[] openedHouses, clearedSpecials, restedHouses, collectedSupplies, foes, offers, campLessons, campPurchases;

        public static string HouseKey(WaveDefinition wave, HouseSite house) => $"{wave.mapArt}/{house.x}/{house.y}";
        public static string SpecialKey(WaveDefinition wave, FieldEncounter special) => $"{wave.mapArt}/{special.x}/{special.y}";
        public static string SupplyKey(WaveDefinition wave, SupplySite site) => $"{wave.mapArt}/{site.x}/{site.y}";
    }

    [Serializable]
    internal sealed class Journey
    {
        public int breaks, healing, criticals, counters, fullGates, poisoned, frozen;
        public bool alternate;
        public List<string> tempered = new();
        public int vows;
        public int visited, eggHatch, dungeon, services, peakDamage, longestChain, thefts, recordHp;
        public string challenge;
        public List<string> discoveries = new();
    }

    [Serializable]
    internal sealed class ExpeditionData
    {
        public Journey journey;
        public int wave, gold, experience, level, battlesWon, openingWins;
        public string id, trackedBuild;
        public bool hasManaBalances, hasMemberProgress;
        public MemberData[] members;
        public string[] formation, equipment, storedLessons, encounterBag, recruitUnlocks, earnedLeaders;
    }

    [Serializable]
    internal sealed class SavedSkillRank
    {
        public string skill;
        public int bonus;
    }

    [Serializable]
    internal sealed class MemberData
    {
        public string character;
        public int health, rank, mana, level, experience;
        public string[] gear, lessons;
        public BuildStats inherited;
        public int extraMana, extraFocus;
        public bool automatic;
        public SavedSkillRank[] skillRanks;
    }
}
