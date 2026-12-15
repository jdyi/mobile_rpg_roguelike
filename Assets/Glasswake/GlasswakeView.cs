using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Glasswake
{
    public sealed partial class GlasswakeView
    {
        public static readonly Color Ink = Hex("201B25");
        public static readonly Color Panel = Hex("302B39");
        public static readonly Color Tile = Hex("484052");
        public static readonly Color Rule = Hex("8A7680");
        public static readonly Color Cream = Hex("F4E5C7");
        public static readonly Color Muted = Hex("C6CAD3");
        public static readonly Color Gold = Hex("F1C47F");
        public static readonly Color Mint = Hex("9ED9B3");
        public static readonly Color Rose = Hex("F69D92");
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
        private Outline menuFocus;
        private static Sprite roundedTile;
        private static Sprite radialFalloff;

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

        public void Clear(RectTransform retained = null)
        {
            HideTip();
            ClearMenuFocus();
            transitionTime = 0;
            transition.enabled = false;
            if (retained != null) retained.SetParent(surface, false);
            if (page != null)
            {
                page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(page.gameObject);
            }
            page = RectAt("Screen", 0, 0, 1280, 720, surface);
            if (retained != null) retained.SetParent(page, false);
        }

        public void ClearMenuFocus()
        {
            if (menuFocus == null) return;
            menuFocus.enabled = false;
            UnityEngine.Object.Destroy(menuFocus);
            menuFocus = null;
        }

        public void NavigateMenu(Transform overlay, Vector2 direction, bool submit, int cycle, bool confirmDefault)
        {
            var choices = (overlay != null ? overlay : page).GetComponentsInChildren<Button>().Where(button => button.IsInteractable()).ToArray();
            if (choices.Length == 0) return;
            var previous = menuFocus == null ? null : menuFocus.GetComponent<Button>();
            int previousIndex = Array.IndexOf(choices, previous);
            if (submit && (previousIndex >= 0 || confirmDefault))
            {
                choices[Math.Max(0, previousIndex)].onClick.Invoke();
                return;
            }
            var next = choices[0];
            if (cycle != 0)
            {
                int index = previousIndex < 0 ? (cycle > 0 ? 0 : choices.Length - 1)
                    : (previousIndex + choices.Length + cycle) % choices.Length;
                next = choices[index];
            }
            else if (previousIndex >= 0 && direction != Vector2.zero)
            {
                next = previous;
                float best = float.PositiveInfinity;
                Vector2 origin = ((RectTransform)previous.transform).TransformPoint(((RectTransform)previous.transform).rect.center);
                foreach (var choice in choices)
                {
                    var rect = (RectTransform)choice.transform;
                    Vector2 delta = (Vector2)rect.TransformPoint(rect.rect.center) - origin;
                    float forward = Vector2.Dot(delta, direction);
                    if (forward <= 0) continue;
                    float sideways = Mathf.Abs(Vector2.Dot(delta, Vector2.Perpendicular(direction)));
                    float score = forward + sideways * 2;
                    if (score >= best) continue;
                    best = score;
                    next = choice;
                }
            }
            if (next == previous) return;
            ClearMenuFocus();
            menuFocus = next.gameObject.AddComponent<Outline>();
            menuFocus.effectColor = Cream;
            menuFocus.effectDistance = new Vector2(3, -3);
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
            RoundedBox(x, y, w, h, edge, parent);
            RoundedBox(x + 2, y + 2, w - 4, h - 4, fill, parent);
        }

        public Image RoundedBox(float x, float y, float w, float h, Color color, Transform parent = null)
        {
            var image = Box(x, y, w, h, color, parent);
            if (roundedTile == null) roundedTile = MakeMask("Rounded selection", 24, 10,
                (px, py) => Mathf.Clamp01(10.3f - new Vector2(Mathf.Max(0, Mathf.Abs(px) - 2),
                    Mathf.Max(0, Mathf.Abs(py) - 2)).magnitude));
            image.sprite = roundedTile;
            image.type = Image.Type.Sliced;
            return image;
        }

        public Image Glow(float x, float y, float w, float h, Color color, Transform parent = null)
        {
            var image = Box(x, y, w, h, color, parent);
            if (radialFalloff == null) radialFalloff = MakeMask("Light falloff", 96, 0, (px, py) =>
            {
                float edge = 1 - Mathf.Clamp01(new Vector2(px, py).magnitude / 47);
                return edge * edge;
            });
            image.sprite = radialFalloff;
            return image;
        }

        private static Sprite MakeMask(string name, int size, int border, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color32(255, 255, 255,
                    (byte)Mathf.RoundToInt(255 * alpha(x + .5f - size * .5f, y + .5f - size * .5f)));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        public Text Label(string content, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, Transform parent = null, bool glossary = true)
        {
            var obj = RectAt(content, x, y, w, h, parent).gameObject;
            Text text = glossary ? obj.AddComponent<KeywordText>() : obj.AddComponent<Text>();
            if (text is KeywordText label) label.Owner = this;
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

        private readonly Dictionary<Sprite, float> soleMargins = new();
        private Dictionary<string, int[]> soleRows;

        private void RegisterSole(Sprite sprite, string texture, int cell)
        {
            if (soleRows == null)
                soleRows = Resources.Load<TextAsset>("Glasswake/Pixel/sole_offsets").text
                    .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Split(',')).ToDictionary(row => row[0], row => row.Skip(2).Select(int.Parse).ToArray());
            if (soleRows.TryGetValue(texture, out var offsets) && cell < offsets.Length)
                soleMargins[sprite] = offsets[cell] / sprite.rect.height;
        }

        public float SoleMargin(Sprite sprite) => soleMargins.TryGetValue(sprite, out float margin) ? margin : 1f / 28;

        public Sprite SpriteFor(string id)
        {
            if (!art.TryGetValue(id, out Sprite sprite))
            {
                var texture = PixelTexture(id);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                        100, 0, SpriteMeshType.FullRect);
                if (sprite != null) RegisterSole(sprite, id, 0);
                art.Add(id, sprite);
            }
            return sprite;
        }

        public const int PartyFrames = 8;
        private const int PartyRows = 9;

        public Sprite GearFrame(string id, int tier, MotionPose pose, int frame) =>
            AtlasFrame("gear_" + id + "_" + tier, PartyFrames, PartyRows, (int)pose, frame);

        public Sprite MotionFrame(string id, MotionPose pose, int frame) =>
            AtlasFrame("motion_" + id, PartyFrames, PartyRows, (int)pose, frame);

        public Sprite AtlasFrame(string id, int columns, int rows, int row, int frame)
        {
            if (row < 0 || row >= rows || frame < 0 || frame >= columns) return null;
            string key = id + "/" + row + "/" + frame;
            if (art.TryGetValue(key, out Sprite sprite)) return sprite;
            var texture = PixelTexture(id);
            if (texture != null && texture.width % columns == 0 && texture.height % rows == 0)
            {
                int width = texture.width / columns, height = texture.height / rows;
                sprite = Sprite.Create(texture, new Rect(frame * width, (rows - 1 - row) * height, width, height),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            if (sprite != null) RegisterSole(sprite, id, row * columns + frame);
            art.Add(key, sprite);
            return sprite;
        }

        public Button Action(string name, float x, float y, float w, float h, Action pressed,
            bool primary = false, Transform parent = null)
        {
            var image = RoundedBox(x, y, w, h, primary ? Gold : Tile, parent);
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
        private const float Radius = 49;
        private RectTransform ring, knob;
        private int? pointer;
        private Vector2 origin, center;
        public Vector2 Direction { get; private set; }

        public void SetGraphics(RectTransform baseRing, RectTransform thumb)
        {
            ring = baseRing;
            knob = thumb;
            ResetPad();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointer.HasValue || !LocalPoint(eventData, out origin)) return;
            pointer = eventData.pointerId;
            eventData.useDragThreshold = false;
            var size = ((RectTransform)transform).sizeDelta;
            center = new Vector2(Mathf.Clamp(origin.x, Radius, size.x - Radius), Mathf.Clamp(origin.y, -size.y + Radius, -Radius));
            PlaceGraphics(Vector2.zero);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointer == eventData.pointerId) ResetPad();
        }

        private void OnDisable() => ResetPad();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetPad();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetPad();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId || !LocalPoint(eventData, out var point)) return;
            var movement = Vector2.ClampMagnitude((point - origin) / Radius, 1);
            Direction = movement.sqrMagnitude > .0196f ? movement : Vector2.zero;
            PlaceGraphics(movement * Radius);
        }

        private bool LocalPoint(PointerEventData eventData, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                eventData.position, eventData.pressEventCamera, out point);

        private void ResetPad()
        {
            pointer = null;
            Direction = Vector2.zero;
            var size = ((RectTransform)transform).sizeDelta;
            center = new Vector2(size.x * .42f, -size.y * .55f);
            PlaceGraphics(Vector2.zero);
        }

        private void PlaceGraphics(Vector2 movement)
        {
            if (ring == null || knob == null) return;
            ring.anchoredPosition = center + new Vector2(-ring.sizeDelta.x, ring.sizeDelta.y) / 2;
            knob.anchoredPosition = center + movement + new Vector2(-knob.sizeDelta.x, knob.sizeDelta.y) / 2;
        }
    }
}
