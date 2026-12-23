using UnityEditor;

namespace AirflowPrototype.Editor
{
    [CustomEditor(typeof(SurfaceWindProfile))]
    internal sealed class SurfaceWindInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if(((SurfaceWindProfile)target).SkinOnly)
                DrawPropertiesExcluding(serializedObject,"m_Script","shoulders","chest","scarf","hood","sash",
                    "aroundScarf","acrossLeather","downCloth");
            else
                DrawPropertiesExcluding(serializedObject,"m_Script","liftMillimetres","fingers","neck","alongFingers","upNeck",
                    "hairIntensity","alongHair","hairGust","trailMaterial","trailIntensity","trailLength","trailWidth","trailCurl");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
