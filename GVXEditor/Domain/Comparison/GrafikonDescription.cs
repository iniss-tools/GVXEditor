namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Grafikon INISS2 opisany na porovnanie: vlaky a nastavenia ako texty, aby porovnanie mohlo bezat na pozadi.
/// </summary>
/// <param name="Name">Popis grafikonu vo vysledku.</param>
/// <param name="Trains">Vlaky v poradi suboru.</param>
/// <param name="Settings">Nastavenia; prazdne = neporovnavaju sa.</param>
internal sealed record GrafikonDescription(string Name, IReadOnlyList<TrainEntry> Trains, IReadOnlyList<SettingEntry> Settings);
