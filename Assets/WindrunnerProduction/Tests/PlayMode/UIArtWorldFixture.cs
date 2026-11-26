#if UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Windrunner.Production.Progression;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed class UIArtTerrainPlacementTests
    {
        [Test] public void UIArtPlacementUsesContainingTileAndWorldHeight()
        {
            TerrainData first=null,second=null;GameObject a=null,b=null;
            try
            {
                first=new TerrainData{heightmapResolution=33,size=new Vector3(32,40,32)};
                second=new TerrainData{heightmapResolution=33,size=new Vector3(32,80,32)};
                var heights=new float[33,33];for(int z=0;z<33;z++)for(int x=0;x<33;x++)heights[z,x]=.25f;
                first.SetHeights(0,0,heights);second.SetHeights(0,0,heights);
                a=Terrain.CreateTerrainGameObject(first);a.transform.position=new Vector3(100000,7,100000);
                b=Terrain.CreateTerrainGameObject(second);b.transform.position=new Vector3(100032,103,100000);
                Physics.SyncTransforms();
                var p=a.transform.position+new Vector3(16,0,16);var q=b.transform.position+new Vector3(16,0,16);
                Assert.AreSame(a.GetComponent<Terrain>(),UIArtWorldFixture.TerrainAt(p));
                Assert.AreSame(b.GetComponent<Terrain>(),UIArtWorldFixture.TerrainAt(q));
                Assert.AreEqual(17,UIArtWorldFixture.GroundHeight(p),.01f);
                Assert.AreEqual(123,UIArtWorldFixture.GroundHeight(q),.01f);
                Assert.AreSame(b.GetComponent<Terrain>(),UIArtWorldFixture.TerrainAt(new Vector3(100032,0,100016)),"Shared edge belongs to exactly one tile.");
                Assert.Throws<AssertionException>(()=>UIArtWorldFixture.GroundHeight(new Vector3(100100,0,100100)),"Missing ground must fail explicitly rather than clamp to an unrelated tile.");
                b.transform.position=a.transform.position;
                Assert.Throws<AssertionException>(()=>UIArtWorldFixture.GroundHeight(p),"Overlapping ground must not choose an arbitrary tile.");
            }
            finally{if(a)Object.DestroyImmediate(a);if(b)Object.DestroyImmediate(b);if(first)Object.DestroyImmediate(first);if(second)Object.DestroyImmediate(second);}
        }
    }
    // Read-only scene diagnostics and disposable test-player positioning. Never edits terrain.
    sealed class UIArtWorldFixture : IDisposable
    {
        readonly string world;
        public UIArtWorldFixture(string worldPath){world=worldPath;SceneManager.sceneLoaded+=Loaded;}
        public static Terrain TerrainAt(Vector3 p)
        {
            var candidates=Terrain.activeTerrains.Where(t=>
            {
                var o=t.transform.position;var s=t.terrainData.size;
                return p.x>=o.x&&p.x<o.x+s.x&&p.z>=o.z&&p.z<o.z+s.z;
            }).ToArray();
            Assert.AreEqual(1,candidates.Length,$"Test placement requires exactly one terrain under {p}; do not clamp to an unrelated active tile.");
            return candidates[0];
        }
        public static float GroundHeight(Vector3 p)
        {var terrain=TerrainAt(p);return terrain.SampleHeight(p)+terrain.transform.position.y;}
        void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=world)return;
            var npc=Object.FindAnyObjectByType<RelationshipContact>();Assert.IsNotNull(npc);
            var session=(Component)Object.FindAnyObjectByType(Type.GetType("Windrunner.Frontend.PlayerSession, Assembly-CSharp",true));
            var arrival=(Transform)session.GetType().GetField("arrival").GetValue(session);
            Debug.Log($"UI_ART_AUTHORED_ALIGNMENT: player={npc.owner.Position}; arrival={arrival.position}; arrivalGround={GroundHeight(arrival.position)}; NPC={npc.transform.position}; npcGround={GroundHeight(npc.transform.position)}; approachGround={GroundHeight(npc.transform.position-Vector3.forward*3)}; correctTile={TerrainAt(npc.transform.position).name}; unrelatedActiveTile={Terrain.activeTerrain.name}");
        }
        public void Dispose(){SceneManager.sceneLoaded-=Loaded;}
    }
}
#endif
