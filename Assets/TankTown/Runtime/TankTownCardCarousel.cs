using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TankTown
{
    // Every menu uses the same steering thresholds, motion and confirm behaviour.
    internal sealed class TankTownCardCarousel
    {
        internal sealed class Choice
        {
            internal string Title, Detail, Badge;
            internal Color Color;
            internal Action Select;
            internal MenuIcon Icon;
            internal Choice(string title, string detail, string badge, Color color, Action select, MenuIcon icon = MenuIcon.None)
            { Title = title; Detail = detail; Badge = badge; Color = color; Select = select; Icon = icon; }
        }
        private readonly TankTownGame game;
        private readonly TankTownMenuLayout menu;
        private readonly List<Choice> choices = new List<Choice>();
        private readonly List<RectTransform> cards = new List<RectTransform>();
        private readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        private readonly List<TankTownResultArt> arts = new List<TankTownResultArt>();
        private readonly List<Image> dots = new List<Image>();
        private readonly TankTownSettings navigationSettings;
        private readonly Text heading, subtitle, counter;
        private int target, confirmedFrame = -1;
        private float position, repeatAt;
        private bool armed;
        private readonly bool actionsOnly;
        internal int Selected => Mod(target);
        internal bool ConfirmEnabled { get; set; } = true;
        internal GameObject Root => menu.Root;
        internal static Color Ink => new Color(.09f, .13f, .25f);
        internal static Color Pink => new Color(1, .25f, .48f);
        internal TankTownCardCarousel(TankTownGame owner, Transform canvas, Font font, ToyHudStyle style, string name, TankTownSettings navigationSettings = null)
        {
            game = owner;
            // F7 tuning and saved preferences update this runtime settings instance.
            this.navigationSettings = navigationSettings != null ? navigationSettings : owner.Settings;
            actionsOnly = name.EndsWith("actions", StringComparison.Ordinal);
            menu = new TankTownMenuLayout(name, canvas, font, style, actionsOnly ? Color.clear : new Color(.05f, .18f, .35f, name == "Title screen" ? .14f : .7f));
            if (name == "Title screen" || name == "Pause screen")
            {
                var party = new GameObject("Menu colorful accents", typeof(RectTransform), typeof(TankTownResultArt));
                party.transform.SetParent(menu.Layout, false);
                var rect = (RectTransform)party.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.sizeDelta = new Vector2(1440, 900);
                party.GetComponent<TankTownResultArt>().Initialize(ResultArtKind.TitleDecor, Pink);
                party.GetComponent<TankTownResultArt>().raycastTarget = false;
            }
            heading = menu.Label(menu.Layout, name + " heading", "", new Vector2(120, -55), new Vector2(1200, 125), 70, Color.white);
            heading.alignment = TextAnchor.MiddleCenter;
            heading.fontSize = name == "Pause screen" ? 72 : 92;
            var outline = heading.gameObject.AddComponent<Outline>(); outline.effectColor = Ink; outline.effectDistance = new Vector2(4,-4);
            var shadow = heading.gameObject.AddComponent<Shadow>(); shadow.effectColor = Pink; shadow.effectDistance = new Vector2(0,-9);
            subtitle = menu.Label(menu.Layout, name + " subtitle", "", new Vector2(160, -182), new Vector2(1120, 74), 28, Color.white);
            subtitle.alignment = TextAnchor.MiddleCenter;
            counter = menu.Label(menu.Layout, name + " page", "", new Vector2(590, -768), new Vector2(260, 40), 22, Color.white);
            counter.alignment = TextAnchor.MiddleCenter;
            heading.gameObject.SetActive(!actionsOnly); subtitle.gameObject.SetActive(!actionsOnly);
            counter.gameObject.SetActive(false);
            // Round toy arrows, level with the centre of the cards.
            float arrowTop = (actionsOnly ? -670 : -685) + 46;
            var previous = CreateArrow(menu, name + " previous", new Vector2(28, arrowTop), MenuIcon.Left, () => {Move(-1); ClearPointerFocus();});
            var next = CreateArrow(menu, name + " next", new Vector2(1440 - 28 - 84, arrowTop), MenuIcon.Right, () => {Move(1); ClearPointerFocus();});
            previous.navigation = next.navigation = new Navigation { mode = Navigation.Mode.None };
        }
        private int Mod(int value) => choices.Count == 0 ? 0 : (value % choices.Count + choices.Count) % choices.Count;
        private static void ClearPointerFocus() { if(EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); }
        internal void SetHeadingFont(Font font) { heading.font = font; }
        internal void Set(string title, string detail, Choice[] items, int selected = 0)
        {
            foreach (var card in cards) UnityEngine.Object.Destroy(card.gameObject);
            foreach (var dot in dots) UnityEngine.Object.Destroy(dot.gameObject);
            dots.Clear();
            choices.Clear(); cards.Clear(); groups.Clear(); arts.Clear(); choices.AddRange(items);
            target = selected + items.Length; position = target; armed = false; repeatAt = 0;
            heading.text = title; subtitle.text = detail;
            heading.gameObject.SetActive(!actionsOnly && !string.IsNullOrEmpty(title));
            subtitle.gameObject.SetActive(!actionsOnly && !string.IsNullOrEmpty(detail));
            for (int i = 0; i < items.Length * 3; i++)
            {
                int index = i % items.Length; var item = items[index];
                var button = CreateAction(menu, menu.Layout, "Carousel card " + i, item.Title, Vector2.zero, new Vector2(460,108), item.Color, null, item.Icon);
                var panel = button.gameObject;
                var rect = (RectTransform)panel.transform; rect.pivot = Vector2.one * .5f;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => { if (Selected == index) Confirm(); else { int delta = index - Selected; if (delta > items.Length / 2) delta -= items.Length; if (delta < -items.Length / 2) delta += items.Length; target += delta; game.Cues.Play(TownCue.Move); } });
                cards.Add(rect); groups.Add(panel.AddComponent<CanvasGroup>()); arts.Add((TankTownResultArt)button.targetGraphic); arts[arts.Count - 1].Dimmable = true;
            }
            for (int i = 0; i < items.Length; i++)
            {
                var dot = menu.Panel(menu.Layout, "Menu position " + i, Vector2.zero, new Vector2(12, 12), Color.white).GetComponent<Image>();
                // A finer slice keeps the small pill round.
                dot.pixelsPerUnitMultiplier = 3;
                dots.Add(dot);
            }
            Tick(0);
        }
        internal static Button CreateAction(TankTownMenuLayout layout, Transform parent, string name, string label, Vector2 point, Vector2 size, Color tint, Action action, MenuIcon icon = MenuIcon.None)
        {
            var panel = layout.Panel(parent, name, point, size, Color.clear);
            panel.GetComponent<Image>().raycastTarget = true;
            var surface = new GameObject("Action surface", typeof(RectTransform), typeof(TankTownResultArt));
            surface.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)surface.transform; rect.sizeDelta = size;
            var graphic = surface.GetComponent<TankTownResultArt>(); graphic.Initialize(ResultArtKind.MenuAction, tint); graphic.SetIcon(icon);
            // The picture badge sits at the left of the face; the caption fills the rest.
            float left = icon == MenuIcon.None ? 24 : size.y * .95f;
            var text = layout.Label(panel.transform, "Action label", label, new Vector2(left, -2), new Vector2(size.x - left - 30, size.y * .9f - 6), size.y > 90 ? 40 : 29, Color.white);
            text.alignment = TextAnchor.MiddleCenter;
            var depth = text.gameObject.AddComponent<Shadow>(); depth.effectColor = new Color(.04f, .05f, .16f, .5f); depth.effectDistance = new Vector2(0, -3);
            var button = panel.AddComponent<Button>(); button.targetGraphic = graphic;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(ClearPointerFocus);
            if(action != null) button.onClick.AddListener(() => action());
            return button;
        }
        private static Button CreateArrow(TankTownMenuLayout layout, string name, Vector2 point, MenuIcon direction, Action action)
        {
            var panel = layout.Panel(layout.Layout, name, point, new Vector2(84, 88), Color.clear);
            panel.GetComponent<Image>().raycastTarget = true;
            var surface = new GameObject("Arrow surface", typeof(RectTransform), typeof(TankTownResultArt));
            surface.transform.SetParent(panel.transform, false);
            ((RectTransform)surface.transform).sizeDelta = new Vector2(84, 88);
            var graphic = surface.GetComponent<TankTownResultArt>(); graphic.Initialize(ResultArtKind.MenuArrow, Color.white); graphic.SetIcon(direction);
            var button = panel.AddComponent<Button>(); button.targetGraphic = graphic;
            var colors = button.colors; colors.highlightedColor = new Color(1, 1, .85f); colors.pressedColor = new Color(.75f, .85f, .9f); button.colors = colors;
            button.onClick.AddListener(() => action());
            panel.AddComponent<TankTownMenuHover>().Initialize(button, (RectTransform)surface.transform);
            return button;
        }
        internal void Caption(string title, string detail) { heading.text = title; subtitle.text = detail; }
        internal bool Confirm()
        {
            if (!ConfirmEnabled || choices.Count == 0 || confirmedFrame == Time.frameCount) return true;
            confirmedFrame = Time.frameCount; game.Cues.Play(TownCue.Confirm); choices[Selected].Select?.Invoke(); return true;
        }
        internal void Move(int direction) { target += direction; game.Cues.Play(TownCue.Move); }
        internal void Tick(float dt)
            => Tick(dt, Time.unscaledTime);

        internal void Tick(float dt, float now)
        {
            menu.Fit();
            float steering = game.Input.Steering;
            if (game.Input.GetComponent<TankControlTuningPanel>()?.Visible == true || game.Input.GetComponent<MicrobitDiagnosticsPanel>()?.Visible == true) steering = 0;
            if (Mathf.Abs(steering) <= navigationSettings.MenuNeutralThreshold) { armed = true; repeatAt = 0; }
            if (armed && Mathf.Abs(steering) > navigationSettings.MenuSteeringThreshold && now >= repeatAt)
            { Move(steering < 0 ? -1 : 1); repeatAt = now + (repeatAt == 0 ? navigationSettings.MenuHoldDelay : navigationSettings.MenuRepeatInterval); }
            position = Mathf.Lerp(position, target, 1 - Mathf.Exp(-13 * dt));
            counter.text = (Selected + 1) + "  /  " + choices.Count;
            for (int i = 0; i < cards.Count; i++)
            {
                float delta = Mathf.Repeat(i - position + cards.Count * .5f, cards.Count) - cards.Count * .5f;
                float distance = Mathf.Abs(delta);
                // Side cards sit a little apart and smaller, so the centred card's ring and glow never touch them.
                var rect = cards[i]; rect.anchoredPosition = new Vector2(720 + delta * 432, actionsOnly ? -670 : -685);
                rect.localScale = Vector3.one * Mathf.Max(.65f, 1 - distance * .26f);
                rect.localRotation = Quaternion.identity;
                groups[i].alpha = Mathf.Clamp01((2 - distance) / .65f) * Mathf.Clamp01(1 - distance * .1f) * (ConfirmEnabled ? 1 : .55f);
                groups[i].interactable = ConfirmEnabled && distance < 1.7f; groups[i].blocksRaycasts = distance < 1.7f;
                // The centred card wears its ring and shine; the others stay still and cost nothing to redraw.
                float focus = Mathf.Clamp01(1 - distance * 1.6f) * (ConfirmEnabled ? 1 : .35f);
                arts[i].SetMotion(focus, focus > 0 ? now : -1);
            }
            // Position dots: the selected one becomes a pill in its card's colour.
            float total = 0;
            for (int i = 0; i < dots.Count; i++) total += (i == Selected ? 34 : 12) + (i > 0 ? 10 : 0);
            float x = 720 - total * .5f, y = actionsOnly ? -752 : -770;
            for (int i = 0; i < dots.Count; i++)
            {
                bool on = i == Selected; float width = on ? 34 : 12, height = on ? 14 : 12;
                dots[i].rectTransform.sizeDelta = new Vector2(width, height);
                dots[i].rectTransform.anchoredPosition = new Vector2(x, y + (height - 12) * .5f);
                dots[i].rectTransform.localScale = Vector3.one;
                dots[i].color = on ? choices[i].Color : actionsOnly ? new Color(.2f, .15f, .35f, .25f) : new Color(1, 1, 1, .5f);
                x += width + 10;
            }
            if (cards.Count > 0) cards[(target % cards.Count + cards.Count) % cards.Count].SetAsLastSibling();
        }
    }
}
