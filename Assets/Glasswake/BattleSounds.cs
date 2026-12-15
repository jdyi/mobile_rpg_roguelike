using System.Collections.Generic;
using UnityEngine;

namespace Glasswake
{
    internal sealed class BattleSounds
    {
        private const string VolumeKey = "Glasswake.SfxVolume";
        private static readonly float[] Gains = { 0, .32f, .66f, 1 };
        private static readonly string[] Labels = { "Off", "Low", "Medium", "Full" };
        private static readonly float[] Steps = { 1, 1.26f, 1.498f, 2, 2.245f, 2.52f, 2.997f };
        private readonly Dictionary<string, AudioClip> clips = new();
        private readonly AudioSource[] voices = new AudioSource[16];
        private readonly double[] busyUntil = new double[16];
        private readonly System.Random variation = new();
        private int level;
        private double nextTick;
        private bool alternate;

        public BattleSounds(AudioSource first, int? volume = null)
        {
            level = Mathf.Clamp(volume ?? PlayerPrefs.GetInt(VolumeKey, 2), 0, 3);
            foreach (var clip in Resources.LoadAll<AudioClip>("Glasswake/Sfx")) clips.Add(clip.name, clip);
            for (int i = 0; i < voices.Length; i++)
            {
                var source = voices[i] = i == 0 ? first : first.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
        }

        public string Label => "Sound effects   " + Labels[level];

        public void CycleVolume()
        {
            level = (level + 1) % Gains.Length;
            PlayerPrefs.SetInt(VolumeKey, level);
            PlayerPrefs.Save();
            Release();
            Play("tick", .36f);
        }

        public void Release()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i]) voices[i].Stop();
                busyUntil[i] = 0;
            }
        }

        // Reserve two voices for impacts and cadences so a cascade can't steal them.
        private void Play(string name, float gain, float pan = 0, float pitch = 1, double delay = 0, bool primary = false)
        {
            if (level == 0) return;
            if (!clips.TryGetValue(name, out var clip))
            {
                Debug.LogError("Missing Glasswake sound " + name);
                return;
            }
            double now = AudioSettings.dspTime;
            int index = primary ? 0 : 2;
            for (int i = index + 1; i < voices.Length; i++)
                if (busyUntil[i] < busyUntil[index]) index = i;
            if (busyUntil[index] > now && !primary) return;
            var source = voices[index];
            source.Stop();
            source.clip = clip;
            source.panStereo = pan;
            source.pitch = pitch;
            source.volume = gain * Gains[level];
            if (delay > 0) source.PlayScheduled(now + delay);
            else source.Play();
            busyUntil[index] = now + delay + clip.length / pitch + .025;
        }

        private float Drift() => .955f + .09f * (float)variation.NextDouble();

        public void Tick()
        {
            if (AudioSettings.dspTime < nextTick) return;
            nextTick = AudioSettings.dspTime + .065;
            Play("tick", .21f, pitch: Drift());
        }

        public void Windup(MotionPose pose, bool enemy, int speed)
        {
            if (speed >= 3 || (pose != MotionPose.Attack && pose != MotionPose.Skill)) return;
            Play(pose == MotionPose.Skill ? "cast" : "swing", .098f / speed,
                enemy ? -.16f : .16f, Drift() * (1 + .35f * (speed - 1)));
        }

        private string Contact(BattleImpact hit, bool enemy)
        {
            if (hit.Effect == "miss") return "miss";
            if (hit.Effect == "ward") return enemy ? "guard" : "ward";
            if (hit.Effect == "heal") return "heal";
            alternate = !alternate;
            return hit.Sound switch
            {
                "Burn" => "fire",
                "Chill" or "Frozen" => "ice",
                "Poison" => "venom",
                "Lightning" => "bolt",
                _ => hit.Effect switch
                {
                    "cleave" => "cleave",
                    "volley" => "volley",
                    "pierce" => "arcane",
                    "omen" or "roots" or "oath" or "eclipse" => "dark",
                    _ when enemy => alternate ? "claw" : "maul",
                    _ => alternate ? "cut" : "slice"
                }
            };
        }

        public void Impact(BattleImpact hit, bool enemy, int speed)
        {
            if (hit.Effect == null) return;
            float pan = enemy ? .16f : -.16f;
            bool accent = hit.Breaks > 0 || hit.Critical;
            float scale = speed == 1 ? 1 : .84f;
            string cue = Contact(hit, enemy);
            float gain = hit.Pose == MotionPose.Hit || cue == "miss" ? .23f : accent ? .32f : .46f;
            Play(cue, gain * scale, pan, Drift(), primary: true);
            if (accent) Play(hit.Breaks > 0 ? "break" : "crit", .37f * scale, pan, Drift(), .035);
            if (hit.CounterDamage > 0) Play("cut", .31f, -pan, 1.14f, .081 / speed);
            if (hit.Recovery > 0 && cue != "heal") Play("heal", .14f, .1f, 1, .064);
            if (hit.StoleTurn) Play("steal", .28f, 0, 1, .052);
            if (hit.Hits > 1 && hit.ChainHits == 0 && cue != "volley") Play("slice", .23f, pan, 1.18f, .065 / speed);
            for (int i = 0; i < Mathf.Min(hit.ChainHits, Steps.Length); i++)
                Play("chain", .21f * scale, -.27f + .06f*i, Steps[i], (i+1)*.055 / speed);
        }

        public void Choose(RewardDefinition reward)
        {
            string cue = reward.fusionOnly ? "fusion" : reward.Recruit ? "join" :
                reward.Lesson ? "learn" : reward.tier >= 4 ? "rare" : "equip";
            Play(cue, .37f, primary: true);
        }

        public void Reward(bool levelUp = false) => Play(levelUp ? "level" : "reward", .39f, primary: true);
        public void Refresh() => Play("refresh", .24f);
        public void Unlock() => Play("unlock", .42f, primary: true);
        public void Result(bool victory) => Play(victory ? "victory" : "loss", .41f, primary: true);
        public void Recovery() => Play("potion", .32f);
        public void Haunting() => Play("haunt", .39f);
        public void Gate() => Play("gate", .42f);
    }
}
