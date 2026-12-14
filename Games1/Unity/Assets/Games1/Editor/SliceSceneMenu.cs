using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kommunisty.Games1
{
    static class SliceSceneMenu
    {
        const string Menu="Tools/Игры1/Создать сцену 01–02";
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
            camera.transform.position=Vector3.back*10;
            new GameObject("Главы 01–02").AddComponent<SlicePlayer>();
            var path=AssetDatabase.GenerateUniqueAssetPath("Assets/Games1/Games1_01_02.unity");
            if(EditorSceneManager.SaveScene(scene,path))Debug.Log("Игры1 · "+path+" · нажмите Play");
            else Debug.LogError("Не удалось сохранить "+path);
        }
    }
}
