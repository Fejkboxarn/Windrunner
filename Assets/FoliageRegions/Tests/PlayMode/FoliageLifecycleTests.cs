using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Windrunner.Foliage.Tests
{
 public class FoliageLifecycleTests
 {
  [UnityTest] public IEnumerator LiveProfileEditsAreTemporaryAndRecreatedAfterDisable()
  {
   var go=new GameObject("Disposable live region");var profile=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();
   try
   {
    var volume=go.AddComponent<FoliageEnvironmentVolume>();volume.profile=profile;var live=volume.Settings;
    Assert.AreNotSame(profile,live);live.windStrength=1.7f;Assert.AreEqual(.3f,profile.windStrength);
    yield return null;Assert.AreSame(live,volume.Settings);Assert.AreEqual(1.7f,volume.Settings.windStrength);
    volume.enabled=false;yield return null;volume.enabled=true;
    Assert.AreNotSame(live,volume.Settings);Assert.AreEqual(.3f,volume.Settings.windStrength);
    var replacement=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();replacement.windStrength=.8f;
    volume.profile=replacement;Assert.AreEqual(.8f,volume.Settings.windStrength);Object.Destroy(replacement);
   }
   finally{Object.Destroy(go);Object.Destroy(profile);}
   yield return null;
  }
 }
}
