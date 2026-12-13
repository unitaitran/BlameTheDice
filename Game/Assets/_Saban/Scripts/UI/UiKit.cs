using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>Palette and widget factory for the sand-table look. All sprites are drawn in code (no imported art).</summary>
    internal static class UiKit
    {
        public static readonly Color Ink = new Color32(30, 39, 40, 255);
        public static readonly Color InkSoft = new Color32(91, 102, 101, 255);
        public static readonly Color Paper = new Color32(250, 250, 247, 255);
        public static readonly Color PaperDeep = new Color32(233, 237, 232, 255);
        public static readonly Color PaperLine = new Color32(207, 215, 209, 255);
        public static readonly Color Field = new Color32(255, 254, 243, 255);
        public static readonly Color Olive = new Color32(15, 99, 91, 255);
        public static readonly Color Clay = new Color32(168, 61, 45, 255);
        public static readonly Color Coral = new Color32(255, 133, 104, 255);
        public static readonly Color Amber = new Color32(212, 224, 192, 255);
        public static readonly Color Disabled = new Color32(200, 210, 191, 255);
        public static readonly Color Cream = new Color32(249, 250, 244, 255);
        public static readonly Color Mint = new Color32(168, 227, 200, 255);

        public static readonly Color DesktopSurface = new Color32(25, 43, 34, 255);
        public static readonly Color DesktopGold = new Color32(232, 199, 127, 255);
        public static readonly Color DesktopMuted = new Color32(189, 207, 191, 255);
        public static readonly Color DesktopPaper = new Color32(246, 242, 226, 255);

        private static Sprite rounded, roundedSmall, shadow, circle, check, ring, outline, flag, flower, weave;

        public static Sprite Rounded => rounded ??= MakeRounded(72, 26, 28);
        public static Sprite RoundedSmall => roundedSmall ??= MakeRounded(48, 16, 18);
        public static Sprite Shadow => shadow ??= MakeShadow();
        public static Sprite Circle => circle ??= MakeShape(64, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.96f);
        public static Sprite Flag => flag ??= MakeShape(72, (x, y) =>
            Mathf.Min(Segment(x, y, -0.56f, -0.76f, -0.56f, 0.76f) - 0.09f,
                Mathf.Max(-0.54f - x, Mathf.Abs(y - 0.39f) - (0.72f - x) * 0.32f)));
        public static Sprite Flower => flower ??= MakeShape(72, (x, y) =>
            Mathf.Sqrt(x * x + y * y) - 0.72f - 0.18f * Mathf.Cos(5 * Mathf.Atan2(y, x)));

        public static void PaperPattern(RectTransform parent)
        {
            if (weave == null)
            {
                const int size = 64;
                var tex = NewTexture(size);
                tex.wrapMode = TextureWrapMode.Repeat;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int diagonal = Mathf.Abs(x - y);
                    bool thread = diagonal < 2 || Mathf.Abs(x + y - size) < 2;
                    bool stitch = Mathf.Abs(x - 32) + Mathf.Abs(y - 32) < 5;
                    pixels[y * size + x] = new Color32(245, 255, 226, (byte)(stitch ? 120 : thread ? 42 : 0));
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                weave = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), Vector2.one * 0.5f, 100);
            }
            var pattern = Rect("Woven paper", parent);
            Stretch(pattern);
            Fill(pattern, weave, Color.white).type = Image.Type.Tiled;
        }

        public static RawImage RoundedPicture(Transform parent, string name, float x, float y, float size, bool round = false)
        {
            var maskRect = Box(name + " mask", parent, x, y, size, size);
            Fill(maskRect, round ? Circle : RoundedSmall, Color.white);
            maskRect.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = Box(name, maskRect, 0, 0, size, size).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            return raw;
        }
        private static Sprite ticket, shield, people, network, expand, chevron;

        /// <summary>Recruitment ticket: a card with notched sides and a perforation.</summary>
        public static Sprite Ticket => ticket ??= MakeShape(72, (x, y) =>
        {
            float body = Mathf.Max(Mathf.Abs(x) - 0.86f, Mathf.Abs(y) - 0.56f);
            float notch = 0.2f - new Vector2(Mathf.Abs(x) - 0.86f, y).magnitude;
            float holes = Mathf.Abs(x + 0.3f) < 0.05f && Mathf.Repeat(y + 0.06f, 0.24f) < 0.12f ? 1 : -1;
            return Mathf.Max(body, Mathf.Max(notch, holes));
        });

        /// <summary>Battle-plan shield with a raised chevron.</summary>
        public static Sprite Shield => shield ??= MakeShape(72, (x, y) =>
        {
            bool upper = y >= -0.15f && y <= 0.78f && Mathf.Abs(x) <= 0.72f;
            bool lower = y < -0.15f && Mathf.Abs(x) <= 0.72f * (y + 0.92f) / 0.77f;
            bool cut = Mathf.Abs(Mathf.Abs(x) * 0.8f - (y - 0.05f)) < 0.09f && y > 0.05f && y < 0.62f;
            return upper || lower ? (cut ? 1 : -1) : 1;
        });

        /// <summary>Two friends side by side.</summary>
        public static Sprite People => people ??= MakeShape(72, (x, y) =>
        {
            float a = Mathf.Min(new Vector2(x + 0.36f, y - 0.36f).magnitude - 0.24f,
                Mathf.Max(new Vector2(x + 0.36f, y + 0.5f).magnitude - 0.48f, -0.4f - y + 0.0f));
            float b = Mathf.Min(new Vector2(x - 0.38f, y - 0.24f).magnitude - 0.21f,
                Mathf.Max(new Vector2(x - 0.38f, y + 0.56f).magnitude - 0.42f, -0.45f - y));
            return Mathf.Min(Mathf.Max(a, y < -0.62f ? 1 : -1), Mathf.Max(b, y < -0.62f ? 1 : -1));
        });

        /// <summary>LAN waves over a dot.</summary>
        public static Sprite Network => network ??= MakeShape(72, (x, y) =>
        {
            float r = new Vector2(x, y + 0.55f).magnitude;
            bool cone = Mathf.Abs(x) < (y + 0.55f) * 0.95f;
            float waves = Mathf.Min(Mathf.Abs(r - 0.62f), Mathf.Abs(r - 1.02f)) - 0.1f;
            return Mathf.Min(r - 0.18f, cone ? waves : 1);
        });

        /// <summary>Four corner brackets: full-screen toggle.</summary>
        public static Sprite Expand => expand ??= MakeShape(64, (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            bool corner = ax > 0.4f && ay > 0.4f && ax < 0.86f && ay < 0.86f;
            bool stroke = ax > 0.68f || ay > 0.68f;
            return corner && stroke ? -1 : 1;
        });

        /// <summary>Right-pointing chevron used between steps.</summary>
        public static Sprite Chevron => chevron ??= MakeShape(64, (x, y) =>
            Mathf.Min(Segment(x, y, -0.3f, 0.6f, 0.3f, 0f), Segment(x, y, 0.3f, 0f, -0.3f, -0.6f)) - 0.15f);

        private static Sprite helmet, binoculars, shovel, mortar;

        /// <summary>Infantry: a pith helmet.</summary>
        public static Sprite Helmet => helmet ??= MakeShape(72, (x, y) =>
        {
            float dome = Mathf.Max(new Vector2(x, (y + 0.15f) * 1.25f).magnitude - 0.72f, -0.15f - y);
            float brim = Mathf.Max(Mathf.Abs(x) - 0.92f, Mathf.Abs(y + 0.24f) - 0.1f);
            float knob = new Vector2(x, y - 0.62f).magnitude - 0.11f;
            return Mathf.Min(Mathf.Min(dome, brim), knob);
        });

        /// <summary>Scout: binoculars.</summary>
        public static Sprite Binoculars => binoculars ??= MakeShape(72, (x, y) =>
        {
            float lenses = Mathf.Min(new Vector2(x + 0.46f, y + 0.18f).magnitude, new Vector2(x - 0.46f, y + 0.18f).magnitude) - 0.36f;
            float barrels = Mathf.Max(Mathf.Abs(Mathf.Abs(x) - 0.46f) - 0.26f, Mathf.Abs(y - 0.3f) - 0.32f);
            float bridge = Mathf.Max(Mathf.Abs(x) - 0.2f, Mathf.Abs(y - 0.12f) - 0.12f);
            return Mathf.Min(Mathf.Min(lenses, barrels), bridge);
        });

        /// <summary>Engineer: a field shovel.</summary>
        public static Sprite Shovel => shovel ??= MakeShape(72, (x, y) =>
        {
            float handle = Segment(x, y, 0.62f, 0.62f, -0.08f, -0.08f) - 0.1f;
            float grip = Segment(x, y, 0.46f, 0.82f, 0.82f, 0.46f) - 0.09f;
            float u = (x + y) * 0.7071f + 0.42f, v = (x - y) * 0.7071f;
            float blade = Mathf.Max(Mathf.Abs(v) - 0.3f + Mathf.Max(0, -u - 0.2f) * 0.9f, Mathf.Abs(u + 0.1f) - 0.42f);
            return Mathf.Min(Mathf.Min(handle, grip), blade);
        });

        /// <summary>Mortar: a tube on a base plate with a bipod.</summary>
        public static Sprite Mortar => mortar ??= MakeShape(72, (x, y) =>
        {
            float tube = Segment(x, y, -0.3f, -0.5f, 0.42f, 0.66f) - 0.16f;
            float plate = Mathf.Max(Mathf.Abs(x + 0.3f) - 0.48f, Mathf.Abs(y + 0.66f) - 0.1f);
            float leg = Segment(x, y, 0.12f, 0.16f, 0.5f, -0.7f) - 0.07f;
            return Mathf.Min(Mathf.Min(tube, plate), leg);
        });

        public static Sprite Ring => ring ??= MakeShape(64, (x, y) => Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.8f) - 0.14f);
        public static Sprite Check => check ??= MakeShape(64, (x, y) => Mathf.Min(
            Segment(x, y, -0.62f, 0.02f, -0.2f, -0.42f), Segment(x, y, -0.2f, -0.42f, 0.64f, 0.48f)) - 0.15f);
        /// <summary>Rounded frame outline (sliced) used to mark the selected general.</summary>
        public static Sprite Outline => outline ??= MakeShape(64, (x, y) =>
        {
            float px = Mathf.Abs(x * 32) - 14, py = Mathf.Abs(y * 32) - 14;
            float d = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude + Mathf.Min(Mathf.Max(px, py), 0) - 16;
            return (Mathf.Abs(d + 3.5f) - 3.5f) / 32;
        }, new Vector4(22, 22, 22, 22));

        public static RectTransform Rect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Top-left anchored box in reference pixels (y grows downward).</summary>
        public static RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Fill(RectTransform rect, Sprite sprite, Color color, float cornerScale = 1)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = cornerScale;
            }
            return image;
        }

        /// <summary>Paper card with a soft drop shadow; returns the card itself.</summary>
        public static RectTransform Card(string name, Transform parent, float x, float y, float width, float height)
        {
            var shadowRect = Box(name + " shadow", parent, x - 14, y - 8, width + 28, height + 30);
            Fill(shadowRect, Shadow, new Color(0.04f, 0.16f, 0.15f, 0.12f));
            var card = Box(name, parent, x, y, width, height);
            Fill(card, Rounded, Paper);
            return card;
        }

        public static TextMeshProUGUI Text(Transform parent, TMP_FontAsset font, string value, float size,
            Color color, float x, float y, float width, float height,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Box(string.IsNullOrEmpty(value) ? "Text" : value, parent, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.text = value;
            return label;
        }

        public enum ButtonStyle { Primary, Secondary, Warning, Quiet }

        public sealed class Action
        {
            public Button Button;
            public TextMeshProUGUI Label;
            public RectTransform Rect;
            public GameObject Root;
        }

        public static Action MakeButton(Transform parent, TMP_FontAsset font, string caption, ButtonStyle style,
            float x, float y, float width, float height, UnityAction onClick, float fontSize = 20)
        {
            var root = Box(caption, parent, x, y, width, height);
            Color normal = style switch
            {
                ButtonStyle.Primary => Amber,
                ButtonStyle.Warning => PaperDeep,
                ButtonStyle.Quiet => PaperDeep,
                _ => Olive
            };
            // A darker lip under the face gives a pressed-plastic look.
            var lip = Box("Lip", root, 0, 4, width, height);
            var lipImage = Fill(lip, RoundedSmall, Color.clear);
            var face = Box("Face", root, 0, 0, width, height);
            var background = Fill(face, RoundedSmall, Color.white);
            background.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = colors.selectedColor = Color.Lerp(normal, Color.white, 0.14f);
            colors.pressedColor = Color.Lerp(normal, Color.black, 0.2f);
            colors.disabledColor = Disabled;
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var label = Text(face, font, caption, fontSize, style == ButtonStyle.Secondary ? Cream : Ink, 8, 0,
                width - 16, height, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            button.onClick.AddListener(onClick);
            var action = new Action { Button = button, Label = label, Rect = root, Root = root.gameObject };
            // Disabled buttons lose their lip so they read as flat.
            button.gameObject.AddComponent<ButtonLip>().Configure(button, lipImage, face, label,
                style == ButtonStyle.Secondary ? Cream : Ink);
            return action;
        }

        public static TMP_InputField MakeField(Transform parent, TMP_FontAsset font, string value, string placeholder,
            float x, float y, float width, float height, int limit)
        {
            var rect = Box("Input " + placeholder, parent, x, y, width, height);
            rect.gameObject.SetActive(false);
            var border = Fill(rect, RoundedSmall, Color.white);
            border.raycastTarget = true;
            var inner = Box("Face", rect, 2, 2, width - 4, height - 4);
            Fill(inner, RoundedSmall, Field);
            var viewport = Box("Text area", rect, 14, 0, width - 28, height);
            viewport.gameObject.AddComponent<RectMask2D>();
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.targetGraphic = border;
            var colors = field.colors;
            colors.normalColor = PaperLine;
            colors.highlightedColor = Olive;
            colors.selectedColor = Olive;
            colors.disabledColor = new Color32(222, 214, 192, 255);
            field.colors = colors;
            var text = Text(viewport, font, "", 20, Ink, 0, 0, width - 28, height);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            field.textComponent = text;
            var hint = Text(viewport, font, placeholder, 20, new Color(InkSoft.r, InkSoft.g, InkSoft.b, 0.6f),
                0, 0, width - 28, height);
            hint.fontStyle = FontStyles.Italic;
            field.placeholder = hint;
            field.fontAsset = font;
            field.richText = false;
            field.characterLimit = limit;
            field.caretColor = Ink;
            field.selectionColor = new Color(0.33f, 0.47f, 0.27f, 0.35f);
            field.text = value;
            rect.gameObject.SetActive(true);
            return field;
        }

        /// <summary>Small rounded label used for tags such as "Chủ phòng".</summary>
        public static TextMeshProUGUI Pill(Transform parent, TMP_FontAsset font, string value, Color fill, Color ink,
            float x, float y, float width, float height, out Image background, float size = 15)
        {
            var rect = Box("Pill " + value, parent, x, y, width, height);
            background = Fill(rect, RoundedSmall, fill, 1.6f);
            var label = Text(rect, font, value, size, ink, 6, 0, width - 12, height, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color color, float x, float y, float size)
        {
            var rect = Box(sprite != null ? sprite.name : "Icon", parent, x, y, size, size);
            var image = Fill(rect, sprite, color);
            image.preserveAspect = true;
            return image;
        }

        // ---- procedural sprites -------------------------------------------------------------------

        private static Sprite MakeRounded(int size, int radius, int border)
        {
            return MakeShape(size, (x, y) =>
            {
                // Coordinates arrive in -1..1; convert to pixels for a constant corner radius.
                float half = size * 0.5f;
                float px = Mathf.Abs(x * half) - (half - radius);
                float py = Mathf.Abs(y * half) - (half - radius);
                float outside = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude;
                return (outside + Mathf.Min(Mathf.Max(px, py), 0) - radius + 0.5f) / half;
            }, new Vector4(border, border, border, border));
        }

        private static Sprite MakeShadow()
        {
            const int size = 96, radius = 30;
            var texture = NewTexture(size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float px = Mathf.Abs(i + 0.5f - half) - (half - radius);
                float py = Mathf.Abs(j + 0.5f - half) - (half - radius);
                float d = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude + Mathf.Min(Mathf.Max(px, py), 0);
                float a = Mathf.Clamp01(1 - d / radius);
                pixels[j * size + i] = new Color32(255, 255, 255, (byte)(a * a * a * 110));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius + 6, radius + 6, radius + 6, radius + 6));
        }

        /// <summary>Rasterises a signed distance function given in -1..1 space with 4x4 supersampling.</summary>
        internal static Sprite MakeShape(int size, Func<float, float, float> distance, Vector4 border = default)
        {
            var texture = NewTexture(size);
            var pixels = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    float x = (i + (sx + 0.5f) / 4f) / size * 2 - 1;
                    float y = (j + (sy + 0.5f) / 4f) / size * 2 - 1;
                    if (distance(x, y) <= 0) inside++;
                }
                pixels[j * size + i] = new Color32(255, 255, 255, (byte)(inside * 255 / 16));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, border);
        }

        internal static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Texture2D NewTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }
    }
}
