#!/usr/bin/env python3
"""
AI Code Review Agent
Reads git diff from environment, sends to OpenRouter, posts result.
"""

import os
import sys
import json
import requests

# ── Config ────────────────────────────────────────────────────────────────────
OPENROUTER_API_KEY = os.environ["OPENROUTER_API_KEY"]
GITHUB_TOKEN       = os.environ["GITHUB_TOKEN"]
GITHUB_REPO        = os.environ["GITHUB_REPOSITORY"]      # e.g. "afiq/resumatch"
PR_NUMBER          = os.environ["PR_NUMBER"]
GIT_DIFF           = os.environ.get("GIT_DIFF", "")

OPENROUTER_URL = "https://openrouter.ai/api/v1/chat/completions"
GITHUB_API_URL = f"https://api.github.com/repos/{GITHUB_REPO}/issues/{PR_NUMBER}/comments"

# Free models — pick one:
# "google/gemini-flash-1.5"
# "meta-llama/llama-3.3-70b-instruct:free"
# "mistralai/mistral-7b-instruct:free"
MODEL = "google/gemini-flash-1.5"

# ── System Prompt (your "good code" rules) ────────────────────────────────────
SYSTEM_PROMPT = """
You are a senior software engineer performing a pull request code review.
Your job is to analyze the provided git diff and evaluate code quality.

## Your Code Quality Standards:

### ✅ Good Practices to Reward:
- Clean, readable, self-documenting code
- Proper error handling and null checks
- Single Responsibility Principle (methods/classes do one thing)
- Meaningful variable/method names
- No hardcoded secrets or credentials
- Proper use of async/await (no blocking calls in async context)
- Input validation on public methods/endpoints
- DRY principle (no copy-pasted logic)
- Appropriate use of dependency injection
- Unit-testable code structure

### C#/.NET Specific Rules:
- Async methods must be awaited — no .Result or .Wait() calls
- Repository pattern should not leak EF entities to controllers
- DTOs must be used at API boundaries, not domain models
- Use ILogger<T> for logging, never Console.WriteLine in production
- Validate DTOs with FluentValidation or DataAnnotations
- Controllers should be thin — business logic belongs in services

### ❌ Bad Practices to Flag:
- Magic numbers/strings without constants
- Empty catch blocks (swallowing exceptions)
- God classes or methods doing too many things
- Hardcoded connection strings, API keys, or passwords
- No input validation on API endpoints
- Deeply nested code (more than 3 levels)
- Unused variables or imports
- TODO comments left in production code
- Console.log / print statements left in (not in test files)
- SQL queries built with string concatenation (injection risk)

### 🏗️ Architecture (flag if relevant):
- Breaking existing interfaces without versioning
- Missing database migrations for schema changes
- N+1 query patterns
- Synchronous calls to external services without timeout

## Output Format (STRICT — follow exactly):

VERDICT: PASS or FAIL

SUMMARY:
One paragraph overall assessment.

ISSUES:
(List each issue found, or write "None" if no issues)
- [SEVERITY: HIGH/MEDIUM/LOW] filename.ext line ~N: Description of issue + suggested fix

POSITIVES:
(List good things observed, or write "None")
- Description of good practice

If the diff is empty or only whitespace/comment changes, always PASS.
""".strip()

# ── Main Logic ─────────────────────────────────────────────────────────────────
def call_ai_agent(diff: str) -> str:
    if not diff.strip():
        return "VERDICT: PASS\n\nSUMMARY:\nNo meaningful code changes detected in this PR.\n\nISSUES:\nNone\n\nPOSITIVES:\nNone"

    # Truncate diff if too large (free models have context limits)
    max_diff_chars = 12000
    if len(diff) > max_diff_chars:
        diff = diff[:max_diff_chars] + "\n\n... [diff truncated due to size]"

    payload = {
        "model": MODEL,
        "messages": [
            {"role": "system", "content": SYSTEM_PROMPT},
            {"role": "user",   "content": f"Please review this git diff:\n\n```diff\n{diff}\n```"}
        ],
        "max_tokens": 1500,
        "temperature": 0.2,   # Low temp = more consistent, less hallucination
    }

    headers = {
        "Authorization": f"Bearer {OPENROUTER_API_KEY}",
        "Content-Type": "application/json",
        "HTTP-Referer": f"https://github.com/{GITHUB_REPO}",
    }

    resp = requests.post(OPENROUTER_URL, json=payload, headers=headers, timeout=60)
    resp.raise_for_status()

    return resp.json()["choices"][0]["message"]["content"]


def post_github_comment(body: str):
    headers = {
        "Authorization": f"Bearer {GITHUB_TOKEN}",
        "Accept": "application/vnd.github+json",
    }
    payload = {"body": body}
    resp = requests.post(GITHUB_API_URL, json=payload, headers=headers, timeout=30)
    resp.raise_for_status()


def parse_verdict(review_text: str) -> bool:
    """Returns True = PASS, False = FAIL"""
    for line in review_text.splitlines():
        if line.strip().upper().startswith("VERDICT:"):
            return "PASS" in line.upper()
    return False   # Default to FAIL if verdict missing


def build_comment(review_text: str, verdict_pass: bool) -> str:
    badge = "✅ **AI Code Review: PASSED**" if verdict_pass else "❌ **AI Code Review: FAILED**"
    return f"""## 🤖 AI Code Review

{badge}

---

{review_text}

---
*Reviewed by AI agent using `{MODEL}` via OpenRouter*
"""


def main():
    print(f"📋 Reviewing PR #{PR_NUMBER} in {GITHUB_REPO}")
    print(f"📏 Diff size: {len(GIT_DIFF)} characters")

    review = call_ai_agent(GIT_DIFF)
    print("\n── AI Review Output ──")
    print(review)

    verdict_pass = parse_verdict(review)
    comment = build_comment(review, verdict_pass)

    print("\n📝 Posting comment to GitHub PR...")
    post_github_comment(comment)

    if verdict_pass:
        print("\n✅ AI review PASSED — pipeline continues")
        sys.exit(0)
    else:
        print("\n❌ AI review FAILED — pipeline will fail")
        sys.exit(1)


if __name__ == "__main__":
    main()