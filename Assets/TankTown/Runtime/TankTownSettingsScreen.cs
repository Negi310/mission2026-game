using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TankTown
{
    // タイトルの「せってい」。BGM と効果音（SE）の大きさを0〜10段階で変える。
    // ハンドルとボタンだけで操作できるよう、ハンドルで大きさを変え、ボタンで次の行へ進み、
    // 「もどる」の行でボタンを押すと閉じる。キーボードの上下・左右とマウスでも操作できる。
    internal sealed class TankTownSettingsScreen
    {
        internal const int MusicRow = 0, SoundRow = 1, CloseRow = 2;
        private static readonly Color MusicColor = new Color(.06f, .6f, .96f);
        private static readonly Color SoundColor = TankTownResultArt.Pink;
        private static readonly Color Off = new Color(.8f, .83f, .9f);
        private readonly TankTownGame game;
        private readonly TankTownMenuLayout menu;
        private readonly Image[] frames = new Image[3];
        private readonly Image[][] bars = new Image[2][];
        private readonly Text[] values = new Text[2];
        private readonly TankTownResultArt closeArt;
        private bool armed;
        private float repeatAt;
        private int openedFrame = -1;
        internal GameObject Root => menu.Root;
        internal int Focus { get; private set; }
        internal Button Close { get; }

        internal TankTownSettingsScreen(TankTownGame owner, Transform parent, Font font, ToyHudStyle style)
        {
            game = owner;
            menu = new TankTownMenuLayout("Settings overlay", parent, font, style, new Color(.08f, .35f, .7f, .96f));
            var screen = menu.Panel(menu.Layout, "Settings screen", Vector2.zero, new Vector2(1440, 900), Color.clear);
            screen.GetComponent<Image>().raycastTarget = true;
            Artwork(screen.transform, "Settings rays", Vector2.zero, new Vector2(1440, 900), ResultArtKind.Party);
            // あそびかたと同じ大きさの板にして、タイトルから開いたときの見た目をそろえる。
            var board = menu.Panel(screen.transform, "Settings card", new Vector2(64, -64), new Vector2(1312, 772), Color.clear);
            Artwork(board.transform, "Settings colorful board", Vector2.zero, new Vector2(1312, 772), ResultArtKind.Guide);
            menu.Label(board.transform, "Settings heading", "せってい", new Vector2(58, -32), new Vector2(710, 72), 46, Color.white);
            menu.Label(board.transform, "Settings subtitle", "BGMとSEの大きさを変えられます", new Vector2(62, -105), new Vector2(700, 32), 21, Color.white);
            Row(board.transform, MusicRow, "BGM", "きょく", new Vector2(54, -176), MusicColor);
            Row(board.transform, SoundRow, "SE", "こうかおん", new Vector2(54, -360), SoundColor);
            menu.Label(board.transform, "Settings hint", "ハンドルで大きさを変えて、● ボタンで次へ", new Vector2(54, -548), new Vector2(1204, 40), 25, TankTownResultArt.Ink).alignment = TextAnchor.MiddleCenter;
            menu.Label(board.transform, "Settings keyboard hint", "キーボード：← → で大きさ、↑ ↓ で行をえらぶ、Esc でもどる", new Vector2(54, -596), new Vector2(1204, 32), 19, TankTownResultArt.Purple).alignment = TextAnchor.MiddleCenter;
            // 「もどる」も、行と同じ黄緑の縁で選んでいることを示す（クリーム色の板の上では、白い輪だけだと見えにくい）。
            frames[CloseRow] = FocusFrame(board.transform, "Settings focus close", new Vector2(54, -666), new Vector2(1204, 78));
            Close = TankTownCardCarousel.CreateAction(menu, board.transform, "Settings close button", "もどる", new Vector2(54, -666), new Vector2(1204, 78), TankTownResultArt.Pink, game.ToggleSettings, MenuIcon.Back);
            closeArt = (TankTownResultArt)Close.targetGraphic;
            Root.SetActive(false);
        }

        // 開いたら BGM の行から始める。ハンドルを回したまま開いたときは、一度まっすぐに戻すまで大きさを変えない。
        internal void Open()
        {
            Focus = MusicRow; armed = false; repeatAt = 0; openedFrame = Time.frameCount;
            Refresh(Time.unscaledTime);
        }

        internal bool Confirm()
        {
            // 「せってい」を決めた同じ押し込みで、行を進めない。
            if (Time.frameCount == openedFrame) return true;
            if (Focus == CloseRow) game.ToggleSettings();
            else SetFocus(Focus + 1);
            return true;
        }

        internal void Tick(float dt) => Tick(dt, Time.unscaledTime);

        internal void Tick(float dt, float now)
        {
            menu.Fit();
            // カードの並びと同じしきい値・長押しの間隔で、ハンドルを1段階ずつ読む。
            float steering = game.Input.Steering;
            if (game.Input.GetComponent<TankControlTuningPanel>()?.Visible == true || game.Input.GetComponent<MicrobitDiagnosticsPanel>()?.Visible == true) steering = 0;
            var settings = game.Settings;
            if (Mathf.Abs(steering) <= settings.MenuNeutralThreshold) { armed = true; repeatAt = 0; }
            if (armed && Mathf.Abs(steering) > settings.MenuSteeringThreshold && now >= repeatAt)
            {
                Change(Focus, steering < 0 ? -1 : 1);
                repeatAt = now + (repeatAt == 0 ? settings.MenuHoldDelay : settings.MenuRepeatInterval);
            }
            var keys = Keyboard.current;
            if (keys != null && Time.frameCount != openedFrame)
            {
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) SetFocus(Focus - 1);
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) SetFocus(Focus + 1);
            }
            Refresh(now);
        }

        internal void SetFocus(int row)
        {
            row = Mathf.Clamp(row, MusicRow, CloseRow);
            if (row == Focus) return;
            Focus = row; game.Cues.Play(TownCue.Move);
            Refresh(Time.unscaledTime);
        }

        internal void Change(int row, int delta) => Set(row, Level(row) + delta);

        // BGM は流れているタイトルの曲で、SE は変えるたびに鳴らすカーソルの音で、大きさを確かめられる。
        internal void Set(int row, int level)
        {
            if (row == MusicRow) game.Volume.SetMusic(level);
            else if (row == SoundRow && game.Volume.SetSound(level)) game.Cues.Play(TownCue.Move);
            Refresh(Time.unscaledTime);
        }

        private int Level(int row) => row == MusicRow ? game.Volume.Music : row == SoundRow ? game.Volume.Sound : 0;

        private void Refresh(float now)
        {
            for (int row = MusicRow; row <= CloseRow; row++) frames[row].enabled = row == Focus;
            for (int row = MusicRow; row <= SoundRow; row++)
            {
                int level = Level(row);
                var accent = row == MusicRow ? MusicColor : SoundColor;
                for (int i = 0; i < bars[row].Length; i++) bars[row][i].color = i < level ? accent : Off;
                values[row].text = level.ToString();
            }
            // 「もどる」には、カードの並びの中央のカードと同じ輪と光も付ける。
            bool close = Focus == CloseRow;
            closeArt.SetMotion(close ? 1 : 0, close ? now : -1);
        }

        private void Row(Transform parent, int row, string title, string detail, Vector2 point, Color accent)
        {
            var size = new Vector2(1204, 160);
            frames[row] = FocusFrame(parent, "Settings focus " + title, point, size);
            var panel = menu.Panel(parent, "Settings row " + title, point, size, Color.Lerp(accent, Color.white, .86f));
            var surface = panel.GetComponent<Image>(); surface.raycastTarget = true;
            Clickable(panel, surface, () => SetFocus(row));
            menu.Label(panel.transform, "Settings title " + title, title, new Vector2(36, -20), new Vector2(230, 72), 46, TankTownResultArt.Ink);
            menu.Label(panel.transform, "Settings detail " + title, detail, new Vector2(38, -96), new Vector2(230, 34), 21, TankTownResultArt.Purple);
            Arrow(panel.transform, "Settings lower " + title, new Vector2(292, -36), MenuIcon.Left, () => { SetFocus(row); Change(row, -1); });
            bars[row] = new Image[TankTownVolume.Steps];
            for (int i = 0; i < TankTownVolume.Steps; i++)
            {
                // 右ほど背の高い棒にして、音量の目盛りとひと目で分かるようにする。下の端はそろえる。
                float height = 40 + i * 8;
                int level = i + 1;
                var segment = menu.Panel(panel.transform, "Settings level " + title + " " + level, new Vector2(400 + i * 59, -132 + height), new Vector2(50, height), Off);
                var bar = segment.GetComponent<Image>(); bar.raycastTarget = true;
                Clickable(segment, bar, () => { SetFocus(row); Set(row, level); });
                bars[row][i] = bar;
            }
            Arrow(panel.transform, "Settings raise " + title, new Vector2(1000, -36), MenuIcon.Right, () => { SetFocus(row); Change(row, 1); });
            values[row] = menu.Label(panel.transform, "Settings value " + title, "", new Vector2(1094, -44), new Vector2(90, 72), 46, TankTownResultArt.Ink);
            values[row].alignment = TextAnchor.MiddleCenter;
        }

        // 選んでいる行は、黄緑の太い縁で囲む。行より先に作って、行の後ろに敷く。
        private Image FocusFrame(Transform parent, string name, Vector2 point, Vector2 size)
            => menu.Panel(parent, name, point + new Vector2(-10, 10), size + new Vector2(20, 20), TankTownMenuLayout.Lime).GetComponent<Image>();

        private void Arrow(Transform parent, string name, Vector2 point, MenuIcon direction, Action action)
        {
            var panel = menu.Panel(parent, name, point, new Vector2(84, 88), Color.clear);
            panel.GetComponent<Image>().raycastTarget = true;
            var surface = new GameObject("Arrow surface", typeof(RectTransform), typeof(TankTownResultArt));
            surface.transform.SetParent(panel.transform, false);
            ((RectTransform)surface.transform).sizeDelta = new Vector2(84, 88);
            var graphic = surface.GetComponent<TankTownResultArt>(); graphic.Initialize(ResultArtKind.MenuArrow, Color.white); graphic.SetIcon(direction);
            var button = panel.AddComponent<Button>(); button.targetGraphic = graphic;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors; colors.highlightedColor = new Color(1, 1, .85f); colors.pressedColor = new Color(.75f, .85f, .9f); button.colors = colors;
            button.onClick.AddListener(() => { action(); ClearPointerFocus(); });
            panel.AddComponent<TankTownMenuHover>().Initialize(button, (RectTransform)surface.transform);
        }

        private static void Clickable(GameObject item, Graphic target, Action action)
        {
            var button = item.AddComponent<Button>(); button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { action(); ClearPointerFocus(); });
        }

        // クリックしたボタンが選択されたままだと、Enter やスペースでもう一度押されてしまう。
        private static void ClearPointerFocus() { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); }

        private static void Artwork(Transform parent, string name, Vector2 point, Vector2 size, ResultArtKind kind)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(TankTownResultArt)); item.transform.SetParent(parent, false);
            var rect = (RectTransform)item.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = point; rect.sizeDelta = size;
            item.GetComponent<TankTownResultArt>().Initialize(kind, TankTownResultArt.Pink);
        }
    }
}
