using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrbitSurvivor.Editor
{
    public static class OrbitSurvivorSceneBuilder
    {
        private const string ArtRoot = "Assets/OrbitSurvivor/Art/";
        private const string ScenePath = "Assets/Scenes/OrbitSurvivor.unity";

        [MenuItem("Tools/Orbit Survivor/Build MVP Scene")]
        public static void Build()
        {
            Sprite mascot = LoadSprite(ArtRoot + "BCSDCharacterClean.png");
            Sprite ring = LoadSprite(ArtRoot + "Ring.png");
            Sprite disc = LoadSprite(ArtRoot + "Disc.png");
            Sprite backdrop = LoadSprite(ArtRoot + "OrbitSurvivorSpace.png");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ArtRoot + "PrototypeSprite.mat");
            if (material == null) throw new InvalidOperationException("Orbit Survivor sprite material is missing.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.018f, 0.07f, 1f);

            SpriteRenderer background = CreateSprite("Space Background", backdrop, material, -100,
                new Color(0.8f, 0.8f, 0.8f, 1f));
            background.transform.position = new Vector3(0f, 0f, 5f);
            float backgroundScale = Mathf.Max(20f / backdrop.bounds.size.y, 11.25f / backdrop.bounds.size.x);
            background.transform.localScale = Vector3.one * backgroundScale * 1.01f;

            SpriteRenderer planet = CreateSprite("BCSD Planet", mascot, material, 2, Color.white);
            planet.transform.localScale = Vector3.one * (1.85f / mascot.bounds.size.x);

            float[] radii = { 2.1f, 3.1f, 4.15f };
            SpriteRenderer[] rings = new SpriteRenderer[radii.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = CreateSprite("Orbit " + (i + 1), ring, material, 0,
                    new Color(0.75f, 0.51f, 1f, i == 1 ? 0.85f : 0.58f));
                rings[i].transform.localScale = Vector3.one * (radii[i] * 2f / ring.bounds.size.x);
            }

            SpriteRenderer marker = CreateSprite("Player", disc, material, 5, Color.white);
            marker.transform.position = new Vector3(0f, -radii[1], 0f);
            marker.transform.localScale = Vector3.one * (0.5f / disc.bounds.size.x);

            GameObject root = new GameObject("Orbit Survivor");
            OrbitSurvivorGame game = root.AddComponent<OrbitSurvivorGame>();
            game.Configure(camera, background, planet, rings, marker, disc, material);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save Orbit Survivor scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Orbit Survivor MVP scene created and set as the build scene.");
        }

        private static Sprite LoadSprite(string path)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) return sprite;
            throw new InvalidOperationException("Orbit Survivor art is missing: " + path);
        }

        private static SpriteRenderer CreateSprite(string name, Sprite sprite, Material material,
            int sortingOrder, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(SpriteRenderer));
            SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.color = color;
            return renderer;
        }
    }
}
