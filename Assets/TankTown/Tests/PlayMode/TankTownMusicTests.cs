using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TankTown.Tests
{
    public sealed class TankTownMusicTests
    {
        private TankTownGame game;
        private bool previousIntro, previousSaving;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousIntro = TankTownGame.SkipIntroForTests; previousSaving = TankTownGame.DisableRecordSavingForTests;
            TankTownGame.SkipIntroForTests = true; TankTownGame.DisableRecordSavingForTests = true;
            SceneManager.LoadScene("TankTown"); yield return null;
            game = Object.FindFirstObjectByType<TankTownGame>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            TankTownGame.SkipIntroForTests = previousIntro; TankTownGame.DisableRecordSavingForTests = previousSaving;
            yield return null;
        }

        private void Settle(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f) game.Music.Step(.05f);
        }

        [UnityTest]
        public IEnumerator EveryTrackStreamsAndEveryShortSoundIsDecoded()
        {
            foreach (MusicTrack track in Enum.GetValues(typeof(MusicTrack)))
            {
                if (track == MusicTrack.None) continue;
                var clip = game.Music.Clip(track);
                Assert.That(clip, Is.Not.Null, track.ToString());
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), track + " must stream instead of filling memory");
                Assert.That(clip.length, Is.GreaterThan(20), track + " must be a whole track, not a cue");
            }
            var shortSounds = Enumerable.Range(0, TankTownCues.Count).Select(i => game.Cues.Clip((TownCue)i))
                .Concat(new[] { game.Sound.Clip(4), game.Sound.Clip(5) }).ToArray();
            foreach (var clip in shortSounds)
            {
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), clip.name);
                Assert.That(clip.loadState, Is.EqualTo(AudioDataLoadState.Loaded), clip.name);
                var samples = new float[clip.samples * clip.channels];
                Assert.That(clip.GetData(samples, 0), Is.True, clip.name);
                Assert.That(samples.Any(x => Mathf.Abs(x) > .01f), Is.True, clip.name + " must contain sound");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EachSceneAndTownHasItsOwnTrack()
        {
            Assert.That(TankTownMusic.TrackFor(RoundState.Ready, TownStage.CandyTown), Is.EqualTo(MusicTrack.Title));
            Assert.That(TankTownMusic.TrackFor(RoundState.Playing, TownStage.Town), Is.EqualTo(MusicTrack.City));
            Assert.That(TankTownMusic.TrackFor(RoundState.Playing, TownStage.BigCity), Is.EqualTo(MusicTrack.City));
            Assert.That(TankTownMusic.TrackFor(RoundState.Playing, TownStage.CandyTown), Is.EqualTo(MusicTrack.Candy));
            Assert.That(TankTownMusic.TrackFor(RoundState.Paused, TownStage.AmusementPark), Is.EqualTo(MusicTrack.Amusement));
            Assert.That(TankTownMusic.TrackFor(RoundState.Results, TownStage.AmusementPark), Is.EqualTo(MusicTrack.Results));
            Assert.That(TankTownMusic.TrackFor(RoundState.Starting, TownStage.Town), Is.EqualTo(MusicTrack.None), "The countdown stays quiet");
            Assert.That(TankTownMusic.TrackFor(RoundState.Restarting, TownStage.Town), Is.EqualTo(MusicTrack.None));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MusicFollowsTitlePlayPauseAndResults()
        {
            Settle(2);
            Assert.That(game.Music.Current, Is.EqualTo(MusicTrack.Title));
            Assert.That(game.Music.Source.clip, Is.EqualTo(game.Music.Clip(MusicTrack.Title)));
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.Title)).Within(.001f));
            Assert.That(game.Music.Source.loop, Is.True);

            game.StartOrRestart(); Settle(2);
            Assert.That(game.State, Is.EqualTo(RoundState.Playing));
            Assert.That(game.Music.Current, Is.EqualTo(MusicTrack.City));
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.City)).Within(.001f));

            game.TogglePause(); Settle(2);
            Assert.That(game.Music.Current, Is.EqualTo(MusicTrack.City), "Pausing keeps the round's track");
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.City) * TankTownMusic.PausedShare).Within(.001f));
            yield return new WaitForSecondsRealtime(.2f);
            game.TogglePause(); Settle(2);
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.City)).Within(.001f));

            game.AdvanceTime(100000); Settle(.5f);
            Assert.That(game.State, Is.EqualTo(RoundState.Results));
            Assert.That(game.Music.Current, Is.EqualTo(MusicTrack.Results));
            Assert.That(game.Music.Source.volume, Is.Zero, "The results jingle waits for the time-up gong");
            Settle(TankTownMusic.ResultsDelay + 1.5f);
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.Results)).Within(.001f));
            Assert.That(game.Cues.PlayedCount(TownCue.TimeUp), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MenuSoundsPlayWhilePausedButRoundSoundsWait()
        {
            game.StartOrRestart();
            game.TogglePause();
            Assert.That(game.Cues.PlayedCount(TownCue.PauseOpen), Is.EqualTo(1));
            game.Cues.Play(TownCue.Move);
            game.Cues.Play(TownCue.Pickup);
            Assert.That(game.Cues.PlayedCount(TownCue.Move), Is.EqualTo(1), "Menu sounds play in the pause menu");
            Assert.That(game.Cues.PlayedCount(TownCue.Pickup), Is.Zero, "Round sounds stay silent while paused");
            yield return new WaitForSecondsRealtime(.2f);
            // Resuming from a card already sounded its confirm; the close sound must not double it.
            game.Cues.Play(TownCue.Confirm); game.TogglePause();
            Assert.That(game.Cues.PlayedCount(TownCue.PauseClose), Is.Zero);
            game.TogglePause();
            yield return new WaitForSecondsRealtime(.2f);
            game.TogglePause();
            Assert.That(game.Cues.PlayedCount(TownCue.PauseClose), Is.EqualTo(1), "Esc alone sounds the close");
            game.Cues.Play(TownCue.Pickup);
            Assert.That(game.Cues.PlayedCount(TownCue.Pickup), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ChainsSoundAtGrowingStepsAndBuildingsSoundWhenTheyCollapse()
        {
            game.StartOrRestart();
            foreach (var explosive in game.World.Explosives) explosive.gameObject.SetActive(false);
            Vector3 empty = new Vector3(0, 90, 0);
            game.ChainBlast(empty, .1f, 2);
            Assert.That(game.Cues.PlayedCount(TownCue.Chain), Is.Zero);
            game.ChainBlast(empty, .1f, 3);
            Assert.That(game.Cues.PlayedCount(TownCue.Chain), Is.EqualTo(1));
            game.ChainBlast(empty, .1f, 4);
            Assert.That(game.Cues.PlayedCount(TownCue.Chain), Is.EqualTo(1), "Only new steps sound");
            game.ChainBlast(empty, .1f, 12);
            Assert.That(game.Cues.PlayedCount(TownCue.Chain), Is.EqualTo(2), "A jump past several steps sounds once");

            game.Sound.Collapse(Vector3.zero, true);
            game.Sound.Collapse(Vector3.zero, false);
            Assert.That(game.Sound.PlayedCount(TownSound.Collapse), Is.EqualTo(1), "Buildings falling together share one sound");
            Assert.That(game.Sound.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(TankTownAudio.VoiceLimit));
            yield return null;
        }
    }
}
