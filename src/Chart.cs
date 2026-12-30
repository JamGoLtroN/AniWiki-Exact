using TMPro;
using UnityEngine;

namespace AniWikiExact;

// One BuildGraph call owns this evidence. Do not retain references across cards,
// infer links by species name, or look up undiscovered forms in the database.
internal sealed class Chart
{
    [ThreadStatic] private static Chart? current;
    private readonly IntPtr panel;
    private readonly Dictionary<IntPtr,string> next = new();
    private int rank = -1;
    private readonly List<TextMeshProUGUI> captions = new();
    private string context = "";

    private Chart(EvolutionSection target) { panel = target.Pointer; }

    internal static void Begin(EvolutionSection __instance, out Chart? __state)
    {
        __state = current;
        current = null;
        if (__instance != null) current = new Chart(__instance);
    }

    internal static void Finish(EvolutionSection __instance, FormData __0, Chart? __state)
    {
        var chart = Here(__instance);
        current = __state;
        if (chart == null) return;
        if (Plugin.Recording)
        {
            try { chart.DescribePage(__instance, __0); }
            catch (Exception ex) { Plugin.Once("Optional chart report: " + ex.GetType().Name, true); }
            if (chart.rank == 2) Coverage.Record();
            // Cancel a pending shot from the previous page when the new graph is empty.
            if (chart.rank < 0) chart.rank = 0;
        }
        if (chart.rank >= 0) Plugin.Rendered(__instance, chart.rank, chart.captions.ToArray(), chart.context);
    }

    // BuildGraph receives the selected page. The first arrow may instead
    // belong to an earlier form. Resolve the name only for a seen page.
    private void DescribePage(EvolutionSection section, FormData selected)
    {
        var placeholder = section.Placeholder;
        bool masked = placeholder != null && placeholder.enabled && placeholder.gameObject.activeSelf;
        bool open = section.Container != null && section.Container.gameObject.activeSelf;
        if (masked || !open)
        {
            rank = 0;
            context = "";
            captions.Clear();
        }
        if (selected == null || GameRules.KnownEntry(selected._guid) is not { } entry) return;
        string page = Plugin.Clean(selected.ParentData?.LocalizedSpecies) + "/" + Plugin.Clean(selected.FormName);
        if (rank == 2)
        {
            if (!page.StartsWith("-/",StringComparison.Ordinal) && !page.EndsWith("/-",StringComparison.Ordinal))
                context = page;
            return;
        }

        // No rules, targets, counters, hidden names or placeholder contents.
        // These are observations only. The game makes the actual unlock decision.
        string state = masked ? "placeholder visible" : !open ? "container closed" :
            rank < 0 ? "no arrows created" : rank == 0 ? "arrows unavailable" : "no eligible caption";
        Plugin.ReportState($"{page} | {state} | knowledge={entry.KnowledgeLevel} target={section.KnowledgeLevelTarget}");
    }

    internal static void Clear() => current = null;
    private static Chart? Here(EvolutionSection section) =>
        current != null && section != null && current.panel == section.Pointer ? current : null;

    internal static void NoteLink(EvolutionSection section, RectTransform arrows, FormData target, string source)
    {
        var chart = Here(section);
        if (chart == null || section.ArrowSection1 == null || section.ArrowSection1.Pointer != arrows.Pointer) return;
        chart.next[target.Pointer] = source;
    }

    internal static string? KnownParent(EvolutionSection section, RectTransform arrows, FormData form)
    {
        var chart = Here(section);
        if (chart == null || section.ArrowSection2 == null || section.ArrowSection2.Pointer != arrows.Pointer) return null;
        return chart.next.TryGetValue(form.Pointer, out var source) ? source : null;
    }

    internal static void Notify(EvolutionSection section, int priority, List<TextMeshProUGUI> labels, string name)
    {
        var chart = Here(section);
        if (chart == null) { Plugin.Rendered(section, priority, labels.ToArray(), name); return; }
        // Keep eligible visible captions in graph order, including repeated levels.
        if (priority == 2) chart.captions.AddRange(labels);
        // A later hidden column must not cancel an earlier, readable caption.
        if (priority <= chart.rank) return;
        chart.rank = priority;
        chart.context = name;
    }
}
