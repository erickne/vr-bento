#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace VrBento.EditorTools
{
    /// <summary>
    /// Acrescenta as dependências do Cardboard ao projeto Gradle gerado, sem precisar
    /// versionar cópias dos templates do Unity.
    /// </summary>
    public sealed class AndroidGradlePatch : IPostGenerateGradleAndroidProject
    {
        private const string Marker = "// vrbento-cardboard";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            var gradle = Path.Combine(unityLibraryPath, "build.gradle");
            if (!File.ReadAllText(gradle).Contains(Marker))
                File.AppendAllText(gradle, $@"
{Marker}
dependencies {{
    implementation 'androidx.appcompat:appcompat:1.6.1'
    implementation 'com.google.android.gms:play-services-vision:20.1.3'
    implementation 'com.google.android.material:material:1.12.0'
    implementation 'com.google.protobuf:protobuf-javalite:3.19.4'
}}
");

            var properties = Path.Combine(unityLibraryPath, "..", "gradle.properties");
            var text = File.Exists(properties) ? File.ReadAllText(properties) : string.Empty;
            foreach (var line in new[] { "android.useAndroidX=true", "android.enableJetifier=true" })
                if (!text.Contains(line)) File.AppendAllText(properties, "\n" + line + "\n");
        }
    }
}
#endif
