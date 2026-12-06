using GVXEditor.Domain.Stations;

namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Udaje grafikonu, do ktoreho sa vlaky importuju.
/// </summary>
/// <param name="InterestStations">stanice grafikonu z DirList.xml - v nich vlak dostane kluc <c>Z</c></param>
/// <param name="Stations">stanice grafikonu podla cisla (prvy vyskyt ako pri hladani servera)</param>
/// <param name="StationNames">nazvy stanic podla cisla - stanica sa da zadat aj nazvom</param>
/// <param name="TrainTypes">kluce druhov vlakov z TrTypes.xml; prazdne = druh sa nekontroluje</param>
/// <param name="Languages">kluce jazykov banky zvukov; prazdne = jazyky sa nekontroluju</param>
/// <param name="Period">obdobie vlaku, ked tabulka nema stlpce platnosti</param>
internal sealed record ImportContext(
    IReadOnlySet<int> InterestStations,
    IReadOnlyDictionary<int, StationDocument> Stations,
    IReadOnlyDictionary<int, string> StationNames,
    IReadOnlyCollection<string> TrainTypes,
    IReadOnlyCollection<string> Languages,
    ImportPeriod Period)
{
    /// <summary>
    /// Udaje grafikonu.
    /// </summary>
    /// <param name="group">grafikon</param>
    /// <param name="stationNames">nazvy stanic instalacie</param>
    /// <param name="trainTypes">kluce druhov vlakov</param>
    /// <param name="languages">kluce jazykov banky</param>
    /// <param name="period">predvolene obdobie vlaku</param>
    public static ImportContext Of(GroupDocument group, IReadOnlyDictionary<int, string> stationNames, IReadOnlyCollection<string> trainTypes,
        IReadOnlyCollection<string> languages, ImportPeriod period)
    {
        ArgumentNullException.ThrowIfNull(group);
        var stations = new Dictionary<int, StationDocument>();
        foreach (var station in group.Stations)
            stations.TryAdd(station.Station.Station, station);
        return new ImportContext(group.InterestStations, stations, stationNames, trainTypes, languages, period);
    }
}
