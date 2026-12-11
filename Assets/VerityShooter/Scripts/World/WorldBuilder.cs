using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VerityShooter.Core;
using VerityShooter.Utils;

namespace VerityShooter.World
{
    /// <summary>
    /// Builds the entire open forest at runtime: a rolling terrain mesh with a collider,
    /// dirt roads, instanced grass, LOD trees, rocks, a small village, the Lord Verity
    /// stone circle and a hidden grove. Nothing here relies on scene assets, so the
    /// project opens and runs from an empty scene.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        public const float HalfSize = 150f;
        public const float TerrainSize = HalfSize * 2f;
        public const float ArenaRadius = 24f;

        private const int TerrainResolution = 160;
        private const float RoadHalfWidth = 2.9f;
        private const float VillageClearRadius = 26f;

        private const float SpawnX = 0f;
        private const float SpawnZ = -108f;
        private const float VillageX = 0f;
        private const float VillageZ = 18f;
        private const float ArenaX = 96f;
        private const float ArenaZ = 62f;
        private const float SecretX = -96f;
        private const float SecretZ = -72f;

        public Vector3 PlayerSpawn { get; private set; }
        public Vector3 VillageCenter { get; private set; }
        public Vector3 BossArenaCenter { get; private set; }
        public Vector3 SecretCenter { get; private set; }
        public SecretShrine Secret { get; private set; }

        public Bounds WorldBounds => new Bounds(Vector3.zero, new Vector3(TerrainSize, 120f, TerrainSize));

        private static readonly Vector2[] RoadToVillage =
        {
            new Vector2(0f, -108f), new Vector2(1f, -82f), new Vector2(-5f, -52f),
            new Vector2(-2f, -20f), new Vector2(0f, 18f)
        };

        private static readonly Vector2[] RoadVillageToArena =
        {
            new Vector2(0f, 18f), new Vector2(26f, 26f), new Vector2(53f, 37f),
            new Vector2(78f, 50f), new Vector2(96f, 62f)
        };

        private static readonly Vector2[] RoadVillageToSecret =
        {
            new Vector2(0f, 18f), new Vector2(-27f, 5f), new Vector2(-55f, -18f),
            new Vector2(-80f, -46f), new Vector2(-96f, -72f)
        };

        private static readonly Vector2[] RoadSecretToArena =
        {
            new Vector2(-96f, -72f), new Vector2(-66f, -106f), new Vector2(-10f, -121f),
            new Vector2(54f, -92f), new Vector2(96f, 62f)
        };

        private static readonly Vector2[][] Roads =
        {
            RoadToVillage, RoadVillageToArena, RoadVillageToSecret, RoadSecretToArena
        };

        private float _spawnHeight;
        private float _villageHeight;
        private float _arenaHeight;
        private float _secretHeight;

        private GameObject[] _treePrefabs;
        private Mesh[] _rockMeshes;
        private Mesh[] _bushMeshes;

        private Material _terrainMaterial;
        private Material _roadMaterial;
        private Material _stoneMaterial;
        private Material _woodMaterial;
        private Material _darkWoodMaterial;
        private Material _roofMaterial;
        private Material _warmWindowMaterial;
        private Material _runeMaterial;
        private Material _mountainMaterial;

        private Transform _terrainRoot;
        private Transform _forestRoot;
        private Transform _rocksRoot;
        private Transform _villageRoot;
        private Transform _arenaRoot;
        private Transform _secretRoot;

        public static WorldBuilder Create(Transform parent)
        {
            GameObject go = new GameObject("World");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            WorldBuilder world = go.AddComponent<WorldBuilder>();
            world.Build();
            return world;
        }

        private void Build()
        {
            _spawnHeight = RawHeight(SpawnX, SpawnZ);
            _villageHeight = RawHeight(VillageX, VillageZ) + 0.15f;
            _arenaHeight = RawHeight(ArenaX, ArenaZ) + 0.85f;
            _secretHeight = RawHeight(SecretX, SecretZ);

            VillageCenter = new Vector3(VillageX, _villageHeight, VillageZ);
            BossArenaCenter = new Vector3(ArenaX, _arenaHeight, ArenaZ);
            SecretCenter = new Vector3(SecretX, _secretHeight, SecretZ);
            PlayerSpawn = new Vector3(SpawnX, _spawnHeight + 0.15f, SpawnZ);

            _treePrefabs = new GameObject[0]; // FBX trees disabled — procedural trees render correctly

            _rockMeshes = new Mesh[10];
            _bushMeshes = new Mesh[10];
            for (int i = 0; i < _rockMeshes.Length; i++)
            {
                _rockMeshes[i] = MeshFactory.CreateRock(31 + i * 7, 1f);
                _bushMeshes[i] = MeshFactory.CreateBush(73 + i * 11, 0.75f);
            }

            CreateMaterials();
            BuildTerrain();
            BuildRoads();
            BuildDistantMountains();
            BuildLighting();
            BuildClouds();
            BuildForest();
            BuildRockField();
            BuildVillage();
            BuildBossArena();
            BuildSecretGrove();
            BuildBoundary();
            BuildGroundCover();

            NavMeshRuntimeBuilder.Build(WorldBounds);
            Debug.Log("[VerityShooter] World built: " + HalfSize * 2f + "m forest, village, boss arena and secret grove.");
        }

        // ------------------------------------------------------------------ height map

        /// <summary>Analytic height used by the mesh, props and gameplay. Never recurses into flattening.</summary>
        private float RawHeight(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.0082f + 13.7f, z * 0.0082f + 4.2f) - 0.5f) * 13f;
            h += (Mathf.PerlinNoise(x * 0.031f + 2.1f, z * 0.031f + 17.3f) - 0.5f) * 3.4f;
            h += (Mathf.PerlinNoise(x * 0.094f + 9.3f, z * 0.094f + 6.8f) - 0.5f) * 0.9f;

            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (edge > HalfSize - 34f)
            {
                float rim = (edge - (HalfSize - 34f)) / 34f;
                h += rim * rim * 14f;
            }
            return h;
        }

        public float SampleHeight(float x, float z)
        {
            float h = RawHeight(x, z);
            h = Flatten(h, x, z, SpawnX, SpawnZ, 9f, 22f, _spawnHeight);
            h = Flatten(h, x, z, VillageX, VillageZ, 24f, 35f, _villageHeight);
            h = Flatten(h, x, z, ArenaX, ArenaZ, 22f, 31f, _arenaHeight);
            h = Flatten(h, x, z, SecretX, SecretZ, 12f, 20f, _secretHeight);
            return h;
        }

        private static float Flatten(float height, float x, float z, float cx, float cz, float inner, float outer, float target)
        {
            float distance = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
            if (distance >= outer) return height;
            float t = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distance - inner) / Mathf.Max(0.001f, outer - inner)));
            return Mathf.Lerp(height, target, t);
        }

        // ------------------------------------------------------------------ queries

        public bool IsInsideWorld(float x, float z, float margin = 0f)
        {
            return Mathf.Abs(x) <= HalfSize - margin && Mathf.Abs(z) <= HalfSize - margin;
        }

        public bool IsInBossArena(Vector3 position, float margin = 0f)
        {
            float dx = position.x - ArenaX;
            float dz = position.z - ArenaZ;
            float radius = ArenaRadius + Mathf.Max(0f, margin);
            return dx * dx + dz * dz <= radius * radius;
        }

        public float DistanceToVillage(float x, float z)
        {
            return Vector2.Distance(new Vector2(x, z), new Vector2(VillageX, VillageZ));
        }

        public float RoadDistance(float x, float z)
        {
            Vector2 point = new Vector2(x, z);
            float best = float.MaxValue;
            for (int path = 0; path < Roads.Length; path++)
            {
                Vector2[] nodes = Roads[path];
                for (int i = 0; i < nodes.Length - 1; i++)
                {
                    float d = DistanceToSegment(point, nodes[i], nodes[i + 1]);
                    if (d < best) best = d;
                }
            }
            return best;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq < 0.0001f) return Vector2.Distance(point, a);
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq);
            return Vector2.Distance(point, a + ab * t);
        }

        public void ResetRunState()
        {
            if (Secret != null) Secret.ResetForRun();
        }

        // ------------------------------------------------------------------ materials

        private void CreateMaterials()
        {
            _terrainMaterial = MaterialFactory.TexturedLit("terrain_grass", TextureFactory.GrassTexture(256), Color.white, 0.08f);
            _roadMaterial = MaterialFactory.TexturedLit("terrain_road", TextureFactory.DirtTexture(256), Color.white, 0.06f);
            _stoneMaterial = MaterialFactory.TexturedLit("world_stone", TextureFactory.RockTexture(256), Color.white, 0.08f);
            _woodMaterial = MaterialFactory.TexturedLit("village_wood", TextureFactory.WoodTexture(128), Color.white, 0.05f);
            _darkWoodMaterial = MaterialFactory.TexturedLit("village_wood_dark", TextureFactory.WoodTexture(128, true), Color.white, 0.05f);
            _roofMaterial = MaterialFactory.Lit("village_roof", new Color(0.34f, 0.18f, 0.13f), 0.1f);
            _warmWindowMaterial = MaterialFactory.Lit("village_window", new Color(1f, 0.79f, 0.35f), 0.35f);
            MaterialFactory.SetEmission(_warmWindowMaterial, new Color(1f, 0.62f, 0.18f), 1.35f);
            _runeMaterial = MaterialFactory.Lit("arena_rune", new Color(0.68f, 0.34f, 1f), 0.6f);
            MaterialFactory.SetEmission(_runeMaterial, new Color(0.7f, 0.32f, 1f), 2.1f);
            _mountainMaterial = MaterialFactory.Lit("distant_mountain", new Color(0.3f, 0.38f, 0.37f), 0.02f);
        }

        // ------------------------------------------------------------------ terrain

        private void BuildTerrain()
        {
            int side = TerrainResolution + 1;
            Vector3[] vertices = new Vector3[side * side];
            Vector2[] uvs = new Vector2[vertices.Length];
            const float tiling = 44f;

            for (int z = 0; z < side; z++)
            {
                float wz = -HalfSize + TerrainSize * z / TerrainResolution;
                for (int x = 0; x < side; x++)
                {
                    float wx = -HalfSize + TerrainSize * x / TerrainResolution;
                    int index = z * side + x;
                    vertices[index] = new Vector3(wx, SampleHeight(wx, wz), wz);
                    uvs[index] = new Vector2(wx / TerrainSize * tiling, wz / TerrainSize * tiling);
                }
            }

            int[] triangles = new int[TerrainResolution * TerrainResolution * 6];
            int t = 0;
            for (int z = 0; z < TerrainResolution; z++)
            {
                for (int x = 0; x < TerrainResolution; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;
                    triangles[t++] = i0;
                    triangles[t++] = i2;
                    triangles[t++] = i1;
                    triangles[t++] = i1;
                    triangles[t++] = i2;
                    triangles[t++] = i3;
                }
            }

            Mesh mesh = new Mesh { name = "ForestTerrain" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject terrain = new GameObject("Terrain");
            terrain.transform.SetParent(transform, false);
            terrain.isStatic = true;
            MeshFilter filter = terrain.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = terrain.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _terrainMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            MeshCollider collider = terrain.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            _terrainRoot = terrain.transform;
        }

        private void BuildRoads()
        {
            List<Vector3> vertices = new List<Vector3>(4096);
            List<Vector2> uvs = new List<Vector2>(4096);
            List<int> triangles = new List<int>(8192);
            const float step = 2.4f;

            for (int path = 0; path < Roads.Length; path++)
            {
                Vector2[] nodes = Roads[path];
                int startVertex = vertices.Count;
                float travelled = 0f;

                for (int i = 0; i < nodes.Length - 1; i++)
                {
                    Vector2 a = nodes[i];
                    Vector2 b = nodes[i + 1];
                    float length = Vector2.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(length / step));
                    Vector2 direction = (b - a).normalized;
                    Vector2 side = new Vector2(-direction.y, direction.x) * RoadHalfWidth;

                    for (int s = 0; s <= steps; s++)
                    {
                        if (i > 0 && s == 0) continue;
                        float u = s / (float)steps;
                        Vector2 p = Vector2.Lerp(a, b, u);
                        Vector2 left = p - side;
                        Vector2 right = p + side;
                        float yLeft = SampleHeight(left.x, left.y) + 0.055f;
                        float yRight = SampleHeight(right.x, right.y) + 0.055f;
                        float v = (travelled + length * u) / 5f;
                        vertices.Add(new Vector3(left.x, yLeft, left.y));
                        vertices.Add(new Vector3(right.x, yRight, right.y));
                        uvs.Add(new Vector2(0f, v));
                        uvs.Add(new Vector2(1f, v));
                    }
                    travelled += length;
                }

                int pairs = (vertices.Count - startVertex) / 2;
                for (int i = 0; i < pairs - 1; i++)
                {
                    int a = startVertex + i * 2;
                    int b = a + 1;
                    int c = a + 2;
                    int d = a + 3;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            Mesh mesh = new Mesh { name = "DirtRoads" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject roads = new GameObject("Dirt Roads");
            roads.transform.SetParent(transform, false);
            roads.isStatic = true;
            MeshFilter filter = roads.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = roads.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _roadMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        private void BuildDistantMountains()
        {
            Transform root = new GameObject("Distant Mountains").transform;
            root.SetParent(transform, false);
            System.Random rng = new System.Random(4211);

            for (int i = 0; i < 22; i++)
            {
                float angle = i / 22f * Mathf.PI * 2f + Next(rng, -0.06f, 0.06f);
                float radius = Next(rng, 205f, 265f);
                float height = Next(rng, 44f, 86f);
                float baseRadius = Next(rng, 28f, 48f);
                Mesh mesh = MeshFactory.CreateCone(baseRadius, height, 6, false);
                GameObject mountain = new GameObject("Mountain_" + i);
                mountain.transform.SetParent(root, false);
                mountain.transform.position = new Vector3(Mathf.Cos(angle) * radius, -18f, Mathf.Sin(angle) * radius);
                mountain.transform.rotation = Quaternion.Euler(0f, Next(rng, 0f, 360f), 0f);
                MeshFilter filter = mountain.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = mountain.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _mountainMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private void BuildLighting()
        {
            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.82f);
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sun.shadowBias = 0.035f;
            sun.shadowNormalBias = 0.32f;
            sun.shadowNearPlane = 0.3f;

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.73f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.53f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.19f, 0.24f, 0.16f);
            RenderSettings.ambientIntensity = 0.95f;
            RenderSettings.reflectionIntensity = 0.55f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0023f;
            RenderSettings.fogColor = new Color(0.73f, 0.85f, 0.92f);

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader) { name = "Verity Sky" };
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.38f, 0.62f, 0.86f));
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.42f, 0.52f, 0.38f));
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.15f);
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.052f);
                if (sky.HasProperty("_SunSizeConvergence")) sky.SetFloat("_SunSizeConvergence", 3.2f);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.28f);
                RenderSettings.skybox = sky;
            }

            DynamicGI.UpdateEnvironment();
        }

        private void BuildClouds()
        {
            Transform root = new GameObject("Clouds").transform;
            root.SetParent(transform, false);
            Mesh sphere = MeshFactory.CreateUVSphere(1f, 16, 10);
            Material cloudMaterial = MaterialFactory.UniqueTransparent(new Color(1f, 1f, 1f, 0.5f));
            System.Random rng = new System.Random(9007);

            for (int i = 0; i < 12; i++)
            {
                GameObject cluster = new GameObject("Cloud_" + i);
                cluster.transform.SetParent(root, false);
                cluster.transform.position = new Vector3(Next(rng, -130f, 130f), Next(rng, 58f, 88f), Next(rng, -130f, 130f));
                CloudDrift drift = cluster.AddComponent<CloudDrift>();
                drift.Speed = Next(rng, 0.55f, 1.5f);
                drift.Limit = 185f;

                int puffs = rng.Next(4, 7);
                for (int p = 0; p < puffs; p++)
                {
                    GameObject puff = new GameObject("Puff");
                    puff.transform.SetParent(cluster.transform, false);
                    puff.transform.localPosition = new Vector3(Next(rng, -8f, 8f), Next(rng, -1.5f, 2.5f), Next(rng, -6f, 6f));
                    puff.transform.localScale = new Vector3(Next(rng, 8f, 17f), Next(rng, 3f, 5.2f), Next(rng, 6f, 13f));
                    MeshFilter filter = puff.AddComponent<MeshFilter>();
                    filter.sharedMesh = sphere;
                    MeshRenderer renderer = puff.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = cloudMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
        }

        // ------------------------------------------------------------------ forest and rocks

        private void BuildForest()
        {
            _forestRoot = new GameObject("Forest").transform;
            _forestRoot.SetParent(transform, false);
            System.Random rng = new System.Random(20260214);
            int count = QualityCount(150, 245, 345);

            int placed = 0;
            int attempts = 0;
            while (placed < count && attempts < count * 12)
            {
                attempts++;
                float x = Next(rng, -HalfSize + 11f, HalfSize - 11f);
                float z = Next(rng, -HalfSize + 11f, HalfSize - 11f);
                if (!IsFreeForProp(x, z, 4.4f, VillageClearRadius, 5f, 13f, 9f)) continue;

                float scale = Next(rng, 0.82f, 1.55f);
                int variant = rng.Next(0, _treePrefabs.Length);
                Vector3 position = new Vector3(x, SampleHeight(x, z) - 0.08f, z);
                float yaw = Next(rng, 0f, 360f);
                CreateTree(position, yaw, scale, variant, placed);
                placed++;
            }
        }

        private GameObject LoadTreePrefab(string resourcePath)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning("[WorldBuilder] Tree prefab NOT FOUND: " + resourcePath);
                return null;
            }
            Debug.Log("[WorldBuilder] Loaded tree prefab: " + resourcePath + " name=" + prefab.name);
            return prefab;
        }

        private void CreateTree(Vector3 position, float yaw, float scale, int variant, int index)
        {
            GameObject prefab = _treePrefabs != null && variant >= 0 && variant < _treePrefabs.Length
                ? _treePrefabs[variant]
                : null;

            GameObject root;
            if (prefab != null)
            {
                root = UnityEngine.Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), _forestRoot);
                root.name = "Tree_" + index;
                // FBX trees import rootScale=100 with mesh ~0.055 => ~5.5 units real height.
                // Keep rootScale=100, just apply the random variation on top.
                root.transform.localScale = root.transform.localScale * scale;
                Bounds tb = new Bounds(Vector3.zero, Vector3.zero);
                Renderer[] trs = root.GetComponentsInChildren<Renderer>(true);
                if (trs.Length > 0) { tb = trs[0].bounds; for (int t = 1; t < trs.Length; t++) tb.Encapsulate(trs[t].bounds); }

                // Convert materials to URP if needed
                if (MaterialFactory.SrpActive)
                {
                    Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                    foreach (Renderer renderer in renderers)
                    {
                        Material[] mats = renderer.sharedMaterials;
                        bool changed = false;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            Material source = mats[m];
                            if (source != null && source.shader != null && source.shader.name.StartsWith("Universal"))
                                continue;

                            Material target = new Material(MaterialFactory.LitShader) { name = "VerityTree_" + m };
                            Texture tex = source != null && source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                            if (target.HasProperty("_BaseMap")) target.SetTexture("_BaseMap", tex);
                            if (target.HasProperty("_MainTex")) target.SetTexture("_MainTex", tex);
                            // Default to natural bark/leaf colors when FBX has no material
                            Color color = source != null && source.HasProperty("_Color")
                                ? source.GetColor("_Color")
                                : (m == 0 ? new Color(0.36f, 0.24f, 0.14f) : new Color(0.27f, 0.52f, 0.22f));
                            MaterialFactory.SetColor(target, color);
                            if (target.HasProperty("_Smoothness")) target.SetFloat("_Smoothness", 0.08f);
                            mats[m] = target;
                            changed = true;
                        }
                        if (changed) renderer.sharedMaterials = mats;
                    }
                }

                // Ensure a collider exists
                if (root.GetComponentInChildren<Collider>(true) == null)
                {
                    CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
                    collider.center = new Vector3(0f, 2.05f, 0f);
                    collider.height = 4.1f;
                    collider.radius = 0.44f * scale;
                }
            }
            else
            {
                // Fallback to procedural tree
                root = new GameObject("Tree_" + index);
                root.transform.SetParent(_forestRoot, false);
                root.transform.position = position;
                root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                root.transform.localScale = Vector3.one * scale;

                MeshFilter filter = root.AddComponent<MeshFilter>();
                filter.sharedMesh = MeshFactory.CreateTree(17 + index * 29, index % 8).lods[0];
                MeshRenderer renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[]
                {
                    MaterialFactory.Lit("bark", new Color(0.36f, 0.24f, 0.14f), 0.08f),
                    MaterialFactory.Lit("leaf", new Color(0.27f, 0.52f, 0.22f), 0.12f)
                };

                CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
                collider.center = new Vector3(0f, 2.05f, 0f);
                collider.height = 4.1f;
                collider.radius = 0.44f;
            }
        }

        private void BuildRockField()
        {
            _rocksRoot = new GameObject("Rocks and Bushes").transform;
            _rocksRoot.SetParent(transform, false);
            System.Random rng = new System.Random(66119);
            int rocks = QualityCount(48, 78, 112);
            int bushes = QualityCount(70, 118, 168);

            int placed = 0;
            int attempts = 0;
            while (placed < rocks && attempts < rocks * 14)
            {
                attempts++;
                float x = Next(rng, -HalfSize + 9f, HalfSize - 9f);
                float z = Next(rng, -HalfSize + 9f, HalfSize - 9f);
                if (!IsFreeForProp(x, z, 3.6f, 18f, 3f, 8f, 6f)) continue;

                float scale = Next(rng, 0.55f, 2.3f);
                Vector3 position = new Vector3(x, SampleHeight(x, z) + scale * 0.28f, z);
                GameObject rock = new GameObject("Rock_" + placed);
                rock.transform.SetParent(_rocksRoot, false);
                rock.transform.position = position;
                rock.transform.rotation = Quaternion.Euler(Next(rng, -8f, 8f), Next(rng, 0f, 360f), Next(rng, -8f, 8f));
                rock.transform.localScale = new Vector3(scale * Next(rng, 0.85f, 1.3f), scale * Next(rng, 0.65f, 1.05f), scale * Next(rng, 0.85f, 1.3f));
                Mesh mesh = _rockMeshes[rng.Next(0, _rockMeshes.Length)];
                MeshFilter filter = rock.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = rock.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _stoneMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                MeshCollider collider = rock.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                placed++;
            }

            placed = 0;
            attempts = 0;
            while (placed < bushes && attempts < bushes * 10)
            {
                attempts++;
                float x = Next(rng, -HalfSize + 8f, HalfSize - 8f);
                float z = Next(rng, -HalfSize + 8f, HalfSize - 8f);
                if (!IsFreeForProp(x, z, 3f, 11f, 2f, 5f, 4f)) continue;

                float scale = Next(rng, 0.65f, 1.5f);
                Vector3 position = new Vector3(x, SampleHeight(x, z) + scale * 0.35f, z);
                GameObject bush = new GameObject("Bush_" + placed);
                bush.transform.SetParent(_rocksRoot, false);
                bush.transform.position = position;
                bush.transform.rotation = Quaternion.Euler(0f, Next(rng, 0f, 360f), 0f);
                bush.transform.localScale = Vector3.one * scale;
                MeshFilter filter = bush.AddComponent<MeshFilter>();
                filter.sharedMesh = _bushMeshes[rng.Next(0, _bushMeshes.Length)];
                MeshRenderer renderer = bush.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = MaterialFactory.Lit("bush_leaves", new Color(0.24f, 0.48f, 0.2f), 0.08f);
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                placed++;
            }
        }

        // ------------------------------------------------------------------ village

        private void BuildVillage()
        {
            _villageRoot = new GameObject("Village").transform;
            _villageRoot.SetParent(transform, false);
            _villageRoot.position = VillageCenter;

            BuildHut(new Vector3(-15.5f, 0f, 7.5f), 68f, 8f, 6.4f, 3.2f);
            BuildHut(new Vector3(15f, 0f, 8f), -68f, 8.4f, 6.8f, 3.4f);
            BuildHut(new Vector3(-14.5f, 0f, -8.5f), 112f, 7.4f, 6f, 3f);
            BuildHut(new Vector3(13.8f, 0f, -9.5f), -112f, 7.8f, 6.2f, 3.1f);

            BuildWell(new Vector3(0f, 0f, 0f));
            BuildCampfire(new Vector3(5.8f, 0f, 5.2f));
            BuildFence(new Vector3(-9f, 0f, 17.5f), 0f, 8f);
            BuildFence(new Vector3(9f, 0f, -17.5f), 180f, 8f);
            BuildFence(new Vector3(-19.5f, 0f, 1f), 90f, 7f);

            System.Random rng = new System.Random(3312);
            for (int i = 0; i < 5; i++)
            {
                Vector3 local = new Vector3(Next(rng, -18f, 18f), 0f, Next(rng, -18f, 18f));
                if (local.magnitude < 6f) local += new Vector3(4f, 0f, 4f);
                Vector3 worldPosition = _villageRoot.TransformPoint(local);
                worldPosition.y = SampleHeight(worldPosition.x, worldPosition.z);
                BuildBarrel(worldPosition, Next(rng, 0.8f, 1.15f));
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = new Vector3(Next(rng, -18f, 18f), 0f, Next(rng, -18f, 18f));
                if (local.magnitude < 7f) local = new Vector3(-8f, 0f, 12f) + new Vector3(i * 1.4f, 0f, 0f);
                Vector3 worldPosition = _villageRoot.TransformPoint(local);
                worldPosition.y = SampleHeight(worldPosition.x, worldPosition.z);
                BuildCrate(worldPosition, Next(rng, 0.7f, 1.1f), Next(rng, 0f, 360f));
            }

            BuildSignpost(new Vector3(0.5f, 0f, -23f));
        }

        private void BuildHut(Vector3 localPosition, float yaw, float width, float depth, float height)
        {
            GameObject hut = new GameObject("Hut");
            hut.transform.SetParent(_villageRoot, false);
            hut.transform.localPosition = localPosition;
            hut.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Transform t = hut.transform;

            Primitive(PrimitiveType.Cube, "Foundation", t, new Vector3(0f, 0.18f, 0f),
                new Vector3(width + 0.5f, 0.36f, depth + 0.5f), Quaternion.identity, _stoneMaterial, true);
            Primitive(PrimitiveType.Cube, "Walls", t, new Vector3(0f, 0.36f + height * 0.5f, 0f),
                new Vector3(width, height, depth), Quaternion.identity, _woodMaterial, true);

            Primitive(PrimitiveType.Cube, "Door", t, new Vector3(0f, 0.36f + 1.05f, depth * 0.5f + 0.035f),
                new Vector3(1.25f, 2.1f, 0.09f), Quaternion.identity, _darkWoodMaterial, false);
            Primitive(PrimitiveType.Cube, "WindowL", t, new Vector3(-width * 0.3f, 0.36f + height * 0.62f, depth * 0.5f + 0.04f),
                new Vector3(1.05f, 0.85f, 0.08f), Quaternion.identity, _warmWindowMaterial, false);
            Primitive(PrimitiveType.Cube, "WindowR", t, new Vector3(width * 0.3f, 0.36f + height * 0.62f, depth * 0.5f + 0.04f),
                new Vector3(1.05f, 0.85f, 0.08f), Quaternion.identity, _warmWindowMaterial, false);

            Mesh roofMesh = MeshFactory.CreateCone(Mathf.Max(width, depth) * 0.78f, 2.5f, 4, false);
            GameObject roof = MeshObject("Roof", t, roofMesh, _roofMaterial,
                new Vector3(0f, 0.36f + height, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, true);
            roof.isStatic = true;

            GameObject chimney = Primitive(PrimitiveType.Cylinder, "Chimney", t,
                new Vector3(width * 0.28f, 0.36f + height + 1.15f, -depth * 0.2f),
                new Vector3(0.34f, 1.15f, 0.34f), Quaternion.identity, _stoneMaterial, false);
            chimney.isStatic = true;

            MeshObject("Step", t, MeshFactory.CreateBox(new Vector3(1.8f, 0.22f, 0.8f)), _stoneMaterial,
                new Vector3(0f, 0.11f, depth * 0.5f + 0.55f), Quaternion.identity, Vector3.one, true);
        }

        private void BuildWell(Vector3 localPosition)
        {
            GameObject well = new GameObject("Well");
            well.transform.SetParent(_villageRoot, false);
            well.transform.localPosition = localPosition;
            Transform t = well.transform;

            Primitive(PrimitiveType.Cylinder, "Ring", t, new Vector3(0f, 0.5f, 0f),
                new Vector3(1.75f, 0.5f, 1.75f), Quaternion.identity, _stoneMaterial, true);
            Primitive(PrimitiveType.Cylinder, "Water", t, new Vector3(0f, 0.92f, 0f),
                new Vector3(1.45f, 0.03f, 1.45f), Quaternion.identity, MaterialFactory.Lit("well_water", new Color(0.12f, 0.26f, 0.3f), 0.85f), false);
            Primitive(PrimitiveType.Cube, "PostL", t, new Vector3(-1.45f, 1.9f, 0f),
                new Vector3(0.22f, 2.8f, 0.22f), Quaternion.identity, _darkWoodMaterial, true);
            Primitive(PrimitiveType.Cube, "PostR", t, new Vector3(1.45f, 1.9f, 0f),
                new Vector3(0.22f, 2.8f, 0.22f), Quaternion.identity, _darkWoodMaterial, true);
            Primitive(PrimitiveType.Cube, "Beam", t, new Vector3(0f, 3.15f, 0f),
                new Vector3(3.4f, 0.2f, 0.26f), Quaternion.identity, _darkWoodMaterial, false);
            MeshObject("Well Roof", t, MeshFactory.CreateCone(2.1f, 1.1f, 4, false), _roofMaterial,
                new Vector3(0f, 3.28f, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, true);
        }

        private void BuildCampfire(Vector3 localPosition)
        {
            GameObject fire = new GameObject("Campfire");
            fire.transform.SetParent(_villageRoot, false);
            fire.transform.localPosition = localPosition;
            Transform t = fire.transform;
            System.Random rng = new System.Random(551);

            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Primitive(PrimitiveType.Cube, "Stone", t,
                    new Vector3(Mathf.Cos(angle) * 1.05f, 0.14f, Mathf.Sin(angle) * 1.05f),
                    new Vector3(0.48f, 0.28f, 0.42f), Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f), _stoneMaterial, false);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f;
                Primitive(PrimitiveType.Cylinder, "Log", t,
                    new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 0.75f, 0.16f),
                    Quaternion.Euler(90f, angle * Mathf.Rad2Deg, 0f), _darkWoodMaterial, false);
            }

            Material flame = MaterialFactory.Lit("campfire_flame", new Color(1f, 0.55f, 0.12f), 0.4f);
            MaterialFactory.SetEmission(flame, new Color(1f, 0.48f, 0.08f), 3f);
            MeshObject("Flame", t, MeshFactory.CreateCone(0.42f, 1.05f, 7, false), flame,
                new Vector3(0f, 0.3f, 0f), Quaternion.identity, Vector3.one, false);
            MeshObject("FlameCore", t, MeshFactory.CreateCone(0.22f, 0.72f, 6, false),
                MaterialFactory.Unlit("flame_core", new Color(1f, 0.9f, 0.4f)),
                new Vector3(0f, 0.34f, 0f), Quaternion.identity, Vector3.one, false);

            Light light = new GameObject("Fire Light").AddComponent<Light>();
            light.transform.SetParent(t, false);
            light.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.24f);
            light.range = 13f;
            light.intensity = 2.1f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<FlickerLight>();
        }

        private void BuildFence(Vector3 localPosition, float yaw, float length)
        {
            GameObject fence = new GameObject("Fence");
            fence.transform.SetParent(_villageRoot, false);
            fence.transform.localPosition = localPosition;
            fence.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 2f));
            for (int i = 0; i <= posts; i++)
            {
                float x = -length * 0.5f + length * i / posts;
                Primitive(PrimitiveType.Cube, "Post", fence.transform, new Vector3(x, 0.75f, 0f),
                    new Vector3(0.16f, 1.5f, 0.16f), Quaternion.identity, _darkWoodMaterial, false);
            }
            Primitive(PrimitiveType.Cube, "RailA", fence.transform, new Vector3(0f, 1.1f, 0f),
                new Vector3(length, 0.13f, 0.11f), Quaternion.identity, _woodMaterial, false);
            Primitive(PrimitiveType.Cube, "RailB", fence.transform, new Vector3(0f, 0.55f, 0f),
                new Vector3(length, 0.12f, 0.1f), Quaternion.identity, _woodMaterial, false);
        }

        private void BuildBarrel(Vector3 position, float scale)
        {
            GameObject barrel = Primitive(PrimitiveType.Cylinder, "Barrel", _villageRoot,
                position, new Vector3(0.56f, 0.72f, 0.56f) * scale, Quaternion.identity, _woodMaterial, true);
            Primitive(PrimitiveType.Cylinder, "HoopA", barrel.transform, new Vector3(0f, 0.38f, 0f) / scale,
                new Vector3(0.6f, 0.05f, 0.6f), Quaternion.identity, _darkWoodMaterial, false);
            Primitive(PrimitiveType.Cylinder, "HoopB", barrel.transform, new Vector3(0f, -0.38f, 0f) / scale,
                new Vector3(0.6f, 0.05f, 0.6f), Quaternion.identity, _darkWoodMaterial, false);
        }

        private void BuildCrate(Vector3 position, float scale, float yaw)
        {
            Primitive(PrimitiveType.Cube, "Crate", _villageRoot, position,
                new Vector3(0.86f, 0.86f, 0.86f) * scale, Quaternion.Euler(0f, yaw, 0f), _woodMaterial, true);
        }

        private void BuildSignpost(Vector3 localPosition)
        {
            GameObject sign = new GameObject("Signpost");
            sign.transform.SetParent(_villageRoot, false);
            sign.transform.localPosition = localPosition;
            Primitive(PrimitiveType.Cylinder, "Post", sign.transform, new Vector3(0f, 1.2f, 0f),
                new Vector3(0.14f, 1.2f, 0.14f), Quaternion.identity, _darkWoodMaterial, true);
            Primitive(PrimitiveType.Cube, "Board", sign.transform, new Vector3(0f, 2.15f, 0f),
                new Vector3(2.4f, 0.62f, 0.14f), Quaternion.Euler(0f, 18f, 0f), _woodMaterial, false);
            Primitive(PrimitiveType.Cube, "Board2", sign.transform, new Vector3(0.15f, 1.55f, 0f),
                new Vector3(1.9f, 0.45f, 0.12f), Quaternion.Euler(0f, -22f, 0f), _woodMaterial, false);
        }

        // ------------------------------------------------------------------ boss arena

        private void BuildBossArena()
        {
            _arenaRoot = new GameObject("Boss Arena").transform;
            _arenaRoot.SetParent(transform, false);
            _arenaRoot.position = BossArenaCenter;

            MeshObject("Ritual Ring", _arenaRoot, MeshFactory.CreateRing(16.2f, 18.4f, 64), _stoneMaterial,
                new Vector3(0f, 0.07f, 0f), Quaternion.identity, Vector3.one, false);
            MeshObject("Inner Ring", _arenaRoot, MeshFactory.CreateRing(4.4f, 5.2f, 48), _runeMaterial,
                new Vector3(0f, 0.09f, 0f), Quaternion.identity, Vector3.one, false);

            System.Random rng = new System.Random(7713);
            for (int i = 0; i < 11; i++)
            {
                float angle = i / 11f * Mathf.PI * 2f;
                float radius = 19.2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject stone = new GameObject("Standing Stone_" + i);
                stone.transform.SetParent(_arenaRoot, false);
                stone.transform.localPosition = direction * radius;
                stone.transform.localRotation = Quaternion.Euler(Next(rng, -7f, 7f), -angle * Mathf.Rad2Deg, Next(rng, -6f, 6f));
                MeshFilter filter = stone.AddComponent<MeshFilter>();
                filter.sharedMesh = MeshFactory.CreateBox(new Vector3(Next(rng, 1.1f, 1.7f), Next(rng, 4.6f, 6.4f), Next(rng, 0.8f, 1.2f)));
                MeshRenderer renderer = stone.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _stoneMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                BoxCollider collider = stone.AddComponent<BoxCollider>();
                collider.center = Vector3.zero;
                collider.size = filter.sharedMesh.bounds.size;

                Primitive(PrimitiveType.Cube, "Rune", stone.transform, new Vector3(0f, 0.1f, 0.55f),
                    new Vector3(0.42f, 0.42f, 0.12f), Quaternion.identity, _runeMaterial, false);
            }

            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 10.5f, 0f, Mathf.Sin(angle) * 10.5f);
                GameObject obelisk = Primitive(PrimitiveType.Cube, "Obelisk", _arenaRoot, position + new Vector3(0f, 1.9f, 0f),
                    new Vector3(1.15f, 3.8f, 1.15f), Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f), _stoneMaterial, true);
                Primitive(PrimitiveType.Cube, "ObeliskRune", obelisk.transform, new Vector3(0f, 0.18f, 0.52f),
                    new Vector3(0.5f, 0.8f, 0.1f), Quaternion.identity, _runeMaterial, false);
            }

            BuildBrazier(new Vector3(-8.5f, 0f, 8.5f));
            BuildBrazier(new Vector3(8.5f, 0f, 8.5f));
        }

        private void BuildBrazier(Vector3 localPosition)
        {
            GameObject brazier = new GameObject("Brazier");
            brazier.transform.SetParent(_arenaRoot, false);
            brazier.transform.localPosition = localPosition;
            Transform t = brazier.transform;

            Primitive(PrimitiveType.Cylinder, "Base", t, new Vector3(0f, 0.35f, 0f),
                new Vector3(1.1f, 0.35f, 1.1f), Quaternion.identity, _stoneMaterial, true);
            Primitive(PrimitiveType.Cylinder, "Bowl", t, new Vector3(0f, 1.1f, 0f),
                new Vector3(1.35f, 0.24f, 1.35f), Quaternion.identity, _stoneMaterial, true);

            Material flame = MaterialFactory.Lit("brazier_flame", new Color(0.72f, 0.35f, 1f), 0.5f);
            MaterialFactory.SetEmission(flame, new Color(0.7f, 0.3f, 1f), 3.2f);
            MeshObject("Flame", t, MeshFactory.CreateCone(0.48f, 1.5f, 7, false), flame,
                new Vector3(0f, 1.2f, 0f), Quaternion.identity, Vector3.one, false);

            Light light = new GameObject("Brazier Light").AddComponent<Light>();
            light.transform.SetParent(t, false);
            light.transform.localPosition = new Vector3(0f, 2f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.72f, 0.4f, 1f);
            light.range = 15f;
            light.intensity = 2.3f;
            light.shadows = LightShadows.None;
            FlickerLight flicker = light.gameObject.AddComponent<FlickerLight>();
            flicker.Amount = 0.6f;
            flicker.Speed = 9f;
        }

        // ------------------------------------------------------------------ secret grove

        private void BuildSecretGrove()
        {
            _secretRoot = new GameObject("Secret Grove").transform;
            _secretRoot.SetParent(transform, false);
            _secretRoot.position = SecretCenter;

            MeshObject("Moss Ring", _secretRoot, MeshFactory.CreateRing(8.4f, 9.3f, 48),
                MaterialFactory.Lit("grove_moss", new Color(0.18f, 0.42f, 0.24f), 0.05f),
                new Vector3(0f, 0.07f, 0f), Quaternion.identity, Vector3.one, false);

            Secret = SecretShrine.Create(new Vector3(SecretCenter.x, _secretHeight, SecretCenter.z), _secretRoot);

            System.Random rng = new System.Random(88121);
            for (int i = 0; i < 9; i++)
            {
                float angle = i / 9f * Mathf.PI * 2f + Next(rng, -0.12f, 0.12f);
                float radius = Next(rng, 3.8f, 7.2f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                GameObject stone = new GameObject("Grove Stone");
                stone.transform.SetParent(_secretRoot, false);
                stone.transform.localPosition = position;
                stone.transform.localRotation = Quaternion.Euler(0f, Next(rng, 0f, 360f), Next(rng, -8f, 8f));
                MeshFilter filter = stone.AddComponent<MeshFilter>();
                filter.sharedMesh = MeshFactory.CreateBox(new Vector3(Next(rng, 0.5f, 1.2f), Next(rng, 0.8f, 2.1f), Next(rng, 0.5f, 1f)));
                MeshRenderer renderer = stone.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _stoneMaterial;
                BoxCollider collider = stone.AddComponent<BoxCollider>();
                collider.size = filter.sharedMesh.bounds.size;
            }

            Material mushroomStem = MaterialFactory.Lit("mushroom_stem", new Color(0.82f, 0.82f, 0.7f), 0.2f);
            Material mushroomCap = MaterialFactory.Lit("mushroom_cap", new Color(0.3f, 0.92f, 0.62f), 0.5f);
            MaterialFactory.SetEmission(mushroomCap, new Color(0.25f, 1f, 0.55f), 1.8f);
            for (int i = 0; i < 9; i++)
            {
                float angle = Next(rng, 0f, Mathf.PI * 2f);
                float radius = Next(rng, 2.2f, 6.5f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                GameObject mushroom = new GameObject("Glow Mushroom");
                mushroom.transform.SetParent(_secretRoot, false);
                mushroom.transform.localPosition = position;
                float scale = Next(rng, 0.6f, 1.4f);
                Primitive(PrimitiveType.Cylinder, "Stem", mushroom.transform, new Vector3(0f, 0.3f * scale, 0f),
                    new Vector3(0.15f, 0.3f, 0.15f) * scale, Quaternion.identity, mushroomStem, false);
                Primitive(PrimitiveType.Sphere, "Cap", mushroom.transform, new Vector3(0f, 0.66f * scale, 0f),
                    new Vector3(0.52f, 0.26f, 0.52f) * scale, Quaternion.identity, mushroomCap, false);
            }

            Light light = new GameObject("Grove Light").AddComponent<Light>();
            light.transform.SetParent(_secretRoot, false);
            light.transform.localPosition = new Vector3(0f, 4f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.35f, 1f, 0.62f);
            light.range = 18f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;
            FlickerLight flicker = light.gameObject.AddComponent<FlickerLight>();
            flicker.Amount = 0.4f;
        }

        // ------------------------------------------------------------------ boundaries and grass

        private void BuildBoundary()
        {
            Transform root = new GameObject("World Boundaries").transform;
            root.SetParent(transform, false);
            CreateWall(root, "North", new Vector3(0f, 20f, HalfSize - 0.6f), new Vector3(TerrainSize, 40f, 1.2f));
            CreateWall(root, "South", new Vector3(0f, 20f, -HalfSize + 0.6f), new Vector3(TerrainSize, 40f, 1.2f));
            CreateWall(root, "East", new Vector3(HalfSize - 0.6f, 20f, 0f), new Vector3(1.2f, 40f, TerrainSize));
            CreateWall(root, "West", new Vector3(-HalfSize + 0.6f, 20f, 0f), new Vector3(1.2f, 40f, TerrainSize));
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector3 size)
        {
            GameObject wall = new GameObject("Boundary " + name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.size = size;
        }

        private void BuildGroundCover()
        {
            GameObject grassGo = new GameObject("Ground Cover");
            grassGo.transform.SetParent(transform, false);
            GrassField field = grassGo.AddComponent<GrassField>();
            int grass = QualityCount(3800, 4600, 6200);
            int flowers = QualityCount(520, 780, 1150);
            field.Build(this, grass, flowers);
        }

        // ------------------------------------------------------------------ helpers

        private bool IsFreeForProp(float x, float z, float roadClear, float villageClear, float arenaMargin, float secretClear, float spawnClear)
        {
            if (!IsInsideWorld(x, z, 9f)) return false;
            if (RoadDistance(x, z) < roadClear) return false;
            if (DistanceToVillage(x, z) < villageClear) return false;
            if (IsInBossArena(new Vector3(x, 0f, z), arenaMargin)) return false;

            float secretDx = x - SecretX;
            float secretDz = z - SecretZ;
            if (secretDx * secretDx + secretDz * secretDz < secretClear * secretClear) return false;

            float spawnDx = x - SpawnX;
            float spawnDz = z - SpawnZ;
            if (spawnDx * spawnDx + spawnDz * spawnDz < spawnClear * spawnClear) return false;
            return true;
        }

        private static int QualityCount(int low, int medium, int high)
        {
            switch (QualityManager.Current)
            {
                case GameQuality.Low: return low;
                case GameQuality.High: return high;
                default: return medium;
            }
        }

        private static float Next(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Quaternion rotation, Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation;
            go.transform.localScale = localScale;

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            Collider collider = go.GetComponent<Collider>();
            if (collider != null && !keepCollider)
            {
                collider.enabled = false;
                UnityEngine.Object.Destroy(collider);
            }
            return go;
        }

        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material,
            Vector3 localPosition, Quaternion rotation, Vector3 localScale, bool castShadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation;
            go.transform.localScale = localScale;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = castShadows;
            return go;
        }
    }
}
