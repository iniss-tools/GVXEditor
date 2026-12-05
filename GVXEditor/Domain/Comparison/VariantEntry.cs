using ToolsCore.Iniss.Comparison;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Varianta vlaku opisana na porovnanie - texty udajov a dni, ked plati; bez odkazov na data instalacie.
/// </summary>
/// <param name="Number">Poradie varianty vo vlaku (cez vsetky vlaky suboru s rovnakym cislom) na zobrazenie.</param>
/// <param name="Days">Dni, ked varianta plati; prazdne pri obdobi, ktore server nerozvinie.</param>
/// <param name="From">Zaciatok obdobia vlaku.</param>
/// <param name="To">Koniec obdobia vlaku.</param>
/// <param name="Departure">Odchod z prveho bodu trasy (pri parovani variant).</param>
/// <param name="Route">Stanice trasy (pri parovani variant).</param>
/// <param name="Fields">Udaje varianty a bodov trasy.</param>
internal sealed record VariantEntry(string Number, IReadOnlySet<DateOnly> Days, DateOnly From, DateOnly To, int? Departure, string Route,
    IReadOnlyList<FieldValue> Fields);
