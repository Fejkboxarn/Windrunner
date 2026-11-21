using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CharacterMaterialPackage.Editor
{
 public sealed class CharacterPreviewWindow:EditorWindow
 {
  const string Scene="Assets/ShaderCharacter/CharacterShaderPackage/Scenes/CharacterMaterialValidation.unity";
  float yaw,distance=4.1f,height=.9f;
  [MenuItem("Tools/Character Material Package/Preview")]
  static void Open()=>GetWindow<CharacterPreviewWindow>("Character Preview");
  void OnGUI(){EditorGUILayout.HelpBox("Controls affect only the isolated CharacterMaterialValidation scene. Scene changes are preview-only until you explicitly save. Materials remain shared assets; duplicate a material before experimenting.",MessageType.Info);
   if(GUILayout.Button("Open isolated preview scene")){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Scene);}
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=Scene)return;
   using(var change=new EditorGUI.ChangeCheckScope()){
    yaw=EditorGUILayout.Slider("Orbit",yaw,-180,180);distance=EditorGUILayout.Slider("Distance",distance,.4f,6);height=EditorGUILayout.Slider("Look height",height,0,1.8f);
    if(change.changed)CameraPose();}
   foreach(var name in new[]{"Front","Back","Side","Face","Clothing"})if(GUILayout.Button(name)){yaw=name=="Back"?180:name=="Side"?90:0;distance=name=="Face"?.85f:name=="Clothing"?1.6f:4.1f;height=name=="Face"?1.53f:name=="Clothing"?.95f:.9f;CameraPose();}
   foreach(var name in new[]{"Neutral","Warm","Cool","Dark","Rim"})if(GUILayout.Button(name+" lighting")){var sun=GameObject.Find("Key Light - neutral daylight")?.GetComponent<Light>();if(!sun)return;Undo.RecordObject(sun,"Preview lighting");Undo.RecordObject(sun.transform,"Preview light direction");sun.color=name=="Warm"?new Color(1,.76f,.55f):name=="Cool"?new Color(.6f,.76f,1):Color.white;sun.intensity=name=="Dark"?.15f:1.2f;sun.transform.rotation=name=="Rim"?Quaternion.Euler(20,-35,0):Quaternion.Euler(35,145,0);SceneView.RepaintAll();}
  }
  void CameraPose(){var camera=GameObject.Find("Inspection Camera")?.GetComponent<Camera>();if(!camera)return;Undo.RecordObject(camera.transform,"Preview camera");var target=new Vector3(0,height,0);camera.transform.position=target+Quaternion.Euler(0,yaw,0)*new Vector3(0,.08f,distance);camera.transform.LookAt(target);SceneView.RepaintAll();}
 }
}
