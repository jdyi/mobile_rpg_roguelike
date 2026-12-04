using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private readonly HashSet<HouseSite> restedHouses = new();
        private readonly HashSet<SupplySite> collectedSupplies = new();
        private readonly List<(SupplySite Site, RectTransform Marker)> fieldSupplies = new();
        private readonly List<(SupplySite Site, GameObject Marker)> mapSupplies = new();
        private const string ManaBottle = "supply_mana", HealthBottle = "supply_health";
        private static readonly Color ManaMarker = Hex("8ACAF8");
        private static readonly Color HealthMarker = Hex("A2EA99");
        private static readonly Color BedMarker = Hex("DDD2FB");

        private void DrawBed()
        {
            var bed = ui.Action("", 385, 189, 157, 82, RestInHouse);
            bed.name = "Sleep in bed";
            bed.interactable = !restedHouses.Contains(currentHouse);
            ui.Box(4, 4, 149, 74, Hex("4D2E2C"), bed.transform);
            ui.Box(9, 9, 139, 62, Hex("80604A"), bed.transform);
            ui.Box(14, 13, 36, 53, Cream, bed.transform);
            ui.Box(54, 13, 89, 53, restedHouses.Contains(currentHouse) ? Hex("565265") : Hex("395D76"), bed.transform);
            ui.Box(62, 13, 5, 53, Hex("7398AA"), bed.transform);
            ui.Label(restedHouses.Contains(currentHouse) ? "Bed used" : "Sleep", 381, 274, 165, 30, 17, Cream, TextAnchor.MiddleCenter);
        }

        private void RestInHouse()
        {
            if (phase != Phase.House || restedHouses.Contains(currentHouse)) return;
            if (!run.NeedsRest)
            {
                fieldNotice = "Your party is already rested.";
                Open(Phase.House);
                return;
            }
            restedHouses.Add(currentHouse);
            run.Rest();
            fieldNotice = "The party rested. HP and Mana restored.";
            sounds.Recovery();
            Open(Phase.House);
        }

        private void DrawFieldSupplies(Transform viewport)
        {
            fieldSupplies.Clear();
            mapSupplies.Clear();
            foreach (var site in run.CurrentWave.supplies.Where(site => !collectedSupplies.Contains(site)))
            {
                bool mana = site.mana > 0;
                var marker = ui.RectAt(mana ? "Mana bottle" : "HP bottle", 0, 0, 36, 45, viewport);
                ui.Picture(mana ? ManaBottle : HealthBottle, 0, 0, 36, 45, marker);
                fieldSupplies.Add((site, marker));
            }
        }

        private void DrawSupplyMapMarkers(Transform parent, float x, float y, float width, float height, float size, bool showBottles = false)
        {
            mapSupplies.RemoveAll(entry => entry.Marker == null);
            foreach (var site in run.CurrentWave.supplies.Where(site => !collectedSupplies.Contains(site)))
            {
                var point = site.Position;
                float left = x + width * point.x / region.Width - size / 2;
                float top = y + height * point.y / region.Height - size / 2;
                bool mana = site.mana > 0;
                GameObject marker;
                if (showBottles)
                {
                    var background = ui.RectAt(mana ? "Map Mana bottle" : "Map HP bottle", left, top - 3, size, size + 6, parent);
                    ui.Frame(0, 0, size, size + 6, mana ? ManaMarker : HealthMarker, Ink, background);
                    ui.Picture(mana ? ManaBottle : HealthBottle, 2, 1, size - 4, size + 4, background);
                    marker = background.gameObject;
                }
                else
                {
                    var dot = ui.Box(left - 1, top - 1, size + 2, size + 2, Ink, parent);
                    ui.Box(1, 1, size, size, mana ? ManaMarker : HealthMarker, dot.transform);
                    marker = dot.gameObject;
                }
                mapSupplies.Add((site, marker));
            }
        }

        private void DrawCottageMapMarkers(Transform parent, float x, float y, float width, float height, float size)
        {
            foreach (var house in run.CurrentWave.houses)
            {
                float left = x + width * house.Door.x / region.Width - size / 2;
                float top = y + height * house.Door.y / region.Height - size / 2;
                Color chest = openedHouses.Contains(house) ? Muted : house.lessons ? Mint : Gold;
                var border = ui.Box(left - 1, top - 1, size + 2, size + 2, Ink, parent);
                ui.Box(1, 1, size, size, chest, border.transform);
                if (!restedHouses.Contains(house))
                    ui.Box(1, size * .55f, size, Mathf.Max(2, size * .45f), BedMarker, border.transform);
            }
        }

        private void CollectNearbySupplies()
        {
            foreach (var (site, marker) in fieldSupplies)
            {
                if (collectedSupplies.Contains(site) || Vector2.SqrMagnitude(position - site.Position) > 9 * 9 ||
                    !run.UseSupplies(site, out int health, out int mana)) continue;
                collectedSupplies.Add(site);
                marker.gameObject.SetActive(false);
                foreach (var entry in mapSupplies)
                    if (entry.Site == site && entry.Marker != null) entry.Marker.SetActive(false);
                fieldNotice = mana > 0 ? $"Blue bottle   /   Party recovered {mana} Mana." : $"Green bottle   /   Party recovered {health} HP.";
                sounds.Recovery();
                if (noticeView != null) Destroy(noticeView);
                DrawNotice(364, 654, 552);
                if (fieldVitals != null) fieldVitals.text = FieldVitals(run.Leader);
                SaveCheckpoint(Phase.Field);
                return;
            }
        }

        private string CombatBalances(PartyMember member) =>
            FieldVitals(member) +
            (member.MaxFocus > 0 ? $"  /  {battle.Focus(member)}/{member.MaxFocus} Focus" : "");

        private UnityEngine.UI.Text fieldVitals;
        private string FieldVitals(PartyMember member) => $"{member.Health}/{member.MaxHealth()} HP" +
            (member.MaxMana > 0 ? $"  /  {member.Mana}/{member.MaxMana} Mana" : "");
    }
}
