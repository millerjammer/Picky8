#!/usr/bin/env python3
"""Fail if a XAML StaticResource key is not declared in a reachable dictionary."""

from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
KEY_RE = re.compile(r'x:Key="([^"]+)"')
STATIC_RE = re.compile(r"\{StaticResource\s+([^}]+)\}")
RESOURCE_KEY_RE = re.compile(r'StaticResource\s+ResourceKey="([^"]+)"')

# Keys supplied by WPF-UI merged dictionaries, not by this repo.
EXTERNAL_KEYS = {
    "ModernTextBlock",
}


def declared_keys(paths):
    keys = set()
    for path in paths:
        keys.update(KEY_RE.findall(path.read_text(encoding="utf-8")))
    return keys


def referenced_keys(text):
    keys = set()
    for match in STATIC_RE.findall(text):
        key = match.strip()
        if key.startswith("ResourceKey="):
            continue
        keys.add(key)
    keys.update(RESOURCE_KEY_RE.findall(text))
    return keys


def main():
    xaml_files = sorted(ROOT.rglob("*.xaml"))
    app_keys = declared_keys([ROOT / "App.xaml", *sorted((ROOT / "Resources").glob("*.xaml"))])
    project_keys = declared_keys(xaml_files)
    failures = []

    for path in xaml_files:
        text = path.read_text(encoding="utf-8")
        local_keys = set(KEY_RE.findall(text))
        for key in sorted(referenced_keys(text)):
            if key in local_keys or key in app_keys or key in EXTERNAL_KEYS or key in project_keys:
                continue
            failures.append(f"{path.relative_to(ROOT)}: StaticResource '{key}' is not declared in this project")

    if failures:
        print("\n".join(failures))
        return 1

    print("All StaticResource keys resolve.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
