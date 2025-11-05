using UnityEngine;
using System.Collections.Generic;

public class DungeonGenerator : MonoBehaviour
{
    [Header("Dungeon Settings")]
    public int dungeonWidth = 50;
    public int dungeonHeight = 50;
    public int roomCount = 8;
    public int minRoomSize = 5;
    public int maxRoomSize = 12;
    
    [Header("Prefabs")]
    public GameObject floorTile;
    public GameObject wallTile;
    public GameObject doorTile;
    public GameObject[] enemyPrefabs;
    public GameObject[] lootPrefabs;
    
    private int[,] dungeonGrid;
    private List<Room> rooms = new List<Room>();
    
    void Start()
    {
        GenerateDungeon();
    }
    
    public void GenerateDungeon()
    {
        dungeonGrid = new int[dungeonWidth, dungeonHeight];
        rooms.Clear();
        
        // Fill with walls
        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                dungeonGrid[x, y] = 1; // 1 = wall
            }
        }
        
        GenerateRooms();
        ConnectRooms();
        SpawnTiles();
        // SpawnEnemies(); // Disabled - enemies created by SceneSetup
        // SpawnLoot(); // Disabled to avoid errors
    }
    
    void GenerateRooms()
    {
        for (int i = 0; i < roomCount; i++)
        {
            int roomWidth = Random.Range(minRoomSize, maxRoomSize);
            int roomHeight = Random.Range(minRoomSize, maxRoomSize);
            int roomX = Random.Range(1, dungeonWidth - roomWidth - 1);
            int roomY = Random.Range(1, dungeonHeight - roomHeight - 1);
            
            Room newRoom = new Room(roomX, roomY, roomWidth, roomHeight);
            
            bool overlaps = false;
            foreach (Room existingRoom in rooms)
            {
                if (newRoom.Intersects(existingRoom))
                {
                    overlaps = true;
                    break;
                }
            }
            
            if (!overlaps)
            {
                rooms.Add(newRoom);
                CarveRoom(newRoom);
            }
        }
    }
    
    void CarveRoom(Room room)
    {
        for (int x = room.x; x < room.x + room.width; x++)
        {
            for (int y = room.y; y < room.y + room.height; y++)
            {
                dungeonGrid[x, y] = 0; // 0 = floor
            }
        }
    }
    
    void ConnectRooms()
    {
        for (int i = 0; i < rooms.Count - 1; i++)
        {
            Room roomA = rooms[i];
            Room roomB = rooms[i + 1];
            
            Vector2Int pointA = roomA.Center();
            Vector2Int pointB = roomB.Center();
            
            // Create L-shaped corridor
            CreateHorizontalTunnel(pointA.x, pointB.x, pointA.y);
            CreateVerticalTunnel(pointA.y, pointB.y, pointB.x);
        }
    }
    
    void CreateHorizontalTunnel(int x1, int x2, int y)
    {
        for (int x = Mathf.Min(x1, x2); x <= Mathf.Max(x1, x2); x++)
        {
            if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
            {
                dungeonGrid[x, y] = 0;
            }
        }
    }
    
    void CreateVerticalTunnel(int y1, int y2, int x)
    {
        for (int y = Mathf.Min(y1, y2); y <= Mathf.Max(y1, y2); y++)
        {
            if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
            {
                dungeonGrid[x, y] = 0;
            }
        }
    }
    
    void SpawnTiles()
    {
        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                Vector3 position = new Vector3(x, y, 0);
                
                if (dungeonGrid[x, y] == 0) // Floor
                {
                    Instantiate(floorTile, position, Quaternion.identity, transform);
                }
                else // Wall
                {
                    Instantiate(wallTile, position, Quaternion.identity, transform);
                }
            }
        }
    }
    
    void SpawnEnemies()
    {
        foreach (Room room in rooms)
        {
            int enemyCount = Random.Range(1, 4);
            for (int i = 0; i < enemyCount; i++)
            {
                Vector3 spawnPos = new Vector3(
                    Random.Range(room.x + 1, room.x + room.width - 1),
                    Random.Range(room.y + 1, room.y + room.height - 1),
                    0
                );
                
                if (enemyPrefabs.Length > 0)
                {
                    GameObject enemy = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
                    Instantiate(enemy, spawnPos, Quaternion.identity);
                }
            }
        }
    }
    
    void SpawnLoot()
    {
        foreach (Room room in rooms)
        {
            if (Random.Range(0f, 1f) < 0.3f) // 30% chance for loot in room
            {
                Vector3 spawnPos = new Vector3(
                    Random.Range(room.x + 1, room.x + room.width - 1),
                    Random.Range(room.y + 1, room.y + room.height - 1),
                    0
                );
                
                if (lootPrefabs.Length > 0)
                {
                    GameObject loot = lootPrefabs[Random.Range(0, lootPrefabs.Length)];
                    Instantiate(loot, spawnPos, Quaternion.identity);
                }
            }
        }
    }
}

[System.Serializable]
public class Room
{
    public int x, y, width, height;
    
    public Room(int x, int y, int width, int height)
    {
        this.x = x;
        this.y = y;
        this.width = width;
        this.height = height;
    }
    
    public Vector2Int Center()
    {
        return new Vector2Int(x + width / 2, y + height / 2);
    }
    
    public bool Intersects(Room other)
    {
        return x < other.x + other.width && x + width > other.x &&
               y < other.y + other.height && y + height > other.y;
    }
}