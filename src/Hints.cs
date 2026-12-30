namespace AniWikiExact;

// No game objects in this layer. Failure to describe any alternative keeps the whole arrow intact.
internal enum Category { Level, Item, Trait, Special }

internal sealed record Hint(Category Kind, string Text, int? AreaLevel = null, string? Area = null,
                            string? Display = null)
{
    // Keep diagnostics on one line. Only the displayed caption has deliberate line breaks.
    internal string Label => Display ?? Text;
}

internal static class Hints
{
    internal static Hint? Level(int n) =>
        n > 0 ? new(Category.Level, $"Level {n}") : null;

    // null = field not applicable, empty = enabled but could not be resolved.
    internal static Hint? Parameters(int n, bool night, bool day, string? weather,
                                    string? hiddenType, string? area)
    {
        if (n <= 0 || (night && day)) return null;
        var parts = new List<string> { $"Level {n}" };
        if (night) parts.Add("Night");
        if (day) parts.Add("Day");
        if (weather != null) parts.Add(weather);
        if (hiddenType != null) parts.Add("Hidden type: " + hiddenType);
        if (area != null) parts.Add(area);
        if (parts.Count == 1 || !ValidOptional(weather) || !ValidOptional(hiddenType) || !ValidOptional(area)) return null;
        string full = string.Join(" + ", parts);
        if (parts.Count != 2)
            return new(Category.Level, full, Display: string.Join("\n+ ", parts));
        return area != null
            ? new(Category.Level, full, n, area, $"Level {n} in\n{area}")
            : new(Category.Level, full, Display: $"Level {n}\n+ {parts[1]}");
    }

    internal static Hint? Item(int n, string? name, int? amount = null)
    {
        if (n < 0 || !Valid(name)) return null;
        // Keep the bag count separate from the requirement. The item gets
        // the full column so Lampalite and Candleshroom align identically.
        string requirement = n == 0 ? name! : $"Level {n} + {name}";
        string display = n == 0 ? name! : $"Level {n} +\n{name}";
        if (amount is >= 0) display += $"\nIn bag: {amount}";
        return new(Category.Item, requirement, Display: display);
    }

    internal static Hint? Trait(int count, string? emotion, int? used = null)
    {
        if (count < 1) return null;
        string trait = Valid(emotion) ? emotion + " Trait" : "Trait";
        // The longest named traits in this build fit a single auto-sized row.
        // Leave the use counter and (only for a matching party member) remainder below.
        string first = trait.Length > 13 ? $"{emotion}\nTrait" : trait;
        string progress = used is >= 0 ? $"{used}/{count}" : $"{count}";
        return new(Category.Trait, $"Use {trait} {count} {(count == 1 ? "time" : "times")}",
            Display: $"{first}\n{progress} {(count == 1 ? "use" : "uses")}" + Remaining(used, count));
    }

    internal static Hint? Catch(int count, int? caught = null)
    {
        if (count < 1) return null;
        string display = caught is >= 0
            ? $"Caught\n{caught}/{count}\nin battle" + Remaining(caught, count)
            : $"Catch {count}\nAnimon\nin battle";
        return new(Category.Special, $"Catch {count} Animon in battle", Display: display);
    }

    internal static Hint? Defeat(int count, string? name, string? form, int? wins = null)
    {
        // A species name alone is ambiguous here. Keep the form, even for
        // the base variant, and cap the label at four short rows.
        if (count < 1 || !Valid(name) || !Valid(form) || name!.Length > 14 || form!.Length > 14 ||
            name.Contains('_') || form.Contains('_')) return null;
        string times = count == 1 ? "time" : "times";
        string last = $"{count} {times}";
        if (last.Length > 14) return null;
        string requirement = $"Defeat {name} ({form}) {last}";
        if (wins is >= 0 && $"{wins}/{last}".Length <= 14) last = $"{wins}/{last}";
        return new(Category.Special, requirement, Display: $"Defeat\n{name}\n{form}\n{last}");
    }

    internal static Hint? Fusion(IReadOnlyList<string> names)
    {
        // The list is conjunctive. Never show a partial recipe, ambiguous
        // translations or a list that needs more than four caption lines.
        if (names.Count is < 1 or > 3 || names.Any(n => !Valid(n) || n.Length > 12 ||
                n.Contains('_') || n.Contains('+') || n != n.Trim()) ||
            names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count) return null;
        return new(Category.Special, "Fuse with " + string.Join(" + ",names),
            Display: "Fuse with\n" + string.Join("\n+ ",names));
    }

    // This describes just the counter, never a promise that evolution is available.
    private static string Remaining(int? current, int goal) =>
        current is not > 0 ? "" : current >= goal ? "\nGoal met" : $"\n{goal - current} left";

    private static bool ValidOptional(string? value) => value == null || Valid(value);
    private static bool Valid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 80 && !value.Any(char.IsControl) &&
        value.IndexOfAny(new[] {'<', '>', '{', '}', '?', '[', ']', '_'}) == -1 &&
        !Guid.TryParse(value, out _) &&
        !value.Contains("no translation", StringComparison.OrdinalIgnoreCase) &&
        !value.Contains("missing translation", StringComparison.OrdinalIgnoreCase);

    // Strict allowlist. Do not replace masks, unknown labels, numbers from a different
    // rule, a translated UI or text already modified by another plugin.
    internal static Category? Classify(string? original)
    {
        if (string.IsNullOrWhiteSpace(original) || original.Length > 64) return null;
        string label = string.Concat(original.Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant();
        return label switch
        {
            "bylevel" or "bylevel+" or "level" or "level+" => Category.Level,
            "throughitem" or "byitem" => Category.Item,
            "throughtrait" or "bytrait" or "bytraituse" => Category.Trait,
            "special" => Category.Special,
            _ => null
        };
    }

    internal static Hint? Combine(IEnumerable<Hint?> methods)
    {
        var unique = new List<string>();
        var areas = new List<string>();
        int? commonLevel = null;
        bool onlyAreas = true;
        Category? first = null;
        Hint? firstHint = null;
        foreach (var hint in methods)
        {
            if (hint == null) return null;
            if (first.HasValue && hint.Kind != first.Value) return null;
            firstHint ??= hint;
            first ??= hint.Kind;
            commonLevel ??= hint.AreaLevel;
            if (hint.Area == null || hint.AreaLevel != commonLevel) onlyAreas = false;
            else if (!areas.Contains(hint.Area, StringComparer.Ordinal)) areas.Add(hint.Area);
            if (!unique.Contains(hint.Text, StringComparer.Ordinal)) unique.Add(hint.Text);
        }
        if (unique.Count == 1) return firstHint;
        if (onlyAreas && commonLevel.HasValue && areas.Count > 1)
            return new(Category.Level, $"Level {commonLevel} + ({string.Join(" or ", areas)})",
                Display: $"Level {commonLevel} in\n{string.Join("\nor ", areas)}");
        return first.HasValue ? new(first.Value, string.Join(" or ", unique),
            Display: string.Join("\nor ", unique)) : null;
    }
}
