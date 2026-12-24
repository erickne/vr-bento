#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace VrBento.EditorTools
{
    /// <summary>
    /// Depois do build de iOS, escreve no Info.plist o motivo do acesso à rede local (jogar a dois).
    /// Sem ele o iOS 14+ não deixa o jogo procurar nem receber o outro aparelho na rede de casa.
    /// </summary>
    public static class IosLocalNetworkPatch
    {
        private const string Key = "NSLocalNetworkUsageDescription";
        private const string Reason = "Para jogar a dois com outro aparelho da sua casa.";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString(Key, Reason);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
