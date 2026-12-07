using UnityEngine;
using UnityEngine.UI;

namespace Greyvine
{
    /// <summary>
    /// Interface construite en code (uGUI) : vies, vague, score, jauge du boss, bonus actifs,
    /// messages, écran titre avec choix du personnage, et écrans de fin. Respecte la safe area (encoche).
    /// </summary>
    public class Hud : MonoBehaviour
    {
        const int MaxHearts = 6;

        Canvas canvas;
        RectTransform safeArea, bossBar, titleScreen, danger;
        Font font;
        Text levelText, scoreText, toastText, titleText, subtitleText, hintText, bossName, footerText;
        Image overlay, flash, bossFill, pauseButton;
        RectTransform pausePanel;
        Text pauseInfo;
        readonly RectTransform[] pauseItems = new RectTransform[3];
        readonly Image[] hearts = new Image[MaxHearts];
        readonly Image[] bonusBars = new Image[3];
        readonly Text[] bonusLabels = new Text[3];
        float toastTimer, flashAlpha;
        Color flashColor;
        Rect lastSafe;

        public static Hud Create()
        {
            var go = new GameObject("HUD");
            var hud = go.AddComponent<Hud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;   // on cale sur la largeur : le jeu fait 9 unités de large

            // Zone sûre (évite l'encoche et les coins arrondis des téléphones).
            safeArea = NewRect("SafeArea", transform);
            Stretch(safeArea);

            // ---- Barre du haut
            var topBar = MakeImage("TopBar", safeArea, null, new Color(0f, 0f, 0f, 0.45f));
            var tb = topBar.rectTransform;
            tb.anchorMin = new Vector2(0f, 1f);
            tb.anchorMax = new Vector2(1f, 1f);
            tb.pivot = new Vector2(0.5f, 1f);
            tb.sizeDelta = new Vector2(0f, 140f);
            tb.anchoredPosition = Vector2.zero;

            for (int i = 0; i < MaxHearts; i++)
            {
                hearts[i] = MakeImage("Heart" + i, tb, SpriteFactory.Heart, Palette.Heart);
                Place(hearts[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(170f + i * 62f, 0f), new Vector2(54f, 54f));
            }

            // bouton pause en haut à gauche (zone de toucher de 110 px, soit environ 10 mm)
            pauseButton = MakeImage("PauseButton", tb, null, new Color(0.04f, 0.05f, 0.04f, 0.5f));
            Place(pauseButton.rectTransform, new Vector2(0f, 0.5f), new Vector2(75f, 0f), new Vector2(110f, 110f));
            for (int i = -1; i <= 1; i += 2)
            {
                var bar = MakeImage("Bar", pauseButton.rectTransform, null, Palette.Ink);
                Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(i * 14f, 0f), new Vector2(14f, 46f));
            }

            levelText = MakeText("Level", safeArea, 42, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -175f), new Vector2(900f, 60f));
            scoreText = MakeText("Score", tb, 52, FontStyle.Bold, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(300f, 120f));
            scoreText.alignment = TextAnchor.MiddleRight;
            scoreText.rectTransform.pivot = new Vector2(1f, 0.5f);
            scoreText.color = Palette.Score;

            // ---- Jauge du boss
            bossBar = NewRect("BossBar", safeArea);
            Place(bossBar, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(960f, 34f));
            var bossBg = MakeImage("Bg", bossBar, null, new Color(0f, 0f, 0f, 0.55f));
            Stretch(bossBg.rectTransform);
            bossFill = MakeImage("Fill", bossBar, null, Palette.Title);
            var bf = bossFill.rectTransform;
            bf.anchorMin = new Vector2(0f, 0f);
            bf.anchorMax = new Vector2(1f, 1f);
            bf.offsetMin = new Vector2(5f, 5f);
            bf.offsetMax = new Vector2(-5f, -5f);
            bossName = MakeText("BossName", bossBar, 34, FontStyle.Bold, new Vector2(0.5f, 0f), new Vector2(0f, -32f), new Vector2(600f, 50f));
            bossName.text = Boss.Name;
            bossName.color = Palette.Ink;
            bossBar.gameObject.SetActive(false);

            // ---- Bonus actifs (en bas)
            for (int i = 0; i < 3; i++)
            {
                var type = i == 0 ? BonusType.Vitesse : i == 1 ? BonusType.MultiTir : BonusType.Bouclier;
                bonusLabels[i] = MakeText("BonusLabel", safeArea, 30, FontStyle.Bold, new Vector2(0f, 0f), new Vector2(60f + i * 220f, 95f), new Vector2(200f, 40f));
                bonusLabels[i].alignment = TextAnchor.MiddleLeft;
                bonusLabels[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                bonusLabels[i].text = GameData.BonusLabel(type);
                bonusLabels[i].color = GameData.BonusColor(type);
                bonusBars[i] = MakeImage("BonusBar", safeArea, null, GameData.BonusColor(type));
                var r = bonusBars[i].rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = new Vector2(60f + i * 220f, 60f);
                r.sizeDelta = new Vector2(180f, 16f);
            }

            toastText = MakeText("Toast", safeArea, 50, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(1000f, 80f));

            // ---- Bandeau « danger » avant le boss
            var dangerImg = MakeImage("Danger", safeArea, null, new Color(0.55f, 0.12f, 0.08f, 0.5f));
            danger = dangerImg.rectTransform;
            danger.anchorMin = new Vector2(0f, 0.5f);
            danger.anchorMax = new Vector2(1f, 0.5f);
            danger.sizeDelta = new Vector2(0f, 230f);
            danger.anchoredPosition = Vector2.zero;
            var dTitle = MakeText("DangerTitle", danger, 80, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 35f), new Vector2(1000f, 110f));
            dTitle.text = "DANGER";
            var dSub = MakeText("DangerSub", danger, 40, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(1000f, 60f));
            dSub.text = "Quelque chose arrive…";
            danger.gameObject.SetActive(false);

            // ---- Écrans (intro de niveau, mort, victoire)
            overlay = MakeImage("Overlay", transform, null, new Color(0.05f, 0.06f, 0.05f, 0.62f));
            Stretch(overlay.rectTransform);
            titleText = MakeText("Title", overlay.rectTransform, 90, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1000f, 140f));
            subtitleText = MakeText("Subtitle", overlay.rectTransform, 44, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1000f, 400f));
            subtitleText.color = new Color(0.85f, 0.83f, 0.77f);
            hintText = MakeText("Hint", overlay.rectTransform, 46, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 80f));
            hintText.color = Palette.Score;

            BuildTitleScreen();
            BuildPauseMenu();

            flash = MakeImage("Flash", transform, null, Color.clear);
            Stretch(flash.rectTransform);
        }

        void BuildTitleScreen()
        {
            // fond léger : on garde la scène 3D visible (les deux survivants sont posés sur la route)
            var bg = MakeImage("TitleScreen", transform, null, new Color(0.05f, 0.06f, 0.05f, 0.35f));
            titleScreen = bg.rectTransform;
            Stretch(titleScreen);

            var t1 = MakeText("Tagline", titleScreen, 40, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(1000f, 60f));
            t1.text = "LA NATURE A GARDÉ LES RUINES";
            t1.color = Palette.Title;
            var t2 = MakeText("Name", titleScreen, 190, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(1060f, 210f));
            t2.text = "GREYVINE";
            t2.color = Palette.Ink;
            var t3 = MakeText("Sub", titleScreen, 36, FontStyle.Normal, new Vector2(0.5f, 1f), new Vector2(0f, -455f), new Vector2(1000f, 60f));
            t3.text = "Remake mobile 3D de The Last Redemption · prototype";

            var t4 = MakeText("Choose", titleScreen, 54, FontStyle.Bold, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(1000f, 80f));
            t4.text = "Choisis ton survivant";

            for (int i = 0; i < GameData.Characters.Length; i++)
            {
                var def = GameData.Characters[i];
                // carte façon bouton de jeu mobile, avec une ombre portée
                var shadow = MakeImage("CardShadow", titleScreen, null, new Color(0f, 0f, 0f, 0.25f));
                Place(shadow.rectTransform, new Vector2(0.5f, 0f), new Vector2(i == 0 ? -250f : 250f, 282f), new Vector2(460f, 210f));
                var card = MakeImage("Card" + def.Name, titleScreen, null, def.Body);
                Place(card.rectTransform, new Vector2(0.5f, 0f), new Vector2(i == 0 ? -250f : 250f, 295f), new Vector2(460f, 210f));

                var name = MakeText("Name", card.rectTransform, 70, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(440f, 90f));
                name.text = def.Name;
                var desc = MakeText("Desc", card.rectTransform, 38, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(440f, 60f));
                desc.text = def.Description;
            }

            footerText = MakeText("Footer", titleScreen, 34, FontStyle.Normal, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1000f, 120f));
        }

        void Update()
        {
            Rect sa = Screen.safeArea;
            if (sa != lastSafe && Screen.width > 0 && Screen.height > 0)
            {
                lastSafe = sa;
                safeArea.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
                safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                var c = toastText.color;
                c.a = Mathf.Clamp01(toastTimer / 0.4f);
                toastText.color = c;
            }

            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 2.5f);
                flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
            }

            if (hintText.gameObject.activeInHierarchy)
                hintText.enabled = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;

            if (danger.gameObject.activeSelf)
            {
                var img = danger.GetComponent<Image>();
                img.color = new Color(0.55f, 0.12f, 0.08f, 0.4f + Mathf.Sin(Time.time * 12f) * 0.15f);
            }
        }

        // ------------------------------------------------------------ API
        public void SetHealth(int health, int max)
        {
            for (int i = 0; i < MaxHearts; i++)
            {
                hearts[i].gameObject.SetActive(i < max);
                hearts[i].color = i < health ? Palette.Heart : new Color(1f, 1f, 1f, 0.18f);
            }
        }

        public void SetLevelInfo(string text) => levelText.text = text;
        public void SetScore(int score) => scoreText.text = score.ToString();

        public void SetBoss(bool visible, float ratio)
        {
            bossBar.gameObject.SetActive(visible);
            if (visible) bossFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }

        public void SetDanger(bool visible) => danger.gameObject.SetActive(visible);

        /// <param name="ratios">Temps restant / durée, pour vitesse, multi-tir et bouclier.</param>
        public void SetBonuses(float speed, float multi, float shield)
        {
            float[] r = { speed, multi, shield };
            for (int i = 0; i < 3; i++)
            {
                bool on = r[i] > 0f;
                bonusBars[i].gameObject.SetActive(on);
                bonusLabels[i].gameObject.SetActive(on);
                if (on) bonusBars[i].rectTransform.sizeDelta = new Vector2(180f * Mathf.Clamp01(r[i]), 16f);
            }
        }

        void BuildPauseMenu()
        {
            var bg = MakeImage("Pause", transform, null, new Color(0.05f, 0.06f, 0.05f, 0.7f));
            pausePanel = bg.rectTransform;
            Stretch(pausePanel);
            var title = MakeText("Title", pausePanel, 130, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1000f, 160f));
            title.text = "PAUSE";
            pauseInfo = MakeText("Info", pausePanel, 40, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(1000f, 60f));

            string[] labels = { "REPRENDRE", "RECOMMENCER", "MENU PRINCIPAL" };
            for (int i = 0; i < 3; i++)
            {
                var b = MakeImage(labels[i], pausePanel, null, i == 0 ? Palette.Title : new Color(1f, 1f, 1f, 0.08f));
                Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f - i * 170f), new Vector2(620f, 140f));
                var label = MakeText("Label", b.rectTransform, 56, FontStyle.Bold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 120f));
                label.text = labels[i];
                pauseItems[i] = b.rectTransform;
            }
            pausePanel.gameObject.SetActive(false);
        }

        public void ShowPause(string info)
        {
            pauseInfo.text = info;
            pausePanel.gameObject.SetActive(true);
        }

        public void HidePause() => pausePanel.gameObject.SetActive(false);

        /// <summary>Le doigt a-t-il touché le bouton pause ?</summary>
        public bool PauseButtonHit(Vector2 screenPos) =>
            pauseButton.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(pauseButton.rectTransform, screenPos, null);

        /// <summary>0 = reprendre, 1 = recommencer, 2 = menu principal, -1 = rien.</summary>
        public int PauseMenuHit(Vector2 screenPos)
        {
            for (int i = 0; i < pauseItems.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(pauseItems[i], screenPos, null)) return i;
            return -1;
        }

        public void SetPlayingUi(bool visible)
        {
            safeArea.gameObject.SetActive(visible);
        }

        public void Toast(string message)
        {
            toastText.text = message;
            toastText.color = Color.white;
            toastTimer = 2f;
        }

        public void Flash(Color color)
        {
            flashColor = color;
            flashAlpha = color.a;
        }

        public void ShowOverlay(string title, string subtitle, string hint)
        {
            overlay.gameObject.SetActive(true);
            titleText.text = title;
            subtitleText.text = subtitle;
            hintText.text = hint;
        }

        public void HideOverlay() => overlay.gameObject.SetActive(false);

        public void ShowTitle(bool visible, string footer = "")
        {
            titleScreen.gameObject.SetActive(visible);
            footerText.text = footer;
        }

        // ------------------------------------------------------------ Helpers
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(string name, Transform parent, int size, FontStyle style, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var rt = NewRect(name, parent);
            Place(rt, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Palette.Ink;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(3f, -3f);
            return t;
        }
    }
}
