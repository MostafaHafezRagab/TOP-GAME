using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Checks the second puzzle against the symbols discovered by PuzzleProgress.
/// The correct sequence is loaded lazily, after the first puzzle has revealed all symbols.
/// </summary>
public class SequencePuzzle : MonoBehaviour
{
    [Header("Puzzle References")]
    [SerializeField] private PuzzleProgress puzzleProgress;

    [Header("Puzzle Settings")]
    [SerializeField, Min(1)] private int requiredSymbols = 3;

    private string[] correctSequence;
    private readonly List<string> playerSequence = new List<string>();
    private bool puzzleSolved;
    private bool warnedSequenceNotReady;

    [Header("Puzzle Events")]
    public UnityEvent onSequenceSolved;

    public void SelectSequenceSymbol(string symbol)
    {
        if (puzzleSolved)
            return;

        if (string.IsNullOrWhiteSpace(symbol))
            return;

        if (!TryLoadCorrectSequence())
            return;

        if (playerSequence.Count >= requiredSymbols)
            return;

        int currentIndex = playerSequence.Count;
        playerSequence.Add(symbol);

        Debug.Log("Sequence symbol selected: " + symbol, this);

        if (!string.Equals(playerSequence[currentIndex], correctSequence[currentIndex], StringComparison.Ordinal))
        {
            Debug.Log("Wrong sequence. Try again.", this);
            ResetSequence();
            return;
        }

        if (playerSequence.Count == requiredSymbols)
            SolvePuzzle();
    }

    private bool TryLoadCorrectSequence()
    {
        if (correctSequence != null)
            return true;

        if (puzzleProgress == null)
        {
            if (!warnedSequenceNotReady)
            {
                Debug.LogError("SequencePuzzle has no PuzzleProgress reference.", this);
                warnedSequenceNotReady = true;
            }

            return false;
        }

        // Do not cache null in Start(): the first puzzle has not necessarily completed then.
        if (!puzzleProgress.AllSymbolsDiscovered())
        {
            if (!warnedSequenceNotReady)
            {
                Debug.Log("The sequence puzzle will become available after all three hidden symbols are revealed.", this);
                warnedSequenceNotReady = true;
            }

            return false;
        }

        correctSequence = puzzleProgress.GetDiscoveredSequence();

        if (correctSequence == null || correctSequence.Length == 0)
        {
            Debug.LogError("PuzzleProgress reported all symbols discovered but returned no sequence.", this);
            return false;
        }

        if (requiredSymbols < 1 || requiredSymbols > correctSequence.Length)
        {
            Debug.LogWarning("Required Symbols did not match the discovered sequence length. It has been adjusted.", this);
            requiredSymbols = correctSequence.Length;
        }

        return true;
    }

    private void SolvePuzzle()
    {
        puzzleSolved = true;
        Debug.Log("Second puzzle solved.", this);

        // The event is an integration hook for a future Game Manager.
        onSequenceSolved?.Invoke();
    }

    public void ResetSequence()
    {
        playerSequence.Clear();
        Debug.Log("Sequence reset.", this);
    }
}
