using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private int motionStudy;
        private Texture2D studyTexture;
        private readonly Sprite[,,] studyPoses = new Sprite[2, 9, 8];
        private static readonly string[] StudyNames = {
            "Quickdraw", "Hammer fall", "Skip lunge", "Low sweep", "Cross-step",
            "Vault strike", "Backhand", "Running thrust", "Pivot cut", "Rising edge",
            "Planted chop", "Slip counter", "Spiral leap", "Flick cut", "Drop thrust",
            "Low draw", "Switchback", "Hook and return", "Spring stab", "Wheel cut"
        };
        // Seconds, contact fraction, travel arc in canvas pixels, and stride length.
        private static readonly Vector4[] Beats = {
            new(.43f,.28f,0,2.8f), new(.78f,.54f,10,4.3f), new(.59f,.40f,34,3.1f), new(.64f,.44f,-9,3.8f),
            new(.54f,.36f,6,3.0f), new(.82f,.55f,83,4.2f), new(.50f,.32f,4,3.4f), new(.46f,.34f,7,2.4f),
            new(.66f,.48f,16,3.6f), new(.64f,.39f,45,3.5f), new(.86f,.59f,0,4.8f), new(.61f,.50f,-6,3.2f),
            new(.82f,.57f,73,3.8f), new(.40f,.27f,13,2.6f), new(.76f,.53f,62,3.9f), new(.58f,.46f,-10,4.1f),
            new(.72f,.51f,9,3.0f), new(.65f,.39f,15,3.6f), new(.58f,.44f,38,2.7f), new(.71f,.47f,31,3.2f)
        };
        private bool StudyActor => motionStudy > 0 && lastActor is PartyMember;
        private float StudyStride => motionStudy > 0 ? Beats[motionStudy-1].w : WalkPixelsPerFrame;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Glasswake/Play 20 gameplay motion studies")]
        private static void PlayMotionStudies()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Glasswake.unity");
            UnityEditor.SessionState.SetInt("Glasswake.MotionStudy", 1);
            UnityEditor.EditorApplication.EnterPlaymode();
        }
#endif
        private void LoadMotionStudy(int number)
        {
            if (motionStudy == number) return;
            var dir = Environment.GetEnvironmentVariable("GLASSWAKE_STUDY_ART");
#if UNITY_ANDROID && !UNITY_EDITOR
            dir = Path.Combine(Application.persistentDataPath,"GameplayMotion");
#endif
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Art", "GameplayMotion");
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            if (!texture.LoadImage(File.ReadAllBytes(Path.Combine(dir,$"study-{number:00}.png")),true) ||
                texture.width != 416 || texture.height != 792) throw new InvalidDataException("Invalid gameplay motion atlas");
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            ReleaseStudy();
            studyTexture = texture;
            motionStudy = number;
            for (int c=0;c<2;c++) for (int row=0;row<9;row++) for (int f=0;f<8;f++)
                studyPoses[c,row,f]=Sprite.Create(texture,new Rect(f*52,(17-c*9-row)*44,52,44),
                    Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        private void ReleaseStudy()
        {
            if (studyTexture == null) return;
            foreach (var sprite in studyPoses) if (sprite != null) Destroy(sprite);
            Destroy(studyTexture);
        }
        private void CheckStudyKeys()
        {
            if (motionStudy == 0 || Keyboard.current == null) return;
            var keys = Keyboard.current;
            int delta = keys.rightBracketKey.wasPressedThisFrame ? 1 : keys.leftBracketKey.wasPressedThisFrame ? -1 : 0;
            if (delta == 0 && !keys.rKey.wasPressedThisFrame) return;
            LoadMotionStudy((motionStudy-1+delta+20)%20+1);
            catalog = RunCatalog.Load();
            EnterCastleGreenReview();
        }
        private void DrawStudyLabel()
        {
            if (motionStudy == 0) return;
            ui.Box(18,76,460,35,GlasswakeView.Ink);
            ui.Label($"{motionStudy:00}  {StudyNames[motionStudy-1]}     [ / ]  change     R  replay",
                24,76,450,35,17,GlasswakeView.Cream,TextAnchor.MiddleLeft);
        }
        private int StudyActionFrame(float progress)
        {
            float contact = ContactBeat;
            if (progress < contact)
                return Mathf.Min(3, Mathf.FloorToInt(progress/contact*4));
            float after = (progress-contact)/(1-contact);
            return after < .21f ? 4 : after < .46f ? 5 : after < .77f ? 6 : 7;
        }
        private void StageStudyStrike(Figure figure, float progress)
        {
            var enemy = lastTarget as EnemySlot ?? selectedTarget;
            if (enemy == null || !figures.TryGetValue(enemy,out var foe)) return;
            var origin = figure.Home;
            var destination = foe.Home + new Vector2(foe.Frame.sizeDelta.x*.67f,
                (figure.Frame.sizeDelta.y-foe.Frame.sizeDelta.y)*.5f);
            float beat = ContactBeat;
            float travel = progress < beat
                ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(beat*.42f,beat,progress))
                : 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(beat+.08f,1,progress));
            float arc = Mathf.Sin(travel*Mathf.PI)*Beats[motionStudy-1].z;
            figure.Frame.anchoredPosition = ui.SnapToScreenPixel(Vector2.Lerp(origin,destination,travel)+Vector2.up*arc);
        }
    }
}
