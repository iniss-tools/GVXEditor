namespace GVXEditor.Domain.Analysis;

/// <summary>
/// Kody druhov zisteni (stlpec Kod panela Problemy, MCP a dokumentacia) - nemenit, dokumentacia ich pouziva ako nazvy.
/// </summary>
internal static class FindingCodes
{
    /// <summary>Chyba subor, bez ktoreho sa server nespusti.</summary>
    public const string MissingFile = "MissingFile";

    /// <summary>Ziadny grafikon nema GV.stanice.XML.</summary>
    public const string NoStationNames = "NoStationNames";

    /// <summary>Synchronizacia PPV v Config.xml.</summary>
    public const string PpvSync = "PpvSync";

    /// <summary>Zaloha dat na zalozny stroj v Config.xml.</summary>
    public const string DataBackup = "DataBackup";

    /// <summary>Hlasenie obsluhy s funkciou, ktoru skript hlaseni nema.</summary>
    public const string ConstReportMissing = "ConstReportMissing";

    /// <summary>Typ hlasenia s funkciou, ktoru skript hlaseni nema.</summary>
    public const string ReportKeyMissing = "ReportKeyMissing";

    /// <summary>Stav stavoveho diagramu s hlasenim, ktore skript hlaseni nema.</summary>
    public const string StateReportMissing = "StateReportMissing";

    /// <summary>Zakladne hlasenie skriptu, ktore nic nespusta.</summary>
    public const string UnusedBasicReport = "UnusedBasicReport";

    /// <summary>GV.XML grafikonu sa neda nacitat.</summary>
    public const string GroupUnreadable = "GroupUnreadable";

    /// <summary>Vyluky.xml alebo Odklony.xml sa neda nacitat.</summary>
    public const string NoticesUnreadable = "NoticesUnreadable";

    /// <summary>Subor stanice sa neda nacitat.</summary>
    public const string StationUnreadable = "StationUnreadable";

    /// <summary>Stanici chyba ReportKeys.xml.</summary>
    public const string ReportKeysFileMissing = "ReportKeysFileMissing";

    /// <summary>Upozornenie okna Upravit vlak.</summary>
    public const string InvalidTrain = "InvalidTrain";

    /// <summary>Cerstvy AGV.xml a zmenena trasa vlaku.</summary>
    public const string AgvRouteChanged = "AgvRouteChanged";

    /// <summary>Druh vlaku, ktory nie je v TrTypes.xml.</summary>
    public const string UnknownTrainType = "UnknownTrainType";

    /// <summary>Stanica bez nazvu v GV.stanice.XML.</summary>
    public const string UnnamedStation = "UnnamedStation";

    /// <summary>Zaznamy pre cislo, s ktorym ziadny vlak stanicou nejde.</summary>
    public const string UnusedRecord = "UnusedRecord";

    /// <summary>Poznamka zaznamu, ktoru server nerozvinie.</summary>
    public const string RecordValidity = "RecordValidity";

    /// <summary>Kolaj, ktoru stanica v PositionsDef.xml nema.</summary>
    public const string UnknownTrack = "UnknownTrack";

    /// <summary>Kluc dodatku, vyluky alebo odklonu bez funkcie LogText.vb aj hlasenia obsluhy.</summary>
    public const string UnknownRecordKey = "UnknownRecordKey";

    /// <summary>Dva vlaky s rovnakym cislom v stanici v rovnaky den.</summary>
    public const string SameTrainNumber = "SameTrainNumber";

    /// <summary>Server by sa nespustil (overenie kodom servera).</summary>
    public const string ServerStartFailed = "ServerStartFailed";

    /// <summary>Chyba prekladu kodu VB.NET (overenie kodom servera).</summary>
    public const string ServerCompileError = "ServerCompileError";

    /// <summary>Zaznam, ktory server zapise do Error.log (overenie kodom servera).</summary>
    public const string ServerLog = "ServerLog";

    /// <summary>Overenie kodom servera nie je mozne.</summary>
    public const string ServerUnavailable = "ServerUnavailable";

    /// <summary>Overenie kodom servera zlyhalo.</summary>
    public const string VerifyFailed = "VerifyFailed";
}
