using UnityEngine;
using UnityEngine.UI;
namespace TankTown
{
    internal sealed class TankTownTitleScreen
    {
        private readonly TankTownGame game;
        private readonly TankTownCardCarousel carousel;
        private readonly TankTownMenuLayout help;
        private readonly TankTownSettingsScreen settings;
        private readonly GameObject root;
        private bool settingsShown;
        public GameObject Root => root;
        internal TankTownSettingsScreen Settings => settings;
        internal TankTownCardCarousel Cards => carousel;
        internal const int SettingsCard = 5;
        public TankTownTitleScreen(TankTownGame owner, Transform canvas, Font font, Font displayFont, ToyHudStyle style)
        {
            game = owner;
            root = new GameObject("Title screen group", typeof(RectTransform)); root.transform.SetParent(canvas, false);
            var rect = (RectTransform)root.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            carousel = new TankTownCardCarousel(owner, root.transform, font, style, "Title screen");
            carousel.SetHeadingFont(displayFont);
            carousel.Set("<color=#FFD43B>TANK</color> <color=#52DCFF>RUSH!</color>", "", new[] {
                Stage("いつもの街", new Color(.02f,.7f,.92f), TownStage.Town, MenuIcon.Town),
                Stage("大きな街", new Color(.62f,.28f,.96f), TownStage.BigCity, MenuIcon.BigCity),
                Stage("お菓子の街", TankTownCardCarousel.Pink, TownStage.CandyTown, MenuIcon.Candy),
                Stage("遊園地", new Color(1,.62f,.08f), TownStage.AmusementPark, MenuIcon.Amusement),
                new TankTownCardCarousel.Choice("あそびかた", "", "", new Color(.13f,.68f,.45f), game.ToggleHowTo, MenuIcon.Help),
                new TankTownCardCarousel.Choice("せってい", "", "", new Color(.22f,.4f,.88f), game.ToggleSettings, MenuIcon.Settings)
            }, (int)game.Stage);
            help = new TankTownMenuLayout("How to overlay", root.transform, font, style, new Color(.08f,.35f,.7f,.96f));
            var tutorial = new TankTownHowToScreen(game, help, style);
            tutorial.Play.onClick.RemoveAllListeners(); tutorial.Play.onClick.AddListener(game.ToggleHowTo);
            tutorial.Play.GetComponentInChildren<Text>().text = "もどる";
            help.Root.SetActive(false);
            settings = new TankTownSettingsScreen(game, root.transform, font, style);
        }
        private TankTownCardCarousel.Choice Stage(string label, Color color, TownStage stage, MenuIcon icon)
            => new TankTownCardCarousel.Choice(label, "", "", color, () => {game.SelectStage(stage); game.StartOrRestart();}, icon);
        public bool Confirm()
        {
            if(game.HowToOpen){game.ToggleHowTo(); return true;}
            if(game.SettingsOpen) return settings.Confirm();
            bool handled = carousel.Confirm();
            // 同じ押し込みが設定の画面に届かないよう、開いたその場で準備する。
            if(game.SettingsOpen) ShowSettings();
            return handled;
        }
        private void ShowSettings(){ if(!settingsShown) settings.Open(); settingsShown = true; }
        public void Fit()
        {
            // マウスで「せってい」を押したときも、ここで開いたことに気づいて最初の行から始める。
            if(game.SettingsOpen) ShowSettings(); else settingsShown = false;
            carousel.Root.SetActive(!game.HowToOpen && !game.SettingsOpen);
            help.Root.SetActive(game.HowToOpen);
            settings.Root.SetActive(game.SettingsOpen);
            if(game.HowToOpen) help.Fit();
            else if(game.SettingsOpen) settings.Tick(Time.unscaledDeltaTime);
            else carousel.Tick(Time.unscaledDeltaTime);
        }
        public void Dispose(){Object.Destroy(help.Root); Object.Destroy(settings.Root);}
    }
}
