using UnityEngine;
namespace Windrunner.TerrainAuthoring
{
    [DisallowMultipleComponent, RequireComponent(typeof(Terrain))]
    public sealed class TerrainColorBinding : MonoBehaviour
    {
        public TerrainColorMap map;
    }
}
