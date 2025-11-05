using UnityEngine;
using UnityEngine.UI;

public class RogueliteGameSetup : MonoBehaviour
{
    [Header("Player Class Selection")]
    public int selectedClass = 0; // 0=Mage, 1=Warrior, 2=Thief, 3=Hunter
    
    [Header("Sprites")]
    public Sprite blackMageSprite;
    
    void Start()
    {
        SetupGame();
    }
    
    void SetupGame()
    {
        // Create GameManager if it doesn't exist
        if (GameManager.Instance == null)
        {
            GameObject gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
        }
        
        // Remove extra audio listeners
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        for (int i = 1; i < listeners.Length; i++)
        {
            Destroy(listeners[i]);
        }
        
        // Create player based on selected class
        GameObject player = CreatePlayer();
        
        // Setup camera
        SetupCamera(player);
        
        // Generate dungeon
        CreateDungeon();
        
        // Create UI
        CreateUI();
        
        // Start enemy spawning
        InvokeRepeating(nameof(SpawnEnemy), 2f, 8f);
        
        // Start wave system
        Invoke(nameof(SpawnWave1), 30f); // 30 seconds
        Invoke(nameof(SpawnWave2), 60f); // 1 minute
        Invoke(nameof(SpawnWave3), 90f); // 1.5 minutes
        Invoke(nameof(SpawnWave4), 120f); // 2 minutes
    }
    
    GameObject CreatePlayer()
    {
        // Remove any existing players
        RoguelitePlayer[] existingPlayers = FindObjectsByType<RoguelitePlayer>(FindObjectsSortMode.None);
        foreach (RoguelitePlayer existing in existingPlayers)
        {
            Destroy(existing.gameObject);
        }
        
        GameObject player = new GameObject("Player");
        player.transform.position = Vector3.zero;
        
        // Add components based on class
        switch (selectedClass)
        {
            case 0: // Mage
                CreateMage(player);
                break;
            case 1: // Warrior
                CreateWarrior(player);
                break;
            case 2: // Thief
                CreateThief(player);
                break;
            case 3: // Hunter
                CreateHunter(player);
                break;
        }
        
        return player;
    }
    
    void CreateMage(GameObject player)
    {
        // Visual - Black mage
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = blackMageSprite != null ? blackMageSprite : CreatePlayerSprite(new Color(0.4f, 0.2f, 0.8f));
        
        // Physics
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        // Collider
        BoxCollider2D col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        // Player components
        RoguelitePlayer playerScript = player.AddComponent<RoguelitePlayer>();
        playerScript.playerClass = RogueliteClass.Mage;
        playerScript.maxHealth = 80;
        playerScript.maxMana = 100;
        playerScript.moveSpeed = 4f;
    }
    
    void CreateWarrior(GameObject player)
    {
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = CreatePlayerSprite(new Color(0.8f, 0.2f, 0.2f)); // Red
        
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        BoxCollider2D col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        RoguelitePlayer playerScript = player.AddComponent<RoguelitePlayer>();
        playerScript.playerClass = RogueliteClass.Warrior;
        playerScript.maxHealth = 120;
        playerScript.maxMana = 0;
        playerScript.moveSpeed = 3f;
    }
    
    void CreateThief(GameObject player)
    {
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = CreatePlayerSprite(new Color(0.2f, 0.2f, 0.2f)); // Dark
        
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        BoxCollider2D col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        RoguelitePlayer playerScript = player.AddComponent<RoguelitePlayer>();
        playerScript.playerClass = RogueliteClass.Thief;
        playerScript.maxHealth = 90;
        playerScript.maxMana = 50;
        playerScript.moveSpeed = 5f;
    }
    
    void CreateHunter(GameObject player)
    {
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = CreatePlayerSprite(new Color(0.2f, 0.6f, 0.2f)); // Green
        
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        BoxCollider2D col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        RoguelitePlayer playerScript = player.AddComponent<RoguelitePlayer>();
        playerScript.playerClass = RogueliteClass.Hunter;
        playerScript.maxHealth = 100;
        playerScript.maxMana = 60;
        playerScript.moveSpeed = 4.5f;
    }
    
    void SetupCamera(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = new Color(0.2f, 0.6f, 0.2f); // Green background
            
            SimpleCamera[] existing = cam.GetComponents<SimpleCamera>();
            for (int i = 0; i < existing.Length; i++)
                DestroyImmediate(existing[i]);
            
            cam.gameObject.AddComponent<SimpleCamera>();
        }
    }
    
    void CreateDungeon()
    {
        // Create huge grass floor like Vampire Survivors
        for (int x = -100; x <= 100; x++)
        {
            for (int y = -100; y <= 100; y++)
            {
                GameObject grass = new GameObject("Grass");
                grass.transform.position = new Vector3(x, y, 0);
                SpriteRenderer sr = grass.AddComponent<SpriteRenderer>();
                sr.sprite = CreateGrassSprite();
                sr.sortingOrder = -1;
            }
        }
        
        // Create trees and bushes scattered throughout
        CreateVegetation();
    }
    
    void CreateWalls()
    {
        for (int x = -16; x <= 16; x++)
        {
            CreateWall(x, -16); // Bottom wall
            CreateWall(x, 16);  // Top wall
        }
        for (int y = -15; y <= 15; y++)
        {
            CreateWall(-16, y); // Left wall
            CreateWall(16, y);  // Right wall
        }
    }
    
    void CreateWall(int x, int y)
    {
        GameObject wall = new GameObject("Wall");
        wall.transform.position = new Vector3(x, y, 0);
        SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
        sr.sprite = CreateTreeSprite();
        BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
    }
    
    void CreateVegetation()
    {
        for (int i = 0; i < 500; i++)
        {
            int x = Random.Range(-95, 96);
            int y = Random.Range(-95, 96);
            
            if (Vector2.Distance(Vector2.zero, new Vector2(x, y)) > 5f)
            {
                if (Random.value < 0.7f)
                    CreateTree(x, y);
                else
                    CreateBush(x, y);
            }
        }
    }
    
    void CreateTree(int x, int y)
    {
        GameObject tree = new GameObject("Tree");
        tree.transform.position = new Vector3(x, y, 0);
        SpriteRenderer sr = tree.AddComponent<SpriteRenderer>();
        sr.sprite = CreateTreeSprite();
        BoxCollider2D col = tree.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
    }
    
    void CreateBush(int x, int y)
    {
        GameObject bush = new GameObject("Bush");
        bush.transform.position = new Vector3(x, y, 0);
        SpriteRenderer sr = bush.AddComponent<SpriteRenderer>();
        sr.sprite = CreateBushSprite();
        BoxCollider2D col = bush.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.6f;
    }
    
    Sprite CreateGrassSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        Color grass1 = new Color(0.2f, 0.6f, 0.2f);
        Color grass2 = new Color(0.3f, 0.7f, 0.3f);
        
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Random.value < 0.7f ? grass1 : grass2;
        
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
    }
    
    Sprite CreateTreeSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        Color brown = new Color(0.4f, 0.2f, 0.1f);
        Color green = new Color(0.1f, 0.4f, 0.1f);
        
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        
        // Tree trunk
        for (int y = 0; y < 16; y++)
            for (int x = 12; x < 20; x++)
                pixels[y * 32 + x] = brown;
        
        // Tree leaves
        for (int y = 12; y < 28; y++)
            for (int x = 6; x < 26; x++)
                if (Vector2.Distance(new Vector2(x, y), new Vector2(16, 20)) < 10)
                    pixels[y * 32 + x] = green;
        
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
    }
    
    Sprite CreateBushSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        Color green = new Color(0.2f, 0.5f, 0.2f);
        
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        
        // Bush shape
        for (int y = 4; y < 20; y++)
            for (int x = 6; x < 26; x++)
                if (Vector2.Distance(new Vector2(x, y), new Vector2(16, 12)) < 8)
                    pixels[y * 32 + x] = green;
        
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
    }
    
    void CreateUI()
    {
        GameObject canvas = new GameObject("Canvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.AddComponent<CanvasScaler>();
        canvas.AddComponent<GraphicRaycaster>();
        
        // HP Bar
        CreateHealthBar(canvas.transform);
        
        // Mana Bar (if needed)
        if (selectedClass != 1) // Not warrior
        {
            CreateManaBar(canvas.transform);
        }
        
        // Level and XP
        CreateLevelDisplay(canvas.transform);
        
        canvas.AddComponent<RogueliteUI>();
    }
    
    void CreateHealthBar(Transform parent)
    {
        GameObject hpPanel = new GameObject("HPPanel");
        hpPanel.transform.SetParent(parent);
        
        RectTransform rect = hpPanel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, -20);
        rect.sizeDelta = new Vector2(200, 25);
        
        // Background
        Image bg = hpPanel.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.2f);
        
        // Fill
        GameObject fill = new GameObject("HPFill");
        fill.transform.SetParent(hpPanel.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = Color.red;
        
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }
    
    void CreateManaBar(Transform parent)
    {
        GameObject mpPanel = new GameObject("MPPanel");
        mpPanel.transform.SetParent(parent);
        
        RectTransform rect = mpPanel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, -50);
        rect.sizeDelta = new Vector2(200, 25);
        
        Image bg = mpPanel.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.2f);
        
        GameObject fill = new GameObject("MPFill");
        fill.transform.SetParent(mpPanel.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = Color.blue;
        
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }
    
    void CreateLevelDisplay(Transform parent)
    {
        GameObject levelText = new GameObject("LevelText");
        levelText.transform.SetParent(parent);
        
        Text text = levelText.AddComponent<Text>();
        text.text = "Level 1 - XP: 0/100";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 16;
        text.color = Color.white;
        
        RectTransform rect = levelText.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, -80);
        rect.sizeDelta = new Vector2(300, 25);
    }
    
    void SpawnEnemy()
    {
        Vector3 spawnPos = new Vector3(Random.Range(-12f, 12f), Random.Range(-12f, 12f), 0);
        
        GameObject enemy = new GameObject("Enemy");
        enemy.transform.position = spawnPos;
        
        SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = CreateSprite(Color.red);
        
        Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        enemy.AddComponent<RogueliteEnemy>();
    }
    
    Sprite CreatePlayerSprite(Color color)
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
    }
    
    Sprite CreateSprite(Color color)
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
    }
    
    void SpawnWave1()
    {
        Debug.Log("Wave 1: 20 enemies spawning!");
        for (int i = 0; i < 20; i++)
        {
            SpawnEnemy();
        }
    }
    
    void SpawnWave2()
    {
        Debug.Log("Wave 2: 30 enemies spawning!");
        for (int i = 0; i < 30; i++)
        {
            SpawnEnemy();
        }
    }
    
    void SpawnWave3()
    {
        Debug.Log("Wave 3: 40 enemies spawning!");
        for (int i = 0; i < 40; i++)
        {
            SpawnEnemy();
        }
    }
    
    void SpawnWave4()
    {
        Debug.Log("Wave 4: 50 enemies spawning!");
        for (int i = 0; i < 50; i++)
        {
            SpawnEnemy();
        }
    }
}