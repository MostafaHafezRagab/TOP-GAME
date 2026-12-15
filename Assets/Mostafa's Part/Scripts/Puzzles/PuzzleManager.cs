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
    private readonly int[] selectionOrder = new int[StatueCount];

    private int selectionCount;

    private int failedAttempts;
    private bool biggerEventTriggered;
    public int FailedAttempts => failedAttempts;

    private bool puzzleSolved;

    [Header("Puzzle Events")]
    public UnityEvent onPuzzleSolved;
    public UnityEvent onAttemptFailed;
    public UnityEvent onThreeFailures;

    public void SelectSymbol(int statueIndex, string symbol)
    {
        if (puzzleSolved) return;

        if (statueIndex < 0 || statueIndex >= StatueCount)
        {
            Debug.LogWarning("Invalid statue index.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(symbol))
        {
            Debug.LogWarning("Symbol cannot be empty.", this);
            return;
        }

        if (!HasValidCorrectSymbols())
        {
            Debug.LogError("PuzzleManager needs exactly three non-empty Correct Symbols in the Inspector.", this);
            return;
        }

        // Record the statue's position in the sequence only on its first selection.
        if (selectionOrder[statueIndex] == 0)
        {
            selectionCount++;
            selectionOrder[statueIndex] = selectionCount;
        }

        // Always overwrite the previous symbol selection for this statue.
        selectedSymbols[statueIndex] = symbol;

        Debug.Log("Statue " + (statueIndex + 1) + " selected: " + symbol, this);

        if (selectionCount == StatueCount)
            CheckPuzzle();
    }

    public bool Matches(int index, string symbol)
    {
        return index >= 0 && index < StatueCount && HasValidCorrectSymbols()
            && string.Equals(correctSymbols[index], symbol, StringComparison.Ordinal);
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
        bool correctOrder = true;
        bool correctSymbolsSelected = true;

        // Check whether the statues were selected in the correct order.
        for (int i = 0; i < StatueCount; i++)
        {
            if (selectionOrder[i] != i + 1)
            {
                correctOrder = false;
                break;
            }
        }

        // Check whether the selected symbols are correct.
        for (int i = 0; i < StatueCount; i++)
        {
            if (!string.Equals(selectedSymbols[i], correctSymbols[i], StringComparison.Ordinal))
            {
                correctSymbolsSelected = false;
                break;
            }
        }

        if (!correctOrder || !correctSymbolsSelected)
        {
            failedAttempts = Mathf.Min(failedAttempts + 1, 3);

            Debug.Log("Puzzle attempt failed. Failed attempts: " + failedAttempts, this);
            onAttemptFailed?.Invoke();
            Debug.Log("Ordinary failure event triggered.", this);


            if (failedAttempts == 3 && !biggerEventTriggered)
            {
                biggerEventTriggered = true;
                Debug.Log("Three failed attempts! Bigger event should happen here later.", this);
                onThreeFailures?.Invoke();
            }

            ResetPuzzle();
            return;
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
            selectionOrder[i] = 0;
        }

        selectionCount = 0;

        Debug.Log("Puzzle selections reset.", this);
    }
}
