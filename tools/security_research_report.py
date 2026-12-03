#!/usr/bin/env python3
"""Read-only security, maintenance, and solution research for this repository."""

from __future__ import annotations

import argparse
import json
import math
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from datetime import UTC, datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_NAME = f"security-research-{datetime.now(UTC):%Y%m%dT%H%M%SZ}.md"
DEFAULT_OUTPUT = ROOT / "artifacts" / DEFAULT_NAME
GITHUB_API = "https://api.github.com"
OSV_API = "https://api.osv.dev/v1/query"
NVD_API = "https://services.nvd.nist.gov/rest/json/cves/2.0"
STACK_API = "https://api.stackexchange.com/2.3/search/advanced"


def http_json(
    url: str, *, method: str = "GET", payload: dict | None = None
) -> object | None:
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != "https" or not parsed.netloc:
        print(f"warning: refusing non-HTTPS URL {url}", file=sys.stderr)
        return None
    data = None
    headers = {
        "Accept": "application/json",
        "User-Agent": "CostOfStaying-security-research/1.0",
    }
    token = os.environ.get("GITHUB_TOKEN")
    if token and url.startswith(GITHUB_API):
        headers["Authorization"] = f"Bearer {token}"
    nvd_key = os.environ.get("NVD_API_KEY")
    if nvd_key and url.startswith(NVD_API):
        headers["apiKey"] = nvd_key
    if payload is not None:
        data = json.dumps(payload).encode("utf-8")
        headers["Content-Type"] = "application/json"
    request = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=20) as response:  # nosec B310
            return json.load(response)
    except (
        urllib.error.HTTPError,
        urllib.error.URLError,
        TimeoutError,
        json.JSONDecodeError,
    ) as exc:
        print(f"warning: source unavailable {url}: {exc}", file=sys.stderr)
        return None


def package_versions() -> list[dict[str, str]]:
    packages: list[dict[str, str]] = []
    version_pattern = re.compile(
        r'(?:PackageVersion|PackageReference)\s+Include="([^"]+)"(?:\s+Version="([^"]+)")?'
    )
    for path in [*ROOT.rglob("*.props"), *ROOT.rglob("*.csproj")]:
        if ".git" in path.parts:
            continue
        text = path.read_text(encoding="utf-8")
        for match in version_pattern.finditer(text):
            name, version = match.groups()
            if version and "$(" not in version:
                packages.append(
                    {
                        "name": name,
                        "version": version,
                        "ecosystem": "NuGet",
                        "source": path.relative_to(ROOT).as_posix(),
                    }
                )
    return sorted(
        packages,
        key=lambda item: (item["name"].casefold(), item["version"], item["source"]),
    )


def action_refs() -> list[dict[str, str]]:
    refs = set()
    for path in (ROOT / ".github" / "workflows").glob("*.y*ml"):
        for match in re.finditer(
            r"^\s*uses:\s*([^\s#]+)", path.read_text(encoding="utf-8"), re.MULTILINE
        ):
            value = match.group(1)
            if "@" in value:
                repo, ref = value.split("@", 1)
                refs.add((repo, ref))
    return [{"repo": repo, "ref": ref} for repo, ref in sorted(refs)]


def osv_findings(package: dict[str, str]) -> list[dict]:
    result = http_json(
        OSV_API,
        method="POST",
        payload={
            "package": {"name": package["name"], "ecosystem": package["ecosystem"]},
            "version": package["version"],
        },
    )
    return result.get("vulns", []) if isinstance(result, dict) else []


def github_advisories(package: dict[str, str]) -> list[dict]:
    query = urllib.parse.urlencode(
        {
            "ecosystem": "nuget",
            "affects": f"{package['name']}@{package['version']}",
            "per_page": 20,
        }
    )
    result = http_json(f"{GITHUB_API}/advisories?{query}")
    return result if isinstance(result, list) else []


def nvd_for_cve(cve: str) -> dict | None:
    result = http_json(f"{NVD_API}?{urllib.parse.urlencode({'cveId': cve})}")
    if isinstance(result, dict) and result.get("vulnerabilities"):
        return result["vulnerabilities"][0].get("cve", {})
    return None


def latest_nuget(package: str) -> str | None:
    result = http_json(
        f"https://api.nuget.org/v3-flatcontainer/{urllib.parse.quote(package.lower())}/index.json"
    )
    if not isinstance(result, dict):
        return None
    versions = [
        str(item) for item in result.get("versions", []) if "-" not in str(item)
    ]
    return versions[-1] if versions else None


def github_issues(repo: str) -> list[dict]:
    terms = "bug OR vulnerability OR security OR performance OR upgrade"
    query = urllib.parse.urlencode(
        {
            "q": f"repo:{repo} is:issue is:open ({terms})",
            "per_page": 20,
            "sort": "updated",
            "order": "desc",
        }
    )
    result = http_json(f"{GITHUB_API}/search/issues?{query}")
    return result.get("items", [])[:20] if isinstance(result, dict) else []


def stackoverflow(package_names: list[str]) -> list[dict]:
    items: list[dict] = []
    for package in package_names[:8]:
        query = urllib.parse.urlencode(
            {
                "order": "desc",
                "sort": "activity",
                "q": package,
                "site": "stackoverflow",
                "pagesize": 5,
            }
        )
        result = http_json(f"{STACK_API}?{query}")
        if isinstance(result, dict):
            items.extend(result.get("items", []))
    return items[:30]


def cvss_v3_base_score(vector: str) -> float | None:
    """Calculate a CVSS v3.0/v3.1 base score from a complete base vector."""
    prefix, *parts = vector.upper().split("/")
    if prefix not in {"CVSS:3.0", "CVSS:3.1"}:
        return None
    metrics = {}
    for part in parts:
        if ":" in part:
            key, value = part.split(":", 1)
            metrics[key] = value
    required = {"AV", "AC", "PR", "UI", "S", "C", "I", "A"}
    if not required.issubset(metrics):
        return None
    av = {"N": 0.85, "A": 0.62, "L": 0.55, "P": 0.20}.get(metrics["AV"])
    ac = {"L": 0.77, "H": 0.44}.get(metrics["AC"])
    ui = {"N": 0.85, "R": 0.62}.get(metrics["UI"])
    scope = metrics["S"]
    if scope not in {"U", "C"}:
        return None
    pr_values = (
        {"N": 0.85, "L": 0.62, "H": 0.27}
        if scope == "U"
        else {"N": 0.85, "L": 0.68, "H": 0.50}
    )
    pr = pr_values.get(metrics["PR"])
    impact_values = {"H": 0.56, "L": 0.22, "N": 0.0}
    confidentiality = impact_values.get(metrics["C"])
    integrity = impact_values.get(metrics["I"])
    availability = impact_values.get(metrics["A"])
    if None in (av, ac, ui, pr, confidentiality, integrity, availability):
        return None
    impact_sub_score = 1 - (
        (1 - confidentiality) * (1 - integrity) * (1 - availability)
    )
    if scope == "U":
        impact = 6.42 * impact_sub_score
    else:
        impact = (
            7.52 * (impact_sub_score - 0.029) - 3.25 * (impact_sub_score - 0.02) ** 15
        )
    if impact <= 0:
        return 0.0
    exploitability = 8.22 * av * ac * pr * ui
    score = (
        min(impact + exploitability, 10)
        if scope == "U"
        else min(1.08 * (impact + exploitability), 10)
    )
    return math.ceil(score * 10 - 1e-10) / 10


def severity_value(value: object) -> int:
    ranks = {"critical": 4, "high": 3, "medium": 2, "moderate": 2, "low": 1}
    if isinstance(value, str):
        normalized = value.strip().lower()
        if normalized in ranks:
            return ranks[normalized]
        if normalized.startswith(("cvss:3.0/", "cvss:3.1/")):
            score = cvss_v3_base_score(normalized)
            if score is None:
                return 0
        else:
            try:
                score = float(normalized)
            except ValueError:
                return 0
        return (
            4
            if score >= 9
            else 3
            if score >= 7
            else 2
            if score >= 4
            else 1
            if score > 0
            else 0
        )
    if isinstance(value, dict):
        return max(
            (
                severity_value(value.get(key))
                for key in ("severity", "score", "baseScore")
            ),
            default=0,
        )
    if isinstance(value, list):
        return max((severity_value(item) for item in value), default=0)
    return 0


def advisory_severity(finding: dict) -> int:
    database_specific = finding.get("database_specific")
    if not isinstance(database_specific, dict):
        database_specific = {}
    return severity_value(database_specific.get("severity") or finding.get("severity"))


def first_reference_url(finding: dict) -> str:
    """Return a usable advisory reference URL, tolerating absent/empty metadata."""
    references = finding.get("references")
    if isinstance(references, list):
        for reference in references:
            if isinstance(reference, dict):
                url = reference.get("url")
                if isinstance(url, str) and url:
                    return url
            elif isinstance(reference, str) and reference:
                return reference
    html_url = finding.get("html_url")
    if isinstance(html_url, str) and html_url:
        return html_url
    return "https://osv.dev/"


def collect_research(
    repo: str,
) -> tuple[
    list[dict[str, str]],
    list[dict],
    dict[str, dict | None],
    list[dict],
    list[dict],
    list[dict],
]:
    packages = package_versions()
    advisories: list[dict] = []
    cves: set[str] = set()
    for package in packages:
        for source, findings in (
            ("OSV.dev", osv_findings(package)),
            ("GitHub Advisory Database", github_advisories(package)),
        ):
            for finding in findings:
                identifiers = finding.get("aliases", []) + [
                    identifier.get("value", "")
                    for identifier in finding.get("identifiers", [])
                ]
                cves.update(
                    identifier
                    for identifier in identifiers
                    if identifier.startswith("CVE-")
                )
                advisories.append(
                    {"source": source, "package": package, "finding": finding}
                )
    return (
        packages,
        advisories,
        {cve: nvd_for_cve(cve) for cve in sorted(cves)},
        github_issues(repo),
        stackoverflow([package["name"] for package in packages]),
        action_refs(),
    )


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument(
        "--repo",
        default=os.environ.get("GITHUB_REPOSITORY", "ar-and-you/CostOfStaying"),
    )
    args = parser.parse_args()
    output = args.output if args.output.is_absolute() else ROOT / args.output
    output.parent.mkdir(parents=True, exist_ok=True)

    packages, advisories, nvd, issues, forum_items, actions = collect_research(
        args.repo
    )

    lines = [
        "# Security, maintenance, and solutions research",
        "",
        f"- Generated: {datetime.now(UTC):%Y-%m-%dT%H:%M:%SZ}",
        f"- Repository: `{args.repo}`",
        "- Mode: read-only; no files or dependencies were modified.",
        "",
        "## Priority findings",
        "",
    ]
    if not advisories:
        lines.append(
            "No matching OSV or GitHub advisories were returned for the explicitly declared NuGet versions. This is not proof that the repository has no vulnerabilities; run CI scanners and review transitive dependencies too."
        )
    else:
        ranked = sorted(
            advisories,
            key=lambda item: advisory_severity(item["finding"]),
            reverse=True,
        )
        for item in ranked:
            finding = item["finding"]
            package = item["package"]
            identifier = finding.get("id") or finding.get("ghsa_id", "advisory")
            summary = (
                finding.get("summary")
                or finding.get("description")
                or "No summary supplied"
            )
            database_specific = finding.get("database_specific") or {}
            fixed = (
                database_specific.get("fixed_version")
                or finding.get("vulnerabilities", [{}])[0].get("first_patched_version")
                if finding.get("vulnerabilities")
                else database_specific.get("fixed_version")
            )
            lines.append(
                f"- **{identifier}** — `{package['name']} {package['version']}`; {summary}. Recommended action: inspect the advisory and upgrade to `{fixed}` when available. Source: {first_reference_url(finding)}"
            )
    lines.extend(["", "## Declared dependency maintenance", ""])
    for package in packages:
        latest = latest_nuget(package["name"])
        status = (
            "unknown"
            if not latest
            else (
                "current"
                if latest == package["version"]
                else f"latest stable appears to be `{latest}`"
            )
        )
        lines.append(
            f"- `{package['name']} {package['version']}` (declared in `{package['source']}`) — {status}. [NuGet package](https://www.nuget.org/packages/{urllib.parse.quote(package['name'])})"
        )
    if not packages:
        lines.append(
            "No versioned NuGet/PyPI dependency declarations were found by the repository parser."
        )

    lines.extend(["", "## NVD enrichment", ""])
    if nvd:
        for cve, record in nvd.items():
            description = (
                next(
                    (
                        d["value"]
                        for d in record.get("descriptions", [])
                        if d.get("lang") == "en"
                    ),
                    "",
                )
                if record
                else "NVD record unavailable"
            )
            lines.append(
                f"- [{cve}](https://nvd.nist.gov/vuln/detail/{cve}) — {description[:500]}"
            )
    else:
        lines.append(
            "No CVE identifiers were returned by OSV/GitHub advisories, so no NVD enrichment was requested."
        )

    lines.extend(["", "## Repository issues and improvement leads", ""])
    for issue in issues:
        lines.append(
            f"- [{issue.get('title', 'issue')}]({issue.get('html_url')}) — updated {issue.get('updated_at', 'unknown')}"
        )
    if not issues:
        lines.append(
            "No matching open issues were returned or GitHub API access was unavailable."
        )

    lines.extend(["", "## Specialist forum references", ""])
    for item in forum_items:
        lines.append(
            f"- [{item.get('title', 'Stack Overflow question')}]({item.get('link')}) — score {item.get('score', 0)}, answers {item.get('answer_count', 0)}"
        )
    if not forum_items:
        lines.append(
            "No Stack Overflow results were returned or the public API was unavailable."
        )

    lines.extend(["", "## GitHub Actions provenance", ""])
    for action in actions:
        lines.append(
            f"- `{action['repo']}@{action['ref']}` — [repository](https://github.com/{action['repo']})"
        )
    if not actions:
        lines.append("No GitHub Actions references were found.")

    lines.extend(
        [
            "",
            "## Interpretation and next steps",
            "",
            "1. Treat Critical/High findings as release blockers until the affected version range and transitive dependency graph are verified.",
            "2. Confirm every suggested upgrade against the official release notes and run the repository test suite before merging.",
            "3. OSV, GitHub Advisory Database, NVD, and forums have different coverage. A clean result from one source is not a complete security guarantee.",
            "4. Keep GitHub Actions pinned to reviewed commit SHAs; do not replace them with floating tags automatically.",
            "",
            "## Sources",
            "",
            "- [OSV API](https://google.github.io/osv.dev/api/)",
            "- [GitHub global security advisories API](https://docs.github.com/en/rest/security-advisories/global-advisories)",
            "- [NVD CVE API](https://nvd.nist.gov/developers/vulnerabilities)",
            "- [NuGet Gallery](https://www.nuget.org/)",
            "- [Stack Exchange API](https://api.stackexchange.com/docs)",
        ]
    )
    output.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Report written to {output}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
