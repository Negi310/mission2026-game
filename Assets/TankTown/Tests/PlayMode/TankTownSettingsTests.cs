using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TankTown.Tests
{
    // タイトルの「せってい」：BGM と SE の大きさの調整、操作、保存を確かめる。
    public sealed class TankTownSettingsTests
    {
        private const string StorageKey = "TankTown.Tests.Volume";
        private TankTownGame game;
        private bool previousIntro, previousSaving;
        private string previousStorage;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousIntro = TankTownGame.SkipIntroForTests; previousSaving = TankTownGame.DisableRecordSavingForTests;
            previousStorage = TankTownGame.VolumeStorageOverrideForTests;
            TankTownGame.SkipIntroForTests = true; TankTownGame.DisableRecordSavingForTests = true;
            yield return Load();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            PlayerPrefs.DeleteKey(StorageKey + ".Music"); PlayerPrefs.DeleteKey(StorageKey + ".Sound"); PlayerPrefs.Save();
            TankTownGame.SkipIntroForTests = previousIntro; TankTownGame.DisableRecordSavingForTests = previousSaving;
            TankTownGame.VolumeStorageOverrideForTests = previousStorage;
            yield return null;
        }

        private IEnumerator Load()
        {
            SceneManager.LoadScene("TankTown"); yield return null;
            game = Object.FindFirstObjectByType<TankTownGame>();
            game.Input.useHardware = true; game.Input.SetWheel(0); yield return null;
        }

        private TankTownSettingsScreen View => game.GetComponent<TankTownHUD>().TitleView.Settings;

        // ハンドルを1回だけ切って戻す。設定の画面は毎フレーム自分でハンドルを読む。
        private IEnumerator Turn(float direction)
        {
            game.Input.SetWheel(direction); yield return null;
            game.Input.SetWheel(0); yield return null;
        }

        private void Settle(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f) game.Music.Step(.05f);
        }

        private static Button Find(string name) => GameObject.Find(name).GetComponent<Button>();

        [Test]
        public void LevelsStepEvenlyFromSilenceToTheTunedMix()
        {
            Assert.That(TankTownVolume.Gain(TankTownVolume.Steps), Is.EqualTo(1).Within(1e-6f), "The top level keeps the tuned mix");
            Assert.That(TankTownVolume.Gain(0), Is.Zero);
            Assert.That(TankTownVolume.Gain(-3), Is.Zero); Assert.That(TankTownVolume.Gain(14), Is.EqualTo(1).Within(1e-6f));
            for (int level = 2; level <= TankTownVolume.Steps; level++)
            {
                float decibels = 20 * Mathf.Log10(TankTownVolume.Gain(level) / TankTownVolume.Gain(level - 1));
                Assert.That(decibels, Is.EqualTo(2.5f).Within(.01f), "Each step is the same loudness change");
            }
            var volume = new TankTownVolume(null);
            Assert.That(volume.Music, Is.EqualTo(TankTownVolume.Steps)); Assert.That(volume.Sound, Is.EqualTo(TankTownVolume.Steps));
            Assert.That(volume.SetMusic(12), Is.False, "Turning past the top changes nothing");
            Assert.That(volume.SetSound(-1), Is.True); Assert.That(volume.Sound, Is.Zero);
            Assert.That(volume.SetSound(-1), Is.False);
        }

        [UnityTest]
        public IEnumerator SettingsIsTheLastTitleCardAndOpensReadably()
        {
            var cards = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(b => b.name.StartsWith("Carousel card") && b.GetComponentInChildren<Text>().text == "せってい").ToArray();
            Assert.That(cards, Is.Not.Empty, "The title carousel has a settings card");
            // カードは6枚を3周ぶん並べている。「せってい」は、あそびかたの次の最後の1枚。
            Assert.That(cards.All(c => int.Parse(c.name.Substring("Carousel card ".Length)) % 6 == 5), Is.True);
            // 1回目のクリックでカードを中央へ寄せ、2回目で決める。
            cards[0].onClick.Invoke(); yield return null;
            cards[0].onClick.Invoke(); yield return null;
            Assert.That(game.SettingsOpen, Is.True);
            Assert.That(GameObject.Find("Title screen"), Is.Null, "The cards hide behind the settings");
            var board = GameObject.Find("Settings card"); Assert.That(board, Is.Not.Null);
            Assert.That(View.Focus, Is.EqualTo(TankTownSettingsScreen.MusicRow));
            Canvas.ForceUpdateCanvases();
            foreach (var text in board.GetComponentsInChildren<Text>())
            {
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1), text.name);
                Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1), text.name);
            }
            Assert.That(GameObject.Find("Settings value BGM").GetComponent<Text>().text, Is.EqualTo("10"));
            game.ToggleHowTo(); Assert.That(game.HowToOpen, Is.False, "How to never opens on top of the settings");
            game.TogglePause(); yield return null;
            Assert.That(game.SettingsOpen, Is.False, "Escape closes the settings");
            Assert.That(game.State, Is.EqualTo(RoundState.Ready));
            Assert.That(GameObject.Find("Title screen"), Is.Not.Null);
            game.ToggleHowTo(); game.ToggleSettings();
            Assert.That(game.SettingsOpen, Is.False, "The settings never open on top of how to");
        }

        [UnityTest]
        public IEnumerator WheelChangesLevelsAndTheButtonWalksToClose()
        {
            game.ToggleSettings(); yield return null;
            int moves = game.Cues.PlayedCount(TownCue.Move);
            yield return Turn(-1); yield return Turn(-1);
            Assert.That(game.Volume.Music, Is.EqualTo(8));
            Assert.That(game.Cues.PlayedCount(TownCue.Move), Is.EqualTo(moves), "The music itself is the preview for BGM");
            Assert.That(GameObject.Find("Settings value BGM").GetComponent<Text>().text, Is.EqualTo("8"));
            Settle(3);
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.Title) * TankTownVolume.Gain(8)).Within(.001f));

            // 押しっぱなしは、カードの並びと同じ間隔でくり返す。
            game.Input.SetWheel(1);
            float until = Time.realtimeSinceStartup + game.Settings.MenuHoldDelay + game.Settings.MenuRepeatInterval * .5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            game.Input.SetWheel(0); yield return null;
            Assert.That(game.Volume.Music, Is.EqualTo(10), "Holding repeats after the hold delay");

            game.Input.PulsePad(0); yield return null;
            Assert.That(View.Focus, Is.EqualTo(TankTownSettingsScreen.SoundRow));
            moves = game.Cues.PlayedCount(TownCue.Move);
            yield return Turn(-1); yield return Turn(-1); yield return Turn(-1);
            Assert.That(game.Volume.Sound, Is.EqualTo(7));
            Assert.That(game.Cues.PlayedCount(TownCue.Move), Is.EqualTo(moves + 3), "Each SE step plays a preview");

            game.Input.PulsePad(0); yield return null;
            Assert.That(View.Focus, Is.EqualTo(TankTownSettingsScreen.CloseRow));
            yield return Turn(1);
            Assert.That(game.Volume.Sound, Is.EqualTo(7)); Assert.That(game.Volume.Music, Is.EqualTo(10));
            // 一時停止の「つづける」と同じく、直前のメニュー音から0.12秒以内の閉じる音は重ねないので、人の操作の間隔をあける。
            yield return new WaitForSecondsRealtime(.2f);
            int closes = game.Cues.PlayedCount(TownCue.PauseClose);
            game.Input.PulsePad(0); yield return null;
            Assert.That(game.SettingsOpen, Is.False);
            Assert.That(game.Cues.PlayedCount(TownCue.PauseClose), Is.EqualTo(closes + 1));
            Assert.That(game.State, Is.EqualTo(RoundState.Ready), "Closing the settings never starts a round");

            // プレイ中の爆発音にも SE の大きさが掛かる。
            game.StartOrRestart(); yield return null;
            Assert.That(game.State, Is.EqualTo(RoundState.Playing));
            game.Sound.Cannon();
            var cannon = game.Sound.GetComponentsInChildren<AudioSource>()[0];
            Assert.That(cannon.volume, Is.EqualTo(.6f * TankTownVolume.Gain(7)).Within(.001f));
        }

        [UnityTest]
        public IEnumerator MouseSetsLevelsAndLevelsAreSavedForTheNextLaunch()
        {
            TankTownGame.VolumeStorageOverrideForTests = StorageKey;
            PlayerPrefs.DeleteKey(StorageKey + ".Music"); PlayerPrefs.DeleteKey(StorageKey + ".Sound");
            yield return Load();
            Assert.That(game.Volume.Music, Is.EqualTo(10)); Assert.That(game.Volume.Sound, Is.EqualTo(10));
            game.ToggleSettings(); yield return null;
            Find("Settings level SE 4").onClick.Invoke();
            Assert.That(View.Focus, Is.EqualTo(TankTownSettingsScreen.SoundRow), "Clicking a bar selects its row");
            Assert.That(game.Volume.Sound, Is.EqualTo(4));
            Find("Settings lower BGM").onClick.Invoke(); Find("Settings lower BGM").onClick.Invoke();
            Assert.That(View.Focus, Is.EqualTo(TankTownSettingsScreen.MusicRow));
            Assert.That(game.Volume.Music, Is.EqualTo(8));
            Find("Settings level BGM 3").onClick.Invoke();
            Find("Settings raise BGM").onClick.Invoke();
            Assert.That(game.Volume.Music, Is.EqualTo(4));
            Find("Settings close button").onClick.Invoke(); yield return null;
            Assert.That(game.SettingsOpen, Is.False);

            yield return Load();
            Assert.That(game.Volume.Music, Is.EqualTo(4), "The next launch keeps the BGM level");
            Assert.That(game.Volume.Sound, Is.EqualTo(4), "The next launch keeps the SE level");
            Settle(3);
            Assert.That(game.Music.Source.volume, Is.EqualTo(TankTownMusic.Volume(MusicTrack.Title) * TankTownVolume.Gain(4)).Within(.001f));
        }
    }
}
