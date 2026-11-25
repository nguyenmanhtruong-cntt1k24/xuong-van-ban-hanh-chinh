"""Vercel Python Function dùng chung logic với máy chủ cục bộ."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from server import Handler


class handler(Handler):
    pass
