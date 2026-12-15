"""Flags base-game texts the mod overrides that changed since the override was written.

The mod's localization replaces base-game keys with the same name (e.g. relic descriptions rewritten to read
upgrade vars). A game update that rewords one of those keys is otherwise invisible: the mod keeps showing its old copy.
This compares the current base text against the snapshot in loc_overrides_base.json.

Usage (base_dir is the base game's extracted localization/eng folder):
    python tools/check_loc_overrides.py <base_dir>            report changes
    python tools/check_loc_overrides.py <base_dir> --update   accept them (after updating the overrides)
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MOD_DIR = ROOT / "Discombobulator" / "localization" / "eng"
SNAPSHOT = Path(__file__).resolve().parent / "loc_overrides_base.json"


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def current_base(base_dir):
    result = {}
    for mod_file in sorted(MOD_DIR.glob("*.json")):
        base_file = base_dir / mod_file.name
        if not base_file.exists():
            continue
        base = load(base_file)
        for key in load(mod_file):
            if key in base:
                result[f"{mod_file.stem}/{key}"] = base[key]
    return result


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if len(args) != 1:
        sys.exit(__doc__)
    base_dir = Path(args[0])
    if not base_dir.is_dir():
        sys.exit(f"Not a folder: {base_dir}")

    current = current_base(base_dir)
    if "--update" in sys.argv:
        SNAPSHOT.write_text(json.dumps(current, indent=2, ensure_ascii=False, sort_keys=True) + "\n", encoding="utf-8")
        print(f"Saved {len(current)} overridden base texts to {SNAPSHOT.name}.")
        return

    snapshot = load(SNAPSHOT) if SNAPSHOT.exists() else {}
    problems = 0
    for key in sorted(current.keys() | snapshot.keys()):
        if key not in snapshot:
            print(f"NEW      {key}: not in the snapshot yet")
        elif key not in current:
            print(f"REMOVED  {key}: the base game no longer has this key")
        elif current[key] != snapshot[key]:
            print(f"CHANGED  {key}\n    was: {snapshot[key]}\n    now: {current[key]}")
        else:
            continue
        problems += 1

    print(f"{problems} of {len(current)} overridden base texts need a look." if problems
          else f"All {len(current)} overridden base texts match the snapshot.")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
