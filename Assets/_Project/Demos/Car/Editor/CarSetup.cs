using System.Collections.Generic;
using CardboardXR.Demos;
using CardboardXR.Demos.Car;
using UnityEditor;
using UnityEngine;

namespace ProjectBootstrap
{
    // Car: turns Models/car.fbx into a prefab (scaled to a real car, bottom on the floor), and the demo.
    class CarSetup : DemoSetup
    {
        // How long the car is, in meters. Change this number to make it bigger or smaller.
        const float k_CarLength = 4.5f;

        public override string Name => "Car";

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "car",
            Title = "Car",
            Description = "Look at the floor and pinch to put a real size car in your room.",
            Tagline = "A real size car in your room",
            Icon = "apps",
            Tint = new Color(0.85f, 0.15f, 0.15f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            var modelPath = $"{folder}/Models/car.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            GameObject prefab = null;
            if (model == null)
                Debug.LogError($"[Car] No model found at {modelPath}");
            else
                prefab = MakeCarPrefab(model, folder);

            var demo = new GameObject("Car Demo").AddComponent<CarDemo>();
            var serializedDemo = new SerializedObject(demo);
            serializedDemo.FindProperty("m_CarPrefab").objectReferenceValue = prefab;
            serializedDemo.ApplyModifiedPropertiesWithoutUndo();

            // What the demo shows in VR, which passthrough hides: a dark floor grid.
            var environment = DemoAssets.Environment();
            var grid = StereoBuilder.SaveAsset(DemoAssets.CreateGridTexture(), $"{folder}/Grid.asset");
            const float floorSize = 30f;
            DemoAssets.Floor(environment.transform,
                             StereoBuilder.CreateMaterial("Car Floor", DemoAssets.Unlit, Color.white, grid, floorSize / 0.5f, folder), floorSize);
        }

        // The prefab: an empty "Car" at the floor, with the model inside, scaled and moved so the car
        // is centered and its wheels touch the floor.
        static GameObject MakeCarPrefab(GameObject model, string folder)
        {
            var root = new GameObject("Car");
            var car = Object.Instantiate(model, root.transform);
            car.name = "Car Model";
            car.transform.localPosition = Vector3.zero;
            car.transform.localRotation = Quaternion.identity;
            car.transform.localScale = Vector3.one;

            var renderers = car.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogError("[Car] The model has no renderers");
                Object.DestroyImmediate(root);
                return null;
            }

            // The model's own materials may be pink in this project, so each one is rebuilt with the
            // project's unlit shader, keeping its color and its main texture.
            var made = new Dictionary<Material, Material>();
            foreach (var renderer in renderers)
            {
                var old = renderer.sharedMaterials;
                var fresh = new Material[old.Length];
                for (var i = 0; i < old.Length; i++)
                {
                    var source = old[i];
                    if (source == null)
                        continue;
                    if (!made.TryGetValue(source, out var copy))
                    {
                        var color = Color.white;
                        if (source.HasProperty("_BaseColor"))
                            color = source.GetColor("_BaseColor");
                        else if (source.HasProperty("_Color"))
                            color = source.GetColor("_Color");
                        color.a = 1f;
                        var texture = source.mainTexture as Texture2D;
                        copy = StereoBuilder.CreateMaterial($"Car Material {made.Count}", DemoAssets.Unlit, color, texture, 1f, folder);
                        made[source] = copy;
                    }
                    fresh[i] = copy;
                }
                renderer.sharedMaterials = fresh;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            var length = Mathf.Max(bounds.size.x, bounds.size.z);
            var scale = length > 1e-4f ? k_CarLength / length : 1f;
            car.transform.localScale = Vector3.one * scale;
            car.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);

            var triangles = 0;
            foreach (var filter in car.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                for (var i = 0; i < mesh.subMeshCount; i++)
                    triangles += (int)(mesh.GetIndexCount(i) / 3);
            }
            Debug.Log($"[Car] Model size {bounds.size}, scale {scale:F3}, {renderers.Length} renderers, " +
            $"{made.Count} materials, {triangles} triangles");

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/Car.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
