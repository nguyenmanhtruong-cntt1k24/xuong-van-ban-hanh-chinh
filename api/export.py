import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from server import Handler


class handler(Handler):
    def do_POST(self):
        self.path = '/api/export'
        super().do_POST()
