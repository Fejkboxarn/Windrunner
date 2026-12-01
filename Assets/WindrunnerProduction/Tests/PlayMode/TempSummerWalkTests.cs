#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Windrunner.Production.Tests
{
 public class TempSummerWalkTests
 {
  [UnityTest] public IEnumerator SummerPlayerBootsAndMoves()
  {
   yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TempSummerWalk/Summer_Playable.unity",new LoadSceneParameters(LoadSceneMode.Single));
   for(int i=0;i<8;i++)yield return null;
   var type=Type.GetType("Windrunner.Frontend.PlayerSession, Assembly-CSharp",true);var session=UnityEngine.Object.FindFirstObjectByType(type);
   Assert.That(session,Is.Not.Null);Assert.That(type.GetProperty("Error").GetValue(session),Is.Null);Assert.That(type.GetProperty("SlotId").GetValue(session),Is.Null);
   var player=(CharacterController)type.GetField("character").GetValue(session);Assert.That(player.enabled,Is.True);
   var originalSettings=InputSystem.settings;var originalFlags=originalSettings.hideFlags;if(originalFlags==HideFlags.HideAndDontSave)originalSettings.hideFlags=HideFlags.DontSave;var settings=UnityEngine.Object.Instantiate(originalSettings);settings.hideFlags=HideFlags.DontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
   var keyboard=InputSystem.AddDevice<Keyboard>();
   try{var before=player.transform.position;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return new WaitForSeconds(1);var after=player.transform.position;Assert.That(Vector2.Distance(new Vector2(before.x,before.z),new Vector2(after.x,after.z)),Is.GreaterThan(.3f));Debug.Log("SUMMER WALK PASS: "+before+" -> "+after);}
   finally{InputSystem.RemoveDevice(keyboard);InputSystem.settings=originalSettings;originalSettings.hideFlags=originalFlags;UnityEngine.Object.Destroy(settings);}
  }
 }
}
#endif
