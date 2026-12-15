using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Glasswake
{
    [Serializable]
    internal sealed class FieldLayoutData
    {
        public int wave, version;
        public Vector2Int[] houses, specials;
        public Vector2Int[] stops;
        public int[] events;
        public SupplySite[] supplies;
    }

    internal sealed class FieldLayout
    {
        public readonly HouseSite[] Houses;
        public readonly FieldEncounter[] Specials;
        public readonly SupplySite[] Supplies;
        public readonly int Version;
        public readonly Vector2Int[] Stops;
        public readonly int[] Events;

        public FieldLayout(WaveDefinition wave, FieldLayoutData data = null)
        {
            Version = data?.version ?? 0;
            Stops = data?.stops ?? Array.Empty<Vector2Int>();
            Events = data?.events ?? Array.Empty<int>();
            Houses = wave.houses.Select((house, index) => new HouseSite
            {
                x = data?.houses[index].x ?? house.x, y = data?.houses[index].y ?? house.y,
                name = house.name, lessons = house.lessons
            }).ToArray();
            Specials = wave.specials.Select((special, index) => new FieldEncounter
            {
                x = data?.specials[index].x ?? special.x, y = data?.specials[index].y ?? special.y, foe = special.foe
            }).ToArray();
            Supplies = data?.supplies ?? wave.supplies.Select(bottle => CopyBottle(bottle, new Vector2Int(bottle.x, bottle.y), 0)).ToArray();
        }

        public FieldLayoutData Capture(int wave) => new()
        {
            wave = wave, version = Version, stops = Stops, events = Events, houses = Houses.Select(site => new Vector2Int(site.x, site.y)).ToArray(),
            specials = Specials.Select(site => new Vector2Int(site.x, site.y)).ToArray(), supplies = Supplies
        };

        public static FieldLayout Generate(WaveDefinition wave, RegionMap map, System.Random random)
        {
            var entry = Vector2Int.FloorToInt(map.Entry / RegionMap.TileSize);
            var reachable = map.ReachableGround();
            var doors = new List<Vector2Int>();
            var houseCells = new List<Vector2Int>();
            var cottages = new List<HouseSite>();
            foreach (var template in wave.houses)
            {
                int placed = cottages.Count;
                var connected = new HashSet<Vector2Int>(reachable);
                var eligible = reachable.Where(cell => FarFrom(cell, entry, 18) &&
                    houseCells.All(other => FarFrom(cell, other, 24)) &&
                    OpenCottagePlot(map, cell) && connected.Contains(cell + Vector2Int.up * 2) &&
                    RoadNearby(map, cell + Vector2Int.up * 2)).OrderBy(_ => random.Next()).ToArray();
                foreach (var plot in eligible)
                {
                    var cottage = new HouseSite { x = plot.x, y = plot.y, name = template.name, lessons = template.lessons };
                    cottages.Add(cottage);
                    map.PlaceCottages(cottages);
                    var withCottage = map.ReachableGround();
                    var door = plot + Vector2Int.up * 2;
                    if (withCottage.Contains(door) && doors.All(withCottage.Contains))
                    {
                        houseCells.Add(plot);
                        doors.Add(door);
                        reachable = withCottage;
                        break;
                    }
                    cottages.RemoveAt(cottages.Count - 1);
                }
                if (cottages.Count == placed)
                    throw new InvalidOperationException("The region has no reachable cottage plots.");
            }

            var safe = reachable.Where(cell => FarFrom(cell, entry, 18) && map.Ground(cell) is 'g' or 'r' or 'p' &&
                doors.All(door => FarFrom(cell, door, 8)) && RoadNearby(map, cell)).ToArray();
            var encounters = new List<Vector2Int>();
            foreach (var special in wave.specials)
                encounters.Add(Pick(random, safe.Where(cell => cell != new Vector2Int(special.x, special.y) &&
                    encounters.All(other => FarFrom(cell, other, 24))).ToArray()));

            var supplyCells = new List<Vector2Int>();
            var supplies = new List<SupplySite>();
            // Two bottles are present on arrival. One more of each type appears while the field clock runs.
            var openings = wave.supplies.ToArray();
            var later = openings.OrderBy(_ => random.Next()).ToArray();
            foreach (var template in openings.Concat(later))
            {
                var candidates = safe.Where(cell => encounters.All(other => FarFrom(cell, other, 8)) &&
                    cell != new Vector2Int(template.x, template.y) &&
                    supplyCells.All(other => FarFrom(cell, other, supplies.Count < openings.Length ? 38 : 12))).ToArray();
                var cell = Pick(random, candidates);
                int slot = supplies.Count - openings.Length;
                supplies.Add(CopyBottle(template, cell, slot < 0 ? 0 : random.Next(40, 71) + 61 * slot));
                supplyCells.Add(cell);
            }

            var stops = new List<Vector2Int>();
            foreach (var site in safe.OrderBy(_ => random.Next()))
            {
                if (encounters.Concat(supplyCells).Any(other => !FarFrom(site, other, 6)) ||
                    stops.Any(other => !FarFrom(site, other, 22))) continue;
                stops.Add(site);
                if (stops.Count == 4) break;
            }
            return new FieldLayout(wave, new FieldLayoutData
            {
                version = 1, stops = stops.ToArray(),
                events = Enumerable.Range(0, 10).OrderBy(_ => random.Next()).Take(stops.Count).ToArray(),
                houses = houseCells.ToArray(), specials = encounters.ToArray(), supplies = supplies.ToArray()
            });
        }

        private static bool OpenCottagePlot(RegionMap map, Vector2Int cell)
        {
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                if (map.Ground(cell + new Vector2Int(x, y)) is not ('g' or 'r')) return false;
            return map.Ground(cell + Vector2Int.up * 2) is 'g' or 'r' or 'p';
        }

        private static bool RoadNearby(RegionMap map, Vector2Int cell)
        {
            if (map.Ground(cell) == 'p') return true;
            for (int distance = 1; distance <= 5; distance++)
                if (map.Ground(cell + Vector2Int.right * distance) == 'p' || map.Ground(cell + Vector2Int.left * distance) == 'p' ||
                    map.Ground(cell + Vector2Int.up * distance) == 'p' || map.Ground(cell + Vector2Int.down * distance) == 'p')
                    return true;
            return false;
        }

        private static bool FarFrom(Vector2Int a, Vector2Int b, int range) => (a - b).sqrMagnitude >= range * range;
        private static Vector2Int Pick(System.Random random, Vector2Int[] eligible) =>
            eligible.Length > 0 ? eligible[random.Next(eligible.Length)] : throw new InvalidOperationException("The region has no eligible field sites.");

        private static SupplySite CopyBottle(SupplySite type, Vector2Int cell, float appearsAt) =>
            new() { x = cell.x, y = cell.y, mana = type.mana, health = type.health, appearsAt = appearsAt };
    }
}
