"""
Dịch vụ AI thường trú cho ứng viên — giữ cv_matcher/mô hình trong RAM, bỏ độ trễ ~11s mỗi lần gọi.
Chạy:  python ai_server.py [--port 8765]
Chỉ lắng nghe 127.0.0.1. Nếu có biến môi trường JM_AI_TOKEN thì yêu cầu header X-AI-Token khớp.
API:  GET /health -> {"status":"ok"} ;  POST /run  (body = JSON giống ai_candidate.py) -> JSON kết quả
"""
import argparse
import hmac
import json
import os
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import ai_candidate as ac

TOKEN = os.environ.get("JM_AI_TOKEN", "")
MAX_BODY = 8 * 1024 * 1024


def _warm():
    try:  # nạp trước mô hình + underthesea
        ac.run({"mode": "rank", "cv": {"text": "Python developer"},
                "jobs": [{"id": 0, "title": "warm", "text": "Python SQL"}]})
    except Exception as ex:  # noqa
        print(f"[ai_server] warm-up failed: {ex}", file=sys.stderr)


class Handler(BaseHTTPRequestHandler):
    def _send(self, code, obj):
        body = json.dumps(obj, ensure_ascii=True).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _authorized(self):
        return not TOKEN or hmac.compare_digest(self.headers.get("X-AI-Token", ""), TOKEN)

    def do_GET(self):
        if self.path == "/health":
            return self._send(200, {"status": "ok"})
        self._send(404, {"error": "not_found"})

    def do_POST(self):
        if self.path != "/run":
            return self._send(404, {"error": "not_found"})
        if not self._authorized():
            return self._send(401, {"error": "unauthorized"})
        try:
            n = int(self.headers.get("Content-Length", "0"))
            if n <= 0 or n > MAX_BODY:
                return self._send(400, {"error": "bad_length"})
            payload = json.loads(self.rfile.read(n).decode("utf-8"))
            self._send(200, ac.run(payload))
        except Exception as ex:  # noqa
            print(f"[ai_server] {ex}", file=sys.stderr)
            self._send(500, {"error": "internal"})

    def log_message(self, *a):  # im lặng
        pass


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=8765)
    args = p.parse_args()
    _warm()
    srv = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    print(f"[ai_server] ready on 127.0.0.1:{args.port}", flush=True)
    srv.serve_forever()
