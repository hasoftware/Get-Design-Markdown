"""The native window's private pipe starts and stops its existing local API."""

from __future__ import annotations

import os
import subprocess
import sys
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.parse import urlsplit

import httpx

ROOT = Path(__file__).resolve().parents[1]


def test_icon_font_is_local_to_glyphs() -> None:
    """Popups inherit text properties: never put a symbol font on a button or style."""
    glyphs = []
    for xaml in (ROOT / "desktop").glob("*.xaml"):
        for element in ET.parse(xaml).getroot().iter():
            if element.get("FontFamily") == "Segoe MDL2 Assets" or (
                element.get("Property") == "FontFamily"
                and element.get("Value") == "Segoe MDL2 Assets"
            ):
                assert element.tag.endswith("}TextBlock"), xaml.name
                glyphs.append(element)
    assert glyphs


def test_native_worker_writes_vietnamese_on_ansi_pipes() -> None:
    script = (
        "import sys; from get_design_markdown.ui.native_worker import main; "
        "sys.stdout.reconfigure(encoding='cp1252'); main(); print('Đã thu thập')"
    )
    result = subprocess.run(
        [sys.executable, "-I", "-c", script], input=b"", capture_output=True, timeout=25, check=True
    )
    assert result.stdout.decode("utf-8").splitlines()[-1] == "Đã thu thập"


def test_native_service_owns_a_private_session(tmp_path: Path) -> None:
    env = dict(os.environ, GDM_OUTPUT_DIR=str(tmp_path / "output"))
    with (
        subprocess.Popen(
            [sys.executable, "-I", "-X", "utf8", "-m", "get_design_markdown.ui.native_worker"],
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            env=env,
        ) as worker,
        ThreadPoolExecutor(max_workers=1) as pool,
    ):
        try:
            assert worker.stdout is not None and worker.stdin is not None
            url = urlsplit(pool.submit(worker.stdout.readline).result(timeout=25).decode().strip())
            assert url.hostname == "127.0.0.1" and url.port and url.fragment.startswith("token=")
            with httpx.Client(base_url=f"http://{url.netloc}", trust_env=False) as client:
                assert client.get("/api/health").status_code == 403
                client.headers["X-GDM-Token"] = url.fragment.removeprefix("token=")
                assert client.get("/api/health").json()["ok"] is True
                assert client.get("/api/history").json()["entries"] == []
                # The native host appends no session header to iframe requests.
                site = tmp_path / "output" / "preview.example"
                site.mkdir(parents=True, exist_ok=True)
                (site / "DESIGN.md").write_text("# Design", encoding="utf-8")
                assert client.get("/api/results/preview.example").json()["preview_url"] is None
                (site / "preview.html").write_text("<h1>Preview</h1>", encoding="utf-8")
                path = client.get("/api/results/preview.example").json()["preview_url"]
                assert path == "/files/preview.example/preview.html"
                del client.headers["X-GDM-Token"]
                page = client.get(path)
                assert page.status_code == 200 and page.text == "<h1>Preview</h1>"
                assert "sandbox allow-scripts;" in page.headers["content-security-policy"]
                assert "allow-same-origin" not in page.headers["content-security-policy"]
            worker.stdin.close()
            assert worker.wait(timeout=15) == 0
        finally:
            if worker.poll() is None:
                worker.kill()
