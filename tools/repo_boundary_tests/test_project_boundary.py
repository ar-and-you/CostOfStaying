import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOMAIN_CSPROJ = ROOT / "src" / "CostOfStaying.Domain" / "CostOfStaying.Domain.csproj"
CORE_CSPROJ = ROOT / "src" / "CostOfStaying.Core" / "CostOfStaying.Core.csproj"
FORBIDDEN_PACKAGE_TOKENS = ("unity", "fishnet", "netcode", "mirror")


def csproj_text(path):
    return path.read_text(encoding="utf-8")


def project_references(text):
    return re.findall(r'<ProjectReference\s+Include="([^"]+)"', text)


def package_references(text):
    return re.findall(r'<PackageReference\s+Include="([^"]+)"', text)


class TestProjectBoundary(unittest.TestCase):
    def test_domain_declares_no_project_references(self):
        self.assertEqual(
            project_references(csproj_text(DOMAIN_CSPROJ)),
            [],
            "Domain must stay project-independent while ROADMAP 2.5 separation holds",
        )

    def test_core_declares_no_project_references(self):
        self.assertEqual(
            project_references(csproj_text(CORE_CSPROJ)),
            [],
            "Core must stay project-independent while ROADMAP 2.5 separation holds",
        )

    def test_domain_and_core_declare_no_transport_or_engine_packages(self):
        for path in (DOMAIN_CSPROJ, CORE_CSPROJ):
            for package in package_references(csproj_text(path)):
                lowered = package.lower()
                for token in FORBIDDEN_PACKAGE_TOKENS:
                    self.assertNotIn(
                        token,
                        lowered,
                        f"{path.name} must not declare a {token} package",
                    )


if __name__ == "__main__":
    unittest.main()
