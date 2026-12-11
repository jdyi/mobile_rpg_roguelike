using System;
using System.Collections.Generic;
using UnityEngine;

namespace Glasswake
{
    public enum EncounterTerrain { Courtyard, Meadow, Road, Grove, Riverside }

    public sealed class RegionMap
    {
        public const int TileSize = 12;
        private const float Radius = 3;
        private readonly string[] tiles;
        private readonly HashSet<Vector2Int> buildings = new();
        public readonly Texture2D Texture;
        public int Width => tiles[0].Length * TileSize;
        public int Height => tiles.Length * TileSize;
        public Vector2 Entry { get; }

        public RegionMap(WaveDefinition wave, Texture2D texture = null, bool legacyLayout = false)
        {
            string map = legacyLayout && wave.mapArt is ("copperwood" or "sunfall") ? "legacy_" + wave.mapArt : wave.mapArt;
            Texture = texture != null ? texture : GlasswakeView.PixelTexture(map);
            var terrain = Resources.Load<TextAsset>("Glasswake/Pixel/" + map + "_terrain");
            if (Texture == null || terrain == null)
                throw new InvalidOperationException("Missing region art or collision grid for " + wave.mapArt);
            Texture.filterMode = FilterMode.Point;
            tiles = terrain.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (tiles.Length == 0 || Array.Exists(tiles, row => row.Length != tiles[0].Length) ||
                Width != Texture.width || Height != Texture.height)
                throw new InvalidOperationException("Collision grid dimensions do not match " + wave.mapArt);
            Entry = CellCenter(wave.entryX, wave.entryY);
            if (!Fits(Entry)) throw new InvalidOperationException("The entry is blocked for " + wave.mapArt);
            foreach (var special in wave.specials)
                if (!Fits(special.Position)) throw new InvalidOperationException("A field encounter is blocked for " + wave.mapArt);
            foreach (var house in wave.houses)
                if (!Fits(house.Door)) throw new InvalidOperationException("A house entrance is blocked for " + wave.mapArt);
            foreach (var supply in wave.supplies ?? Array.Empty<SupplySite>())
                if (!Fits(supply.Position)) throw new InvalidOperationException("A trail supply is blocked for " + wave.mapArt);
        }

        public static Vector2 CellCenter(int x, int y) => new((x + .5f) * TileSize, (y + .5f) * TileSize);
        internal char Ground(Vector2Int cell) => Tile((cell.x + .5f) * TileSize, (cell.y + .5f) * TileSize);

        internal void PlaceCottages(IEnumerable<HouseSite> houses)
        {
            buildings.Clear();
            foreach (var house in houses)
            for (int y = house.y - 1; y <= house.y + 1; y++)
            for (int x = house.x - 1; x <= house.x + 1; x++)
                buildings.Add(new Vector2Int(x, y));
        }

        internal List<Vector2Int> ReachableGround()
        {
            var start = Vector2Int.FloorToInt(Entry / TileSize);
            var visited = new HashSet<Vector2Int> { start };
            var pending = new Queue<Vector2Int>();
            var result = new List<Vector2Int>();
            pending.Enqueue(start);
            var directions = new[] { Vector2Int.right, Vector2Int.down, Vector2Int.left, Vector2Int.up };
            while (pending.Count > 0)
            {
                var tile = pending.Dequeue();
                result.Add(tile);
                foreach (var direction in directions)
                {
                    var next = tile + direction;
                    if (Ground(next) is 'g' or 'p' or 'r' or 'b' && visited.Add(next)) pending.Enqueue(next);
                }
            }
            return result;
        }

        public Vector2 Move(Vector2 point, Vector2 delta)
        {
            var horizontal = point + new Vector2(delta.x, 0);
            if (Fits(horizontal)) point = horizontal;
            var vertical = point + new Vector2(0, delta.y);
            return Fits(vertical) ? vertical : point;
        }

        public bool CanEncounter(Vector2 point) => Walkable(point.x, point.y);
        public bool IsMeadow(Vector2 point) => Tile(point.x, point.y) is 'g' or 'r';
        public bool IsWater(Vector2 point) => Tile(point.x, point.y) == 'w';

        public float CanopyShade(Vector2 point)
        {
            var cell = Vector2Int.FloorToInt(point / TileSize);
            float shade = 0;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var neighbor = cell + new Vector2Int(x,y);
                if (Ground(neighbor) != 't') continue;
                var shadow = CellCenter(neighbor.x, neighbor.y) + new Vector2(4, 5);
                shade = Mathf.Max(shade, 1 - Vector2.Distance(point, shadow) / 18);
            }
            return shade;
        }

        public EncounterTerrain TerrainAt(Vector2 point)
        {
            char ground = Tile(point.x, point.y);
            if (Nearby(point, 'c', 3) > 0) return EncounterTerrain.Courtyard;
            if (ground == 'b' || Nearby(point, 'w', 2) > 0) return EncounterTerrain.Riverside;
            if (Nearby(point, 't', 2) >= 5) return EncounterTerrain.Grove;
            return ground == 'p' ? EncounterTerrain.Road : EncounterTerrain.Meadow;
        }

        private int Nearby(Vector2 point, char terrain, int radius)
        {
            int count = 0;
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (Mathf.Abs(x) + Mathf.Abs(y) <= radius && Tile(point.x + x * TileSize, point.y + y * TileSize) == terrain)
                    count++;
            return count;
        }

        private bool Fits(Vector2 point) =>
            Walkable(point.x - Radius, point.y - Radius) && Walkable(point.x + Radius, point.y - Radius) &&
            Walkable(point.x - Radius, point.y + Radius) && Walkable(point.x + Radius, point.y + Radius);

        private bool Walkable(float x, float y) => Tile(x, y) is 'g' or 'p' or 'b' or 'r';

        private char Tile(float x, float y)
        {
            int col = Mathf.FloorToInt(x / TileSize);
            int row = Mathf.FloorToInt(y / TileSize);
            if (buildings.Contains(new Vector2Int(col, row))) return 'h';
            return row >= 0 && row < tiles.Length && col >= 0 && col < tiles[row].Length ? tiles[row][col] : '#';
        }
    }

    public sealed class PartyTrail
    {
        private const float Spacing = 22;
        private readonly List<(Vector2 Point, float Distance)> history = new(256);
        private Vector2 tip;
        private int first;
        private float total;

        public void Reset(Vector2 point)
        {
            history.Clear();
            history.Add((point, 0));
            tip = point;
            first = 0;
            total = 0;
        }

        public Vector2[] Capture()
        {
            var points = new Vector2[history.Count - first];
            for (int i = 0; i < points.Length; i++) points[i] = history[first + i].Point;
            return points;
        }

        public void Restore(Vector2[] points, Vector2 leader)
        {
            Reset(points[0]);
            for (int i = 1; i < points.Length; i++) Walk(points[i]);
            Walk(leader);
        }

        public void Stage(RegionMap map, Vector2 leader, Vector2 facing)
        {
            // Lay out the formation on walkable ground behind the leader before the first step.
            var tail = leader;
            for (int i = 0; i < (Expedition.PartyLimit - 1) * Spacing; i++)
                tail = map.Move(tail, -facing);
            Reset(tail);
            while ((leader - tail).sqrMagnitude > 1)
            {
                tail = Vector2.MoveTowards(tail, leader, 1);
                Walk(tail);
            }
            Walk(leader);
        }

        public void Walk(Vector2 point)
        {
            tip = point;
            float step = Vector2.Distance(history[^1].Point, point);
            if (step < .6f) return;
            total += step;
            history.Add((point, total));
            float keep = total - (Expedition.PartyLimit + 1) * Spacing;
            while (first + 2 < history.Count && history[first + 1].Distance < keep) first++;
            if (first < 128) return;
            history.RemoveRange(0, first);
            first = 0;
        }

        public Vector2 At(int slot, out Vector2 direction)
        {
            // Include unsampled movement so slow analog input advances the whole party every frame.
            var last = history[^1].Point;
            float pending = Vector2.Distance(last, tip);
            float target = total + pending - slot * Spacing;
            if (target >= total && pending > 0)
            {
                direction = tip - last;
                return Vector2.Lerp(last, tip, (target - total) / pending);
            }
            direction = Vector2.up;
            for (int i = history.Count - 1; i > first; i--)
            {
                var next = history[i];
                var previous = history[i - 1];
                direction = next.Point - previous.Point;
                if (target >= previous.Distance)
                    return Vector2.Lerp(previous.Point, next.Point, Mathf.InverseLerp(previous.Distance, next.Distance, target));
            }
            return history[first].Point;
        }
    }
}
