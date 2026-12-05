"""Structural checks for the repository's portable Agent Skills."""

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SKILLS_DIR = ROOT / ".agents" / "skills"
FRONTMATTER = re.compile(
    r"\A---\r?\n(?P<metadata>.*?)\r?\n---\r?\n",
    re.DOTALL,
)
VALID_NAME = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")


def read_required_fields(content):
    """Read the required single-line fields from the repository's YAML subset."""
    match = FRONTMATTER.match(content)
    if match is None:
        return None, {}

    fields = {}
    for line in match.group("metadata").splitlines():
        if not line or line[0].isspace() or line.lstrip().startswith("#"):
            continue
        key, separator, value = line.partition(":")
        if separator and key in {"name", "description"}:
            if key in fields:
                raise ValueError(f"Duplicate frontmatter field: {key}")
            fields[key] = value.strip()
    return match, fields


def scalar_value(raw_value):
    """Decode plain or quoted single-line YAML string values."""
    if raw_value.startswith('"'):
        return json.loads(raw_value)
    if raw_value.startswith("'"):
        if not raw_value.endswith("'"):
            raise ValueError("Unclosed single-quoted frontmatter value")
        return raw_value[1:-1].replace("''", "'")
    if ": " in raw_value or " #" in raw_value:
        raise ValueError("Quote YAML plain scalars containing ': ' or ' #'")
    return raw_value


class SkillHygieneTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.skill_dirs = sorted(
            path for path in SKILLS_DIR.iterdir() if path.is_dir()
        )
        cls.skill_files = [
            path / "SKILL.md" for path in cls.skill_dirs
        ]

    def test_skill_inventory_is_nonempty_and_each_directory_has_a_manifest(self):
        self.assertTrue(self.skill_dirs, "Expected at least one skill directory.")
        for skill_file in self.skill_files:
            with self.subTest(skill=skill_file.parent.name):
                self.assertTrue(
                    skill_file.is_file(),
                    "Every skill directory must contain SKILL.md.",
                )

    def test_required_frontmatter_and_name_conventions(self):
        seen_names = set()
        for skill_file in self.skill_files:
            if not skill_file.is_file():
                continue
            content = skill_file.read_text(encoding="utf-8")
            with self.subTest(skill=skill_file.parent.name):
                match, fields = read_required_fields(content)
                self.assertIsNotNone(
                    match, "SKILL.md must start with closed YAML frontmatter."
                )
                self.assertIn("name", fields)
                self.assertIn("description", fields)
                name = scalar_value(fields["name"])
                self.assertLessEqual(len(name), 64)
                self.assertRegex(name, VALID_NAME)
                self.assertEqual(name, skill_file.parent.name)
                self.assertNotIn(name, seen_names)
                seen_names.add(name)

    def test_descriptions_are_nonempty_and_within_the_specification_limit(self):
        for skill_file in self.skill_files:
            if not skill_file.is_file():
                continue
            content = skill_file.read_text(encoding="utf-8")
            _, fields = read_required_fields(content)
            with self.subTest(skill=skill_file.parent.name):
                self.assertIn("description", fields)
                description = scalar_value(fields["description"])
                self.assertNotIn(
                    description,
                    {">", "|", ">-", "|-", ">+", "|+"},
                    "Use the repository's single-line description convention.",
                )
                self.assertTrue(description.strip())
                self.assertLessEqual(len(description), 1024)

    def test_skill_body_has_a_title_and_is_within_the_line_limit(self):
        for skill_file in self.skill_files:
            if not skill_file.is_file():
                continue
            content = skill_file.read_text(encoding="utf-8")
            match, _ = read_required_fields(content)
            with self.subTest(skill=skill_file.parent.name):
                self.assertIsNotNone(match)
                body = content[match.end() :]
                self.assertRegex(body, r"(?m)^#\s+\S")
                self.assertLessEqual(len(content.splitlines()), 500)


if __name__ == "__main__":
    unittest.main()
