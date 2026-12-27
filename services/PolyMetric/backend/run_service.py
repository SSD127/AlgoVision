"""
AlgoVision'ın servisi arka planda başlatmak için kullandığı giriş noktası.

Kullanım: python run_service.py <port>
Standart girdi kapanınca servis de kapanır; böylece AlgoVision çökse bile arkada süreç kalmaz.
"""

import os
import sys
import threading

import uvicorn


def _exit_with_parent() -> None:
    try:
        while sys.stdin.buffer.read(1024):
            pass
    finally:
        os._exit(0)


if __name__ == "__main__":
    threading.Thread(target=_exit_with_parent, daemon=True).start()
    uvicorn.run("app.main:app", host="127.0.0.1", port=int(sys.argv[1]), log_level="warning")
