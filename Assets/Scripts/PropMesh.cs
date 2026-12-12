using System.Collections.Generic;
using UnityEngine;

// Hand-made, light meshes for the props, built in code so the game still needs no model files.
// Boxes get rounded edges that catch the light, round things are turned on a lathe, and every mesh is cached,
// so a room with fifty books still only builds each book size once. All sizes are in metres.
public static class PropMesh
{
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    static Mesh Cached(string key, System.Func<Mesh> make)
    {
        if (cache.TryGetValue(key, out var mesh) && mesh) return mesh;
        mesh = make(); mesh.name = key; cache[key] = mesh;
        return mesh;
    }
    static string K(float v) => Mathf.RoundToInt(v * 1000).ToString();

    // ---- Rounded box ----
    // A box of the given size whose edges are rounded by `bevel`. Very thin pieces (lines of ink, thin trim)
    // stay plain boxes: a bevel there would be invisible and only add triangles.
    public static Mesh Box(Vector3 size, float bevel = .015f)
    {
        float min = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
        bevel = Mathf.Min(bevel, min * .3f);
        if (bevel < .004f) bevel = 0;
        return Cached("Box " + K(size.x) + "x" + K(size.y) + "x" + K(size.z) + " b" + K(bevel), () => MakeBox(size * .5f, bevel));
    }

    static Mesh MakeBox(Vector3 half, float bevel)
    {
        // Sample points along each axis: the two flat ends plus a quarter-circle of 3 steps at each edge.
        float[] Axis(float h)
        {
            if (bevel <= 0) return new[] { -h, h };
            var list = new List<float> { -h };
            for (int i = 1; i <= 2; i++) list.Add(-h + bevel - bevel * Mathf.Cos(i * Mathf.PI / 6));
            list.Add(-h + bevel); list.Add(h - bevel);
            for (int i = 2; i >= 1; i--) list.Add(h - bevel + bevel * Mathf.Cos(i * Mathf.PI / 6));
            list.Add(h);
            return list.ToArray();
        }
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        var inner = new Vector3(half.x - bevel, half.y - bevel, half.z - bevel);
        // Each face: normal axis n, and two in-plane axes u, v (chosen so the winding faces outward).
        int[,] faces = { { 0, 2, 1 }, { 1, 0, 2 }, { 2, 1, 0 } };
        for (int f = 0; f < 3; f++)
            for (int sign = -1; sign <= 1; sign += 2) {
                int n = faces[f, 0], u = faces[f, 1], v = faces[f, 2];
                if (sign < 0) { int t = u; u = v; v = t; }
                float[] us = Axis(half[u]), vs = Axis(half[v]);
                int start = verts.Count;
                for (int j = 0; j < vs.Length; j++)
                    for (int i = 0; i < us.Length; i++) {
                        var g = Vector3.zero; g[n] = sign * half[n]; g[u] = us[i]; g[v] = vs[j];
                        var c = new Vector3(Mathf.Clamp(g.x, -inner.x, inner.x), Mathf.Clamp(g.y, -inner.y, inner.y), Mathf.Clamp(g.z, -inner.z, inner.z));
                        var d = g - c;
                        var normal = d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.zero;
                        if (normal == Vector3.zero) normal[n] = sign;
                        verts.Add(c + normal * bevel);
                        normals.Add(normal);
                        // Texture coordinates in metres, so wood grain and plaster are the same size on every prop.
                        uvs.Add(new Vector2(g[u], g[v]));
                    }
                for (int j = 0; j < vs.Length - 1; j++)
                    for (int i = 0; i < us.Length - 1; i++) {
                        int a = start + j * us.Length + i, b = a + 1, c2 = a + us.Length, d2 = c2 + 1;
                        tris.Add(a); tris.Add(c2); tris.Add(b);
                        tris.Add(b); tris.Add(c2); tris.Add(d2);
                    }
            }
        return Finish(verts, normals, uvs, tris);
    }

    // ---- Lathe: a profile of (radius, height) points spun around the vertical axis ----
    // rx and rz stretch the result into an oval when they differ. Points with radius 0 close the shape.
    public static Mesh Lathe(string key, Vector2[] profile, int sides = 20, float rx = 1, float rz = 1)
        => Cached("Lathe " + key + " " + sides + " " + K(rx) + " " + K(rz), () => MakeLathe(profile, sides, rx, rz));

    static Mesh MakeLathe(Vector2[] p, int sides, float rx, float rz)
    {
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        // Hard corners where the profile turns sharply (a rim, a base): split the ring so normals stay crisp there.
        var points = new List<Vector2>(); var tangents = new List<Vector2>();
        float run = 0;
        var lengths = new List<float>();
        for (int i = 0; i < p.Length; i++) {
            Vector2 prev = i > 0 ? (p[i] - p[i - 1]).normalized : Vector2.zero, next = i < p.Length - 1 ? (p[i + 1] - p[i]).normalized : Vector2.zero;
            if (i > 0) run += (p[i] - p[i - 1]).magnitude;
            bool sharp = i > 0 && i < p.Length - 1 && Vector2.Dot(prev, next) < .7f;
            if (sharp) { points.Add(p[i]); tangents.Add(prev); lengths.Add(run); points.Add(p[i]); tangents.Add(next); lengths.Add(run); }
            else { points.Add(p[i]); tangents.Add((prev + next).normalized); lengths.Add(run); }
        }
        for (int s = 0; s <= sides; s++) {
            float a = s * Mathf.PI * 2 / sides, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            for (int i = 0; i < points.Count; i++) {
                var pt = points[i]; var t = tangents[i];
                verts.Add(new Vector3(cos * pt.x * rx, pt.y, sin * pt.x * rz));
                // The profile normal points outward from the tangent; oval stretching tilts it.
                var n2 = new Vector2(t.y, -t.x);
                normals.Add(new Vector3(cos * n2.x / rx, n2.y, sin * n2.x / rz).normalized);
                uvs.Add(new Vector2(s / (float)sides * Mathf.PI * Mathf.Max(rx, rz) * .5f * 2, lengths[i]));
            }
        }
        int ring = points.Count;
        for (int s = 0; s < sides; s++)
            for (int i = 0; i < ring - 1; i++) {
                int a = s * ring + i, b = a + 1, c = a + ring, d = c + 1;
                if ((points[i] - points[i + 1]).sqrMagnitude < 1e-12f) continue;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        return Finish(verts, normals, uvs, tris);
    }

    // A cylinder like Unity's (radius from size.x and size.z, height 2 x size.y), but with softly rounded rims.
    public static Mesh Cylinder(Vector3 size)
    {
        float r = .5f, h = size.y, min = Mathf.Min(Mathf.Min(size.x, size.z) * .5f, h);
        float b = Mathf.Min(.012f, min * .25f);
        int sides = Mathf.Max(size.x, size.z) > .25f ? 28 : Mathf.Max(size.x, size.z) > .06f ? 18 : 10;
        // Built at radius .5 and stretched, so the bevel is given relative to the radius.
        float br = b / Mathf.Max(size.x, .001f);
        var profile = b > .002f
            ? new[] { new Vector2(0, -h), new Vector2(r - br, -h), new Vector2(r - br * .3f, -h + b * .3f), new Vector2(r, -h + b), new Vector2(r, h - b), new Vector2(r - br * .3f, h - b * .3f), new Vector2(r - br, h), new Vector2(0, h) }
            : new[] { new Vector2(0, -h), new Vector2(r, -h), new Vector2(r, h), new Vector2(0, h) };
        return Lathe("Cylinder " + K(h) + " " + K(b) + " " + K(br), profile, sides, size.x, size.z);
    }

    // A smooth ball of radius .5 with about 300 triangles (Unity's sphere has 768).
    public static Mesh Sphere
    {
        get {
            var p = new Vector2[11];
            for (int i = 0; i <= 10; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 10; p[i] = new Vector2(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f); }
            p[0].x = 0; p[10].x = 0;
            return Lathe("Sphere", p, 16);
        }
    }

    // A ring: radius R to the middle of the tube, tube radius r. Lies flat (around the vertical axis).
    public static Mesh Torus(float R, float r, int segments = 28, int sides = 10)
        => Cached("Torus " + K(R) + " " + K(r), () => {
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int s = 0; s <= segments; s++) {
                float a = s * Mathf.PI * 2 / segments; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int t = 0; t <= sides; t++) {
                    float b = t * Mathf.PI * 2 / sides; var n = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    verts.Add(dir * R + n * r); normals.Add(n); uvs.Add(new Vector2(s / (float)segments * R * 6, t / (float)sides * r * 6));
                }
            }
            for (int s = 0; s < segments; s++)
                for (int t = 0; t < sides; t++) {
                    int a = s * (sides + 1) + t, b = a + 1, c = a + sides + 1, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
                }
            return Finish(verts, normals, uvs, tris);
        });

    // A five-pointed star with depth, its faces lying in the XY plane, with a small bevel all round.
    public static Mesh Star(float outer, float inner, float depth)
        => Cached("Star " + K(outer) + " " + K(inner) + " " + K(depth), () => {
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            var rim = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? outer : inner; rim[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            float half = depth * .5f, bevel = depth * .35f;
            // Front and back: a raised centre point gives each arm a ridge, like a cast brass star.
            for (int side = -1; side <= 1; side += 2) {
                var tip = new Vector3(0, 0, side * (half + depth * .6f));
                for (int i = 0; i < 10; i++) {
                    Vector2 a = rim[i] * (1 - bevel / outer), b = rim[(i + 1) % 10] * (1 - bevel / outer);
                    var va = new Vector3(a.x, a.y, side * half); var vb = new Vector3(b.x, b.y, side * half);
                    var n = Vector3.Cross(vb - tip, va - tip).normalized * -side;
                    if (Vector3.Dot(n, Vector3.forward * side) < 0) n = -n;
                    int s = verts.Count;
                    verts.Add(tip); verts.Add(va); verts.Add(vb);
                    normals.Add(n); normals.Add(n); normals.Add(n);
                    uvs.Add(Vector2.zero); uvs.Add(a); uvs.Add(b);
                    if (side < 0) { tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); } else { tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); }
                }
            }
            // The edge band, slightly chamfered.
            for (int i = 0; i < 10; i++) {
                Vector2 a = rim[i], b = rim[(i + 1) % 10];
                var n = new Vector3(b.y - a.y, a.x - b.x, 0).normalized;
                int s = verts.Count;
                foreach (var z in new[] { -half, half }) { verts.Add(new Vector3(a.x, a.y, z) * 1); verts.Add(new Vector3(b.x, b.y, z)); }
                for (int k = 0; k < 4; k++) { normals.Add(n); uvs.Add(new Vector2(k / 2, k % 2)); }
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s + 3); tris.Add(s + 2);
                // Chamfer from the band to the faces.
                for (int side = -1; side <= 1; side += 2) {
                    Vector2 ai = a * (1 - bevel / outer), bi = b * (1 - bevel / outer);
                    var p0 = new Vector3(a.x, a.y, side * half); var p1 = new Vector3(b.x, b.y, side * half);
                    var p2 = new Vector3(ai.x, ai.y, side * half); var p3 = new Vector3(bi.x, bi.y, side * half);
                    var cn = (n + Vector3.forward * side).normalized;
                    int c = verts.Count;
                    verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
                    for (int k = 0; k < 4; k++) { normals.Add(cn); uvs.Add(Vector2.zero); }
                    if (side < 0) { tris.Add(c); tris.Add(c + 2); tris.Add(c + 1); tris.Add(c + 1); tris.Add(c + 2); tris.Add(c + 3); }
                    else { tris.Add(c); tris.Add(c + 1); tris.Add(c + 2); tris.Add(c + 1); tris.Add(c + 3); tris.Add(c + 2); }
                }
            }
            return Finish(verts, normals, uvs, tris);
        });

    static Mesh Finish(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
    {
        var mesh = new Mesh();
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    // ---- Profiles used by several props (radius, height), bottom to top ----
    public static Vector2[] BellProfile(float r, float h) => new[] {
        new Vector2(0, h * .02f), new Vector2(r * .9f, 0), new Vector2(r, h * .04f), new Vector2(r * .88f, h * .12f),
        new Vector2(r * .7f, h * .35f), new Vector2(r * .56f, h * .62f), new Vector2(r * .5f, h * .82f),
        new Vector2(r * .38f, h * .95f), new Vector2(0, h) };
    public static Vector2[] CandleProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, h * .82f), new Vector2(r * 1.06f, h * .88f), new Vector2(r * .95f, h * .96f),
        new Vector2(r * .6f, h), new Vector2(0, h * .97f) };
    public static Vector2[] FlameProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r * .7f, h * .12f), new Vector2(r, h * .3f), new Vector2(r * .8f, h * .6f), new Vector2(r * .35f, h * .88f), new Vector2(0, h) };
    public static Vector2[] TurnedLegProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r * .75f, 0), new Vector2(r * .9f, h * .03f), new Vector2(r * .7f, h * .1f), new Vector2(r * .55f, h * .35f),
        new Vector2(r * .75f, h * .5f), new Vector2(r * .55f, h * .62f), new Vector2(r * .62f, h * .82f), new Vector2(r, h * .86f), new Vector2(r, h), new Vector2(0, h) };
    public static Vector2[] BarrelProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r * .82f, 0), new Vector2(r * .95f, h * .25f), new Vector2(r, h * .5f), new Vector2(r * .95f, h * .75f),
        new Vector2(r * .82f, h), new Vector2(0, h) };
    public static Vector2[] BalloonProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r * .12f, h * .02f), new Vector2(r * .1f, h * .06f), new Vector2(r * .5f, h * .16f), new Vector2(r * .88f, h * .36f),
        new Vector2(r, h * .58f), new Vector2(r * .88f, h * .8f), new Vector2(r * .5f, h * .96f), new Vector2(0, h) };
    public static Vector2[] VaseProfile(float r, float h) => new[] {
        new Vector2(0, 0), new Vector2(r * .6f, 0), new Vector2(r, h * .35f), new Vector2(r * .9f, h * .6f), new Vector2(r * .45f, h * .8f),
        new Vector2(r * .5f, h * .95f), new Vector2(r * .62f, h), new Vector2(0, h) };
}
