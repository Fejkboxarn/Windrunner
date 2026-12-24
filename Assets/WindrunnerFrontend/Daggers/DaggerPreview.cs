using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Windrunner.Daggers
{
    // A posed mesh snapshot. No cloned animator, camera target, gameplay object or listener.
    public sealed class DaggerPreview : IDisposable
    {
        readonly GameObject stage,subject;
        readonly Camera camera;
        readonly RenderTexture texture;
        readonly List<Mesh> baked=new();
        readonly Transform left,right,leftBack,rightBack;
        DaggerPair selectedLeft, selectedRight;
        bool sheathed;
        GameObject leftModel,rightModel;
        const int Layer=31;
        public DaggerPreview(DaggerPlayer player,RawImage surface)
        {
            stage=new GameObject("Arsenal preview studio");stage.SetActive(false);stage.transform.position=new Vector3(0,6000,0);
            subject=new GameObject("Character study");subject.transform.SetParent(stage.transform,false);
            Transform CopyPose(Transform source,string name)
            {
                var dest=new GameObject(name).transform;dest.SetParent(subject.transform,false);
                var basis=player.transform;
                dest.localPosition=Quaternion.Inverse(basis.rotation)*(source.position-basis.position);
                dest.localRotation=Quaternion.Inverse(basis.rotation)*source.rotation;dest.localScale=source.lossyScale;
                dest.gameObject.layer=Layer;return dest;
            }
            left=CopyPose(player.LeftGrip,"Left grip");right=CopyPose(player.RightGrip,"Right grip");
            leftBack=CopyPose(player.LeftBack,"Left back");rightBack=CopyPose(player.RightBack,"Right back");
            sheathed=player.Equipment.PrefersSheathed;
            Bounds bounds=default;bool first=true;
            foreach(var renderer in player.rig.GetComponentsInChildren<Renderer>(false))
            {
                if(!renderer.enabled || renderer.forceRenderingOff || renderer is ParticleSystemRenderer ||
                    (player.LeftModel && renderer.transform.IsChildOf(player.LeftModel.transform)) ||
                    (player.RightModel && renderer.transform.IsChildOf(player.RightModel.transform)))continue;
                Mesh mesh;
                if(renderer is SkinnedMeshRenderer skin){mesh=new Mesh();skin.BakeMesh(mesh);baked.Add(mesh);}
                else if(renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))mesh=filter.sharedMesh;
                else continue;
                if(!mesh)continue;
                var part=CopyPose(renderer.transform,renderer.name);
                // BakeMesh already includes the rig's inherited scale. Only apply the mesh object's own scale.
                if (renderer is SkinnedMeshRenderer) part.localScale = renderer.transform.localScale;
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var snapshot = part.gameObject.AddComponent<MeshRenderer>();
                snapshot.sharedMaterials=renderer.sharedMaterials;
                var world = new Bounds(part.TransformPoint(mesh.bounds.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    var signs = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    world.Encapsulate(part.TransformPoint(mesh.bounds.center + Vector3.Scale(signs, mesh.bounds.extents)));
                }
                if(first){bounds=world;first=false;}else bounds.Encapsulate(world);
            }
            var cameraObject=new GameObject("Portrait camera");cameraObject.transform.SetParent(stage.transform,false);
            camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<Layer;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Windrunner.Production.WindrunnerUITheme.Current.background;
            var center=stage.transform.InverseTransformPoint(bounds.center);
            var height=Mathf.Max(1.5f,bounds.size.y);
            camera.transform.localPosition=center+new Vector3(0,height*.035f,height*player.catalog.previewDistance);
            camera.transform.LookAt(stage.transform.TransformPoint(center));camera.fieldOfView=37;camera.nearClipPlane=.03f;camera.farClipPlane=height*5;
            var lamp=new GameObject("Portrait key");lamp.transform.SetParent(stage.transform,false);
            var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=player.catalog.previewKeyIntensity;light.cullingMask=1<<Layer;
            lamp.transform.localRotation=Quaternion.Euler(38,147,0);
            texture=new RenderTexture(600,800,24){name="Arsenal portrait"};
            if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
            {texture.Create();camera.targetTexture=texture;surface.texture=texture;}
        }
        public void Select(DaggerPair pair) => SelectHands(pair, pair);
        public void SelectHands(DaggerPair pair, DaggerPair other)
        {
            void Replace(ref GameObject old,Transform socket,GameObject prefab,Vector3 offset,Vector3 angles)
            {
                if(old){old.SetActive(false);UnityEngine.Object.Destroy(old);}
                old=null;if(!prefab)return;
                old=DaggerPlayer.Mount(prefab,socket,offset,angles);
                foreach(var t in old.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;
            }
            Replace(ref leftModel,left,pair?pair.leftModel:null,pair?pair.leftOffset:default,pair?pair.leftEuler:default);
            Replace(ref rightModel,right,other?other.rightModel:null,other?other.rightOffset:default,other?other.rightEuler:default);
            selectedLeft = pair; selectedRight = other;
            PlaceModels();
        }
        public void TogglePlacement()
        {
            sheathed = !sheathed;
            PlaceModels();
        }
        void PlaceModels()
        {
            if (leftModel) DaggerPlayer.Place(leftModel.transform, selectedLeft, true, sheathed, left, leftBack);
            if (rightModel) DaggerPlayer.Place(rightModel.transform, selectedRight, false, sheathed, right, rightBack);
            Render();
        }
        public void Rotate(float degrees){subject.transform.Rotate(Vector3.up,degrees,Space.Self);Render();}
        void Render()
        {
            if(!texture.IsCreated())return;
            stage.SetActive(true);
            try
            {
                // Preserve the usual framing unless an equipped weapon would be cropped.
                float halfHeight = Mathf.Tan(37f * .5f * Mathf.Deg2Rad);
                void Fit(GameObject model)
                {
                    if (!model) return;
                    foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
                    {
                        var bounds = part.localBounds;
                        var toCamera = camera.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                        for (int i = 0; i < 8; i++)
                        {
                            var signs = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                            var point = toCamera.MultiplyPoint3x4(bounds.center + Vector3.Scale(signs, bounds.extents));
                            if (-point.z <= camera.nearClipPlane) continue;
                            float size = Mathf.Max(Mathf.Abs(point.x) / camera.aspect, Mathf.Abs(point.y));
                            halfHeight = Mathf.Max(halfHeight, size / (-point.z * .94f));
                        }
                    }
                }
                Fit(leftModel);
                Fit(rightModel);
                camera.fieldOfView = 2f * Mathf.Atan(halfHeight) * Mathf.Rad2Deg;
                camera.Render();
            }
            finally{stage.SetActive(false);}
        }
        public void Dispose()
        {
            if(camera)camera.targetTexture=null;
            texture.Release();UnityEngine.Object.Destroy(texture);
            foreach(var mesh in baked)UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(stage);
        }
    }
}
