#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace TankTown
{
    // Checks the real window, not an offscreen capture: logs the screen size the player actually got
    // and saves the backbuffer of the title, play and pause screens as players see them.
    public sealed class TankTownScreenFitSmoke : MonoBehaviour
    {
        private const string Flag = "--screen-fit-smoke";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Flag) < 0) return;
            TankTownGame.SkipIntroForTests = true; TankTownGame.DisableRecordSavingForTests = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        { if (Array.IndexOf(Environment.GetCommandLineArgs(), Flag) >= 0) new GameObject("Screen fit check").AddComponent<TankTownScreenFitSmoke>(); }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            string folder = Path.Combine(Application.dataPath, "..", "Captures"); Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(2);
            var game = FindFirstObjectByType<TankTownGame>();
            var monitor = Screen.mainWindowDisplayInfo;
            var hud = GameObject.Find("Tank Town HUD");
            var area = hud != null ? ((RectTransform)hud.transform).rect.size : Vector2.zero;
            Debug.Log($"SCREEN FIT: size={Screen.width}x{Screen.height}, mode={Screen.fullScreenMode}, monitor={monitor.width}x{monitor.height}, " +
                      $"system={Display.main.systemWidth}x{Display.main.systemHeight}, rendering={Display.main.renderingWidth}x{Display.main.renderingHeight}, " +
                      $"current={Screen.currentResolution.width}x{Screen.currentResolution.height}, dpi={Screen.dpi:0}, canvas={area.x:0}x{area.y:0}");
            yield return Shot(folder, "screen-title");
            game.StartOrRestart(); yield return new WaitForSecondsRealtime(4.5f);
            yield return Shot(folder, "screen-play");
            game.TogglePause(); yield return new WaitForSecondsRealtime(.6f);
            yield return Shot(folder, "screen-pause");
            Debug.Log("SCREEN FIT SMOKE COMPLETE"); Application.Quit(0);
        }

        private static IEnumerator Shot(string folder, string name)
        {
            yield return new WaitForEndOfFrame();
            var pixels = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            Debug.Log($"SCREEN FIT CAPTURE: {name} {pixels.width}x{pixels.height}");
            Destroy(pixels);
        }
    }
}
#endif
