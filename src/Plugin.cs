using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AniWikiExact;

[BepInPlugin(Id, "AniWiki Exact", Version)]
public sealed class Plugin : BasePlugin
{
    internal const string Id = "jamgoltron.lumentale.aniwikiexact";
    internal const string Version = "0.2.0";
    private readonly Harmony harmony = new(Id);
    private static ManualLogSource log = null!;
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);
    private static readonly HashSet<string> chartStates = new(StringComparer.Ordinal);

    public override void Load()
    {
        log = Log;
        var target = typeof(EvolutionSection).GetMethod(nameof(EvolutionSection.CreateEvolutionsForData),
            new[] { typeof(FormData), typeof(RectTransform), typeof(RectTransform) });
        if (target == null)
        {
            log.LogWarning("No matching evolution UI method. AniWiki left unchanged.");
            return;
        }
        harmony.Patch(target, new HarmonyMethod(typeof(Arrows), nameof(Arrows.Before)),
                              new HarmonyMethod(typeof(Arrows), nameof(Arrows.After)));
        log.LogInfo($"v{Version} loaded. Hooked EvolutionSection.CreateEvolutionsForData.");
        try
        {
            var graph = typeof(EvolutionSection).GetMethod(nameof(EvolutionSection.BuildGraph), new[] {typeof(FormData)});
            if (graph == null) throw new MissingMethodException("EvolutionSection.BuildGraph");
            harmony.Patch(graph, new HarmonyMethod(typeof(Chart), nameof(Chart.Begin)),
                                 new HarmonyMethod(typeof(Chart), nameof(Chart.Finish)));
            log.LogInfo("Chart grouping enabled. Only explicit second-step captions are eligible.");
        }
        catch (Exception ex) { Once("Chart grouping unavailable: " + Clean(ex.Message), true); }
    }

    public override bool Unload()
    {
        harmony.UnpatchSelf();
        Chart.Clear();
        Coverage.Reset();
        reported.Clear();
        chartStates.Clear();
        return true;
    }

    // Test mode also records the game's original visible caption on a supported probe.
    internal static bool Recording => AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.3")
        is Action<EvolutionSection,int,TextMeshProUGUI[],string>;

    internal static void Rendered(EvolutionSection panel, int priority, TextMeshProUGUI[] captions, string name)
    {
        try
        {
            if (AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.3") is Action<EvolutionSection,int,TextMeshProUGUI[],string> listener3)
                listener3(panel, priority, captions, name);
            else if (AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.2") is Action<EvolutionSection,int,TextMeshProUGUI?,string> listener2)
                listener2(panel, priority, captions.FirstOrDefault(), name);
            else if (AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.1") is Action<EvolutionSection,int> listener)
                listener(panel, priority);
        }
        catch (Exception ex) { Once("Optional frame callback: " + ex.GetType().Name, true); }
    }

    internal static void Once(string line, bool warning = false)
    {
        // Keep ordinary launches quiet. The manager's frame listeners opt in
        // to per-card diagnostics. Always preserve warnings and startup status.
        if (!warning && !Recording &&
            AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.2") is not Action<EvolutionSection,int,TextMeshProUGUI?,string> &&
            AppDomain.CurrentDomain.GetData("LumenTale.AniWikiFrames.Rendered.1") is not Action<EvolutionSection,int>) return;
        if (reported.Count >= 140 || !reported.Add(line)) return;
        if (warning) log.LogWarning(line);
        else log.LogInfo(line);
    }

    // Keep card diagnostics separate so browsing lots of entries cannot use up
    // the budget for rule and error messages.
    internal static void ReportState(string line)
    {
        if (chartStates.Count < 256 && chartStates.Add(line)) log.LogInfo("Chart state " + line);
    }

    internal static void ReportCoverage(string summary) =>
        log.LogInfo("Rule coverage (types only) " + summary);

    internal static string Clean(string? value) =>
        string.IsNullOrEmpty(value) ? "-" : new string(value.Take(85).Select(c => char.IsControl(c) ? ' ' : c).ToArray());
}

internal static class Arrows
{
    internal readonly record struct Start(int Arrow, int Body, bool Ready);

    // Harmony passes the three original arguments in order: data, arrowSection, evolutionSection.
    // Count only new children: a column can contain arrows for more than one source form.
    internal static void Before(RectTransform __1, RectTransform __2, out Start __state)
    {
        __state = default;
        try
        {
            if (__1 != null && __2 != null) __state = new(__1.childCount, __2.childCount, true);
        }
        catch (Exception ex) { Error("before", ex); }
    }

    internal static void After(EvolutionSection __instance, FormData __0, RectTransform __1,
                               RectTransform __2, Start __state)
    {
        try
        {
            if (!__state.Ready || __instance == null || __0 == null || __1 == null || __2 == null) return;
            int priority = -1;
            var labels = new List<TextMeshProUGUI>();
            string name = "";
            try { Inspect(__instance, __0, __1, __2, __state, ref priority, labels, ref name); }
            finally { if (priority >= 0) Chart.Notify(__instance, priority, labels, name); }
        }
        catch (Exception ex) { Error("after", ex); }
    }

    private static void Inspect(EvolutionSection section, FormData source, RectTransform arrows,
                                RectTransform bodies, Start start, ref int priority,
                                List<TextMeshProUGUI> labels, ref string name)
    {
        int added = arrows.childCount - start.Arrow, targets = bodies.childCount - start.Body;
        Plugin.Once($"Game application={Plugin.Clean(Application.version)} build={Plugin.Clean(GameMaster.build_version)}");
        if (added == 0 && targets == 0) return;
        priority = 0;
        // The game has already made its knowledge check. Never activate anything.
        if (section.Container == null || !section.Container.gameObject.activeSelf || !arrows.gameObject.activeSelf ||
            (section.Placeholder != null && section.Placeholder.enabled && section.Placeholder.gameObject.activeSelf))
        {
            Plugin.Once("Kept original: section closed or placeholder active.");
            return;
        }
        bool known = GameRules.Known(source);
        string? parent = known ? null : Chart.KnownParent(section, arrows, source);
        if (!known && parent == null)
        {
            Plugin.Once("Kept original: no seen entry for source form.");
            return;
        }

        priority = 1;
        string form = known
            ? Plugin.Clean(source.ParentData?.LocalizedSpecies) + "/" + Plugin.Clean(source.FormName)
            : parent + " step 2";
        var list = source.Evolutions;
        if (list == null || list.Count == 0) return;
        var groups = new List<List<EvolutionMethod>>();
        var index = new Dictionary<IntPtr, int>();
        // CreateEvolutionsForData builds a first-seen list by target FormData, not by species.
        int count = list.Count;
        for (int i = 0; i < count; ++i)
        {
            EvolutionMethod method = list[i];
            var target = method?.EvolutionTarget;
            if (method == null || target == null || target.Pointer == IntPtr.Zero)
            {
                Plugin.Once($"{form} kept: missing target at {i}.");
                return;
            }
            if (!index.TryGetValue(target.Pointer, out int slot))
            {
                index.Add(target.Pointer, slot = groups.Count);
                groups.Add(new());
            }
            groups[slot].Add(method);
        }
        if (groups.Count != added || added != targets)
        {
            Plugin.Once($"{form} kept: rules={count} groups={groups.Count} arrows={added} bodies={targets}.", true);
            return;
        }

        for (int i = 0; i < groups.Count; i++)
        {
            try
            {
                var root = arrows.GetChild(start.Arrow + i);
                var label = Update(root, source, groups[i], $"{form} [{i+1}/{groups.Count}]", !known, out bool originalOnly);
                if (label != null)
                {
                    labels.Add(label);
                    priority = 2;
                    name = parent ?? form;
                    if (known && !originalOnly) Chart.NoteLink(section, arrows, groups[i][0].EvolutionTarget!, form);
                }
            }
            catch (Exception ex) { Error($"arrow {form} #{i+1}", ex); }
        }
    }

    private static TextMeshProUGUI? Update(Transform root, FormData source, List<EvolutionMethod> group,
                                           string context, bool linked, out bool originalOnly)
    {
        originalOnly = false;
        if (root == null || !root.gameObject.activeSelf) return null;
        // Check the caption before consulting any conditions, including for diagnostics.
        var texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        TextMeshProUGUI? caption = null;
        string original = "";
        foreach (var t in texts)
        {
            if (t == null || !t.enabled || !ActivePath(t.transform, root)) continue;
            string label = t.text;
            if (Hints.Classify(label) == null)
            {
                if (!linked) original = Plugin.Clean(label);
                continue;
            }
            if (caption != null)
            {
                Plugin.Once(context + " kept: ambiguous labels.");
                return null;
            }
            caption = t;
        }
        if (caption == null)
        {
            Plugin.Once($"{context} kept: TMP={texts.Length} unmatched='{original}'.");
            return null;
        }

        string before = caption.text;
        var kind = Hints.Classify(before);
        if (!linked && group.Count == 1 && Plugin.Recording &&
            SpecialRules.Observe(group[0], context, before))
        {
            originalOnly = true;
            return caption;
        }
        if (linked)
        {
            // This middle portrait may still be a '?'. Require the exact public
            // method on this arrow and never use the middle form's name or type.
            string? expected = kind switch
            {
                Category.Level => before.Contains('+') ? nameof(EvolveByLevelWithParameters) : nameof(EvolveByLevel),
                Category.Item => nameof(EvolveByItem),
                Category.Trait => nameof(EvolveByTraitUsage),
                _ => null
            };
            if (expected == null || group.Any(m => m.GetIl2CppType()?.FullName != expected))
            {
                Plugin.Once(context + " kept: second step lacks an exact visible match.");
                return null;
            }
        }
        var hints = new List<Hint?>();
        var diagnostics = new List<string>();
        foreach (var m in group)
        {
            string type = m.GetIl2CppType()?.FullName ?? "(unknown)";
            // A bare level would discard the extra condition advertised by
            // a public '+' label. Do not downgrade it on a data mismatch.
            if (kind == Category.Level && before.Contains('+') && type == nameof(EvolveByLevel))
            {
                Plugin.Once(context + " kept: composite label with only a plain level.");
                return null;
            }
            hints.Add(GameRules.Read(m, type, linked ? null : source, group.Count == 1 ? kind : null, out string fields));
            diagnostics.Add(type + "(" + fields + ")");
        }
        var hint = Hints.Combine(hints);
        string info = context + " " + string.Join(" | ", diagnostics);
        if (hint == null)
        {
            Plugin.Once(info + " kept: unsupported or incomplete.");
            // A visible, unresolved original is useful during frame testing,
            // including rare Level+ and Item rules sharing a destination.
            if (!linked && Plugin.Recording && (kind == Category.Special ||
                group.Any(m => SpecialRules.ProbeFor(m.GetIl2CppType()?.FullName,kind))))
            {
                originalOnly = true;
                return caption;
            }
            return null;
        }
        if (kind != hint.Kind)
        {
            Plugin.Once($"{context} kept: '{Plugin.Clean(before)}' disagrees with {hint.Kind}.");
            return null;
        }
        if (hint.Text == before) return null;
        string displayText = hint.Label;
        try { CaptionStyle.Apply(caption, displayText, hint.Kind == Category.Trait); }
        catch (Exception ex) { Error("caption layout", ex); displayText = hint.Text; }
        caption.text = displayText;
        Plugin.Once($"{info} '{Plugin.Clean(before)}' -> '{Plugin.Clean(hint.Text)}'");
        return caption;
    }

    private static bool ActivePath(Transform? node, Transform root)
    {
        for (; node != null; node = node.parent)
        {
            if (!node.gameObject.activeSelf) return false;
            if (node.Pointer == root.Pointer) return true;
        }
        return false;
    }

    private static void Error(string step, Exception ex) =>
        Plugin.Once($"{step}: {ex.GetType().Name} {Plugin.Clean(ex.Message)}", true);
}
