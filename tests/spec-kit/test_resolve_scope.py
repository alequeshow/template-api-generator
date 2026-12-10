import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


SCRIPT = Path(__file__).resolve().parents[2] / ".specify" / "scripts" / "python" / "resolve_scope.py"


class ResolveScopeTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.constitutions = self.root / ".specify" / "memory" / "constitutions"
        self.constitutions.mkdir(parents=True)
        self.feature = self.root / "specs" / "001-example"
        self.feature.mkdir(parents=True)
        (self.root / ".specify" / "feature.json").write_text(
            json.dumps({"feature_directory": "specs/001-example"}), encoding="utf-8"
        )
        for scope in ("backend", "frontend", "repository"):
            (self.constitutions / f"{scope}.md").write_text(scope, encoding="utf-8")

    def run_scope(self, *args):
        env = os.environ.copy()
        env["SPECIFY_INIT_DIR"] = str(self.root)
        env.pop("SPECIFY_FEATURE_DIRECTORY", None)
        return subprocess.run(
            [sys.executable, str(SCRIPT), *args],
            cwd=self.root,
            env=env,
            capture_output=True,
            text=True,
        )

    def test_each_scope_resolves_its_own_constitution(self):
        for scope in ("backend", "frontend", "repository"):
            with self.subTest(scope=scope):
                (self.feature / ".scope").write_text(scope + "\n", encoding="utf-8")
                result = self.run_scope()
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assertEqual(
                    json.loads(result.stdout),
                    {"SCOPE": scope, "CONSTITUTION_PATH": str(self.constitutions / f"{scope}.md")},
                )

    def test_missing_and_invalid_scope_fail(self):
        result = self.run_scope()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Cannot read feature scope", result.stderr)
        for value in ("", "fullstack", "backend\nfrontend", "../backend"):
            with self.subTest(scope=value):
                (self.feature / ".scope").write_text(value, encoding="utf-8")
                result = self.run_scope()
                self.assertNotEqual(result.returncode, 0)
                self.assertIn("Invalid scope", result.stderr)

    def test_missing_constitution_fails(self):
        (self.constitutions / "backend.md").unlink()
        result = self.run_scope("--scope", "backend")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Scoped constitution is missing", result.stderr)

    def test_explicit_scope_and_feature_directory(self):
        result = self.run_scope("--scope", "repository")
        self.assertEqual(json.loads(result.stdout)["SCOPE"], "repository")
        (self.feature / ".scope").write_text("frontend", encoding="utf-8")
        result = self.run_scope("--feature-dir", "specs/001-example")
        self.assertEqual(json.loads(result.stdout)["SCOPE"], "frontend")
        result = self.run_scope("--scope", "backend", "--feature-dir", str(self.feature))
        self.assertNotEqual(result.returncode, 0)


if __name__ == "__main__":
    unittest.main()
