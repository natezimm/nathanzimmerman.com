#!/usr/bin/env python3
"""Claude Code PreToolUse hook: stops git commands that break this repository's rules.

- No branch whose name starts with "claude" is created or pushed.
- Nothing is pushed straight to main or master; changes arrive by pull request.
- No push uses --force or -f (--force-with-lease is allowed), and none pushes
  every branch, mirrors or deletes remote branches.

Exit code 2 blocks the command and shows the reason to the agent.
"""

from __future__ import annotations

import json
import os
import re
import subprocess
import sys

PROTECTED = {"main", "master"}


# Git options that come before the subcommand and take a value.
GLOBAL_WITH_VALUE = {"-C", "-c", "--git-dir", "--work-tree", "--namespace", "--exec-path", "--config-env"}


def current_branch(folder: str | None = None) -> str:
    folder = folder or os.environ.get("CLAUDE_PROJECT_DIR", ".")
    result = subprocess.run(["git", "-C", folder, "rev-parse", "--abbrev-ref", "HEAD"], capture_output=True, text=True)
    return result.stdout.strip()


def problem(command: str) -> str | None:
    for segment in re.split(r"&&|\|\||;|\n", command):
        words = segment.split()
        if not words or words[0] != "git":
            continue
        folder, index = None, 1
        while index < len(words) and words[index].startswith("-"):
            option = words[index]
            if option in GLOBAL_WITH_VALUE and index + 1 < len(words):
                if option == "-C":
                    folder = words[index + 1].strip("\"'")
                index += 2
            else:
                index += 1
        if index >= len(words):
            continue
        verb, rest = words[index], words[index + 1 :]
        new_name = None
        if verb in {"checkout", "switch"}:
            for flag in ("-b", "-B", "-c", "-C"):
                if flag in rest and rest.index(flag) + 1 < len(rest):
                    new_name = rest[rest.index(flag) + 1]
        elif verb == "branch":
            names = [word for word in rest if not word.startswith("-")]
            if names:
                new_name = names[-1] if any(flag in rest for flag in ("-m", "-M")) else names[0]
        if new_name and new_name.strip("\"'").lower().startswith("claude"):
            return 'Branch names never start with "claude". Name the branch for the change, such as fix-login-redirect.'
        if verb == "push":
            if any(word in ("--force", "-f") or (word.startswith("+") and len(word) > 1) for word in rest):
                return "Force pushes are blocked. Use --force-with-lease only on your own unmerged branch, or push a new branch."
            if any(word in ("--all", "--mirror", "--branches", "--delete", "-d") for word in rest):
                return "Pushing every branch, mirroring or deleting remote branches is blocked. Push one named branch."
            refs = [word.strip("\"'") for word in rest if not word.startswith("-")][1:]
            targets = [ref.split(":")[-1] for ref in refs] or [current_branch(folder)]
            for target in targets:
                target = target.removeprefix("refs/heads/")
                if target == "HEAD":
                    target = current_branch(folder)
                if target.lower().startswith("claude"):
                    return f'Branch "{target}" starts with "claude". Rename it first: git branch -m <name-for-the-change>.'
                if target in PROTECTED:
                    return f"Changes reach {target} through pull requests. Push a branch and open one."
    return None


def main() -> int:
    try:
        payload = json.load(sys.stdin)
    except json.JSONDecodeError:
        return 0
    command = (payload.get("tool_input") or {}).get("command", "")
    reason = problem(command) if isinstance(command, str) else None
    if reason:
        print(reason, file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
