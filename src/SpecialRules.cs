namespace AniWikiExact;

internal static class SpecialRules
{
    // OnAnimonFusion checks All(required) against Any(material) by species
    // GUID. Do not mix in forms, inventory, party members or the evolution
    // target. Check the whole list before requesting even the first name.
    internal static Hint? Fusion(EvolveByCimitrickFusion rule)
    {
        var materials = rule.RequiredMaterials;
        if (materials == null || materials.Count is < 1 or > 3) return null;
        int count = materials.Count;
        var ids = new List<(string key, Guid id)>(count);
        for (int i = 0; i < count; ++i)
        {
            string? key = materials[i]?.AnimonGUID;
            if (!Guid.TryParse(key, out var guid) || guid == Guid.Empty ||
                ids.Any(pair => pair.id == guid) || !KnownSpecies(guid)) return null;
            ids.Add((key, guid));
        }
        var names = new List<string>(count);
        foreach (var (key,id) in ids)
        {
            string? name = SpeciesName(key,id);
            if (name == null) return null;
            names.Add(name);
        }
        return Hints.Fusion(names);
    }

    // Opaque keys keep species names out of the global test census. IDs are
    // stable between builds, and never written next to a player/target ID.
    internal static int Family(string? type) => type switch
    {
        nameof(EvolveByLevelPinchop) => 1,
        nameof(EvolveChagmaLuck) => 2,
        nameof(EvolveByItemToypette) => 3,
        nameof(EvolveByLevelMinube) => 4,
        nameof(EvolveByLevelKinedge) => 5,
        nameof(EvolveByLevelQuidvil) => 6,
        _ => 0
    };

    internal static bool ProbeFor(string? type, Category? category) => Family(type) switch
    {
        3 => category is Category.Special or Category.Item,
        1 or 2 or 4 or 5 or 6 => category is Category.Special or Category.Level,
        _ => false
    };

    // Diagnostics only on a known, open, single-method arrow in frame tests.
    // A configured field alone is not evidence that the game uses that field.
    internal static bool Observe(EvolutionMethod method, string context, string label)
    {
        string? type = method.GetIl2CppType()?.FullName;
        if (!Plugin.Recording || !ProbeFor(type,Hints.Classify(label))) return false;
        string details;
        try
        {
            if (type == nameof(EvolveByLevelPinchop))
            {
                var rule = method.Cast<EvolveByLevelPinchop>();
                string? id = rule.Animon?.AnimonGUID;
                details = $"configuredLevel={rule.Level},partner={KnownPartner(id)}";
            }
            else if (type == nameof(EvolveChagmaLuck))
            {
                var rule = method.Cast<EvolveChagmaLuck>();
                details = $"requiredHits={rule.RequiredHitCount},trackedFields={rule.GetTrackedEvolutionParameters()?.Count}";
            }
            else if (type == nameof(EvolveByItemToypette))
            {
                var rule = method.Cast<EvolveByItemToypette>();
                details = $"configuredLevel={rule.Level},forms={rule.RequiredForms?.Count},itemRef={!string.IsNullOrEmpty(rule.Item?.ItemGUID)}";
            }
            else if (type == nameof(EvolveByLevelMinube))
            {
                var rule = method.Cast<EvolveByLevelMinube>();
                details = $"configuredLevel={rule.Level},forms={rule.RequiredForms?.Count}";
            }
            else if (type == nameof(EvolveByLevelKinedge))
                details = $"configuredLevel={method.Cast<EvolveByLevelKinedge>().Level}";
            else if (type == nameof(EvolveByLevelQuidvil))
                details = $"configuredLevel={method.Cast<EvolveByLevelQuidvil>().Level}";
            else return false;
        }
        catch (Exception ex) { details = "read unavailable " + ex.GetType().Name; }
        Plugin.Once($"{context} kept: '{Plugin.Clean(label)}' {type}({details}).");
        return true;
    }

    // Species names are resolved only for partners already known to the player.
    // Do not log ids or consult the database for unknown partners.
    private static string KnownPartner(string? id)
    {
        if (!Guid.TryParse(id, out var guid) || guid == Guid.Empty) return "unresolved";
        if (!KnownSpecies(guid)) return "unknown";
        return Plugin.Clean(SpeciesName(id,guid) ?? "unresolved");
    }

    private static bool KnownSpecies(Guid guid)
    {
        var entries = Player.PlayerState?.AniWikiInfo?.Entries;
        if (entries == null) return false;
        int count = entries.Count;
        for (int i = 0; i < count; ++i)
        {
            var entry = entries[i];
            if (entry == null || !(entry.Seen || entry.Caught || entry.SeenLost || entry.CaughtLost) ||
                !Guid.TryParse(entry.AnimonGUID, out var other) || other != guid) continue;
            return true;
        }
        return false;
    }

    private static string? SpeciesName(string id, Guid guid)
    {
        var data = GameMaster.MonsterDatabase?.GetDataByGUID(id);
        if (data == null || !Guid.TryParse(data._guid, out var found) || found != guid) return null;
        string name = data.LocalizedSpecies;
        if (string.IsNullOrWhiteSpace(name) || name == data.SpeciesID || Guid.TryParse(name, out _)) return null;
        return name;
    }
}
