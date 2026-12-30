namespace AniWikiExact;

internal static class GameRules
{
    // Do not call AniWikiInfo.GetEntry: one overload can insert a missing entry.
    internal static bool Known(FormData form) => KnownEntry(form._guid) != null;

    internal static AniWikiEntry? KnownEntry(string? formId)
    {
        if (!Guid.TryParse(formId, out var id) || id == Guid.Empty) return null;
        var entries = Player.PlayerState?.AniWikiInfo?.Entries;
        if (entries == null) return null;
        int n = entries.Count;
        for (int i = 0; i < n; ++i)
        {
            var e = entries[i];
            if (e != null && Guid.TryParse(e.AnimonFormGUID, out var other) && other == id)
                return e.Caught || e.CaughtLost || e.Seen || e.SeenLost ? e : null;
        }
        return null;
    }

    // The interop wrapper for a list element can be a base EvolutionMethod even
    // when the game uses a specialized subclass. Dispatch on the exact native class.
    internal enum Handler { Unsupported, Level, Parameters, Item, Trait, Catch, Defeat, Fusion }

    // Shared by rendering and the optional anonymous type tally. Classification
    // does not imply the instance has every field needed for an exact caption.
    internal static Handler Classify(string type) => type switch
    {
        nameof(EvolveByLevel) => Handler.Level,
        nameof(EvolveByLevelWithParameters) => Handler.Parameters,
        nameof(EvolveByItem) => Handler.Item,
        nameof(EvolveByTraitUsage) => Handler.Trait,
        nameof(EvolveChompuff) => Handler.Catch,
        nameof(EvolveByCimitrickDefeated) => Handler.Defeat,
        nameof(EvolveByCimitrickFusion) => Handler.Fusion,
        _ => Handler.Unsupported
    };

    internal static Hint? Read(EvolutionMethod method, string type, FormData? source, Category? single, out string fields)
    {
        fields = "";
        switch (Classify(type))
        {
            case Handler.Level:
                int level = method.Cast<EvolveByLevel>().Level;
                fields = $"level={level}";
                return Hints.Level(level);

            case Handler.Parameters:
                var p = method.Cast<EvolveByLevelWithParameters>();
                fields = $"level={p.Level},night={p.EvolveByNight},day={p.EvolveByDay}," +
                         $"weather={p.EvolveByWeather},hidden={p.EvolveByHiddenType},area={p.EvolveByArea}";
                var hint = Hints.Parameters(p.Level, p.EvolveByNight, p.EvolveByDay,
                    p.EvolveByWeather ? Weather(p.RequiredWeather) : null,
                    p.EvolveByHiddenType ? TypeName(p.RequiredHiddenType) : null,
                    p.EvolveByArea ? Location(p.RequiredArea) : null);
                if (hint != null && single == Category.Level && source != null &&
                    (p.EvolveByNight || p.EvolveByDay) && !p.EvolveByWeather && !p.EvolveByHiddenType && !p.EvolveByArea &&
                    Progress.For(source)?.Phase() is string phase &&
                    phase != (p.EvolveByNight ? "Night" : "Day"))
                    return hint with { Display = $"{hint.Label}\nNow: {phase}" };
                return hint;

            case Handler.Item:
                var item = method.Cast<EvolveByItem>();
                string? id = item.Item?.ItemGUID;
                fields = $"level={item.Level},itemRef={!string.IsNullOrEmpty(id)}";
                if (string.IsNullOrWhiteSpace(id)) return null;
                var data = GameMaster.ItemDatabase?.GetDataByGUID(id);
                if (data == null || !Matches(id,data._guid)) return null;
                string name = data.LocalizedName;
                var required = name == data.NameID ? null : Hints.Item(item.Level, name);
                if (required == null || single != Category.Item) return required;
                int? amount = Progress.For(source)?.Bag(data);
                return amount.HasValue ? Hints.Item(item.Level, name, amount) : required;

            case Handler.Trait:
                var trait = method.Cast<EvolveByTraitUsage>();
                int uses = trait.RequiredUsageCount;
                fields = $"uses={uses}";
                if (source == null || uses < 1) return Hints.Trait(uses, null);
                var emotion = source.Type1;
                fields += $",type1={emotion}";
                int? used = single == Category.Trait ? Progress.For(source)?.Counter(trait, "trait") : null;
                return Hints.Trait(uses, emotion == EmoTypes.NONE ? "" : Title(emotion), used);

            case Handler.Catch:
                var capture = method.Cast<EvolveChompuff>();
                int catches = capture.RequiredAnimonCaught;
                fields = $"catches={catches}";
                return Hints.Catch(catches, catches > 0 && single == Category.Special && source != null
                    ? Progress.For(source)?.Counter(capture, "catch") : null);

            case Handler.Fusion:
                if (single != Category.Special || source == null) return null;
                var fusion = SpecialRules.Fusion(method.Cast<EvolveByCimitrickFusion>());
                fields = fusion == null ? "recipe unavailable" : "known recipe";
                return fusion;

            case Handler.Defeat:
                // OnAnimonKill checks the defeated form's GUID. Its name must
                // never be inferred from the source or the evolution target.
                if (single != Category.Special || source == null) return null;
                var rule = method.Cast<EvolveByCimitrickDefeated>();
                int defeats = rule.RequiredDefeatCount;
                string? opponentId = rule.RequiredDefeat?.FormGUID;
                if (defeats < 1 || !Guid.TryParse(opponentId, out var guid) || guid == Guid.Empty ||
                    KnownEntry(opponentId) == null) return null;
                var opponent = GameMaster.FormDatabase?.GetDataByGUID(opponentId);
                if (opponent == null || !Guid.TryParse(opponent._guid, out var found) || found != guid) return null;
                var species = opponent.ParentData;
                if (species == null) return null;
                string speciesName = species.LocalizedSpecies;
                string variant = opponent.FormName;
                if (speciesName == species.SpeciesID) return null;
                var defeat = Hints.Defeat(defeats, speciesName, variant);
                if (defeat == null) return null;
                fields = $"defeats={defeats}";
                int? wins = Progress.For(source)?.Counter(rule, "defeat");
                return wins.HasValue ? Hints.Defeat(defeats, speciesName, variant, wins) : defeat;

            default:
                // In particular, never reduce a custom subclass to its parent's level or item.
                return null;
        }
    }

    private static string Location(MapGUIDReference? reference)
    {
        string? guid = reference?.MapGUID;
        if (string.IsNullOrWhiteSpace(guid)) return "";
        var map = GameMaster.MapDatabase?.GetDataByGUID(guid);
        if (map == null || !Matches(guid,map._guid)) return "";
        return map.LocalizedMapName ?? "";
    }

    // A database can return a fallback asset for a missing key. Its translated
    // name is not evidence that it is the requested map or evolution item.
    private static bool Matches(string requested, string? resolved) =>
        Guid.TryParse(requested,out var expected) && expected != Guid.Empty &&
        Guid.TryParse(resolved,out var actual) && actual == expected;

    private static string TypeName(EleTypes type) => type == EleTypes.NONE ? "" : Title(type);

    private static string Title<T>(T value) where T : struct, Enum
    {
        var name = Enum.GetName(value);
        return name == null ? "" : name[..1] + name[1..].ToLowerInvariant();
    }

    private static string Weather(Weathers value) => value switch
    {
        Weathers.HarshSun => "Harsh sun",
        Weathers.HeavyRain => "Heavy rain",
        Weathers.SandStorm => "Sandstorm",
        Weathers.AshesRain => "Ashes rain",
        _ => Enum.GetName(value) ?? ""
    };
}
