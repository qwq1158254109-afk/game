"""Read-only handoff preflight. Python 3.10+, standard library only."""
import argparse
import hashlib
import json
import re
import sys
from pathlib import Path, PurePosixPath

HASH = re.compile(r"[0-9a-fA-F]{64}\Z")
ROOTS = {"assets", "projectsettings", "packages", "docs", "tools"}

def project_path(root, value, permitted):
    if not isinstance(value, str) or "\\" in value or ":" in value:
        raise ValueError(f"invalid path: {value!r}; use project-relative forward slashes")
    parts = value.split("/")
    if not parts or parts[0].casefold() not in permitted or any(
        p in ("", ".", "..") or p.rstrip(" .") != p for p in parts
    ):
        raise ValueError(f"path is outside the permitted areas: {value!r}")
    relative = PurePosixPath(value)
    resolved = root.joinpath(*relative.parts).resolve()
    if not resolved.is_relative_to(root / relative.parts[0].casefold()) and not resolved.is_relative_to(
        (root / relative.parts[0]).resolve()
    ):
        raise ValueError(f"path escapes its project area: {value!r}")
    if not resolved.is_relative_to(root):
        raise ValueError(f"path escapes the project: {value!r}")
    return resolved

def sha(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1048576), b""):
            h.update(block)
    return h.hexdigest()

def valid_hash(value):
    return isinstance(value, str) and HASH.fullmatch(value)

def verify(root, manifests):
    owners = {}
    errors = []
    candidates = []
    tickets = set()
    ready_count = reserved_count = 0
    for manifest in manifests:
        try:
            ticket = json.loads(manifest.read_text(encoding="utf-8-sig"))
            name, state = ticket["ticket"], ticket["status"]
            if not isinstance(name, str) or not name or name in tickets or state not in ("reserved", "ready"):
                raise ValueError("unique nonempty ticket and status reserved/ready required")
            tickets.add(name)
            files = ticket["files"]
            if not isinstance(files, list) or not files:
                raise ValueError("must list at least one file")
            for f in files:
                target, op = f["path"], f["op"]
                out = project_path(root, target, ROOTS)
                key = str(out).casefold()
                if key in owners:
                    errors.append(f"{name}: duplicate write target {target} (also {owners[key]})")
                else:
                    owners[key] = name
                if op not in ("add", "edit"):
                    raise ValueError(f"{target}: op must be add or edit")
                if state == "reserved":
                    reserved_count += 1
                    continue
                ready_count += 1
                if op == "add" and out.exists():
                    errors.append(f"{name}: expected new target, already exists: {target}")
                if op == "edit":
                    expected = f.get("before_sha256")
                    if not valid_hash(expected):
                        errors.append(f"{name}: baseline hash missing or invalid: {target}")
                    elif not out.is_file() or sha(out) != expected.lower():
                        errors.append(f"{name}: baseline missing or changed: {target}")
                source = project_path(root, f["candidate"], {"builds"})
                candidates.append((name, source))
                expected = f.get("after_sha256")
                if not valid_hash(expected):
                    errors.append(f"{name}: candidate hash missing or invalid: {target}")
                elif not source.is_file() or sha(source) != expected.lower():
                    errors.append(f"{name}: candidate missing or changed: {f['candidate']}")
        except (OSError, RuntimeError, ValueError, KeyError, TypeError) as e:
            errors.append(f"{manifest.name}: {e}")
    for name, source in candidates:
        if str(source).casefold() in owners:
            errors.append(f"{name}: candidate also declared as a write target: {source}")
    return ready_count, reserved_count, errors

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd())
    parser.add_argument("--require-ready", action="store_true", help="fail if any ticket is only reserved")
    parser.add_argument("manifests", nargs="+", type=Path)
    args = parser.parse_args()
    ready, reserved, errors = verify(args.root.resolve(), args.manifests)
    if args.require_ready and (reserved or not ready):
        errors.append("merge requires ready manifests with candidate and baseline hashes")
    for line in errors:
        print(f"ERROR {line}")
    print(f"{'FAIL' if errors else 'PASS'} ready={ready} reserved={reserved}; no files written")
    return 1 if errors else 0

if __name__ == "__main__":
    sys.exit(main())
