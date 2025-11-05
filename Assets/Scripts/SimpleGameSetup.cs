using UnityEngine;
using UnityEngine.UI;

public class SimpleGameSetup : MonoBehaviour
{
    void Start()
    {
        SetupGame();
    }
    
    void SetupGame()
    {
        // Create player
        GameObject player = CreatePlayer();
        
        // Setup camera to follow player
        SetupCamera(player);
        
        // Create simple enemies
        CreateEnemies();
        
        // Create UI
        CreateUI();
        
        // Start enemy spawning
        InvokeRepeating(nameof(SpawnEnemy), 3f, 5f); // Spawn enemy every 5 seconds after 3 second delay
    }
    
    GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = Vector3.zero;
        
        // Visual
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = CreateSprite(Color.blue);
        
        // Physics
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        // Collider
        BoxCollider2D col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true; // Make player trigger so enemies can hit
        
        // Simple player movement
        player.AddComponent<SimplePlayer>();
        
        return player;
    }
    
    void SetupCamera(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            // Remove any existing SimpleCamera components
            SimpleCamera[] existing = cam.GetComponents<SimpleCamera>();
            for (int i = 0; i < existing.Length; i++)
            {
                DestroyImmediate(existing[i]);
            }
            
            // Add new one
            cam.gameObject.AddComponent<SimpleCamera>();
            Debug.Log("Camera setup complete - will auto-follow player");
        }
    }
    
    void CreateEnemies()
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject enemy = new GameObject("Enemy");
            enemy.transform.position = new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), 0);
            
            // Visual
            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSprite(Color.red);
            
            // Physics
            Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            
            // Collider
            BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * 0.8f;
            col.isTrigger = true; // Make enemy trigger so it can hit player
            
            // Simple enemy behavior
            enemy.AddComponent<SimpleEnemy>();
        }
    }
    
    void CreateUI()
    {
        GameObject canvas = new GameObject("Canvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.AddComponent<CanvasScaler>();
        canvas.AddComponent<GraphicRaycaster>();
        
        // HP Text
        GameObject hpText = new GameObject("HPText");
        hpText.transform.SetParent(canvas.transform);
        Text text = hpText.AddComponent<Text>();
        text.text = "HP: 100/100";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20;
        text.color = Color.white;
        
        RectTransform rect = hpText.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, -20);
        rect.sizeDelta = new Vector2(200, 30);
        
        canvas.AddComponent<SimpleUI>();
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
    
    void SpawnEnemy()
    {
        GameObject enemy = new GameObject("Enemy");
        enemy.transform.position = new Vector3(Random.Range(-10f, 10f), Random.Range(-10f, 10f), 0);
        
        // Visual
        SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = CreateSprite(Color.red);
        
        // Physics
        Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        
        // Collider
        BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * 0.8f;
        col.isTrigger = true;
        
        // Simple enemy behavior
        enemy.AddComponent<SimpleEnemy>();
    }
}