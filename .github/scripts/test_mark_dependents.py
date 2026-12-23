import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).with_name("mark-dependents.py")


def write_csproj(root: Path, name: str, refs=(), package_refs=()) -> None:
    (root / name).mkdir()
    items = "".join(
        f'<ProjectReference Include="..\\{ref}\\{ref}.csproj"/>' for ref in refs
    ) + "".join(f'<PackageReference Include="{package}"/>' for package in package_refs)
    (root / name / f"{name}.csproj").write_text(f"<Project>{items}</Project>")


class MarkDependentsTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        write_csproj(self.root, "JsonApiToolkit.Core")
        write_csproj(self.root, "JsonApiToolkit", refs=["JsonApiToolkit.Core"])
        write_csproj(self.root, "JsonApiToolkit.Client", refs=["JsonApiToolkit.Core"])
        write_csproj(self.root, "JsonApiToolkit.Tests", refs=["JsonApiToolkit"])
        write_csproj(
            self.root,
            "JsonApiToolkit.Something",
            package_refs=["Some.Package"],
        )

    def tearDown(self) -> None:
        self.temp.cleanup()

    def run_script(self, changed, *package_ids: str) -> set[str]:
        result = subprocess.run(
            [sys.executable, "-I", str(SCRIPT), *package_ids],
            input="\n".join(changed),
            text=True,
            capture_output=True,
            cwd=self.root,
            check=True,
        )
        return set(result.stdout.split())

    def test_core_change_marks_dependents(self) -> None:
        self.assertEqual(
            {"JsonApiToolkit", "JsonApiToolkit.Client"},
            self.run_script(["JsonApiToolkit.Core/Mapping/EntityMapper.cs"]),
        )

    def test_client_change_marks_nothing(self) -> None:
        self.assertEqual(
            set(),
            self.run_script(["JsonApiToolkit.Client/JsonApiClient.cs"]),
        )

    def test_build_change_marks_every_package(self) -> None:
        self.assertEqual(
            {
                "JsonApiToolkit",
                "JsonApiToolkit.Core",
                "JsonApiToolkit.Client",
                "JsonApiToolkit.Something",
            },
            self.run_script(["Directory.Build.props"]),
        )

    def test_marker_and_test_paths_are_ignored(self) -> None:
        self.assertEqual(
            set(),
            self.run_script(
                [
                    "JsonApiToolkit/.release-triggers/123",
                    "JsonApiToolkit.Tests/Foo.cs",
                ]
            ),
        )

    def test_changed_package_version_marks_referencing_package(self) -> None:
        self.assertEqual(
            {"JsonApiToolkit.Something"},
            self.run_script(["Directory.Packages.props"], "Some.Package"),
        )


if __name__ == "__main__":
    unittest.main()
