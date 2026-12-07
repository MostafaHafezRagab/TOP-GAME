using UnityEngine;

/// <summary>
/// Stores the three symbols revealed by the first puzzle.
/// The discovered sequence is always returned in statue-index order (0, 1, 2),
/// not in coroutine completion order.
/// </summary>
public class PuzzleProgress : MonoBehaviour
{
    private const int StatueCount = 3;

    [Header("Discovered Symbols")]
    [SerializeField] private string[] discoveredSymbols = new string[StatueCount];

    private readonly bool[] symbolDiscovered = new bool[StatueCount];

    public void RegisterSymbol(int statueIndex, string symbol)
    {
        if (statueIndex < 0 || statueIndex >= StatueCount)
        {
            Debug.LogWarning("PuzzleProgress received an invalid statue index.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(symbol))
        {
            Debug.LogWarning("PuzzleProgress cannot register an empty symbol.", this);
            return;
        }

        if (discoveredSymbols == null || discoveredSymbols.Length != StatueCount)
        {
            Debug.LogError("PuzzleProgress must have exactly three Discovered Symbols in the Inspector.", this);
            return;
        }

        discoveredSymbols[statueIndex] = symbol;
        symbolDiscovered[statueIndex] = true;

        Debug.Log("Symbol discovered: " + symbol, this);
    }

    public string[] GetDiscoveredSequence()
    {
        if (!AllSymbolsDiscovered())
        {
            Debug.LogWarning("The discovered sequence is not ready; all three symbols must be revealed first.", this);
            return null;
        }

        return (string[])discoveredSymbols.Clone();
    }

    public bool AllSymbolsDiscovered()
    {
        if (discoveredSymbols == null || discoveredSymbols.Length != StatueCount)
            return false;

        for (int i = 0; i < StatueCount; i++)
        {
            if (!symbolDiscovered[i])
                return false;
        }

        return true;
    }

    public void ResetProgress()
    {
        for (int i = 0; i < StatueCount; i++)
        {
            discoveredSymbols[i] = null;
            symbolDiscovered[i] = false;
        }

        Debug.Log("Puzzle progress reset.", this);
    }
}
