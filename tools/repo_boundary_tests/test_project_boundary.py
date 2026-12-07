import unittest
from pathlib import Path

from defusedxml import ElementTree as SafeET
from defusedxml.common import DefusedXmlException

ROOT = Path(__file__).resolve().parents[2]
DOMAIN_CSPROJ = ROOT / "src" / "CostOfStaying.Domain" / "CostOfStaying.Domain.csproj"
CORE_CSPROJ = ROOT / "src" / "CostOfStaying.Core" / "CostOfStaying.Core.csproj"
FORBIDDEN_PACKAGE_TOKENS = ("unity", "fishnet", "netcode", "mirror")


def csproj_text(path):
    return path.read_text(encoding="utf-8")


def _elements_named(project_xml, local_name):
    root = SafeET.fromstring(
        project_xml,
        forbid_dtd=True,
        forbid_entities=True,
        forbid_external=True,
    )
    expected = local_name.casefold()
    return [
        element
        for element in root.iter()
        if element.tag.rsplit("}", 1)[-1].casefold() == expected
    ]


def project_references(project_xml):
    # Inspect XML elements rather than matching one attribute layout. This catches
    # ProjectReference regardless of namespace, whitespace, or attribute ordering.
    return [
        element.attrib.get("Include")
        or element.attrib.get("Update")
        or "<ProjectReference without Include/Update>"
        for element in _elements_named(project_xml, "ProjectReference")
    ]


def package_references(project_xml):
    return [
        element.attrib.get("Include") or element.attrib.get("Update")
        for element in _elements_named(project_xml, "PackageReference")
        if element.attrib.get("Include") or element.attrib.get("Update")
    ]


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
                lowered = package.casefold()
                for token in FORBIDDEN_PACKAGE_TOKENS:
                    self.assertNotIn(
                        token,
                        lowered,
                        f"{path.name} must not declare a {token} package",
                    )

    def test_project_reference_guard_handles_namespaces_and_attribute_order(self):
        project_xml = """<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
          <ItemGroup>
            <ProjectReference Condition="'$(Configuration)' == 'Debug'"
                              Include="../CostOfStaying.Core/CostOfStaying.Core.csproj" />
          </ItemGroup>
        </Project>"""
        self.assertEqual(
            project_references(project_xml),
            ["../CostOfStaying.Core/CostOfStaying.Core.csproj"],
        )

    def test_project_reference_guard_rejects_dtd_and_entities(self):
        project_xml = """<!DOCTYPE Project [<!ENTITY xxe SYSTEM "file:///etc/passwd">]>
          <Project><ItemGroup><ProjectReference Include="&xxe;" /></ItemGroup></Project>"""
        with self.assertRaises(DefusedXmlException):
            project_references(project_xml)

    def test_package_reference_guard_handles_attribute_order_and_update(self):
        project_xml = """<Project>
          <ItemGroup>
            <PackageReference Version="1.0.0" Include="FishNet.Runtime" />
            <PackageReference Update="Unity.Entities" Version="2.0.0" />
          </ItemGroup>
        </Project>"""
        self.assertEqual(
            package_references(project_xml),
            ["FishNet.Runtime", "Unity.Entities"],
        )


if __name__ == "__main__":
    unittest.main()
