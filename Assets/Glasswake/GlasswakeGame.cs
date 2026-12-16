using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Glasswake.GlasswakeView;

namespace Glasswake
{
    public sealed partial class GlasswakeGame : MonoBehaviour
    {
        private enum Phase { Arrival, Roster, Field, House, Battle, Draft, Omen, Camp, Menu, Pack, Defeat, Victory }
        private const float FieldScale = 3;
        private const float FieldWidth = 1280;
        private const float FieldHeight = 720;
        private const float FieldFigureWidth = 64;
        private const float FieldFigureHeight = 80;
        private const float WalkPixelsPerFrame = 3.5f;
        private const float OmenDuration = 4.2f;
        private const float BattleTimeCost = 5f, SpecialTimeBonus = 30f;
        private const float MiniMapX = 1020, MiniMapY = 21, MiniMapWidth = 236, MiniMapHeight = 177;
        private const float RoomDoorX = 640, RoomDoorY = 552, RoomDoorHalfWidth = 34;

        private GlasswakeView ui;
        private Expedition run;
        private System.Random random;
        private Phase phase;
        private bool boss, chestDraft, campSkills, cameraReady, impactPresented;
        private FoeDefinition approaching;
        private FieldEncounter approachingSpecial, specialFight;
        private const float SpecialEncounterRadius = 10;
        private readonly HashSet<FieldEncounter> clearedSpecials = new();
        private readonly HashSet<HouseSite> openedHouses = new();
        private readonly HashSet<RewardDefinition> campPurchases = new();
        private readonly List<(FieldEncounter Encounter, RectTransform Marker)> fieldSpecials = new();
        private HouseSite currentHouse;
        private readonly List<(HouseSite House, RectTransform Marker)> fieldCottages = new();
        private readonly Dictionary<int, FieldLayout> layouts = new();
        private FieldLayout Layout => layouts[run.Wave];
        private float fieldElapsed;
        private bool bedContact;
        private Figure roomFigure;
        private Vector2 roomPosition;
        private MotionPose roomFacing;
        private int displayedSeconds, paidRefreshes, battleGold;
        private int[] battleStartingLevels = Array.Empty<int>();
        private PartyBattle battle;
        private RewardDefinition[] offers, campLessonOffers;
        private float remaining, distance, encounterAt, transitionAt, responseAt, walkDistance;
        private Vector2 position, facing;
        private RegionMap region;
        private string battleArena;
        private FieldAtmosphere atmosphere;
        private Vector2 fieldOrigin, cameraPosition, cameraVelocity;
        private readonly PartyTrail trail = new();
        private readonly List<Figure> fieldParty = new();
        private readonly List<(RectTransform Frame, float Y)> fieldDepth = new(Expedition.PartyLimit);
        private readonly (Image Image, Vector2 Point, float Starts)[] stepDust = new (Image, Vector2, float)[6];
        private int dustIndex;
        private readonly Dictionary<object, Figure> figures = new();
        private readonly List<Button> targets = new();
        private readonly List<Text> targetHealth = new();
        private readonly List<Text> targetStates = new();
        private readonly List<Image> targetBreakBars = new();
        private readonly List<(Image Marker, Image Portrait, Image Team)> turnOrder = new();
        private RawImage mapImage;
        private RectTransform mapMarker, omenPortrait;
        private DirectionPad pad;
        private Text clock, forecast, combatLog, roundLabel;
        private Text battleAdvice;
        private Image omenVeil, omenKey, impactSprite;
        private Image gateLight, battleHaze;
        private readonly List<Image> bossEffects = new();
        private Text bossTell;
        private Image bossTellPlate;
        private Image encounterMist;
        private bool atLockedGate;
        private RectTransform fieldNoticeLayer;
        private readonly List<Image> fieldOmens = new();
        private Text impactAmount, recoverAmount, comboLabel;
        private float comboUntil;
        private Button attackButton, skillButton, guardButton, backButton, battleHelpButton;
        private Text autoLabel;
        private Image targetMarker;
        private bool autoBattle;
        private float nextAutoOrder, nextManualOrder;
        private GameObject rulesOverlay;
        private string report, fieldNotice;
        private GameObject noticeView;
        private float noticeUntil;
        private (PartyMember Member, string Slot)? pendingEquip;
        private Image equipGlint;
        private float equipGlintAt;
        private EnemySlot selectedTarget;
        private object lastActor, lastTarget, facingTarget;
        private const float ActionSeconds = .50f;
        private bool SpearThrust => lastActor is PartyMember member && member.Character.art == "iona18" && windupPose == MotionPose.Attack;
        private float ContactBeat => StudyActor ? Beats[motionStudy-1].y : SpearThrust ? .48f : .35f;
        private float RecoveryBeat => StudyActor ? ContactBeat + .16f : SpearThrust ? .68f : .59f;
        private float actionStarted;
        private bool BossWindup => windupPose == MotionPose.Skill && lastActor is EnemySlot caster &&
            !string.IsNullOrEmpty(caster.Definition.specialPattern);
        private float ActionDuration => BaseActionDuration / (StudyActor ? 1 : battleSpeed);
        private float BaseActionDuration => StudyActor ? Beats[motionStudy-1].x : BossWindup ? 1.02f :
            impactPresented && actionImpact.ChainHits > 0 ? .65f + .05f * actionImpact.ChainHits :
            battle.Enemies.Length >= 5 ? .34f : ActionSeconds;
        private BattleImpact actionImpact;
        private MotionPose windupPose;
        private readonly Dictionary<object, int> healthBeforeImpact = new();
        private readonly List<Text> extraImpactAmounts = new();
        private enum PackPane { Party, Member, Equipment, Items, Lessons }
        private int packPage;
        private PackPane packPane;
        private bool browsingPack;
        private PartyMember gearRecipient;
        private BattleSounds sounds;
        private BattleMusic music;
        private RunCatalog catalog;
        private ResourceRequest openingMap;
        private Texture2D openingTexture;

        private sealed class Figure
        {
            public RectTransform Frame;
            public RectTransform Outfit;
            public Image Sprite, FloorLight;
            public GroundSilhouette CastShadow;
            public Shadow Rim;
            public (RewardDefinition Item, Image Layer)[] Gear;
            public Vector2 Home;
            public Vector2 LastFieldPoint, PassingOffset, DisplayPoint;
            public float Stride;
            public bool FieldPlaced;
            public MotionPose FieldFacing = MotionPose.Up;
            public float Tempo;
            public string GearFamily;
            public int HeadgearDrop;
            public bool ExtendedStrike;
            public bool PortraitIdle;
            public bool FacesEnemy;
            public bool FixedPose, EquippedBlade, SourcePose, DirectionalSourcePose, MirrorSource;
            public int Pose = -1;
        }

        private string Arena => battleArena ?? run.CurrentWave.arenaArt;

        private void Start()
        {
            var camera = new GameObject("Glasswake Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.cullingMask = 0;
            camera.gameObject.AddComponent<AudioListener>();
            sounds = new BattleSounds(gameObject.AddComponent<AudioSource>());
            music = new BattleMusic(gameObject.AddComponent<AudioSource>());
#if UNITY_ANDROID || UNITY_IOS
            Application.targetFrameRate = 60;
#endif

            if (EventSystem.current == null)
            {
                var events = new GameObject("Glasswake Input", typeof(EventSystem));
                events.transform.SetParent(transform, false);
                events.AddComponent<InputSystemUIInputModule>();
            }
            ui = new GlasswakeView(transform);
            catalog = RunCatalog.Load();
            if (StartCastleGreenReview()) return;
            LoadRoster();
            checkpoint = ReadCheckpoint();
            openingMap = Resources.LoadAsync<Texture2D>("Glasswake/Pixel/" + catalog.waves[0].mapArt);
            Open(Phase.Arrival);
        }

        private void BeginRun()
        {
            suspendedFromField = false;
            var nextBuild = run?.TrackedBuild;
            run = new Expedition(catalog, selectedLeader ?? catalog.starter, unlocked) { TrackedBuild = nextBuild };
            if (roster.sunrise)
            {
                run.Apply(run.Entry("dawn"));
                roster.sunrise = false;
                rosterDirty = true;
            }
            clearedSpecials.Clear();
            openedHouses.Clear();
            restedHouses.Clear();
            collectedSupplies.Clear();
            layouts.Clear();
            campPurchases.Clear();
            campLessonOffers = null;
            campSkills = false;
            offers = null;
            paidRefreshes = battleGold = 0;
            battleStartingLevels = Array.Empty<int>();
            pendingEquip = null;
            fieldNotice = nextBuild == null ? null : "Tracking " + nextBuild.name;
            report = null;
            autoBattle = false;
            random = new System.Random();
            gearRecipient = run.Leader;
            StartWave();
        }

        private void OnDestroy() { ReleaseStudy(); sounds?.Release(); }

        private IEnumerator EnterCastleGreen(Button button)
        {
            button.interactable = false;
            if (openingMap != null)
            {
                if (!openingMap.isDone)
                {
                    button.GetComponentInChildren<Text>().text = "Opening the gate…";
                    yield return openingMap;
                }
                openingTexture = openingMap.asset as Texture2D;
                openingMap = null;
            }
            BeginRun();
        }

        private void StartWave()
        {
            ignoredStop = -1;
            run.journey.visited = 0;
            run.journey.alternate = random.Next(3) == 0;
            region = new RegionMap(run.CurrentWave, run.Wave == 0 ? openingTexture : null);
            layouts[run.Wave] = FieldLayout.Generate(run.CurrentWave, region, random);
            region.PlaceCottages(Layout.Houses);
            fieldElapsed = 0;
            remaining = run.Catalog.waveSeconds;
            battleArena = null;
            boss = chestDraft = false;
            approaching = null;
            approachingSpecial = specialFight = null;
            currentHouse = null;
            position = region.Entry;
            facing = Vector2.up;
            trail.Stage(region, position, facing);
            cameraReady = false;
            cameraVelocity = Vector2.zero;
            walkDistance = 0;
            ResetEncounter();
            Open(Phase.Field);
            StartCoroutine(WarmEncounter(run.CurrentWave));
        }

        private IEnumerator WarmEncounter(WaveDefinition wave)
        {
            var foes = wave.encounters.Concat(wave.specials.Select(encounter => encounter.foe)).Append(wave.boss);
            var artwork = foes.Select(foe => foe.art)
                .Concat(foes.Where(foe => !foe.sourcePose).Select(foe => "foe_" + foe.art))
                .Concat(foes.Where(foe => !string.IsNullOrEmpty(foe.specialPattern)).Select(foe => "boss_" + foe.specialPattern))
                .Concat(wave.terrainArenas ?? Array.Empty<string>())
                .Concat(new[] { wave.arenaArt, "burst_slash", "burst_claw", "burst_ward" })
                .Concat(run.Catalog.rewards.Select(reward => reward.art));
            foreach (string id in artwork.Distinct())
            {
                yield return null;
                if (run.CurrentWave != wave || phase != Phase.Field) yield break;
                ui.SpriteFor(id);
            }
        }

        private void LateUpdate() => ui?.UpdateTip(rulesOverlay != null ? rulesOverlay.transform : null);

        private void Update()
        {
            if (ui == null) return;
            CheckStudyKeys();
            ui.Resize();
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            music.Tick(dt);
            ui.TickTransition(dt);
            if (noticeView != null && Time.unscaledTime >= noticeUntil)
            {
                noticeView.SetActive(false);
                noticeView = null;
            }
            AnimateEquipGlint();
            if (rulesOverlay != null && CancelPressed())
            {
                CloseBattleHelp();
                return;
            }
            if (NavigateMenus()) return;
            if (phase == Phase.Field)
            {
                if (rulesOverlay != null) return;
                if (!AdvanceFieldClock(dt)) return;
            }

            switch (phase)
            {
                case Phase.Field: Walk(dt); break;
                case Phase.House: WalkHouse(dt); break;
                case Phase.Battle: UpdateBattle(); break;
                case Phase.Omen:
                    AnimateOmen();
                    if (Time.unscaledTime >= transitionAt) BeginBattle(new[] { approaching }, approachingSpecial == null, approachingSpecial);
                    break;
            }
            if ((phase is Phase.Field or Phase.House) && Time.unscaledTime >= nextCheckpointAt)
                SaveCheckpoint(phase);
        }

        private bool AdvanceFieldClock(float dt)
        {
            float elapsed = Mathf.Min(remaining, dt);
            float previous = fieldElapsed;
            fieldElapsed += elapsed;
            remaining -= elapsed;
            RevealTrailSupplies(previous);
            if (remaining <= 0)
            {
                BeginOmen(run.Gate, null);
                return false;
            }
            UpdateClock();
            return true;
        }

        private static bool CancelPressed() => (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) ||
            (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false);

        private bool NavigateMenus()
        {
            var controller = Gamepad.current;
            var keys = Keyboard.current;
            if (rulesOverlay == null && phase == Phase.Field)
            {
                if ((controller?.selectButton.wasPressedThisFrame ?? false) || (keys?.mKey.wasPressedThisFrame ?? false))
                {
                    ShowFullMap();
                    return true;
                }
                if (PausePressed() || CancelPressed())
                {
                    Open(Phase.Menu);
                    return true;
                }
                return false;
            }
            if (phase == Phase.House && rulesOverlay == null || phase == Phase.Omen || phase == Phase.Battle && battle.Resolving) return false;
            if (rulesOverlay == null && phase == Phase.Menu && (PausePressed() || CancelPressed()))
            {
                Open(Phase.Field);
                return true;
            }
            if (phase == Phase.Pack && CancelPressed())
            {
                BackFromPack();
                return true;
            }
            if (phase == Phase.Roster && CancelPressed())
            {
                Open(rosterReturn);
                return true;
            }
            if (phase == Phase.Battle && (controller?.buttonEast.wasPressedThisFrame ?? false))
            {
                UndoOrder();
                return true;
            }
            var dpad = controller?.dpad;
            bool right = (dpad?.right.wasPressedThisFrame ?? false) || (keys?.rightArrowKey.wasPressedThisFrame ?? false);
            bool left = (dpad?.left.wasPressedThisFrame ?? false) || (keys?.leftArrowKey.wasPressedThisFrame ?? false);
            bool up = (dpad?.up.wasPressedThisFrame ?? false) || (keys?.upArrowKey.wasPressedThisFrame ?? false);
            bool down = (dpad?.down.wasPressedThisFrame ?? false) || (keys?.downArrowKey.wasPressedThisFrame ?? false);
            var direction = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0));
            bool submit = (controller?.buttonSouth.wasPressedThisFrame ?? false) || (keys != null &&
                (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame));
            // Tab still cycles enemy targets on the battle screen itself.
            int cycle = (rulesOverlay != null || phase != Phase.Battle) && (keys?.tabKey.wasPressedThisFrame ?? false)
                ? (keys.shiftKey.isPressed ? -1 : 1) : 0;
            if (direction == Vector2.zero && !submit && cycle == 0) return false;
            ui.NavigateMenu(rulesOverlay != null ? rulesOverlay.transform : null, direction.normalized, submit, cycle,
                confirmDefault: phase is Phase.Arrival or Phase.Menu);
            return true;
        }

        private static bool PausePressed() => (Gamepad.current?.startButton.wasPressedThisFrame ?? false) ||
            (Keyboard.current?.pKey.wasPressedThisFrame ?? false);

        private Vector2 ReadMovement()
        {
            var input = pad.Direction;
            var controller = Gamepad.current;
            if (controller != null)
                input += controller.dpad.ReadValue() + controller.leftStick.ReadValue();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                input.x += (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y += (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                    - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            }
            return Vector2.ClampMagnitude(new Vector2(input.x, -input.y), 1);
        }

        private void Walk(float dt)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 30));
            float step = dt / steps;
            var move = ReadMovement();
            // Use equal steps so a tiny remainder does not trigger the idle pose.
            for (int i = 0; i < steps && phase == Phase.Field && rulesOverlay == null; i++)
                MoveThroughField(step, move);
        }

        private void MoveThroughField(float dt, Vector2 move)
        {
            var previous = position;
            position = region.Move(position, move * (48 * dt));
            float traveled = Vector2.Distance(previous, position);
            if (traveled > .01f)
            {
                facing = position - previous;
                trail.Walk(position);
                distance += traveled;
                walkDistance += traveled;
            }
            if (move.y < -.1f)
            {
                bool testingGate = run.Wave == 0 && Mathf.Abs(position.x - region.Entry.x) <= 9 &&
                    position.y < region.Entry.y - 6 &&
                    Vector2.Distance(region.Move(position, Vector2.down * 2), position) < .01f;
                if (testingGate && !atLockedGate)
                {
                    fieldNotice = "The castle is locked for now. Something stirs beyond the walls.";
                    DrawNotice(364, 654, 552, fieldNoticeLayer);
                }
                atLockedGate = testingGate;
                var doorway = Layout.Houses.FirstOrDefault(site =>
                    Mathf.Abs(position.x - site.Door.x) <= 9 &&
                    position.y <= site.Door.y && position.y >= site.Door.y - 4);
                if (doorway != null)
                {
                    EnterHouse(doorway);
                    return;
                }
            }
            else atLockedGate = false;
            RenderField(traveled > .01f, dt);
            atmosphere.Draw(fieldOrigin, Time.unscaledTime);
            DrawStepDust();
            CollectNearbySupplies();
            if (CheckRoadEvent()) return;
            var special = Layout.Specials.FirstOrDefault(encounter =>
                !clearedSpecials.Contains(encounter) &&
                Vector2.SqrMagnitude(position - encounter.Position) <= SpecialEncounterRadius * SpecialEncounterRadius);
            if (special != null)
            {
                BeginOmen(special.foe, special);
                return;
            }
            if (distance < encounterAt || !region.CanEncounter(position)) return;

            if (reviewFirstEncounter)
            {
                reviewFirstEncounter = false;
                StartBattle(new[] { run.CurrentWave.encounters.First(foe => foe.art == "review_slime") }, false);
                return;
            }
            StartBattle(run.RollEncounter(random, run.Pressure(remaining)), false);
        }

        private void BeginOmen(FoeDefinition foe, FieldEncounter special)
        {
            approaching = foe;
            approachingSpecial = special;
            transitionAt = Time.unscaledTime + OmenDuration;
            Open(Phase.Omen);
            if (special != null) sounds.Haunting();
            else sounds.Gate();
        }

        private void ResetEncounter(bool retreat = false)
        {
            distance = 0;
            encounterAt = run.BattlesWon == 0 && !retreat ? random.Next(260, 366) : random.Next(355, 516);
        }

        private void Open(Phase screen)
        {
            var previous = phase;
            phase = screen;
            if (screen == Phase.Battle) music.Battle(boss ? run.CurrentWave.bossMusic : null);
            else if (screen == Phase.Omen && approachingSpecial == null) music.Battle(run.CurrentWave.bossMusic);
            else if (screen is Phase.Field or Phase.Menu or Phase.House or Phase.Pack)
                music.Explore(run.CurrentWave.fieldMusic, screen != Phase.Field);
            else music.FadeOut();
            rulesOverlay = null;
            bool retainPad = previous == Phase.Field && screen == Phase.House || previous == Phase.House && screen == Phase.Field;
            ui.Clear(retainPad && pad != null ? (RectTransform)pad.transform : null);
            if (!retainPad) pad = null;
            displayedSeconds = -1;
            switch (screen)
            {
                case Phase.Arrival: DrawArrival(); break;
                case Phase.Roster: DrawRoster(); break;
                case Phase.Field: DrawField(); break;
                case Phase.House: DrawHouse(); break;
                case Phase.Battle: DrawBattle(); break;
                case Phase.Draft: DrawDraft(); break;
                case Phase.Omen: DrawOmen(); break;
                case Phase.Camp: DrawCamp(); break;
                case Phase.Menu: DrawExpeditionMenu(); break;
                case Phase.Pack: DrawPack(); break;
                case Phase.Defeat:
                case Phase.Victory: DrawEnding(); break;
            }
            if (screen == Phase.Camp || screen == Phase.Pack) RememberDiscoveries();
            if (previous == Phase.Field && screen == Phase.Battle) ui.Reveal(.22f, .76f);
            else if (previous == Phase.Battle && screen == Phase.Draft) ui.Reveal(.16f, .44f);
            else if (screen == Phase.Field && previous is Phase.Draft or Phase.Arrival or Phase.Roster) ui.Reveal(.17f, .47f);
            if (screen is not (Phase.Arrival or Phase.Roster or Phase.Battle)) SaveCheckpoint(screen);
        }

        private void DrawArrival()
        {
            ui.Picture("arrival", 0, 0, 1280, 720, preserveAspect: false);
            ui.Box(613, 0, 667, 720, new Color(Ink.r, Ink.g, Ink.b, .38f));
            var panel = InsetPanel(661, 91, 575, 538, accent: Gold);
            void BookButton() => ui.Action("Collection book", 36, 472, 503, 48, () => ShowBook(0, 0), parent: panel);
            ui.Label("GLASSWAKE", 32, 28, 510, 94, 68, Cream, TextAnchor.MiddleCenter, true, panel);
            ui.Box(36, 133, 503, 2, BattleEdge, panel);
            ui.Box(262, 133, 51, 2, Gold, panel);
            if (checkpoint != null)
            {
                bool finished = checkpoint.screen is nameof(Phase.Defeat) or nameof(Phase.Victory);
                var data = checkpoint.expedition;
                var leaderId = data.formation?.FirstOrDefault();
                var leader = data.members?.FirstOrDefault(member => member.character == leaderId);
                var character = catalog.Leaders.FirstOrDefault(entry => entry.id == leaderId) ?? catalog.starter;
                int level = Mathf.Max(1, data.hasMemberProgress ? leader?.level ?? 1 : data.level);
                var area = catalog.waves[Mathf.Clamp(data.wave, 0, catalog.waves.Length - 1)].region;
                int seconds = Mathf.CeilToInt(checkpoint.remaining);
                string progress = finished ? (checkpoint.screen == nameof(Phase.Victory) ? "Victory" : "Defeat")
                    : seconds <= 0 ? "Gate reached"
                    : $"{seconds / 60:00}:{seconds % 60:00} to the gate";
                var save = InsetPanel(36, 159, 503, 133, panel);
                ui.Box(12, 12, 94, 109, Ink, save);
                ui.Picture(character.art, 19, 18, 80, 96, save);
                ui.Label(finished ? "LAST EXPEDITION" : "SAVED EXPEDITION", 122, 12, 361, 24, 15, Mint, bold: true, parent: save);
                ui.Label(area, 121, 41, 361, 39, 28, Cream, bold: true, parent: save);
                ui.Label($"{character.name.Split(',')[0]}   ·   Lv. {level}   ·   {progress}", 122, 85, 361, 31, 18, Muted, parent: save);
                if (finished)
                {
                    ui.Action("New expedition", 36, 323, 503, 64, OpenRoster, true, panel);
                    ui.Action("View last expedition", 36, 402, 503, 58, ContinueExpedition, parent: panel);
                }
                else
                {
                    ui.Action("Continue expedition", 36, 323, 503, 64, ContinueExpedition, true, panel);
                    ui.Action("New expedition", 36, 402, 503, 58, ConfirmNewExpedition, parent: panel);
                }
                BookButton();
                return;
            }
            ui.Label("Ren's apartment key opened the wrong door. A castle stood where his street should have been.",
                55, 174, 465, 106, 25, Cream, TextAnchor.MiddleCenter, parent: panel);
            ui.Action("New expedition", 36, 323, 503, 64, OpenRoster, true, panel);
            BookButton();
            if (!string.IsNullOrEmpty(checkpointNotice))
                ui.Label(checkpointNotice, 36, 412, 503, 45, 17, Rose, TextAnchor.MiddleCenter, parent: panel);
        }

        private void DrawExpeditionMenu()
        {
            ui.Picture(run.CurrentWave.mapArt, 0, 0, 1280, 720, preserveAspect: false);
            ui.Box(0, 0, 1280, 720, new Color(Ink.r, Ink.g, Ink.b, .94f));
            Header("EXPEDITION PAUSED", "Menu", run.CurrentWave.region);
            int seconds = Mathf.CeilToInt(remaining);
            InsetPanel(109, 141, 528, 127 + run.Active.Count * 75, accent: Mint);
            ui.Label("PARTY", 134, 156, 152, 30, 16, Mint, bold: true);
            ui.Label($"{seconds / 60:00}:{seconds % 60:00} to the gate", 297, 156, 314, 30, 17, Mint, TextAnchor.MiddleRight);
            for (int i = 0; i < run.Active.Count; i++)
            {
                var member = run.Active[i];
                float y = 192 + i * 75;
                ui.Box(134, y, 477, 63, BattleRow);
                DrawFigure(member, 143, y + 3, 45, 57);
                ui.Label($"{member.Name}   Lv. {member.Level}", 201, y + 5, 387, 25, 20, Cream, bold: true);
                ui.Label(member.Health > 0 ? FieldVitals(member) : "Fallen", 202, y + 31, 387, 27, 17,
                    member.Health > 0 ? Muted : Rose);
            }
            GoldAmount(run.Gold.ToString(), 139, 197 + run.Active.Count * 75, 100);

            ui.Action("Resume expedition", 685, 157, 486, 62, () => Open(Phase.Field), true);
            ui.Action("Workshop", 341, 195 + run.Active.Count * 75, 247, 45, () => Workshop(run.Leader));
            ui.Action("Party and gear", 685, 239, 486, 56, () => OpenPack(PackPane.Party));
            ui.Action("Region map", 685, 315, 486, 56, ShowFullMap);
            ui.Box(685, 400, 486, 2, Rule);
            ui.Action("Save and return to main menu", 685, 432, 486, 59, ReturnToMainMenu);
            ui.Label("Continue expedition picks up here.", 685, 507, 486, 40, 17, Muted);
            Button volume = null;
            volume = ui.Action(sounds.Label, 685, 552, 250, 48, () =>
            {
                sounds.CycleVolume();
                volume.GetComponentInChildren<Text>().text = sounds.Label;
            });
            Button score = null;
            score = ui.Action(music.Label, 947, 552, 224, 48, () =>
            {
                music.CycleVolume();
                score.GetComponentInChildren<Text>().text = music.Label;
            });
            DrawNotice(348, 617, 584);
        }

        private void ReturnToMainMenu()
        {
            if (!SaveCheckpoint(Phase.Field))
            {
                fieldNotice = "Save failed. Try again to keep this expedition.";
                Open(Phase.Menu);
                return;
            }
            suspendedFromField = true;
            Open(Phase.Arrival);
        }

        private void Header(string kicker, string title, string detail)
        {
            ui.Label(kicker, 30, 14, 910, 23, 15, Gold, bold: true);
            ui.Label(title, 28, 36, 915, 49, 36, Cream, bold: true);
            ui.Label(detail, 945, 30, 300, 47, 20, Muted, TextAnchor.MiddleRight);
            ui.Box(24, 87, 1232, 2, Rule);
        }

        private void DrawField()
        {
            var viewport = ui.RectAt("Region viewport", 0, 0, FieldWidth, FieldHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            mapImage = ui.RectAt("Region map", 0, 0, FieldWidth, FieldHeight, viewport).gameObject.AddComponent<RawImage>();
            mapImage.texture = region.Texture;
            mapImage.raycastTarget = false;
            var eveningShade = run.CurrentWave.mapArt switch
            {
                "copperwood" => new Color(.31f, .16f, .24f, .12f),
                "sunfall" => new Color(.28f, .19f, .42f, .16f),
                _ => new Color(.18f, .24f, .33f, .06f)
            };
            ui.Box(0, 0, FieldWidth, FieldHeight, eveningShade, viewport);
            gateLight = ui.Glow(0, 0, 188, 112, new Color(1, .63f, .27f, .33f), viewport);
            DrawFountains(viewport);
            atmosphere = new FieldAtmosphere(ui, viewport, region, run.CurrentWave.mapArt,
                new Vector2(FieldWidth, FieldHeight), FieldScale);
            dustIndex = 0;
            for (int i = 0; i < stepDust.Length; i++)
            {
                var dust = ui.Picture("walk_dust", 0, 0, 30, 23, viewport);
                dust.enabled = false;
                stepDust[i] = (dust, Vector2.zero, -1);
            }
            fieldSpecials.Clear();
            fieldOmens.Clear();
            foreach (var encounter in Layout.Specials.Where(encounter => !clearedSpecials.Contains(encounter)))
            {
                var marker = ui.RectAt(encounter.foe.name, 0, 0, 103, 104, viewport);
                fieldOmens.Add(ui.Glow(-55, 34, 213, 85, new Color(.44f, .22f, .64f, .64f), marker));
                ui.Picture("elite_marker", 20, 67, 63, 32, marker);
                ui.Picture(encounter.foe.art, 8, 12, 87, 82, marker);
                ui.Label("!", 40, 0, 23, 22, 20, Gold, TextAnchor.MiddleCenter, true, marker);
                fieldSpecials.Add((encounter, marker));
            }
            DrawFieldSupplies(viewport);
            DrawRoadEvents(viewport);
            fieldCottages.Clear();
            foreach (var house in Layout.Houses)
            {
                var cottage = ui.RectAt("Cottage", 0, 0, 36 * FieldScale, 34 * FieldScale, viewport);
                ui.Glow(-16, 42, 36 * FieldScale + 32, 82, new Color(1, .64f, .31f, .40f), cottage);
                ui.Picture("field_cottage_" + run.CurrentWave.mapArt, 0, 0, 36 * FieldScale, 34 * FieldScale, cottage);
                // A brass sconce beside the doorway marks the warm pool on the path.
                float lampX = 13 * FieldScale, lampY = 23 * FieldScale;
                ui.Box(lampX,lampY,3*FieldScale,5*FieldScale,Hex("53403D"),cottage);
                ui.Box(lampX+FieldScale,lampY+FieldScale,FieldScale,2*FieldScale,Gold,cottage);
                ui.Glow(lampX-13,lampY-12,35,37,new Color(1,.74f,.32f,.65f),cottage);
                fieldCottages.Add((house, cottage));
            }
            fieldParty.Clear();
            foreach (var member in run.Active)
                fieldParty.Add(DrawFigure(member, 0, 0, FieldFigureWidth, FieldFigureHeight, viewport, grounded: true));
            PlayEquipGlint();

            var hud = ui.Box(22, 19, 114, 50, new Color(Ink.r, Ink.g, Ink.b, .79f)).transform;
            clock = ui.Label("", 0, 0, 114, 50, 29, Cream, TextAnchor.MiddleCenter, true, hud);
            forecast = null;
            UpdateClock();
            var purse = ui.Box(MiniMapX - 124, MiniMapY - 3, 113, 42, new Color(Ink.r, Ink.g, Ink.b, .75f)).transform;
            GoldAmount(run.Gold.ToString(), 9, 3, 72, purse);
            var mini = ui.Action("", MiniMapX - 3, MiniMapY - 3, MiniMapWidth + 6, MiniMapHeight + 6, ShowFullMap);
            ((Image)mini.targetGraphic).color = new Color(Ink.r, Ink.g, Ink.b, .72f);
            var map = ui.Picture(run.CurrentWave.mapArt, 3, 3, MiniMapWidth, MiniMapHeight, mini.transform, false);
            map.color = new Color(1, 1, 1, .84f);
            DrawSpecialMapMarkers(mini.transform, 3, 3, MiniMapWidth, MiniMapHeight, 4);
            DrawSupplyMapMarkers(mini.transform, 3, 3, MiniMapWidth, MiniMapHeight, 4);
            DrawCottageMapMarkers(mini.transform, 3, 3, MiniMapWidth, MiniMapHeight, 5);
            mapMarker = ui.Box(0, 0, 7, 7, Gold, mini.transform).rectTransform;
            ui.Action("Menu", MiniMapX, 213, MiniMapWidth, 49, () => Open(Phase.Menu));
            var status = ui.Box(MiniMapX, 270, MiniMapWidth, 35, new Color(Ink.r, Ink.g, Ink.b, .82f));
            fieldVitals = ui.Label(FieldVitals(run.Leader), 7, 0, MiniMapWidth - 14, 35, 16, Cream, TextAnchor.MiddleCenter, parent: status.transform);
            DrawDirectionPad();
            fieldNoticeLayer = ui.RectAt("Field notices", 0, 0, FieldWidth, FieldHeight);
            atLockedGate = false;
            DrawNotice(364, 654, 552, fieldNoticeLayer);
            RenderField(false, 0);
            DrawStudyLabel();
            atmosphere.Draw(fieldOrigin, Time.unscaledTime);
        }

        private void DrawDirectionPad()
        {
            if (pad != null)
            {
                pad.transform.SetAsLastSibling();
                return;
            }
            var control = ui.Box(18, 460, 284, 240, Color.clear);
            control.raycastTarget = true;
            pad = control.gameObject.AddComponent<DirectionPad>();
            var ring = ui.Picture("touch_ring", 0, 0, 116, 116, pad.transform);
            var thumb = ui.Picture("touch_thumb", 0, 0, 45, 45, pad.transform);
            ring.color = new Color(Cream.r, Cream.g, Cream.b, .43f);
            thumb.color = new Color(Cream.r, Cream.g, Cream.b, .56f);
            pad.SetGraphics(ring.rectTransform, thumb.rectTransform);
        }

        private void EnterHouse(HouseSite house)
        {
            currentHouse = house;
            roomPosition = new Vector2(RoomDoorX, 532);
            roomFacing = MotionPose.Up;
            bedContact = false;
            Open(Phase.House);
        }

        private void DrawHouse()
        {
            Header("SHELTER", currentHouse.name, "");
            ui.Frame(276, 99, 728, 488, Rule, Ink);
            ui.Picture("house_interior", 280, 103, 720, 480);
            ui.Glow(328, 111, 350, 272, new Color(1, .66f, .34f, .44f));
            ui.Glow(692, 110, 282, 306, new Color(.78f, .69f, .87f, .24f));
            bool opened = openedHouses.Contains(currentHouse);
            var chest = ui.Action("", 603, 199, 74, 64, OpenChest);
            chest.name = "Chest";
            chest.interactable = !opened;
            ((Image)chest.targetGraphic).color = Color.clear;
            ui.Picture(opened ? "chest_open" : "chest_closed", 0, 0, 74, 64, chest.transform);
            DrawBed();
            roomFigure = DrawFigure(run.Leader, 0, 0, FieldFigureWidth, FieldFigureHeight, grounded: true);
            RenderHouseLeader(Vector2.zero);
            DrawDirectionPad();
            ui.Action("Leave cottage", 995, 610, 250, 50, LeaveHouse);
            DrawNotice(365, 674, 550);
        }

        private void WalkHouse(float dt)
        {
            if (rulesOverlay != null) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 30));
            float step = dt / steps;
            var move = ReadMovement();
            bool interact = (Keyboard.current?.eKey.wasPressedThisFrame ?? false) ||
                (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
            for (int i = 0; i < steps && phase == Phase.House && rulesOverlay == null; i++)
                MoveThroughHouse(step, move, i == 0 && interact);
        }

        private void MoveThroughHouse(float dt, Vector2 move, bool interact = false)
        {
            var next = roomPosition + move * (176 * dt);
            bool atDoor = Mathf.Abs(next.x - RoomDoorX) <= RoomDoorHalfWidth;
            if (atDoor && move.y > .1f && next.y >= RoomDoorY)
            {
                LeaveHouse();
                return;
            }
            next.x = Mathf.Clamp(next.x, 373, 907);
            next.y = Mathf.Clamp(next.y, 271, atDoor ? RoomDoorY : 537);
            var traveled = next - roomPosition;
            roomPosition = next;
            RenderHouseLeader(traveled);
            bool atBed = roomPosition.y <= 279 && roomPosition.x is >= 385 and <= 542;
            bool enteringBed = atBed && !bedContact && traveled.sqrMagnitude > 0;
            bedContact = atBed;
            if (atBed && (enteringBed || interact)) ShowRestPrompt();
            else if (roomPosition.y <= 279 && roomPosition.x is >= 603 and <= 677 &&
                (traveled.sqrMagnitude > 0 || interact)) OpenChest();
        }

        private void RenderHouseLeader(Vector2 move)
        {
            if (move.sqrMagnitude > .01f)
            {
                roomFacing = Mathf.Abs(move.y) >= Mathf.Abs(move.x) ?
                    (move.y < 0 ? MotionPose.Up : MotionPose.Down) : MotionPose.Side;
                if (roomFacing == MotionPose.Side) roomFigure.MirrorSource = move.x > 0;
            }
            int frame = move.sqrMagnitude > .01f ? Mathf.FloorToInt(Time.unscaledTime * 12) % PartyFrames : 0;
            SetAnimationPose(roomFigure, run.Leader.Character.art, roomFacing, frame, roomFigure.MirrorSource,
                atRest: move.sqrMagnitude <= .01f);
            SeatFigure(roomFigure, run.Leader.Character.art);
            float warmth = Mathf.Clamp01(1 - Vector2.Distance(roomPosition,new Vector2(500,249)) / 210);
            var roomLight = Color.Lerp(Color.white,new Color(1,.86f,.68f),warmth);
            roomFigure.Sprite.color = roomLight;
            roomFigure.Rim.effectColor = new Color(1,.82f,.51f,warmth*.4f);
            foreach (var (_,layer) in roomFigure.Gear) if (layer.enabled) layer.color = roomLight;
            roomFigure.Frame.anchoredPosition = ui.SnapToScreenPixel(new Vector2(roomPosition.x - FieldFigureWidth / 2,
                -roomPosition.y + FieldFigureHeight));
        }

        private void OpenChest()
        {
            if (phase != Phase.House || !openedHouses.Add(currentHouse)) return;
            chestDraft = true;
            battleGold = paidRefreshes = 0;
            battleStartingLevels = Array.Empty<int>();
            offers = RollHouseLoot();
            report = "Pick one reward from the chest.";
            sounds.Reward();
            Open(Phase.Draft);
        }

        private void LeaveHouse()
        {
            if (phase != Phase.House) return;
            position = region.Move(currentHouse.Door, new Vector2(0, 8));
            facing = Vector2.up;
            trail.Walk(position);
            cameraReady = false;
            currentHouse = null;
            Open(Phase.Field);
        }

        private void GoldAmount(string amount, float x, float y, float width, Transform parent = null)
        {
            ui.Picture("gold_coin", x, y + 6, 24, 24, parent);
            ui.Label(amount, x + 30, y, width, 36, 18, Gold, bold: true, parent: parent);
        }

        private void ShowFullMap()
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, FieldWidth, FieldHeight, new Color(Ink.r, Ink.g, Ink.b, .92f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            const float width = 768, height = 576, left = 256, top = 70;
            ui.Label(run.CurrentWave.region, left, 19, width, 43, 29, Cream, bold: true, parent: parent);
            ui.Frame(left - 4, top - 4, width + 8, height + 8, Gold, Ink, parent);
            ui.Picture(run.CurrentWave.mapArt, left, top, width, height, parent, false);
            DrawSpecialMapMarkers(parent, left, top, width, height, 9);
            DrawRoadMap(parent, left, top, width, height);
            DrawSupplyMapMarkers(parent, left, top, width, height, 24, showBottles: true);
            DrawCottageMapMarkers(parent, left, top, width, height, 11);
            ui.Label("Gear cottage", 632, 23, 112, 36, 16, Gold, parent: parent);
            ui.Label("Lesson cottage", 758, 23, 124, 36, 16, Mint, parent: parent);
            ui.Label("Special monster", 897, 23, 134, 36, 16, Rose, parent: parent);
            ui.Label("Available bed", 256, 656, 150, 44, 16, BedMarker, parent: parent);
            ui.Picture(HealthBottle, 413, 666, 17, 25, parent);
            ui.Label("HP bottle", 435, 656, 110, 44, 16, HealthMarker, parent: parent);
            ui.Picture(ManaBottle, 550, 666, 17, 25, parent);
            ui.Label("Mana bottle", 572, 656, 149, 44, 16, ManaMarker, parent: parent);
            var point = new Vector2(left + width * position.x / region.Width, top + height * position.y / region.Height);
            ui.Box(point.x - 6, point.y - 6, 12, 12, Ink, parent);
            ui.Box(point.x - 4, point.y - 4, 8, 8, Gold, parent);
            ui.Action("Close map", 818, 656, 206, 44, CloseBattleHelp, true, parent);
        }

        private void DrawSpecialMapMarkers(Transform parent, float x, float y, float width, float height, float size)
        {
            foreach (var special in Layout.Specials)
            {
                if (clearedSpecials.Contains(special)) continue;
                var point = special.Position;
                float left = x + width * point.x / region.Width - size / 2;
                float top = y + height * point.y / region.Height - size / 2;
                ui.Box(left - 1, top - 1, size + 2, size + 2, Ink, parent);
                ui.Box(left, top, size, size, Rose, parent);
            }
        }

        private void DrawNotice(float x, float y, float width, Transform parent = null)
        {
            if (string.IsNullOrEmpty(fieldNotice)) return;
            if (noticeView != null) Destroy(noticeView);
            var background = ui.RoundedBox(x, y, width, 42, new Color(Ink.r, Ink.g, Ink.b, .92f), parent);
            noticeView = background.gameObject;
            ui.Label(fieldNotice, 9, 0, width - 18, 42, 17, Cream, TextAnchor.MiddleCenter, parent: background.transform);
            noticeUntil = Time.unscaledTime + 3;
            fieldNotice = null;
        }

        private void PlayEquipGlint()
        {
            if (pendingEquip is not { } equipment) return;
            pendingEquip = null;
            int index = run.Active.IndexOf(equipment.Member);
            if (index < 0) return;
            var outfit = fieldParty[index].Outfit;
            float x = equipment.Slot switch { "Blade" => 8, "Ward" => 19, _ => 17 };
            float y = equipment.Slot switch { "Sigil" => 22, "Ward" => 26, _ => 24 };
            equipGlint = ui.Picture("equip_glint", outfit.sizeDelta.x * x / 28 - 15,
                outfit.sizeDelta.y * y / 35 - 15, 30, 30, outfit);
            equipGlintAt = Time.unscaledTime;
            AnimateEquipGlint();
        }

        private void AnimateEquipGlint()
        {
            if (equipGlint == null) return;
            int frame = Mathf.FloorToInt((Time.unscaledTime - equipGlintAt) / .11f);
            equipGlint.enabled = frame < 4;
            if (frame < 4) equipGlint.sprite = ui.AtlasFrame("equip_glint", 4, 1, 0, frame);
            else equipGlint = null;
        }

        private void DrawStepDust()
        {
            foreach (var (image, point, starts) in stepDust)
            {
                int frame = Mathf.FloorToInt((Time.unscaledTime - starts) / .055f);
                image.enabled = starts >= 0 && frame < 4;
                if (!image.enabled) continue;
                var feet = ui.SnapToScreenPixel((point - fieldOrigin) * FieldScale);
                image.rectTransform.anchoredPosition = new Vector2(feet.x - 15, -feet.y + 15);
                image.color = new Color(1, 1, 1, .64f);
                image.sprite = ui.AtlasFrame("walk_dust", 4, 1, 0, frame);
            }
        }

        private Vector2 PassingOffset(int slot, Vector2 trailPoint)
        {
            const float clearance = 16;
            float Clearance(Vector2 point)
            {
                float squared = clearance * clearance;
                for (int i = 0; i < slot; i++)
                    squared = Mathf.Min(squared,(point-fieldParty[i].DisplayPoint).sqrMagnitude);
                return squared;
            }
            if (Clearance(trailPoint) >= clearance * clearance) return Vector2.zero;
            Vector2 best = Vector2.zero;
            float bestCost = float.MaxValue;
            // Search nearby walkable ground only while two stretches of trail cross.
            // Prefer the same side as the previous step to keep the detour continuous.
            for (int ring = 1; ring <= 3; ring++)
            for (int side = 0; side < 8; side++)
            {
                float angle = side * Mathf.PI / 4;
                var offset = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * (ring * 8);
                var candidate = region.Move(trailPoint,offset);
                if ((candidate-trailPoint-offset).sqrMagnitude > .01f) continue;
                float cost = clearance * clearance - Clearance(candidate);
                cost = cost * 8 + offset.sqrMagnitude + .6f*(offset-fieldParty[slot].PassingOffset).sqrMagnitude;
                if (cost >= bestCost) continue;
                bestCost = cost;
                best = offset;
            }
            return best;
        }

        private void RenderField(bool moving, float dt)
        {
            var view = new Vector2(FieldWidth, FieldHeight) / FieldScale;
            float gateLookAhead = (run.Wave == 0 ? 89 : 62) * Mathf.Clamp01(1 - Vector2.Distance(position, region.Entry) / 125);
            var target = new Vector2(Mathf.Clamp(position.x - view.x / 2, 0, region.Width - view.x),
                Mathf.Clamp(position.y - view.y / 2 - gateLookAhead, 0, region.Height - view.y));
            if (!cameraReady) cameraPosition = target;
            else if (dt > 0) cameraPosition = Vector2.SmoothDamp(cameraPosition, target, ref cameraVelocity, .12f,
                Mathf.Infinity, dt);
            cameraReady = true;
            fieldOrigin = ui.SnapToScreenPixel(cameraPosition * FieldScale) / FieldScale;
            mapImage.uvRect = new Rect(fieldOrigin.x / region.Width, 1 - (fieldOrigin.y + view.y) / region.Height,
                view.x / region.Width, view.y / region.Height);
            var gate = (region.Entry + new Vector2(0, -17) - fieldOrigin) * FieldScale;
            gateLight.rectTransform.anchoredPosition = ui.SnapToScreenPixel(new Vector2(gate.x - 94, -gate.y + 56));
            var gateTint = gateLight.color;
            gateTint.a = .27f + .06f * Mathf.Sin(Time.unscaledTime * 2.1f);
            gateLight.color = gateTint;
            AnimateFountains();
            mapMarker.anchoredPosition = new Vector2(position.x / region.Width * MiniMapWidth,
                -position.y / region.Height * MiniMapHeight);
            foreach (var (encounter, marker) in fieldSpecials)
            {
                var feet = ui.SnapToScreenPixel((encounter.Position - fieldOrigin) * FieldScale);
                marker.anchoredPosition = new Vector2(feet.x - 51, -feet.y + 86);
            }
            for (int i = 0; i < fieldOmens.Count; i++)
            {
                var aura = fieldOmens[i];
                var tint = aura.color;
                tint.a = .54f + .14f * Mathf.Sin(Time.unscaledTime * 1.6f + i * 1.8f);
                aura.color = tint;
            }
            foreach (var (site, marker) in fieldSupplies)
            {
                var feet = ui.SnapToScreenPixel((site.Position - fieldOrigin) * FieldScale);
                marker.anchoredPosition = new Vector2(feet.x - 18, -feet.y + 41);
            }
            foreach (var (site, marker) in eventMarkers)
            {
                var point = (site - fieldOrigin) * FieldScale;
                marker.anchoredPosition = new Vector2(point.x - 32, 54 - point.y);
            }
            fieldDepth.Clear();
            foreach (var (house, marker) in fieldCottages)
            {
                var feet = ui.SnapToScreenPixel((house.Foot - fieldOrigin) * FieldScale);
                marker.anchoredPosition = new Vector2(feet.x - 18 * FieldScale, -feet.y + 34 * FieldScale);
                fieldDepth.Add((marker, house.Foot.y));
            }

            int firstSibling = fieldParty[0].Frame.parent.childCount - fieldParty.Count - fieldCottages.Count;
            for (int i = 0; i < fieldParty.Count; i++)
            {
                Vector2 direction = facing;
                Vector2 point = i == 0 ? position : trail.At(i, out direction);
                var figure = fieldParty[i];
                var travel = point - figure.LastFieldPoint;
                bool firstPlacement = !figure.FieldPlaced;
                float step = firstPlacement ? 0 : travel.magnitude;
                if (!firstPlacement) direction = travel;
                figure.LastFieldPoint = point;
                figure.FieldPlaced = true;
                int contact = Mathf.FloorToInt(figure.Stride / (StudyStride * 4));
                figure.Stride += step;
                if (moving && Mathf.FloorToInt(figure.Stride / (StudyStride * 4)) != contact &&
                    run.Active[i].Character.art is not ("wispwing" or "sunbird"))
                {
                    var heel = point - direction.normalized * 2 + Vector2.Perpendicular(direction.normalized) * (contact % 2 == 0 ? 2 : -2);
                    stepDust[dustIndex] = (stepDust[dustIndex].Image, heel, Time.unscaledTime);
                    dustIndex = (dustIndex + 1) % stepDust.Length;
                }
                float x = Mathf.Abs(direction.x), y = Mathf.Abs(direction.y);
                // Preserve the active axis near diagonals so a thumb drag does not flip poses every frame.
                if (x > 0 || y > 0)
                {
                    bool sideways = figure.FieldFacing == MotionPose.Side ? x > y * .8f : x > y * 1.2f;
                    figure.FieldFacing = sideways ? MotionPose.Side : direction.y >= 0 ? MotionPose.Down : MotionPose.Up;
                }
                int frame = moving && step > .01f ? Mathf.FloorToInt(figure.Stride / StudyStride) % PartyFrames : 0;
                bool side = figure.FieldFacing == MotionPose.Side;
                if (side && direction.x != 0) figure.MirrorSource = direction.x > 0;
                SetAnimationPose(figure, run.Active[i].Character.art, figure.FieldFacing, frame,
                    side && figure.MirrorSource, atRest: !moving || step <= .01f);
                SeatFigure(figure, run.Active[i].Character.art);
                float shade = region.CanopyShade(point);
                Color light = Color.Lerp(Color.white, new Color(.73f,.81f,.89f), shade);
                foreach (var house in Layout.Houses)
                {
                    float distance = Vector2.Distance(point, house.Door + Vector2.left * 5);
                    if (distance < 24) light = Color.Lerp(light, new Color(1,.88f,.68f), 1 - distance / 24);
                }
                figure.Rim.effectColor = new Color(1,.80f,.52f,(1-light.b)*.68f);
                figure.Sprite.color = light;
                foreach (var (_, layer) in figure.Gear) if (layer.sprite != null) layer.color = light;
                Vector2 offset = i==0 ? Vector2.zero : PassingOffset(i,point);
                figure.PassingOffset = firstPlacement ? offset : Vector2.MoveTowards(figure.PassingOffset,offset,dt*90);
                figure.DisplayPoint = region.Move(point,figure.PassingOffset);
                var feet = ui.SnapToScreenPixel((figure.DisplayPoint - fieldOrigin) * FieldScale);
                figure.Frame.anchoredPosition = new Vector2(feet.x - FieldFigureWidth / 2, -feet.y + FieldFigureHeight);
                fieldDepth.Add((figure.Frame, figure.DisplayPoint.y + (i==0 ? .01f : 0)));
            }
            fieldDepth.Sort((a, b) => a.Y.CompareTo(b.Y));
            for (int i = 0; i < fieldDepth.Count; i++)
                if (fieldDepth[i].Frame.GetSiblingIndex() != firstSibling + i)
                    fieldDepth[i].Frame.SetSiblingIndex(firstSibling + i);
        }

        private void SeatFigure(Figure figure, string id)
        {
            var sprite = figure.Sprite.sprite;
            if (sprite == null) return;
            var image = figure.Sprite.rectTransform;
            float height = Mathf.Min(image.rect.height, image.rect.width * sprite.rect.height / sprite.rect.width);
            // Unity aspect-fits around the Image pivot. Measure the visible sole in frame space
            // so reach frames, padded art and rotated poses all use the same floor.
            float bottom = image.rect.yMin + (image.rect.height - height) * image.pivot.y;
            var sole = figure.Frame.InverseTransformPoint(image.TransformPoint(
                new Vector3(image.rect.center.x, bottom + height * ui.SoleMargin(sprite))));
            float hover = id is "wispwing" or "sunbird" ? 14 + 3 * Mathf.Sin(Time.unscaledTime * 4) : 0;
            var anchor = figure.Outfit.anchoredPosition;
            anchor.y += figure.Frame.rect.yMin + hover - sole.y;
            figure.Outfit.anchoredPosition = ui.SnapToScreenPixel(anchor);
            if(figure.CastShadow)figure.CastShadow.Follow(figure.Sprite);
        }

        private GroundSilhouette DrawCastShadow(float width,float height,RectTransform frame)
        {
            var cast=ui.RectAt("Cast shadow",0,0,width,height,frame).gameObject.AddComponent<GroundSilhouette>();
            cast.raycastTarget=false;
            cast.color=new Color(.18f,.15f,.27f,.36f);
            return cast;
        }

        private Figure DrawFigure(PartyMember member, float x, float y, float w, float h, Transform parent = null,
            bool grounded = false, bool facesEnemy = false)
        {
            var frame = ui.RectAt(member.Name + " sprite", x, y, w, h, parent);
            var castShadow=grounded || facesEnemy ? DrawCastShadow(w,h,frame) : null;
            var floorLight = facesEnemy ? ui.Glow(-w*.35f,h*.65f,w*1.7f,h*.7f,Color.clear,frame) : null;
            if (grounded || facesEnemy)
            {
                ui.Glow(w * .22f, h - 11, w * .56f, 18, new Color(.09f, .085f, .13f, .89f), frame);
                if (member.Character.art is not ("wispwing" or "sunbird"))
                    ui.Glow(w * .32f, h - 6, w * .36f, 8, new Color(.065f, .06f, .09f, .94f), frame);
            }
            else DrawShadow(w, h, frame);
            var outfit = ui.RectAt("Outfit", w / 2, h / 2, w, h, frame);
            outfit.pivot = Vector2.one * .5f;
            var figure = new Figure
            {
                Frame = frame, FloorLight = floorLight, CastShadow = castShadow,
                Outfit = outfit,
                Sprite = ui.Picture(member.Character.art, 0, 0, w, h, outfit),
                GearFamily = member.Character.gearFamily,
                HeadgearDrop = member.Character.headgearDrop,
                ExtendedStrike = member.Character.extendedStrike,
                PortraitIdle = member.Character.portraitIdle,
                FacesEnemy = facesEnemy,
                FixedPose = member.Character.fixedPose,
                SourcePose = member.Character.sourcePose,
                DirectionalSourcePose = member.Character.directionalSourcePose,
                EquippedBlade = member.Weapons.Any(),
                Gear = member.Gear.Where(entry => !entry.Value.Item)
                    .OrderBy(entry => entry.Value.Weapon ? 1 : 0)
                    .Concat(member.Gear.Where(entry => entry.Value.Item).TakeLast(1))
                    .Select(entry =>
                    {
                        var layer = ui.Picture(entry.Value.art, 0, 0, w, h, outfit);
                        if (entry.Key == "Blade2")
                        {
                            layer.rectTransform.pivot = new Vector2(1, 1);
                            layer.rectTransform.localScale = new Vector3(-1, 1, 1);
                        }
                        return (entry.Value, layer);
                    }).ToArray(),
                Home = frame.anchoredPosition
            };
            if (grounded || facesEnemy)
            {
                figure.Rim = figure.Sprite.gameObject.AddComponent<Shadow>();
                figure.Rim.effectDistance = ui.SnapToScreenPixel(new Vector2(-1.5f,1.5f));
                figure.Rim.effectColor = Color.clear;
            }
            SetAnimationPose(figure, member.Character.art, MotionPose.BattleIdle, 0, false);
            return figure;
        }

        private void SetAnimationPose(Figure figure, string id, MotionPose pose, int frameNumber, bool mirror,
            bool atRest = false)
        {
            int frameIndex = (int)pose * PartyFrames * 2 + frameNumber * 2 + (mirror ? 1 : 0);
            if (atRest) frameIndex += 2 * PartyFrames * ((int)MotionPose.BattleIdle + 1);
            if (figure.Pose == frameIndex) return;
            figure.Pose = frameIndex;
            var size = figure.Outfit.sizeDelta;
            // Ren uses a denser 32-pixel source. Scale his whole rig around the sole,
            // including both grips, to the crown height of the human cast.
            float scale = id == "ren18" && (figure.FacesEnemy || figure.Rim != null) ? .85f : 1f;
            // One held compression frame reads as breathing at phone size.
            // The sole is registered after this transform, keeping the planted boot still.
            float posture = figure.FacesEnemy && pose == MotionPose.BattleIdle && frameNumber is 5 or 6 ? .965f : 1;
            figure.Outfit.localScale = new Vector3(mirror ? -scale : scale, scale * posture, 1);
            if (motionStudy > 0 && (id == "review_wayfarer" || id == "review_lancer"))
            {
                figure.Sprite.sprite = studyPoses[id == "review_lancer" ? 1 : 0,(int)pose,frameNumber];
                figure.Sprite.rectTransform.sizeDelta = size * 1.45f;
                figure.Sprite.rectTransform.anchoredPosition = new Vector2(-size.x*.225f,size.y*.24f);
                return;
            }
            if (figure.SourcePose)
                PoseSourceSprite(figure, id, pose, frameNumber, size, mirror);
            else
            {
                var motion = figure.EquippedBlade ? ui.MotionFrame(id + "_unarmed", pose, frameNumber) : null;
                motion ??= ui.MotionFrame(id, pose, frameNumber);
                bool stepping = frameNumber % 2 == 1;
                if (figure.FacesEnemy && pose == MotionPose.BattleIdle)
                    figure.Sprite.sprite = (figure.EquippedBlade ? ui.MotionFrame(id + "_unarmed", MotionPose.Side, 0) : null)
                        ?? ui.MotionFrame(id, MotionPose.Side, 0) ?? ui.SpriteFor(id);
                else if (figure.PortraitIdle && (!figure.EquippedBlade || id == "ren18") &&
                    (pose == MotionPose.BattleIdle || pose == MotionPose.Down && atRest))
                    figure.Sprite.sprite = ui.SpriteFor(id);
                else if (motion != null)
                    figure.Sprite.sprite = motion;
                else if (figure.FixedPose)
                {
                    figure.Outfit.anchoredPosition = new Vector2(size.x / 2,
                        -size.y / 2 + (stepping ? Mathf.Round(size.y / 35f) : 0));
                    figure.Sprite.sprite = ui.SpriteFor(id);
                }
                else
                {
                    string facing = Mathf.Min((int)pose, 2) switch { 0 => "front", 1 => "back", _ => "side" };
                    string suffix = stepping ? "_walk" : "";
                    figure.Sprite.sprite = ui.SpriteFor(id + "_" + facing + suffix) ?? ui.SpriteFor(id);
                }
                bool legacyFall = motion == null && pose == MotionPose.Fallen;
                figure.Outfit.localRotation = legacyFall ? Quaternion.Euler(0, 0, -90) : Quaternion.identity;
                if (motion != null || legacyFall)
                {
                    float breath = pose == MotionPose.BattleIdle && frameNumber == 6
                        ? Mathf.Min(size.x / 32f, size.y / 28f) : 0;
                    figure.Outfit.anchoredPosition = ui.SnapToScreenPixel(new Vector2(size.x / 2,
                        -size.y / 2 + breath - (legacyFall ? size.y * .36f : 0)));
                }
            }
            if (id == "ren18")
                FitPoseLayer(figure.Sprite, size, false);
            if (figure.ExtendedStrike)
            {
                var spriteRect = figure.Sprite.rectTransform;
                spriteRect.anchoredPosition = Vector2.zero;
                spriteRect.sizeDelta = size;
                if (!figure.EquippedBlade && frameNumber == 2 && pose is (MotionPose.Attack or MotionPose.Skill))
                {
                    float unit = Mathf.Min(size.x / 64f, size.y / 56f);
                    var reach = ui.AtlasFrame("reach_" + id, 2, 1, 0, pose == MotionPose.Attack ? 0 : 1);
                    if (reach != null)
                    {
                        figure.Sprite.sprite = reach;
                        spriteRect.sizeDelta = new Vector2(128 * unit, 56 * unit);
                        spriteRect.anchoredPosition = new Vector2((size.x - 64 * unit) / 2 - 64 * unit,
                            (56 * unit - size.y) / 2);
                    }
                }
            }
            foreach (var (item, layer) in figure.Gear)
            {
                bool battleReady = figure.FacesEnemy && pose == MotionPose.BattleIdle;
                var gearPose = battleReady ? MotionPose.Side : pose;
                int gearFrame = battleReady ? 0 : frameNumber;
                var frame = figure.SourcePose ? SourceGearFrame(item, gearPose, gearFrame)
                    : ui.GearFrame(item.art, item.tier, gearPose, gearFrame)
                        ?? ui.GearFrame(figure.GearFamily + item.WornArt, item.tier, gearPose, gearFrame);
                layer.sprite = frame != null ? frame : ui.SpriteFor(item.art);
                layer.enabled = layer.sprite != null;
                if (frame != null)
                {
                    layer.color = Color.white;
                    float pixelsToCanvas = Mathf.Min(size.x / 32f, size.y / 28f);
                    float drop = item.WornArt == "circlet" && pose != MotionPose.Fallen ? figure.HeadgearDrop : 0;
                    FitPoseLayer(layer, size, layer.rectTransform.localScale.x < 0);
                    layer.rectTransform.anchoredPosition += Vector2.down * (drop * pixelsToCanvas);
                    continue;
                }
                // New gear can ship with an icon while its worn pose atlas is being drawn.
                var anchor = item.slot switch
                {
                    "Blade" => new Vector2(.16f, .43f),
                    "Ward" => new Vector2(.62f, .49f),
                    "Relic" => new Vector2(.58f, .62f),
                    _ => new Vector2(.37f, .13f)
                };
                layer.rectTransform.anchoredPosition = new Vector2(size.x * anchor.x, -size.y * anchor.y);
                layer.rectTransform.sizeDelta = Vector2.one * size.x * .28f;
                layer.color = TierColor(item.tier);
            }
        }

        private static void FitPoseLayer(Image layer, Vector2 size, bool mirrored)
        {
            var rect = layer.rectTransform;
            bool padded = layer.sprite.rect.size == new Vector2(48, 44);
            float pixel = Mathf.Min(size.x / 32, size.y / 28);
            var native = padded ? layer.sprite.rect.size * pixel : size;
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = native;
            float left = (size.x - native.x) / 2;
            rect.anchoredPosition = new Vector2(mirrored ? size.x - left : left, padded ? 8 * pixel : 0);
        }

        private Sprite SourceGearFrame(RewardDefinition item, MotionPose pose, int frame)
        {
            string id = "source_gear_" + item.WornArt + "_" + item.tier;
            var sprite = item.slot == "Blade"
                ? ui.AtlasFrame(id, 4, 2, pose == MotionPose.Skill ? 1 : 0,
                    pose is MotionPose.Attack or MotionPose.Skill ? Mathf.Min(frame, 3) : 0)
                : ui.SpriteFor(id);
            return sprite ?? ui.GearFrame(item.WornArt, item.tier, MotionPose.BattleIdle, 0);
        }

        private void PoseSourceSprite(Figure figure, string id, MotionPose pose, int frame, Vector2 size, bool mirror)
        {
            // Move the approved sprite as a whole so every pose keeps the same face and silhouette.
            var sprite = figure.DirectionalSourcePose ? ui.SpriteFor(id + (pose switch
            {
                MotionPose.Down => "_front",
                MotionPose.Up => "_back",
                _ => "_side"
            })) : figure.EquippedBlade ? ui.SpriteFor(id + "_unarmed") : null;
            figure.Sprite.sprite = sprite ?? ui.SpriteFor(id);
            float rise = pose switch
            {
                MotionPose.Down or MotionPose.Up or MotionPose.Side => frame % 4 == 2 ? .038f : frame % 2 == 1 ? .018f : 0,
                MotionPose.Attack => frame == 2 ? .035f : 0,
                MotionPose.Skill => frame == 2 ? .06f : 0,
                MotionPose.Guard => frame is 1 or 2 ? -.04f : 0,
                MotionPose.Fallen => -.27f,
                _ => 0
            };
            float lean = pose switch
            {
                MotionPose.Attack => frame switch { 1 => -9, 2 => 12, 3 => 4, _ => 0 },
                MotionPose.Guard => frame is 1 or 2 ? 6 : 0,
                MotionPose.Hit => frame == 1 ? -8 : 0,
                MotionPose.Fallen => -90,
                _ => 0
            };
            figure.Outfit.anchoredPosition = ui.SnapToScreenPixel(new Vector2(size.x / 2, -size.y / 2 + size.y * rise));
            figure.Outfit.localRotation = Quaternion.Euler(0, 0, mirror ? -lean : lean);
        }

        private void DrawShadow(float width, float height, Transform frame)
        {
            var shadow = new Color(.12f, .11f, .17f, .35f);
            ui.Box(width * .22f, height * .92f, width * .56f, height * .05f, shadow, frame);
            ui.Box(width * .32f, height * .97f, width * .36f, height * .025f, shadow, frame);
        }

        private void UpdateClock()
        {
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds == displayedSeconds) return;
            displayedSeconds = seconds;
            clock.text = FormatClock(seconds);
            clock.color = remaining <= 15 ? Rose : Cream;
            if (forecast != null) forecast.text = run.journey.dungeon > 0 ? "GATE TIMER  ·  HELD" : specialFight == null ? $"GATE TIMER  ·  WIN −{BattleTimeCost:0}s" : "GATE TIMER  ·  WIN +30S";
        }

        private static string FormatClock(int seconds) => (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");

        private void StartBattle(FoeDefinition[] foes, bool isBoss) => BeginBattle(foes, isBoss, null);

        private bool BossEncounter => boss || specialFight != null;
        private bool ManualEncounter => BossEncounter || run.journey.dungeon > 0;

        private void BeginBattle(FoeDefinition[] foes, bool isBoss, FieldEncounter special)
        {
            PlayEncounter(foes, isBoss, special, random.Next());
        }

        private void PlayEncounter(FoeDefinition[] foes, bool isBoss, FieldEncounter special, int seed)
        {
            boss = isBoss;
            specialFight = special;
            var terrain = boss ? EncounterTerrain.Courtyard : region.TerrainAt(position);
            battleArena = foes.Any(foe => foe.art == "review_slime") ? (approved18Rehearsal ? run.CurrentWave.arenaArt : "review_courtyard") : run.CurrentWave.ArenaFor(terrain);
            if (ManualEncounter) autoBattle = false;
            int pressure = run.Pressure(boss ? 0 : remaining);
            if (special != null) pressure = Mathf.Max(1, pressure);
            SaveCheckpoint(Phase.Battle, foes, seed);
            battle = new PartyBattle(run, new System.Random(seed), foes, BossEncounter, pressure);
            selectedTarget = battle.Enemies.FirstOrDefault();
            nextAutoOrder = Time.unscaledTime + .3f;
            nextManualOrder = 0;
            lastActor = lastTarget = null;
            actionStarted = 0;
            impactPresented = true;
            responseAt = 0;
            report = run.journey.dungeon > 0 ? $"{run.journey.challenge}  ·  {run.journey.dungeon} {(run.journey.dungeon == 1 ? "fight" : "fights")} left" : ManualEncounter ? foes[0].arrival : "Monsters block the road.";
            Open(Phase.Battle);
        }

        private void DrawBattle()
        {
            DrawBattlefield();
            figures.Clear();

            bool grid = battle.Enemies.Length > 4;
            bool solo = BossEncounter && battle.Enemies.Length == 1;
            DrawStandards();
            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                var enemy = battle.Enemies[i];
                float size = solo ? 270 : grid ? 110 : 126;
                float x = solo ? 228 : grid ? 85 + 145 * (i % 4) + 29 * (i / 4) : 135 + 142 * i;
                float y = solo ? 180 : grid ? 190 + 132 * (i / 4) : 233 + 39 * (i % 2);
                var frame = ui.RectAt(enemy.Definition.name + " sprite", x, y, size, size);
                var castShadow=DrawCastShadow(size,size,frame);
                ui.Glow(size*.18f,size-7,size*.64f,14,new Color(.10f,.08f,.13f,.88f),frame);
                var sprite = ui.Picture(enemy.Definition.art, 0, 0, size, size, frame);
                sprite.name = enemy.Definition.name + " target";
                sprite.raycastTarget = true;
                var hitArea = sprite.gameObject.AddComponent<Button>();
                hitArea.targetGraphic = sprite;
                hitArea.transition = Selectable.Transition.None;
                hitArea.navigation = new Navigation { mode = Navigation.Mode.None };
                hitArea.onClick.AddListener(() => ChooseTarget(enemy));
                if (grid)
                {
                    ui.Box(size / 2 - 10, size - 13, 20, 18, BattleFace, frame);
                    ui.Label((i + 1).ToString(), size / 2 - 10, size - 13, 20, 18, 12, Cream,
                        TextAnchor.MiddleCenter, true, frame);
                }
                figures.Add(enemy, new Figure { Frame = frame, Sprite = sprite, CastShadow = castShadow, Home = frame.anchoredPosition, Tempo = i * .37f });
            }

            for (int i = 0; i < run.Active.Count; i++)
            {
                var member = run.Active[i];
                var figure = DrawFigure(member, 803 + i * 77, 203 + i * 51, 111, 120, facesEnemy: true);
                figure.Tempo = i * .31f;
                figures.Add(member, figure);
            }

            impactSprite = ui.Picture("fx_slash", 0, 0, 150, 124);
            bossEffects.Clear();
            for (int i = 0; i < run.Active.Count; i++)
            {
                var effect = ui.Picture("", 0, 0, 156, 132);
                bossEffects.Add(effect);
            }
            bossTellPlate = ui.RoundedBox(363, 82, 554, 35, new Color(Ink.r, Ink.g, Ink.b, .91f));
            bossTell = ui.Label("", 10, 0, 534, 35, 17, Rose, TextAnchor.MiddleCenter, true, bossTellPlate.transform);
            bossTellPlate.gameObject.SetActive(false);
            targetMarker = ui.Picture("target_arrow", 0, 0, 24, 18);
            comboLabel = ui.Label("", 300, 90, 680, 42, 29, Gold, TextAnchor.MiddleCenter, true);
            var comboOutline = comboLabel.gameObject.AddComponent<Outline>();
            comboOutline.effectColor = Ink;
            comboOutline.effectDistance = new Vector2(2, -2);
            comboUntil = 0;
            comboLabel.enabled = false;
            impactAmount = DrawFloatingNumber();
            recoverAmount = DrawFloatingNumber();
            extraImpactAmounts.Clear();
            for (int i = 0; i < figures.Count; i++) extraImpactAmounts.Add(DrawFloatingNumber());
            impactSprite.enabled = false;

            DrawBattleOverlays();
            DrawStudyLabel();
            DrawBattleConsole(grid);
            RefreshBattle();
        }

        private void QueueOrder(Order order)
        {
            if (battle.Selecting == null || rulesOverlay != null || Time.unscaledTime < nextManualOrder) return;
            if (order == Order.Skill) { ShowSkillList(battle.Selecting, true); return; }
            EnsureTarget();
            Submit(order, order == Order.Guard ? null : selectedTarget);
        }

        private void ChooseTarget(EnemySlot target)
        {
            if (battle.Resolving || target.Health <= 0) return;
            if (selectedTarget != target) sounds.Tick();
            selectedTarget = target;
            RefreshBattle();
        }

        private void EnsureTarget()
        {
            if (selectedTarget == null || selectedTarget.Health <= 0)
                selectedTarget = battle.Enemies.FirstOrDefault(enemy => enemy.Health > 0);
        }

        private void CycleTarget()
        {
            var living = battle.Enemies.Where(enemy => enemy.Health > 0).ToArray();
            if (living.Length > 0) ChooseTarget(living[(Array.IndexOf(living, selectedTarget) + 1) % living.Length]);
        }

        private void Submit(Order order, EnemySlot target, SkillDefinition skill = null, PartyMember patient = null)
        {
            bool manual = !autoBattle && (ManualEncounter || battle.Selecting?.Automatic == false);
            if (!battle.Submit(order, target, skill, patient)) return;
            if (manual) sounds.Tick();
            nextManualOrder = Time.unscaledTime + .12f;
            responseAt = Time.unscaledTime + .16f;
            RefreshBattle();
        }

        private void UndoOrder()
        {
            if (!battle.Undo(out var target)) return;
            sounds.Tick();
            if (target != null) selectedTarget = target;
            nextManualOrder = 0;
            RefreshBattle();
        }

        private void ToggleAuto()
        {
            if (ManualEncounter) return;
            autoBattle = !autoBattle;
            nextAutoOrder = Time.unscaledTime + .18f;
            RefreshBattle();
        }

        private void UpdateBattle()
        {
            if (rulesOverlay != null) return;
            if (battle.Resolving && impactPresented && Time.unscaledTime >= responseAt)
            {
                if (battle.PreviewNext(out lastActor, out windupPose, out facingTarget))
                {
                    actionStarted = Time.unscaledTime;
                    sounds.Windup(windupPose, lastActor is EnemySlot, battleSpeed);
                    responseAt = actionStarted + ActionDuration;
                    lastTarget = null;
                    actionImpact = default;
                    impactPresented = false;
                    RefreshTurnOrder();
                }
                else if (battle.Won) { WinBattle(); return; }
                else if (battle.Lost) { CompleteExpedition(false); return; }
                else
                {
                    battle.BeginRound();
                    lastActor = lastTarget = null;
                    RefreshBattle();
                }
            }

            RenderBattleAnimation();
            if (battle.Resolving) return;
            if (Keyboard.current?.fKey.wasPressedThisFrame ?? false)
            {
                ShowRetreat();
                return;
            }
            if (battle.Selecting != null && (autoBattle || battle.Selecting.Automatic && !ManualEncounter) && Time.unscaledTime >= nextAutoOrder)
            {
                var plan = battle.AutoOrder(battle.Selecting);
                if (plan.Target != null) selectedTarget = plan.Target;
                Submit(plan.Order, plan.Target, plan.Skill);
                nextAutoOrder = Time.unscaledTime + .13f;
                return;
            }

            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) UndoOrder();
            if (keys.tabKey.wasPressedThisFrame) CycleTarget();
            if (keys.digit1Key.wasPressedThisFrame) QueueOrder(Order.Attack);
            else if (keys.digit2Key.wasPressedThisFrame) QueueOrder(Order.Skill);
            else if (keys.digit3Key.wasPressedThisFrame) QueueOrder(Order.Guard);
        }

        private void ShowBattleHelp()
        {
            if (battle.Resolving || rulesOverlay != null) return;
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .88f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            InsetPanel(251, 99, 778, 522, parent, Gold);
            ui.Label("Battle help", 283, 119, 694, 61, 36, Cream, bold: true, parent: parent);
            ui.Label("BREAK", 285, 196, 650, 22, 16, Gold, bold: true, parent: parent);
            ui.Label("Hits drain the Break meter. At zero, the enemy takes extra damage and misses its next action.",
                285, 222, 705, 69, 19, Cream, TextAnchor.UpperLeft, parent: parent);
            ui.Label("STATUSES", 285, 301, 650, 22, 16, Gold, bold: true, parent: parent);
            ui.Label("Burn and Poison deal damage each round. Chill and Frozen slow turns. Weaken cuts attack. Exposed adds damage from later hits.",
                285, 326, 705, 61, 19, Cream, TextAnchor.UpperLeft, parent: parent);
            ui.Label("Regen restores HP, Haste improves initiative, Resolve blocks the next ailment, and Ward absorbs damage. Pink text shows an enemy's special and who it will target.",
                285, 402, 705, 75, 19, Cream, TextAnchor.UpperLeft, parent: parent);
            ui.Label("Attack is free. Guard restores Focus and blocks special ailments. Focus starts fresh each battle. HP and Mana carry over. Rest at cottages.",
                285, 481, 705, 55, 19, Cream, TextAnchor.UpperLeft, parent: parent);
            ui.Action("Back to battle", 795, 547, 198, 45, CloseBattleHelp, true, parent);
        }

        private void ChoosePatient(PartyMember caster, SkillDefinition skill, int page)
        {
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .88f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            int height = 146 + 67 * run.Active.Count;
            var panel = InsetPanel(349, (FieldHeight - height) / 2, 582, height, scrim.transform, Mint);
            ui.Label(skill.name + "   Choose an ally", 25, 12, 534, 46, 25, Cream, bold: true, parent: panel);
            int row = 0;
            foreach (var ally in run.Active)
            {
                bool alive = ally.Health > 0;
                var button = ui.Action("", 25, 66 + row++ * 67, 532, 57, () =>
                {
                    if (rulesOverlay != scrim.gameObject || battle.Selecting != caster || ally.Health <= 0) return;
                    CloseBattleHelp();
                    Submit(Order.Skill, selectedTarget, skill, ally);
                }, parent: panel);
                button.name = "Heal " + ally.Name;
                button.interactable = alive;
                ui.Label(ally.Name, 18, 4, 250, 49, 21, alive ? Cream : Muted, bold: true, parent: button.transform);
                string hp = alive ? $"{ally.Health} of {ally.MaxHealth()} HP" : "Fallen";
                ui.Label(hp, 267, 4, 247, 49, 20, alive ? Mint : Muted, TextAnchor.MiddleRight, parent: button.transform);
            }
            ui.Action("Back to skills", 25, height - 65, 220, 45, () => ShowSkillList(caster, true, page), parent: panel);
        }

        private void ShowSkillList(PartyMember member, bool choose, int page = 0)
        {
            if (member == null) return;
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .88f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            var skills = member.Skills.ToArray();
            const int perPage = 5;
            int rows = Mathf.Min(perPage, skills.Length - page * perPage);
            int height = 140 + rows * 71;
            float top = (FieldHeight - height) / 2;
            var panel = InsetPanel(233, top, 814, height, parent, Gold);
            ui.Label(member.Name + "   Skills", 26, 12, 414, 46, 31, Cream, bold: true, parent: panel);
            if (choose && selectedTarget != null)
            {
                string slot = battle.Enemies.Length > 1 ? $"#{selectedTarget.FormationIndex + 1} " : "";
                ui.Label("Target: " + slot + selectedTarget.Definition.name, 446, 12, 342, 46, 18, Gold,
                    TextAnchor.MiddleRight, parent: panel);
            }
            for (int row = 0; row < perPage && page * perPage + row < skills.Length; row++)
            {
                var skill = skills[page * perPage + row];
                var opening = member.Character.OpeningLesson;
                var lesson = opening?.teaches == skill ? opening : member.Lessons.FirstOrDefault(entry => entry.teaches == skill);
                int y = 65 + row * 71;
                bool affordable = !choose || battle.CanUse(member, skill);
                Transform card;
                if (choose)
                {
                    var use = BattleUtility("", 26, y, 762, 64, () =>
                    {
                        if (rulesOverlay != parent.gameObject || battle.Selecting != member) return;
                        EnsureTarget();
                        CloseBattleHelp();
                        if (battle.TargetsAlly(member, skill) && run.Active.Count(ally => ally.Health > 0) > 1)
                            ChoosePatient(member, skill, page);
                        else Submit(Order.Skill, selectedTarget, skill);
                    }, panel);
                    use.name = skill.name;
                    use.interactable = affordable;
                    card = use.transform;
                }
                else card = ui.Box(26, y, 762, 64, BattleRow, panel).transform;
                ui.Label(member.SkillRank(skill) > 1 ? skill.name + " R" + member.SkillRank(skill) : skill.name, 12, 4, 270, 27, 20, affordable ? Cream : Muted, bold: true, parent: card);
                string essentials = member.SkillPreview(skill) + (skill.BreakDamage > 0 ? $"  ·  Break {skill.BreakDamage}" : "");
                string costHint = skill.Resource switch
                {
                    CombatResource.HP => "Must keep 1 HP",
                    CombatResource.Focus => "Guard for Focus",
                    _ => "Low Mana"
                };
                ui.Label(affordable ? essentials : essentials + "  ·  " + costHint, 283, 4, 467, 27, 15,
                    affordable ? Mint : Rose, TextAnchor.MiddleRight, parent: card);
                string effect = member.SkillEffect(skill, lesson?.detail ?? member.Character.detail);
                var effectLabel = ui.Label(effect, 12, 31, 545, 28, 15, Muted, parent: card);
                effectLabel.resizeTextForBestFit = true;
                effectLabel.resizeTextMinSize = 12;
                effectLabel.resizeTextMaxSize = 15;
                ui.Label(skill.Delayed == DelayedTactic.Echo ? "" : skill.GrowthText, 558, 31, 190, 28, 15, Mint, TextAnchor.MiddleRight, parent: card);
            }
            int bottom = height - 60;
            if (page > 0) ui.Action("Previous", 26, bottom, 134, 44, () => ShowSkillList(member, choose, page - 1), parent: panel);
            if ((page + 1) * perPage < skills.Length)
                ui.Action("Next", 173, bottom, 134, 44, () => ShowSkillList(member, choose, page + 1), parent: panel);
            if (!choose && phase == Phase.Pack && run.StoredLessons.Count > 0)
                ui.Action("Stored lessons", 342, bottom, 205, 44, () => OpenPack(PackPane.Lessons), parent: panel);
            ui.Action("Close", 641, bottom, 147, 44, CloseBattleHelp, true, panel);
        }

        private void CloseBattleHelp()
        {
            if (rulesOverlay == null) return;
            ui.ClearMenuFocus();
            rulesOverlay.SetActive(false);
            Destroy(rulesOverlay);
            rulesOverlay = null;
        }

        private Text DrawFloatingNumber()
        {
            var text = ui.Label("", 0, 0, 160, 36, 25, Cream, TextAnchor.MiddleCenter, true);
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(2, -2);
            text.enabled = false;
            return text;
        }

        private void RenderBattleAnimation()
        {
            DrawTargetMarker();
            if (battleHaze != null)
            {
                float drift = Mathf.Sin(Time.unscaledTime * .82f);
                battleHaze.rectTransform.anchoredPosition = new Vector2(32 + 32 * drift, -225);
                var tint = battleHaze.color;
                tint.a = .38f + .12f * drift;
                battleHaze.color = tint;
                encounterMist.rectTransform.anchoredPosition = new Vector2(65 - 40 * drift, -316 - 6 * drift);
                var mist = encounterMist.color;
                mist.a = .25f + .09f * drift;
                encounterMist.color = mist;
            }
            float progress = lastActor == null ? 1 : Mathf.Clamp01((Time.unscaledTime - actionStarted) / ActionDuration);
            if (!impactPresented && progress >= ContactBeat)
            {
                healthBeforeImpact.Clear();
                foreach (var enemy in battle.Enemies) healthBeforeImpact.Add(enemy, enemy.Health);
                foreach (var ally in run.Active) healthBeforeImpact.Add(ally, ally.Health);
                battle.ResolveNext(out lastActor, out lastTarget, out report, out actionImpact);
                // Start recovery from the frame on which contact was actually shown, even after a stall.
                progress = ContactBeat;
                actionStarted = Time.unscaledTime - ActionDuration * ContactBeat;
                responseAt = actionStarted + ActionDuration;
                impactPresented = true;
                if (actionImpact.ChainHits > 0 || actionImpact.StoleTurn || actionImpact.Breaks > 0)
                {
                    comboLabel.text = actionImpact.StoleTurn ? "TURN STOLEN" : actionImpact.ChainHits > 0
                        ? $"FLASHOVER  x{actionImpact.ChainHits + 1}" : actionImpact.Breaks > 1 ? $"BREAK  x{actionImpact.Breaks}" : "BREAK";
                    comboUntil = Time.unscaledTime + .85f;
                    if (battle.Won && actionImpact.ChainHits > 0) responseAt = Mathf.Max(responseAt, comboUntil);
                }
                if (lastActor is PartyMember)
                {
                    run.journey.peakDamage = Math.Max(run.journey.peakDamage, actionImpact.Damage);
                    run.journey.longestChain = Math.Max(run.journey.longestChain, actionImpact.ChainHits);
                    if (actionImpact.StoleTurn) run.journey.thefts++;
                }
                sounds.Impact(actionImpact, lastActor is EnemySlot, battleSpeed);
                RefreshBattle();
            }
            int frame = progress < .12f ? 0 : !impactPresented ? 1 : progress < RecoveryBeat ? 2 : 3;
            bool impact = impactPresented && progress < 1 && lastTarget != null;
            bool contact = impact && frame == 2;
            float rise = Mathf.InverseLerp(ContactBeat, 1, progress);
            var actionPose = impactPresented ? actionImpact.Pose : windupPose;
            float jumpInterval = .055f / battleSpeed;
            float chainAge = (progress - ContactBeat) * ActionDuration;
            int extraNumber = 0;
            foreach (var (unit, figure) in figures)
            {
                var member = unit as PartyMember;
                bool acting = progress < 1 && unit == lastActor;
                object look = acting ? facingTarget : null;
                if (acting && impactPresented)
                    look = facingTarget is PartyMember && actionImpact.Healed != null ? actionImpact.Healed : lastTarget;
                bool right = member != null && look != null && figures.TryGetValue(look,out var other) &&
                    other.Home.x > figure.Home.x;
                int forward = member == null || right ? 1 : -1;
                bool struck = impact && actionImpact.Damage > 0 && unit == lastTarget;
                float advance = acting ? actionPose switch
                {
                    MotionPose.Attack => Lunge(progress, SpearThrust ? 45 : 27),
                    MotionPose.Skill => Lunge(progress, 12),
                    _ => 0
                } : 0;
                int health = member != null ? member.Health : ((EnemySlot)unit).Health;
                int splash = impact && unit != lastTarget &&
                    healthBeforeImpact.TryGetValue(unit, out int previous) ? previous - health : 0;
                int jump = impact && actionImpact.ChainHits > 0 && unit is EnemySlot victim
                    ? Array.IndexOf(actionImpact.ChainTargets, victim) : -1;
                float jumpAge = chainAge - (jump + 1) * jumpInterval;
                bool waitingForJump = jump >= 0 && jumpAge < 0;
                if (waitingForJump) splash = 0;
                struck |= splash > 0;
                int recoil = struck ? contact ? 14 : 4 : 0;
                figure.Frame.anchoredPosition = ui.SnapToScreenPixel(
                    figure.Home + new Vector2(forward * (advance - recoil), 0));
                if (member != null)
                {
                    bool falling = struck && frame < 3;
                    var pose = member.Health <= 0 && !falling ? MotionPose.Fallen
                        : acting ? actionPose : struck ? MotionPose.Hit : MotionPose.BattleIdle;
                    int poseFrame = pose switch
                    {
                        MotionPose.BattleIdle => Mathf.FloorToInt((Time.unscaledTime + figure.Tempo) * 5) % PartyFrames,
                        MotionPose.Hit => contact ? 1 : 3,
                        _ => frame
                    };
                    if (motionStudy > 0 && acting && pose is (MotionPose.Attack or MotionPose.Skill))
                    {
                        poseFrame = StudyActionFrame(progress);
                        StageStudyStrike(figure, progress);
                    }
                    SetAnimationPose(figure, member.Character.art, pose, poseFrame, right);
                    SeatFigure(figure, member.Character.art);
                }
                else if (unit is EnemySlot enemy)
                {
                    bool takingHit = struck && progress < .9f;
                    figure.Frame.gameObject.SetActive(enemy.Health > 0 || takingHit || waitingForJump);
                    int idleFrame = Mathf.FloorToInt((Time.unscaledTime + figure.Tempo) * 4) % 4 == 1 ? 1 : 0;
                    int enemyFrame = struck || acting && actionPose == MotionPose.Hit ? 4
                        : acting ? frame switch { 1 => 2, 2 => 3, _ => 0 }
                        : battle.SpecialThisRound(enemy) ? 2 : idleFrame;
                    if (enemy.Definition.sourcePose)
                    {
                        figure.Sprite.color = struck && contact ? Hex("FFA8B0") : Color.white;
                    }
                    else
                    {
                        figure.Sprite.sprite = ui.AtlasFrame("foe_" + enemy.Definition.art, 5, 1, 0, enemyFrame)
                            ?? ui.SpriteFor(enemy.Definition.art);
                        figure.Sprite.color = struck && contact && progress < .47f ? Hex("FFA8B0") : Color.white;
                    }
                    if (boss && battle.Enraged(enemy) && !struck)
                        figure.Sprite.color = Color.Lerp(Hex("FF947C"), Color.white, .35f + .25f * Mathf.Sin(Time.unscaledTime * 5));
                    if (jump >= 0 && jumpAge >= 0 && jumpAge < .10f)
                        figure.Sprite.color = Hex("FFCD78");
                    var sprite = figure.Sprite.sprite;
                    if (sprite != null)
                    {
                        var box = figure.Frame.sizeDelta;
                        float height = Mathf.Min(box.y, box.x * sprite.rect.height / sprite.rect.width);
                        float gap = box.y - height + height * ui.SoleMargin(sprite);
                        bool flying = enemy.Definition.art is "bat" or "ghost" or "phoenix" or "cinder_bat" or "crown_wisp" or "ragged_matron" or "cinder_drake";
                        float hover = flying ? 12 + 3 * Mathf.Sin(Time.unscaledTime * 4 + figure.Tempo) : 0;
                        figure.Sprite.rectTransform.anchoredPosition = ui.SnapToScreenPixel(new Vector2(0, hover-gap));
                        figure.CastShadow.Follow(figure.Sprite);
                    }
                }
                if (splash > 0)
                {
                    var number = extraImpactAmounts[extraNumber++];
                    number.enabled = true;
                    var splashCenter = figure.Home + new Vector2(figure.Frame.sizeDelta.x * .5f, -12);
                    PositionNumber(number, splashCenter, jump >= 0 ? Mathf.Clamp01(jumpAge * 2) : rise, splash.ToString(),
                        jump >= 0 || unit == lastActor && actionImpact.CounterDamage > 0 ? Gold : Cream);
                }
            }
            while (extraNumber < extraImpactAmounts.Count) extraImpactAmounts[extraNumber++].enabled = false;

            comboLabel.enabled = Time.unscaledTime < comboUntil;
            if (impact && actionImpact.ChainHits > 0)
                comboLabel.text = "FLASHOVER  x" + (1 + Mathf.Clamp(Mathf.FloorToInt(chainAge / jumpInterval), 0, actionImpact.ChainHits));
            if (comboLabel.enabled) comboLabel.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Clamp01((comboUntil - Time.unscaledTime) * 5));
            AnimateStandards();
            DrawBossEffects(impact, rise, progress);
            impactSprite.enabled = impact && progress < .83f && actionImpact.Effect != "miss" && actionImpact.Affected == null;
            impactAmount.enabled = impact && (actionImpact.Damage > 0 || actionImpact.Effect == "miss");
            recoverAmount.enabled = impact && actionImpact.Recovery > 0 && actionImpact.Healed != null;
            if (!impact) return;

            var target = figures[lastTarget];
            var center = target.Home + new Vector2(target.Frame.sizeDelta.x * .5f, -12);
            if (impactSprite.enabled)
            {
                var effectTarget = actionImpact.Effect == "heal" && actionImpact.Healed != null ? figures[actionImpact.Healed]
                    : actionImpact.Effect == "ward" && actionImpact.Pose == MotionPose.Skill && lastActor is PartyMember
                        ? figures[lastActor] : target;
                var effectCenter = effectTarget.Home +
                    new Vector2(effectTarget.Frame.sizeDelta.x * .5f, -effectTarget.Frame.sizeDelta.y * .51f);
                int burstFrame = progress < .40f ? 0 : progress < .53f ? 1 : progress < .67f ? 2 : 3;
                impactSprite.sprite = ui.AtlasFrame("burst_" + actionImpact.Effect, 4, 1, 0, burstFrame)
                    ?? ui.SpriteFor("fx_" + actionImpact.Effect);
                impactSprite.rectTransform.anchoredPosition = effectCenter + new Vector2(-75, 62);
            }
            if (impactAmount.enabled)
            {
                string amount = actionImpact.Damage > 0 ? actionImpact.Damage.ToString() : "MISS";
                if (actionImpact.Hits > 1 && lastActor is PartyMember) amount += " · " + actionImpact.Hits + " hits";
                PositionNumber(impactAmount, center, rise, actionImpact.Critical ? amount + " CRIT" : amount, actionImpact.Critical ? Gold : Cream);
            }
            if (recoverAmount.enabled)
            {
                var healed = figures[actionImpact.Healed];
                var healCenter = healed.Home + new Vector2(healed.Frame.sizeDelta.x * .5f, -healed.Frame.sizeDelta.y * .35f);
                PositionNumber(recoverAmount, healCenter, rise, "+" + actionImpact.Recovery, Mint);
            }
        }

        private float Lunge(float progress, float reach)
        {
            float launch = ContactBeat * .65f;
            if (progress < launch) return Mathf.SmoothStep(0, -reach * .28f, progress / launch);
            if (progress < ContactBeat) return Mathf.SmoothStep(-reach * .28f, reach, Mathf.InverseLerp(launch, ContactBeat, progress));
            return Mathf.SmoothStep(reach, 0, Mathf.InverseLerp(ContactBeat + .06f, 1, progress));
        }

        private void DrawBossEffects(bool impact, float rise, float progress)
        {
            string pattern = null;
            IReadOnlyCollection<PartyMember> recipients = null;
            string warning = null;
            if (impact && actionImpact.Affected != null)
            {
                pattern = actionImpact.Effect;
                recipients = actionImpact.Affected;
            }
            else if (!impact && (progress >= 1 || BossWindup))
            {
                var caster = battle.Enemies.FirstOrDefault(enemy => !string.IsNullOrEmpty(enemy.Definition.specialPattern) &&
                    battle.SpecialThisRound(enemy) && enemy.Health > 0 && !battle.Broken(enemy));
                if (caster != null)
                {
                    recipients = battle.SpecialTargets(caster).ToArray();
                    pattern = caster.Definition.specialPattern;
                    warning = caster.Definition.special + "   ·   " + (pattern switch
                    {
                        "roots" => "Marked ally and neighbor",
                        "oath" => "Guard to deny the boss Ward",
                        _ => "Party-wide fire. Guard to resist Burn"
                    });
                }
            }
            bossTellPlate.gameObject.SetActive(warning != null);
            if (warning != null) bossTell.text = warning;
            for (int i = 0; i < bossEffects.Count; i++)
            {
                var member = run.Active[i];
                var effect = bossEffects[i];
                effect.enabled = recipients?.Contains(member) == true;
                var fighter = figures[member];
                bool skill = progress < 1 && (lastActor == member || lastTarget == member) &&
                    (impactPresented ? actionImpact.Pose : windupPose) == MotionPose.Skill;
                Color glow = pattern == "roots" ? Hex("A9DB74") : pattern == "oath" ? Rose : pattern == "eclipse" ? Gold : Hex("87CAF7");
                glow.a = effect.enabled ? (impact ? 1 - rise : .28f) : skill ? .65f * Mathf.Sin(Mathf.PI * progress) : 0;
                fighter.FloorLight.color = glow;
                var lit = Color.Lerp(Color.white, new Color(glow.r,glow.g,glow.b),glow.a * .32f);
                fighter.Rim.effectColor = new Color(glow.r,glow.g,glow.b,glow.a*.8f);
                fighter.Sprite.color = lit;
                foreach (var (_, layer) in fighter.Gear) if (layer.enabled) layer.color = lit;
                if (!effect.enabled) continue;
                int frame = impact ? Mathf.Min(7, Mathf.FloorToInt(rise * 8)) : BossWindup ? 1 : 0;
                effect.sprite = ui.AtlasFrame("boss_" + pattern, 8, 1, 0, frame);
                var figure = figures[member];
                effect.rectTransform.anchoredPosition = figure.Home + new Vector2(-22, 9);
                effect.color = new Color(1, 1, 1, impact ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, rise))
                    : .47f + .18f * Mathf.Sin(Time.unscaledTime * (BossWindup ? 14 : 5)));
            }
        }

        private void DrawTargetMarker()
        {
            targetMarker.enabled = selectedTarget != null && selectedTarget.Health > 0 && !battle.Resolving;
            if (!targetMarker.enabled) return;
            var enemy = figures[selectedTarget].Frame;
            targetMarker.rectTransform.anchoredPosition = enemy.anchoredPosition + new Vector2(enemy.sizeDelta.x / 2 - 12, -enemy.sizeDelta.y * .07f);
        }

        private void PositionNumber(Text text, Vector2 center, float progress, string value, Color color)
        {
            text.text = value;
            color.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.7f, 1, progress));
            text.color = color;
            text.rectTransform.anchoredPosition = ui.SnapToScreenPixel(
                center + new Vector2(-80, Mathf.Lerp(25, 53, 1 - (1 - progress) * (1 - progress))));
        }

        private void RefreshBattle()
        {
            RefreshTurnOrder();
            roundLabel.text = "ROUND " + battle.Round;
            combatLog.text = report;
            var member = battle.Selecting;
            EnsureTarget();
            DrawTargetMarker();
            if (autoLabel != null)
            {
                autoLabel.text = autoBattle ? "Auto on" : "Auto off";
                autoLabel.color = autoBattle ? Mint : Cream;
            }
            bool planning = member != null;
            var breaker = planning && selectedTarget != null && !battle.Broken(selectedTarget)
                ? member.Skills.FirstOrDefault(skill => skill.Tactic != TurnTactic.ActLast &&
                    battle.CanUse(member, skill) && skill.BreakDamage >= battle.BreakLeft(selectedTarget))
                : null;
            battleAdvice.text = "";
            if (planning)
            {
                bool threatened = battle.Threatened(member);
                bool respondingToSpecial = selectedTarget != null && battle.MarkedTarget(selectedTarget) != null &&
                    !battle.Broken(selectedTarget) && battle.CanActBefore(member, selectedTarget);
                var interrupt = respondingToSpecial ? member.Skills.FirstOrDefault(skill =>
                    skill.Tactic == TurnTactic.InterruptSpecial && battle.CanUse(member, skill)) : null;
                battleAdvice.text = interrupt != null ? $"Use {interrupt.name} to interrupt."
                    : respondingToSpecial && breaker != null ? $"{breaker.name} can Break the special."
                    : threatened ? "Special incoming. Guard to reduce damage."
                    : selectedTarget != null && battle.Broken(selectedTarget) ? "Broken foes take extra damage."
                    : breaker != null ? $"{breaker.name} can Break this foe."
                    : member.MaxFocus > 0 && battle.Focus(member) == 0 ? "Guard restores 1 Focus." : "";
                battleAdvice.color = threatened ? Rose : breaker != null ? Mint : Muted;
            }
            if (planning && boss && selectedTarget != null && battle.Enraged(selectedTarget) && !battle.Threatened(member))
                battleAdvice.text = battle.PhaseWarning(selectedTarget);
            repeatButton.interactable = battle.CanRepeat || battle.CanFinish;
            repeatButton.GetComponentInChildren<Text>().text = battle.CanFinish ? "Finish fight" : "Repeat last round";
            battleHelpButton.interactable = !battle.Resolving;
            attackButton.interactable = guardButton.interactable = planning;
            skillButton.interactable = planning;
            backButton.interactable = planning && run.Active.Any(x => battle.Planned(x).HasValue);
            if (fleeButton != null) fleeButton.interactable = CanRetreat;

            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                var enemy = battle.Enemies[i];
                figures[enemy].Frame.gameObject.SetActive(enemy.Health > 0 ||
                    (lastTarget == enemy && Time.unscaledTime < responseAt));
                targets[i].interactable = planning && enemy.Health > 0;
                var label = targets[i].GetComponentInChildren<Text>();
                bool special = battle.SpecialThisRound(enemy);
                bool grid = battle.Enemies.Length > 4;
                string prefix = battle.Enemies.Length > 1 ? (i + 1) + "  " : "";
                FitTargetLabel(label, prefix, enemy.Definition.name);
                label.color = enemy.Health <= 0 ? Muted : enemy == selectedTarget ? Gold : special ? Rose : Cream;
                ((Image)targets[i].targetGraphic).color = enemy.Health <= 0 ? Ink : enemy == selectedTarget ? BattleSelection : special ? BattleThreat : BattleRow;
                targetAccents[i].color = enemy.Health <= 0 ? BattleEdge : enemy == selectedTarget ? Gold : special ? Rose : BattleEdge;
                var health = targetHealth[i];
                health.text = enemy.Health + " HP" + (!grid && special && !battle.Broken(enemy) ? " !" : "");
                health.color = label.color;
                var marked = battle.MarkedTarget(enemy);
                string warning = special && !battle.Broken(enemy)
                    ? (grid ? "Special" : enemy.Definition.special) + (marked != null ? " → " + marked.Name : "") : "";
                if (special && !battle.Broken(enemy) && enemy.Definition.specialPattern == "eclipse")
                    warning = enemy.Definition.special + " → Party";
                string state = battle.StateText(enemy, showBreak: warning.Length == 0);
                targetStates[i].text = enemy.Health <= 0 ? "Defeated"
                    : warning.Length > 0 ? warning + (state.Length > 0 ? "  ·  " + state : "")
                    : (battle.Enraged(enemy) ? "Enraged  ·  " : "") + state;
                targetStates[i].color = battle.Broken(enemy) ? Gold : special ? Rose : Muted;
                var bar = targetBreakBars[i];
                bar.color = enemy == selectedTarget && breaker != null ? Mint : Gold;
                bar.enabled = enemy.Health > 0 && !battle.Broken(enemy);
                if (bar.enabled)
                    bar.rectTransform.sizeDelta = new Vector2((((RectTransform)targets[i].transform).sizeDelta.x - 18) *
                        battle.StabilityFraction(enemy), 3);
            }
            for (int i = 0; i < run.Active.Count; i++)
            {
                var ally = run.Active[i];
                bool threatened = battle.Threatened(ally);
                RefreshPartyStatus(i, ally, ally == member, threatened);
                figures[ally].Sprite.color = ally.Health > 0 ? Color.white : Muted * .68f + new Color(0, 0, 0, .32f);
            }
        }

        private static void FitTargetLabel(Text label, string prefix, string name)
        {
            label.text = prefix + name;
            float width = label.rectTransform.rect.width;
            while (label.preferredWidth > width && name.Length > 1)
            {
                name = name[..^1];
                label.text = prefix + name + "…";
            }
        }

        private void RefreshTurnOrder()
        {
            var upcoming = battle.UpcomingTurns();
            var active = battle.Resolving ? lastActor : null;
            if (active != null && (impactPresented || upcoming.FirstOrDefault() != active))
                upcoming = upcoming.Prepend(active);
            int index = 0;
            foreach (var unit in upcoming.Take(turnOrder.Count))
            {
                var (marker, portrait, team) = turnOrder[index++];
                marker.gameObject.SetActive(true);
                bool acting = index == 1 && unit == active;
                var ally = unit as PartyMember;
                var enemy = unit as EnemySlot;
                portrait.sprite = ui.SpriteFor(ally != null ? ally.Character.art : enemy.Definition.art);
                portrait.enabled = portrait.sprite != null;
                marker.name = ally != null ? ally.Name : enemy.Definition.name;
                marker.color = acting ? Gold : Ink;
                team.color = acting ? Gold : ally != null ? Mint : Rose;
            }
            while (index < turnOrder.Count) turnOrder[index++].Marker.gameObject.SetActive(false);
        }

        private void WinBattle()
        {
            if (phase != Phase.Battle) return;
            var foes = battle.Enemies.Select(x => x.Definition).ToArray();
            bool fallen = run.Active.Any(member => member.Health <= 0);
            battleStartingLevels = run.Active.Select(member => member.Level).ToArray();
            if (boss && run.Active.Count(member => member.Health > 0) == Expedition.PartyLimit)
                run.journey.fullGates++;
            run.Award(foes, ManualEncounter, out int xp, out battleGold);
            report = "+" + xp + " XP per character";
            if (!ManualEncounter)
            {
                float cost = Mathf.Min(remaining, BattleTimeCost);
                remaining -= cost;
                report += "  ·  −" + Mathf.CeilToInt(cost) + "s";
            }
            if (fallen) report += "  ·  Rest at a cottage to revive fallen allies.";
            if (specialFight != null && clearedSpecials.Add(specialFight))
            {
                remaining += SpecialTimeBonus;
                report += "  ·  +30s to the gate";
            }
            SettleDiscoveries(foes);
            if (run.journey.dungeon > 0)
            {
                if (--run.journey.dungeon > 0) { StartChallengeFight(); return; }
                report += "  ·  " + run.journey.challenge + " cleared";
                run.Gold += 80;
                run.journey.challenge = null;
            }
            if (boss && run.Wave == catalog.waves.Length - 1)
            {
                CompleteExpedition(true);
                return;
            }
            offers = RewardDraft.Roll(run, random, run.Leader.Level, elevated: specialFight != null);
            if (approved18Rehearsal && run.BattlesWon == 1)
            {
                var sword = catalog.rewards.First(reward => reward.id == "ash_sword");
                if (!offers.Contains(sword)) offers[0] = sword;
            }
            paidRefreshes = 0;
            sounds.Reward(run.Active.Zip(battleStartingLevels, (member, before) => member.Level > before).Any(gained => gained));
            Open(Phase.Draft);
        }

        private void DrawOmen()
        {
            var terrain = approachingSpecial == null ? EncounterTerrain.Courtyard : region.TerrainAt(position);
            ui.Picture(run.CurrentWave.ArenaFor(terrain), 0, 0, 1280, 720, preserveAspect: false);
            ui.Box(0, 0, 1280, 720, new Color(0, 0, 0, .48f));
            ui.Glow(210, 32, 860, 470, approachingSpecial == null
                ? new Color(.96f, .47f, .21f, .55f) : new Color(.63f, .32f, .95f, .68f));
            omenPortrait = ui.Picture(approaching.art, 428, 42, 424, 440).rectTransform;
            omenPortrait.pivot = new Vector2(.5f, .5f);
            omenPortrait.anchoredPosition = new Vector2(640, -262);
            ui.Box(0, 0, 1280, 75, Ink);
            ui.Box(0, 495, 1280, 225, Ink);
            ui.Box(250, 495, 780, 2, Gold);
            omenKey = ui.Picture("house_key", 477, 513, 38, 36);
            ui.Label(approachingSpecial == null ? "THE GATE OPENS" : "SPECIAL ENCOUNTER", 527, 515, 360, 32, 16, Gold, bold: true);
            ui.Label(approaching.name, 180, 551, 920, 66, 48, Cream, TextAnchor.MiddleCenter, true);
            ui.Label(approaching.arrival, 180, 628, 920, 48, 21, Muted, TextAnchor.MiddleCenter);
            omenVeil = ui.Box(0, 0, 1280, 720, Color.black);
        }

        private void AnimateOmen()
        {
            float left = transitionAt - Time.unscaledTime;
            omenPortrait.localScale = Vector3.one * Mathf.Lerp(.85f, 1.04f, Mathf.Clamp01(1 - left / OmenDuration));
            float glow = .5f + Mathf.Sin(Time.unscaledTime * 5) * .5f;
            omenKey.color = Color.Lerp(Hex("D78A67"), Cream, glow);
            float opacity = Mathf.Max(Mathf.Clamp01((left - 3.45f) / .75f), Mathf.Clamp01(1 - left / .38f));
            omenVeil.color = new Color(0, 0, 0, opacity);
        }

        private void DrawDraft()
        {
            Header(chestDraft ? "CHEST LOOT" : specialFight != null ? "SPECIAL ENCOUNTER CLEARED" : "VICTORY",
                "Choose a reward", "");
            GoldAmount(run.Gold.ToString(), 1120, 35, 100);
            if (battleGold > 0) GoldAmount("+" + battleGold, 33, 100, 100);
            ui.Label(report, 139, 100, 865, 38, 17, Mint);
            DrawBuildButton(1019, 100);
            DrawRewardParty(showLevelUps: !chestDraft);
            DrawOffers(202, false);
            DrawRefresh(false);
            ui.Action("Skip reward", 994, 624, 243, 56, FinishDraft);
        }

        private void DrawCamp()
        {
            Header("GATE CLEARED", "Waystone camp", "");
            GoldAmount(run.Gold.ToString(), 1120, 35, 100);
            ui.Action("Workshop", 391, 100, 193, 38, () => Workshop(run.Leader));
            if ((run.journey.vows & (1 << run.Wave)) == 0)
                ui.Action("Choose a vow", 598, 100, 246, 38, ChooseVow, true);
            ui.Action("Gear", 33, 100, 166, 38, () => SelectCampStock(false), !campSkills);
            ui.Action("Skills", 211, 100, 166, 38, () => SelectCampStock(true), campSkills);
            DrawBuildButton(1019, 100);
            DrawRewardParty(showLevelUps: false);
            DrawOffers(202, true);
            DrawRefresh(true);
            DrawNotice(344, 628, 491);
            string action = run.Wave + 1 == run.Catalog.waves.Length ? "Take the road home" : "Enter the next region";
            ui.Action(action, 895, 624, 342, 56, () =>
            {
                if (run.Wave + 1 == run.Catalog.waves.Length)
                {
                    CompleteExpedition(true);
                }
                else { run.Wave++; StartWave(); }
            }, true);
        }

        private void SelectCampStock(bool skills)
        {
            if (campSkills == skills) return;
            campSkills = skills;
            if (skills && campLessonOffers == null)
                campLessonOffers = RewardDraft.RollLessons(run, random, run.Leader.Level);
            Open(Phase.Camp);
        }

        private void DrawRewardParty(bool showLevelUps)
        {
            ui.Label("Party", 33, 145, 107, 48, 20, Cream, bold: true);
            for (int i = 0; i < run.Active.Count; i++)
            {
                var member = run.Active[i];
                var badge = ui.Box(134 + 273 * i, 145, 257, 48, Panel).transform;
                ui.Picture(member.Character.art, 6, 2, 45, 44, badge);
                ui.Label(member.Name, 58, 0, 191, 26, 18, Cream, bold: true, parent: badge);
                int previous = showLevelUps && i < battleStartingLevels.Length ? battleStartingLevels[i] : member.Level;
                bool leveled = member.Level > previous;
                string level = leveled ? $"Lv. {previous} → {member.Level}" : $"Lv. {member.Level}";
                ui.Label($"{level}   ·   {member.Experience} of {member.NextLevel} XP", 58, 25, 191, 21, 14,
                    leveled ? Mint : Muted, bold: leveled, parent: badge);
            }
        }

        private void DrawRefresh(bool shop)
        {
            int price = RewardDraft.RefreshCost(run.Wave, paidRefreshes);
            var button = ui.Action("", 33, 624, 248, 56, () => RefreshOffers(shop));
            button.name = "Refresh offers";
            ui.Label("Refresh", 23, 0, 124, 56, 19, Cream, bold: true, parent: button.transform);
            GoldAmount(price.ToString(), 151, 10, 60, button.transform);
            button.interactable = run.Gold >= price;
        }

        private void RefreshOffers(bool shop)
        {
            if (phase != (shop ? Phase.Camp : Phase.Draft)) return;
            int price = RewardDraft.RefreshCost(run.Wave, paidRefreshes);
            if (run.Gold < price) return;
            bool lessons = shop && campSkills;
            var previous = lessons ? campLessonOffers.Concat(campPurchases).ToArray() : offers;
            var next = lessons ? RewardDraft.RollLessons(run, random, run.Leader.Level, previous)
                : shop ? RewardDraft.RollEquipment(run, random, run.Leader.Level, previous)
                : chestDraft ? RollHouseLoot(previous)
                : RewardDraft.Roll(run, random, run.Leader.Level, offers, specialFight != null);
            if (next.Length == 0) return;
            run.Gold -= price;
            paidRefreshes++;
            sounds.Refresh();
            if (lessons) campLessonOffers = next;
            else offers = next;
            Open(phase);
        }

        private RewardDefinition[] RollHouseLoot(RewardDefinition[] previous = null)
        {
            if (currentHouse.lessons)
            {
                var lessons = RewardDraft.RollLessons(run, random, run.Leader.Level, previous);
                if (lessons.Length > 0) return RewardDraft.EnsureUseful(run, RewardDraft.IncludeFusion(run, lessons), run.Leader.Level, random, previous);
            }
            return RewardDraft.EnsureUseful(run, RewardDraft.IncludeFusion(run, RewardDraft.RollEquipment(run, random, run.Leader.Level, previous)), run.Leader.Level, random, previous);
        }

        private void DrawOffers(int y, bool shop)
        {
            var stock = shop && campSkills ? campLessonOffers : offers;
            if (stock.Length == 0)
            {
                ui.Label(shop && campSkills ? "No lessons available for this team." : "The trader is out of stock.",
                    32, y + 47, 480, 48, 20, Muted);
                return;
            }
            for (int i = 0; i < stock.Length; i++)
            {
                var reward = stock[i];
                bool bought = shop && campPurchases.Contains(reward);
                bool duplicate = reward.Equipment && run.OwnedEquipment.Contains(reward);
                bool canChoose = shop ? !bought && run.CanAcquire(reward) && run.Gold >= reward.ShopPrice
                    : !reward.Lesson || run.CanAcquire(reward);
                float x = 32 + 307 * i;
                Color rarity = TierColor(reward.tier);
                ui.Frame(x, y, 290, 405, reward.tier == 1 ? Rule : rarity, Panel);
                if (reward.tier > 1) ui.Box(x + 12, y + 2, 266, 3, rarity);
                var build = reward.Equipment ? run.Catalog.FindBuild(reward.build) : null;
                string category = reward.fusionOnly ? "Slime fusion" : reward.Recruit ? "Secondary character" :
                    reward.Lesson ? "Skill" : build?.name ?? reward.SlotLabel;
                string tag = reward.cursed ? "CURSED  ·  " + category :
                    reward.tier == 1 || reward.Lesson ? category : TierName(reward.tier) + "  ·  " + category;
                var categoryLabel = ui.Label(tag, x + 14, y + 11, 262, 28, 16, reward.tier == 1 ? Muted : rarity, bold: true);
                categoryLabel.resizeTextForBestFit = true;
                categoryLabel.resizeTextMinSize = 12;
                categoryLabel.resizeTextMaxSize = 16;
                ui.Box(x + 14, y + 47, 262, 113, Ink);
                ui.Picture(reward.art, x + 96, y + 48, 98, 110);
                if (reward.Recruit && !reward.fusionOnly)
                {
                    var candidate = new PartyMember(reward, run.Leader.Level);
                    ui.Action("Stats", x + 195, y + 53, 77, 40, () => ShowMemberStats(candidate));
                }
                var tracked = run.TrackedBuild;
                bool trackedMatch = tracked != null && (reward.Equipment && !duplicate && reward.build == tracked.id ||
                    reward.Recruit && reward.affinity == tracked.id || reward.Lesson && (reward.id == tracked.lesson || reward.id == tracked.followUpLesson));
                string partner = reward.Lesson ? null : RewardDraft.Pairing(run, reward);
                string hint = partner != null ? "Pairs with " + partner : trackedMatch ? "Build match" : null;
                if (reward.Recruit && !string.IsNullOrEmpty(reward.affinity))
                    hint = catalog.FindBuild(reward.affinity).name + " gear";
                if (hint != null && !reward.Lesson)
                {
                    ui.Box(x + 18, y + 132, 254, 24, Panel);
                    ui.Label(hint, x + 22, y + 132, 246, 24, 15, Mint, TextAnchor.MiddleCenter, true);
                }
                var title = ui.Label(reward.name, x + 14, y + 164, 262, 50, 22, Cream, bold: true);
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 17;
                title.resizeTextMaxSize = 22;
                var reader = reward.Lesson ? run.Active.FirstOrDefault(m => m.CanLearn(reward)) ?? run.Leader : null;
                string comparison = reward.fusionOnly ? $"Lv. {run.FusionLevel}  ·  {reward.signature.name}"
                    : reward.Recruit ? $"Lv. {run.Leader.Level}  ·  {reward.signature?.name ?? reward.skill}" : reward.Lesson ? reward.teaches.CostText + "."
                    : duplicate ? "Already owned" : reward.Weapon ? reward.WeaponScaling : "";
                var comparisonLabel = ui.Label(comparison, x + 14, y + 212, 262, 28, 17, reward.Lesson ? Mint : Muted);
                comparisonLabel.resizeTextForBestFit = true;
                comparisonLabel.resizeTextMinSize = 13;
                comparisonLabel.resizeTextMaxSize = reward.Lesson ? 17 : 15;
                if (duplicate && !shop) GoldAmount("+" + Mathf.Max(1, reward.price / 2), x + 14, y + 245, 120);
                string stats = reward.fusionOnly ? "Moss + Cinder + Tide"
                    : reward.Lesson || duplicate || reward.Recruit ? ""
                    : reward.StatLine;
                int top = comparison.Length == 0 ? 215 : 243;
                if (stats.Length > 0)
                {
                    var line = ui.Label(stats, x + 14, y + top, 262, 30, 18, Mint, bold: true);
                    line.resizeTextForBestFit = true;
                    line.resizeTextMinSize = 13;
                    line.resizeTextMaxSize = 18;
                    top += 33;
                }
                else if (reward.Recruit)
                {
                    var recruit = new PartyMember(reward, run.Leader.Level);
                    ui.Label(recruit.SkillPreview(recruit.BaseSkill), x + 14, y + top, 262, 30, 15, Mint);
                    top += 33;
                }
                if (reward.Equipment && !duplicate && !run.Active.Any(ally => ally.CanEquip(reward)))
                {
                    ui.Label("Pack only with this party", x + 14, y + top, 262, 21, 14, Gold);
                    top += 22;
                }
                if (duplicate && !shop) top += 40;
                string detail = reward.Lesson ? reader.LessonEffect(reward) : reward.detail;
                var description = ui.Label(detail, x + 14, y + top, 262, 346 - top, 18, Cream, TextAnchor.UpperLeft);
                description.resizeTextForBestFit = true;
                description.resizeTextMinSize = 15;
                description.resizeTextMaxSize = 18;
                var button = ui.Action(shop ? (bought ? "Sold" : "")
                    : reward.fusionOnly ? "Merge slimes"
                    : reward.Recruit ? (run.Active.Count == run.Capacity ? "Choose replacement" : "Recruit")
                    : duplicate ? "Salvage" : reward.Lesson ? "Take lesson" : reward.Item ? "Take item" : "Take equipment",
                    x + 13, y + 349, 264, 43, () => ChooseReward(reward, shop), !shop);
                button.interactable = canChoose;
                if (shop && !bought)
                {
                    button.name = "Buy " + reward.name;
                    ui.Label("Buy", 18, 0, 140, 43, 17, Cream, parent: button.transform);
                    GoldAmount(reward.ShopPrice.ToString(), 176, 4, 54, button.transform);
                }
            }
        }

        private void ChooseReward(RewardDefinition reward, bool shop)
        {
            if (shop)
            {
                if (phase != Phase.Camp || campPurchases.Contains(reward) || run.Gold < reward.ShopPrice || !run.Acquire(reward)) return;
                campPurchases.Add(reward);
                run.Gold -= reward.ShopPrice;
                sounds.Choose(reward);
                Open(Phase.Camp);
                AskAssignment(reward);
                return;
            }

            if (phase != Phase.Draft) return;
            if (reward.fusionOnly)
            {
                if (!offers.Contains(reward) || run.FuseSlimes() == null) return;
                sounds.Choose(reward);
                fieldNotice = "Rainbow Slime joined. Spare equipment is in the pack.";
                FinishDraft();
                return;
            }
            if (reward.Recruit && !run.CanRecruit(reward)) return;
            if (run.CanAcquire(reward))
            {
                AskAssignment(reward);
                return;
            }
            if (reward.Lesson) return;
            if (reward.Recruit && run.Find(reward) == null && run.Active.Count == run.Capacity)
            {
                AskReplacement(reward);
                return;
            }
            if (reward.Recruit && run.Find(reward) == null) autoBattle = false;
            fieldNotice = run.Apply(reward);
            sounds.Choose(reward);
            FinishDraft();
        }

        private void AskAssignment(RewardDefinition reward)
        {
            CloseBattleHelp();
            bool draft = phase == Phase.Draft;
            var scrim = ui.Box(0, 0, FieldWidth, FieldHeight, new Color(Ink.r, Ink.g, Ink.b, .92f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            ui.Frame(194, 121, 892, 480, TierColor(reward.tier), Panel, parent);
            ui.Picture(reward.art, 225, 149, 88, 88, parent);
            ui.Label(reward.name, 334, 147, 714, 45, 30, Cream, bold: true, parent: parent);
            string question = reward.Lesson ? "Who should learn or improve this skill?" :
                reward.Item ? "Who should carry this item?" : "Who should equip this gear?";
            ui.Label(question, 334, 192, 714, 43, 20, Muted, parent: parent);

            for (int i = 0; i < run.Active.Count; i++)
            {
                var member = run.Active[i];
                var equipped = reward.Lesson ? null : member.ReplacedBy(reward);
                bool compatible = reward.Lesson ? member.Supports(reward.teaches.Resource, reward.teaches.cost) : member.CanEquip(reward);
                bool available = compatible && (reward.Lesson ? member.CanLearn(reward) : equipped != reward);
                float x = 225 + (i % 2) * 428, y = 257 + (i / 2) * 120;
                var choice = ui.Action("", x, y, 402, 105, () => AssignReward(reward, member), parent: parent);
                choice.name = (reward.Lesson ? "Teach " : "Equip on ") + member.Name;
                choice.interactable = available;
                ui.Picture(member.Character.art, 8, 5, 77, 95, choice.transform);
                ui.Label(member.Name, 92, 8, 298, 29, 21, Cream, bold: true, parent: choice.transform);
                string detail = !compatible ? "Cannot use this resource" : reward.Lesson ? (member.SkillRank(reward.teaches) == 0 ? "Learn " + reward.teaches.name : $"Rank {member.SkillRank(reward.teaches)} to {member.SkillRank(reward.teaches) + 1}")
                    : !available ? "Already equipped" : reward.Item ? "Carry this item" :
                    reward.Weapon && equipped != null ? "Choose a weapon to replace" :
                    equipped == null ? reward.SlotLabel : "Replaces " + equipped.name;
                ui.Label(detail, 92, 38, 298, 28, 16, Muted, parent: choice.transform);
                if (available && reward.Lesson)
                    ui.Label(member.UpgradePreview(reward.teaches), 92, 66, 298, 32, 15, Mint, parent: choice.transform);
                if (available && reward.Equipment)
                {
                    string changes = reward.Relic ? "Team  " + (reward.aura - (equipped?.aura ?? default)).Changes()
                        : (reward.Modifiers - (equipped?.Modifiers ?? default)).Changes();
                    ui.Label(changes, 92, 66, 298, 32, 15, Mint, parent: choice.transform);
                }
            }

            if (draft)
            {
                ui.Action("Back to offers", 225, 525, 204, 47, CloseBattleHelp, parent: parent);
                ui.Action("Keep in pack", 851, 525, 204, 47, () =>
                {
                    if (!run.Acquire(reward)) return;
                    sounds.Choose(reward);
                    fieldNotice = reward.name + " stored in the pack.";
                    FinishDraft();
                }, parent: parent);
            }
            else ui.Action(phase == Phase.Camp ? "Keep in pack" : "Close", 851, 525, 204, 47, CloseBattleHelp, parent: parent);
        }

        private void AssignReward(RewardDefinition reward, PartyMember member, RewardDefinition replaceWeapon = null)
        {
            if (!run.Active.Contains(member) || (reward.Lesson ? !member.CanLearn(reward) : !member.CanEquip(reward))) return;
            bool draft = phase == Phase.Draft;
            if (reward.Weapon && replaceWeapon == null && member.Weapons.Count() == 2)
            {
                AskWeaponReplacement(reward, member);
                return;
            }
            if (draft && !run.Acquire(reward)) return;
            if (reward.Lesson)
            {
                if (!run.Teach(reward, member)) return;
                fieldNotice = member.Name + " gained " + reward.name + " rank " + member.SkillRank(reward.teaches) + ".";
            }
            else
            {
                if (!run.OwnedEquipment.Contains(reward)) return;
                if (!run.Equip(reward, member, replaceWeapon)) return;
                pendingEquip = (member, reward.slot);
                fieldNotice = member.Name + (reward.Item ? " is carrying " : " equipped ") + reward.name + ".";
            }
            sounds.Choose(reward);
            if (draft) FinishDraft();
            else Open(phase);
        }

        private void AskWeaponReplacement(RewardDefinition reward, PartyMember member)
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, FieldWidth, FieldHeight, new Color(Ink.r, Ink.g, Ink.b, .93f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var panel = InsetPanel(230, 162, 820, 399, scrim.transform, Gold);
            ui.Label("Replace a weapon", 28, 22, 740, 46, 29, Cream, bold: true, parent: panel);
            ui.Label(member.Name + " can carry two weapons. Choose one to return to the pack.", 28, 71, 750, 34, 18, Muted, parent: panel);
            int row = 0;
            foreach (var weapon in member.Weapons)
            {
                ui.Action(weapon.name, 28, 132 + row * 79, 764, 60,
                    () => AssignReward(reward, member, weapon), parent: panel);
                row++;
            }
            ui.Action("Back", 625, 319, 166, 52, () => AskAssignment(reward), parent: panel);
        }

        private void AskReplacement(RewardDefinition reward)
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .9f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            ui.Frame(211, 126, 858, 466, Gold, Panel, parent);
            ui.Label("Recruit " + reward.name, 238, 145, 802, 66, 27, Cream, bold: true, parent: parent);
            ui.Label("Replace a secondary character. Their gear stays in the pack and their lessons return to the draft.",
                238, 216, 796, 54, 18, Muted, parent: parent);
            for (int slot = 1; slot < run.Active.Count; slot++)
            {
                var leaving = run.Active[slot];
                ui.Action($"Replace {leaving.Name} (Lv. {leaving.Level} · Rank {leaving.Rank})", 244, 283 + (slot - 1) * 64, 790, 49, () =>
                {
                    if (run.ReplaceRecruit(reward, leaving) == null) return;
                    sounds.Choose(reward);
                    if (gearRecipient == leaving) gearRecipient = run.Leader;
                    autoBattle = false;
                    fieldNotice = reward.name.Split(',')[0] + " joined as a secondary character.";
                    FinishDraft();
                }, parent: parent);
            }
            ui.Action("Keep current party", 766, 528, 268, 42, CloseBattleHelp, parent: parent);
        }

        private void FinishDraft()
        {
            if (phase != Phase.Draft) return;
            RememberDiscoveries();
            if (chestDraft)
            {
                chestDraft = false;
                Open(Phase.House);
            }
            else if (boss)
            {
                campPurchases.Clear();
                campSkills = false;
                campLessonOffers = null;
                offers = RewardDraft.RollEquipment(run, random, run.Leader.Level);
                paidRefreshes = 0;
                Open(Phase.Camp);
            }
            else
            {
                ResetEncounter();
                Open(Phase.Field);
            }
        }


        private void OpenPack(PackPane pane, bool browse = false)
        {
            packPane = pane;
            browsingPack = browse;
            packPage = 0;
            Open(Phase.Pack);
        }

        private void BackFromPack()
        {
            if (packPane == PackPane.Party) Open(Phase.Menu);
            else if (packPane == PackPane.Member) OpenPack(PackPane.Party);
            else if (browsingPack) OpenPack(packPane);
            else OpenPack(PackPane.Member);
        }

        private void DrawPack()
        {
            if (packPane == PackPane.Party)
            {
                Header("EXPEDITION", "Party", "");
                for (int i = 0; i < run.Active.Count; i++)
                {
                    var member = run.Active[i];
                    float x = 32 + (i % 2) * 620, y = 120 + (i / 2) * 207;
                    var card = ui.Action("", x, y, 582, 177, () =>
                    {
                        gearRecipient = member;
                        OpenPack(PackPane.Member);
                    });
                    card.name = "View " + member.Name;
                    ui.Picture(member.Character.art, 21, 16, 133, 145, card.transform);
                    ui.Label(member.Name, 169, 30, 355, 56, 32, Cream, bold: true, parent: card.transform);
                    ui.Label($"Lv. {member.Level}   ·   {FieldVitals(member)}", 169, 91, 390, 43, 20, Muted, parent: card.transform);
                }
            }
            else if (packPane == PackPane.Member)
            {
                Header("PARTY", gearRecipient.Name, FieldVitals(gearRecipient));
                ui.Frame(32, 118, 416, 440, Rule, Panel);
                ui.Picture(gearRecipient.Character.art, 66, 136, 346, 257);
                if (!string.IsNullOrEmpty(gearRecipient.Character.affinity))
                {
                    var hero = gearRecipient.Character;
                    ui.Label(catalog.FindBuild(hero.affinity).name + (gearRecipient.BondActive ? " active" : " gear needed") +
                        "  ·  " + hero.bond.Changes() + "\n" + hero.BondEffect, 40, 393, 400, 58, 15, gearRecipient.BondActive ? Mint : Muted, TextAnchor.MiddleCenter);
                }
                ui.Label($"Level {gearRecipient.Level}   ·   Rank {gearRecipient.Rank}", 64, 440, 356, 55, 23, Cream,
                    TextAnchor.MiddleCenter, true);
                ui.Action("Skills", 488, 118, 755, 70, () => ShowSkillList(gearRecipient, false));
                ui.Action("Equipment", 488, 203, 755, 70, () => OpenPack(PackPane.Equipment));
                ui.Action("Items", 488, 288, 755, 70, () => OpenPack(PackPane.Items));
                ui.Action("Stats", 488, 373, 755, 64, ShowStats);
                int slot = run.Active.IndexOf(gearRecipient);
                if (slot > 0)
                    ui.Action(gearRecipient.Automatic ? "Wild fights: Auto" : "Wild fights: Manual", 64, 499, 350, 46, () =>
                    {
                        gearRecipient.Automatic = !gearRecipient.Automatic;
                        Open(Phase.Pack);
                    });
                if (slot > 1)
                    ui.Action("Move up in formation", 488, 465, 365, 60, () => MovePackMember(slot - 1));
                if (slot > 0 && slot < run.Active.Count - 1)
                    ui.Action("Move down in formation", 878, 465, 365, 60, () => MovePackMember(slot + 1));
            }
            else DrawLoadout();

            string back = packPane switch
            {
                PackPane.Party => "Back to menu",
                PackPane.Member => "Back to party",
                _ => browsingPack ? "Back to loadout" : "Back to " + gearRecipient.Name
            };
            ui.Action(back, 1006, 633, 237, 54, BackFromPack, true);
            DrawNotice(422, 664, 490);
        }

        private void MovePackMember(int destination)
        {
            if (run.SetFormation(destination, gearRecipient)) Open(Phase.Pack);
        }

        private void DrawLoadout()
        {
            bool lessons = packPane == PackPane.Lessons;
            bool items = packPane == PackPane.Items;
            string title = lessons ? "Stored lessons" : items ? "Items" : "Equipment";
            Header(gearRecipient.Name, title, "");
            var entries = (lessons ? run.StoredLessons : browsingPack ? run.OwnedEquipment
                    : gearRecipient.Gear.Values.AsEnumerable())
                .Where(reward => lessons || reward.Item == items &&
                    (!browsingPack || !gearRecipient.Gear.ContainsValue(reward)))
                .OrderBy(reward => reward.Item || reward.Lesson ? "" : reward.SlotLabel).ThenBy(reward => reward.name)
                .ToArray();
            if (entries.Length == 0)
                ui.Label(lessons ? "No stored lessons." : browsingPack ? "Nothing available in the pack."
                    : items ? "No items carried." : "No equipment worn.", 40, 120, 750, 80, 24, Muted);
            const int pageSize = 8;
            int pages = Mathf.Max(1, Mathf.CeilToInt(entries.Length / (float)pageSize));
            packPage = Mathf.Clamp(packPage, 0, pages - 1);
            for (int i = 0; i < pageSize && i + packPage * pageSize < entries.Length; i++)
            {
                var reward = entries[i + packPage * pageSize];
                float x = 32 + 620 * (i % 2), y = 112 + 120 * (i / 2);
                ui.Frame(x, y, 590, 109, TierColor(reward.tier), Panel);
                ui.Picture(reward.art, x + 10, y + 15, 68, 74);
                ui.Label(reward.name, x + 84, y + 6, 363, 30, 20, Cream, bold: true);
                var wearer = run.Members.FirstOrDefault(member => member.Gear.ContainsValue(reward));
                string source = lessons ? gearRecipient.SkillPreview(reward.teaches, true) : (reward.Weapon ? reward.WeaponScaling : reward.SlotLabel) +
                    (browsingPack && wearer != null ? "   ·   " + wearer.Name : "");
                ui.Label(source, x + 84, y + 35, 357, 25, 16, Mint);
                string summary = lessons ? gearRecipient.SkillEffect(reward.teaches, reward.detail) : string.Join("  ·  ", new[] { reward.StatLine, reward.detail }
                    .Where(value => !string.IsNullOrEmpty(value)));
                ui.Label(summary, x + 84, y + 61, 480, 43, 15, Cream, TextAnchor.UpperLeft);
                string action = lessons ? (gearRecipient.SkillRank(reward.teaches) > 0 ? "Rank up" : "Teach") : !browsingPack ? "Remove" : items ? "Carry" : "Equip";
                var button = ui.Action(action, x + 448, y + 13, 126, 43, () =>
                {
                    if (lessons || browsingPack) AssignReward(reward, gearRecipient);
                    else if (run.Unequip(reward, gearRecipient)) Open(Phase.Pack);
                });
                button.interactable = lessons ? gearRecipient.CanLearn(reward) : !browsingPack || gearRecipient.CanEquip(reward);
            }
            if (!lessons && !browsingPack)
                ui.Action("Browse pack", 32, 633, 193, 54, () => OpenPack(packPane, true));
            if (pages > 1)
            {
                var previous = ui.Action("Previous", 304, 633, 134, 54, () => { packPage--; Open(Phase.Pack); });
                previous.interactable = packPage > 0;
                ui.Label($"{packPage + 1} of {pages}", 448, 633, 76, 54, 18, Muted, TextAnchor.MiddleCenter);
                var next = ui.Action("Next", 534, 633, 134, 54, () => { packPage++; Open(Phase.Pack); });
                next.interactable = packPage + 1 < pages;
            }
        }

        private void DrawBuildButton(float x, float y)
        {
            string title = run.TrackedBuild == null ? "Build guide" : run.TrackedBuild.Fusion ? "Slime fusion" : run.TrackedBuild.name;
            ui.Action(title, x, y, 218, 40, () => ShowBuildGuide(0));
        }

        private void ShowBuildGuide(int page)
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .92f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            const int pageSize = 4;
            var groups = RunCatalog.BuildFamilies.SelectMany(family =>
                run.Catalog.builds.Where(build => build.family == family).Select((build, i) => (build, i))
                    .GroupBy(entry => entry.i / pageSize)
                    .Select(group => (Family: family, Builds: group.Select(entry => entry.build).ToArray()))).ToArray();
            int pages = groups.Length;
            page = Mathf.Clamp(page, 0, pages - 1);
            var current = groups[page];
            ui.Frame(79, 46, 1122, 629, Gold, Panel, parent);
            bool planningReplay = phase is Phase.Victory or Phase.Defeat;
            ui.Label(planningReplay ? "Plan the next expedition" : "Build guide", 111, 62, 630, 50, 32, Cream, bold: true, parent: parent);
            ui.Label(planningReplay ? "Track a build to look for its starter rewards in your next run."
                : "Tracking a build brings its starter rewards and follow-up lessons into future drafts.",
                112, 111, 1048, 32, 18, Muted, parent: parent);
            ui.Label(current.Family, 112, 148, 920, 35, 22, Mint, bold: true, parent: parent);
            int index = 0;
            foreach (var build in current.Builds)
            {
                int y = 190 + index++ * 100;
                bool tracked = run.TrackedBuild == build;
                ui.Frame(108, y, 1064, 81, tracked ? Gold : Rule, Ink, parent);
                var partner = catalog.Leaders.FirstOrDefault(hero => hero.affinity == build.id);
                string title = partner == null ? build.name : build.name + "  ·  " + partner.name.Split(',')[0] +
                    (LeaderUnlocked(partner) ? "   " + partner.bond.Changes() : "   (locked)");
                ui.Label(title, 125, y + 4, 811, 27, 20, tracked ? Gold : Cream, bold: true, parent: parent);
                ui.Label(build.plan, 125, y + 31, 810, 21, 15, Cream, parent: parent);
                string gear = build.Fusion ? string.Join(" + ", build.ingredients.Select(id => run.Catalog.rewards.Single(entry => entry.id == id).name)) : string.Join(" + ", run.Catalog.rewards.Where(x => x.Equipment && x.build == build.id).Select(x => x.name));
                var line = ui.Label(gear + "  ·  " + build.skills, 125, y + 53, 810, 24, 15, Mint, parent: parent);
                line.resizeTextForBestFit = true;
                line.resizeTextMinSize = 11;
                line.resizeTextMaxSize = 15;
                ui.Action(tracked ? "Untrack" : "Track build", 962, y + 21, 186, 39, () =>
                {
                    run.TrackedBuild = tracked ? null : build;
                    CloseBattleHelp();
                    Open(phase);
                    ShowBuildGuide(page);
                }, tracked, parent);
            }
            ui.Action("Previous", 111, 612, 141, 43, () => ShowBuildGuide(page - 1), parent: parent).interactable = page > 0;
            ui.Label((page + 1) + " of " + pages, 256, 612, 88, 43, 18, Muted, TextAnchor.MiddleCenter, parent: parent);
            ui.Action("Next", 350, 612, 136, 43, () => ShowBuildGuide(page + 1), parent: parent).interactable = page + 1 < pages;
            ui.Action("Close", 995, 612, 177, 43, CloseBattleHelp, true, parent);
        }

        private void ShowStats() => ShowMemberStats(gearRecipient);

        private void ShowMemberStats(PartyMember member)
        {
            CloseBattleHelp();
            var scrim = ui.Box(0, 0, 1280, 720, new Color(.07f, .06f, .10f, .88f));
            scrim.raycastTarget = true;
            rulesOverlay = scrim.gameObject;
            var parent = scrim.transform;
            var stats = member.Stats();
            ui.Frame(268, 106, 744, 510, Gold, Panel, parent);
            ui.Label(member.Name + "'s stats", 298, 125, 670, 56, 35, Cream, bold: true, parent: parent);
            string[] names = { "HP", "Melee Damage", "Magic Damage", "Damage %", "Armor", "Speed", "Accuracy", "Luck", "Crit Chance", "Dodge", "HP Regen", "Life Steal" };
            string[] values = { member.Health + " of " + member.MaxHealth(), stats.melee.ToString(), stats.magic.ToString(), stats.damagePercent + "%", stats.armor.ToString(),
                stats.speed.ToString(), stats.accuracy.ToString(), stats.luck.ToString(), Mathf.Clamp(stats.crit, 0, 50) + "%", Mathf.Clamp(stats.dodge, 0, 40) + "%", Math.Max(0, stats.regen).ToString(), Mathf.Clamp(stats.lifeSteal, 0, 45) + "%" };
            for (int i = 0; i < names.Length; i++)
            {
                int x = 298 + i / 6 * 351, y = 200 + i % 6 * 42;
                ui.Label(names[i], x, y, 175, 35, 18, Cream, parent: parent);
                ui.Label(values[i], x + 184, y, 129, 35, 18, Mint, parent: parent);
            }
            ui.Label($"{member.MaxMana} Mana    {member.MaxFocus} Focus  ·  {member.BaseSkill.name}    {member.SkillPreview(member.BaseSkill)}",
                298, 460, 670, 40, 17, Mint, parent: parent);
            var hero = member.Character;
            if (!string.IsNullOrEmpty(hero.affinity))
                ui.Label(catalog.FindBuild(hero.affinity).name + " gear   " + hero.bond.Changes() + "\n" + hero.BondEffect,
                    298, 511, 520, 77, 16, Cream, parent: parent);
            ui.Action("Close", 830, 548, 148, 44, CloseBattleHelp, true, parent);
        }

        private void DrawEnding()
        {
            bool survived = phase == Phase.Victory;
            ui.Picture(survived ? "arrival" : Arena, 0, 0, 1280, 720, preserveAspect: false);
            ui.Frame(227, 89, 826, 550, Gold, Ink);
            ui.Label(survived ? "EXPEDITION COMPLETE" : "EXPEDITION LOST", 263, 107, 754, 36, 16, Gold, TextAnchor.MiddleCenter, true);
            ui.Label(survived ? "The road home" : "The road ends here", 263, 149, 754, 63, 44, Cream, TextAnchor.MiddleCenter, true);
            string summary = survived ? "You carry the Sunrise Shard home. Your next leader starts with +3 Melee and Magic."
                : "Your party fell in wave " + (run.Wave + 1) + ".";
            ui.Label(summary, 320, 215, 640, 63, 20, Muted, TextAnchor.MiddleCenter);
            DrawEndingStat(263, run.Leader.Name + "'s level", run.Leader.Level);
            DrawEndingStat(454, "Battles won", run.BattlesWon);
            DrawEndingStat(645, "Special monsters", clearedSpecials.Count);
            DrawEndingStat(836, "Chests opened", openedHouses.Count);
            if (run.TrackedBuild != null)
                ui.Label("Next run   " + run.TrackedBuild.name, 263, 372, 754, 38,
                    18, Mint, TextAnchor.MiddleCenter);
            DrawRosterResults(420);
            ui.Action("Main menu", 263, 549, 176, 60, () => { SaveCheckpoint(phase); Open(Phase.Arrival); });
            ui.Action("Plan a build", 455, 549, 184, 60, () => ShowBuildGuide(0));
            ui.Action("Begin another expedition", 661, 549, 356, 60, OpenRoster, true);
        }

        private void DrawEndingStat(int x, string label, int value)
        {
            ui.Box(x, 287, 181, 77, Panel);
            ui.Label(value.ToString(), x, 293, 181, 35, 26, Gold, TextAnchor.MiddleCenter, true);
            ui.Label(label, x, 331, 181, 25, 15, Cream, TextAnchor.MiddleCenter);
        }

        private static Color TierColor(int tier) => tier switch
        {
            2 => Hex("80DB98"), 3 => Hex("75B8FF"), 4 => Hex("CF99FF"), 5 => Hex("FFAA64"), _ => Color.white
        };

        private static string TierName(int tier) => tier switch
        {
            2 => "Rare", 3 => "Very Rare", 4 => "Epic", 5 => "Legendary", _ => "Common"
        };
    }
}
