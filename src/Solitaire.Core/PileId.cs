namespace Solitaire.Core;

public enum PileKind
{
    Stock,
    Waste,
    Foundation,
    Tableau,
}

/// <summary>Identifies one pile on the board, e.g. Tableau #3 or Foundation #0.</summary>
public readonly record struct PileId(PileKind Kind, int Index = 0)
{
    public static PileId Stock => new(PileKind.Stock);

    public static PileId Waste => new(PileKind.Waste);

    public static PileId Foundation(int index) => new(PileKind.Foundation, index);

    public static PileId Tableau(int index) => new(PileKind.Tableau, index);

    public override string ToString() => Kind is PileKind.Stock or PileKind.Waste ? Kind.ToString() : $"{Kind} {Index + 1}";
}
