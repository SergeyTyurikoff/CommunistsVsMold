using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kommunisty.Games1
{
    static class SliceSceneMenu
    {
        const string Menu="Tools/Игры1/Создать сцену 01–12";
        internal const string ScenePath = "Assets/Games1/Games1_01_02.unity";
        const string OpenMenu = "Tools/Игры1/Открыть главы 01–12";

        // Prevent the local one-shot Moscow installer from overwriting Sandbox
        // when this scene is explicitly requested at Editor startup.
        [InitializeOnLoadMethod]
        static void ProtectSandboxOnLaunch()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),
                    "Kommunisty.Games1.SliceSceneMenu.Open") >= 0)
                SessionState.SetBool("CommunistsVsMold.InstallMoscowParallaxTemp.Done.v1", true);
        }

        [MenuItem(OpenMenu, true)]
        static bool CanOpen() => CanCreate() && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;

        [MenuItem(OpenMenu)]
        public static void Open()
        {
            if (!CanOpen()) return;
            if (EditorSceneManager.sceneCount == 1 && EditorSceneManager.GetActiveScene().path == ScenePath) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem(Menu,true)]
        static bool CanCreate()=>!EditorApplication.isPlayingOrWillChangePlaymode;
        [MenuItem(Menu)]
        static void Create(){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Камера").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.black;
            camera.orthographic=true;
            camera.gameObject.AddComponent<AudioListener>();
            camera.transform.position=Vector3.back*10;
            new GameObject("Главы 01–12").AddComponent<SlicePlayer>();
            var path=AssetDatabase.GenerateUniqueAssetPath(ScenePath);
            if(EditorSceneManager.SaveScene(scene,path))Debug.Log("Игры1 · "+path+" · нажмите Play");
            else Debug.LogError("Не удалось сохранить "+path);
        }
    }
}
