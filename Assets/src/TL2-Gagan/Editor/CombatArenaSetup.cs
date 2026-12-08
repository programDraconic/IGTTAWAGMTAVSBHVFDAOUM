using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gagan.Summons.Editor
{
    public static class CombatArenaSetup
    {
        private const string ArenaPath = "Assets/scenes/S3-S7-GameplayLoop.unity";
        private const string SniperPath = "Assets/prefabs/TL3-Shenghao/ShrimpSniper.prefab";
        [MenuItem("Gagan/Open Combat Arena")]
        public static void OpenArena()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ArenaPath);
        }
        public static void Build()
        {
            // Persist the shared health component on the real sniper prefab.
            var sniperAsset = PrefabUtility.LoadPrefabContents(SniperPath);
            if (sniperAsset.GetComponent<EnemyHealth>() == null) sniperAsset.AddComponent<EnemyHealth>();
            PrefabUtility.SaveAsPrefabAsset(sniperAsset, SniperPath);
            PrefabUtility.UnloadPrefabContents(sniperAsset);

            var source = EditorSceneManager.OpenScene("Assets/scenes/S1-Tutorial.unity", OpenSceneMode.Single);
            var sourcePlayer = source.GetRootGameObjects().First(o => o.activeSelf && o.CompareTag("Player"));
            var floorSprite = source.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<SpriteRenderer>())
                .First(r => r.gameObject.layer == LayerMask.NameToLayer("Ground") &&
                    r.sprite != null && r.gameObject.name != "Stage-Background" && r.sprite.name != "OceanFloor_0").sprite;
            var arena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(arena);
            var material = new Material(Shader.Find("Sprites/Default"));
            const string materialPath = "Assets/prefabs/TL2-Gagan/ArenaUnlit.mat";
            var savedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (savedMaterial == null) { AssetDatabase.CreateAsset(material, materialPath); savedMaterial = material; }
            else Object.DestroyImmediate(material);

            var player = Object.Instantiate(sourcePlayer);
            player.name = "Player";
            player.transform.position = new Vector3(-6, 0, 0);
            foreach (var renderer in player.GetComponentsInChildren<SpriteRenderer>()) renderer.sharedMaterial = savedMaterial;
            var health = player.GetComponent<TL6.PlayerCore.PlayerHealthController>();
            if (health == null) player.AddComponent<TL6.PlayerCore.PlayerHealthController>();
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(0.07f, 0.13f, 0.16f);

            CreateSurface("Arena floor", Vector2.zero, new Vector2(20, 14), floorSprite, savedMaterial,
                new Color(0.5f, 0.65f, 0.65f), false);
            CreateSurface("North wall", new Vector2(0, 7), new Vector2(21, 1), floorSprite, savedMaterial, Color.gray, true);
            CreateSurface("South wall", new Vector2(0, -7), new Vector2(21, 1), floorSprite, savedMaterial, Color.gray, true);
            CreateSurface("West wall", new Vector2(-10, 0), new Vector2(1, 14), floorSprite, savedMaterial, Color.gray, true);
            CreateSurface("East wall", new Vector2(10, 0), new Vector2(1, 14), floorSprite, savedMaterial, Color.gray, true);

            var normals = new Vector3[] { new Vector3(3, 3, 0), new Vector3(5, -3, 0), new Vector3(6, 1, 0) };
            var targets = new System.Collections.Generic.List<EnemyHealth>();
            var normalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL3-Shenghao/Enemy.prefab");
            foreach (var position in normals)
            {
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(normalPrefab, arena);
                enemy.transform.position = position;
                enemy.GetComponent<EnemyController>().SetTarget(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.GetComponent<EnemyController>());
                foreach (var renderer in enemy.GetComponentsInChildren<SpriteRenderer>()) renderer.sharedMaterial = savedMaterial;
                targets.Add(enemy.GetComponent<EnemyHealth>());
            }
            var sniper = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SniperPath), arena);
            sniper.transform.position = new Vector3(-3, 4, 0);
            sniper.GetComponent<SniperAttack>().player = player.transform;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sniper.GetComponent<SniperAttack>());
            foreach (var renderer in sniper.GetComponentsInChildren<SpriteRenderer>()) renderer.sharedMaterial = savedMaterial;
            targets.Add(sniper.GetComponent<EnemyHealth>());
            var host = new GameObject("Combat encounter").AddComponent<CombatArenaController>();
            var settings = new SerializedObject(host);
            settings.FindProperty("player").objectReferenceValue = player.transform;
            var enemies = settings.FindProperty("enemies");
            enemies.arraySize = targets.Count;
            for (int i = 0; i < targets.Count; i++) enemies.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(arena, ArenaPath);
            EditorSceneManager.CloseScene(source, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Built playable combat arena with the existing player, normal enemies and sniper.");
        }
        private static void CreateSurface(string name, Vector2 position, Vector2 size, Sprite sprite,
            Material material, Color color, bool wall)
        {
            var obj = new GameObject(name);
            obj.transform.position = position;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = -20;
            obj.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            obj.layer = LayerMask.NameToLayer(wall ? "Wall" : "Ground");
            if (wall) obj.AddComponent<BoxCollider2D>();
        }
    }
}
