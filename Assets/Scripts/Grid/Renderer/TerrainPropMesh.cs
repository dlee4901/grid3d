using System.Collections.Generic;
using UnityEngine;

public class TerrainPropMesh : MonoBehaviour
{
    public enum Kind { Thorns, Flames }

    [SerializeField] private Kind _kind;
    [SerializeField] private MeshFilter _meshFilter;

    private static readonly Dictionary<Kind, Mesh> Meshes = new();

    private void Start()
    {
        _meshFilter.sharedMesh = MeshFor(_kind);
        var position = transform.position;
        var hash = Mathf.Abs(Mathf.Sin(position.x * 12.9898f + position.z * 78.233f) * 43758.5453f) % 1f;
        transform.localRotation = Quaternion.Euler(0f, hash * 360f, 0f);
    }

    private static Mesh MeshFor(Kind kind)
    {
        if (Meshes.TryGetValue(kind, out var mesh) && mesh != null) return mesh;
        mesh = kind == Kind.Thorns ? PropMeshBuilder.Thorns() : PropMeshBuilder.Flames();
        Meshes[kind] = mesh;
        return mesh;
    }
}
