using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Raindrop impacts of the title scene: a spreading ring on the ground and a few droplets that hop up.
/// Everything lives in one mesh, so the number of impacts does not add draw calls.</summary>
public sealed class FactoryRainSplashes
{
    private struct Ring { public Vector3 position; public float age, life, radius; }
    private struct Droplet { public Vector3 position, velocity; public float age, life, size, floor; }

    private const int MaxRings = 260, MaxDroplets = 900;
    private const float RingLift = .03f;
    private readonly List<Ring> rings = new List<Ring>();
    private readonly List<Droplet> droplets = new List<Droplet>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uv = new List<Vector2>();
    private readonly List<Color32> colors = new List<Color32>();
    private readonly List<int> indices = new List<int>();
    private readonly System.Random random = new System.Random(318);
    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Texture2D texture;

    public FactoryRainSplashes(Transform stage)
    {
        texture = PaintTexture();
        material = new Material(Shader.Find("Sprites/Default")) { name = "Rain splashes", mainTexture = texture };
        mesh = new Mesh { name = "Rain splashes" };
        mesh.MarkDynamic();
        var item = new GameObject("Rain / ground splashes");
        item.transform.SetParent(stage, false);
        item.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = item.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Adds one impact at a point in the stage's own space.</summary>
    public void Hit(Vector3 point, bool ring)
    {
        if (ring && rings.Count < MaxRings)
            rings.Add(new Ring { position = new Vector3(point.x, point.y + RingLift, point.z), life = Range(.38f, .62f), radius = Range(.10f, .21f) });
        for (int i = random.Next(3, 6); i > 0 && droplets.Count < MaxDroplets; i--)
        {
            float angle = Range(0f, Mathf.PI * 2f), speed = Range(.25f, .75f);
            droplets.Add(new Droplet
            {
                position = point + Vector3.up * RingLift, floor = point.y,
                velocity = new Vector3(Mathf.Cos(angle) * speed, Range(.9f, 1.75f), Mathf.Sin(angle) * speed),
                life = .42f, size = Range(.008f, .014f)
            });
        }
    }

    /// <summary>Moves the impacts and rebuilds the mesh; right and up are the camera axes in stage space.</summary>
    public void Tick(float dt, Vector3 right, Vector3 up)
    {
        vertices.Clear(); uv.Clear(); colors.Clear(); indices.Clear();
        for (int i = rings.Count - 1; i >= 0; i--)
        {
            Ring ring = rings[i]; ring.age += dt;
            if (ring.age >= ring.life) { rings[i] = rings[rings.Count - 1]; rings.RemoveAt(rings.Count - 1); continue; }
            rings[i] = ring;
            float t = ring.age / ring.life;
            float radius = ring.radius * Mathf.Lerp(.18f, 1f, 1f - (1f - t) * (1f - t));
            Quad(ring.position, Vector3.right * radius, Vector3.forward * radius, 0f, (1f - t) * .55f);
        }
        for (int i = droplets.Count - 1; i >= 0; i--)
        {
            Droplet drop = droplets[i]; drop.age += dt;
            drop.velocity.y -= 9.8f * dt; drop.position += drop.velocity * dt;
            if (drop.age >= drop.life || drop.position.y <= drop.floor)
            { droplets[i] = droplets[droplets.Count - 1]; droplets.RemoveAt(droplets.Count - 1); continue; }
            droplets[i] = drop;
            Quad(drop.position, right * drop.size, up * (drop.size * 1.35f), .5f, .58f);
        }
        mesh.Clear();
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors); mesh.SetTriangles(indices, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
    }

    public void Dispose()
    {
        Object.Destroy(mesh); Object.Destroy(material); Object.Destroy(texture);
    }

    private float Range(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

    private void Quad(Vector3 centre, Vector3 x, Vector3 y, float tile, float alpha)
    {
        int first = vertices.Count;
        vertices.Add(centre - x - y); vertices.Add(centre - x + y); vertices.Add(centre + x + y); vertices.Add(centre + x - y);
        uv.Add(new Vector2(tile, 0)); uv.Add(new Vector2(tile, 1)); uv.Add(new Vector2(tile + .5f, 1)); uv.Add(new Vector2(tile + .5f, 0));
        var color = new Color32(186, 212, 222, (byte)(Mathf.Clamp01(alpha) * 255));
        for (int i = 0; i < 4; i++) colors.Add(color);
        indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
        indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
    }

    // Left half: a soft ring. Right half: a round droplet.
    private static Texture2D PaintTexture()
    {
        const int size = 64;
        var image = new Texture2D(size * 2, size, TextureFormat.RGBA32, true) { name = "Rain splash", wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size * 2; x++)
        {
            float dx = (x % size + .5f) / size * 2f - 1f, dy = (y + .5f) / size * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = x < size
                ? Mathf.Clamp01(1f - Mathf.Abs(r - .80f) / .15f) + .10f * Mathf.Clamp01(1f - r / .8f)
                : Mathf.SmoothStep(0f, 1f, (.92f - r) / .35f);
            image.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
        }
        image.Apply();
        return image;
    }
}
