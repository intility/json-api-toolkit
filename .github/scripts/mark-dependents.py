#!/usr/bin/env python3
"""
Print the .NET packages a PR must mark for release: packages whose shipped
code or build inputs changed outside their own directory.

Reads the PR's changed files (repo-relative) on stdin and the changed central
package ids as arguments. Runs from the PR checkout and only reads files there.
"""

import re
import sys
from pathlib import Path

MARKERS = "/.release-triggers/"
BUILD_FILES = {"Directory.Build.props", "global.json"}
REF = re.compile(r'ProjectReference Include="[^"]*[\\/]([^\\/"]+)\.csproj"')
PKG_REF = re.compile(r'PackageReference Include="([^"]+)"')


def package_dirs() -> list[str]:
    return sorted(
        p.name
        for p in Path(".").iterdir()
        if p.is_dir()
        and not p.name.endswith(".Tests")
        and (p / f"{p.name}.csproj").exists()
    )


def csproj_text(name: str) -> str:
    csproj = Path(name, f"{name}.csproj")
    return csproj.read_text() if csproj.exists() else ""


def refs(name: str, packages: set[str]) -> set[str]:
    return set(REF.findall(csproj_text(name))) & packages


def package_refs(name: str) -> set[str]:
    return set(PKG_REF.findall(csproj_text(name)))


def closure(name: str, packages: set[str]) -> set[str]:
    seen: set[str] = set()
    todo = [name]
    while todo:
        n = todo.pop()
        if n not in seen:
            seen.add(n)
            todo.extend(refs(n, packages))
    return seen


def main() -> None:
    packages = package_dirs()
    package_set = set(packages)
    changed = [line.strip() for line in sys.stdin if line.strip()]
    changed_packages = set(sys.argv[1:])

    def touched(name: str) -> bool:
        return any(f.startswith(f"{name}/") and MARKERS not in f for f in changed)

    build_changed = any(f in BUILD_FILES for f in changed)
    for pkg in packages:
        if touched(pkg):
            continue
        owned = closure(pkg, package_set)
        deps = owned - {pkg}
        uses_changed_package = any(package_refs(p) & changed_packages for p in owned)
        if build_changed or uses_changed_package or any(touched(d) for d in deps):
            print(pkg)


if __name__ == "__main__":
    main()
