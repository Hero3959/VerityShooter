using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VerityShooter.Core;
using VerityShooter.Utils;

namespace VerityShooter.World
{
    /// <summary>
    /// Renders thousands of grass tufts and flowers with DrawMeshInstanced in 1023-item
    /// batches. This keeps the forest dense without thousands of GameObjects.
    /// </summary>
    public class GrassField : MonoBehaviour
    {
        private WorldBuilder _world;
        private Mesh _grassMesh;
        private Mesh _flowerMesh;
        private Material _grassMaterial;
        private Material _flowerMaterial;
        private readonly List<Matrix4x4[]> _grassBatches = new List<Matrix4x4[]>();
        private readonly List<int> _grassCounts = new List<int>();
        private readonly List<Matrix4x4[]> _flowerBatches = new List<Matrix4x4[]>();
        private readonly List<int> _flowerCounts = new List<int>();

        public void Build(WorldBuilder world, int grassCount, int flowerCount)
        {
            _world = world;
            _grassMesh = MeshFactory.CreateGrassTuft();
            _grassMesh.bounds = new Bounds(Vector3.zero, new Vector3(320f, 30f, 320f));
            _flowerMesh = MeshFactory.CreateFlowerHead();
            _flowerMesh.bounds = new Bounds(Vector3.zero, new Vector3(320f, 30f, 320f));

            _grassMaterial = MaterialFactory.Lit("grass_tuft", new Color(0.31f, 0.62f, 0.22f), 0.12f);
            _grassMaterial.enableInstancing = true;
            _flowerMaterial = MaterialFactory.Lit("flower_head", new Color(1f, 0.92f, 0.55f), 0.2f);
            _flowerMaterial.enableInstancing = true;

            if (QualityManager.Current == GameQuality.Low)
            {
                grassCount = Mathf.RoundToInt(grassCount * 0.55f);
                flowerCount = Mathf.RoundToInt(flowerCount * 0.5f);
            }

            BuildInstances(grassCount, true);
            BuildInstances(flowerCount, false);
        }

        private void BuildInstances(int count, bool grass)
        {
            List<Matrix4x4> matrices = new List<Matrix4x4>(count);
            int attempts = 0;
            int maxAttempts = count * 6;
            while (matrices.Count < count && attempts < maxAttempts)
            {
                attempts++;
                float x = Random.Range(-WorldBuilder.HalfSize + 8f, WorldBuilder.HalfSize - 8f);
                float z = Random.Range(-WorldBuilder.HalfSize + 8f, WorldBuilder.HalfSize - 8f);
                if (!_world.IsInsideWorld(x, z, 6f)) continue;
                if (_world.RoadDistance(x, z) < 3.2f) continue;
                if (_world.DistanceToVillage(x, z) < 8f) continue;
                if (_world.IsInBossArena(new Vector3(x, 0f, z), 3f)) continue;
                if (grass)
                {
                    float forest = Mathf.PerlinNoise(x * 0.05f + 4f, z * 0.05f + 9f);
                    if (forest < 0.32f && Random.value < 0.55f) continue;
                }

                float y = _world.SampleHeight(x, z);
                float scale = grass ? Random.Range(0.7f, 1.45f) : Random.Range(0.7f, 1.3f);
                float yaw = Random.Range(0f, 360f);
                Vector3 position = new Vector3(x, y - 0.03f, z);
                if (!grass) position.y += 0.3f;
                matrices.Add(Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale));
            }

            if (grass)
            {
                AddBatches(matrices, _grassBatches, _grassCounts);
            }
            else
            {
                AddBatches(matrices, _flowerBatches, _flowerCounts);
            }
        }

        private static void AddBatches(List<Matrix4x4> matrices, List<Matrix4x4[]> batches, List<int> counts)
        {
            const int batchSize = 1023;
            for (int start = 0; start < matrices.Count; start += batchSize)
            {
                int count = Mathf.Min(batchSize, matrices.Count - start);
                Matrix4x4[] batch = new Matrix4x4[count];
                for (int i = 0; i < count; i++) batch[i] = matrices[start + i];
                batches.Add(batch);
                counts.Add(count);
            }
        }

        private void Update()
        {
            Camera camera = GameRoot.Instance != null ? GameRoot.Instance.Camera : null;
            if (camera == null) camera = Camera.main;
            if (camera == null) return;

            for (int i = 0; i < _grassBatches.Count; i++)
            {
                Graphics.DrawMeshInstanced(_grassMesh, 0, _grassMaterial, _grassBatches[i], _grassCounts[i], null,
                    ShadowCastingMode.Off, true, 0, camera, LightProbeUsage.Off);
            }
            for (int i = 0; i < _flowerBatches.Count; i++)
            {
                Graphics.DrawMeshInstanced(_flowerMesh, 0, _flowerMaterial, _flowerBatches[i], _flowerCounts[i], null,
                    ShadowCastingMode.Off, true, 0, camera, LightProbeUsage.Off);
            }
        }
    }
}
