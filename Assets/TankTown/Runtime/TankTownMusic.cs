using UnityEngine;

namespace TankTown
{
    internal enum MusicTrack { None, Title, City, Candy, Amusement, Results }

    // Resources/Music の曲を場面ごとに1曲ループする。タイトル・一時停止・リザルトは時間が止まるので、
    // 実時間で動かす。曲の切り替えはフェードし、プレイ中は爆発音より小さくする。
    public sealed class TankTownMusic : MonoBehaviour
    {
        private static readonly string[] Names = { null, "Title", "City", "Candy", "Amusement", "Results" };
        // 曲ごとの音量。配布元で音圧が違うので、実際の出力（RMS）がプレイ中は約0.05、
        // タイトルとリザルトは約0.06になるようにそろえた（--tank-town-music-smoke で測定）。
        private static readonly float[] Volumes = { 0, .5f, .3f, .45f, .19f, .28f };
        internal const float PausedShare = .4f;
        internal const float FadeSeconds = .35f;
        // リザルトの曲は、タイムアップのゴングが鳴り終わるのを待つ。
        internal const float ResultsDelay = 1.1f;
        private readonly AudioClip[] clips = new AudioClip[Names.Length];
        private AudioSource source;
        private TankTownGame game;
        private float wait;
        private bool started;
        internal MusicTrack Current { get; private set; }
        internal AudioSource Source => source;
        internal AudioClip Clip(MusicTrack track) => clips[(int)track];
        internal static float Volume(MusicTrack track) => Volumes[(int)track];

        internal void Initialize(TankTownGame owner)
        {
            game = owner;
            for (int i = 1; i < clips.Length; i++)
            {
                clips[i] = Resources.Load<AudioClip>("Music/" + Names[i]);
                if (clips[i] == null) Debug.LogError("Tank Town music is missing: " + Names[i]);
            }
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = true;
            source.spatialBlend = 0; source.dopplerLevel = 0; source.priority = 0;
            source.bypassReverbZones = true; source.ignoreListenerPause = true;
        }

        internal static MusicTrack TrackFor(RoundState state, TownStage stage)
        {
            switch (state)
            {
                case RoundState.Ready: return MusicTrack.Title;
                case RoundState.Playing:
                case RoundState.Paused:
                    return stage == TownStage.CandyTown ? MusicTrack.Candy : stage == TownStage.AmusementPark ? MusicTrack.Amusement : MusicTrack.City;
                case RoundState.Results: return MusicTrack.Results;
                // カウントダウンとリプレイの暗転は無音にし、プレイの曲を GO から始める。
                default: return MusicTrack.None;
            }
        }

        private void Update() => Step(Time.unscaledDeltaTime);

        internal void Step(float dt)
        {
            if (game == null || source == null) return;
            const float rate = .45f / FadeSeconds;
            var wanted = TrackFor(game.State, game.Stage);
            if (wanted != Current)
            {
                // 前の曲をフェードアウトしてから、次の曲を頭から流す。
                if (started && source.volume > .001f) { source.volume = Mathf.MoveTowards(source.volume, 0, dt * rate); return; }
                source.Stop(); started = false;
                Current = wanted;
                source.clip = clips[(int)wanted];
                source.volume = 0;
                // ストリーミングの曲は読み込みに少しかかるので、待つ間に準備しておく。
                if (source.clip != null) source.clip.LoadAudioData();
                wait = wanted == MusicTrack.Results ? ResultsDelay : 0;
                return;
            }
            if (Current == MusicTrack.None || source.clip == null) return;
            // 読み込み中のストリーミングは isPlaying が false なので、再生を始めたかは自分で覚える。
            // 毎フレーム Play し直すと、曲が頭から始まり続けて鳴らない。
            if (!started)
            {
                if (wait > 0) { wait -= dt; return; }
                source.Play(); started = true;
            }
            // 「せってい」の BGM の大きさを掛ける。変えると、フェードと同じ速さで追いつく。
            float target = Volumes[(int)Current] * (game.State == RoundState.Paused ? PausedShare : 1) * game.Volume.MusicGain;
            source.volume = Mathf.MoveTowards(source.volume, target, dt * rate);
        }
    }
}
