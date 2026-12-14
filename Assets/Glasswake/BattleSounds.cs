using UnityEngine;

namespace Glasswake
{
    internal sealed class BattleSounds
    {
        private const int SampleRate = 22050;
        private readonly AudioSource source;
        private readonly AudioClip strike, cast, guard, heal, miss, reward, unlock;
        private readonly AudioClip roots, oath, eclipse, haunting;

        public BattleSounds(AudioSource source)
        {
            this.source = source;
            source.playOnAwake = false;
            source.spatialBlend = 0;
            strike = Make("Strike", .115f, (t, p, noise) =>
                .44f * Wave(460 * t - 1050 * t * t) + .56f * noise * (1 - p));
            cast = Make("Cast", .22f, (t, p, noise) =>
                .57f * Wave(390 * t + 760 * t * t) + .29f * Wave(585 * t + 1140 * t * t));
            guard = Make("Guard", .17f, (t, p, noise) =>
                .55f * Wave(520 * t) + .31f * Wave(1037 * t) * (1 - p));
            heal = Make("Heal", .24f, (t, p, noise) =>
                .55f * Note(t, 523, 0) + .4f * Note(t, 660, .055f) + .33f * Note(t, 784, .11f));
            miss = Make("Miss", .09f, (t, p, noise) => .6f * noise * p);
            reward = Make("Reward", .32f, (t, p, noise) =>
                .48f * Note(t, 392, 0) + .39f * Note(t, 523, .065f) + .35f * Note(t, 659, .13f));
            unlock = Make("Character unlocked", .61f, (t, p, noise) =>
                .42f * Note(t, 523, 0) + .37f * Note(t, 659, .09f) + .36f * Note(t, 784, .18f) +
                .36f * Note(t, 1047, .27f) + .21f * Note(t, 784, .27f));
            roots = Make("Rootbreaker", .44f, (t, p, noise) =>
                .53f * Wave(94 * t - 32 * t * t) + .30f * noise * (1 - p));
            oath = Make("Crimson Oath", .45f, (t, p, noise) =>
                .5f * Note(t, 196, 0) + .36f * Note(t, 293, .035f) + .34f * Wave(795 * t - 204 * t * t));
            eclipse = Make("Total Eclipse", .65f, (t, p, noise) =>
                .49f * Wave(87 * t + 111 * t * t) + .33f * Wave(137 * t + 147 * t * t) + .18f * noise);
            haunting = Make("Unquiet ground", 1.5f, (t, p, noise) =>
                (.48f * Wave(110 * t) + .36f * Wave(117 * t) + .14f * Wave(224 * t - 9 * t * t)) *
                Mathf.Clamp01(t * 6));
        }

        public void Impact(BattleImpact impact)
        {
            AudioClip cue = impact.Effect switch
            {
                "miss" => miss,
                "heal" => heal,
                "ward" => guard,
                "roots" => roots,
                "oath" => oath,
                "eclipse" => eclipse,
                _ => impact.Pose == MotionPose.Skill ? cast : strike
            };
            source.PlayOneShot(cue, .64f);
            if (impact.ChainHits > 0 || impact.StoleTurn)
                source.PlayOneShot(impact.ChainHits >= 3 ? unlock : reward, .45f);
        }

        public void Reward() => source.PlayOneShot(reward, .52f);
        public void Unlock() => source.PlayOneShot(unlock, .60f);
        public void Recovery() => source.PlayOneShot(heal, .46f);
        public void Haunting() => source.PlayOneShot(haunting, .55f);

        public void Release()
        {
            foreach (var clip in new[] { strike, cast, guard, heal, miss, reward, unlock, roots, oath, eclipse, haunting })
                Object.Destroy(clip);
        }

        private static float Wave(float cycles) => Mathf.Sin(2 * Mathf.PI * cycles);

        private static float Note(float time, float frequency, float start)
        {
            float t = time - start;
            return t < 0 ? 0 : Wave(frequency * t) * Mathf.Min(1, t * 240) * Mathf.Exp(-14 * t);
        }

        private static AudioClip Make(string name, float duration, System.Func<float, float, float, float> tone)
        {
            var random = new System.Random(14);
            var samples = new float[Mathf.CeilToInt(SampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float progress = time / duration;
                float envelope = Mathf.Min(1, time * 400) * (1 - progress) * (1 - progress);
                samples[i] = tone(time, progress, (float)random.NextDouble() * 2 - 1) * envelope * .45f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
