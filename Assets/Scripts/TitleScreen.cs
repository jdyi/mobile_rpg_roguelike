using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleScreen : MonoBehaviour
{
    void Start()
    {
        CreateTitleUI();
    }
    
    void CreateTitleUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
        
        // Title text
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(canvas.transform);
        var titleText = titleObj.AddComponent<UnityEngine.UI.Text>();
        titleText.text = "DUNGEON CRAWLER";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 48;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.7f);
        titleRect.anchorMax = new Vector2(0.5f, 0.7f);
        titleRect.sizeDelta = new Vector2(400, 100);
        titleRect.anchoredPosition = Vector2.zero;
        
        // Play button
        GameObject playBtn = new GameObject("PlayButton");
        playBtn.transform.SetParent(canvas.transform);
        var playButton = playBtn.AddComponent<UnityEngine.UI.Button>();
        var playImage = playBtn.AddComponent<UnityEngine.UI.Image>();
        playImage.color = new Color(0.2f, 0.6f, 0.2f);
        
        GameObject playTextObj = new GameObject("Text");
        playTextObj.transform.SetParent(playBtn.transform);
        var playText = playTextObj.AddComponent<UnityEngine.UI.Text>();
        playText.text = "PLAY";
        playText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        playText.fontSize = 32;
        playText.color = Color.white;
        playText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform playRect = playBtn.GetComponent<RectTransform>();
        playRect.anchorMin = new Vector2(0.5f, 0.4f);
        playRect.anchorMax = new Vector2(0.5f, 0.4f);
        playRect.sizeDelta = new Vector2(200, 60);
        playRect.anchoredPosition = Vector2.zero;
        
        RectTransform playTextRect = playTextObj.GetComponent<RectTransform>();
        playTextRect.anchorMin = Vector2.zero;
        playTextRect.anchorMax = Vector2.one;
        playTextRect.offsetMin = Vector2.zero;
        playTextRect.offsetMax = Vector2.zero;
        
        playButton.onClick.AddListener(() => SceneManager.LoadScene("CharacterSelection"));
    }
}