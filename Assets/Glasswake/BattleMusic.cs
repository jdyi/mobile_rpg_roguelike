using UnityEngine;

namespace Glasswake
{
    internal sealed class BattleMusic
    {
        private const string Key = "Glasswake.MusicVolume";
        private static readonly float[] Gains = { 0, .059f, .112f, .182f };
        private static readonly string[] Labels = { "Off", "Low", "Medium", "Full" };
        private readonly AudioSource source;
        private readonly AudioClip road;
        private AudioClip requested;
        private AudioClip field;
        private int roadSample, fieldSample;
        private float mix = 1;
        private int level = Mathf.Clamp(PlayerPrefs.GetInt(Key, 2), 0, 3);

        public BattleMusic(AudioSource player)
        {
            source = player;
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = true;
            source.volume = 0;
            road = Resources.Load<AudioClip>("Glasswake/Music/Road");
        }

        public string Label => "Music   " + Labels[level];

        public void CycleVolume()
        {
            level = (level + 1) % Gains.Length;
            PlayerPrefs.SetInt(Key, level);
            PlayerPrefs.Save();
        }

        public void Explore(string theme, bool quiet)
        {
            if (!field || field.name != theme)
            {
                field = Resources.Load<AudioClip>("Glasswake/Music/" + theme);
                fieldSample = 0;
                if (!field) Debug.LogError("Missing field music " + theme);
            }
            requested = field;
            mix = quiet ? .52f : 1;
        }

        public void Battle(string theme)
        {
            mix = 1;
            requested = string.IsNullOrEmpty(theme) ? road : Resources.Load<AudioClip>("Glasswake/Music/" + theme);
            if (!requested)
            {
                Debug.LogError("Missing battle music " + (theme ?? "Road"));
                requested = road;
            }
        }

        public void FadeOut() => requested = null;

        public void Tick(float dt)
        {
            var target = level == 0 ? null : requested;
            if (source.clip != target)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0, dt * .66f);
                if (source.volume > 0) return;
                // Resume exploration and ordinary combat independently. Gates start at bar one.
                if (source.clip && source.clip == road) roadSample = source.timeSamples;
                if (source.clip && source.clip == field) fieldSample = source.timeSamples;
                source.Stop();
                source.clip = target;
                if (!target) return;
                int sample = target == road ? roadSample : target == field ? fieldSample : 0;
                source.timeSamples = Mathf.Clamp(sample, 0, target.samples - 1);
                source.Play();
            }
            if (target) source.volume = Mathf.MoveTowards(source.volume, Gains[level] * mix, dt * .41f);
        }
    }
}
