using UnityEngine;

/// <summary>
/// Component placed on a selectable symbol option.
/// A future player-interaction system can call SelectStatue() when the option is used.
/// </summary>
public class StatueSymbol : MonoBehaviour
{
    [Header("Statue Settings")]
    [SerializeField] private int statueIndex;
    [SerializeField] private string symbol;

    [Header("Puzzle Reference")]
    [SerializeField] private PuzzleManager puzzleManager;

    public void SelectStatue()
    {
        if (puzzleManager == null)
        {
            Debug.LogWarning("StatueSymbol has no PuzzleManager reference.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(symbol))
        {
            Debug.LogWarning("StatueSymbol has an empty Symbol value.", this);
            return;
        }

        puzzleManager.SelectSymbol(statueIndex, symbol);
    }
}
