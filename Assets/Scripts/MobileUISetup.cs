using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MobileUISetup : MonoBehaviour
{
    void Start()
    {
        CreateMobileUI();
    }
    
    void CreateMobileUI()
    {
        // Create EventSystem if it doesn't exist
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }
        // Create Canvas
        GameObject canvasGO = new GameObject("MobileCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        
        // Create Joystick Background
        GameObject joystickBG = new GameObject("JoystickBackground");
        joystickBG.transform.SetParent(canvasGO.transform);
        Image bgImage = joystickBG.AddComponent<Image>();
        bgImage.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        RectTransform bgRect = joystickBG.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(150, 150);
        bgRect.anchorMin = new Vector2(0, 0);
        bgRect.anchorMax = new Vector2(0, 0);
        bgRect.anchoredPosition = new Vector2(100, 100);
        
        // Make background circular
        Texture2D circleTexture = CreateCircleTexture(75, Color.white);
        bgImage.sprite = Sprite.Create(circleTexture, new Rect(0, 0, 150, 150), new Vector2(0.5f, 0.5f));
        
        // Create Joystick Handle
        GameObject joystickHandle = new GameObject("JoystickHandle");
        joystickHandle.transform.SetParent(joystickBG.transform);
        Image handleImage = joystickHandle.AddComponent<Image>();
        handleImage.color = new Color(0.8f, 0.8f, 0.8f, 0.9f);
        RectTransform handleRect = joystickHandle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(60, 60);
        handleRect.anchoredPosition = Vector2.zero;
        
        // Make handle circular
        Texture2D handleTexture = CreateCircleTexture(30, Color.white);
        handleImage.sprite = Sprite.Create(handleTexture, new Rect(0, 0, 60, 60), new Vector2(0.5f, 0.5f));
        
        // Add TouchJoystick component
        TouchJoystick joystick = joystickBG.AddComponent<TouchJoystick>();
        joystick.joystickBackground = bgRect;
        joystick.joystickHandle = handleRect;
        joystick.joystickRange = 45f;
        
        // Create Ability Button
        GameObject abilityBtn = new GameObject("AbilityButton");
        abilityBtn.transform.SetParent(canvasGO.transform);
        Image btnImage = abilityBtn.AddComponent<Image>();
        btnImage.color = new Color(1, 0.5f, 0, 0.8f);
        Button button = abilityBtn.AddComponent<Button>();
        RectTransform btnRect = abilityBtn.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(80, 80);
        btnRect.anchorMin = new Vector2(1, 0);
        btnRect.anchorMax = new Vector2(1, 0);
        btnRect.anchoredPosition = new Vector2(-80, 80);
        
        // Add MobileUI component
        GameObject mobileUIGO = new GameObject("MobileUIManager");
        MobileUI mobileUI = mobileUIGO.AddComponent<MobileUI>();
        mobileUI.joystick = joystick;
        mobileUI.abilityButton = button;
    }
    
    Texture2D CreateCircleTexture(int radius, Color color)
    {
        int diameter = radius * 2;
        Texture2D texture = new Texture2D(diameter, diameter);
        Color[] pixels = new Color[diameter * diameter];
        
        for (int x = 0; x < diameter; x++)
        {
            for (int y = 0; y < diameter; y++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                pixels[y * diameter + x] = distance <= radius ? color : Color.clear;
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}