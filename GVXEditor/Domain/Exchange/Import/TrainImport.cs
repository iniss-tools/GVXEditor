using GVXEditor.Domain.Editing;
using GVXEditor.Domain.Stations;
using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Naimportovane vlaky v grafikone. Vlak z tabulky sa paruje s vlakom grafikonu podla hodnoty stlpca Vlak
/// (<see cref="RouteTable.TrainKeys" />, druhy vlak s rovnakym cislom <c>964 (2)</c>); ked ma hodnotu grafikon alebo
/// tabulka viackrat, aj podla obdobia platnosti. Zaznamy
/// stanic sa menia len tie, ktore tabulka ma (kolaje, jazyky); zaznamy upravene obsluhou na den ostanu.
/// </summary>
internal static class TrainImport
{
    /// <summary>
    /// Grafikon s vlakmi z tabulky.
    /// </summary>
    /// <param name="group">grafikon s nacitanym GV.XML</param>
    /// <param name="trains">vlaky z tabulky bez chyb</param>
    /// <param name="mode">doplnenie alebo nahradenie vsetkych vlakov</param>
    public static ImportResult Apply(GroupDocument group, IReadOnlyList<ImportedTrain> trains, ImportMode mode)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(trains);
        var timetable = group.Timetable ?? throw new InvalidOperationException("Grafikon nema nacitany GV.XML.");

        var targets = Pair(timetable.Trains, trains);
        int added = 0, replaced = 0, unchanged = 0;
        List<GvTrain> result;
        var removed = new List<GvTrain>();

        if (mode == ImportMode.Update)
        {
            result = [.. timetable.Trains];
            for (var i = 0; i < trains.Count; i++)
            {
                if (targets[i] is not { } index)
                {
                    result.Add(trains[i].Train);
                    added++;
                }
                else if (TimetableEditing.SameTrain(timetable.Trains[index], trains[i].Train))
                {
                    unchanged++;
                }
                else
                {
                    result[index] = trains[i].Train;
                    replaced++;
                }
            }
        }
        else
        {
            result = [];
            for (var i = 0; i < trains.Count; i++)
            {
                if (targets[i] is { } index && TimetableEditing.SameTrain(timetable.Trains[index], trains[i].Train))
                {
                    result.Add(timetable.Trains[index]);
                    unchanged++;
                }
                else
                {
                    result.Add(trains[i].Train);
                    if (targets[i] is null)
                        added++;
                    else
                        replaced++;
                }
            }

            var paired = targets.OfType<int>().ToHashSet();
            removed.AddRange(timetable.Trains.Where((_, index) => !paired.Contains(index)));
        }

        var updated = result.Count == timetable.Trains.Count && result.Zip(timetable.Trains).All(pair => ReferenceEquals(pair.First, pair.Second))
            ? group
            : group with { Timetable = timetable with { Trains = result } };

        foreach (var records in trains.SelectMany(train => train.Records))
            updated = ApplyRecords(updated, records);

        return new ImportResult(updated, added, replaced, unchanged, removed);
    }

    /// <summary>
    /// Vlak grafikonu pre kazdy vlak z tabulky (poradie v GV.XML); <see langword="null" /> = novy vlak. Cislo, ktore ma
    /// grafikon aj tabulka raz, sa sparuje bez ohladu na obdobie; inak vlaky s rovnakym obdobim v poradi.
    /// </summary>
    public static int?[] Pair(IReadOnlyList<GvTrain> existing, IReadOnlyList<ImportedTrain> trains)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(trains);

        var targets = new int?[trains.Count];
        var keys = RouteTable.TrainKeys(existing);
        foreach (var group in Enumerable.Range(0, trains.Count).GroupBy(i => trains[i].Key, StringComparer.Ordinal))
        {
            var candidates = Enumerable.Range(0, existing.Count).Where(index => keys[index] == group.Key).ToList();
            var imported = group.ToList();
            if (candidates.Count == 1 && imported.Count == 1)
            {
                targets[imported[0]] = candidates[0];
                continue;
            }

            foreach (var i in imported)
            {
                var train = trains[i].Train;
                var match = candidates.FindIndex(index => existing[index].From == train.From && existing[index].To == train.To);
                if (match < 0)
                    continue;
                targets[i] = candidates[match];
                candidates.RemoveAt(match);
            }
        }

        return targets;
    }

    /// <summary>
    /// Po nahradeni vsetkych vlakov odstrani zaznamy stanic, vyluky a odklony vlakov, ktore tabulka nemala, ak ich ziadny vlak
    /// nepouziva.
    /// </summary>
    /// <param name="group">grafikon po importe</param>
    /// <param name="removed">vlaky, ktore z grafikonu zmizli</param>
    /// <returns>grafikon bez zaznamov a pocet odstranenych zaznamov</returns>
    public static (GroupDocument Group, int Removed) RemoveUnused(GroupDocument group, IEnumerable<GvTrain> removed)
    {
        ArgumentNullException.ThrowIfNull(removed);
        var count = 0;
        foreach (var train in removed)
        {
            (group, var removedRecords) = TrainNumbers.RemoveUnused(group, train);
            count += removedRecords;
        }

        return (group, count);
    }

    // kolaje a jazyky cisla v stanici z tabulky; zaznam rovnaky ako v subore ostane ten isty objekt (subor sa nezapise)
    private static GroupDocument ApplyRecords(GroupDocument group, ImportedRecords records)
    {
        var index = -1;
        for (var i = 0; i < group.Stations.Count; i++)
        {
            if (group.Stations[i].Station.Station == records.Station)
            {
                index = i;
                break;
            }
        }

        if (index < 0 || group.Stations[index].Files is not { } files)
            return group;

        var number = records.Number;
        var updated = files;
        if (records.Positions is { } positions)
        {
            bool Mine(TrainPosition record) => record.Train == number && !record.EditedForDay;
            var replacement = Reuse(files.Positions.Where(Mine).ToList(), positions, SamePosition);
            updated = updated with { Positions = RecordLists.Replace(files.Positions, Mine, replacement, RecordEquality.Same) };
        }

        if (records.Languages is { } languages)
        {
            bool Mine(TrainLanguages record) => record.Number == number && !record.EditedForDay;
            var replacement = Reuse(files.Languages.Where(Mine).ToList(), languages, SameLanguages);
            updated = updated with { Languages = RecordLists.Replace(files.Languages, Mine, replacement, RecordEquality.Same) };
        }

        return ReferenceEquals(updated.Positions, files.Positions) && ReferenceEquals(updated.Languages, files.Languages)
            ? group
            : group.WithStation(index, updated);
    }

    private static List<T> Reuse<T>(List<T> existing, IReadOnlyList<T> imported, Func<T, T, bool> same) =>
        [.. imported.Select((record, i) => i < existing.Count && same(existing[i], record) ? existing[i] : record)];

    // kolaj odchodu bez hodnoty je kolaj prichodu; poznamka bez okrajovych medzier (tabulka ich nema)
    private static bool SamePosition(TrainPosition a, TrainPosition b) =>
        a.Train == b.Train && a.ArrivalTrack == b.ArrivalTrack && Departure(a) == Departure(b) && a.Validity.Trim() == b.Validity.Trim();

    private static string Departure(TrainPosition position) => position.DepartureTrack.Length == 0 ? position.ArrivalTrack : position.DepartureTrack;

    private static bool SameLanguages(TrainLanguages a, TrainLanguages b) =>
        a.Number == b.Number && a.Validity.Trim() == b.Validity.Trim() && a.Languages.SequenceEqual(b.Languages);
}
