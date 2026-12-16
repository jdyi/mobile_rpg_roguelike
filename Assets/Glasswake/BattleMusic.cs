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
        private int roadSample;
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

        public void Battle(string theme)
        {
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
                // Keep the road theme moving across short fights. Gates always start at bar one.
                if (source.clip && source.clip == road) roadSample = source.timeSamples;
                source.Stop();
                source.clip = target;
                if (!target) return;
                source.timeSamples = target == road ? Mathf.Clamp(roadSample, 0, road.samples - 1) : 0;
                source.Play();
            }
            if (target) source.volume = Mathf.MoveTowards(source.volume, Gains[level], dt * .41f);
        }
    }
}
