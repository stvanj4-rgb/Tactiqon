using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactiqon.Presentation.UI
{
    internal static class TactiqonUiTheme
    {
        public static readonly Color Background = Hex("#071321");
        public static readonly Color Surface = Hex("#102238");
        public static readonly Color SurfaceRaised = Hex("#17304A");
        public static readonly Color Orange = Hex("#FF8A1F");
        public static readonly Color Bronze = Hex("#C77B45");
        public static readonly Color Silver = Hex("#C8D2DF");
        public static readonly Color Gold = Hex("#F2C14E");
        public static readonly Color Purple = Hex("#C78BFA");
        public static readonly Color Green = Hex("#23B26D");
        public static readonly Color Red = Hex("#E45B62");
        public static readonly Color Yellow = Hex("#F2BE4A");
        public static readonly Color Blue = Hex("#58A6E7");
        public static readonly Color Text = Hex("#F4F7FB");
        public static readonly Color Muted = Hex("#91A4B8");
        public static readonly Color Border = Hex("#29415B");

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        public static Color RatingColor(int value)
        {
            if (value >= 75) return Green;
            if (value >= 60) return Yellow;
            return Red;
        }

        public static Color ConditionColor(int value)
        {
            if (value >= 75) return Green;
            if (value >= 50) return Yellow;
            return Red;
        }

        public static Label StatusChip(string value, Color color)
        {
            var chip = new Label(value);
            chip.style.color = Text;
            chip.style.backgroundColor = new Color(color.r * 0.30f, color.g * 0.30f, color.b * 0.30f, 1f);
            chip.style.borderTopWidth = 1;
            chip.style.borderBottomWidth = 1;
            chip.style.borderLeftWidth = 1;
            chip.style.borderRightWidth = 1;
            chip.style.borderTopColor = color;
            chip.style.borderBottomColor = color;
            chip.style.borderLeftColor = color;
            chip.style.borderRightColor = color;
            chip.style.borderTopLeftRadius = 9;
            chip.style.borderTopRightRadius = 9;
            chip.style.borderBottomLeftRadius = 9;
            chip.style.borderBottomRightRadius = 9;
            chip.style.paddingLeft = 9;
            chip.style.paddingRight = 9;
            chip.style.paddingTop = 4;
            chip.style.paddingBottom = 4;
            chip.style.marginTop = 5;
            chip.style.marginBottom = 5;
            chip.style.unityFontStyleAndWeight = FontStyle.Bold;
            chip.style.fontSize = 12;
            return chip;
        }

        public static void StyleMetric(VisualElement element)
        {
            element.style.backgroundColor = SurfaceRaised;
            element.style.borderTopLeftRadius = 11;
            element.style.borderTopRightRadius = 11;
            element.style.borderBottomLeftRadius = 11;
            element.style.borderBottomRightRadius = 11;
            element.style.paddingLeft = 10;
            element.style.paddingRight = 10;
            element.style.paddingTop = 9;
            element.style.paddingBottom = 8;
            element.style.marginRight = 6;
            element.style.marginBottom = 6;
            element.style.flexGrow = 1;
            element.style.flexBasis = 0;
            element.style.minWidth = 104;
            element.style.minHeight = 70;
        }

        public static void StyleScreen(VisualElement element)
        {
            element.style.flexGrow = 1;
            element.style.flexShrink = 1;
            element.style.width = Length.Percent(100);
            element.style.minWidth = 0;
            element.style.backgroundColor = Background;
            element.style.paddingLeft = 16;
            element.style.paddingRight = 16;
            element.style.paddingTop = 18;
            element.style.paddingBottom = 28;
        }

        public static void StyleInput(VisualElement element)
        {
            if (element == null) return;
            element.style.minWidth = 0;
            element.style.minHeight = 50;
            element.style.marginBottom = 6;
            element.style.paddingLeft = 10;
            element.style.paddingRight = 10;
            element.style.backgroundColor = Surface;
            element.style.color = Text;
            element.style.borderTopWidth = 1;
            element.style.borderBottomWidth = 1;
            element.style.borderLeftWidth = 1;
            element.style.borderRightWidth = 1;
            element.style.borderTopColor = Border;
            element.style.borderBottomColor = Border;
            element.style.borderLeftColor = Border;
            element.style.borderRightColor = Border;
            element.style.borderTopLeftRadius = 10;
            element.style.borderTopRightRadius = 10;
            element.style.borderBottomLeftRadius = 10;
            element.style.borderBottomRightRadius = 10;
        }

        public static void StyleCard(VisualElement element, bool highlighted = false)
        {
            element.style.backgroundColor = highlighted ? SurfaceRaised : Surface;
            element.style.borderTopLeftRadius = 16;
            element.style.borderTopRightRadius = 16;
            element.style.borderBottomLeftRadius = 16;
            element.style.borderBottomRightRadius = 16;
            element.style.borderTopWidth = 1;
            element.style.borderBottomWidth = 1;
            element.style.borderLeftWidth = highlighted ? 3 : 1;
            element.style.borderRightWidth = 1;
            element.style.borderTopColor = Border;
            element.style.borderBottomColor = Border;
            element.style.borderLeftColor = highlighted ? Orange : Border;
            element.style.borderRightColor = Border;
            element.style.paddingLeft = 16;
            element.style.paddingRight = 16;
            element.style.paddingTop = 15;
            element.style.paddingBottom = 15;
            element.style.marginBottom = 14;
            element.style.minWidth = 0;
        }

        public static Label Heading(string value, int size = 20)
        {
            var label = new Label(value);
            label.style.color = Text;
            label.style.fontSize = size;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginBottom = 8;
            if (size >= 23)
            {
                label.style.paddingBottom = 7;
                label.style.borderBottomWidth = 2;
                label.style.borderBottomColor = Orange;
                label.style.marginBottom = 11;
            }
            return label;
        }

        public static Label MutedLabel(string value, int size = 13)
        {
            var label = new Label(value);
            label.style.color = Muted;
            label.style.fontSize = size;
            return label;
        }

        public static Button ActionButton(string value, System.Action action, bool primary = false)
        {
            var button = new Button(() =>
            {
                if (action == null) return;
                var timer = Stopwatch.StartNew();
                action.Invoke();
                timer.Stop();
                if (timer.ElapsedMilliseconds >= 50)
                    UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Button '" + value + "' action took " +
                        timer.ElapsedMilliseconds + " ms.");
            }) { text = value };
            button.style.minHeight = 56;
            button.style.minWidth = 104;
            button.style.flexShrink = 1;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.paddingLeft = 14;
            button.style.paddingRight = 14;
            button.style.marginRight = 6;
            button.style.marginBottom = 6;
            button.style.borderTopLeftRadius = 12;
            button.style.borderTopRightRadius = 12;
            button.style.borderBottomLeftRadius = 12;
            button.style.borderBottomRightRadius = 12;
            button.style.backgroundColor = primary ? Orange : SurfaceRaised;
            button.style.color = Text;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.fontSize = 15;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            return button;
        }

        public static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.flexWrap = Wrap.Wrap;
            row.style.minWidth = 0;
            row.style.marginBottom = 4;
            return row;
        }
    }
}