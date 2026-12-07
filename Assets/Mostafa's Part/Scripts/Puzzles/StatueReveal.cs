using System.Collections;
using UnityEngine;

/// <summary>
/// Animates a statue out of the way and activates its hidden symbol.
/// Put the hidden symbol outside the statue hierarchy, because the statue is deactivated.
/// </summary>
public class StatueReveal : MonoBehaviour
{
    [Header("Statue Settings")]
    [SerializeField] private GameObject statue;
    [SerializeField] private GameObject hiddenSymbol;

    [Header("Progress Settings")]
    [SerializeField] private PuzzleProgress puzzleProgress;
    [SerializeField] private int statueIndex;
    [SerializeField] private string revealedSymbol;

    [Header("Animation Settings")]
    [SerializeField, Min(0f)] private float disappearDuration = 2f;
    [SerializeField] private float disappearHeight = 2f;
    [SerializeField, Min(0f)] private float symbolRevealDelay = 0.5f;

    private bool isRevealed;

    private void Awake()
    {
        if (hiddenSymbol != null)
            hiddenSymbol.SetActive(false);
    }

    public void RevealSymbol()
    {
        if (isRevealed)
            return;

        if (statue == null || hiddenSymbol == null)
        {
            Debug.LogError("StatueReveal needs both a Statue and Hidden Symbol reference.", this);
            return;
        }

        if (hiddenSymbol == statue || hiddenSymbol.transform.IsChildOf(statue.transform))
        {
            Debug.LogError("The Hidden Symbol must not be a child of the statue that gets deactivated.", this);
            return;
        }

        if (puzzleProgress == null)
            Debug.LogWarning("StatueReveal has no PuzzleProgress reference; the visual reveal will work but the second puzzle will not receive this symbol.", this);

        isRevealed = true;
        StartCoroutine(RevealSequence());
    }

    private IEnumerator RevealSequence()
    {
        Vector3 startPosition = statue.transform.position;
        Vector3 targetPosition = startPosition + Vector3.up * disappearHeight;
        float elapsedTime = 0f;

        while (elapsedTime < disappearDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / disappearDuration);
            statue.transform.position = Vector3.Lerp(startPosition, targetPosition, progress);
            yield return null;
        }

        statue.SetActive(false);

        if (symbolRevealDelay > 0f)
            yield return new WaitForSeconds(symbolRevealDelay);

        hiddenSymbol.SetActive(true);

        if (puzzleProgress != null)
            puzzleProgress.RegisterSymbol(statueIndex, revealedSymbol);

        Debug.Log("Hidden symbol revealed: " + revealedSymbol, this);
    }
}
