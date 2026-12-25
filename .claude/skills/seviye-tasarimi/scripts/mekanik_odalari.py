"""Hangi mekanik prefab'ı hangi odada var? Kullanım (repo içinden): python mekanik_odalari.py [ad parçası]
Yalnız doğrudan prefab bağlantısını görür; iç içe prefab'dan gelen kullanım çıkmaz (ör. saatler, takas bloğu)."""
import re, sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")
root = next((b for b in [Path.cwd(), *Path(__file__).resolve().parents] if (b / "Assets/Prefab/New/Room").exists()), None)
if root is None:
    sys.exit("Assets/Prefab/New/Room bulunamadı")
base, want = root / "Assets/Prefab/New", (sys.argv[1].lower() if len(sys.argv) > 1 else "")
rooms = {p.stem.replace("RoomNew-", "").replace(" Variant", ""): set(re.findall(r"guid: ([0-9a-f]{32})", p.read_text(encoding="utf-8")))
         for p in (base / "Room").glob("RoomNew-*.prefab")}
order = lambda n: (int(re.match(r"\d+", n)[0]) if n[0].isdigit() else 999, n)
for folder in ("Node", "Platforms", "Death", "Collectable", "Clock", "Clockwork", "Door", "Gravity"):
    for p in sorted((base / folder).rglob("*.prefab")):
        if want not in p.stem.lower():
            continue
        guid = re.search(r"guid: (\w+)", Path(f"{p}.meta").read_text(encoding="utf-8"))[1]
        print(f"{folder}/{p.stem}: {', '.join(sorted((r for r, g in rooms.items() if guid in g), key=order)) or 'doğrudan kullanan oda yok'}")
