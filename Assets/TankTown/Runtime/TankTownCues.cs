using UnityEngine;

namespace TankTown
{
    internal enum TownCue { Move, Confirm, PauseOpen, PauseClose, Countdown, Go, TimeUp, Pickup, ItemUse, Chain, ScoreCount, NewBest, Cheer }

    // Resources/Audio/Cues の短い音。メニューの音は一時停止中も鳴り、プレイ中の音はラウンドと一緒に止まる。
    // 爆発音の再生枠（TankTownAudio）は使わない。
    public sealed class TankTownCues : MonoBehaviour
    {
        private static readonly string[] Names =
            { "Move", "Confirm", "PauseOpen", "PauseClose", "Countdown", "Go", "TimeUp", "Pickup", "ItemUse", "Chain", "ScoreCount", "NewBest", "Cheer" };
        // 曲（出力のRMS約0.05）の上でも聞こえるよう、プレイ中の音は少し大きめにする。
        private static readonly float[] Volumes = { .3f, .4f, .42f, .36f, .4f, .6f, .55f, .5f, .5f, .55f, .3f, .5f, .42f };
        // 連鎖がこの段数に届いたときに鳴らし、段が上がるほど少し高くする。
        internal static readonly int[] ChainSteps = { 3, 5, 10, 20, 40, 80 };
        private const float ChainQuietSeconds = 2;
        private readonly AudioClip[] clips = new AudioClip[Names.Length];
        private readonly int[] played = new int[Names.Length];
        private AudioSource menu, round, chain;
        private TankTownGame game;
        private double menuCueAt = double.NegativeInfinity;
        private float chainAt = float.NegativeInfinity;
        private int chainStep;
        internal int PlayedCount(TownCue cue) => played[(int)cue];
        internal AudioClip Clip(TownCue cue) => clips[(int)cue];
        internal static int Count => Names.Length;
        internal static float Volume(TownCue cue) => Volumes[(int)cue];
        internal static bool IsMenuCue(TownCue cue) => cue <= TownCue.PauseClose || cue >= TownCue.ScoreCount;

        internal void Initialize(TankTownGame owner)
        {
            game = owner;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i] = Resources.Load<AudioClip>("Audio/Cues/" + Names[i]);
                if (clips[i] == null) Debug.LogError("Tank Town cue is missing: " + Names[i]);
            }
            menu = Voice("Menu cues"); round = Voice("Round cues"); chain = Voice("Chain cue");
            game.ChainBurst += OnChain;
        }

        private AudioSource Voice(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false; source.loop = false;
            source.spatialBlend = 0; source.dopplerLevel = 0; source.priority = 16;
            return source;
        }

        internal void Play(TownCue cue)
        {
            var clip = clips[(int)cue];
            if (clip == null || game == null) return;
            bool menuCue = IsMenuCue(cue);
            if (!menuCue && game.State == RoundState.Paused) return;
            if (menuCue)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                // 一時停止を閉じるカードは、同じ操作で決定音を鳴らしているので重ねない。
                if (cue == TownCue.PauseClose && now - menuCueAt < .12) return;
                menuCueAt = now;
            }
            (menuCue ? menu : round).PlayOneShot(clip, Volumes[(int)cue] * game.Volume.SoundGain);
            played[(int)cue]++;
        }

        private void OnChain(int depth)
        {
            if (!game.IsPlaying || clips[(int)TownCue.Chain] == null) return;
            // 連鎖の表示と同じく、しばらく途切れたら段を数え直す。
            if (Time.time - chainAt > ChainQuietSeconds) chainStep = 0;
            chainAt = Time.time;
            if (chainStep >= ChainSteps.Length || depth < ChainSteps[chainStep]) return;
            while (chainStep < ChainSteps.Length && depth >= ChainSteps[chainStep]) chainStep++;
            chain.clip = clips[(int)TownCue.Chain];
            chain.pitch = 1 + (chainStep - 1) * .07f;
            chain.volume = Volumes[(int)TownCue.Chain] * game.Volume.SoundGain;
            chain.Play();
            played[(int)TownCue.Chain]++;
        }

        internal void SetPaused(bool value)
        {
            foreach (var source in new[] { round, chain })
                if (source != null) { if (value) source.Pause(); else source.UnPause(); }
        }

        internal void StopRound()
        {
            if (round != null) round.Stop();
            if (chain != null) chain.Stop();
            chainStep = 0;
        }

        private void OnDestroy() { if (game != null) game.ChainBurst -= OnChain; }
    }
}
