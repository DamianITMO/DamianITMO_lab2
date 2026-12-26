#!/usr/bin/env python3
"""
AI Pull Request Reviewer
- Collects filtered diff of changed files
- Enforces size threshold
- Calls LLM with review-instructions.md + diff
- Posts GitHub PR review with line comments
- Never fails the workflow on bad model output
"""

from __future__ import annotations

import json
import os
import re
import subprocess
import sys
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any

# ---------------------------------------------------------------------------
# Config (override via env)
# ---------------------------------------------------------------------------
MAX_DIFF_LINES = int(os.environ.get("MAX_DIFF_LINES", "800"))
MAX_FILES = int(os.environ.get("MAX_FILES", "25"))
MODEL = os.environ.get("REVIEW_MODEL", "gpt-4o-mini")
API_BASE = os.environ.get("OPENAI_API_BASE", "https://api.openai.com/v1").rstrip("/")
API_KEY = os.environ.get("OPENAI_API_KEY") or os.environ.get("XAI_API_KEY") or ""
GITHUB_TOKEN = os.environ.get("GITHUB_TOKEN") or os.environ.get("GH_TOKEN") or ""
REPO = os.environ.get("GITHUB_REPOSITORY", "")
PR_NUMBER = os.environ.get("PR_NUMBER", "")
HEAD_SHA = os.environ.get("HEAD_SHA", "")
INSTRUCTIONS_PATH = os.environ.get(
    "REVIEW_INSTRUCTIONS", ".github/review-instructions.md"
)

# Paths / patterns to ignore (min requirement + common generated/lock + .NET)
IGNORE_GLOBS = [
    r"(^|/).*\.lock$",
    r"(^|/)package-lock\.json$",
    r"(^|/)yarn\.lock$",
    r"(^|/)pnpm-lock\.yaml$",
    r"(^|/)Cargo\.lock$",
    r"(^|/)composer\.lock$",
    r"(^|/)Gemfile\.lock$",
    r"(^|/)poetry\.lock$",
    r"(^|/)dist/",
    r"(^|/)generated/",
    r"(^|/)build/",
    r"(^|/)out/",
    r"(^|/)bin/",
    r"(^|/)obj/",
    r"(^|/)node_modules/",
    r"(^|/)vendor/",
    r"(^|/)\.next/",
    r"(^|/)coverage/",
    r"(^|/)TestResults/",
    r"(^|/)__snapshots__/",
    r"\.min\.(js|css)$",
    r"\.map$",
    r"\.snap$",
    r"\.user$",
    r"\.suo$",
    r"\.nupkg$",
]

BINARY_EXTENSIONS = {
    ".png", ".jpg", ".jpeg", ".gif", ".webp", ".ico", ".svg",
    ".pdf", ".zip", ".gz", ".tar", ".tgz", ".bz2", ".xz",
    ".woff", ".woff2", ".ttf", ".eot", ".otf",
    ".mp3", ".mp4", ".webm", ".mov", ".avi",
    ".exe", ".dll", ".so", ".dylib", ".bin",
    ".pyc", ".class", ".o", ".a",
    ".pdb", ".nupkg",
}


def log(msg: str) -> None:
    print(msg, flush=True)


def run(cmd: list[str], check: bool = True) -> str:
    r = subprocess.run(cmd, capture_output=True, text=True)
    if check and r.returncode != 0:
        log(f"Command failed: {' '.join(cmd)}\n{r.stderr}")
        sys.exit(1)
    return r.stdout


def should_ignore(path: str) -> bool:
    for pat in IGNORE_GLOBS:
        if re.search(pat, path, re.IGNORECASE):
            return True
    ext = Path(path).suffix.lower()
    if ext in BINARY_EXTENSIONS:
        return True
    return False


def get_changed_files(base_sha: str, head_sha: str) -> list[str]:
    out = run(["git", "diff", "--name-only", "--diff-filter=ACMRT", f"{base_sha}...{head_sha}"])
    files = [f.strip() for f in out.splitlines() if f.strip()]
    return [f for f in files if not should_ignore(f)]


def is_probably_binary(path: str) -> bool:
    try:
        with open(path, "rb") as f:
            chunk = f.read(8192)
        if b"\0" in chunk:
            return True
    except OSError:
        return True
    return False


def build_numbered_diff(base_sha: str, head_sha: str, files: list[str]) -> tuple[str, int, list[str]]:
    """
    Returns (diff_text_with_line_numbers, total_changed_lines, used_files).
    Line numbers refer to the new file version.
    """
    parts: list[str] = []
    total_lines = 0
    used: list[str] = []

    for path in files:
        if is_probably_binary(path):
            log(f"Skip binary: {path}")
            continue

        raw = run(
            ["git", "diff", "--unified=3", f"{base_sha}...{head_sha}", "--", path],
            check=False,
        )
        if not raw.strip():
            continue

        numbered = number_diff_hunks(raw, path)
        if not numbered:
            continue

        # Count added/removed content lines
        changed = sum(
            1
            for line in raw.splitlines()
            if (line.startswith("+") and not line.startswith("+++"))
            or (line.startswith("-") and not line.startswith("---"))
        )
        total_lines += changed
        used.append(path)
        parts.append(numbered)

    return "\n\n".join(parts), total_lines, used


def number_diff_hunks(diff: str, path: str) -> str:
    """
    Annotate each + / context line with the new-file line number so the model
    can cite accurate `line` values.
    """
    lines = diff.splitlines()
    out: list[str] = [f"=== FILE: {path} ==="]
    new_line = 0
    hunk_re = re.compile(r"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@")

    for line in lines:
        if line.startswith("diff ") or line.startswith("index ") or line.startswith("---"):
            continue
        if line.startswith("+++"):
            continue
        m = hunk_re.match(line)
        if m:
            new_line = int(m.group(1))
            out.append(line)
            continue
        if line.startswith("+"):
            out.append(f"{new_line:6d} +{line[1:]}")
            new_line += 1
        elif line.startswith("-"):
            out.append(f"       -{line[1:]}")
        elif line.startswith(" "):
            out.append(f"{new_line:6d}  {line[1:]}")
            new_line += 1
        else:
            out.append(line)
    return "\n".join(out)


def post_pr_comment(body: str) -> None:
    if not (GITHUB_TOKEN and REPO and PR_NUMBER):
        log("Missing GitHub context, skip comment")
        return
    owner, repo = REPO.split("/", 1)
    url = f"https://api.github.com/repos/{owner}/{repo}/issues/{PR_NUMBER}/comments"
    payload = json.dumps({"body": body}).encode()
    req = urllib.request.Request(
        url,
        data=payload,
        headers={
            "Authorization": f"Bearer {GITHUB_TOKEN}",
            "Accept": "application/vnd.github+json",
            "X-GitHub-Api-Version": "2022-11-28",
            "Content-Type": "application/json",
        },
        method="POST",
    )
    try:
        with urllib.request.urlopen(req) as resp:
            log(f"Posted issue comment: {resp.status}")
    except urllib.error.HTTPError as e:
        log(f"Failed to post comment: {e.code} {e.read().decode()[:500]}")


def create_review(summary: str, comments: list[dict[str, Any]]) -> None:
    """Create a PR review with inline line comments."""
    if not (GITHUB_TOKEN and REPO and PR_NUMBER and HEAD_SHA):
        log("Missing GitHub context, skip review")
        return

    owner, repo = REPO.split("/", 1)
    review_comments: list[dict[str, Any]] = []

    for c in comments:
        path = c.get("file") or c.get("path")
        line = c.get("line")
        if not path or not isinstance(line, int):
            continue
        body_parts = [
            f"**[{(c.get('severity') or 'info').upper()}]** {c.get('message', '').strip()}",
        ]
        if c.get("reason"):
            body_parts.append(f"\n\n_{c['reason'].strip()}_")
        if c.get("suggestion"):
            # GitHub suggestion block works for single-line or multi-line
            sug = c["suggestion"].rstrip("\n")
            body_parts.append(f"\n\n```suggestion\n{sug}\n```")
        entry: dict[str, Any] = {
            "path": path,
            "line": line,
            "side": "RIGHT",
            "body": "".join(body_parts),
        }
        start = c.get("start_line")
        if isinstance(start, int) and start < line:
            entry["start_line"] = start
            entry["start_side"] = "RIGHT"
        review_comments.append(entry)

    payload: dict[str, Any] = {
        "commit_id": HEAD_SHA,
        "event": "COMMENT",
        "body": summary or "AI code review completed.",
    }
    if review_comments:
        payload["comments"] = review_comments

    url = f"https://api.github.com/repos/{owner}/{repo}/pulls/{PR_NUMBER}/reviews"
    data = json.dumps(payload).encode()
    req = urllib.request.Request(
        url,
        data=data,
        headers={
            "Authorization": f"Bearer {GITHUB_TOKEN}",
            "Accept": "application/vnd.github+json",
            "X-GitHub-Api-Version": "2022-11-28",
            "Content-Type": "application/json",
        },
        method="POST",
    )
    try:
        with urllib.request.urlopen(req) as resp:
            log(f"Created review: {resp.status}, comments={len(review_comments)}")
    except urllib.error.HTTPError as e:
        err_body = e.read().decode()[:1000]
        log(f"Failed to create review: {e.code} {err_body}")
        # Fallback: at least leave a summary comment so the run is not silent
        post_pr_comment(
            f"## AI Review (fallback)\n\n{summary}\n\n"
            f"_Не удалось опубликовать inline-комментарии ({e.code})._"
        )


def call_llm(instructions: str, diff_text: str, pr_title: str, pr_body: str) -> str:
    if not API_KEY:
        raise RuntimeError("OPENAI_API_KEY (or XAI_API_KEY) is not set")

    system = (
        "You are a strict senior code reviewer. "
        "Reply with valid JSON only, matching the schema in the instructions. "
        "No markdown fences, no extra text."
    )
    user = f"""# Review instructions

{instructions}

---

# Pull request

Title: {pr_title or '(none)'}

Description:
{pr_body or '(none)'}

---

# Diff (only changed files; line numbers on the left are the NEW file line numbers)

{diff_text}
"""

    body = {
        "model": MODEL,
        "temperature": 0.1,
        "response_format": {"type": "json_object"},
        "messages": [
            {"role": "system", "content": system},
            {"role": "user", "content": user},
        ],
    }
    # Some providers (older) may not support response_format — still try
    data = json.dumps(body).encode()
    req = urllib.request.Request(
        f"{API_BASE}/chat/completions",
        data=data,
        headers={
            "Authorization": f"Bearer {API_KEY}",
            "Content-Type": "application/json",
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=120) as resp:
        result = json.loads(resp.read().decode())
    content = result["choices"][0]["message"]["content"]
    return content


def extract_json(text: str) -> dict[str, Any] | None:
    text = text.strip()
    # strip markdown fences if model ignored instructions
    if text.startswith("```"):
        text = re.sub(r"^```(?:json)?\s*", "", text)
        text = re.sub(r"\s*```$", "", text)
    try:
        return json.loads(text)
    except json.JSONDecodeError:
        # try to find first { ... }
        m = re.search(r"\{[\s\S]*\}", text)
        if m:
            try:
                return json.loads(m.group(0))
            except json.JSONDecodeError:
                return None
    return None


def main() -> int:
    base_sha = os.environ.get("BASE_SHA") or ""
    head_sha = HEAD_SHA or ""
    if not base_sha or not head_sha:
        log("BASE_SHA / HEAD_SHA required")
        return 0  # do not fail workflow

    log(f"Base: {base_sha[:12]}  Head: {head_sha[:12]}")

    files = get_changed_files(base_sha, head_sha)
    log(f"Changed reviewable files: {len(files)}")
    for f in files:
        log(f"  - {f}")

    if not files:
        post_pr_comment(
            "## AI Code Review\n\nНет файлов для ревью после фильтрации "
            "(lock/dist/generated/binary)."
        )
        return 0

    if len(files) > MAX_FILES:
        post_pr_comment(
            f"## AI Code Review\n\n"
            f"PR слишком большой для автоматического ревью "
            f"({len(files)} файлов > порога {MAX_FILES}), review пропущен.\n\n"
            f"Разбейте PR или запросите ручной review."
        )
        return 0

    diff_text, total_lines, used = build_numbered_diff(base_sha, head_sha, files)
    log(f"Diff lines (add+del): {total_lines}, files used: {len(used)}")

    if total_lines > MAX_DIFF_LINES:
        post_pr_comment(
            f"## AI Code Review\n\n"
            f"PR слишком большой для автоматического ревью "
            f"({total_lines} строк изменений > порога {MAX_DIFF_LINES}), "
            f"review пропущен.\n\n"
            f"Файлов: {len(used)}. Разбейте PR на меньшие части."
        )
        return 0

    if not diff_text.strip():
        post_pr_comment("## AI Code Review\n\nDiff пуст после фильтрации.")
        return 0

    instructions = ""
    try:
        instructions = Path(INSTRUCTIONS_PATH).read_text(encoding="utf-8")
    except OSError as e:
        log(f"Cannot read instructions: {e}")
        instructions = (
            "Review for bugs, security issues and missing error handling. "
            "Return JSON: {\"summary\": \"...\", \"comments\": []}."
        )

    pr_title = os.environ.get("PR_TITLE", "")
    pr_body = os.environ.get("PR_BODY", "")

    try:
        raw = call_llm(instructions, diff_text, pr_title, pr_body)
    except Exception as e:
        log(f"LLM call failed: {e}")
        post_pr_comment(
            f"## AI Code Review\n\nНе удалось вызвать модель: `{e}`.\n"
            f"Review пропущен (workflow не падает)."
        )
        return 0

    parsed = extract_json(raw)
    if not parsed or not isinstance(parsed, dict):
        log("Invalid JSON from model, fallback")
        post_pr_comment(
            "## AI Code Review\n\n"
            "Модель вернула невалидный JSON. Автоматический review пропущен.\n\n"
            "<details><summary>Raw response</summary>\n\n"
            f"```\n{raw[:3000]}\n```\n</details>"
        )
        return 0

    summary = str(parsed.get("summary") or "AI review completed.")
    comments = parsed.get("comments") or []
    if not isinstance(comments, list):
        comments = []

    # Keep only well-formed comments
    valid: list[dict[str, Any]] = []
    for c in comments:
        if not isinstance(c, dict):
            continue
        if not c.get("file") or not isinstance(c.get("line"), int):
            continue
        valid.append(c)

    log(f"Summary: {summary[:200]}")
    log(f"Valid comments: {len(valid)}")

    create_review(summary, valid)
    return 0


if __name__ == "__main__":
    sys.exit(main())
