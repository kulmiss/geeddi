using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Geeddi
{
    /// <summary>
    /// Small builders for text, buttons and panels, shared by the HUD and all screens.
    /// Sizes are for a screen 720 units high, and are scaled to fit every phone.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Cream = Shapes.Hex("#ffeccb");
        public static readonly Color Orange = Shapes.Hex("#ffb04f");
        public static readonly Color Dark = Shapes.Hex("#1f0b2d");
        public static readonly Color Veil = new Color(0.09f, 0.03f, 0.13f, 0.78f);

        /// <summary>Every canvas made so far. The automatic test uses it to take pictures.</summary>
        public static readonly System.Collections.Generic.List<Canvas> Canvases = new System.Collections.Generic.List<Canvas>();

        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            Canvases.RemoveAll(c => c == null);
            Canvases.Add(canvas);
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
            return (RectTransform)go.transform;
        }

        /// <summary>A box inside the part of the screen that has no notch or rounded corner.</summary>
        public static RectTransform SafeArea(Transform parent)
        {
            var rt = Box("Safe Area", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Rect area = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0 && area.width > 0f)
            {
                rt.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                rt.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            return rt;
        }

        public static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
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

        /// <summary>Text centred on pos, measured from the anchor.</summary>
        public static Text Label(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            var rt = Box("Text", parent, anchor, anchor, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text Shade(Text t)
        {
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.1f, 0.03f, 0.15f, 0.75f);
            shadow.effectDistance = new Vector2(2f, -3f);
            return t;
        }

        public static Image Panel(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color, bool rounded)
        {
            var rt = Box("Panel", parent, anchorMin, anchorMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = Shapes.Rounded;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Image Icon(Transform parent, string art, Color color, Vector2 anchor, Vector2 pos, float size)
        {
            var rt = Box("Icon", parent, anchor, anchor, pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = art == "bead" ? Shapes.Circle : Art.Get(art);
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A strip of woven pattern, as on Somali mats and baskets.</summary>
        public static void Weave(Transform parent, Vector2 anchor, Vector2 pos, float width, Color color)
        {
            const float piece = 48f;
            int n = Mathf.CeilToInt(width / piece);
            for (int i = 0; i < n; i++)
            {
                var rt = Box("Weave", parent, anchor, anchor, pos + new Vector2((i - (n - 1) * 0.5f) * piece, 0f), new Vector2(piece, 15f));
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = Art.Get("weave");
                img.color = color;
                img.raycastTarget = false;
            }
        }

        /// <summary>The main button is orange, the others are cream.</summary>
        public static Button Button(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, bool main, Action click)
        {
            var img = Panel(parent, anchor, anchor, pos, size, main ? Orange : Cream, true);
            Label(img.transform, text, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(24f, 0f), 32, TextAnchor.MiddleCenter, Dark).fontStyle = FontStyle.Bold;
            return Clickable(img, click);
        }

        public static Button IconButton(Transform parent, string art, Vector2 anchor, Vector2 pos, float turn, Action click)
        {
            var rt = Box("Icon Button", parent, anchor, anchor, pos, new Vector2(88f, 88f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Shapes.Circle;
            img.color = new Color(0.12f, 0.04f, 0.18f, 0.75f);
            Icon(rt, art, Cream, new Vector2(0.5f, 0.5f), Vector2.zero, 50f).transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            return Clickable(img, click);
        }

        public static Button Clickable(Image img, Action click)
        {
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                Sound.Play("click");
                if (click != null) click();
            });
            return b;
        }
    }
}
