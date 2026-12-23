using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirflowPrototype
{
    // One dynamic mesh per actor. The vertex shader expands each strip for the rendering camera.
    internal sealed class WindStrips : System.IDisposable
    {
        readonly Mesh mesh = new Mesh { name="Wind currents", hideFlags=HideFlags.HideAndDontSave };
        readonly MeshRenderer renderer;
        readonly List<Vector3> centers = new List<Vector3>(4096);
        readonly List<Vector4> axis = new List<Vector4>(4096);
        readonly List<Vector4> uv = new List<Vector4>(4096);
        readonly List<Color> colors = new List<Color>(4096);
        readonly List<int> indices = new List<int>(12288);
        Matrix4x4 toLocal;
        Vector3 previous;
        float phase, erosion, padding;
        Color tint;

        public int Vertices => renderer && renderer.enabled ? centers.Count : 0;
        public WindStrips(Transform root, Material material)
        {
            var go = new GameObject("Wind currents",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.layer=root.gameObject.layer;
            go.hideFlags=HideFlags.DontSave;
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            renderer.enabled=false;
        }

        public void Clear()
        {
            centers.Clear();
            indices.Clear();
            colors.Clear();
            axis.Clear();
            uv.Clear();
            padding=0;
            toLocal=renderer.transform.worldToLocalMatrix;
        }

        public void Start(Color color,float flow,float dissolve=0)
        {
            tint=color;
            phase=flow;
            erosion=dissolve;
        }

        // All callers submit t=0 first. Delay writing the first pair until its tangent is known.
        public void Point(Vector3 point,float t,float width)
        {
            if(t==0){ previous=point; first=true; return; }
            Vector3 tangent=point-previous;
            if(first)
            {
                Pair(previous,tangent,0,0);
                first=false;
            }
            int n=centers.Count;
            Pair(point,tangent,t,width);
            indices.Add(n-2); indices.Add(n-1); indices.Add(n);
            indices.Add(n); indices.Add(n-1); indices.Add(n+1);
            previous=point;
        }
        bool first;

        void Pair(Vector3 position,Vector3 direction,float t,float width)
        {
            var local=toLocal.MultiplyPoint3x4(position);
            centers.Add(local); centers.Add(local);
            axis.Add(new Vector4(direction.x,direction.y,direction.z,-width));
            axis.Add(new Vector4(direction.x,direction.y,direction.z,width));
            uv.Add(new Vector4(t,0,phase,erosion));
            uv.Add(new Vector4(t,1,phase,erosion));
            colors.Add(tint); colors.Add(tint);
            padding=Mathf.Max(padding,width);
        }

        public void Upload()
        {
            bool visible=indices.Count!=0;
            if(renderer.enabled!=visible)renderer.enabled=visible;
            if(!visible)return;
            mesh.Clear();
            mesh.SetVertices(centers);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,axis);
            mesh.SetTriangles(indices,0,true);
            var bounds=mesh.bounds;
            bounds.Expand(2*padding*Mathf.Max(((Vector3)toLocal.GetRow(0)).magnitude,Mathf.Max(((Vector3)toLocal.GetRow(1)).magnitude,((Vector3)toLocal.GetRow(2)).magnitude)));
            mesh.bounds=bounds;
        }

        public void Dispose()
        {
            if(renderer)
            {
                renderer.enabled=false;
                Destroy(renderer.gameObject);
            }
            Destroy(mesh);
        }
        static void Destroy(Object value)
        {
            if(Application.isPlaying)Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
