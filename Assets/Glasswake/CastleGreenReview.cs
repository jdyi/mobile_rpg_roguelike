using System;
using System.Linq;
using UnityEngine;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private bool reviewFirstEncounter, approved18Rehearsal;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Glasswake/Play Castle Green art review")]
        private static void PlayCastleGreenReview()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Glasswake.unity");
            UnityEditor.SessionState.SetBool("Glasswake.ArtReview", true);
            UnityEditor.EditorApplication.EnterPlaymode();
        }
#endif

        private bool StartCastleGreenReview()
        {
            bool requested = Environment.GetCommandLineArgs().Contains("-glasswakeArtReview");
#if UNITY_EDITOR
            int study = UnityEditor.SessionState.GetInt("Glasswake.MotionStudy", 0);
            UnityEditor.SessionState.EraseInt("Glasswake.MotionStudy");
            if (study > 0) { LoadMotionStudy(study); requested = true; }
            requested |= UnityEditor.SessionState.GetBool("Glasswake.ArtReview", false);
            UnityEditor.SessionState.EraseBool("Glasswake.ArtReview");
#endif
            if (requested) EnterCastleGreenReview();
            return requested;
        }

        private void EnterCastleGreenReview()
        {
            // This rehearsal uses its own in-memory roster and never writes an expedition save.
            saveExpedition = false;
            LoadRoster();
            unlocked.Add("lancer");
            approved18Rehearsal = motionStudy == 0;
            var iona = catalog.rewards.Single(reward => reward.id == "lancer");
            if (!approved18Rehearsal)
            {
                catalog.starter.art = "review_wayfarer";
                iona.art = "review_lancer";
            }
            var slime = catalog.waves[0].encounters.First(foe => foe.art == "slime");
            slime.art = "review_slime";
            slime.sourcePose = false;
            openingTexture = GlasswakeView.PixelTexture(approved18Rehearsal ? catalog.waves[0].mapArt : "review_castle_green");
            BeginRun();
            run.Apply(iona);
            reviewFirstEncounter = true;
            encounterAt = 42;
            Open(Phase.Field);
        }
    }
}
