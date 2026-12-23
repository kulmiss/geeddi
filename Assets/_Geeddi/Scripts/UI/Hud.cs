using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Geeddi
{
    /// <summary>
    /// Everything drawn over the game: lives, beads, the hint line, the four touch buttons,
    /// the pause button, and the pause, game over and level complete screens.
    /// It is built in code and designed for a 1280 x 720 landscape screen, then scaled to fit.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        GameManager game;
        Font font;
        Text livesText, beadsText, hintText, titleText, detailText;
        HoldButton wakeButton;
        GameObject controls, screen;
        Button primary, secondary;
        Text primaryLabel, secondaryLabel;
        string lastHint = "";

        static readonly Color Cream = new Color(1f, 0.94f, 0.8f, 1f);
        static readonly Color Dark = new Color(0.09f, 0.03f, 0.12f, 1f);

        public static Hud Create(GameManager game)
        {
            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var hud = go.AddComponent<Hud>();
            hud.game = game;
            hud.Build();
            return hud;
        }

        void Build()
        {
            font = LoadFont();

            // Everything sits inside the safe area, away from notches and rounded corners.
            var safe = Box("Safe Area", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Rect area = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }

            livesText = Label("Lives", safe, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(300f, 50f), 34, TextAnchor.UpperLeft);
            beadsText = Label("Beads", safe, new Vector2(0f, 1f), new Vector2(30f, -70f), new Vector2(300f, 50f), 34, TextAnchor.UpperLeft);
            hintText = Label("Hint", safe, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 60f), 34, TextAnchor.UpperCenter);

            controls = Box("Controls", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var c = controls.transform;
            var left = Hold("Left", c, new Vector2(0f, 0f), new Vector2(120f, 120f), 160f, "<", 64);
            left.onDown = () => GameInput.LeftHeld = true;
            left.onUp = () => GameInput.LeftHeld = false;
            var right = Hold("Right", c, new Vector2(0f, 0f), new Vector2(310f, 120f), 160f, ">", 64);
            right.onDown = () => GameInput.RightHeld = true;
            right.onUp = () => GameInput.RightHeld = false;
            var jump = Hold("Jump", c, new Vector2(1f, 0f), new Vector2(-130f, 130f), 180f, Loc.T("btn.jump"), 34);
            jump.onDown = GameInput.PressJump;
            wakeButton = Hold("Wake", c, new Vector2(1f, 0f), new Vector2(-330f, 110f), 150f, Loc.T("btn.wake"), 30);
            wakeButton.onDown = GameInput.PressWake;
            var pause = Hold("Pause", c, new Vector2(1f, 1f), new Vector2(-60f, -60f), 80f, "II", 34);
            pause.onDown = () => game.Pause();

            // One screen is reused for pause, game over and level complete.
            screen = Box("Screen", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = screen.AddComponent<Image>();
            dim.color = new Color(0.07f, 0.02f, 0.1f, 0.8f);
            titleText = Label("Title", screen.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(900f, 100f), 72, TextAnchor.MiddleCenter);
            detailText = Label("Detail", screen.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(900f, 60f), 38, TextAnchor.MiddleCenter);
            primary = MenuButton("Primary", screen.transform, new Vector2(0f, -30f), out primaryLabel);
            secondary = MenuButton("Secondary", screen.transform, new Vector2(0f, -140f), out secondaryLabel);
            screen.SetActive(false);
        }

        static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { }
            }
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return f;
        }

        // ---------- what the game calls ----------

        public void Refresh()
        {
            livesText.text = Loc.T("hud.lives") + "  " + Mathf.Max(0, game.Lives);
            beadsText.text = Loc.T("hud.beads") + "  " + game.Beads + " / " + game.BeadTotal;
        }

        public void SetHint(string text)
        {
            if (text == lastHint) return;
            lastHint = text;
            hintText.text = text;
        }

        public void SetWakeReady(bool ready) { wakeButton.SetReady(ready); }

        public void ShowScreen(GameState state)
        {
            bool playing = state == GameState.Playing;
            controls.SetActive(playing);
            screen.SetActive(!playing);
            if (playing) return;
            SetHint("");
            primary.onClick.RemoveAllListeners();
            secondary.onClick.RemoveAllListeners();
            secondary.gameObject.SetActive(state == GameState.Paused);
            detailText.text = Loc.T("hud.beads") + "  " + game.Beads + " / " + game.BeadTotal;
            if (state == GameState.Paused)
            {
                titleText.text = Loc.T("title.paused");
                primaryLabel.text = Loc.T("btn.resume");
                primary.onClick.AddListener(game.Resume);
                secondaryLabel.text = Loc.T("btn.restart");
                secondary.onClick.AddListener(game.StartLevel);
            }
            else if (state == GameState.GameOver)
            {
                titleText.text = Loc.T("title.over");
                primaryLabel.text = Loc.T("btn.retry");
                primary.onClick.AddListener(game.StartLevel);
            }
            else
            {
                titleText.text = Loc.T("title.done");
                primaryLabel.text = Loc.T("btn.replay");
                primary.onClick.AddListener(game.StartLevel);
            }
        }

        // ---------- small builders ----------

        static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var rt = Box(name, parent, anchor, anchor, pos, size);
            rt.pivot = new Vector2(align == TextAnchor.UpperLeft ? 0f : 0.5f, align == TextAnchor.MiddleCenter ? 0.5f : 1f);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Cream;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        HoldButton Hold(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, string label, int fontSize)
        {
            var rt = Box(name, parent, anchor, anchor, pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Shapes.Circle;
            var button = rt.gameObject.AddComponent<HoldButton>();
            var text = Label("Label", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), fontSize, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            return button;
        }

        Button MenuButton(string name, Transform parent, Vector2 pos, out Text label)
        {
            var rt = Box(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(420f, 90f));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Cream;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            label = Label("Label", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 90f), 38, TextAnchor.MiddleCenter);
            label.color = Dark;
            Destroy(label.GetComponent<Shadow>());
            return button;
        }
    }
}
