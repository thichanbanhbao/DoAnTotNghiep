"""Kiểm thử dịch vụ AI thường trú ai_server.py. Chạy: python -m pytest tests_ai/test_ai_server.py -q"""
import json
import os
import sys
import threading
import urllib.error
import urllib.request
from http.server import ThreadingHTTPServer

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import ai_server as srv  # noqa: E402


def _start():
    s = ThreadingHTTPServer(("127.0.0.1", 0), srv.Handler)
    threading.Thread(target=s.serve_forever, daemon=True).start()
    return s, s.server_address[1]


def _post(port, body, token=None, path="/run"):
    req = urllib.request.Request(f"http://127.0.0.1:{port}{path}", data=json.dumps(body).encode("utf-8"),
                                 headers={"Content-Type": "application/json", **({"X-AI-Token": token} if token else {})})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            return r.status, json.loads(r.read())
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read())


def test_health_and_run():
    s, port = _start()
    try:
        with urllib.request.urlopen(f"http://127.0.0.1:{port}/health") as r:
            assert json.loads(r.read()) == {"status": "ok"}
        code, data = _post(port, {"mode": "rank", "cv": {"text": "C# ASP.NET Core"},
                                  "jobs": [{"id": 1, "title": "t", "text": "C# ASP.NET Core Docker"}]})
        assert code == 200 and data["results"][0]["id"] == 1
    finally:
        s.shutdown()


def test_unknown_path_404_and_bad_json_500():
    s, port = _start()
    try:
        assert _post(port, {}, path="/nope")[0] == 404
        req = urllib.request.Request(f"http://127.0.0.1:{port}/run", data=b"{not json", method="POST")
        try:
            urllib.request.urlopen(req, timeout=10)
            assert False
        except urllib.error.HTTPError as e:
            assert e.code == 500 and json.loads(e.read()) == {"error": "internal"}  # không lộ chi tiết lỗi
    finally:
        s.shutdown()


def test_token_required_when_configured():
    old = srv.TOKEN
    srv.TOKEN = "secret"
    s, port = _start()
    try:
        assert _post(port, {"cv": {"text": "x"}, "jobs": []})[0] == 401
        assert _post(port, {"cv": {"text": "x"}, "jobs": []}, token="wrong")[0] == 401
        assert _post(port, {"cv": {"text": "x"}, "jobs": []}, token="secret")[0] == 200
    finally:
        srv.TOKEN = old
        s.shutdown()
