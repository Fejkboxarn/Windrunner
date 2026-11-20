using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Windrunner.TriForge.Editor
{
    // Unity 6000.6 diagnostics. Query after rendering: uninitialized shaders return code 1.
    public static class TriForgeShaderValidation
    {
        public const string Source = "Assets/TriForge Assets";
        const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public static int Compatibility(Shader shader) => (int)typeof(ShaderUtil)
            .GetMethod("GetSRPBatcherCompatibilityCode", Flags).Invoke(null, new object[] { shader, 0 });
        public static string Reason(Shader shader) => (string)typeof(ShaderUtil)
            .GetMethod("GetSRPBatcherCompatibilityIssueReason", Flags)
            .Invoke(null, new object[] { shader, 0, Compatibility(shader) });
    }
}
