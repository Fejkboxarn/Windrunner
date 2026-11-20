using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Windrunner.Frontend;

namespace Windrunner.Developer.Editor
{
    [InitializeOnLoad]
    public static class DeveloperTravelBootstrap
    {
        const string PendingKey="Windrunner.DeveloperTravel.Pending";
        public const string SpawnKey="Windrunner.DeveloperTravel.SceneSpawn";
        public const string OffsetKey="Windrunner.DeveloperTravel.Offset";
        public static DeveloperTravelHost Host { get; private set; }
        public static string Message { get; private set; }="Direct Scene Play uses in-memory progression. Saved playthroughs are protected.";
        static bool awaiting;
        static int afterFrame;
        [System.Serializable] class Spawn {public string scene;public Vector3 position;public Quaternion rotation;}
        static DeveloperTravelBootstrap()
        {
            EditorApplication.playModeStateChanged+=Changed;
            EditorApplication.update+=Tick;
            SceneManager.sceneLoaded+=Loaded;
        }
        static void Loaded(Scene scene,LoadSceneMode mode)
        {if(EditorApplication.isPlaying){awaiting=true;afterFrame=Time.frameCount+2;Host=null;}}
        static void Changed(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.ExitingEditMode)
            {
                SessionState.EraseString(PendingKey);
                if(EditorPrefs.GetBool(SpawnKey,false))
                {
                    var view=SceneView.lastActiveSceneView;
                    Capture(view ? view.camera : null,SceneManager.GetActiveScene().path);
                }
            }
            if(state==PlayModeStateChange.EnteredPlayMode){awaiting=true;afterFrame=Time.frameCount+2;Host=null;}
            if(state==PlayModeStateChange.ExitingPlayMode||state==PlayModeStateChange.EnteredEditMode)
            {awaiting=false;Host=null;SessionState.EraseString(PendingKey);}
        }
        // Capture before domain reload; consume exactly once after production startup has bound the player.
        static void Capture(Camera camera,string scene)
        {
            SessionState.EraseString(PendingKey);
            if(camera)SessionState.SetString(PendingKey,JsonUtility.ToJson(new Spawn{scene=scene,position=camera.transform.position,rotation=camera.transform.rotation}));
            else{Message="No Scene View camera: normal spawn will be used.";Debug.LogWarning(Message);}
        }
        static void Tick()
        {
            if(!awaiting||!EditorApplication.isPlaying||Time.frameCount<afterFrame)return;
            awaiting=false;
            var sessions=Object.FindObjectsByType<PlayerSession>();
            foreach(var session in sessions)
            {
                if(session.IsTitle||!session.character||!session.character.GetComponent<AirflowPrototype.PlayerMotor>())continue;
                if(Host){Message="Multiple production sessions: select a single-player scene.";return;}
                Host=session.GetComponent<DeveloperTravelHost>();if(!Host)Host=session.gameObject.AddComponent<DeveloperTravelHost>();
                Host.Bind(session);Host.SetToggleBinding(EditorPrefs.GetString("Windrunner.DeveloperTravel.Toggle","<Keyboard>/f11"));
            }
            var json=SessionState.GetString(PendingKey,"");SessionState.EraseString(PendingKey);
            if(string.IsNullOrEmpty(json))return;
            var spawn=JsonUtility.FromJson<Spawn>(json);
            if(!Host||!Host.Allowed||Host.Session.gameObject.scene.path!=spawn.scene)
            {Message="Scene View override skipped: missing player, changed startup route or saved playthrough. Normal spawn retained.";Debug.LogWarning(Message);return;}
            Host.Teleport(spawn.position,spawn.rotation,EditorPrefs.GetFloat(OffsetKey,1));Message=Host.Status;
        }
        public static void RestoreDefaultSpawn(){EditorPrefs.SetBool(SpawnKey,false);SessionState.EraseString(PendingKey);Message="Normal spawn restored for subsequent Play sessions.";}
        [MenuItem("Tools/Windrunner/Developer/Teleport Player to Scene View")]
        public static void Teleport()=>Teleport(false);
        public static void Teleport(bool force)
        {
            var view=SceneView.lastActiveSceneView;
            if(!EditorApplication.isPlaying||!Host||!view||!view.camera){Message="Enter Play Mode in a production scene and open a Scene View first.";Debug.LogWarning(Message);return;}
            Host.Teleport(view.camera.transform.position,view.camera.transform.rotation,EditorPrefs.GetFloat(OffsetKey,1),force);Message=Host.Status;
            if(!Host.IsSafe(Host.Session.character.transform.position)||Host.Status.StartsWith("Unsafe"))Debug.LogWarning(Message);
        }
    }

    public sealed class DeveloperTravelWindow : EditorWindow
    {
        [MenuItem("Tools/Windrunner/Developer/God Mode & Travel")]
        public static void Open()=>GetWindow<DeveloperTravelWindow>("God Mode & Travel");
        void OnInspectorUpdate()=>Repaint();
        void OnGUI()
        {
            var host=DeveloperTravelBootstrap.Host;
            EditorGUILayout.HelpBox("EDITOR-ONLY. Start Zone 01 directly for an unsaved test session. Overrides are refused in loaded playthroughs. After using overrides, Save Copy/New Game are blocked until leaving the session.",MessageType.Info);
            EditorGUILayout.LabelField("Scene View",EditorStyles.boldLabel);
            EditorPrefs.SetBool(DeveloperTravelBootstrap.SpawnKey,EditorGUILayout.Toggle("Spawn at Scene View Camera",EditorPrefs.GetBool(DeveloperTravelBootstrap.SpawnKey,false)));
            EditorPrefs.SetFloat(DeveloperTravelBootstrap.OffsetKey,EditorGUILayout.Slider("Vertical safety offset",EditorPrefs.GetFloat(DeveloperTravelBootstrap.OffsetKey,1),0,10));
            if(GUILayout.Button("Restore default spawn behavior"))DeveloperTravelBootstrap.RestoreDefaultSpawn();
            using(new EditorGUI.DisabledScope(!host||!host.Allowed))
            {
                if(GUILayout.Button("Teleport player to Scene View"))DeveloperTravelBootstrap.Teleport();
                if(GUILayout.Button("Force teleport / enter noclip"))DeveloperTravelBootstrap.Teleport(true);
                if(host)
                {
                    EditorGUILayout.Space();EditorGUILayout.LabelField("God Mode",EditorStyles.boldLabel);
                    if(GUILayout.Button("Enable God Mode"))host.SetGodMode(true);
                    bool unlimited=EditorGUILayout.Toggle("Unlimited AirPower",host.Power.DeveloperUnlimited);
                    if(unlimited!=host.Power.DeveloperUnlimited)host.SetUnlimitedAirPower(unlimited);
                    bool reserve=host.Session.daggers?.Equipment?.DeveloperUnlimitedReserve==true;
                    bool next=EditorGUILayout.Toggle("Unlimited Second Wind",reserve);if(next!=reserve)host.SetUnlimitedReserve(next);
                    EditorGUILayout.HelpBox("Invulnerability: not applicable. The current production player has no ordinary-damage, health or fall-damage implementation. No health system is invented by this tool.",MessageType.None);
                    if(GUILayout.Button("Disable God Mode / restore both resources"))host.SetGodMode(false);
                    EditorGUILayout.Space();EditorGUILayout.LabelField("Flight",EditorStyles.boldLabel);
                    bool flying=EditorGUILayout.Toggle("Free Flight",host.Flying);if(flying!=host.Flying)host.SetFlight(flying,host.Noclip);
                    using(new EditorGUI.DisabledScope(!host.Flying)){bool noclip=EditorGUILayout.Toggle("Noclip",host.Noclip);if(noclip!=host.Noclip)host.SetFlight(true,noclip);}
                    host.Speed=EditorGUILayout.Slider("Flight speed (m/s)",host.Speed,.1f,200);
                    host.Boost=EditorGUILayout.Slider("Boost multiplier",host.Boost,1,10);
                    host.Acceleration=EditorGUILayout.Slider("Acceleration (0 = instant)",host.Acceleration,0,30);
                    if(GUILayout.Button("Return to last safe position / end flight"))host.ReturnToSafePosition();
                    host.ShowOverlay=EditorGUILayout.Toggle("Developer HUD",host.ShowOverlay);
                    EditorGUILayout.LabelField("Player",host.Session.character.transform.position.ToString("F2"));
                    EditorGUILayout.LabelField("Mode",host.Flying?(host.Noclip?"Flight / noclip":"Flight / collisions"):"Production motor");
                    EditorGUILayout.LabelField("Persistence",host.Session.DeveloperSession?"Unsaved developer session":"Normal in-memory Scene Play");
                    EditorGUILayout.HelpBox(host.Status,MessageType.Info);
                }
            }
            var binding=EditorPrefs.GetString("Windrunner.DeveloperTravel.Toggle","<Keyboard>/f11");
            var changed=EditorGUILayout.TextField("Flight toggle binding",binding);
            if(changed!=binding){EditorPrefs.SetString("Windrunner.DeveloperTravel.Toggle",changed);try{if(host)host.SetToggleBinding(changed);}catch(System.Exception e){Debug.LogWarning(e.Message);}}
            EditorGUILayout.HelpBox("Flight uses production Move, SwimUp, SwimDown and Dash bindings: normally WASD, Space, Ctrl and Shift. Camera look remains under the production orbit camera. Menus/cinematics suspend flight input.",MessageType.None);
            EditorGUILayout.LabelField(DeveloperTravelBootstrap.Message,EditorStyles.wordWrappedLabel);
        }
    }
}
