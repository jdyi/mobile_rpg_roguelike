using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Glasswake
{
    public sealed class GlasswakeView
    {
        public static readonly Color Ink = Hex("1C1B2A");
        public static readonly Color Panel = Hex("302D45");
        public static readonly Color Tile = Hex("413C58");
        public static readonly Color Rule = Hex("7E758B");
        public static readonly Color Cream = Hex("FAE9C8");
        public static readonly Color Muted = Hex("CBC1BC");
        public static readonly Color Gold = Hex("EEC176");
        public static readonly Color Mint = Hex("A7D6A2");
        public static readonly Color Rose = Hex("F39696");
        private readonly Dictionary<string, Sprite> art = new();
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private readonly RectTransform surface;
        private readonly RectTransform canvasRoot;
        private readonly Image transition;
        private Rect lastSafeArea;
        private Vector2 lastScreenSize;
        private float screenScale = 1;
        private float transitionTime, transitionDuration, transitionOpacity;
        private RectTransform page;

        public GlasswakeView(Transform owner)
        {
            var canvas = new GameObject("Glasswake UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.transform.SetParent(owner, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasRoot = (RectTransform)canvas.transform;
            var backdrop = new GameObject("Letterbox", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasRoot, false);
            var backdropRect = (RectTransform)backdrop.transform;
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = Ink;
            backdrop.GetComponent<Image>().raycastTarget = false;
            surface = new GameObject("Game layout", typeof(RectTransform)).GetComponent<RectTransform>();
            surface.SetParent(canvasRoot, false);
            surface.sizeDelta = new Vector2(1280, 720);
            transition = Box(0, 0, 1280, 720, Ink, surface);
            transition.name = "Screen transition";
            transition.enabled = false;
            Resize();
        }

        public void Resize()
        {
            Rect safe = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            if (size == lastScreenSize && safe == lastSafeArea) return;
            lastScreenSize = size;
            lastSafeArea = safe;
            float pixelsToUnits = canvasRoot.rect.width / Mathf.Max(1, size.x);
            if (pixelsToUnits <= 0) pixelsToUnits = 1;
            screenScale = Mathf.Max(.01f, Mathf.Min(safe.width / 1280, safe.height / 720));
            surface.localScale = Vector3.one * (screenScale * pixelsToUnits);
            var topLeft = safe.center + new Vector2(-640, 360) * screenScale;
            var snap = new Vector2(Mathf.Round(topLeft.x) - topLeft.x, Mathf.Round(topLeft.y) - topLeft.y);
            surface.anchoredPosition = (safe.center + snap - size * .5f) * pixelsToUnits;
        }

        public Vector2 SnapToScreenPixel(Vector2 point) =>
            new Vector2(Mathf.Round(point.x * screenScale), Mathf.Round(point.y * screenScale)) / screenScale;

        public void Reveal(float duration, float opacity)
        {
            transition.transform.SetAsLastSibling();
            transitionDuration = transitionTime = duration;
            transitionOpacity = opacity;
            TickTransition(0);
        }

        public void TickTransition(float dt)
        {
            if (transitionTime <= 0) return;
            transitionTime = Mathf.Max(0, transitionTime - dt);
            float t = transitionTime / transitionDuration;
            transition.enabled = t > 0;
            transition.color = new Color(Ink.r, Ink.g, Ink.b, transitionOpacity * t * t);
        }

        public void Clear()
        {
            if (page != null)
            {
                page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(page.gameObject);
            }
            page = RectAt("Screen", 0, 0, 1280, 720, surface);
        }

        public RectTransform RectAt(string name, float x, float y, float w, float h, Transform parent = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent != null ? parent : page, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public Image Box(float x, float y, float w, float h, Color color, Transform parent = null)
        {
            var image = RectAt("Panel", x, y, w, h, parent).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        public void Frame(float x, float y, float w, float h, Color edge, Color fill, Transform parent = null)
        {
            Box(x + 3, y, w - 6, h, edge, parent);
            Box(x, y + 3, w, h - 6, edge, parent);
            Box(x + 3, y + 3, w - 6, h - 6, fill, parent);
        }

        public Text Label(string content, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, Transform parent = null)
        {
            var text = RectAt(content, x, y, w, h, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = align;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        public Image Picture(string id, float x, float y, float w, float h, Transform parent = null,
            bool preserveAspect = true)
        {
            var image = RectAt(id, x, y, w, h, parent).gameObject.AddComponent<Image>();
            image.sprite = SpriteFor(id);
            image.enabled = image.sprite != null;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            return image;
        }

        public static Texture2D PixelTexture(string id)
        {
            var texture = Resources.Load<Texture2D>("Glasswake/Pixel/" + id);
            if (texture != null)
                texture.filterMode = FilterMode.Point;
            return texture;
        }

        public Sprite SpriteFor(string id)
        {
            if (!art.TryGetValue(id, out Sprite sprite))
            {
                var texture = PixelTexture(id);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                        100, 0, SpriteMeshType.FullRect);
                art.Add(id, sprite);
            }
            return sprite;
        }

        public Sprite GearFrame(string id, int tier, int facing, bool stepping)
        {
            string atlasId = "gear_" + id + "_" + tier;
            int frame = facing * 2 + (stepping ? 1 : 0);
            string key = atlasId + "/" + frame;
            if (art.TryGetValue(key, out Sprite sprite)) return sprite;

            var texture = PixelTexture(atlasId);
            if (texture != null && texture.width % 6 == 0)
            {
                int width = texture.width / 6;
                sprite = Sprite.Create(texture, new Rect(frame * width, 0, width, texture.height),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            art.Add(key, sprite);
            return sprite;
        }

        public Sprite MotionFrame(string id, MotionPose pose, int frame)
        {
            const int columns = 4, rows = 8;
            if ((int)pose >= rows) return null;
            string key = "motion_" + id + "/" + (int)pose + "/" + frame;
            if (art.TryGetValue(key, out Sprite sprite)) return sprite;
            var texture = PixelTexture("motion_" + id);
            if (texture != null && texture.width % columns == 0 && texture.height % rows == 0)
            {
                int width = texture.width / columns, height = texture.height / rows;
                sprite = Sprite.Create(texture, new Rect(frame * width, (rows - 1 - (int)pose) * height, width, height),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            art.Add(key, sprite);
            return sprite;
        }

        public Button Action(string name, float x, float y, float w, float h, Action pressed,
            bool primary = false, Transform parent = null)
        {
            var image = Box(x, y, w, h, primary ? Gold : Tile, parent);
            image.name = name;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation {mode = Navigation.Mode.None};
            if (pressed != null)
                button.onClick.AddListener(() => pressed());
            if (!string.IsNullOrEmpty(name))
                Label(name, 5, 0, w - 10, h, 19, primary ? Ink : Cream, TextAnchor.MiddleCenter, true, image.transform);
            return button;
        }

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color result);
            return result;
        }
    }

    public sealed class DirectionPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public Vector2 Direction { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);
        public void OnPointerUp(PointerEventData eventData) => Direction = Vector2.zero;
        private void OnDisable() => Direction = Vector2.zero;

        public void OnDrag(PointerEventData eventData)
        {
            RectTransform rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 point))
                return;
            Vector2 offset = point - rect.rect.center;
            Direction = offset.sqrMagnitude > 150 ? offset.normalized : Vector2.zero;
        }
    }
}
