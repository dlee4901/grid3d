using System.Collections.Generic;
using UnityEngine;

public static class PropMeshBuilder
{
    private const int Seed = 7;
    private const float StemBand = 0f;
    private const float ThornBaseBand = 0.2f;
    private const float TipBand = 1f;

    public static Mesh Thorns()
    {
        var random = new System.Random(Seed);
        var builder = new Builder();
        for (var i = 0; i < 3; i++)
        {
            var yaw = (i * 60f + Range(random, -15f, 15f)) * Mathf.Deg2Rad;
            var axis = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            var side = Vector3.Cross(axis, Vector3.up).normalized;
            var center = new Vector3(Range(random, -0.06f, 0.06f), 0f, Range(random, -0.06f, 0.06f));
            var radius = Range(random, 0.24f, 0.32f);
            var path = new List<Vector3>();
            const int segments = 14;
            for (var s = 0; s <= segments; s++)
                path.Add(ArchPoint(center, axis, radius, Mathf.PI * s / segments));
            builder.Tube(path, side, 0.028f, 6, StemBand);
            const int thorns = 6;
            for (var k = 0; k < thorns; k++)
            {
                var angle = Mathf.PI * (k + 0.5f + Range(random, -0.2f, 0.2f)) / thorns;
                var point = ArchPoint(center, axis, radius, angle);
                var outward = (axis * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)).normalized;
                var tilt = Range(random, 30f, 80f) * Mathf.Deg2Rad * (k % 2 == 0 ? 1f : -1f);
                var direction = (outward * Mathf.Cos(tilt) + side * Mathf.Sin(tilt)).normalized;
                builder.Cone(point + direction * 0.015f, direction, 0.1f, 0.02f, 5);
            }
        }
        return builder.Build("Thorns");
    }

    public static Mesh Flames()
    {
        var random = new System.Random(Seed);
        var builder = new Builder();
        var tongues = new[]
        {
            new Vector4(-0.12f, -0.08f, 0.42f, 0.11f),
            new Vector4(0.12f, 0.06f, 0.5f, 0.12f),
            new Vector4(0f, 0.15f, 0.36f, 0.1f),
            new Vector4(0.14f, -0.16f, 0.3f, 0.09f),
            new Vector4(-0.14f, 0.14f, 0.28f, 0.08f),
        };
        foreach (var tongue in tongues)
        {
            var lean = new Vector3(Range(random, -0.05f, 0.05f), 0f, Range(random, -0.05f, 0.05f));
            builder.Flame(new Vector3(tongue.x, 0f, tongue.y), tongue.z, tongue.w, lean, 9, 8);
        }
        return builder.Build("Flames");
    }

    private static Vector3 ArchPoint(Vector3 center, Vector3 axis, float radius, float angle)
        => center + axis * (radius * Mathf.Cos(angle)) + Vector3.up * (radius * 0.9f * Mathf.Sin(angle));

    private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

    private sealed class Builder
    {
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Vector2> _uvs = new();
        private readonly List<int> _triangles = new();

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Tube(IReadOnlyList<Vector3> path, Vector3 side, float radius, int sides, float band)
        {
            var start = _vertices.Count;
            for (var i = 0; i < path.Count; i++)
            {
                var tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var across = Vector3.Cross(tangent, side).normalized;
                for (var j = 0; j < sides; j++)
                {
                    var angle = 2f * Mathf.PI * j / sides;
                    var normal = side * Mathf.Cos(angle) + across * Mathf.Sin(angle);
                    Add(path[i] + normal * radius, normal, band);
                }
            }
            for (var i = 0; i < path.Count - 1; i++)
                Quads(start + i * sides, start + (i + 1) * sides, sides);
        }

        public void Cone(Vector3 origin, Vector3 direction, float length, float radius, int sides)
        {
            var start = _vertices.Count;
            var right = Vector3.Cross(direction, Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var up = Vector3.Cross(right, direction).normalized;
            for (var j = 0; j < sides; j++)
            {
                var angle = 2f * Mathf.PI * j / sides;
                var normal = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Add(origin + normal * radius, normal, ThornBaseBand);
            }
            var tip = _vertices.Count;
            Add(origin + direction * length, direction, TipBand);
            for (var j = 0; j < sides; j++)
            {
                _triangles.Add(start + j);
                _triangles.Add(start + (j + 1) % sides);
                _triangles.Add(tip);
            }
        }

        public void Flame(Vector3 origin, float height, float radius, Vector3 lean, int rings, int sides)
        {
            var start = _vertices.Count;
            for (var i = 0; i < rings; i++)
            {
                var t = i / (rings - 1f);
                var ringRadius = radius * Mathf.Sin(Mathf.PI * (0.15f + 0.85f * t)) * Mathf.Sqrt(1f - t);
                var center = origin + Vector3.up * (height * t) + lean * (t * t);
                for (var j = 0; j < sides; j++)
                {
                    var angle = 2f * Mathf.PI * j / sides;
                    var normal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Add(center + normal * ringRadius, normal, t);
                }
            }
            for (var i = 0; i < rings - 1; i++)
                Quads(start + i * sides, start + (i + 1) * sides, sides);
            var bottom = _vertices.Count;
            Add(origin, Vector3.down, 0f);
            for (var j = 0; j < sides; j++)
            {
                _triangles.Add(bottom);
                _triangles.Add(start + (j + 1) % sides);
                _triangles.Add(start + j);
            }
        }

        private void Add(Vector3 position, Vector3 normal, float band)
        {
            _vertices.Add(position);
            _normals.Add(normal);
            _uvs.Add(new Vector2(0f, band));
        }

        private void Quads(int ring, int next, int sides)
        {
            for (var j = 0; j < sides; j++)
            {
                var a = ring + j;
                var b = ring + (j + 1) % sides;
                var c = next + j;
                var d = next + (j + 1) % sides;
                _triangles.Add(a);
                _triangles.Add(c);
                _triangles.Add(b);
                _triangles.Add(b);
                _triangles.Add(c);
                _triangles.Add(d);
            }
        }
    }
}
