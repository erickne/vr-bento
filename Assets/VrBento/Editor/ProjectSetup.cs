using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace VrBento.EditorTools
{
    /// <summary>
    /// Aplica todas as configurações do Cardboard. Menu VrBento > Configurar projeto,
    /// ou -executeMethod VrBento.EditorTools.ProjectSetup.Configure.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        /// <summary>Ícone do app (1024, sem alfa): vira o ícone padrão; o Unity reduz para todos os tamanhos do iOS e do Android.</summary>
        public const string IconPath = "Assets/Bento/Branding/icon-1024.png";
        /// <summary>Tela de abertura do iOS: iPad (4:3) e iPhone em paisagem (recorte largo da mesma cena).</summary>
        public const string SplashIpadPath = "Assets/Bento/Branding/splash-2732x2048.png";
        public const string SplashPhonePath = "Assets/Bento/Branding/splash-iphone-2048x946.png";
        private static readonly Color SplashBackground = new Color(0.55f, 0.78f, 0.88f, 1f);   // céu da cena, para as bordas não destoarem
        private const string BundleId = "br.com.erickne.vrbento";
        private const string XrSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        private const string CardboardLoader = "Google.XR.Cardboard.XRLoader";

        /// <summary>Tela de lançamento do iOS: um storyboard só com cor lisa (sem imagem nem faixas).</summary>
        public const string LaunchStoryboardPath = "Assets/Bento/Branding/LaunchScreen.storyboard";

        // Sem tela da Unity e sem imagem de abertura: o iOS pede uma tela de lançamento, então fica uma cor lisa em tela cheia (iPad e iPhone).
        private static void ConfigureLaunchScreen()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            if (!File.Exists(LaunchStoryboardPath)) return;
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.CustomStoryboard);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.CustomStoryboard);
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            foreach (var key in new[] { "iOSLaunchScreenCustomStoryboardPath", "iOSLaunchScreeniPadCustomStoryboardPath" })
            {
                var property = settings.FindProperty(key);
                if (property != null) property.stringValue = LaunchStoryboardPath;
            }
            foreach (var key in new[] { "iOSLaunchScreenBackgroundColor", "iOSLaunchScreeniPadBackgroundColor" })
            {
                var property = settings.FindProperty(key);
                if (property != null) property.colorValue = SplashBackground;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("VrBento/Configurar projeto")]
        public static void Configure()
        {
            CreateScene();
            PlayerSettings.productName = "VR Bento";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            ConfigureLaunchScreen();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.cameraUsageDescription = "A câmera é usada só para ler o QR code do óculos.";
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.deferSystemGesturesMode =
                UnityEngine.iOS.SystemGestureDeferMode.TopEdge |
                UnityEngine.iOS.SystemGestureDeferMode.LeftEdge |
                UnityEngine.iOS.SystemGestureDeferMode.RightEdge;

            EnableInputSystem();
            EnableCardboard(BuildTargetGroup.Android);
            EnableCardboard(BuildTargetGroup.iOS);
            AssetDatabase.SaveAssets();
            Debug.Log("VrBento: projeto configurado. Reinicie o editor se ele pedir.");
        }

        private static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Liga o Input System novo (o Unity não expõe isso na API pública).</summary>
        private static void EnableInputSystem()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler = settings.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue == 1) return;
            handler.intValue = 1;
            settings.ApplyModifiedProperties();
            Debug.LogWarning("VrBento: Input System ativado. Reinicie o editor antes de continuar.");
        }

        private static void EnableCardboard(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(XrSettingsPath));
                all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(all, XrSettingsPath);
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
            }
            if (!all.HasSettingsForBuildTarget(group)) all.CreateDefaultSettingsForBuildTarget(group);
            if (!all.HasManagerSettingsForBuildTarget(group)) all.CreateDefaultManagerSettingsForBuildTarget(group);

            var manager = all.SettingsForBuildTarget(group).AssignedSettings;
            if (!XRPackageMetadataStore.AssignLoader(manager, CardboardLoader, group))
                Debug.LogError($"VrBento: não consegui ativar o Cardboard para {group}.");
            KeepXrOffAtBoot(all, group);
        }

        /// <summary>
        /// O óculos nunca sobe sozinho: o XR não inicia na abertura do app (a tela abria dividida e só se corrigia
        /// um segundo depois). Quem liga é <c>GogglesDisplay.Set(true)</c>, quando a criança aperta o botão do óculos.
        /// Chamado por Configure (toda compilação passa por ele) e pelo teste Som120.
        /// </summary>
        public static void KeepXrOffAtBoot(XRGeneralSettingsPerBuildTarget all, BuildTargetGroup group)
        {
            var general = all.SettingsForBuildTarget(group);
            if (general == null) return;
            var changed = general.InitManagerOnStart;
            general.InitManagerOnStart = false;
            var manager = general.AssignedSettings;
            if (manager != null)
            {
                changed |= manager.automaticLoading || manager.automaticRunning;
                manager.automaticLoading = false;
                manager.automaticRunning = false;
                EditorUtility.SetDirty(manager);
            }
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(all);
            if (changed) Debug.Log($"VrBento: XR desligado na abertura para {group}.");
        }

        /// <summary>Verdadeiro se o XR de {group} está configurado para NÃO iniciar na abertura (usado pelo teste).</summary>
        public static bool XrOffAtBoot(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all)) return true;
            var general = all.SettingsForBuildTarget(group);
            if (general == null) return true;
            var manager = general.AssignedSettings;
            return !general.InitManagerOnStart && (manager == null || (!manager.automaticLoading && !manager.automaticRunning));
        }
    }

    /// <summary>Antes de qualquer compilação do app: garante que o XR não inicia na abertura (mesmo sem rodar Configure).</summary>
    public class XrBootGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all)) return;
            foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.iOS })
                if (all.HasSettingsForBuildTarget(group)) ProjectSetup.KeepXrOffAtBoot(all, group);
            AssetDatabase.SaveAssets();
        }
    }
}
