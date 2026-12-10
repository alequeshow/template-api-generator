import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
PYTHON_SCRIPT = ROOT / ".specify" / "scripts" / "python" / "create_new_feature.py"
POWERSHELL_SCRIPT = ROOT / ".specify" / "scripts" / "powershell" / "create-new-feature.ps1"
POWERSHELL = shutil.which("pwsh")


class CreateNewFeatureScopeTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / ".specify").mkdir()

    def project_root(self, helper):
        project = self.root / helper
        (project / ".specify").mkdir(parents=True, exist_ok=True)
        return project

    def invoke(self, helper, *args):
        project = self.project_root(helper)
        env = os.environ.copy()
        env["SPECIFY_INIT_DIR"] = str(project)
        if helper == "python":
            command = [sys.executable, str(PYTHON_SCRIPT), *args]
        else:
            command = [
                POWERSHELL,
                "-NoLogo",
                "-NoProfile",
                "-File",
                str(POWERSHELL_SCRIPT),
                *args,
            ]
        return subprocess.run(
            command,
            cwd=project,
            env=env,
            capture_output=True,
            text=True,
        )

    def helpers(self):
        available = ["python"]
        if POWERSHELL:
            available.append("powershell")
        return available

    def helper_args(self, helper, *args):
        if helper == "python":
            return args
        return [
            arg.replace("--scope", "-Scope")
            .replace("--short-name", "-ShortName")
            .replace("--number", "-Number")
            .replace("--allow-existing-branch", "-AllowExistingBranch")
            for arg in args
        ]

    def test_scope_is_required_and_validated(self):
        for helper in self.helpers():
            with self.subTest(helper=helper):
                missing = self.invoke(helper, "Add example")
                self.assertNotEqual(missing.returncode, 0)
                self.assertIn("scope is required", missing.stderr.lower())

                invalid = self.invoke(
                    helper,
                    *self.helper_args(helper, "--scope", "fullstack", "Add example"),
                )
                self.assertNotEqual(invalid.returncode, 0)
                self.assertIn("invalid", invalid.stderr.lower())

    def test_creation_persists_scope_and_feature_directory(self):
        for helper in self.helpers():
            with self.subTest(helper=helper):
                result = self.invoke(
                    helper,
                    *self.helper_args(
                        helper,
                        "--scope",
                        "backend",
                        "--short-name",
                        "example",
                        "--number",
                        "1",
                        "Add example",
                    ),
                )
                self.assertEqual(result.returncode, 0, result.stderr)

                project = self.project_root(helper)
                feature_dir = project / "specs" / "001-example"
                self.assertEqual(
                    (feature_dir / ".scope").read_text(encoding="utf-8"),
                    "backend\n",
                )
                feature_state = json.loads(
                    (project / ".specify" / "feature.json").read_text(encoding="utf-8")
                )
                self.assertEqual(
                    feature_state["feature_directory"].replace("\\", "/"),
                    "specs/001-example",
                )

    def test_existing_scope_cannot_be_changed(self):
        for helper in self.helpers():
            with self.subTest(helper=helper):
                create_args = (
                    "--scope",
                    "backend",
                    "--short-name",
                    "example",
                    "--number",
                    "1",
                    "Add example",
                )
                created = self.invoke(helper, *self.helper_args(helper, *create_args))
                self.assertEqual(created.returncode, 0, created.stderr)

                changed = self.invoke(
                    helper,
                    *self.helper_args(
                        helper,
                        "--scope",
                        "frontend",
                        "--short-name",
                        "example",
                        "--number",
                        "1",
                        "--allow-existing-branch",
                        "Add example",
                    ),
                )
                self.assertNotEqual(changed.returncode, 0)
                self.assertIn("already scoped as", changed.stderr)
                self.assertEqual(
                    (
                        self.project_root(helper)
                        / "specs"
                        / "001-example"
                        / ".scope"
                    ).read_text(
                        encoding="utf-8"
                    ),
                    "backend\n",
                )


if __name__ == "__main__":
    unittest.main()
