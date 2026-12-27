using System.Collections.Generic;
using UnityEngine;

/// <summary>Small procedural shapes for toon puzzle props. Every shape faces the player along local -Z.</summary>
internal static class ToonMesh
{
    private sealed class Builder
    {
        private readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
        {
            Vector3 face = Vector3.Cross(b - a, c - a);
            if (face.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(face, na + nb + nc) < 0f) { (b, c) = (c, b); (nb, nc) = (nc, nb); }
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(na); normals.Add(nb); normals.Add(nc);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            Triangle(a, b, c, na, nb, nc);
            Triangle(a, c, d, na, nc, nd);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) => Quad(a, b, c, d, n, n, n, n);

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Box with chamfered edges, so toon light catches its rim.</summary>
    internal static Mesh Box(Vector3 size, float bevel)
    {
        var b = new Builder();
        Vector3 half = size * .5f;
        bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .95f);
        Vector3 Corner(Vector3 sign, int axis)
        {
            Vector3 p = Vector3.Scale(sign, half - Vector3.one * bevel);
            p[axis] = sign[axis] * half[axis];
            return p;
        }
        Vector3 Sign(int a, float sa, int bAxis, float sb, int c, float sc)
        {
            var s = Vector3.zero; s[a] = sa; s[bAxis] = sb; s[c] = sc; return s;
        }
        for (int a = 0; a < 3; a++)
        {
            int u = (a + 1) % 3, v = (a + 2) % 3;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 n = Vector3.zero; n[a] = s;
                b.Quad(Corner(Sign(a, s, u, -1, v, -1), a), Corner(Sign(a, s, u, 1, v, -1), a),
                    Corner(Sign(a, s, u, 1, v, 1), a), Corner(Sign(a, s, u, -1, v, 1), a), n);
                foreach (float t in new[] { -1f, 1f })
                {
                    Vector3 edge = Vector3.zero; edge[a] = s; edge[u] = t;
                    Vector3 low = Sign(a, s, u, t, v, -1), high = Sign(a, s, u, t, v, 1);
                    b.Quad(Corner(low, a), Corner(high, a), Corner(high, u), Corner(low, u), edge.normalized);
                }
            }
        }
        for (int i = 0; i < 8; i++)
        {
            var s = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            Vector3 n = s.normalized;
            b.Triangle(Corner(s, 0), Corner(s, 1), Corner(s, 2), n, n, n);
        }
        return b.Build("Toon box");
    }

    /// <summary>Revolves a profile of (radius, z) points around Z. List the points from the front to the back.</summary>
    internal static Mesh Lathe(int segments, params Vector2[] profile)
    {
        var b = new Builder();
        for (int p = 0; p + 1 < profile.Length; p++)
        {
            Vector2 from = profile[p], to = profile[p + 1], along = to - from;
            var slope = new Vector2(along.y, -along.x).normalized;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0);
                var d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                Vector3 n0 = d0 * slope.x + Vector3.forward * slope.y, n1 = d1 * slope.x + Vector3.forward * slope.y;
                b.Quad(d0 * from.x + Vector3.forward * from.y, d1 * from.x + Vector3.forward * from.y,
                    d1 * to.x + Vector3.forward * to.y, d0 * to.x + Vector3.forward * to.y, n0, n1, n1, n0);
            }
        }
        return b.Build("Toon turned part");
    }

    /// <summary>A capped, slightly chamfered disc or rod with its front at -depth/2.</summary>
    internal static Mesh Disc(float radius, float depth, float bevel = .02f, int segments = 40)
    {
        float h = depth * .5f;
        return Lathe(segments, new Vector2(0, -h), new Vector2(radius - bevel, -h), new Vector2(radius, -h + bevel),
            new Vector2(radius, h - bevel), new Vector2(radius - bevel, h), new Vector2(0, h));
    }

    internal static Mesh Torus(float radius, float tube, int segments = 44, int sides = 14)
    {
        var b = new Builder();
        for (int i = 0; i < segments; i++)
        for (int j = 0; j < sides; j++)
        {
            Vector3 Point(int s, int t, out Vector3 n)
            {
                float a = s * Mathf.PI * 2f / segments, c = t * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                n = outward * Mathf.Cos(c) + Vector3.forward * Mathf.Sin(c);
                return outward * radius + n * tube;
            }
            Vector3 p0 = Point(i, j, out var n0), p1 = Point(i + 1, j, out var n1),
                p2 = Point(i + 1, j + 1, out var n2), p3 = Point(i, j + 1, out var n3);
            b.Quad(p0, p1, p2, p3, n0, n1, n2, n3);
        }
        return b.Build("Toon ring");
    }

    internal static Mesh Sphere(float radius, int segments = 20)
    {
        var b = new Builder();
        int rings = segments / 2;
        Vector3 Dir(int s, int r)
        {
            float a = s * Mathf.PI * 2f / segments, e = r * Mathf.PI / rings;
            return new Vector3(Mathf.Cos(a) * Mathf.Sin(e), Mathf.Cos(e), Mathf.Sin(a) * Mathf.Sin(e));
        }
        for (int s = 0; s < segments; s++)
        for (int r = 0; r < rings; r++)
        {
            Vector3 a = Dir(s, r), c = Dir(s + 1, r), d = Dir(s + 1, r + 1), e = Dir(s, r + 1);
            b.Quad(a * radius, c * radius, d * radius, e * radius, a, c, d, e);
        }
        return b.Build("Toon ball");
    }

    /// <summary>Flat band on a dial. Angles run clockwise from twelve o'clock.</summary>
    internal static Mesh Band(float inner, float outer, float from, float to)
    {
        var b = new Builder();
        int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / 4f));
        for (int i = 0; i < steps; i++)
        {
            Vector3 a = Clock(Mathf.Lerp(from, to, i / (float)steps)), c = Clock(Mathf.Lerp(from, to, (i + 1f) / steps));
            b.Quad(a * inner, a * outer, c * outer, c * inner, Vector3.back);
        }
        return b.Build("Toon dial band");
    }

    internal static Vector3 Clock(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
    }

    /// <summary>Same surface with averaged normals, so an ink hull stays closed around hard corners.</summary>
    internal static Mesh Contour(Mesh source)
    {
        Vector3[] vertices = source.vertices, normals = source.normals;
        var sums = new Dictionary<Vector3Int, Vector3>();
        Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 2000f);
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3Int key = Key(vertices[i]);
            sums.TryGetValue(key, out Vector3 sum);
            sums[key] = sum + normals[i];
        }
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 sum = sums[Key(vertices[i])];
            normals[i] = sum.sqrMagnitude > 1e-6f ? sum.normalized : normals[i];
        }
        var mesh = new Mesh { name = source.name + " / ink", hideFlags = HideFlags.HideAndDontSave, indexFormat = source.indexFormat };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = source.triangles;
        mesh.bounds = source.bounds;
        return mesh;
    }
}
