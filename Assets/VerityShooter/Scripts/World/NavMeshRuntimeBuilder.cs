using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VerityShooter.World
{
    /// <summary>
    /// Builds a runtime NavMesh from the generated terrain and obstacles. The hopping
    /// enemies steer themselves, but sampled navmesh positions are used for safe spawns
    /// and the data is available to any NavMeshAgent added at runtime.
    /// </summary>
    public static class NavMeshRuntimeBuilder
    {
        private static NavMeshData _data;
        private static NavMeshDataInstance _instance;

        public static bool Build(Bounds bounds)
        {
            try
            {
                NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
                settings.agentRadius = 0.4f;
                settings.agentHeight = 1.7f;
                settings.agentClimb = 0.45f;
                settings.agentSlope = 50f;
                settings.overrideVoxelSize = false;
                settings.minRegionArea = 4f;

                List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
                List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
                if (sources.Count == 0) return false;

                if (_data != null)
                {
                    if (_instance.valid) NavMesh.RemoveNavMeshData(_instance);
                    _data = null;
                }
                _data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (_data == null) return false;
                _instance = NavMesh.AddNavMeshData(_data);
                return _instance.valid;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[VerityShooter] Runtime NavMesh could not be built: " + e.Message);
                return false;
            }
        }

        public static bool Sample(Vector3 position, out Vector3 result, float radius = 6f)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(position, out hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
            result = position;
            return false;
        }
    }
}
