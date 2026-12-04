using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private static readonly Color BattleFace = Hex("1B2236");
        private static readonly Color BattleEdge = Hex("53627A");
        private static readonly Color BattleRow = Hex("252F46");
        private static readonly Color BattleSelection = Hex("493D38");
        private static readonly Color BattleThreat = Hex("422E41");
        private static readonly Color BattleMana = Hex("98C9EF");
        private readonly List<Image> targetAccents = new();
        private readonly List<(Image Back, Image Accent, Text Name, Text Vitals, Text State, Image Health)> battleParty = new();
        private Button fleeButton;

        private RectTransform InsetPanel(float x, float y, float width, float height, Transform parent = null, Color? accent = null)
        {
            var root = ui.RectAt("Inset panel", x, y, width, height, parent);
            var edge = accent ?? BattleEdge;
            ui.Box(5, 0, width - 10, height, edge, root);
            ui.Box(0, 5, width, height - 10, edge, root);
            ui.Box(5, 2, width - 10, height - 4, BattleFace, root);
            ui.Box(2, 5, width - 4, height - 10, BattleFace, root);
            ui.Box(9, 0, 34, 2, accent ?? Gold, root);
            ui.Box(width - 43, height - 2, 34, 2, edge, root);
            return root;
        }

        private void DrawBattleHeader()
        {
            ui.Box(0, 0, 1280, 720, Hex("121726"));
            string kind = boss ? "GATE BOSS" : specialFight != null ? "SPECIAL ENCOUNTER" : "WILD ENCOUNTER";
            ui.Label(kind + "   /   LV " + battle.Enemies[0].Level, 24, 10, 680, 22, 14, ManualEncounter ? Rose : Gold, bold: true);
            ui.Label(ManualEncounter ? battle.Enemies[0].Definition.name : run.CurrentWave.region + " · " + encounterTerrain,
                22, 32, 699, 46, 33, Cream, bold: true);
            battleHelpButton = BattleUtility("Battle help", 738, 29, 128, 44, ShowBattleHelp);
            autoLabel = null;
            if (!ManualEncounter)
            {
                var autoButton = BattleUtility("", 874, 29, 108, 44, ToggleAuto);
                autoButton.name = "Toggle auto battle";
                autoLabel = ui.Label("", 0, 0, 108, 44, 16, Cream, TextAnchor.MiddleCenter, true, autoButton.transform);
            }

            var timer = InsetPanel(1000, 13, 258, 61, accent: ManualEncounter ? Rose : Gold);
            forecast = null;
            if (boss)
                ui.Label("GATE SEALED", 10, 0, 238, 61, 19, Rose, TextAnchor.MiddleCenter, true, timer);
            else
            {
                forecast = ui.Label("", 15, 5, 228, 22, 13, Muted, TextAnchor.MiddleRight, parent: timer);
                clock = ui.Label("", 15, 25, 228, 31, 26, Cream, TextAnchor.MiddleRight, true, timer);
                UpdateClock();
            }

            var rail = InsetPanel(22, 82, 1236, 42);
            ui.Label("TURN ORDER", 15, 0, 128, 42, 15, Muted, bold: true, parent: rail);
            ui.Box(140, 10, 1, 22, BattleEdge, rail);
            roundLabel = ui.Label("", 1049, 0, 169, 42, 17, Gold, TextAnchor.MiddleRight, true, rail);
            turnOrder.Clear();
            for (int i = 0; i < battle.Enemies.Length + run.Active.Count; i++)
            {
                var marker = ui.Box(154 + 44 * i, 5, 35, 32, BattleFace, rail);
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
            ui.Label("TARGETS", 35, 528, 295, 22, 14, Rose, bold: true);
            DrawBattleTargets(grid);

            InsetPanel(384, 524, 379, 178, accent: Mint);
            ui.Label("PARTY", 398, 528, 330, 22, 14, Mint, bold: true);
            DrawBattleParty();

            InsetPanel(771, 524, 487, 178, accent: Gold);
            ui.Label("ORDERS", 787, 528, 449, 21, 14, Gold, bold: true);
            commandHint = ui.Label("", 787, 549, 452, 25, 16, Cream, bold: true);
            attackButton = DrawOrderButton("Attack", "1", "order_attack", 787, Gold, Order.Attack);
            skillButton = DrawOrderButton("Skills", "2", "order_skill", 941, BattleMana, Order.Skill);
            guardButton = DrawOrderButton("Guard", "3", "order_guard", 1095, Mint, Order.Guard);
            battleAdvice = ui.Label("", 787, 636, 245, 55, 14, Muted);
            backButton = BattleUtility("Undo", 1040, 648, 77, 38, UndoOrder);
            fleeButton = BattleUtility(boss ? "Gate sealed" : "Flee", 1125, 648, 114, 38, ShowRetreat);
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
                targetAccents.Add(ui.Box(0, 0, 2, height, BattleEdge, button.transform));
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
                var back = ui.Box(395, 552 + i * 35, 357, 32, BattleRow);
                var root = back.transform;
                var accent = ui.Box(0, 0, 2, 32, BattleEdge, root);
                ui.Picture(run.Active[i].Character.art, 7, 1, 27, 29, root);
                var name = ui.Label("", 39, 0, 116, 18, 16, Cream, bold: true, parent: root);
                var vitals = ui.Label("", 152, 0, 195, 18, 13, Cream, TextAnchor.MiddleRight, parent: root);
                var state = ui.Label("", 39, 16, 189, 15, 12, Muted, parent: root);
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
            row.Vitals.text = $"{ally.Health}/{maximum} HP" +
                (ally.MaxMana > 0 ? $"   {ally.Mana} MP" : "") +
                (ally.MaxFocus > 0 ? $"   {battle.Focus(ally)} Focus" : "");
            string order = battle.Planned(ally)?.ToString();
            string state = threatened ? "Special incoming" : battle.StateText(ally);
            if (ally.Health <= 0) state = "Fallen";
            else if (!string.IsNullOrEmpty(order)) state = order + (state.Length > 0 ? " · " + state : "");
            row.State.text = $"Lv. {ally.Level}" + (state.Length > 0 ? " · " + state : "");
            row.State.color = threatened ? Rose : Muted;
            row.Health.rectTransform.sizeDelta = new Vector2(115 * Mathf.Clamp01(ally.Health / (float)maximum), 4);
            row.Health.color = ally.Health * 3 <= maximum ? Rose : Mint;
        }

        private Button DrawOrderButton(string title, string shortcut, string icon, float x, Color accent, Order order)
        {
            var button = BattleUtility("", x, 580, 144, 51, () => QueueOrder(order));
            button.name = title;
            var root = button.transform;
            ui.Box(1, 0, 142, 2, accent, root);
            ui.Picture(icon, 8, 11, 28, 28, root);
            ui.Label(title, 43, 0, 75, 51, 19, Cream, bold: true, parent: root);
            ui.Box(121, 14, 16, 23, Ink, root);
            ui.Label(shortcut, 121, 14, 16, 23, 12, accent, TextAnchor.MiddleCenter, parent: root);
            return button;
        }

        private Button BattleUtility(string title, float x, float y, float width, float height, System.Action action, Transform parent = null)
        {
            var button = ui.Action(title, x, y, width, height, action, parent: parent);
            ((Image)button.targetGraphic).color = BattleRow;
            if (title.Length > 0) button.GetComponentInChildren<Text>().fontSize = 16;
            ui.Box(0, height - 1, width, 1, BattleEdge, button.transform);
            return button;
        }

        private bool CanRetreat => phase == Phase.Battle && !boss && battle.Selecting != null;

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
            if (specialFight != null) retreatedFrom = specialFight;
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
