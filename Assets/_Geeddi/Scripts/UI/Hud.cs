using UnityEngine;
using UnityEngine.UI;

namespace Geeddi
{
    /// <summary>
    /// What is on the screen while playing: lives, beads, the hint line, the touch buttons and pause.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        GameManager game;
        Text beadsText, hintText, jumpText, wakeText;
        Image hintPanel;
        Image[] hearts;
        HoldButton wakeButton;
        string lastHint = "";

        static readonly Color Soft = new Color(1f, 0.93f, 0.8f, 0.8f);
        static readonly Color Lost = new Color(1f, 0.92f, 0.8f, 0.25f);

        public static Hud Create(GameManager game)
        {
            var hud = UiKit.MakeCanvas("HUD", 50).gameObject.AddComponent<Hud>();
            hud.game = game;
            hud.Build();
            return hud;
        }

        void Build()
        {
            var safe = UiKit.SafeArea(transform);
            Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = Vector2.one;

            UiKit.Panel(safe, topLeft, topLeft, new Vector2(180f, -52f), new Vector2(316f, 66f), new Color(0.12f, 0.04f, 0.18f, 0.55f), true).raycastTarget = false;
            hearts = new Image[3];
            for (int i = 0; i < 3; i++)
                hearts[i] = UiKit.Icon(safe, "heart", Color.white, topLeft, new Vector2(56f + i * 46f, -52f), 40f);
            UiKit.Icon(safe, "bead", Shapes.Hex("#ffcf5c"), topLeft, new Vector2(204f, -52f), 32f);
            UiKit.Icon(safe, "bead", Shapes.Hex("#7a1d1a"), topLeft, new Vector2(204f, -52f), 11f);
            beadsText = UiKit.Label(safe, "", topLeft, new Vector2(280f, -52f), new Vector2(110f, 60f), 30, TextAnchor.MiddleLeft, UiKit.Cream);
            beadsText.fontStyle = FontStyle.Bold;

            hintPanel = UiKit.Panel(safe, top, top, new Vector2(0f, -125f), new Vector2(620f, 60f), new Color(0.12f, 0.04f, 0.18f, 0.6f), true);
            hintPanel.raycastTarget = false;
            hintText = UiKit.Label(hintPanel.transform, "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 60f), 28, TextAnchor.MiddleCenter, UiKit.Cream);
            hintPanel.gameObject.SetActive(false);

            Vector2 left = Vector2.zero, right = new Vector2(1f, 0f);
            var goLeft = Hold(safe, left, new Vector2(92f, 84f), 128f);
            UiKit.Icon(goLeft.transform, "arrow", Soft, new Vector2(0.5f, 0.5f), Vector2.zero, 58f).transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            goLeft.onDown = () => GameInput.LeftHeld = true;
            goLeft.onUp = () => GameInput.LeftHeld = false;
            var goRight = Hold(safe, left, new Vector2(250f, 84f), 128f);
            UiKit.Icon(goRight.transform, "arrow", Soft, new Vector2(0.5f, 0.5f), Vector2.zero, 58f);
            goRight.onDown = () => GameInput.RightHeld = true;
            goRight.onUp = () => GameInput.RightHeld = false;

            goLeft.partner = goRight;
            goRight.partner = goLeft;

            var jump = Hold(safe, right, new Vector2(-100f, 96f), 150f);
            jump.onDown = GameInput.PressJump;
            jumpText = ButtonText(jump, 28);
            wakeButton = Hold(safe, right, new Vector2(-262f, 78f), 118f);
            wakeButton.onDown = GameInput.PressWake;
            wakeText = ButtonText(wakeButton, 24);

            UiKit.IconButton(safe, "pause", topRight, new Vector2(-64f, -58f), 0f, game.Pause);
        }

        static Text ButtonText(HoldButton b, int size)
        {
            var t = UiKit.Label(b.transform, "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 80f), size, TextAnchor.MiddleCenter, Soft);
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        static HoldButton Hold(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var rt = UiKit.Box("Touch Button", parent, anchor, anchor, pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Shapes.Circle;
            // The part that feels the thumb is bigger than the part you see.
            img.raycastPadding = new Vector4(-14f, -40f, -14f, -30f);
            UiKit.Icon(rt, "ring", new Color(1f, 0.93f, 0.8f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return rt.gameObject.AddComponent<HoldButton>();
        }

        public void Show(bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible) return;
            jumpText.text = Loc.T("JUMP");
            wakeText.text = Loc.T("WAKE");
        }

        public void Refresh()
        {
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < game.Lives ? Shapes.Hex("#ff5a45") : Lost;
            beadsText.text = game.Beads + " / " + game.BeadTotal;
        }

        public void SetHint(string text)
        {
            if (text == lastHint) return;
            lastHint = text;
            hintText.text = text;
            hintPanel.gameObject.SetActive(text.Length > 0);
        }

        public void SetWakeReady(bool ready)
        {
            wakeButton.SetReady(ready);
            wakeText.color = ready ? UiKit.Dark : new Color(1f, 0.93f, 0.8f, 0.6f);
        }
    }
}
