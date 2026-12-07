using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Greyvine.EditorTools
{
    /// <summary>
    /// Menu « Greyvine » dans la barre de Unity :
    /// crée la scène prête à jouer en un clic, et règle le projet en mobile portrait.
    /// </summary>
    public static class GreyvineSetup
    {
        const string Root = "Assets/Greyvine";
        const string ScenePath = Root + "/Scenes/Greyvine.unity";
        const string MaterialPath = Root + "/Materials/LowPolyLit.mat";

        [MenuItem("Greyvine/1. Créer la scène de jeu")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateSceneCore();
            EditorUtility.DisplayDialog("Greyvine",
                "Scène créée : " + ScenePath +
                "\n\nMets la vue Game en résolution portrait (ex. 1080x1920) puis appuie sur Play." +
                "\nDans l'éditeur : clic gauche pour choisir le personnage, puis clic/glisser pour bouger (ou ZQSD / flèches). Échap ou P pour la pause.", "OK");
        }

        /// <summary>Crée et enregistre la scène, sans aucune fenêtre (utilisable en ligne de commande).</summary>
        static void CreateSceneCore()
        {
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Materials");
            Material mat = GetOrCreateMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                Object.DestroyImmediate(light.gameObject);

            var cam = Camera.main;
            if (cam)
            {
                cam.orthographic = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.Sky;
            }

            var game = new GameObject("Game");
            var gm = game.AddComponent<GameManager>();
            gm.litMaterial = mat;

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        const string ApkPath = "Builds/Android/Greyvine.apk";

        [MenuItem("Greyvine/4. Créer l'APK Android")]
        public static void BuildAndroidMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!System.IO.File.Exists(ScenePath)) CreateSceneCore();
            bool ok = BuildAndroid();
            if (ok) EditorUtility.RevealInFinder(ApkPath);
            EditorUtility.DisplayDialog("Greyvine", ok
                ? "APK créé : " + ApkPath + "\nCopie-le sur ton téléphone et installe-le (autorise les sources inconnues)."
                : "Le build Android a échoué. Regarde la Console.\nSi Unity dit qu'Android n'est pas installé, ajoute le module « Android Build Support » dans Unity Hub.", "OK");
        }

        /// <summary>
        /// Build en ligne de commande, sans fenêtre :
        /// Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod Greyvine.EditorTools.GreyvineSetup.BuildAndroidBatch -logFile build.log
        /// </summary>
        public static void BuildAndroidBatch()
        {
            CreateSceneCore();
            bool ok = BuildAndroid();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool BuildAndroid()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.productName = "Greyvine";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.okapi14.greyvine");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            System.IO.Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            Debug.Log("Greyvine : build Android " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " Mo)");
            return report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }

        [MenuItem("Greyvine/2. Régler le projet en mobile portrait")]
        public static void SetPortrait()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorUtility.DisplayDialog("Greyvine",
                "Orientation par défaut : Portrait.\nPense à passer la plateforme sur Android ou iOS dans Build Profiles.", "OK");
        }

        [MenuItem("Greyvine/3. Créer le .exe Windows")]
        public static void BuildWindows()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Greyvine",
                    "La scène n'existe pas encore. Utilise d'abord « 1. Créer la scène de jeu ».", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Fenêtre verticale façon téléphone sur PC.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;

            string exePath = "Builds/Windows/Greyvine.exe";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(exePath);
                EditorUtility.DisplayDialog("Greyvine",
                    "C'est prêt ! Le jeu est dans le dossier Builds/Windows de ton projet.\n" +
                    "Double-clique sur Greyvine.exe pour jouer.\n" +
                    "Garde tout le dossier ensemble : le .exe a besoin des fichiers à côté.", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Greyvine",
                    "Le build a échoué. Regarde la Console pour voir l'erreur.\n" +
                    "Si Unity dit que Windows n'est pas installé, ajoute le module « Windows Build Support » dans Unity Hub.", "OK");
            }
        }

        [MenuItem("Greyvine/5. Remettre la progression à zéro")]
        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey("tlr_level");
            PlayerPrefs.DeleteKey("tlr_best");
            PlayerPrefs.Save();
            Debug.Log("Greyvine : progression et record remis à zéro.");
        }

        static Material GetOrCreateMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat) return mat;

            // Matériau de base des modèles low-poly : URP Lit, peu brillant. Le jeu le clone pour chaque couleur.
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, MaterialPath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
