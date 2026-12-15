using UnityEngine;

public class fucktemp : MonoBehaviour
{
    public GameObject target;       // drag the chamber GameObject
    public GameObject prefab;       // drag the prefab to instantiate
    public float floorThickness = 0.2f; // fallback if raycast doesn't hit an inner floor

    [Header("Rotation")]
    public bool applyMinus90Y = true; // toggle -90 deg Y rotation on top of prefab rotation

    void Start()
    {
        if (target == null || prefab == null)
        {
            Debug.LogWarning("Assign both target and prefab in the Inspector.");
            return;
        }

        Collider targetCollider = target.GetComponent<Collider>();
        if (targetCollider == null)
            targetCollider = target.GetComponentInChildren<Collider>();

        if (targetCollider == null)
        {
            Debug.LogWarning("Target has no Collider component.");
            return;
        }

        Bounds chamberBounds = targetCollider.bounds;
        float x = chamberBounds.center.x;
        float z = chamberBounds.center.z;

        // Raycast downward from just below the roof/center to find the inner floor's top surface
        float rayStartY = chamberBounds.max.y - 0.05f;
        float rayDistance = chamberBounds.size.y + 1f;
        Vector3 rayOrigin = new Vector3(x, rayStartY, z);

        float floorTopY;
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, rayDistance);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float foundFloorY = float.NaN;
        foreach (RaycastHit hit in hits)
        {
            // Ignore the spawned object if it already exists, and pick the first floor-like surface hit
            if (hit.collider != null && hit.collider.transform.root != transform.root)
            {
                foundFloorY = hit.point.y;
                break;
            }
        }

        if (!float.IsNaN(foundFloorY))
        {
            floorTopY = foundFloorY;
        }
        else
        {
            // Fallback: use chamber bottom + floor thickness if the chamber has no separate floor collider
            floorTopY = chamberBounds.min.y + floorThickness;
        }

        // Start with the prefab's own rotation, then optionally rotate -90 degrees around Y
        Quaternion spawnRot = prefab.transform.rotation;
        if (applyMinus90Y)
        {
            spawnRot *= Quaternion.Euler(0f, 0f, 0f);
        }

        Vector3 spawnPos = new Vector3(x, floorTopY, z);
        GameObject instance = Instantiate(prefab, spawnPos, spawnRot);

        // Compute bottom offset AFTER rotation so bounds reflect the rotated orientation
        Renderer instanceRenderer = instance.GetComponentInChildren<Renderer>();
        Collider instanceCollider = instance.GetComponentInChildren<Collider>();

        float bottomOffset = 0f;
        if (instanceRenderer != null)
        {
            bottomOffset = instanceRenderer.bounds.min.y - instance.transform.position.y;
        }
        else if (instanceCollider != null)
        {
            bottomOffset = instanceCollider.bounds.min.y - instance.transform.position.y;
        }

        instance.transform.position += new Vector3(0f, -bottomOffset, 0f);
    }
}