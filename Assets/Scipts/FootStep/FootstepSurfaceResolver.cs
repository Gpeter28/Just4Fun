using System;
using System.Collections.Generic;
using Just4Fun.Gravity;
using UnityEngine;

namespace Just4Fun.FootStep
{
    public class FootstepSurfaceResolver : MonoBehaviour
    {
        [SerializeField] private MaterialSurfaceDatabase surfaceDatabase;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField] private Transform raycastOrigin;
        [SerializeField] private float raycastStartHeight = 0.35f;
        [SerializeField] private float raycastDistance = 1.5f;
        [SerializeField] private SurfaceType fallbackSurface = SurfaceType.Default;

        private static readonly Dictionary<Mesh, int[]> MeshSubmeshCache = new Dictionary<Mesh, int[]>();

        public bool TryResolve(out SurfaceType surface, out RaycastHit hit)
        {
            Vector3 origin = (raycastOrigin != null ? raycastOrigin.position : transform.position) +
                             GravitySystem.Up * raycastStartHeight;
            if (!Physics.Raycast(origin, GravitySystem.Down, out hit, raycastDistance, groundLayers, QueryTriggerInteraction.Ignore))
            {
                surface = fallbackSurface;
                return false;
            }

            surface = ResolveFromHit(hit);
            return true;
        }

        private SurfaceType ResolveFromHit(RaycastHit hit)
        {
            if (surfaceDatabase == null)
            {
                return fallbackSurface;
            }

            if (hit.collider is TerrainCollider terrainCollider)
            {
                return ResolveTerrainSurface(terrainCollider, hit.point);
            }

            Material material = ResolveMeshMaterial(hit);
            if (material != null)
            {
                return surfaceDatabase.GetSurface(material);
            }

            return fallbackSurface;
        }

        private SurfaceType ResolveTerrainSurface(TerrainCollider terrainCollider, Vector3 worldPoint)
        {
            Terrain terrain = terrainCollider.GetComponent<Terrain>();
            if (terrain == null || terrain.terrainData == null)
            {
                return fallbackSurface;
            }

            TerrainData data = terrain.terrainData;
            Vector3 localPoint = worldPoint - terrain.transform.position;
            int mapX = Mathf.Clamp(Mathf.RoundToInt(localPoint.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int mapZ = Mathf.Clamp(Mathf.RoundToInt(localPoint.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(mapX, mapZ, 1, 1);

            int bestLayer = 0;
            float bestWeight = -1f;
            for (int layer = 0; layer < weights.GetLength(2); layer++)
            {
                float weight = weights[0, 0, layer];
                if (weight > bestWeight)
                {
                    bestWeight = weight;
                    bestLayer = layer;
                }
            }

            TerrainLayer[] layers = data.terrainLayers;
            if (bestLayer >= 0 && bestLayer < layers.Length)
            {
                return surfaceDatabase.GetSurface(layers[bestLayer]);
            }

            return fallbackSurface;
        }

        private static Material ResolveMeshMaterial(RaycastHit hit)
        {
            Renderer renderer = hit.collider.GetComponent<Renderer>();
            if (renderer == null)
            {
                renderer = hit.collider.GetComponentInParent<Renderer>();
            }

            if (renderer == null || renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
            {
                return null;
            }

            int submeshIndex = 0;
            if (hit.collider is MeshCollider meshCollider &&
                meshCollider.sharedMesh != null &&
                hit.triangleIndex >= 0)
            {
                submeshIndex = ResolveSubmeshIndex(meshCollider.sharedMesh, hit.triangleIndex);
            }

            if (submeshIndex >= 0 && submeshIndex < renderer.sharedMaterials.Length)
            {
                return renderer.sharedMaterials[submeshIndex];
            }

            return renderer.sharedMaterial;
        }

        private static int ResolveSubmeshIndex(Mesh mesh, int triangleIndex)
        {
            int[] map = GetTriangleSubmeshMap(mesh);
            if (triangleIndex >= 0 && triangleIndex < map.Length)
            {
                return map[triangleIndex];
            }

            return 0;
        }

        private static int[] GetTriangleSubmeshMap(Mesh mesh)
        {
            if (MeshSubmeshCache.TryGetValue(mesh, out int[] cached))
            {
                return cached;
            }

            int[] allTriangles = mesh.triangles;
            int triangleCount = allTriangles.Length / 3;
            int[] map = new int[triangleCount];
            Array.Fill(map, 0);

            var submeshByTriangle = new Dictionary<TriangleKey, int>(triangleCount);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                int[] submeshTriangles = mesh.GetTriangles(submesh);
                for (int i = 0; i + 2 < submeshTriangles.Length; i += 3)
                {
                    submeshByTriangle[new TriangleKey(submeshTriangles[i], submeshTriangles[i + 1], submeshTriangles[i + 2])] = submesh;
                }
            }

            for (int i = 0; i < allTriangles.Length; i += 3)
            {
                var key = new TriangleKey(allTriangles[i], allTriangles[i + 1], allTriangles[i + 2]);
                if (submeshByTriangle.TryGetValue(key, out int submesh))
                {
                    map[i / 3] = submesh;
                }
            }

            MeshSubmeshCache[mesh] = map;
            return map;
        }

        private readonly struct TriangleKey : IEquatable<TriangleKey>
        {
            private readonly int a;
            private readonly int b;
            private readonly int c;

            public TriangleKey(int v0, int v1, int v2)
            {
                a = Mathf.Min(v0, Mathf.Min(v1, v2));
                c = Mathf.Max(v0, Mathf.Max(v1, v2));
                b = v0 + v1 + v2 - a - c;
            }

            public bool Equals(TriangleKey other)
            {
                return a == other.a && b == other.b && c == other.c;
            }

            public override bool Equals(object obj)
            {
                return obj is TriangleKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hashCode = a;
                    hashCode = (hashCode * 397) ^ b;
                    hashCode = (hashCode * 397) ^ c;
                    return hashCode;
                }
            }
        }
    }
}
