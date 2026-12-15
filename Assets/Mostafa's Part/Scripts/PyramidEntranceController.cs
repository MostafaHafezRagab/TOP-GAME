
using System.Collections;
using UnityEngine;

public class PyramidEntranceController : MonoBehaviour
{
    [Header("Entrance Barrier")]
    [SerializeField] private Transform barrier;

    [Header("Opening Settings")]
    [UnityEngine.Serialization.FormerlySerializedAs("openHeight")]
    [SerializeField] private float slideDistance = 4f;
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
        Vector3 slideDirection = Vector3.left; // The approach faces world -Z, so screen right is -X.
        Vector3 targetPosition = closedPosition + slideDirection * slideDistance;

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
