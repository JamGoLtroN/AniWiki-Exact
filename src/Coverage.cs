namespace AniWikiExact;

// Test-only census of method classes in the already loaded form list.
// Count source forms, never alternatives: five map variants on one form
// contribute one source. No targets, conditions, names, IDs or player data.
internal static class Coverage
{
    private static bool finished;
    private static int attempts;

    internal static void Reset() { finished = false; attempts = 0; }

    internal static void Record()
    {
        if (finished || !Plugin.Recording) return;
        try
        {
            ++attempts;
            // Use the backing field. Do not initialize a database for a report.
            var forms = GameMaster._formDatabase?.Collection;
            int size = forms?.Count ?? 0;
            if (forms == null || size < 1)
            {
                if (attempts >= 3)
                {
                    finished = true;
                    Plugin.ReportCoverage("unavailable (no loaded list)");
                }
                return;
            }
            finished = true;
            if (size > 8192)
            {
                Plugin.ReportCoverage("unavailable (unexpected list size)");
                return;
            }

            var clock = System.Diagnostics.Stopwatch.StartNew();
            var visited = new HashSet<IntPtr>();
            var types = new HashSet<string>(StringComparer.Ordinal);
            var handlers = new HashSet<GameRules.Handler>();
            var perForm = new HashSet<GameRules.Handler>();
            var counts = new Dictionary<GameRules.Handler,int>();
            var rare = new HashSet<int>();
            var rareCounts = new SortedDictionary<int,int>();
            int all = 0, mixed = 0, none = 0, empty = 0, unreadable = 0, duplicates = 0;
            for (int i = 0; i < size; i++)
            {
                var source = forms[i];
                if (source == null || source.Pointer == IntPtr.Zero) { ++unreadable; continue; }
                if (!visited.Add(source.Pointer)) { ++duplicates; continue; }
                var list = source.Evolutions;
                if (list == null || list.Count == 0) { ++empty; continue; }
                int n = list.Count;
                if (n is < 0 or > 256) { ++unreadable; continue; }
                perForm.Clear();
                rare.Clear();
                bool invalid = false;
                for (int j = 0; j < n; j++)
                {
                    var type = list[j]?.GetIl2CppType()?.FullName;
                    if (string.IsNullOrWhiteSpace(type)) { invalid = true; continue; }
                    var handler = GameRules.Classify(type);
                    types.Add(type);
                    if (handler != GameRules.Handler.Unsupported) handlers.Add(handler);
                    else rare.Add(SpecialRules.Family(type));
                    perForm.Add(handler);
                }
                if (invalid) { ++unreadable; continue; }
                if (!perForm.Contains(GameRules.Handler.Unsupported)) ++all;
                else if (perForm.Count == 1) ++none;
                else ++mixed;
                foreach (var h in perForm) counts[h] = counts.GetValueOrDefault(h) + 1;
                foreach (var key in rare) rareCounts[key] = rareCounts.GetValueOrDefault(key) + 1;
            }
            if (forms.Count != size) { Plugin.ReportCoverage("unavailable (list changed)"); return; }
            string distribution = string.Join(",",counts.OrderBy(pair => pair.Key)
                .Select(pair => $"{pair.Key}={pair.Value}"));
            string remaining = string.Join(",",rareCounts.Select(p => $"R{p.Key}={p.Value}"));
            Plugin.ReportCoverage($"typesWithHandler={handlers.Count}/{types.Count} " +
                $"formsWithRules={all+mixed+none} allTypesHandled={all} mixed={mixed} unhandled={none} " +
                $"noRules={empty} unreadable={unreadable} duplicateRows={duplicates} " +
                $"formsByType=[{distribution}] pendingByFamily=[{remaining}] elapsedMs={clock.ElapsedMilliseconds}");
        }
        catch (Exception ex)
        {
            // A faulty or incompatible list must never block a caption or screenshot.
            finished = true;
            Plugin.ReportCoverage("unavailable (" + ex.GetType().Name + ")");
        }
    }
}
