#!/usr/bin/env python3
"""Checks the rules this repository keeps for every contributor, person or agent.

- A branch name never starts with "claude".
- Docs (tracked Markdown) never name a server: no IPv4 or IPv6 addresses, home folder paths
  or SSH user names. Examples use the documentation ranges (192.0.2.0/24,
  198.51.100.0/24, 203.0.113.0/24) and placeholders such as YOU@host.
- No tracked file contains a term listed in AGENT_RULES_FORBIDDEN (separated by
  commas or new lines). CI fills it from the repository variable of the same
  name, so private names are checked without being committed. A match is
  reported by its number in that list, never by the term.

A line containing "agent-rules: allow" is skipped.

Usage: python3 scripts/check_agent_rules.py [--branch NAME] [--self-test]
"""

from __future__ import annotations

import argparse
import ipaddress
import os
import re
import subprocess
import sys

ALLOW_MARKER = "agent-rules: allow"

IPV4 = re.compile(r"(?<![\w.])(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})(?![\w]|\.\d)")
# Addresses that identify no one's server: loopback, "any", the cloud metadata
# server every VM shares, and the ranges RFC 5737 reserves for documentation.
ALLOWED_IP_PREFIXES = ("127.", "0.0.0.0", "169.254.169.254", "192.0.2.", "198.51.100.", "203.0.113.")

IPV6 = re.compile(r"(?<![\w:.])[0-9A-Fa-f]{0,4}(?::[0-9A-Fa-f]{0,4}){2,7}(?:(?:\.\d{1,3}){3})?(?![\w:])")
# Loopback and the range RFC 3849 reserves for documentation.
ALLOWED_IPV6 = (ipaddress.ip_network("::1/128"), ipaddress.ip_network("2001:db8::/32"))

HOME_PATH = re.compile(r"(?<![\w.])(?:/home/|/Users/|[A-Za-z]:\\Users\\)([A-Za-z0-9_.-]+)")
# Container and CI accounts, and placeholders.
ALLOWED_HOME_NAMES = {"app", "runner", "user", "you", "username", "me", "shared"}

SSH_USER = re.compile(r"\b(?:ssh|scp|sftp|rsync)\b[^\n`|]*?\s[\"']?([A-Za-z_][A-Za-z0-9_.-]*)@[\w$<{\[]")
# git@github.com is a host's convention, and all-capital names are placeholders.
ALLOWED_SSH_USERS = {"git", "user", "you", "username"}


def ip_findings(line: str) -> list[str]:
    found = []
    for match in IPV4.finditer(line):
        octets = [int(part) for part in match.groups()]
        if any(octet > 255 for octet in octets):
            continue
        address = match.group(0)
        if not address.startswith(ALLOWED_IP_PREFIXES):
            found.append(f"IP address {address} (use 192.0.2.x, 198.51.100.x or 203.0.113.x in examples)")
    for match in IPV6.finditer(line):
        try:
            address = ipaddress.IPv6Address(match.group(0))
        except ValueError:
            continue
        mapped = address.ipv4_mapped
        if mapped is not None:
            if not str(mapped).startswith(ALLOWED_IP_PREFIXES):
                found.append(f"IP address {match.group(0)}")
            continue
        if not any(address in network for network in ALLOWED_IPV6):
            found.append(f"IP address {match.group(0)} (use 2001:db8:: in examples)")
    return found


def home_findings(line: str) -> list[str]:
    return [
        f"home folder path {match.group(0)} (use ~ or a placeholder)"
        for match in HOME_PATH.finditer(line)
        if match.group(1).lower() not in ALLOWED_HOME_NAMES
    ]


def ssh_findings(line: str) -> list[str]:
    found = []
    for match in SSH_USER.finditer(line):
        name = match.group(1)
        if name.lower() in ALLOWED_SSH_USERS or name.upper() == name:
            continue
        found.append(f"SSH user name {name}@ (use a placeholder such as YOU@host)")
    return found


def doc_findings(line: str) -> list[str]:
    if ALLOW_MARKER in line:
        return []
    return ip_findings(line) + home_findings(line) + ssh_findings(line)


def forbidden_terms() -> list[str]:
    raw = os.environ.get("AGENT_RULES_FORBIDDEN", "")
    return [term.strip() for term in re.split(r"[,\n]", raw) if term.strip()]


def branch_findings(branch: str) -> list[str]:
    if branch.lower().startswith("claude"):
        return [f'branch "{branch}" starts with "claude"; name it for the change instead']
    return []


def current_branch(explicit: str | None) -> str:
    if explicit:
        return explicit
    for name in ("GITHUB_HEAD_REF", "GITHUB_REF_NAME"):
        if os.environ.get(name):
            return os.environ[name]
    result = subprocess.run(["git", "rev-parse", "--abbrev-ref", "HEAD"], capture_output=True, text=True)
    return result.stdout.strip()


def tracked_files() -> list[str]:
    result = subprocess.run(["git", "ls-files", "-z"], capture_output=True, text=True, check=True)
    return [path for path in result.stdout.split("\0") if path]


def read_text(path: str) -> str | None:
    try:
        if os.path.getsize(path) > 5_000_000:
            return None
        with open(path, "rb") as handle:
            data = handle.read()
    except OSError:
        return None
    if b"\0" in data[:8000]:
        return None
    return data.decode("utf-8", errors="replace")


def redact(text: str, terms: list[str]) -> str:
    """Replaces each private term in a message with its number, so CI logs never show it."""
    for index, term in enumerate(terms, start=1):
        text = re.sub(re.escape(term), f"[forbidden term #{index}]", text, flags=re.IGNORECASE)
    return text


def check(branch: str) -> list[str]:
    problems = branch_findings(branch)
    terms = [term.lower() for term in forbidden_terms()]
    for path in tracked_files():
        is_doc = path.lower().endswith((".md", ".mdx"))
        if not is_doc and not terms:
            continue
        text = read_text(path)
        if text is None:
            continue
        for number, line in enumerate(text.splitlines(), start=1):
            if is_doc:
                problems += [f"{path}:{number}: {redact(finding, terms)}" for finding in doc_findings(line)]
            lowered = line.lower()
            for index, term in enumerate(terms, start=1):
                if term in lowered and ALLOW_MARKER not in line:
                    problems.append(f"{path}:{number}: forbidden term #{index} from AGENT_RULES_FORBIDDEN")
    return problems


SELF_TEST = [
    # (line, should be flagged)
    ("The VM is at 34.12.8.9.", True),
    ("Docker gave it 172.18.0.2 this time.", True),
    ("Point DBeaver at 10.0.0.5:5432", True),
    ("For example `203.0.113.10 ssh-ed25519 AAAA...`", False),
    ("Tests use 198.51.100.1 and 192.0.2.7.", False),
    ("Bind to 0.0.0.0 or 127.0.0.1.", False),
    ("Ask the metadata server at 169.254.169.254.", False),
    ("Upgrade to 1.2.3 then v4.5.6.7", False),
    ("The VM's address is 2600:1900:4000:abcd::1.", True),
    ("Docker used fd00:dead:beef::5 today", True),
    ("Examples use 2001:db8::10 and ::1.", False),
    ("Proxy sends ::ffff:203.0.113.5", False),
    ("Proxy sends ::ffff:10.1.2.3", True),
    ("Starts at 12:30:45 and calls std::vector", False),
    ("Version 11.0.0-rc.3.26522.148 of dotnet-ef", False),
    ("Files live in /home/nathan/apps/know-ball.", True),
    ("Open /Users/someone/Desktop/shot.png", True),
    ("Copy C:\\Users\\someone\\repo", True),
    ("Keys are in /home/app/.aspnet/DataProtection-Keys", False),
    ("Deploy to ~/know-ball on the VM.", False),
    ("Run `ssh nathan@my-vm` first.", True),
    ("Run `gcloud compute ssh someone@vm --zone z`.", True),
    ("Run `scripts/deploy.sh YOU@host`.", False),
    ('ssh -i key "$GCP_USER@$GCP_HOST"', False),
    ("git clone git@github.com:natezimm/repo.git over ssh", False),
    ("Email me at someone@example.com", False),
    ("The VM is at 34.12.8.9. agent-rules: allow", False),
]


def self_test() -> int:
    failures = 0
    for line, expected in SELF_TEST:
        flagged = bool(doc_findings(line))
        if flagged != expected:
            failures += 1
            print(f"self-test: expected {'a finding' if expected else 'no finding'} for: {line}")
    for branch, expected in (("claude/fix-x", True), ("Claude-fix", True), ("agent-harness", False), ("main", False)):
        if bool(branch_findings(branch)) != expected:
            failures += 1
            print(f"self-test: wrong branch result for {branch}")
    redacted = redact("SSH user name PrivateAcct@", ["privateacct"])
    if "privateacct" in redacted.lower():
        failures += 1
        print(f"self-test: private term not redacted: {redacted}")
    total = len(SELF_TEST) + 5
    print(f"self-test: {total - failures} of {total} cases passed")
    return 1 if failures else 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--branch", help="branch name to check (default: CI's branch, else HEAD)")
    parser.add_argument("--self-test", action="store_true", help="check the checker's own cases")
    args = parser.parse_args()
    if args.self_test:
        return self_test()
    problems = check(current_branch(args.branch))
    for problem in problems:
        print(problem)
    if not forbidden_terms():
        print("note: AGENT_RULES_FORBIDDEN is empty, so no private terms were checked")
    if problems:
        print(f"{len(problems)} problem(s); see the rules in AGENTS.md")
        return 1
    print("agent rules: ok")
    return 0


if __name__ == "__main__":
    sys.exit(main())
