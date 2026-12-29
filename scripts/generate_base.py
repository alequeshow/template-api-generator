#!/usr/bin/env python3
"""Copy the maintained template into a new, rebranded base solution.

Status remains in the output: schema mapping owns its removal and replacement.
Only explicitly selected template trees and file types are considered inputs.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
import uuid

ROOT = Path(__file__).resolve().parent.parent
PROJECTS = ("Ai", "Api", "Application", "Contract", "DatabaseFactory", "Infrastructure",
            "Model", "Repository", "Security")
TEST_PROJECTS = ("Ai", "Api", "Application", "Security")
FRONTEND = Path("src/Template.Frontend/Template.Frontend.React")
KEYWORDS = set("""abstract as base bool break byte case catch char checked class const
continue decimal default delegate do double else enum event explicit extern false finally fixed
float for foreach goto if implicit in int interface internal is lock long namespace new null
object operator out override params private protected public readonly ref return sbyte sealed
short sizeof stackalloc static string struct switch this throw true try typeof uint ulong
unchecked unsafe ushort using virtual void volatile while""".split())
RESERVED = {"CON", "PRN", "AUX", "NUL", *(f"COM{i}" for i in range(1, 10)),
            *(f"LPT{i}" for i in range(1, 10))}
EXCLUDED_DIRS = {".git", ".vs", ".idea", "bin", "obj", "node_modules", ".next",
                 "dist", "build", "coverage", "test-results", "__pycache__", "artifacts"}
FRONTEND_DIRS = {"app", "src", "public"}
FRONTEND_ROOT_FILES = {".env.example", ".gitignore", ".prettierignore",
                       "eslint.config.mjs", "next.config.ts", "package.json",
                       "package-lock.json", "postcss.config.mjs", "prettier.config.mjs",
                       "proxy.ts", "tsconfig.json"}
FRONTEND_EXTENSIONS = {".ts", ".tsx", ".js", ".mjs", ".css", ".svg", ".ico",
                       ".png", ".jpg", ".jpeg", ".gif", ".webp", ".woff", ".woff2",
                       ".ttf", ".otf", ".eot"}
ROOT_FILES = (Path("ApiGenerator.sln"), Path("global.json"), Path(".dockerignore"), Path(".gitignore"),
              Path(".env_template"), Path("docker-compose.yml"),
              Path("mongo-init/01-init.js"), Path(".vscode/extensions.json"),
              Path(".vscode/launch.json"), Path(".vscode/tasks.json"),
              Path("tests/coverage.runsettings"), Path("tests/testconfig.json"),
              Path("tests/validate-coverage.ps1"))


def validate_name(name: str) -> None:
    if len(name) > 100 or not re.fullmatch(r"[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*", name):
        raise ValueError("solution name must be a dotted ASCII C# identifier of at most 100 characters")
    if any(part in KEYWORDS or part.upper() in RESERVED for part in name.split(".")):
        raise ValueError("solution name contains a reserved C# or Windows name")


def safe_slug(name: str) -> str:
    # The digest disambiguates dots, underscores, case, and truncated long names.
    prefix = re.sub(r"[^a-z0-9]+", "-", name.lower()).strip("-")[:40].rstrip("-") or "app"
    return f"{prefix}-{hashlib.sha256(name.encode()).hexdigest()[:10]}"


def permitted(rel: Path, frontend: bool) -> bool:
    parts = rel.parts
    lower = [p.lower() for p in parts]
    if any(p in EXCLUDED_DIRS for p in lower):
        return False
    filename = parts[-1]
    low = filename.lower()
    if (low.startswith((".env", "secret")) or any(x in low for x in (".secret", ".private", ".local.")) or
            low.endswith((".user", ".pfx", ".pem", ".key", ".log"))):
        return frontend and rel == FRONTEND / ".env.example"
    if rel in ROOT_FILES:
        return True
    if frontend and rel.is_relative_to(FRONTEND):
        sub = rel.relative_to(FRONTEND)
        if len(sub.parts) == 1:
            return filename in FRONTEND_ROOT_FILES
        if sub.parts[0] not in FRONTEND_DIRS or any(
                p.lower() in {"tests", "__tests__", "__mocks__"} for p in sub.parts):
            return False
        return not re.search(r"\.(?:test|spec)\.[^.]+$", low) and rel.suffix.lower() in FRONTEND_EXTENSIONS
    if len(parts) < 3 or parts[0] not in ("src", "tests"):
        return False
    valid = ({f"Template.{p}" for p in PROJECTS} if parts[0] == "src"
             else {f"Template.{p}.Tests" for p in TEST_PROJECTS})
    if parts[1] not in valid:
        return False
    if rel.suffix in (".cs", ".csproj"):
        return True
    return rel in {Path("src/Template.Api/Dockerfile"),
                   Path("src/Template.Api/Template.Api.http"),
                   Path("src/Template.Api/Properties/launchSettings.json"),
                   Path("src/Template.Api/appsettings.json"),
                   Path("src/Template.Api/appsettings.Development.json")}


def input_files(root: Path, frontend: bool):
    trees = [Path("src") / f"Template.{p}" for p in PROJECTS]
    trees += [Path("tests") / f"Template.{p}.Tests" for p in TEST_PROJECTS]
    if frontend:
        trees.append(FRONTEND)
    for path in ROOT_FILES:
        if not (root / path).is_file() or not safe_source(root, path):
            raise ValueError(f"missing or unsafe required input: {path}")
        yield path
    for tree in trees:
        base = root / tree
        if not base.is_dir() or not safe_source(root, tree):
            raise ValueError(f"missing or unsafe template directory: {tree}")
        if tree != FRONTEND:
            project = tree / f"{tree.name}.csproj"
            if not (root / project).is_file() or not safe_source(root, project):
                raise ValueError(f"missing or unsafe project file: {project}")
        else:
            for filename in ("package.json", "package-lock.json"):
                if not (base / filename).is_file() or not safe_source(root, tree / filename):
                    raise ValueError(f"missing or unsafe frontend input: {tree / filename}")
        for directory, dirs, files in os.walk(base, followlinks=False):
            parent = Path(directory)
            dirs[:] = sorted(d for d in dirs if d.lower() not in EXCLUDED_DIRS
                             and safe_source(root, (parent / d).relative_to(root)))
            for file in sorted(files):
                path = parent / file
                rel = path.relative_to(root)
                if permitted(rel, frontend) and safe_source(root, rel):
                    yield rel


def safe_source(root: Path, rel: Path) -> bool:
    current = root
    for part in rel.parts:
        current = current / part
        if current.is_symlink():
            return False
    return current.resolve().is_relative_to(root)


def check_config_secrets(value: object, key: str = "") -> None:
    if isinstance(value, dict):
        for child_key, child in value.items():
            check_config_secrets(child, child_key)
    elif isinstance(value, list):
        for child in value:
            check_config_secrets(child, key)
    elif (re.search(r"secret|password|connectionstring|api.?key|token", key, re.I)
          and isinstance(value, str) and value not in ("", "<User Secret Set>")):
        raise ValueError(f"configuration contains a non-placeholder value for {key}")


def sanitize_env(data: bytes, rel: Path, replacements: dict[str, str]) -> bytes:
    try:
        lines = data.decode("utf-8").splitlines(keepends=True)
    except UnicodeDecodeError as exc:
        raise ValueError(f"environment template is not UTF-8: {rel}") from exc
    result = []
    seen = set()
    for number, line in enumerate(lines, 1):
        body = line.rstrip("\r\n")
        ending = line[len(body):]
        if not body.strip():
            result.append(line)
            continue
        match = re.fullmatch(r"([ \t]*)([A-Za-z_][A-Za-z0-9_]*)([ \t]*=[ \t]*)(.*)", body)
        if not match:
            # Comments are rejected too: they may contain locally added secrets.
            raise ValueError(f"unsupported environment template content at {rel}:{number}")
        indent, key, separator, _ = match.groups()
        if key not in replacements:
            raise ValueError(f"unexpected environment key {key} at {rel}:{number}")
        if key in seen:
            raise ValueError(f"duplicate environment key {key} at {rel}:{number}")
        seen.add(key)
        result.append(f"{indent}{key}{separator}{replacements[key]}{ending}")
    missing = replacements.keys() - seen
    if missing:
        raise ValueError(f"missing environment keys in {rel}: {', '.join(sorted(missing))}")
    return "".join(result).encode("utf-8")


def transform(rel: Path, data: bytes, name: str) -> bytes:
    suffix = rel.suffix.lower()
    is_backend = len(rel.parts) > 2 and rel.parts[0] in ("src", "tests") and not rel.is_relative_to(FRONTEND)
    if rel.is_relative_to(FRONTEND) and (len(rel.relative_to(FRONTEND).parts) > 1
                                          and suffix not in {".ts", ".tsx"}):
        return data
    if not (is_backend or rel in ROOT_FILES or rel in {FRONTEND / "package.json",
            FRONTEND / "package-lock.json", FRONTEND / ".env.example"}
            or (rel.is_relative_to(FRONTEND) and suffix in {".ts", ".tsx"})):
        return data
    if rel == Path(".env_template"):
        return sanitize_env(data, rel, {"MONGO_LOCAL_PASSWORD": "", "JWT_SECRET": ""})
    if rel == FRONTEND / ".env.example":
        return sanitize_env(data, rel, {"NEXT_PUBLIC_API_BASE_URL": "http://localhost:5203",
                                        "NEXT_PUBLIC_APP_ENV": "development"})
    config_files = {Path("src/Template.Api/appsettings.json"), Path("src/Template.Api/appsettings.Development.json"),
                    Path("src/Template.Api/Properties/launchSettings.json")}
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError:
        if rel in config_files:
            raise ValueError(f"configuration is not UTF-8: {rel}")
        return data
    if rel in config_files:
        check_config_secrets(json.loads(text))
    if is_backend or rel in {Path("ApiGenerator.sln"), Path(".vscode/launch.json"),
                             Path(".vscode/tasks.json"), Path("tests/coverage.runsettings"), Path("tests/testconfig.json"),
                             Path("tests/validate-coverage.ps1"), Path("docker-compose.yml")}:
        text = re.sub(r"(?<![A-Za-z0-9_])Template(?=\.)", lambda _: name, text)
    if rel in {Path(".vscode/launch.json"), Path(".vscode/tasks.json")}:
        text = text.replace("ApiGenerator.sln", f"{name}.sln")
    if rel == Path("src/Template.Api/Template.Api.csproj"):
        text = re.sub(r"(?m)^[ \t]*<UserSecretsId>[^<]*</UserSecretsId>\r?\n", "", text)
    if rel == Path("src/Template.Api/appsettings.json"):
        text = text.replace("TemplateAuthCookie", f"{safe_slug(name)}-auth")
    if rel in {Path("src/Template.Api/Program.cs"),
               Path("src/Template.Api/Extensions/ServiceCollectionExtensions.cs")}:
        text = text.replace("Template API", f"{name} API")
    if rel in {Path("docker-compose.yml"), Path("mongo-init/01-init.js")}:
        slug = safe_slug(name).replace("-", "_")
        replacements = {"template_api_db": f"{slug}_db", "template_api": slug}
        text = re.sub(r"template_api_db|template_api", lambda match: replacements[match.group()], text)
    if rel in {FRONTEND / "package.json", FRONTEND / "package-lock.json"}:
        text = text.replace('"temple-frontend-react"', f'"{safe_slug(name)}-frontend"')
    if rel == FRONTEND / "package.json":
        text = re.sub(r'(?m)^    "test(?::[^"]+)?": "[^"]*",\r?\n', "", text)
    if rel.is_relative_to(FRONTEND) and suffix in {".ts", ".tsx"}:
        text = text.replace("Template.Frontend.React", f"{name}.Frontend.React")
    return text.encode("utf-8")


def target_path(rel: Path, name: str) -> Path:
    if rel == Path("ApiGenerator.sln"):
        return Path(f"{name}.sln")
    if rel.is_relative_to(FRONTEND):
        return Path("src") / f"{name}.Frontend.React" / rel.relative_to(FRONTEND)
    return Path(*(part.replace("Template.", f"{name}.") for part in rel.parts))


def publish_files(stage: Path, dest: Path) -> None:
    """Create each destination exclusively, leaving the staging tree untouched."""
    for path in sorted(stage.rglob("*")):
        target = dest / path.relative_to(stage)
        if path.is_dir():
            target.mkdir()
        else:
            with path.open("rb") as source, target.open("xb") as output:
                shutil.copyfileobj(source, output)


def generate_base(name: str, output_root: Path = ROOT / "_output", *,
                  frontend: bool = True, source_root: Path = ROOT) -> Path:
    validate_name(name)
    source_root = Path(source_root).resolve()
    output_root = Path(output_root).absolute()
    dest = output_root / name
    if (dest.exists() or dest.is_symlink() or
            (output_root.is_dir() and any(p.name.casefold() == name.casefold() for p in output_root.iterdir()))):
        raise FileExistsError(f"destination already exists: {dest}")
    files = list(input_files(source_root, frontend))
    output_root.mkdir(parents=True, exist_ok=True)
    token = uuid.uuid4().hex
    stage = output_root / f".{name}.staging-{token}"
    marker = dest / f"GENERATION-INCOMPLETE-{token}.txt"
    stage.mkdir()
    reserved = False
    try:
        for rel in files:
            target = stage / target_path(rel, name)
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(transform(rel, (source_root / rel).read_bytes(), name))
        # mkdir is an atomic no-overwrite reservation on Windows and POSIX.
        dest.mkdir()
        reserved = True
        with marker.open("x", encoding="utf-8") as incomplete:
            incomplete.write("Generation did not complete. Inspect and resolve retained files before retrying.\n")
        publish_files(stage, dest)
        shutil.rmtree(stage)
        marker.unlink()
    except BaseException as exc:
        cleanup_error = None
        try:
            if stage.exists():
                shutil.rmtree(stage)
        except OSError as cleanup:
            cleanup_error = cleanup
        details = []
        if reserved:
            details.append(f"incomplete destination retained: {dest}; marker: {marker}")
        if cleanup_error:
            details.append(f"staging cleanup failed for {stage}: {cleanup_error}")
        if details:
            raise RuntimeError(f"{exc}; {'; '.join(details)}") from exc
        raise
    return dest


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--solution-name", required=True)
    parser.add_argument("--no-frontend", action="store_true")
    parser.add_argument("--output-root", type=Path, default=ROOT / "_output")
    args = parser.parse_args(argv)
    try:
        output = generate_base(args.solution_name, args.output_root, frontend=not args.no_frontend)
    except (OSError, ValueError, RuntimeError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1
    print(f"Created {output}")
    print("Status and its tests are retained; schema mapping owns their cleanup and replacement.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
