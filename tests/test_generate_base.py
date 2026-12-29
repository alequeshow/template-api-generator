import hashlib
import json
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
import generate_base as gen


class GenerateBaseTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(dir=ROOT, prefix=".generator-test-")
        self.root = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def test_review_guidance_covers_required_delete_and_mongo_direct_run(self):
        schema_mapper = (ROOT / ".agents/skills/schema-mapper/SKILL.md").read_text()
        self.assertIn("initialize every property declared with C# `required`", schema_mapper)
        self.assertIn("Enumerate required contract properties", schema_mapper)
        self.assertIn("Do not leave an explanatory comment", schema_mapper)

        generator_skill = (ROOT / ".agents/skills/generate-project/SKILL.md").read_text()
        readme = (ROOT / "README.md").read_text()
        for content in (generator_skill, readme):
            self.assertIn("MongoConfiguration:ConnectionString", content)
        self.assertIn("docker compose up -d mongodb", generator_skill)
        self.assertIn("docker compose up -d mongodb", readme)

    def test_complete_scaffold_and_deterministic_rebranding(self):
        name = "Alequeshow.Gamehud"
        source = ROOT / "src/Template.Api/Template.Api.csproj"
        before = hashlib.sha256(source.read_bytes()).digest()
        one = gen.generate_base(name, self.root / "one")
        two = gen.generate_base(name, self.root / "two")
        contents = lambda root: {
            str(p.relative_to(root)): p.read_bytes() for p in root.rglob("*") if p.is_file()
        }
        self.assertEqual(contents(one), contents(two))
        self.assertEqual(before, hashlib.sha256(source.read_bytes()).digest())
        self.assertEqual(13, len(list(one.rglob("*.csproj"))))
        self.assertTrue((one / f"src/{name}.Ai/{name}.Ai.csproj").is_file())
        self.assertTrue((one / f"tests/{name}.Ai.Tests/{name}.Ai.Tests.csproj").is_file())
        sln = (one / f"{name}.sln").read_text(encoding="utf-8-sig")
        for path in re.findall(r'"([^"]+\.csproj)"', sln):
            self.assertTrue((one / Path(path.replace("\\", "/"))).is_file(), path)
        for project in one.rglob("*.csproj"):
            for ref in ET.parse(project).iter("ProjectReference"):
                self.assertTrue((project.parent / Path(ref.attrib["Include"].replace("\\", "/"))).is_file())
        api = one / f"src/{name}.Api/{name}.Api.csproj"
        self.assertNotIn("UserSecretsId", api.read_text())
        self.assertNotIn("99ec651e-08b3-4699-b73d-070e58a7cd7f", api.read_text())
        self.assertTrue((one / f"src/{name}.Api/Extensions/EndpointMappers/StatusMapper.cs").is_file())
        self.assertTrue(list((one / f"tests/{name}.Api.Tests").rglob("*Status*")))
        self.assertIn("RequireAuthorization()", (one / f"src/{name}.Api/Extensions/EndpointMappers/StatusMapper.cs").read_text())
        self.assertTrue(list((one / f"tests/{name}.Api.Tests").rglob("*Authentication*")))
        self.assertTrue(list((one / f"tests/{name}.Security.Tests").rglob("*TokenService*")))
        docker = (one / f"src/{name}.Api/Dockerfile").read_text()
        self.assertIn(f"src/{name}.Api/{name}.Api.csproj", docker)
        compose = (one / "docker-compose.yml").read_text()
        database = gen.safe_slug(name).replace("-", "_") + "_db"
        self.assertIn(database, compose)
        self.assertIn(database, (one / "mongo-init/01-init.js").read_text())
        self.assertIn(f"src/{name}.Api/Dockerfile", compose)
        self.assertIn(f"[{name}.Api]", (one / "tests/coverage.runsettings").read_text())
        self.assertEqual("Microsoft.Testing.Platform", json.loads((one / "global.json").read_text())["test"]["runner"])
        coverage_config = json.loads((one / "tests/testconfig.json").read_text())
        self.assertEqual(f"[{name}.Api]*,[{name}.Application]*,[{name}.Security]*",
                         coverage_config["platformOptions"]["Coverlet"]["include"])
        self.assertIn(f"{name}.sln", (one / ".vscode/tasks.json").read_text())
        self.assertNotIn("Template.", (one / f"src/{name}.Api/Program.cs").read_text())
        front = one / f"src/{name}.Frontend.React"
        self.assertFalse((one / f"src/{name}.Frontend").exists())
        package = json.loads((front / "package.json").read_text())
        lock = json.loads((front / "package-lock.json").read_text())
        self.assertEqual(package["name"], lock["name"])
        self.assertEqual(package["name"], lock["packages"][""]["name"])
        self.assertFalse(any(k.startswith("test") for k in package["scripts"]))
        self.assertFalse((front / "tests").exists())
        self.assertFalse(list(front.rglob("*.test.tsx")))
        self.assertFalse((front / "playwright.config.ts").exists())
        self.assertIn("localhost:5203", (front / ".env.example").read_text())
        original = ROOT / gen.FRONTEND / "public/backgrounds/waves-stars.jpeg"
        self.assertEqual(original.read_bytes(), (front / "public/backgrounds/waves-stars.jpeg").read_bytes())

    def test_no_frontend_and_cli(self):
        result = subprocess.run([sys.executable, "-B", "-m", "scripts.generate_base",
                                 "--solution-name", "Example.App", "--no-frontend",
                                 "--output-root", str(self.root)], cwd=ROOT, capture_output=True, text=True)
        self.assertEqual(0, result.returncode, result.stderr)
        output = self.root / "Example.App"
        self.assertFalse((output / "src/Example.App.Frontend.React").exists())
        self.assertEqual(13, len(list(output.rglob("*.csproj"))))
        self.assertIn("Status", result.stdout)

    def test_database_rebranding_does_not_replace_generated_names(self):
        name = "Template.Api"
        out = gen.generate_base(name, self.root, frontend=False)
        slug = gen.safe_slug(name).replace("-", "_")
        compose = (out / "docker-compose.yml").read_text()
        mongo = (out / "mongo-init/01-init.js").read_text()
        self.assertIn(f"MONGO_INITDB_DATABASE: {slug}_db", compose)
        self.assertIn(f"mongodb:27017/{slug}_db?authSource={slug}_db", compose)
        self.assertIn(f"getSiblingDB('{slug}_db')", mongo)
        self.assertIn(f"container_name: {slug}_mongodb", compose)
        self.assertNotIn(f"{slug}{slug}", compose)

    def test_invalid_names_collision_and_failed_stage(self):
        for name in ("", "../escape", "a..b", "class", "Example.namespace", "CON", "Example.LPT1", "x-y"):
            with self.subTest(name=name), self.assertRaises(ValueError):
                gen.generate_base(name, self.root)
        dest = self.root / "Existing"
        dest.mkdir()
        (dest / "sentinel").write_text("unchanged")
        with self.assertRaises(FileExistsError):
            gen.generate_base("Existing", self.root)
        with self.assertRaises(FileExistsError):
            gen.generate_base("existing", self.root)
        self.assertEqual("unchanged", (dest / "sentinel").read_text())
        with mock.patch.object(gen, "transform", side_effect=ValueError("injected")):
            with self.assertRaises(ValueError):
                gen.generate_base("Failure", self.root)
        self.assertFalse((self.root / "Failure").exists())
        with mock.patch.object(gen, "publish_files", side_effect=OSError("publish failed")):
            with self.assertRaisesRegex(RuntimeError, "incomplete destination retained"):
                gen.generate_base("PublishFailure", self.root)
        self.assertTrue(list((self.root / "PublishFailure").glob("GENERATION-INCOMPLETE-*.txt")))
        self.assertEqual({"Existing", "PublishFailure"}, {p.name for p in self.root.iterdir()})

    def test_publish_failure_retains_concurrent_file_and_reports_cleanup_error(self):
        dest = self.root / "Interrupted"

        def fail_publish(stage, output):
            (output / "concurrent.txt").write_text("do not remove")
            (output / "partial.txt").write_text("partial")
            raise OSError("injected publish failure")

        with mock.patch.object(gen, "publish_files", side_effect=fail_publish), \
             mock.patch.object(gen.shutil, "rmtree", side_effect=OSError("injected cleanup failure")):
            with self.assertRaisesRegex(RuntimeError, "injected publish failure.*staging cleanup failed.*injected cleanup failure"):
                gen.generate_base("Interrupted", self.root)
        self.assertEqual("do not remove", (dest / "concurrent.txt").read_text())
        self.assertEqual("partial", (dest / "partial.txt").read_text())
        self.assertTrue(list(dest.glob("GENERATION-INCOMPLETE-*.txt")))
        self.assertTrue(list(self.root.glob(".Interrupted.staging-*")))

    def test_publish_does_not_overwrite_concurrent_file(self):
        stage = self.root / "stage"
        dest = self.root / "destination"
        stage.mkdir()
        dest.mkdir()
        (stage / "conflict.txt").write_text("generated")
        (dest / "conflict.txt").write_text("concurrent")
        with self.assertRaises(FileExistsError):
            gen.publish_files(stage, dest)
        self.assertEqual("concurrent", (dest / "conflict.txt").read_text())

    def test_environment_templates_reject_unknown_content_and_sanitize_values(self):
        root_env = Path(".env_template")
        rendered = gen.transform(root_env, b" JWT_SECRET = real-secret\r\n\r\nMONGO_LOCAL_PASSWORD=another-secret\r\n", "Example")
        self.assertEqual(b" JWT_SECRET = \r\n\r\nMONGO_LOCAL_PASSWORD=\r\n", rendered)
        front_env = gen.FRONTEND / ".env.example"
        rendered = gen.transform(front_env, b"NEXT_PUBLIC_APP_ENV=actual-secret\nNEXT_PUBLIC_API_BASE_URL=other-secret\n", "Example")
        self.assertEqual(b"NEXT_PUBLIC_APP_ENV=development\nNEXT_PUBLIC_API_BASE_URL=http://localhost:5203\n", rendered)
        for path, data in (
            (root_env, b"MONGO_LOCAL_PASSWORD=\nJWT_SECRET=\nNEW_KEY=secret\n"),
            (front_env, b"NEXT_PUBLIC_API_BASE_URL=x\nNEXT_PUBLIC_APP_ENV=x\nNEW_KEY=secret\n"),
            (root_env, b"# secret in a comment\nMONGO_LOCAL_PASSWORD=\nJWT_SECRET=\n"),
            (root_env, b"MONGO_LOCAL_PASSWORD=\nJWT_SECRET=\nJWT_SECRET=secret\n"),
            (root_env, b"MONGO_LOCAL_PASSWORD=\n"),
        ):
            with self.subTest(path=path, data=data), self.assertRaises(ValueError) as error:
                gen.transform(path, data, "Example")
            self.assertNotIn("secret", str(error.exception).lower().replace("jwt_secret", ""))

    def test_untracked_files_secrets_and_symlinks(self):
        fixture = self.root / "source"
        for rel in gen.input_files(ROOT, True):
            target = fixture / rel
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(ROOT / rel, target)
        project = fixture / "src/Template.Api"
        (project / "Added.cs").write_text("namespace Template.Api;")
        (project / "secret.cs").write_text("sensitive")
        (project / "appsettings.Local.json").write_text('{"Secret":"sensitive"}')
        (project / "bin").mkdir()
        (project / "bin/ShouldNotCopy.cs").write_text("bad")
        (fixture / ".env_template").write_text("MONGO_LOCAL_PASSWORD=\nJWT_SECRET=real-secret\n")
        escaped = project / "Escaped.cs"
        try:
            escaped.symlink_to(ROOT / "src/Template.Api/Program.cs")
        except OSError:
            escaped = None
        out = gen.generate_base("Example.App", self.root / "out", source_root=fixture)
        api = out / "src/Example.App.Api"
        self.assertEqual("namespace Example.App.Api;", (api / "Added.cs").read_text())
        self.assertFalse((api / "secret.cs").exists())
        self.assertFalse((api / "appsettings.Local.json").exists())
        self.assertFalse((api / "bin").exists())
        if escaped:
            self.assertFalse((api / "Escaped.cs").exists())
        self.assertNotIn("real-secret", (out / ".env_template").read_text())
        config = project / "appsettings.Development.json"
        config.write_text('{"Authorization":{"JwtSettings":{"Secret":"real-secret"}}}')
        with self.assertRaisesRegex(ValueError, "non-placeholder"):
            gen.generate_base("Other", self.root / "out", source_root=fixture)
        self.assertFalse((self.root / "out/Other").exists())


if __name__ == "__main__":
    unittest.main()
