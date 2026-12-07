using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Coordinates the first three-statue puzzle.
/// Each selectable symbol calls SelectSymbol with its statue index and symbol ID.
/// </summary>
public class PuzzleManager : MonoBehaviour
{
    private const int StatueCount = 3;

    [Header("Puzzle Settings")]
    [SerializeField] private string[] correctSymbols = new string[StatueCount];
    [SerializeField] private StatueReveal[] statuesToReveal = new StatueReveal[StatueCount];

    private readonly string[] selectedSymbols = new string[StatueCount];
    private readonly bool[] statueSelected = new bool[StatueCount];
    private bool puzzleSolved;

    [Header("Puzzle Events")]
    public UnityEvent onPuzzleSolved;

    public void SelectSymbol(int statueIndex, string symbol)
    {
        if (puzzleSolved)
            return;

        if (statueIndex < 0 || statueIndex >= StatueCount)
        {
            Debug.LogWarning("PuzzleManager received an invalid statue index.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(symbol))
        {
            Debug.LogWarning("A statue cannot submit an empty symbol.", this);
            return;
        }

        if (!HasValidCorrectSymbols())
        {
            Debug.LogError("PuzzleManager needs exactly three non-empty Correct Symbols in the Inspector.", this);
            return;
        }

        selectedSymbols[statueIndex] = symbol;
        statueSelected[statueIndex] = true;

        CheckPuzzle();
    }

    private bool HasValidCorrectSymbols()
    {
        if (correctSymbols == null || correctSymbols.Length != StatueCount)
            return false;

        for (int i = 0; i < StatueCount; i++)
        {
            if (string.IsNullOrWhiteSpace(correctSymbols[i]))
                return false;
        }

        return true;
    }

    private void CheckPuzzle()
    {
        for (int i = 0; i < StatueCount; i++)
        {
            if (!statueSelected[i])
                return;
        }

        for (int i = 0; i < StatueCount; i++)
        {
            if (!string.Equals(selectedSymbols[i], correctSymbols[i], StringComparison.Ordinal))
            {
                Debug.Log("Incorrect symbols. Try again.", this);
                ResetPuzzle();
                return;
            }
        }

        SolvePuzzle();
    }

    private void SolvePuzzle()
    {
        puzzleSolved = true;
        Debug.Log("First puzzle solved.", this);

        if (statuesToReveal != null)
        {
            foreach (StatueReveal statue in statuesToReveal)
            {
                if (statue != null)
                    statue.RevealSymbol();
            }
        }

        // The event is an integration hook for a future Game Manager.
        onPuzzleSolved?.Invoke();
    }

    public void ResetPuzzle()
    {
        for (int i = 0; i < StatueCount; i++)
        {
            selectedSymbols[i] = null;
            statueSelected[i] = false;
        }
    }
}
