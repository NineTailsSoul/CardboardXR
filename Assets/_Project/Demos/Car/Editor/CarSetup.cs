using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CardboardXR.Demos;
using CardboardXR.Demos.Car;
using UnityEditor;
using UnityEngine;

namespace ProjectBootstrap
{
    // Car: turns Models/car.obj into a prefab (scaled to a real car, wheels on the floor), and the demo.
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
            var modelPath = $"{folder}/Models/car.obj";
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
            foreach (var part in car.GetComponentsInChildren<Transform>(true))
                part.gameObject.SetActive(true);

            var renderers = car.GetComponentsInChildren<Renderer>(true);
            Debug.Log($"[Car] Imported model: {car.GetComponentsInChildren<Transform>(true).Length} objects, " +
            $"{car.GetComponentsInChildren<MeshFilter>(true).Length} mesh filters, {renderers.Length} renderers");
            if (renderers.Length == 0)
            {
                Debug.LogError("[Car] The model has no renderers");
                Object.DestroyImmediate(root);
                return null;
            }

            // Colors and pictures come from car.mtl, read here as text, by material name.
            var mtl = ReadMtl($"{folder}/Models/car.mtl");
            Debug.Log($"[Car] car.mtl has {mtl.Count} materials");

            var made = new Dictionary<Material, Material>();
            foreach (var renderer in renderers)
            {
                renderer.enabled = true;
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
                        Texture2D texture = null;
                        if (mtl.TryGetValue(source.name, out var entry))
                        {
                            color = entry.color;
                            if (!string.IsNullOrEmpty(entry.texture))
                                texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Models/{entry.texture}");
                            if (texture != null)
                                color = Color.white;
                            Debug.Log($"[Car] Material {source.name}: color {color}, picture {(texture != null ? entry.texture : "none")}");
                        }
                        else
                        {
                            Debug.LogWarning($"[Car] Material {source.name} is not in car.mtl; using white");
                        }
                        copy = StereoBuilder.CreateMaterial($"Car {source.name}", DemoAssets.Unlit, color, texture, 1f, folder);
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
            foreach (var filter in car.GetComponentsInChildren<MeshFilter>(true))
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

        // Reads newmtl, Kd and map_Kd lines. The Kd values in the file are linear, so they are turned
        // into the values Unity's color fields expect.
        static Dictionary<string, (Color color, string texture)> ReadMtl(string assetPath)
        {
            var result = new Dictionary<string, (Color color, string texture)>();
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[Car] No material file at {assetPath}");
                return result;
            }
            string name = null;
            var color = Color.white;
            string texture = null;
            foreach (var raw in File.ReadAllLines(assetPath))
            {
                var line = raw.Trim();
                if (line.StartsWith("newmtl "))
                {
                    if (name != null)
                        result[name] = (color, texture);
                    name = line.Substring(7).Trim();
                    color = Color.white;
                    texture = null;
                }
                else if (line.StartsWith("Kd "))
                {
                    var p = line.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 4)
                    {
                        var linear = new Color(float.Parse(p[1], CultureInfo.InvariantCulture),
                                               float.Parse(p[2], CultureInfo.InvariantCulture), float.Parse(p[3], CultureInfo.InvariantCulture), 1f);
                        color = linear.gamma;
                        color.a = 1f;
                    }
                }
                else if (line.StartsWith("map_Kd "))
                {
                    texture = Path.GetFileName(line.Substring(7).Trim());
                }
            }
            if (name != null)
                result[name] = (color, texture);
            return result;
        }
    }
}
