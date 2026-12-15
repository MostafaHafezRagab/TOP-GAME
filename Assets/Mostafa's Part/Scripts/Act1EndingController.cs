
using System.Collections;
using UnityEngine;

public class Act1EndingController : MonoBehaviour
{
    [Header("Camera References")]
    [SerializeField] private Camera endingCamera;
    [SerializeField] private Transform pyramidViewPoint;

    [Header("Ending Settings")]
    [SerializeField] private float cameraMoveDuration = 5f;

    private bool endingStarted;

    public void StartEnding()
    {
        if (endingStarted) return;

        if (endingCamera == null || pyramidViewPoint == null)
        {
            Debug.LogError("Act1EndingController is missing a camera or pyramid view point.", this);
            return;
        }

        endingStarted = true;
        StartCoroutine(PlayEnding());
    }

    private IEnumerator PlayEnding()
    {
        Transform cam = endingCamera.transform;

        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;

        Vector3 targetPosition = pyramidViewPoint.position;
        Quaternion targetRotation = pyramidViewPoint.rotation;

        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / cameraMoveDuration);
            progress = Mathf.SmoothStep(0f, 1f, progress);

            cam.position = Vector3.Lerp(startPosition, targetPosition, progress);
            cam.rotation = Quaternion.Slerp(startRotation, targetRotation, progress);

            yield return null;
        }

        cam.position = targetPosition;
        cam.rotation = targetRotation;

        Debug.Log("ACT 1 COMPLETE\nTO BE CONTINUED...");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            StartEnding();
        }
    }
}
