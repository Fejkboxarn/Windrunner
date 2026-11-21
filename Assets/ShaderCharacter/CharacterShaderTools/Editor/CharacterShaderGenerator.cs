using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace Windrunner.CharacterShader.Editor
{
 public static class CharacterShaderGenerator
 {
  const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
  const string Root="Assets/ShaderCharacter/CharacterShaderPackage";
  static Type T(string name)=>Assembly.Load("ToonyColorsPro.Editor").GetType("ToonyColorsPro.ShaderGenerator."+name,true);
  static object Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method,Flags).Invoke(target,args);
  static void Set(object target,string name,object value){var f=target.GetType().GetField(name,Flags);if(f!=null)f.SetValue(target,value);else target.GetType().GetProperty(name,Flags).SetValue(target,value);}
  static object Get(object target,string name){var f=target.GetType().GetField(name,Flags);return f!=null?f.GetValue(target):target.GetType().GetProperty(name,Flags).GetValue(target);}
  public static void Generate()
  {
   Directory.CreateDirectory(Root+"/Shaders/Generated");
   var generatorType=T("ShaderGenerator2");
   var window=ScriptableObject.CreateInstance(generatorType);
   try {
    foreach(var kind in new[]{"Opaque","Cutout","Transparent"}) {
     var config=Activator.CreateInstance(T("Config"),true);
     var template=Activator.CreateInstance(T("Template"),true);
     Call(template,"SetTextAsset",AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/JMO Assets/Toony Colors Pro/Shader Templates 2/SG2_Template_URP.txt"));
     Set(window,"_template",template);generatorType.GetField("instance",Flags).SetValue(null,window);
     generatorType.GetProperty("CurrentConfig",Flags).SetValue(null,config);
     Set(config,"ShaderName","Character Package/TCP2/"+kind);Set(config,"Filename","Character"+kind);Set(config,"templateFile","SG2_Template_URP");
     var features=(IList)Get(config,"Features");foreach(var f in new[]{"BUMP","BUMP_SCALE","OCCLUSION","SPECULAR","SPEC_PBR_GGX","EMISSION","RIM","CULLING","ZWRITE"})features.Add(f);
     if(kind=="Cutout")features.Add("ALPHA_TESTING");
     if(kind=="Transparent"){features.Add("ALPHA_BLENDING");features.Add("SHADER_BLENDING");}
     Call(template,"ApplyKeywords",config);Call(template,"ApplyForcedValues",config);Call(config,"UpdateShaderProperties",template);
     var dump=new System.Text.StringBuilder();foreach(var p in (IEnumerable)Get(config,"VisibleShaderProperties")){dump.AppendLine((string)Get(p,"Name"));foreach(var imp in (IEnumerable)Get(p,"implementations"))dump.AppendLine("  "+imp.GetType().Name+" "+(imp.GetType().GetField("_PropertyName",Flags)?.GetValue(imp)??""));}
     File.WriteAllText("Logs/CharacterShader/properties-"+kind+".txt",dump.ToString());
     Texture(config,"Occlusion","_OcclusionMap","G");
     Range(config,"Occlusion","_OcclusionStrength",1);
     Expression(config,"Occlusion","lerp(1.0, {2}.g, {3})");
     Range(config,"Rim Strength","_RimStrength",0.1f,true);
     Fixed(config,"Face Culling","Off");
     Fixed(config,"Depth Write",kind=="Transparent"?"Off":"On");
     Texture(config,"Specular Roughness PBR","_RoughnessMap","R");
     Texture(config,"Specular Color","_SpecularMap","RGB");Range(config,"Specular Color","_SpecularStrength",1);
     Texture(config,"Emission","_EmissionMap","RGB");Range(config,"Emission","_EmissionStrength",1);
     if(kind!="Opaque")Texture(config,"Alpha","_OpacityMap","R");
     Call(config,"OnBeforeGenerateShader");generatorType.GetField("_GlobalUniqueId",Flags).SetValue(null,100);
     var source=(string)generatorType.GetMethod("GenerateShaderSource",Flags).Invoke(null,new[]{config,template,(object)false});
     Call(config,"OnAfterGenerateShader");
     File.WriteAllText(Root+"/Shaders/Generated/Character"+kind+".shader",source);
    }
   } finally {UnityEngine.Object.DestroyImmediate(window);}
   AssetDatabase.Refresh();
  }
  static void Fixed(object config,string name,string value){var p=Call(config,"GetShaderPropertyByName",name);var imp=((IList)Get(p,"implementations"))[0];Set(imp,"ValueType",1);Call(imp,"Parse",value);}
  static void Range(object config,string name,string property,float value,bool replace=false){var p=Call(config,"GetShaderPropertyByName",name);var imp=Activator.CreateInstance(T("ShaderProperty+Imp_MaterialProperty_Range"),Flags,null,new[]{p},null);Set(imp,"_PropertyName",property);Set(imp,"DefaultValue",value);Set(imp,"Max",property=="_OcclusionStrength"?1f:2f);var list=(IList)Get(p,"implementations");if(replace)list.Clear();list.Add(imp);}
  static void Expression(object config,string name,string code){var p=Call(config,"GetShaderPropertyByName",name);var imp=Activator.CreateInstance(T("ShaderProperty+Imp_CustomCode"),Flags,null,new[]{p},null);Set(imp,"code",code);((IList)Get(p,"implementations")).Insert(0,imp);Call(imp,"CheckReplacementTags");}
  static void Texture(object config,string name,string property,string channels)
  {
   var p=Call(config,"GetShaderPropertyByName",name);if(p==null)throw new Exception("Missing SG2 property: "+name);
   var imp=Activator.CreateInstance(T("ShaderProperty+Imp_MaterialProperty_Texture"),Flags,null,new[]{p},null);
   Set(imp,"_PropertyName",property);Set(imp,"Channels",channels);Set(imp,"ChannelsCount",channels.Length);Set(imp,"UseTilingOffset",false);
   var list=(IList)Get(p,"implementations");list.Clear();list.Add(imp);
  }
 }
}
