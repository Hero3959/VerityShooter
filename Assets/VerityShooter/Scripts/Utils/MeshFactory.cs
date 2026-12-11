using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace VerityShooter.Utils
{
    public static class MeshFactory
    {
        public static Mesh CreateUVSphere(float radius, int segments = 24, int rings = 16)
        {
            segments = Mathf.Max(3, segments);
            rings = Mathf.Max(2, rings);
            List<Vector3> verts = new List<Vector3>((segments + 1) * (rings + 1));
            List<Vector3> normals = new List<Vector3>(verts.Capacity);
            List<Vector2> uvs = new List<Vector2>(verts.Capacity);
            List<int> tris = new List<int>(segments * rings * 6);

            for (int lat = 0; lat <= rings; lat++)
            {
                float theta = Mathf.PI * lat / rings;
                float y = Mathf.Cos(theta) * radius;
                float rxz = Mathf.Sin(theta) * radius;
                for (int lon = 0; lon <= segments; lon++)
                {
                    float phi = 2f * Mathf.PI * lon / segments;
                    Vector3 p = new Vector3(Mathf.Cos(phi) * rxz, y, Mathf.Sin(phi) * rxz);
                    verts.Add(p);
                    normals.Add(radius > 0.0001f ? p / radius : Vector3.up);
                    uvs.Add(new Vector2((float)lon / segments, 1f - (float)lat / rings));
                }
            }

            for (int lat = 0; lat < rings; lat++)
            {
                for (int lon = 0; lon < segments; lon++)
                {
                    int i0 = lat * (segments + 1) + lon;
                    int i1 = i0 + 1;
                    int i2 = i0 + segments + 1;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            Mesh mesh = new Mesh { name = "VeritySphere" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Spherical cap pointing down local +Z, UV projected for the face texture.</summary>
        public static Mesh CreateFaceCap(float radius, float capAngleDegrees = 67f, int segments = 24, int rings = 9)
        {
            float cap = Mathf.Clamp(capAngleDegrees, 5f, 170f) * Mathf.Deg2Rad;
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float denom = Mathf.Max(0.001f, radius * Mathf.Sin(cap) * 1.08f);
            for (int r = 0; r <= rings; r++)
            {
                float theta = cap * r / rings;
                float st = Mathf.Sin(theta);
                float ct = Mathf.Cos(theta);
                for (int s = 0; s <= segments; s++)
                {
                    float phi = 2f * Mathf.PI * s / segments;
                    Vector3 p = new Vector3(st * Mathf.Cos(phi), st * Mathf.Sin(phi), ct) * radius;
                    verts.Add(p);
                    normals.Add(p.normalized);
                    uvs.Add(new Vector2(0.5f + p.x / (2f * denom), 0.5f + p.y / (2f * denom)));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int i0 = r * (segments + 1) + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + segments + 1;
                    int i3 = i2 + 1;
                    if (r > 0)
                    {
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    }
                    if (r < rings - 1)
                    {
                        tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    }
                }
            }

            Mesh mesh = new Mesh { name = "VerityFaceCap" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCylinder(float bottomRadius, float topRadius, float height, int segments = 8, bool capBottom = true, bool capTop = true)
        {
            segments = Mathf.Max(3, segments);
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();

            for (int i = 0; i <= segments; i++)
            {
                float phi = 2f * Mathf.PI * i / segments;
                float cx = Mathf.Cos(phi);
                float sz = Mathf.Sin(phi);
                v.Add(new Vector3(cx * bottomRadius, 0f, sz * bottomRadius));
                v.Add(new Vector3(cx * topRadius, height, sz * topRadius));
                n.Add(new Vector3(cx, 0f, sz).normalized);
                n.Add(new Vector3(cx, 0f, sz).normalized);
                uv.Add(new Vector2((float)i / segments, 0f));
                uv.Add(new Vector2((float)i / segments, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(b); t.Add(d); t.Add(c);
            }

            if (capBottom && bottomRadius > 0.001f)
            {
                int start = v.Count;
                v.Add(Vector3.zero); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segments; i++)
                {
                    float phi = 2f * Mathf.PI * i / segments;
                    v.Add(new Vector3(Mathf.Cos(phi) * bottomRadius, 0f, Mathf.Sin(phi) * bottomRadius));
                    n.Add(Vector3.down);
                    uv.Add(new Vector2(0.5f + Mathf.Cos(phi) * 0.5f, 0.5f + Mathf.Sin(phi) * 0.5f));
                }
                for (int i = 0; i < segments; i++) { t.Add(start); t.Add(start + 1 + i); t.Add(start + 2 + i); }
            }

            if (capTop && topRadius > 0.001f)
            {
                int start = v.Count;
                v.Add(new Vector3(0f, height, 0f)); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segments; i++)
                {
                    float phi = 2f * Mathf.PI * i / segments;
                    v.Add(new Vector3(Mathf.Cos(phi) * topRadius, height, Mathf.Sin(phi) * topRadius));
                    n.Add(Vector3.up);
                    uv.Add(new Vector2(0.5f + Mathf.Cos(phi) * 0.5f, 0.5f + Mathf.Sin(phi) * 0.5f));
                }
                for (int i = 0; i < segments; i++) { t.Add(start); t.Add(start + 2 + i); t.Add(start + 1 + i); }
            }

            Mesh mesh = new Mesh { name = "VerityCylinder" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCone(float radius, float height, int segments = 8, bool cap = true)
        {
            return CreateCylinder(radius, 0.0001f, height, segments, cap);
        }

        public static Mesh CreateRing(float innerRadius, float outerRadius, int segments = 48)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float phi = 2f * Mathf.PI * i / segments;
                float c = Mathf.Cos(phi);
                float s = Mathf.Sin(phi);
                v.Add(new Vector3(c * innerRadius, 0f, s * innerRadius));
                v.Add(new Vector3(c * outerRadius, 0f, s * outerRadius));
                n.Add(Vector3.up); n.Add(Vector3.up);
                uv.Add(new Vector2(c * 0.5f + 0.5f, s * 0.5f + 0.5f));
                uv.Add(new Vector2(c * 0.5f + 0.5f, s * 0.5f + 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                t.Add(a); t.Add(a + 2); t.Add(a + 1);
                t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
            }
            Mesh mesh = new Mesh { name = "VerityRing" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateGrassTuft()
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            float w = 0.34f;
            float h = 0.85f;
            for (int blade = 0; blade < 3; blade++)
            {
                float a = blade * Mathf.PI / 3f;
                Vector3 right = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w;
                Vector3 up = Vector3.up * h;
                int b = v.Count;
                v.Add(-right); v.Add(right); v.Add(-right + up); v.Add(right + up);
                for (int i = 0; i < 4; i++) { n.Add(Vector3.up); uv.Add(Vector2.zero); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b + 1); t.Add(b + 3); t.Add(b + 2);
                // back side
                t.Add(b + 2); t.Add(b + 1); t.Add(b);
                t.Add(b + 2); t.Add(b + 3); t.Add(b + 1);
            }
            Mesh mesh = new Mesh { name = "VerityGrassTuft" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateFlowerHead()
        {
            Mesh sphere = CreateUVSphere(0.16f, 7, 5);
            sphere.name = "VerityFlowerHead";
            return sphere;
        }

        public static Mesh CreateIcosphere(int subdivisions = 1, float radius = 1f)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] baseVerts =
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f)
            };
            for (int i = 0; i < baseVerts.Length; i++) baseVerts[i] = baseVerts[i].normalized;
            int[] baseTris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            List<Vector3> verts = new List<Vector3>(baseVerts);
            List<int> tris = new List<int>(baseTris);
            for (int s = 0; s < Mathf.Max(0, subdivisions); s++)
            {
                Dictionary<long, int> midpoints = new Dictionary<long, int>();
                List<int> next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(verts, midpoints, a, b);
                    int bc = Midpoint(verts, midpoints, b, c);
                    int ca = Midpoint(verts, midpoints, c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            for (int i = 0; i < verts.Count; i++) verts[i] *= radius;
            Mesh mesh = new Mesh { name = "VerityIcosphere" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Midpoint(List<Vector3> verts, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int idx)) return idx;
            Vector3 mid = (verts[a] + verts[b]) * 0.5f;
            mid.Normalize();
            verts.Add(mid);
            idx = verts.Count - 1;
            cache[key] = idx;
            return idx;
        }

        public static Mesh CreateRock(int seed, float radius = 1f)
        {
            Mesh mesh = CreateIcosphere(1, radius);
            Vector3[] verts = mesh.vertices;
            float sx = 0.85f + Hash01(seed, 1) * 0.5f;
            float sy = 0.6f + Hash01(seed, 2) * 0.5f;
            float sz = 0.85f + Hash01(seed, 3) * 0.5f;
            for (int i = 0; i < verts.Length; i++)
            {
                float j = 0.84f + Hash01(seed * 31 + i, 7) * 0.3f;
                verts[i] = new Vector3(verts[i].x * sx * j, verts[i].y * sy * j, verts[i].z * sz * j);
            }
            mesh.vertices = verts;
            return MakeFlat(mesh, "VerityRock");
        }

        public static Mesh CreateBush(int seed, float radius = 0.7f)
        {
            Mesh mesh = CreateIcosphere(1, radius);
            Vector3[] verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                float j = 0.8f + Hash01(seed * 17 + i, 3) * 0.45f;
                verts[i] = new Vector3(verts[i].x * j, verts[i].y * j * 0.8f, verts[i].z * j);
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateQuad(float width = 1f, float height = 1f)
        {
            Mesh mesh = new Mesh { name = "VerityQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, -height * 0.5f, 0f),
                new Vector3(-width * 0.5f, height * 0.5f, 0f),
                new Vector3(width * 0.5f, height * 0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateBox(Vector3 size)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.Destroy(temp);
            // Do not mutate the built-in cube asset; make a copy.
            Mesh copy = UnityEngine.Object.Instantiate(mesh);
            copy.name = "VerityBox";
            Vector3[] v = copy.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], size);
            copy.vertices = v;
            copy.RecalculateNormals();
            copy.RecalculateBounds();
            return copy;
        }

        public static Mesh MakeFlat(Mesh mesh, string name)
        {
            Vector3[] v = mesh.vertices;
            int[] tris = mesh.triangles;
            List<Vector3> nv = new List<Vector3>(tris.Length);
            List<Vector3> nn = new List<Vector3>(tris.Length);
            List<Vector2> nuv = new List<Vector2>(tris.Length);
            Vector2[] uv = mesh.uv;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                nv.Add(a); nv.Add(b); nv.Add(c);
                nn.Add(normal); nn.Add(normal); nn.Add(normal);
                if (uv != null && uv.Length == v.Length)
                {
                    nuv.Add(uv[tris[i]]); nuv.Add(uv[tris[i + 1]]); nuv.Add(uv[tris[i + 2]]);
                }
            }
            Mesh flat = new Mesh { name = name };
            flat.SetVertices(nv);
            flat.SetNormals(nn);
            if (nuv.Count == nv.Count) flat.SetUVs(0, nuv);
            flat.SetTriangles(Enumerable.Range(0, nv.Count).ToArray(), 0);
            flat.RecalculateBounds();
            return flat;
        }

        public static Mesh Combine(List<Mesh> meshes, List<Matrix4x4> transforms, bool mergeSubMeshes, string name)
        {
            CombineInstance[] instances = new CombineInstance[meshes.Count];
            for (int i = 0; i < meshes.Count; i++)
            {
                instances[i] = new CombineInstance
                {
                    mesh = meshes[i],
                    transform = i < transforms.Count ? transforms[i] : Matrix4x4.identity
                };
            }
            Mesh result = new Mesh { name = name };
            result.CombineMeshes(instances, mergeSubMeshes, true);
            result.RecalculateBounds();
            return result;
        }

        public static TreeLodSet CreateTree(int seed, int variant)
        {
            bool pine = variant % 2 == 0;
            Color[] leafColors =
            {
                new Color(0.27f, 0.52f, 0.22f),
                new Color(0.22f, 0.46f, 0.19f),
                new Color(0.38f, 0.58f, 0.24f),
                new Color(0.18f, 0.40f, 0.22f)
            };
            Color leaf = leafColors[Mathf.Abs(seed) % leafColors.Length];
            Material bark = MaterialFactory.Lit("bark", new Color(0.36f, 0.24f, 0.14f), 0.08f);
            Material leaves = MaterialFactory.Lit("leaf_" + variant, leaf, 0.12f);

            Mesh[] lods = new Mesh[3];
            for (int lod = 0; lod < 3; lod++)
            {
                int detail = lod == 0 ? 1 : (lod == 1 ? 1 : 0);
                int segments = lod == 0 ? 8 : (lod == 1 ? 6 : 5);
                float height = 4.2f + (seed % 10) * 0.14f;
                float trunkR = 0.24f + (seed % 5) * 0.02f;
                Mesh trunk = CreateCylinder(trunkR * 1.35f, trunkR * 0.7f, height * 0.72f, lod == 0 ? 7 : 5);
                List<Mesh> canopy = new List<Mesh>();
                List<Matrix4x4> canopyM = new List<Matrix4x4>();

                if (pine)
                {
                    int layers = lod == 0 ? 3 : (lod == 1 ? 2 : 1);
                    for (int i = 0; i < layers; i++)
                    {
                        float r = (1.35f - i * 0.28f) * (1f + (seed % 7) * 0.015f);
                        float h = 1.6f - i * 0.12f;
                        Mesh cone = CreateCone(r, h, segments, true);
                        canopy.Add(cone);
                        canopyM.Add(Matrix4x4.TRS(new Vector3(0f, height * 0.42f + i * 1.08f, 0f), Quaternion.Euler(0f, seed * 37f + i * 55f, 0f), Vector3.one));
                    }
                }
                else
                {
                    int blobs = lod == 0 ? 4 : (lod == 1 ? 3 : 1);
                    for (int i = 0; i < blobs; i++)
                    {
                        float r = 1.45f - i * 0.22f;
                        Mesh blob = CreateIcosphere(detail, r);
                        if (lod == 0) blob = MakeFlat(blob, "VerityLeafBlob");
                        float angle = (seed * 41f + i * 91f) * Mathf.Deg2Rad;
                        Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.55f, height * 0.55f + i * 0.62f, Mathf.Sin(angle) * 0.55f);
                        canopy.Add(blob);
                        canopyM.Add(Matrix4x4.TRS(offset, Quaternion.Euler(0f, seed * 19f, 0f), new Vector3(1f, 0.9f, 1f)));
                    }
                }

                Mesh canopyCombined = Combine(canopy, canopyM, true, "VerityCanopy");
                List<Mesh> parts = new List<Mesh> { trunk, canopyCombined };
                List<Matrix4x4> partM = new List<Matrix4x4> { Matrix4x4.identity, Matrix4x4.identity };
                Mesh tree = Combine(parts, partM, false, "VerityTree_LOD" + lod);
                lods[lod] = tree;
            }

            return new TreeLodSet
            {
                lods = lods,
                barkMaterial = bark,
                leafMaterial = leaves
            };
        }

        public static float Hash01(int a, int b)
        {
            unchecked
            {
                int h = a * 73856093 ^ b * 19349663;
                h ^= h >> 13;
                h *= 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }
        }
    }

    public class TreeLodSet
    {
        public Mesh[] lods;
        public Material barkMaterial;
        public Material leafMaterial;
    }
}
