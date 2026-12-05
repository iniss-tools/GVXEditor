using System.Globalization;
using GVXEditor.Properties;
using ToolsCore.Iniss.Comparison;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Porovnanie dvoch opisanych grafikonov INISS2. Polozka vysledku je vlak (cislo a druh); jeho varianty sa sparuju podla
/// dni, ked platia (pri roznych obdobiach podla dni v tyzdni), a pridana alebo zrusena varianta je zmena vlaku. Nastavenia
/// sa paruju podla kluca (so stanicou), kod sa porovna bez podrobnosti po riadkoch.
/// </summary>
internal static class GrafikonComparer
{
    /// <summary>
    /// Zmeny z povodneho na novy grafikon.
    /// </summary>
    public static CompareResult Compare(GrafikonDescription oldGrafikon, GrafikonDescription newGrafikon)
    {
        ArgumentNullException.ThrowIfNull(oldGrafikon);
        ArgumentNullException.ThrowIfNull(newGrafikon);

        var items = new List<CompareItem>();
        items.AddRange(CompareTrains(oldGrafikon.Trains, newGrafikon.Trains));
        foreach (var area in newGrafikon.Settings.Select(entry => entry.Area).Concat(oldGrafikon.Settings.Select(entry => entry.Area)).Distinct())
        {
            items.AddRange(EntityComparison.ByKey(area,
                    oldGrafikon.Settings.Where(entry => entry.Area == area),
                    newGrafikon.Settings.Where(entry => entry.Area == area),
                    entry => entry.Key, entry => entry.Title, entry => entry.Fields, entry => entry.Target, entry => entry.Stations)
                .Select(SummarizeCode));
        }

        return new CompareResult(oldGrafikon.Name, newGrafikon.Name, items);
    }

    private static IEnumerable<CompareItem> CompareTrains(IReadOnlyList<TrainEntry> olds, IReadOnlyList<TrainEntry> news)
    {
        var oldByKey = olds.ToDictionary(entry => entry.Key, StringComparer.Ordinal);
        var newKeys = news.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
        var area = Resources.Compare_AreaTrain;

        foreach (var entry in news)
        {
            if (!oldByKey.TryGetValue(entry.Key, out var old))
            {
                yield return new CompareItem(ChangeKind.Added, area, entry.Title, Whole(entry, added: true)) { Target = entry.Target, Stations = entry.Stations };
                continue;
            }

            var changes = new List<FieldChange>(EntityComparison.Fields(old.Fields, entry.Fields));
            changes.AddRange(CompareVariants(old.Variants, entry.Variants));
            if (changes.Count > 0)
            {
                yield return new CompareItem(ChangeKind.Changed, area, entry.Title, changes)
                    { Target = entry.Target, Stations = entry.Stations.Union(old.Stations).ToList() };
            }
        }

        foreach (var old in olds.Where(entry => !newKeys.Contains(entry.Key)))
            yield return new CompareItem(ChangeKind.Removed, area, old.Title, Whole(old, added: false)) { Stations = old.Stations };
    }

    private static List<FieldChange> Whole(TrainEntry entry, bool added)
    {
        var multi = entry.Variants.Count > 1;
        var changes = new List<FieldChange>(EntityComparison.Whole(entry.Fields, added));
        changes.AddRange(entry.Variants.SelectMany(variant => EntityComparison.Whole(variant.Fields, added, Prefix(variant, multi))));
        return changes;
    }

    // varianty vlaku: dvojice od najpodobnejsich dni (pri zhode aj odchod a trasa), nesparovana varianta je pridana alebo zrusena
    private static List<FieldChange> CompareVariants(IReadOnlyList<VariantEntry> olds, IReadOnlyList<VariantEntry> news)
    {
        var pairs = Pairing.Match(olds, news, (a, b) => DaySimilarity.Score(a.Days, (a.From, a.To), b.Days, (b.From, b.To))
                                                       + (a.Departure == b.Departure ? 0.01 : 0) + (a.Route == b.Route ? 0.01 : 0));
        var multi = olds.Count > 1 || news.Count > 1;
        var changes = new List<FieldChange>();
        var pairedOld = pairs.Select(pair => pair.Old).ToHashSet();
        var pairedNew = pairs.ToDictionary(pair => pair.New, pair => pair.Old);

        for (var n = 0; n < news.Count; n++)
        {
            changes.AddRange(pairedNew.TryGetValue(n, out var o)
                ? EntityComparison.Fields(olds[o].Fields, news[n].Fields, Prefix(news[n], multi))
                : EntityComparison.Whole(news[n].Fields, added: true, Prefix(news[n], multi)));
        }

        for (var o = 0; o < olds.Count; o++)
        {
            if (!pairedOld.Contains(o))
                changes.AddRange(EntityComparison.Whole(olds[o].Fields, added: false, Prefix(olds[o], multi)));
        }

        return changes;
    }

    private static string Prefix(VariantEntry variant, bool multi) =>
        multi ? string.Format(CultureInfo.CurrentCulture, Resources.Compare_VariantPrefix, variant.Number) : "";

    // kod sa vo vysledku ukaze poctom riadkov - cely text by sa do bunky nezmestil
    private static CompareItem SummarizeCode(CompareItem item)
    {
        var code = Resources.Compare_Code;
        if (!item.Changes.Any(change => change.Field == code))
            return item;

        var changes = item.Changes.Select(change =>
        {
            if (change.Field != code)
                return change;
            var oldLines = Lines(change.Old);
            var newLines = Lines(change.New);
            var oldText = change.Old.Length == 0 ? "" : string.Format(CultureInfo.CurrentCulture, Resources.Compare_CodeLines, oldLines);
            var newText = change.New.Length == 0
                ? ""
                : string.Format(CultureInfo.CurrentCulture, oldLines == newLines && change.Old.Length > 0 ? Resources.Compare_CodeChanged : Resources.Compare_CodeLines,
                    newLines);
            return change with { Old = oldText, New = newText };
        }).ToList();
        return item with { Changes = changes };
    }

    private static int Lines(string text) => text.Length == 0 ? 0 : text.TrimEnd('\r', '\n').Split('\n').Length;
}
