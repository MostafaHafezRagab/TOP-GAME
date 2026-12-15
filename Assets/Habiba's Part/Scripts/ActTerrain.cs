using UnityEngine;
using System.Collections.Generic;

public sealed class ActTerrain : MonoBehaviour
{
    [SerializeField] Shader lavaShader;
    // World XZ segments around the pyramid and the 3 m contour of high mountain faces only.
    [SerializeField] Vector4[] cliffEdges;
    readonly List<Bounds> pools = new();
    Material lava;
    CharacterController player;
    QuicksandGameOver gameOver;

    void Start()
    {
        var movement = FindFirstObjectByType<PlayerMovement>();
        player = movement.GetComponent<CharacterController>();
        gameOver = movement.GetComponent<QuicksandGameOver>();
        lava = new Material(lavaShader);
        var level = GameObject.Find("Area1");
        // Mesh6 contains the stone walkway tops. Both lighting variants share the same geometry.
        var paths = level.GetComponentsInChildren<MeshFilter>();
        foreach (var path in paths)
        {
            if (!path.name.StartsWith("Mesh6_") || !path.sharedMesh) continue;
            var collider = path.GetComponent<MeshCollider>();
            if (!collider) collider = path.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = path.sharedMesh;
            collider.enabled = true;
            collider.isTrigger = false;
            path.gameObject.tag = "SafeGround";
            break;
        }
        foreach (var r in level.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name != "Mesh11" && r.name != "Mesh12" && r.name != "Mesh13") continue;
            r.sharedMaterial = lava;
            pools.Add(r.bounds);
        }
        if (pools.Count != 3) Debug.LogError("Expected three lava surfaces in Area1.", this);
        var walls = new GameObject("Mountain boundaries").transform;
        walls.gameObject.layer = 2;
        foreach (var edge in cliffEdges)
        {
            var a = new Vector3(edge.x,6,edge.y);
            var b = new Vector3(edge.z,6,edge.w);
            if ((b-a).sqrMagnitude < .0001f) continue;
            var wall = new GameObject("Cliff").AddComponent<BoxCollider>();
            wall.gameObject.layer = 2;
            wall.transform.SetParent(walls,false);
            wall.transform.SetPositionAndRotation((a+b)*.5f, Quaternion.LookRotation(b-a));
            wall.size = new Vector3(.12f,18,(b-a).magnitude+.12f);
        }
    }

    void LateUpdate()
    {
        if (!player || !player.enabled || Time.timeScale <= 0) return;
        var body = player.bounds;
        var feet = body.center;
        feet.y = body.min.y;
        if (InLava(feet)) gameOver.FellInLava();
    }

    public bool InLava(Vector3 point)
    {
        foreach (var pool in pools)
        {
            if (point.x < pool.min.x || point.x > pool.max.x ||
                point.z < pool.min.z || point.z > pool.max.z) continue;
            // The bridge is at y=0, above the liquid at -0.5 or -1.27.
            if (point.y <= pool.max.y + .085f) return true;
        }
        return false;
    }

    void OnDestroy() { if (lava) Destroy(lava); }
}
