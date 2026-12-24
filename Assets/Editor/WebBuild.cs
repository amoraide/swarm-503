using System;
using System.IO;
using DesignSystem;
using Swarm.Game;
using Swarm.Simulation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.WebGL;
using UnityEngine;

namespace Swarm.Editor
{
    /// <summary>Command-line entry points. Run them through scripts/unity.sh.</summary>
    public static class WebBuild
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ShaderPath = "Assets/Art/Flat.shader";
        private const string MaterialPath = "Assets/Art/Flat.mat";
        private const string OutputFolder = "Build";

        /// <summary>Quick build for development.</summary>
        public static void Fast() => RunAndExit(() => Build("fast", WasmCodeOptimization.BuildTimes));

        /// <summary>Slow build with the smallest download.</summary>
        public static void Release() => RunAndExit(() => Build("release", WasmCodeOptimization.DiskSizeLTO));

        /// <summary>Recreates the scene and material. Only needed when their setup changes.</summary>
        public static void Scene() => RunAndExit(CreateScene);

        /// <summary>Renders every theme and colour to PNG files without a browser. Text is not included.</summary>
        public static void Preview() => RunAndExit(() =>
        {
            for (ThemeChoice theme = ThemeChoice.Light; theme <= ThemeChoice.Dark; theme++)
            {
                for (ColorChoice color = ColorChoice.Magenta; color <= ColorChoice.Orange; color++)
                {
                    RenderPreview(Look.With(theme, color), $"preview-{theme}-{color}.png".ToLowerInvariant());
                }
            }
        });

        /// <summary>Renders weapon forms at each tier and the special bugs, to check how they look.</summary>
        public static void PreviewForms() => RunAndExit(() =>
        {
            Look light = Look.With(ThemeChoice.Light, ColorChoice.Magenta);
            Look dark = Look.With(ThemeChoice.Dark, ColorChoice.Magenta);
            for (int pick = 0; pick < Upgrades.MaxOffers; pick++)
            {
                RenderForms(light, pick, level: 6, $"forms-{pick}-tier2.png");
                RenderForms(light, pick, level: 10, $"forms-{pick}-tier3.png");
                RenderForms(dark, pick, level: 14, $"forms-{pick}-tier4.png");
            }
        });

        // Batch mode reports success unless told otherwise, so always exit with a real code.
        private static void RunAndExit(Action action)
        {
            try
            {
                action();
                Console.WriteLine("[WebBuild] done");
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Console.WriteLine($"[WebBuild] FAILED {error}");
                EditorApplication.Exit(1);
            }
        }

        private static void Build(string name, WasmCodeOptimization optimization)
        {
            PlayerSettings.companyName = "Swarm503";
            PlayerSettings.productName = "Swarm 503";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.WebGL.template = "PROJECT:Swarm";
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            // GitHub Pages cannot send the headers Unity's compressed files need.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            UserBuildSettings.codeOptimization = optimization;

            BuildSummary summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(OutputFolder, name),
                target = BuildTarget.WebGL,
            }).summary;
            Console.WriteLine($"[WebBuild] {summary.result}, {summary.totalSize} bytes, {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"{summary.totalErrors} errors");
            }
        }

        private static void CreateScene()
        {
            // Referenced from the scene, or the build would leave the shader out.
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            var runner = new GameObject("Game").AddComponent<GameRunner>();
            runner.GetComponent<MeshRenderer>().sharedMaterial = material;
            var fields = new SerializedObject(runner);
            fields.FindProperty("view").objectReferenceValue = camera;
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void RenderPreview(Look look, string fileName)
        {
            const int width = 590;
            const int height = 1278;
            EditorSceneManager.OpenScene(ScenePath);
            var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            runner.Setup(camera, look, stressCount: 300, seed: 5);
            runner.FitView(width, height);
            runner.Advance(4f, new Vector2(0.4f, 0.2f));
            runner.Draw();

            SaveView(camera, width, height, fileName);
        }

        // Every weapon takes the form with this number, or its last one.
        private static void RenderForms(Look look, int pick, int level, string fileName)
        {
            const int size = 900;
            const float halfView = 7f;
            EditorSceneManager.OpenScene(ScenePath);
            var runner = UnityEngine.Object.FindAnyObjectByType<GameRunner>();
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var world = new World((uint)pick + 3);
            for (int weapon = 0; weapon < Upgrades.WeaponCount; weapon++)
            {
                ReadOnlySpan<WeaponForm> forms = WeaponForms.For((UpgradeKind)weapon);
                world.Upgrades.SetForm((UpgradeKind)weapon, forms[Math.Min(pick, forms.Length - 1)], level);
            }

            // Long enough for the warning of the first boss, which then stays on screen.
            world.Step(73f, 0f, 0f);
            int first = world.Count;
            for (EnemyKind kind = EnemyKind.Fast; kind < EnemyKind.Boss; kind++)
            {
                float angle = (int)kind * 2f * Mathf.PI / (int)EnemyKind.Boss;
                world.Spawn(kind, 5.5f * Mathf.Cos(angle), 5.5f * Mathf.Sin(angle));
                world.EnemyHealth[first + (int)kind] = world.EnemyMaxHealth[first + (int)kind] = 1e6f;
            }

            for (int step = 0; step < 290; step++)
            {
                world.Step(1f / 60f, 0f, 0f, spawn: false);
            }

            // Stop while a lightning shows, because it is only drawn for a moment.
            for (int step = 0; step < 60 && world.Arsenal.LightningSecondsLeft <= 0f; step++)
            {
                world.Step(1f / 60f, 0f, 0f, spawn: false);
            }

            // One boss in view, and one outside it to show its marker.
            world.Spawn(EnemyKind.Boss, 3f, 5f);
            world.Spawn(EnemyKind.Boss, -10f, 3f);

            var palette = new Palette(look);
            var renderer = new WorldRenderer();
            renderer.Apply(palette, look.LessMotion);
            runner.GetComponent<MeshFilter>().sharedMesh = renderer.Mesh;
            renderer.Draw(world, 1f, new Vector2(halfView, halfView), null);
            camera.backgroundColor = palette.Paper;
            camera.orthographicSize = halfView;
            SaveView(camera, size, size, fileName);
        }

        private static void SaveView(Camera camera, int width, int height, string fileName)
        {
            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, mipChain: false);
            image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            Directory.CreateDirectory(OutputFolder);
            File.WriteAllBytes(Path.Combine(OutputFolder, fileName), image.EncodeToPNG());
        }
    }
}
