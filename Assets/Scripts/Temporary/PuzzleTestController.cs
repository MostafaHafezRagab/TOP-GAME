
using UnityEngine;

public class PuzzleTestController : MonoBehaviour
{
    [SerializeField] private PuzzleManager puzzleManager;

    [Header("Statue 01 Options")]
    [SerializeField] private StatueSymbol statue01Correct;
    [SerializeField] private StatueSymbol statue01Wrong1;
    [SerializeField] private StatueSymbol statue01Wrong2;

    [Header("Statue 02 Options")]
    [SerializeField] private StatueSymbol statue02Correct;
    [SerializeField] private StatueSymbol statue02Wrong1;
    [SerializeField] private StatueSymbol statue02Wrong2;

    [Header("Statue 03 Options")]
    [SerializeField] private StatueSymbol statue03Correct;
    [SerializeField] private StatueSymbol statue03Wrong1;
    [SerializeField] private StatueSymbol statue03Wrong2;

    [Header("Second Puzzle")]
    [SerializeField] private SequencePuzzle sequencePuzzle;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
            puzzleManager.ResetPuzzle();

        if (Input.GetKeyDown(KeyCode.Alpha1))
            statue01Correct.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha2))
            statue01Wrong1.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha3))
            statue01Wrong2.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha4))
            statue02Correct.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha5))
            statue02Wrong1.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha6))
            statue02Wrong2.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha7))
            statue03Correct.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha8))
            statue03Wrong1.SelectStatue();

        if (Input.GetKeyDown(KeyCode.Alpha9))
            statue03Wrong2.SelectStatue();

        // Second Puzzle - Hidden Symbol Sequence
        if (Input.GetKeyDown(KeyCode.Q))
            sequencePuzzle.SelectSequenceSymbol("Ankh");

        if (Input.GetKeyDown(KeyCode.E))
            sequencePuzzle.SelectSequenceSymbol("EyeOfHorus");

        if (Input.GetKeyDown(KeyCode.R))
            sequencePuzzle.SelectSequenceSymbol("Scarab");
    }
}
