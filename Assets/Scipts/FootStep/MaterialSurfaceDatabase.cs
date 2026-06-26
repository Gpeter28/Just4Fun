using System;
using System.Collections.Generic;
using UnityEngine;

namespace Just4Fun.FootStep
{
    [CreateAssetMenu(menuName = "Just4Fun/FootStep/Material Surface Database")]
    public class MaterialSurfaceDatabase : ScriptableObject
    {
        [Serializable]
        public struct MaterialSurfaceEntry
        {
            public Material Material;
            public SurfaceType Surface;
        }

        [Serializable]
        public struct TerrainLayerSurfaceEntry
        {
            public TerrainLayer TerrainLayer;
            public SurfaceType Surface;
        }

        [Serializable]
        public struct NameRule
        {
            public string Contains;
            public SurfaceType Surface;
        }

        [SerializeField] private SurfaceType defaultSurface = SurfaceType.Default;
        [SerializeField] private MaterialSurfaceEntry[] materialEntries = Array.Empty<MaterialSurfaceEntry>();
        [SerializeField] private TerrainLayerSurfaceEntry[] terrainLayerEntries = Array.Empty<TerrainLayerSurfaceEntry>();
        [SerializeField] private NameRule[] materialNameRules =
        {
            new NameRule { Contains = "grass", Surface = SurfaceType.Grass },
            new NameRule { Contains = "sand", Surface = SurfaceType.Sand },
            new NameRule { Contains = "dirt", Surface = SurfaceType.Dirt },
            new NameRule { Contains = "mud", Surface = SurfaceType.Mud },
            new NameRule { Contains = "wood", Surface = SurfaceType.Wood },
            new NameRule { Contains = "metal", Surface = SurfaceType.Metal },
            new NameRule { Contains = "stone", Surface = SurfaceType.Stone },
            new NameRule { Contains = "concrete", Surface = SurfaceType.Concrete },
        };

        private Dictionary<Material, SurfaceType> materialLookup;
        private Dictionary<TerrainLayer, SurfaceType> terrainLayerLookup;

        public SurfaceType DefaultSurface => defaultSurface;

        public SurfaceType GetSurface(Material material)
        {
            if (material == null)
            {
                return defaultSurface;
            }

            materialLookup ??= BuildMaterialLookup();
            if (materialLookup.TryGetValue(material, out SurfaceType surface))
            {
                return surface;
            }

            string materialName = material.name;
            for (int i = 0; i < materialNameRules.Length; i++)
            {
                string rule = materialNameRules[i].Contains;
                if (!string.IsNullOrWhiteSpace(rule) &&
                    materialName.IndexOf(rule, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return materialNameRules[i].Surface;
                }
            }

            return defaultSurface;
        }

        public SurfaceType GetSurface(TerrainLayer terrainLayer)
        {
            if (terrainLayer == null)
            {
                return defaultSurface;
            }

            terrainLayerLookup ??= BuildTerrainLayerLookup();
            if (terrainLayerLookup.TryGetValue(terrainLayer, out SurfaceType surface))
            {
                return surface;
            }

            return defaultSurface;
        }

        private Dictionary<Material, SurfaceType> BuildMaterialLookup()
        {
            var lookup = new Dictionary<Material, SurfaceType>();
            for (int i = 0; i < materialEntries.Length; i++)
            {
                if (materialEntries[i].Material != null)
                {
                    lookup[materialEntries[i].Material] = materialEntries[i].Surface;
                }
            }

            return lookup;
        }

        private Dictionary<TerrainLayer, SurfaceType> BuildTerrainLayerLookup()
        {
            var lookup = new Dictionary<TerrainLayer, SurfaceType>();
            for (int i = 0; i < terrainLayerEntries.Length; i++)
            {
                if (terrainLayerEntries[i].TerrainLayer != null)
                {
                    lookup[terrainLayerEntries[i].TerrainLayer] = terrainLayerEntries[i].Surface;
                }
            }

            return lookup;
        }

        private void OnValidate()
        {
            materialLookup = null;
            terrainLayerLookup = null;
        }
    }
}
