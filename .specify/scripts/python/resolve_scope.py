"""Resolve the constitution governing a Spec Kit feature."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from common import get_feature_paths, get_repo_root


SCOPES = frozenset({"backend", "frontend", "repository"})


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    selection = parser.add_mutually_exclusive_group()
    selection.add_argument("--scope", help="Explicit scope for a new feature or amendment")
    selection.add_argument("--feature-dir", type=Path, help="Existing feature directory")
    args = parser.parse_args()

    root = get_repo_root(Path(__file__))
    if args.scope is not None:
        scope = args.scope
    else:
        feature_dir = args.feature_dir or get_feature_paths(no_persist=True).feature_dir
        if not feature_dir.is_absolute():
            feature_dir = root / feature_dir
        scope_file = feature_dir / ".scope"
        try:
            scope = scope_file.read_text(encoding="utf-8").strip()
        except (OSError, UnicodeError) as error:
            print(f"ERROR: Cannot read feature scope {scope_file}: {error}", file=sys.stderr)
            return 1

    if scope not in SCOPES:
        print(
            f"ERROR: Invalid scope {scope!r}; choose exactly backend, frontend, or repository.",
            file=sys.stderr,
        )
        return 1

    constitution = root / ".specify" / "memory" / "constitutions" / f"{scope}.md"
    if not constitution.is_file():
        print(f"ERROR: Scoped constitution is missing: {constitution}", file=sys.stderr)
        return 1

    print(json.dumps({"SCOPE": scope, "CONSTITUTION_PATH": str(constitution)}))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
