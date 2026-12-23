#!/bin/bash
# Compila todos os assemblies do jogo em segundos, sem abrir o Unity.
# Uso: tools/check.sh   (de qualquer worktree). Saída "CHECK OK" ou os erros do compilador.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MAIN="$(git -C "$ROOT" worktree list --porcelain | head -1 | sed 's/^worktree //')"
U="/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/Resources/Scripting"
LIB="$MAIN/Library/ScriptAssemblies"
OUT="$ROOT/tools/.out"; mkdir -p "$OUT"
NUNIT="$(ls "$MAIN"/Library/PackageCache/com.unity.ext.nunit@*/net40/unity-custom/nunit.framework.dll | head -1)"

BASE=()
for f in "$U"/NetStandard/ref/2.1.0/netstandard.dll "$U"/NetStandard/compat/2.1.0/shims/netfx/*.dll "$U"/Managed/UnityEngine/*.dll; do BASE+=("-r:$f"); done
for n in Unity.InputSystem Unity.XR.Management Google.XR.Cardboard UnityEngine.UI UnityEngine.SpatialTracking; do BASE+=("-r:$LIB/$n.dll"); done

FAILED=0
build() { # nome, pasta, defines, refs extras...
  local name="$1" dir="$2" defines="$3"; shift 3
  local files=(); while IFS= read -r f; do files+=("$f"); done < <(find "$ROOT/$dir" -name '*.cs')
  : > "$OUT/$name.dll.tmp"; mv "$OUT/$name.dll.tmp" "$OUT/$name.stamp"
  [ ${#files[@]} -eq 0 ] && return
  "$U/NetCoreRuntime/dotnet" "$U/DotNetSdkRoslyn/csc.dll" -nologo -target:library -langversion:9.0 -nostdlib+ \
    -nowarn:CS1701,CS1702,CS0649 -define:"$defines" -out:"$OUT/$name.dll" "${BASE[@]}" "$@" "${files[@]}" \
    | sed "s|$ROOT/||" | grep -E "error" && FAILED=1
}
ref() { [ -f "$OUT/$1.dll" ] && echo "-r:$OUT/$1.dll"; }
runtime() { # defines
  build Bento.Core Assets/Bento/Core "$1"
  build Bento.Mechanics Assets/Bento/Mechanics "$1" $(ref Bento.Core)
  build Bento.App Assets/Bento/App "$1" $(ref Bento.Core) $(ref Bento.Mechanics)
}

# Duas passadas: como no aparelho (sem UNITY_EDITOR) e como no editor, que é a usada pelos testes.
runtime "UNITY_IOS"
runtime "UNITY_EDITOR;UNITY_INCLUDE_TESTS"
TESTREFS=($(ref Bento.Core) $(ref Bento.Mechanics) $(ref Bento.App) "-r:$NUNIT" "-r:$LIB/UnityEngine.TestRunner.dll")
build Bento.Tests.EditMode Assets/Bento/Tests/EditMode "UNITY_EDITOR;UNITY_INCLUDE_TESTS" "${TESTREFS[@]}" "-r:$LIB/UnityEditor.TestRunner.dll" "-r:$U/Managed/UnityEditor.dll"
build Bento.Tests.PlayMode Assets/Bento/Tests/PlayMode "UNITY_EDITOR;UNITY_INCLUDE_TESTS" "${TESTREFS[@]}"

# Regra das camadas: o motor não pode citar mecânicas nem o app.
if grep -rnE "Bento\.(Mechanics|App)" "$ROOT/Assets/Bento/Core" --include='*.cs'; then echo "ERRO: Core citando Mechanics/App"; FAILED=1; fi
if grep -rnE "Bento\.App" "$ROOT/Assets/Bento/Mechanics" --include='*.cs'; then echo "ERRO: Mechanics citando App"; FAILED=1; fi

[ $FAILED -eq 0 ] && echo "CHECK OK" || { echo "CHECK FALHOU"; exit 1; }
