#!/bin/bash
# Gera o zip para o Nexus/Vortex: WardensLogistics/... (DLL, ícones, licença) na raiz do zip.
# O Vortex instala mods do Planet Crafter direto em BepInEx\plugins, e quem instala à mão
# extrai em BepInEx\plugins: por isso o zip NÃO pode começar com BepInEx/plugins/.
# Compila antes, confere que a DLL é desta versão e roda os testes; qualquer falha para tudo.
set -e
cd "$(dirname "$0")"
VERSION=$(grep -oP 'Version = "\K[^"]+' src/Plugin.cs)

./build.sh
# A versão fica gravada na DLL como texto UTF-16 (constante do C#).
python3 - "$VERSION" <<'PY'
import sys
v = sys.argv[1]
data = open("bin/WardensLogistics.dll", "rb").read()
if v.encode("utf-16-le") not in data:
    sys.exit(f"ERRO: a DLL compilada nao contem a versao {v}")
print(f"DLL confere: versao {v}")
PY
# TESTS_ARGS: opções extras (ex.: --source pasta-local quando não há acesso ao NuGet).
if command -v dotnet >/dev/null; then dotnet run --project tests $TESTS_ARGS; fi

STAGE=$(mktemp -d)
DEST="$STAGE/WardensLogistics"
mkdir -p "$DEST/icons" dist
cp bin/WardensLogistics.dll LICENSE "$DEST/"
cp icons/* "$DEST/icons/"
(cd "$STAGE" && python3 -c "
import zipfile,os,sys
z=zipfile.ZipFile(sys.argv[1],'w',zipfile.ZIP_DEFLATED)
for r,d,f in os.walk('WardensLogistics'):
    for x in f: z.write(os.path.join(r,x))
" "$OLDPWD/dist/WardensLogistics-$VERSION.zip")
echo "OK -> dist/WardensLogistics-$VERSION.zip"
