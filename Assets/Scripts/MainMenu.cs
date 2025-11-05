using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    void Start()
    {
        // Ensure we have a camera
        if (Camera.main == null)
        {
            GameObject cam = new GameObject("Main Camera");
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            cam.tag = "MainCamera";
        }
        
        string gameState = PlayerPrefs.GetString("GameState", "Title");
        if (gameState == "CharacterSelection")
            CreateCharacterSelection();
        else
            CreateTitleScreen();
    }
    
    void CreateTitleScreen()
    {
        // Destroy existing UI
        foreach(Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if(c.gameObject != gameObject) Destroy(c.gameObject);
            
        GameObject canvas = new GameObject("Canvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComp.sortingOrder = 100;
        CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvas.AddComponent<GraphicRaycaster>();
        
        // Add EventSystem if missing
        if(FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Title
        GameObject title = new GameObject("Title");
        title.transform.SetParent(canvas.transform);
        Text titleText = title.AddComponent<Text>();
        titleText.text = "DUNGEON CRAWLER";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 32;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.7f);
        titleRect.anchorMax = new Vector2(0.5f, 0.7f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = Vector2.zero;
        titleRect.sizeDelta = new Vector2(400, 50);
        
        // Start Button
        CreateButton(canvas.transform, "PLAY", new Vector2(0.5f, 0.5f), () => {
            canvas.SetActive(false);
            CreateCharacterSelection();
        });
        
        // Quit Button
        CreateButton(canvas.transform, "Quit", new Vector2(0.5f, 0.4f), QuitGame);
    }
    
    void CreateButton(Transform parent, string text, Vector2 anchor, System.Action onClick)
    {
        GameObject button = new GameObject(text + "Button");
        button.transform.SetParent(parent);
        
        Image buttonImg = button.AddComponent<Image>();
        buttonImg.color = new Color(0.2f, 0.2f, 0.2f);
        
        Button buttonComp = button.AddComponent<Button>();
        buttonComp.onClick.AddListener(() => onClick());
        
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.anchorMin = anchor;
        buttonRect.anchorMax = anchor;
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = Vector2.zero;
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
    
    void CreateCharacterSelection()
    {
        GameObject canvas = new GameObject("Canvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvas.AddComponent<GraphicRaycaster>();
        
        if(FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Title
        GameObject title = new GameObject("Title");
        title.transform.SetParent(canvas.transform);
        Text titleText = title.AddComponent<Text>();
        titleText.text = "SELECT CHARACTER";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 32;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.8f);
        titleRect.anchorMax = new Vector2(0.5f, 0.8f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = Vector2.zero;
        titleRect.sizeDelta = new Vector2(400, 50);
        
        // Class buttons
        CreateButton(canvas.transform, "MAGE", new Vector2(0.25f, 0.6f), () => SelectClass(0));
        CreateButton(canvas.transform, "WARRIOR", new Vector2(0.75f, 0.6f), () => SelectClass(1));
        CreateButton(canvas.transform, "THIEF", new Vector2(0.25f, 0.4f), () => SelectClass(2));
        CreateButton(canvas.transform, "HUNTER", new Vector2(0.75f, 0.4f), () => SelectClass(3));
    }
    
    void SelectClass(int classIndex)
    {
        SimpleSceneManager.selectedClass = (RogueliteClass)classIndex;
        PlayerPrefs.SetString("GameState", "Game");
        StartCoroutine(LoadGameWithLoading());
    }
    

    
    System.Collections.IEnumerator LoadGameWithLoading()
    {
        foreach(Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            c.gameObject.SetActive(false);
        yield return null;
        
        ShowLoadingScreen();
        yield return new WaitForSeconds(1f);
        SceneManager.LoadScene("SampleScene");
    }
    
    void ShowLoadingScreen()
    {
        foreach(Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            Destroy(c.gameObject);
            
        GameObject canvas = new GameObject("LoadingCanvas");
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        
        GameObject loadingText = new GameObject("LoadingText");
        loadingText.transform.SetParent(canvas.transform);
        Text text = loadingText.AddComponent<Text>();
        text.text = "LOADING...";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 48;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        
        RectTransform rect = loadingText.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(400, 100);
    }
    
    void LoadGame()
    {
        SceneManager.LoadScene("SampleScene");
        Debug.Log($"Loading SampleScene with class: {SimpleSceneManager.selectedClass}");
    }
    
    void QuitGame()
    {
        Application.Quit();
    }
}