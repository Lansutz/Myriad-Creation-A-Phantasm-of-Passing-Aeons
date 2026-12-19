from pathlib import Path
import json
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "MyriadCreation"
SCRIPTS = PROJECT / "Assets" / "Scripts"
TARGET = SCRIPTS / "Simulation" / "MyriadCreation.Simulation.Persistence"
MANIFEST = json.loads((ROOT / "verifier" / "v1" / "save-world-manifest.json").read_text())
errors = []


def check(condition, message):
    if not condition:
        errors.append(message)


def asmdef(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


check(TARGET.is_dir(), "缺少 Simulation/MyriadCreation.Simulation.Persistence")
check(not (SCRIPTS / "SaveWorld").exists(), "旧 SaveWorld 目录仍存在")
check(not (SCRIPTS / "SaveWorld.meta").exists(), "旧 SaveWorld.meta 仍存在")
check(not (TARGET / "MyriadCreation.Save.World.asmdef").exists(), "Save.World asmdef 仍存在")
check(not (TARGET / "MyriadCreation.Save.World.asmdef.meta").exists(), "Save.World asmdef.meta 仍存在")
check(Path(str(TARGET) + ".meta").is_file(), "迁移后的目录缺少 .meta")
if Path(str(TARGET) + ".meta").is_file():
    text = Path(str(TARGET) + ".meta").read_text()
    check(MANIFEST["folderGuid"] in text, "目录 GUID 未保留")

for entry in MANIFEST["files"]:
    source = TARGET / entry["file"]
    meta = Path(str(source) + ".meta")
    check(source.is_file(), "缺少迁移文件 " + entry["file"])
    check(meta.is_file(), "缺少迁移 meta " + entry["file"])
    if source.is_file():
        text = source.read_text(encoding="utf-8-sig")
        check("namespace MyriadCreation.Infrastructure.Save" in text,
              "命名空间发生意外变化 " + entry["file"])
        check(text.count("{") == text.count("}"), "大括号不平衡 " + entry["file"])
    if meta.is_file():
        match = re.search(r"^guid:\s*([0-9a-f]{32})$", meta.read_text(), re.M)
        check(match and match.group(1) == entry["guid"], "GUID 未保留 " + entry["file"])

asmdefs = list((PROJECT / "Assets").rglob("*.asmdef"))
parsed = {}
for path in asmdefs:
    try:
        data = asmdef(path)
        parsed[data["name"]] = (path, data.get("references", []))
    except Exception as exc:
        errors.append(f"asmdef JSON 无效 {path}: {exc}")

check("MyriadCreation.Save.World" not in parsed, "Save.World 程序集仍被定义")
for name, (path, references) in parsed.items():
    check("MyriadCreation.Save.World" not in references,
          f"仍存在 Save.World 引用 {path}")

for required in ["MyriadCreation.App", "MyriadCreation.Editor", "MyriadCreation.Tests",
                 "MyriadCreation.Tests.PlayMode"]:
    check(required in parsed, "缺少程序集 " + required)
    if required in parsed and "MyriadCreation.Simulation" not in parsed[required][1]:
        errors.append("缺少 Simulation 引用 " + required)

if "MyriadCreation.Save.Runtime" in parsed:
    check(parsed["MyriadCreation.Save.Runtime"][1] ==
          ["MyriadCreation.Core", "MyriadCreation.Save.Contracts"],
          "Save.Runtime 不再只依赖 Core + Save.Contracts")
else:
    errors.append("缺少 Save.Runtime")

if "MyriadCreation.World" in parsed:
    check("MyriadCreation.Simulation" not in parsed["MyriadCreation.World"][1],
          "World 不得反向依赖 Simulation")
else:
    errors.append("缺少 World")
if "MyriadCreation.Core" in parsed:
    check(not parsed["MyriadCreation.Core"][1], "Core 必须保持零项目程序集引用")
else:
    errors.append("缺少 Core")
if "MyriadCreation.UI" in parsed:
    check("MyriadCreation.Simulation" not in parsed["MyriadCreation.UI"][1],
          "UI 不得直接依赖 Simulation")
else:
    errors.append("缺少 UI")

seen = {}
for meta in (PROJECT / "Assets").rglob("*.meta"):
    match = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$",
                      meta.read_text(encoding="utf-8", errors="replace"), re.M)
    if not match:
        continue
    guid = match.group(1).lower()
    if guid in seen:
        errors.append(f"GUID 重复 {guid}: {seen[guid]} / {meta}")
    seen[guid] = meta

if errors:
    print("A2_VERIFY_FAIL")
    for error in errors:
        print(" - " + error)
    sys.exit(1)

print(f"A2_VERIFY_OK files={len(MANIFEST['files'])} asmdefs={len(asmdefs)} guids={len(seen)}")
print("A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts")
