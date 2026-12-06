namespace GVXEditor.Domain.Exchange.Import;

/// <summary>
/// Co import urobi s vlakmi grafikonu.
/// </summary>
internal enum ImportMode
{
    /// <summary>Vlak s rovnakym cislom sa nahradi na svojom mieste, novy pribudne na koniec, ostatne vlaky ostanu.</summary>
    Update,

    /// <summary>Vlaky grafikonu budu len vlaky z tabulky v jej poradi.</summary>
    ReplaceAll
}
