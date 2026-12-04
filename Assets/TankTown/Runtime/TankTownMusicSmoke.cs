#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;

namespace TankTown
{
    // 曲と短い音の実際の出力の大きさを測り、場面ごとの曲の切り替えを実機で確かめる（開発用ビルドのみ）。
    public sealed class TankTownMusicSmoke : MonoBehaviour
    {
        private const string Flag = "--tank-town-music-smoke";
        private readonly float[] output = new float[1024];
        private double sum; private long count; private float peak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Flag) < 0) return;
            TankTownGame.SkipIntroForTests = true; TankTownGame.DisableRecordSavingForTests = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        { if (Array.IndexOf(Environment.GetCommandLineArgs(), Flag) >= 0) new GameObject("Music smoke").AddComponent<TankTownMusicSmoke>(); }

        private void Update()
        {
            AudioListener.GetOutputData(output, 0);
            foreach (float sample in output) { sum += sample * sample; count++; peak = Mathf.Max(peak, Mathf.Abs(sample)); }
        }

        private void ResetMeter() { sum = 0; count = 0; peak = 0; }
        private float Rms => count == 0 ? 0 : (float)Math.Sqrt(sum / count);

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(2);
            var game = FindFirstObjectByType<TankTownGame>();
            float titleAt = game.Music.Source.time;
            yield return new WaitForSecondsRealtime(.5f);
            bool titleAdvancing = game.Music.Source.time > titleAt;
            bool ok = game.Music.Current == MusicTrack.Title && game.Music.Source.isPlaying && titleAdvancing;
            Debug.Log($"MUSIC STATE: state={game.State}, track={game.Music.Current}, playing={game.Music.Source.isPlaying}, advancing={titleAdvancing}, volume={game.Music.Source.volume:0.000}");

            // 曲を止めた状態で、1つずつ設定の音量で鳴らして出力を測る。
            game.Music.Source.mute = true;
            var probe = gameObject.AddComponent<AudioSource>();
            probe.spatialBlend = 0; probe.playOnAwake = false;
            foreach (MusicTrack track in Enum.GetValues(typeof(MusicTrack)))
            {
                if (track == MusicTrack.None) continue;
                var clip = game.Music.Clip(track);
                if (clip == null) { ok = false; Debug.LogError("MUSIC MISSING: " + track); continue; }
                probe.clip = clip; probe.volume = TankTownMusic.Volume(track); probe.loop = false; probe.Play();
                yield return new WaitForSecondsRealtime(.5f);
                ResetMeter();
                yield return new WaitForSecondsRealtime(4);
                Debug.Log($"MUSIC LEVEL: track={track}, seconds={clip.length:0.0}, channels={clip.channels}, volume={probe.volume:0.00}, rms={Rms:0.0000}, peak={peak:0.000}");
                probe.Stop();
            }
            for (int i = 0; i < 4; i++)
            {
                float[] volumes = { .6f, .58f, .42f, .82f };
                probe.clip = game.Sound.Clip(i); probe.volume = volumes[i]; probe.Play(); ResetMeter();
                yield return new WaitForSecondsRealtime(Mathf.Min(1.5f, probe.clip.length));
                Debug.Log($"EFFECT LEVEL: clip={probe.clip.name}, volume={probe.volume:0.00}, rms={Rms:0.0000}, peak={peak:0.000}");
                probe.Stop();
            }
            for (int i = 0; i < TankTownCues.Count; i++)
            {
                var cue = (TownCue)i;
                var clip = game.Cues.Clip(cue);
                if (clip == null) { ok = false; Debug.LogError("CUE MISSING: " + cue); continue; }
                probe.clip = clip; probe.volume = TankTownCues.Volume(cue); probe.Play(); ResetMeter();
                yield return new WaitForSecondsRealtime(Mathf.Min(1.5f, clip.length) + .05f);
                Debug.Log($"CUE LEVEL: cue={cue}, seconds={clip.length:0.00}, volume={probe.volume:0.00}, rms={Rms:0.0000}, peak={peak:0.000}");
                probe.Stop();
            }
            game.Music.Source.mute = false;

            // 実際の流れで、プレイ・一時停止・リザルトの曲に切り替わるか確かめる。
            game.StartOrRestart();
            yield return new WaitForSecondsRealtime(2);
            float at = game.Music.Source.time;
            yield return new WaitForSecondsRealtime(.5f);
            bool advancing = game.Music.Source.time > at;
            Debug.Log($"MUSIC STATE: state={game.State}, track={game.Music.Current}, playing={game.Music.Source.isPlaying}, advancing={advancing}, volume={game.Music.Source.volume:0.000}");
            var stageTrack = TankTownMusic.TrackFor(RoundState.Playing, game.Stage);
            ok &= game.Music.Current == stageTrack && advancing;
            game.TogglePause();
            yield return new WaitForSecondsRealtime(1);
            float paused = game.Music.Source.volume;
            Debug.Log($"MUSIC STATE: state={game.State}, track={game.Music.Current}, volume={paused:0.000}, pauseOpen={game.Cues.PlayedCount(TownCue.PauseOpen)}");
            ok &= paused < TankTownMusic.Volume(stageTrack) * .6f && game.Cues.PlayedCount(TownCue.PauseOpen) == 1;
            game.TogglePause();
            yield return new WaitForSecondsRealtime(1);
            ResetMeter();
            Vector3 point = Camera.main.transform.position + Camera.main.transform.forward * 12;
            game.Tank.Fire(0); game.Blast(point, .1f, 0); game.ChainBlast(point, .1f, 1, true);
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"MIX LEVEL: music={game.Music.Current}, rms={Rms:0.0000}, peak={peak:0.000}");
            ok &= peak < .98f;
            game.AdvanceTime(10000);
            // プレイの曲のフェードアウト（0.35秒）が終わり、ゴングを待っている間に見る。
            yield return new WaitForSecondsRealtime(.6f);
            bool waiting = game.Music.Current == MusicTrack.Results && !game.Music.Source.isPlaying;
            yield return new WaitForSecondsRealtime(TankTownMusic.ResultsDelay + 1);
            Debug.Log($"MUSIC STATE: state={game.State}, track={game.Music.Current}, waitedForGong={waiting}, playing={game.Music.Source.isPlaying}, timeUp={game.Cues.PlayedCount(TownCue.TimeUp)}");
            ok &= game.Music.Current == MusicTrack.Results && game.Music.Source.isPlaying && waiting && game.Cues.PlayedCount(TownCue.TimeUp) == 1;
            Debug.Log("MUSIC SMOKE " + (ok ? "COMPLETE" : "FAILED"));
            Application.Quit(ok ? 0 : 1);
        }
    }
}
#endif
