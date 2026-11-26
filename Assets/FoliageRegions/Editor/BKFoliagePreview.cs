using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Windrunner.Foliage.Editor
{
    // Preview-scene lifetime only; never writes assets or modifies global wind/lighting settings.
    public sealed class BKFoliagePreview : IDisposable
    {
        readonly PreviewRenderUtility preview=new PreviewRenderUtility();
        readonly List<Object> temporary=new List<Object>();
        public BKFoliagePreview(GameObject source,bool converted)
        {
            try
            {
                BKFoliageConversion.Preview(source);
                var instance=Object.Instantiate(source);instance.hideFlags=HideFlags.HideAndDontSave;preview.AddSingleGO(instance);
                foreach(var group in instance.GetComponentsInChildren<LODGroup>())group.ForceLOD(0);
                if(converted)
                {
                    var materials=new Dictionary<Material,Material>();
                    foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))
                        renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>{
                            var name=BKFoliageConversion.ShaderName(m);if(name==null)return m;
                            if(!materials.TryGetValue(m,out var copy)){copy=new Material(m){shader=Shader.Find(name),hideFlags=HideFlags.HideAndDontSave};materials.Add(m,copy);temporary.Add(copy);}return copy;
                        }).ToArray();
                    foreach(var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var sourceMesh=filter.sharedMesh;var copy=Object.Instantiate(sourceMesh);copy.hideFlags=HideFlags.HideAndDontSave;temporary.Add(copy);var bounds=sourceMesh.bounds;
                        copy.uv4=sourceMesh.vertices.Select(v=>new Vector2(Mathf.SmoothStep(0,1,Mathf.InverseLerp(bounds.min.y,bounds.min.y+Mathf.Max(.001f,bounds.size.y*.15f),v.y)),0)).ToArray();filter.sharedMesh=copy;
                    }
                }
                var renderers=instance.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
                float size=Mathf.Max(b.size.y,Mathf.Max(b.size.x,b.size.z));preview.camera.transform.position=b.center+new Vector3(0,size*.15f,-size*2.3f);preview.camera.transform.LookAt(b.center);preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=Mathf.Max(100,size*10);
                preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.16f,.19f,.23f);preview.lights[0].intensity=1.2f;preview.lights[0].transform.rotation=Quaternion.Euler(40,-35,0);preview.lights[1].intensity=.3f;
            }
            catch{Dispose();throw;}
        }
        public void Draw(Rect rect)
        {
            if(Event.current.type!=EventType.Repaint)return;
            preview.BeginPreview(rect,GUIStyle.none);preview.Render(true);GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.ScaleToFit,false);
        }
        public void Dispose(){preview.Cleanup();foreach(var item in temporary)if(item)Object.DestroyImmediate(item);temporary.Clear();}
    }
}
