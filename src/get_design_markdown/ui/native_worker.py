"""Run the existing local API for the native desktop; stdin EOF ends its lifetime."""

from __future__ import annotations

import sys

from get_design_markdown.ui.server import UiServer


def main() -> None:
    # Redirected streams of the frozen Windows worker otherwise use the ANSI code page.
    for stream in (sys.stdout, sys.stderr):
        configure = getattr(stream, "reconfigure", None)
        if callable(configure):
            configure(encoding="utf-8", errors="backslashreplace")
    with UiServer(mode="none") as server:
        print(server.launch_url, flush=True)
        # Only the parent holds the other end of this pipe (also closes after a crash).
        sys.stdin.buffer.read(1)


if __name__ == "__main__":
    main()
