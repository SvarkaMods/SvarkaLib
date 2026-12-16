import os
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CSPROJ = ROOT / "Source" / "SvarkaLib.csproj"
DOTNET = r"C:\Program Files\dotnet\dotnet.exe"

def check_xml():
    print("--- Проверка XML ---")
    ok = True
    for f in ROOT.rglob("*.xml"):
        try:
            ET.parse(f)
            print(f"[OK] {f.relative_to(ROOT)}")
        except ET.ParseError as e:
            print(f"[ОШИБКА] {f.relative_to(ROOT)}: {e}")
            ok = False
    return ok

def build():
    print("\n--- Сборка SvarkaLib.dll (.NET 10) ---")
    exe = DOTNET if os.path.exists(DOTNET) else "dotnet"
    res = subprocess.run([exe, "build", str(CSPROJ), "-c", "Release"], cwd=CSPROJ.parent)
    if res.returncode == 0:
        print("\n[ГОТОВО] SvarkaLib.dll успешно собрана в 1.7/Assemblies/!")
    else:
        print("\n[СБОЙ] Проверь ошибки компиляции выше.")

if __name__ == "__main__":
    if check_xml():
        build()
