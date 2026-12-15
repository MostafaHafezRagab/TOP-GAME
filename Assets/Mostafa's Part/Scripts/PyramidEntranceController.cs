
using System.Collections;
using UnityEngine;

public class PyramidEntranceController : MonoBehaviour
{
    [Header("Entrance Barrier")]
    [SerializeField] private Transform barrier;

    [Header("Opening Settings")]
    [SerializeField] private float openHeight = 4f;
    [SerializeField] private float openDuration = 3f;

    private bool isOpen;
    private Vector3 closedPosition;

    private void Awake()
    {
        if (barrier != null)
            closedPosition = barrier.position;
    }

    public void OpenEntrance()
    {
        if (isOpen) return;

        if (barrier == null)
        {
            Debug.LogError("PyramidEntranceController needs a Barrier reference.", this);
            return;
        }

        isOpen = true;
        StartCoroutine(OpenBarrier());
    }

    private IEnumerator OpenBarrier()
    {
        Vector3 startPosition = closedPosition;
        Vector3 slideDirection = Vector3.up; // FBX axes can be rotated relative to the level.
        Vector3 targetPosition = closedPosition + slideDirection * openHeight;

        float elapsedTime = 0f;

        while (elapsedTime < openDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsedTime / openDuration);

            barrier.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                progress
            );

            yield return null;
        }

        barrier.position = targetPosition;

        Debug.Log("Pyramid entrance opened!", this);
    }
}
