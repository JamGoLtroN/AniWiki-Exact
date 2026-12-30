namespace AniWikiExact;

// A fresh, unique match is required before ANY contextual line can be read.
// This object exists only while rendering one arrow. Never reuse it across cards.
internal sealed class Progress
{
    private readonly Animon member;
    private Progress(Animon member) { this.member = member; }

    internal static Progress? For(FormData? form)
    {
        try
        {
            // Hidden middle forms have no public source. No lookup is allowed.
            if (form == null || !Guid.TryParse(form._guid, out var guid) || guid == Guid.Empty)
                return null;
            var party = Player.Party;
            if (party == null) return null;
            Animon? match = null;
            int members = party.Count;
            for (int i = 0; i < members; ++i)
            {
                var candidate = party[i];
                if (candidate == null) continue;
                // Compare exact forms, never species names or evolution families.
                // Avoid the lazy FormData getter and its database fallback.
                var cached = candidate.formData;
                bool same = cached != null && cached.Pointer == form.Pointer;
                bool hasId = Guid.TryParse(candidate._formData, out var id) && id != Guid.Empty;
                if (cached != null && hasId && same != (id == guid)) return null;
                if (!same && !(hasId && id == guid)) continue;
                if (match != null) return null;
                match = candidate;
            }
            return match == null ? null : new Progress(match);
        }
        catch (Exception ex)
        {
            Skip("party read " + ex.GetType().Name);
            return null;
        }
    }

    internal int? Bag(ItemData item)
    {
        try
        {
            var inventory = Player.Inventory;
            if (inventory == null) return Skip("bag unavailable");
            int amount = inventory.GetAmount(item);
            if (amount < 0) return Skip("invalid bag amount");
            Plugin.Once("Bag count available.");
            return amount;
        }
        catch (Exception ex) { return Skip("bag read " + ex.GetType().Name); }
    }

    // All supported counters have exactly one method-specific tracking key.
    // The returned default is not evidence that the player has zero progress.
    internal int? Counter(EvolutionMethod method, string kind)
    {
        try
        {
            var values = member.EvolutionDatas;
            if (values == null || values.Count == 0) return Skip("no saved counters in party");
            var tracked = method.GetTrackedEvolutionParameters();
            if (tracked == null || tracked.Count != 1) return Skip("ambiguous " + kind + " key");
            int? result = null;
            int count = values.Count;
            for (int i = 0; i < count; ++i)
            {
                var row = values[i];
                string? key = row?.Key;
                if (string.IsNullOrEmpty(key) || !tracked.ContainsKey(key)) continue;
                if (result.HasValue) return Skip("duplicate " + kind + " counters");
                var value = row!.Value;
                if (value == null) return Skip("empty " + kind + " counter");
                long number;
                switch (value.GetIl2CppType()?.FullName)
                {
                    case "System.Int32": number = value.Unbox<int>(); break;
                    case "System.Int64": number = value.Unbox<long>(); break;
                    default: return Skip("unsupported " + kind + " counter");
                }
                if (number is < 0 or > int.MaxValue) return Skip("invalid " + kind + " count");
                result = (int)number;
            }
            if (!result.HasValue) return Skip("no matching " + kind + " counter in party");
            Plugin.Once($"Progress available: {kind} from party.");
            return result;
        }
        catch (Exception ex) { return Skip(kind + " read " + ex.GetType().Name); }
    }

    internal string? Phase()
    {
        try
        {
            if (DaylightController.Instance == null) return null;
            bool morning = DaylightController.IsMorningTime();
            bool evening = DaylightController.IsEveningTime();
            if (morning && evening) return null;
            if (morning) return "Morning";
            if (evening) return "Evening";
            bool day = DaylightController.IsDayTime(false);
            bool night = DaylightController.IsNightTime(false);
            return day == night ? null : day ? "Day" : "Night";
        }
        catch (Exception ex) { Skip("clock read " + ex.GetType().Name); return null; }
    }

    private static int? Skip(string reason)
    {
        Plugin.Once("Progress omitted: " + reason + ".");
        return null;
    }
}
