using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Glasswake
{
    // Color the actual rendered glyphs so the plain text, wrapping and button events stay intact.
    public sealed class KeywordText : Text
    {
        internal sealed class Term
        {
            public readonly string Name, Meaning;
            public readonly Color Tint;
            public Term(string name, string meaning, string hex)
            {
                Name = name;
                Meaning = meaning;
                Tint = GlasswakeView.Hex(hex);
            }
        }

        private static readonly Dictionary<string, Term> Terms = new(System.StringComparer.OrdinalIgnoreCase);
        private static readonly Regex Words;

        static KeywordText()
        {
            void Add(string name, string meaning, string tint, params string[] aliases)
            {
                var term = Terms[name] = new Term(name, meaning, tint);
                foreach (string alias in aliases) Terms[alias] = term;
            }
            const string blue = "84DFFF", gold = "FFCA70", red = "FF9983", green = "9CE69F", violet = "D8B2FF";
            Add("Ward", "Absorbs damage before you lose HP. Each point blocks 1 damage.", blue);
            Add("Recovering", "After Break makes an enemy skip a turn, it is recovering until it acts again.", gold);
            Add("Break", "Hits drain this meter. At zero, the foe takes extra damage and skips its next action.", gold, "Broken", "Breaks", "Breaking");
            Add("Guard", "Take about a quarter of normal damage this round. The Guard command also restores 1 Focus.", blue, "Guarding");
            Add("Focus", "Spend it on skills. The Guard command restores 1. Start each battle with fresh Focus.", gold);
            Add("Mana", "Powers spells. Mana carries between battles. Recover it with blue bottles or rest.", blue);
            Add("Burn", "Take fire damage each round. The number is the damage per round.", red, "Burning", "Burns");
            Add("Poison", "Take damage each round. Venom Burst consumes Poison for extra power.", green, "Poisoned", "Poisons");
            Add("Chill", "Reduces Speed. Some ice skills can freeze a chilled foe.", blue, "Chilled", "Chills");
            Add("Frozen", "Slows the foe. Shatter the ice with Icebreaker for extra damage and Break.", blue, "Freeze", "Freezes");
            Add("Haste", "Raises Speed so you can act earlier in the turn order.", green, "Hasted");
            Add("Weaken", "Reduces the power of attacks and skills.", red, "Weakened", "Weakens");
            Add("Exposed", "Each hit deals extra damage equal to the number shown.", gold, "Expose", "Exposes");
            Add("Regen", "Restores HP each round while the character is alive.", green, "Regeneration");
            Add("Resolve", "Blocks the next harmful status, then wears off.", violet);
            Add("Counter", "Strike back when hit. Some counters require Guard or a dodge.", gold, "Counters");
            Add("Critical hit", "Deals 50% extra damage. Crit is your chance to land one.", gold, "Crit", "Critical", "Critical hits");
            Add("Life steal", "Heals you for a share of the damage you deal.", green, "Leech");
            Add("Dodge", "Chance to avoid a normal attack and take no damage.", green, "Dodging");
            Add("Armor", "Reduces incoming damage. Magic attacks use half your Armor.", blue);
            Add("Luck", "Higher party Luck improves your chances of rare rewards.", violet);
            Words = new Regex(@"\b(?:" + string.Join("|", Terms.Keys) + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        internal GlasswakeView Owner;
        private readonly List<(Rect bounds, Term term)> spans = new();
        private string rendered;

        protected override void OnDisable()
        {
            Owner?.Keywords.Remove(this);
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            if (Owner == null) return;
            spans.Clear();
            rendered = text;
            var vertex = new UIVertex();
            // Legacy Text emits one quad per visible glyph, omitting spaces and line breaks.
            int cursor = 0, glyph = 0;
            for (var word = Words.Match(rendered); word.Success; word = word.NextMatch())
            {
                var term = Terms[word.Value];
                var tint = color.grayscale < .32f ? term.Tint * .35f : term.Tint;
                Rect bounds = default;
                for (; cursor < word.Index; cursor++)
                    if (!char.IsWhiteSpace(rendered[cursor])) glyph++;
                for (; cursor < word.Index + word.Length && (glyph + 1) * 4 <= mesh.currentVertCount; cursor++)
                {
                    if (char.IsWhiteSpace(rendered[cursor])) continue;
                    int i = glyph++;
                    mesh.PopulateUIVertex(ref vertex, i * 4);
                    float y = vertex.position.y;
                    if (bounds.height > 0 && y < bounds.yMin - 2)
                    {
                        spans.Add((bounds, term));
                        bounds = default;
                    }
                    for (int v = i * 4; v < i * 4 + 4; v++)
                    {
                        mesh.PopulateUIVertex(ref vertex, v);
                        var point = vertex.position;
                        if (v == i * 4 && bounds.height == 0) bounds = new Rect(point, Vector2.zero);
                        bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, point.x), Mathf.Min(bounds.yMin, point.y),
                            Mathf.Max(bounds.xMax, point.x), Mathf.Max(bounds.yMax, point.y));
                        tint.a = vertex.color.a / 255f;
                        vertex.color = tint;
                        mesh.SetUIVertex(vertex, v);
                    }
                }
                if (bounds.height > 0) spans.Add((bounds, term));
            }
            if (spans.Count > 0) Owner.Keywords.Add(this);
            else Owner.Keywords.Remove(this);
        }

        internal Term At(Vector2 screen, float padding)
        {
            if (text != rendered || canvasRenderer.cull || canvasRenderer.GetInheritedAlpha() < .1f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, null, out var local)) return null;
            foreach (var span in spans)
            {
                Rect box = span.bounds;
                box.size += Vector2.one * (2 * padding);
                box.position -= Vector2.one * padding;
                if (box.Contains(local) && Raycast(screen, null)) return span.term;
            }
            return null;
        }
    }

    public sealed partial class GlasswakeView
    {
        internal readonly HashSet<KeywordText> Keywords = new();
        private RectTransform tip;
        private Text tipTitle, tipBody;
        private Image tipBar, releaseShield;
        private KeywordText.Term hovered;
        private float hoverStart;
        private bool touching;

        private void MakeTip()
        {
            releaseShield = Box(0, 0, 1280, 720, Color.clear, surface);
            releaseShield.raycastTarget = true;
            releaseShield.enabled = false;
            tip = RectAt("Keyword help", 0, 0, 402, 140, surface);
            RoundedBox(3, 5, 402, 140, new Color(0, 0, 0, .48f), tip);
            Frame(0, 0, 402, 140, Rule, Ink, tip);
            tipBar = Box(18, 18, 5, 24, Gold, tip);
            tipTitle = Label("", 34, 12, 345, 34, 23, Gold, bold: true, parent: tip, glossary: false);
            tipBody = Label("", 19, 50, 364, 80, 19, Cream, TextAnchor.UpperLeft, parent: tip, glossary: false);
        }

        private void HideTip()
        {
            hovered = null;
            if (tip == null) return;
            tip.gameObject.SetActive(false);
            if (!touching) releaseShield.enabled = false;
        }

        internal void UpdateTip(Transform overlay)
        {
            var finger = Touchscreen.current?.primaryTouch;
            bool pressed = finger != null && finger.press.isPressed;
            if (touching != pressed)
            {
                touching = pressed;
                HideTip();
                if (!pressed) return;
            }
            if ((Mouse.current == null && !pressed) || transition.enabled || !Application.isFocused)
            {
                HideTip();
                return;
            }
            Vector2 screen = pressed ? finger.position.ReadValue() : Mouse.current.position.ReadValue();
            KeywordText.Term current = null;
            int depth = -1;
            foreach (var label in Keywords)
            {
                if (overlay != null && !label.transform.IsChildOf(overlay)) continue;
                if (label.depth <= depth) continue;
                var term = label.At(screen, pressed ? 8 : 2);
                if (term == null) continue;
                current = term;
                depth = label.depth;
            }
            if (current != hovered)
            {
                HideTip();
                hovered = current;
                hoverStart = Time.unscaledTime;
            }
            if (current == null || Time.unscaledTime - hoverStart < (pressed ? .38f : .12f)) return;
            if (tip == null) MakeTip();
            if (!tip.gameObject.activeSelf || tipTitle.text != current.Name)
            {
                tipTitle.text = current.Name;
                tipBar.color = tipTitle.color = current.Tint;
                tipBody.text = current.Meaning;
                // A held finger must release over the shield instead of activating the skill underneath.
                releaseShield.enabled = pressed;
                if (pressed) releaseShield.transform.SetAsLastSibling();
                tip.SetAsLastSibling();
                tip.gameObject.SetActive(true);
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, screen, null, out var point);
            float x = point.x + 640, y = 360 - point.y;
            float gap = pressed ? 65 : 26;
            tip.anchoredPosition = new Vector2(Mathf.Clamp(x - 201, 10, 868),
                -(y > 150 + gap ? y - gap - 140 : y + gap));
        }
    }
}
