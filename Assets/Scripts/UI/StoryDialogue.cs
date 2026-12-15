using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class StoryDialogue : MonoBehaviour
{
    [Header("UI")]
    public GameObject storyUI;
    public Text storyText;

    [Header("Story")]
    [TextArea(2, 5)]
    public string[] dialogueLines;

    [Header("Settings")]
    public float displayTime = 6f;

    private int currentLine = 0;
    private Coroutine storyCoroutine;

    private void Start()
    {
        StartStory();
    }

    public void StartStory()
    {
        if (storyCoroutine != null)
            StopCoroutine(storyCoroutine);

        storyUI.SetActive(true);
        currentLine = 0;

        storyCoroutine = StartCoroutine(PlayStory());
    }

    IEnumerator PlayStory()
    {
        while (currentLine < dialogueLines.Length)
        {
            storyText.text = dialogueLines[currentLine];

            yield return new WaitForSeconds(displayTime);

            currentLine++;
        }

        storyUI.SetActive(false);
        storyCoroutine = null;
    }
}