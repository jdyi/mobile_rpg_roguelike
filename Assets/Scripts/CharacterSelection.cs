using UnityEngine;
using UnityEngine.SceneManagement;

public class CharacterSelection : MonoBehaviour
{
    public static RogueliteClass selectedClass = RogueliteClass.Mage;
    
    void Start()
    {
        CreateCharacterSelectionUI();
    }
    
    void CreateCharacterSelectionUI()
    {
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        
        // Add EventSystem if missing
        if(FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Title
        CreateText(canvas, "SELECT CHARACTER", new Vector2(0.5f, 0.8f), 36);
        
        // Character buttons
        CreateClassButton(canvas, "MAGE", RogueliteClass.Mage, new Vector2(0.25f, 0.6f));
        CreateClassButton(canvas, "WARRIOR", RogueliteClass.Warrior, new Vector2(0.75f, 0.6f));
        CreateClassButton(canvas, "THIEF", RogueliteClass.Thief, new Vector2(0.25f, 0.4f));
        CreateClassButton(canvas, "HUNTER", RogueliteClass.Hunter, new Vector2(0.75f, 0.4f));
        
        // Start button
        GameObject startBtn = CreateButton(canvas, "START GAME", new Vector2(0.5f, 0.2f), new Color(0.6f, 0.2f, 0.2f));
        startBtn.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(StartGame);
    }
    
    void CreateClassButton(Canvas canvas, string text, RogueliteClass classType, Vector2 position)
    {
        GameObject btn = CreateButton(canvas, text, position, new Color(0.3f, 0.3f, 0.6f));
        btn.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => SelectClass(classType));
    }
    
    GameObject CreateButton(Canvas canvas, string text, Vector2 anchorPos, Color color)
    {
        GameObject btn = new GameObject(text + "Button");
        btn.transform.SetParent(canvas.transform);
        
        var button = btn.AddComponent<UnityEngine.UI.Button>();
        var image = btn.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btn.transform);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = text;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 24;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform btnRect = btn.GetComponent<RectTransform>();
        btnRect.anchorMin = anchorPos;
        btnRect.anchorMax = anchorPos;
        btnRect.sizeDelta = new Vector2(180, 50);
        btnRect.anchoredPosition = Vector2.zero;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        return btn;
    }
    
    void CreateText(Canvas canvas, string text, Vector2 anchorPos, int fontSize)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvas.transform);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = text;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = fontSize;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = anchorPos;
        textRect.anchorMax = anchorPos;
        textRect.sizeDelta = new Vector2(400, 60);
        textRect.anchoredPosition = Vector2.zero;
    }
    
    void SelectClass(RogueliteClass classType)
    {
        selectedClass = classType;
        Debug.Log($"Selected class: {classType}");
    }
    
    void StartGame()
    {
        SceneManager.LoadScene("GameScene");
    }
}