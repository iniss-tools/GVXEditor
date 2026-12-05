using ToolsCore.Iniss2.Grafikon;

namespace GVXEditor.Domain.Comparison;

/// <summary>
/// Vlak otvorenej instalacie, ktory otvori dvojklik na polozku porovnania. Po uprave grafikonu sa vlak hlada podla
/// odkazu (nezmeneny vlak ostava ten isty objekt), poradie plati len kym sa grafikon nezmeni.
/// </summary>
/// <param name="Group">Poradie grafikonu v DirList.xml.</param>
/// <param name="Train">Poradie vlaku v GV.XML pri porovnani.</param>
/// <param name="Value">Vlak pri porovnani.</param>
internal sealed record TrainTarget(int Group, int Train, GvTrain Value);
