using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private const float BattlefieldHeight = 503;
        private static readonly Color BattleFace = Hex("26212C");
        private static readonly Color BattleEdge = Hex("826E69");
        private static readonly Color BattleRow = Hex("37303E");
        private static readonly Color BattleSelection = Hex("5B4436");
        private static readonly Color BattleThreat = Hex("573440");
        private static readonly Color BattleMana = Hex("98C9EF");
        private readonly List<Image> targetAccents = new();
        private readonly List<(Image Back, Image Accent, Text Name, Text Vitals, Text State, Image Health)> battleParty = new();
        private Button fleeButton, repeatButton;
        private int battleSpeed = 1;
        private void RepeatOrFinish()
        {
            if (rulesOverlay != null || battle.Selecting == null) return;
            if (battle.Finish()) { WinBattle(); return; }
            battle.RepeatRound();
            responseAt = Time.unscaledTime + .12f;
            RefreshBattle();
        }

        private RectTransform InsetPanel(float x, float y, float width, float height, Transform parent = null, Color? accent = null)
        {
            var root = ui.RectAt("Inset panel", x, y, width, height, parent);
            var edge = accent ?? BattleEdge;
            ui.RoundedBox(0, 0, width, height, edge, root);
            ui.RoundedBox(2, 2, width - 4, height - 4, BattleFace, root);
            ui.Box(5, 3, width - 10, 2, BattleRow, root);
            ui.Box(12, 0, 30, 2, accent ?? Gold, root);
            ui.Box(width - 42, height - 2, 30, 2, edge, root);
            return root;
        }

        private void DrawBattlefield()
        {
            ui.Box(0, 0, 1280, 720, Hex("1A161F"));
            var scenery = ui.RectAt("Battlefield", 0, 0, FieldWidth, BattlefieldHeight).gameObject.AddComponent<RawImage>();
            scenery.texture = ui.SpriteFor(Arena)?.texture;
            scenery.raycastTarget = false;
            if (scenery.texture != null)
            {
                float nativeHeight = FieldWidth * scenery.texture.height / scenery.texture.width;
                // Anchor the ground at the bottom and extend the top edge of the pixel sky.
                scenery.uvRect = new Rect(0, 0, 1, BattlefieldHeight / nativeHeight);
            }
            bool haunted = specialFight != null;
            ui.Box(0, 0, FieldWidth, BattlefieldHeight, haunted
                ? new Color(.16f, .10f, .29f, .38f) : new Color(.14f, .10f, .25f, .13f));
            ui.Glow(703, 104, 540, 390, new Color(1, .70f, .38f, .30f));
            ui.Glow(20, 65, 730, 430, haunted
                ? new Color(.52f, .36f, .91f, .61f) : new Color(.50f, .64f, 1, .18f));
            battleHaze = haunted
                ? ui.Glow(32, 225, 700, 225, new Color(.52f, .34f, .71f, .42f)) : null;
            encounterMist = haunted
                ? ui.Glow(65, 316, 810, 121, new Color(.43f, .66f, .68f, .27f)) : null;
            ui.Picture("battle_veil", 0, BattlefieldHeight - 152, FieldWidth, 152, preserveAspect: false);
        }

        private void DrawBattleOverlays()
        {
            var overlay = ui.RectAt("Battle overlays", 0, 0, FieldWidth, 74);
            var speed = BattleUtility(battleSpeed + "x", 750, 17, 62, 48, () => { }, overlay);
            speed.onClick.AddListener(() =>
            {
                battleSpeed = battleSpeed % 3 + 1;
                speed.GetComponentInChildren<Text>().text = battleSpeed + "x";
            });
            battleHelpButton = BattleUtility("Battle help", ManualEncounter ? 926 : 820, 17, 114, 48, ShowBattleHelp, overlay);
            autoLabel = null;
            if (!ManualEncounter)
            {
                var autoButton = BattleUtility("", 940, 17, 114, 48, ToggleAuto, overlay);
                autoButton.name = "Toggle auto battle";
                autoLabel = ui.Label("", 0, 0, 114, 48, 16, Cream, TextAnchor.MiddleCenter, true, autoButton.transform);
            }

            var timer = InsetPanel(1066, 13, 192, 56, overlay, ManualEncounter ? Rose : Gold);
            forecast = null;
            if (boss)
                ui.Label("GATE SEALED", 10, 0, 172, 56, 18, Rose, TextAnchor.MiddleCenter, true, timer);
            else
            {
                forecast = ui.Label("", 9, 4, 174, 21, 12, Muted, TextAnchor.MiddleCenter, parent: timer);
                clock = ui.Label("", 9, 22, 174, 29, 25, Cream, TextAnchor.MiddleCenter, true, timer);
                UpdateClock();
            }

            var rail = InsetPanel(22, 17, 720, 48, overlay);
            ui.Label("TURN ORDER", 14, 0, 99, 48, 14, Muted, bold: true, parent: rail);
            ui.Box(114, 12, 1, 24, BattleEdge, rail);
            roundLabel = ui.Label("", 623, 0, 92, 48, 16, Gold, TextAnchor.MiddleRight, true, rail);
            turnOrder.Clear();
            for (int i = 0; i < battle.Enemies.Length + run.Active.Count; i++)
            {
                var marker = ui.Box(124 + 41 * i, 8, 35, 32, BattleFace, rail);
                var portrait = ui.Picture("", 4, 0, 27, 28, marker.transform);
                var team = ui.Box(7, 29, 21, 2, Gold, marker.transform);
                turnOrder.Add((marker, portrait, team));
            }
        }

        private void DrawBattleConsole(bool grid)
        {
            var chronicle = InsetPanel(65, 478, 1150, 39);
            ui.Label("COMBAT", 14, 0, 88, 39, 12, Gold, bold: true, parent: chronicle);
            ui.Box(99, 9, 1, 21, BattleEdge, chronicle);
            combatLog = ui.Label("", 112, 0, 1024, 39, 15, Cream, parent: chronicle);

            InsetPanel(22, 524, 354, 178, accent: Rose);
            ui.Label("ENEMIES", 35, 528, 295, 22, 14, Rose, bold: true);
            DrawBattleTargets(grid);

            InsetPanel(384, 524, 379, 178, accent: Mint);
            ui.Label("PARTY", 398, 528, 330, 22, 14, Mint, bold: true);
            DrawBattleParty();

            InsetPanel(771, 524, 487, 178, accent: Gold);
            ui.Label("ORDERS", 787, 528, 237, 21, 14, Gold, bold: true);
            attackButton = DrawOrderButton("Attack", "1", "order_attack", 553, Gold, Order.Attack);
            skillButton = DrawOrderButton("Skills", "2", "order_skill", 600, BattleMana, Order.Skill);
            guardButton = DrawOrderButton("Guard", "3", "order_guard", 647, Mint, Order.Guard);
            ui.Box(1026, 553, 1, 135, BattleEdge);
            battleAdvice = ui.Label("", 1042, 551, 195, 48, 14, Muted);
            repeatButton = BattleUtility("Repeat last round", 1042, 602, 196, 39, RepeatOrFinish);
            backButton = BattleUtility("Undo", 1042, 647, 83, 40, UndoOrder);
            fleeButton = ManualEncounter ? null : BattleUtility("Flee", 1133, 647, 105, 40, ShowRetreat);
            if (ManualEncounter) ui.Label("No retreat", 1133, 647, 105, 40, 14, Muted, TextAnchor.MiddleCenter);
        }

        private void DrawBattleTargets(bool grid)
        {
            targets.Clear();
            targetStates.Clear();
            targetHealth.Clear();
            targetBreakBars.Clear();
            targetAccents.Clear();
            bool compact = battle.Enemies.Length >= 4;
            int width = grid ? 162 : 332, height = compact ? 32 : 43;
            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                var enemy = battle.Enemies[i];
                var button = ui.Action("", 33 + (grid ? i / 4 * 168 : 0), 552 + i % 4 * (height + 3), width, height, () => ChooseTarget(enemy));
                button.name = "Target " + enemy.Definition.name;
                targetAccents.Add(ui.Box(2, 7, 2, height - 14, BattleEdge, button.transform));
                int lineHeight = compact ? 17 : 21;
                const int healthWidth = 72, compactHealthWidth = 45;
                ui.Label("", 8, 0, width - (grid ? 16 : 21 + healthWidth), lineHeight, grid ? 13 : 16,
                    Cream, bold: true, parent: button.transform);
                targetHealth.Add(grid
                    ? ui.Label("", width - 8 - compactHealthWidth, lineHeight, compactHealthWidth, 12, 11,
                        Cream, TextAnchor.MiddleRight, parent: button.transform)
                    : ui.Label("", width - 8 - healthWidth, 0, healthWidth, lineHeight, 16,
                        Cream, TextAnchor.MiddleRight, parent: button.transform));
                targetStates.Add(ui.Label("", 8, lineHeight, width - 16 - (grid ? compactHealthWidth + 4 : 0),
                    compact ? 12 : 15, grid ? 11 : 13, Muted, parent: button.transform));
                ui.Box(9, height - 3, width - 18, 3, Ink, button.transform);
                targetBreakBars.Add(ui.Box(9, height - 3, width - 18, 3, Gold, button.transform));
                targets.Add(button);
            }
        }

        private void DrawBattleParty()
        {
            battleParty.Clear();
            for (int i = 0; i < run.Active.Count; i++)
            {
                var back = ui.RoundedBox(395, 552 + i * 35, 357, 32, BattleRow);
                var root = back.transform;
                var accent = ui.Box(2, 7, 2, 18, BattleEdge, root);
                ui.Picture(run.Active[i].Character.art, 7, 1, 27, 29, root);
                var name = ui.Label("", 39, 0, 116, 18, 16, Cream, bold: true, parent: root);
                var vitals = ui.Label("", 152, 0, 195, 18, 13, Cream, TextAnchor.MiddleRight, parent: root);
                var state = ui.Label("", 39, 16, 189, 15, 12, Muted, parent: root);
                state.resizeTextForBestFit = true;
                state.resizeTextMinSize = 10;
                state.resizeTextMaxSize = 12;
                ui.Box(231, 23, 115, 4, Ink, root);
                var health = ui.Box(231, 23, 115, 4, Mint, root);
                battleParty.Add((back, accent, name, vitals, state, health));
            }
        }

        private void RefreshPartyStatus(int index, PartyMember ally, bool active, bool threatened)
        {
            var row = battleParty[index];
            row.Back.color = active ? BattleSelection : threatened ? BattleThreat : BattleRow;
            row.Accent.color = active ? Gold : threatened ? Rose : BattleEdge;
            row.Name.text = ally.Name;
            row.Name.color = active ? Gold : ally.Health > 0 ? Cream : Rose;
            int maximum = ally.MaxHealth();
            row.Vitals.text = $"{ally.Health} of {maximum} HP" +
                (ally.MaxMana > 0 ? $"   {ally.Mana} MP" : "") +
                (ally.MaxFocus > 0 ? $"   {battle.Focus(ally)} Focus" : "");
            string order = battle.Resolving ? null : battle.PlannedAction(ally);
            string state = threatened ? "Special incoming" : battle.StateText(ally);
            if (ally.Health <= 0) state = "Fallen";
            else if (order != null) state = threatened ? order + "  ·  Special incoming" : order;
            row.State.text = order != null ? state : $"Lv. {ally.Level}" + (state.Length > 0 ? " · " + state : "");
            row.State.color = threatened ? Rose : Muted;
            row.Health.rectTransform.sizeDelta = new Vector2(115 * Mathf.Clamp01(ally.Health / (float)maximum), 4);
            row.Health.color = ally.Health * 3 <= maximum ? Rose : Mint;
        }

        private Button DrawOrderButton(string title, string shortcut, string icon, float y, Color accent, Order order)
        {
            var button = BattleUtility("", 787, y, 225, 40, () => QueueOrder(order));
            button.name = title;
            var root = button.transform;
            ui.Box(2, 8, 2, 24, accent, root);
            ui.Picture(icon, 11, 7, 26, 26, root);
            ui.Label(title, 46, 0, 131, 40, 19, Cream, bold: true, parent: root);
            ui.Label(shortcut, 185, 0, 25, 40, 13, accent, TextAnchor.MiddleCenter, parent: root);
            return button;
        }

        private Button BattleUtility(string title, float x, float y, float width, float height, System.Action action, Transform parent = null)
        {
            var button = ui.Action(title, x, y, width, height, action, parent: parent);
            ((Image)button.targetGraphic).color = BattleRow;
            if (title.Length > 0) button.GetComponentInChildren<Text>().fontSize = 16;
            ui.Box(10, height - 2, width - 20, 1, BattleEdge, button.transform);
            return button;
        }

        private bool CanRetreat => phase == Phase.Battle && !ManualEncounter && battle.Selecting != null;

        private void ShowRetreat()
        {
            if (!CanRetreat || rulesOverlay != null) return;
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.05f, .06f, .11f, .87f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var panel = InsetPanel(331, 217, 618, 286, scrim.transform, Gold);
            ui.Label("RETREAT", 28, 19, 560, 24, 15, Gold, bold: true, parent: panel);
            ui.Label("Return to the field?", 28, 45, 560, 50, 33, Cream, bold: true, parent: panel);
            ui.Label("The gate timer stays where it is. Your party keeps its current HP and Mana.", 28, 104, 550, 60, 20, Muted,
                TextAnchor.UpperLeft, parent: panel);
            BattleUtility("Stay and fight", 28, 202, 258, 53, CloseBattleHelp, panel);
            ui.Action("Flee battle", 304, 202, 285, 53, Retreat, true, panel);
        }

        private void Retreat()
        {
            if (!CanRetreat) return;
            approachingSpecial = specialFight = null;
            approaching = null;
            battle = null;
            battleArena = null;
            autoBattle = false;
            ResetEncounter(retreat: true);
            fieldNotice = "Escaped. Gate time preserved.";
            Open(Phase.Field);
        }
    }
}
