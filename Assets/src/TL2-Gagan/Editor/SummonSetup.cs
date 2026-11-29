using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gagan.Summons.Editor
{
    public static class SummonSetup
    {
        [MenuItem("Gagan/Open Complete Summon Demo")]
        public static void OpenDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = "Assets/src/TL2-Gagan/SummonCompleteDemo.unity";
            if (System.IO.File.Exists(path)) { EditorSceneManager.OpenScene(path); return; }
            CreateDemo();
        }
        public static void CreateDemo()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 7f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.18f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/prefabs/TL2-Gagan/GaganOrbitingSummon.prefab");
            Sprite sprite = prefab.GetComponent<SpriteRenderer>().sprite;
            var player = new GameObject("Demo Player — select and move Transform in Play Mode");
            player.tag = "Player";
            var renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.color = Color.green;
            var controller = new GameObject("Summon System").AddComponent<SummonGameController>();
            controller.ConfigureDemo(player.transform, sprite, prefab);
            for (int i = 0; i < 6; i++)
            {
                var enemy = new GameObject("Target " + (i + 1));
                enemy.transform.position = new Vector3(3 + i % 3, -2 + i / 3 * 4, 0);
                enemy.transform.localScale = Vector3.one * 0.6f;
                var art = enemy.AddComponent<SpriteRenderer>();
                art.sprite = sprite; art.color = Color.red;
                enemy.AddComponent<EnemyHealth>();
            }
            EditorSceneManager.SaveScene(scene, "Assets/src/TL2-Gagan/SummonCompleteDemo.unity");
            AssetDatabase.SaveAssets();
        }
    }
}
