using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Bag icons, photographed once from small toon models so every item has its own silhouette.</summary>
internal static class ToonItemIcons
{
    private const float Ink = .045f;

    internal static bool Has(string item) => Builder(item) != null;

    /// <summary>Renders a camera, so call it from Update and never from OnGUI.</summary>
    internal static Texture2D Create(string item)
    {
        var build = Builder(item);
        return build == null ? null : Stage.Snapshot(item + " / bag icon", 128, build);
    }

    private static System.Action<Stage> Builder(string item)
    {
        switch (item)
        {
            case "Siyah lekeli eldiven parçası": return Glove;
            case "Bant 3 bakım etiketi": return Tag;
            case "Kırık servis anahtarı": return s => Key(s, true);
            case "Servis anahtarı": return s => Key(s, false);
            case "Orhan'ın cep defteri": return Notebook;
            case "Form 42-B taslağı": return s => { Paper(s, 4); Pencil(s); };
            case "İmzalı Form 42-B": return s => { Paper(s, 3); Seal(s, Stage.Red); };
            case "Onay B-17": return s => { Paper(s, 3); Seal(s, Stage.Green); };
            case "Gerçek muayene notu": return MedicalNote;
            case "Kırık erişim kartı": return s => Card(s, true);
            case "Onarılmış erişim kartı": return s => Card(s, false);
            case "Gizli geçiş kodu": return PunchedCode;
            default: return null;
        }
    }

    private static Transform Tilt(Stage s, float degrees)
    {
        Transform group = s.Group("Item", Vector3.zero);
        group.localRotation = Quaternion.Euler(0, 0, degrees);
        return group;
    }

    private static Transform Block(Stage s, Transform parent, Vector3 at, Vector3 size, Stage.Paint paint, float ink = Ink, float turn = 0f, float bevel = .04f) =>
        s.Add("Part", ToonMesh.Box(size, Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .3f)), paint, at, parent, Quaternion.Euler(0, 0, turn), ink);

    private static void Glove(Stage s)
    {
        Transform g = Tilt(s, -12);
        Block(s, g, new Vector3(0, -.16f, 0), new Vector3(.82f, .74f, .3f), Stage.Dull, bevel: .12f);
        for (int i = 0; i < 4; i++)
        {
            // One finger is torn short.
            float length = i == 3 ? .24f : i == 1 || i == 2 ? .62f : .52f;
            Block(s, g, new Vector3(-.31f + i * .205f, .16f + length * .5f, 0), new Vector3(.19f, length, .22f), Stage.Dull, bevel: .07f);
        }
        Block(s, g, new Vector3(.52f, -.05f, 0), new Vector3(.2f, .52f, .22f), Stage.Dull, turn: -38, bevel: .07f);
        Block(s, g, new Vector3(0, -.62f, 0), new Vector3(.9f, .24f, .36f), Stage.Copper);
        s.Add("Stain", ToonMesh.Disc(.17f, .04f, .01f, 20), Stage.Ink, new Vector3(-.1f, -.12f, -.17f), g, ink: 0);
        s.Add("Stain", ToonMesh.Disc(.09f, .04f, .01f, 20), Stage.Ink, new Vector3(.13f, .06f, -.17f), g, ink: 0);
    }

    private static void Tag(Stage s)
    {
        Transform g = Tilt(s, 32);
        s.Add("Tag", ToonMesh.Extrude(.1f, new Vector2(-.42f, -.78f), new Vector2(.42f, -.78f), new Vector2(.42f, .38f), new Vector2(.18f, .68f), new Vector2(-.18f, .68f), new Vector2(-.42f, .38f)),
            Stage.Yellow, Vector3.zero, g, ink: Ink);
        s.Add("Eyelet", ToonMesh.Torus(.1f, .045f, 28, 10), Stage.Steel, new Vector3(0, .42f, -.07f), g, ink: .02f);
        s.Add("String", ToonMesh.Torus(.17f, .035f, 28, 10), Stage.Red, new Vector3(0, .66f, -.05f), g, ink: .02f);
        for (int i = 0; i < 3; i++) Block(s, g, new Vector3(0, -i * .22f, -.06f), new Vector3(i == 2 ? .34f : .56f, .06f, .02f), Stage.Ink, 0);
    }

    private static void Key(Stage s, bool broken)
    {
        Transform g = Tilt(s, 45);
        Stage.Paint metal = broken ? Stage.Copper : Stage.Brass;
        s.Add("Bow", ToonMesh.Torus(.25f, .1f, 36, 12), metal, new Vector3(0, .52f, 0), g, ink: Ink);
        if (!broken) Block(s, g, new Vector3(0, -.28f, 0), new Vector3(.17f, 1.05f, .16f), metal);
        else
        {
            Block(s, g, new Vector3(0, .05f, 0), new Vector3(.17f, .40f, .16f), metal);
            Block(s, g, new Vector3(-.14f, -.50f, 0), new Vector3(.17f, .56f, .16f), metal, turn: 20);
        }
        for (int i = 0; i < 2; i++)
            Block(s, g, broken ? new Vector3(.06f + i * .08f, -.50f - i * .21f, 0) : new Vector3(.18f, -.46f - i * .22f, 0), new Vector3(.24f, .12f, .15f), metal, turn: broken ? 20 : 0);
    }

    private static void Notebook(Stage s)
    {
        Transform g = Tilt(s, -10);
        Block(s, g, new Vector3(.05f, -.03f, .1f), new Vector3(1.10f, 1.42f, .2f), Stage.Cream);
        Block(s, g, new Vector3(-.02f, .02f, -.06f), new Vector3(1.10f, 1.46f, .12f), Stage.Red, bevel: .05f);
        Block(s, g, new Vector3(-.44f, .02f, -.1f), new Vector3(.2f, 1.46f, .14f), Stage.DarkWood);
        Block(s, g, new Vector3(.12f, .32f, -.14f), new Vector3(.56f, .32f, .03f), Stage.Cream, .02f);
        Block(s, g, new Vector3(.38f, .02f, -.15f), new Vector3(.07f, 1.5f, .06f), Stage.Ink, 0);
    }

    private static Transform Paper(Stage s, int lines)
    {
        Transform g = Tilt(s, 6);
        Block(s, g, new Vector3(.06f, -.05f, .08f), new Vector3(1.12f, 1.46f, .05f), Stage.Dull);
        Block(s, g, Vector3.zero, new Vector3(1.12f, 1.46f, .05f), Stage.Cream);
        Block(s, g, new Vector3(-.12f, .50f, -.04f), new Vector3(.62f, .11f, .02f), Stage.Ink, 0);
        for (int i = 0; i < lines; i++) Block(s, g, new Vector3(0, .22f - i * .22f, -.04f), new Vector3(.82f, .05f, .02f), Stage.Dull, 0);
        return g;
    }

    private static void Pencil(Stage s)
    {
        Transform g = s.Group("Pencil", new Vector3(.36f, -.34f, -.25f));
        g.localRotation = Quaternion.Euler(0, 0, -40);
        Block(s, g, new Vector3(0, .12f, 0), new Vector3(.19f, .82f, .16f), Stage.Yellow);
        Block(s, g, new Vector3(0, .58f, 0), new Vector3(.19f, .15f, .16f), Stage.Red);
        s.Add("Point", ToonMesh.Extrude(.14f, new Vector2(-.095f, .1f), new Vector2(.095f, .1f), new Vector2(0, -.16f)), Stage.Cream, new Vector3(0, -.38f, 0), g, ink: .03f);
    }

    private static void Seal(Stage s, Stage.Paint paint)
    {
        var at = new Vector3(.30f, -.44f, -.1f);
        s.Add("Ribbon", ToonMesh.Box(new Vector3(.16f, .5f, .04f), .01f), paint, at + new Vector3(-.12f, -.24f, .03f), null, Quaternion.Euler(0, 0, -16), .03f);
        s.Add("Ribbon", ToonMesh.Box(new Vector3(.16f, .5f, .04f), .01f), paint, at + new Vector3(.12f, -.24f, .03f), null, Quaternion.Euler(0, 0, 16), .03f);
        s.Add("Seal", ToonMesh.Gear(14, .27f, .32f, .1f), paint, at, ink: .035f);
        s.Add("Seal face", ToonMesh.Disc(.17f, .05f, .015f, 28), Stage.Cream, at + Vector3.back * .07f, ink: .015f);
    }

    private static void MedicalNote(Stage s)
    {
        Transform g = Tilt(s, 5);
        Block(s, g, new Vector3(0, -.04f, .06f), new Vector3(1.26f, 1.56f, .1f), Stage.Wood);
        Block(s, g, new Vector3(0, -.08f, -.02f), new Vector3(1.04f, 1.30f, .04f), Stage.Cream, .015f);
        Block(s, g, new Vector3(0, .74f, -.08f), new Vector3(.52f, .2f, .14f), Stage.Steel);
        Block(s, g, new Vector3(0, .20f, -.07f), new Vector3(.17f, .52f, .04f), Stage.Red, 0);
        Block(s, g, new Vector3(0, .20f, -.07f), new Vector3(.52f, .17f, .04f), Stage.Red, 0);
        for (int i = 0; i < 2; i++) Block(s, g, new Vector3(0, -.30f - i * .22f, -.05f), new Vector3(.72f, .055f, .02f), Stage.Dull, 0);
    }

    private static void Card(Stage s, bool broken)
    {
        if (!broken)
        {
            Transform g = Tilt(s, 8);
            Block(s, g, Vector3.zero, new Vector3(1.62f, 1.05f, .09f), Stage.Blue, bevel: .04f);
            Chip(s, g, new Vector3(-.42f, .1f, -.08f));
            Block(s, g, new Vector3(.32f, -.26f, -.06f), new Vector3(.66f, .08f, .02f), Stage.Cream, 0);
            s.Add("Light", ToonMesh.Sphere(.13f), Stage.Green, new Vector3(.52f, .24f, -.08f), g, ink: .025f);
            return;
        }
        Transform left = s.Group("Left half", new Vector3(-.40f, .08f, 0)), right = s.Group("Right half", new Vector3(.45f, -.10f, 0));
        left.localRotation = Quaternion.Euler(0, 0, 12);
        right.localRotation = Quaternion.Euler(0, 0, -10);
        s.Add("Half", ToonMesh.Extrude(.09f, new Vector2(-.42f, -.5f), new Vector2(.30f, -.5f), new Vector2(.16f, -.15f), new Vector2(.36f, .12f), new Vector2(.22f, .5f), new Vector2(-.42f, .5f)), Stage.Blue, Vector3.zero, left, ink: Ink);
        s.Add("Half", ToonMesh.Extrude(.09f, new Vector2(-.26f, -.5f), new Vector2(.40f, -.5f), new Vector2(.40f, .5f), new Vector2(-.34f, .5f), new Vector2(-.20f, .12f), new Vector2(-.40f, -.15f)), Stage.Blue, Vector3.zero, right, ink: Ink);
        Chip(s, left, new Vector3(-.12f, .1f, -.08f));
        s.Add("Light", ToonMesh.Sphere(.12f), Stage.Red, new Vector3(.17f, .22f, -.08f), right, ink: .025f);
    }

    private static void Chip(Stage s, Transform parent, Vector3 at)
    {
        Block(s, parent, at, new Vector3(.36f, .32f, .05f), Stage.Brass, .025f);
        Block(s, parent, at + Vector3.back * .035f, new Vector3(.36f, .035f, .02f), Stage.Ink, 0);
        Block(s, parent, at + Vector3.back * .035f, new Vector3(.035f, .32f, .02f), Stage.Ink, 0);
    }

    private static void PunchedCode(Stage s)
    {
        Transform g = Tilt(s, -8);
        Block(s, g, new Vector3(0, 0, .08f), new Vector3(1.4f, 1.4f, .05f), Stage.Glow);
        int[] rows = { 1, 3, 0, 4, 2 };
        s.Add("Card", ToonMesh.PunchCard(5, .28f, .1f, .06f, (x, y) => rows[x] == y), Stage.Copper, Vector3.zero, g, ink: .02f);
    }
}
