using TMPro;
using UnityEngine;

namespace AniWikiExact;

internal static class CaptionStyle
{
    // Only the cloned TMP caption changes. Leave the arrow, card spacing, font asset,
    // shared material and prefab alone. Extra lines extend down, away from the arrow.
    internal static void Apply(TextMeshProUGUI text, string label, bool keepTraitTogether = false)
    {
        float size = text.fontSize;
        if (size <= 0 || !float.IsFinite(size)) return;
        var rect = text.rectTransform.rect;
        var margin = text.margin;
        float width = rect.width - margin.x - margin.z;
        float height = rect.height - margin.y - margin.w;
        bool ready = width > 1 && height > 1 && float.IsFinite(width) && float.IsFinite(height);
        float target = ready ? Math.Clamp(width * .155f, size * 1.35f, size * 1.6f) : size;
        string[] lines = label.Split('\n');
        int rows = Math.Clamp(lines.Sum(line => Math.Max(1, (line.Length + 13) / 14)), 2, 4);
        if (ready)
        {
            // The old two-line caption was centred beneath the arrow. Keep its top
            // baseline near the same place when the new text needs three lines.
            if (text.verticalAlignment == VerticalAlignmentOptions.Middle)
                margin.y += height / 2f - .92f * size;
            else if (text.verticalAlignment == VerticalAlignmentOptions.Bottom)
                margin.y += height - 1.84f * size;
            margin.w = rect.height - margin.y - target * 1.26f * rows;
            text.margin = margin;
            text.alignment = TextAlignmentOptions.Top;
        }
        text.fontSizeMax = target;
        text.fontSizeMin = size * (ready && lines.All(s => s.Length <= 14) ? .85f : .60f);
        text.enableAutoSizing = true;
        // The game's 200x50 column can fit "Horrens Trait" by scaling the
        // font. Let TMP wrap as usual on narrow or unresolved layouts.
        text.enableWordWrapping = !(keepTraitTogether && ready && width >= size * 7 &&
            lines.Length is 2 or 3 && lines.All(s => s.Length <= 13));
        // The original white captions sit on a bright cyan pattern. Match the
        // dark header ink only for neutral white labels. Preserve any fades.
        var ink = text.color;
        if (ink.r > .93f && ink.g > .93f && ink.b > .93f)
            text.color = new Color(.045f, .145f, .21f, ink.a);
        Plugin.Once($"Caption layout {width:0.#}x{height:0.#}, base={size:0.#}, max={target:0.#}, rows={rows}.");
    }
}
