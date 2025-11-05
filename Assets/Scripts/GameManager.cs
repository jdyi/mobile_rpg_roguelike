using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public float gameTime = 0f;
    public int currentLevel = 1;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void Start()
    {
        gameObject.AddComponent<MobileUISetup>();
    }
    
    void Update()
    {
        gameTime += Time.deltaTime;
    }
    
    public void ShowGameOver()
    {
        Time.timeScale = 0f;
        CreateGameOverScreen();
    }
    
    void CreateGameOverScreen()
    {
        GameObject canvas = new GameObject("GameOverCanvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComp.sortingOrder = 100;
        canvas.AddComponent<CanvasScaler>();
        canvas.AddComponent<GraphicRaycaster>();
        
        // Background
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(canvas.transform);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.8f);
        
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        
        // Game Over Text
        GameObject gameOverText = new GameObject("GameOverText");
        gameOverText.transform.SetParent(canvas.transform);
        Text text = gameOverText.AddComponent<Text>();
        text.text = "GAME OVER";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 48;
        text.color = Color.red;
        text.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = gameOverText.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.7f);
        textRect.anchorMax = new Vector2(0.5f, 0.7f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(400, 60);
        
        // Restart Button
        CreateGameOverButton(canvas.transform, "Restart", new Vector2(0.5f, 0.5f), RestartGame);
        
        // Main Menu Button
        CreateGameOverButton(canvas.transform, "Main Menu", new Vector2(0.5f, 0.4f), GoToMainMenu);
    }
    
    void CreateGameOverButton(Transform parent, string text, Vector2 anchor, System.Action onClick)
    {
        GameObject button = new GameObject(text + "Button");
        button.transform.SetParent(parent);
        
        Image buttonImg = button.AddComponent<Image>();
        buttonImg.color = new Color(0.3f, 0.3f, 0.3f);
        
        Button buttonComp = button.AddComponent<Button>();
        buttonComp.onClick.AddListener(() => onClick());
        
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.anchorMin = anchor;
        buttonRect.anchorMax = anchor;
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(200, 50);
        
        GameObject buttonText = new GameObject("Text");
        buttonText.transform.SetParent(button.transform);
        Text textComp = buttonText.AddComponent<Text>();
        textComp.text = text;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 18;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = buttonText.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
    
    void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
    
    public void PlayerDied()
    {
        ShowGameOver();
    }
}