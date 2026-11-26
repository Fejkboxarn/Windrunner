using UnityEngine;
namespace Windrunner.TerrainAuthoring
{
    // Linear RGB multiplicative surface color. 1 is neutral; values above 1 brighten.
    [PreferBinarySerialization]
    public sealed class TerrainColorMap : ScriptableObject
    {
        public TerrainData terrainData;
        public Texture2D texture;
        public Material originalMaterial;
        public Material paintedMaterial;
    }
}
