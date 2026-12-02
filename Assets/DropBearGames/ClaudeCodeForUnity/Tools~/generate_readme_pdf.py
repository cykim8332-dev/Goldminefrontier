#!/usr/bin/env python3
"""Regenerate README.pdf from README.md.

Usage (from anywhere):
    python "Assets/DropBearGames/ClaudeCodeForUnity/Tools~/generate_readme_pdf.py"

Needs: `pip install markdown`, and Google Chrome (used headless for the PDF).
Writes README.pdf next to README.md at the package root.
"""
import os
import pathlib
import subprocess
import sys
import tempfile

import markdown

PACKAGE_ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = PACKAGE_ROOT / "README.md"
DEST = PACKAGE_ROOT / "README.pdf"

CHROME_CANDIDATES = [
    os.path.expandvars(r"%ProgramFiles%\Google\Chrome\Application\chrome.exe"),
    os.path.expandvars(r"%ProgramFiles(x86)%\Google\Chrome\Application\chrome.exe"),
    "/usr/bin/google-chrome",
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
]

STYLE = """
  body { font-family: 'Segoe UI', sans-serif; font-size: 11pt; color: #1a1a1a;
         max-width: 46em; margin: 2em auto; line-height: 1.5; }
  h1, h2, h3 { font-weight: 600; margin-top: 1.4em; }
  h1 { font-size: 20pt; border-bottom: 2px solid #f0b429; padding-bottom: .2em; }
  h2 { font-size: 15pt; border-bottom: 1px solid #ddd; padding-bottom: .15em; }
  code { font-family: Consolas, monospace; font-size: 9.5pt; background: #f4f4f4;
         padding: .1em .3em; border-radius: 3px; }
  pre { background: #f4f4f4; padding: .8em 1em; border-radius: 5px; overflow-x: auto;
        page-break-inside: avoid; }
  pre code { padding: 0; background: none; }
  table { border-collapse: collapse; margin: 1em 0; }
  th, td { border: 1px solid #ccc; padding: .35em .6em; text-align: left; font-size: 10pt; }
  th { background: #f8f8f8; }
  li { margin: .25em 0; }
"""


def main():
    chrome = next((c for c in CHROME_CANDIDATES if os.path.exists(c)), None)
    if chrome is None:
        sys.exit("Chrome not found — install it or add its path to CHROME_CANDIDATES.")

    body = markdown.markdown(
        SRC.read_text(encoding="utf-8"),
        extensions=["tables", "fenced_code", "toc"],
    )
    html = f'<!doctype html>\n<html><head><meta charset="utf-8"><style>{STYLE}</style></head>' \
           f"<body>\n{body}\n</body></html>"

    with tempfile.TemporaryDirectory() as tmp:
        page = pathlib.Path(tmp) / "readme.html"
        page.write_text(html, encoding="utf-8")
        subprocess.run(
            [chrome, "--headless", "--disable-gpu", "--no-pdf-header-footer",
             f"--print-to-pdf={DEST}", str(page)],
            check=True,
        )
    print(f"Wrote {DEST}")


if __name__ == "__main__":
    main()
