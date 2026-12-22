"""Synthetic records only. Run with python -m unittest discover -s Tools."""
import io
import json
import tempfile
import unittest
from contextlib import redirect_stdout
from datetime import datetime
from pathlib import Path

from shift_report import MOSCOW, key_for, load, report


def moment(day, hour=0):
    return datetime(2026, 12, day, hour, tzinfo=MOSCOW)


def shift(number, launch, browser, day, hour=0, status="closed", played=True, test=False):
    stamp = int(moment(day, hour).timestamp())
    return dict(id=key_for(f"{number:032x}"), launch=key_for(f"{launch:032x}"),
                visitor=browser, started=stamp, updated=stamp + 60, status=status,
                stage="Desk.Complete" if status == "completed" else "Desk.Watching",
                firstInputMs=1 if played else -1, elapsedMs=60000, stageAtMs=0, test=test)


def summary(records):
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "rows.json"
        path.write_text(json.dumps({"rows": records}), encoding="utf-8")
        rows = load([path, path])
    output = io.StringIO()
    with redirect_stdout(output):
        report(rows, moment(23, 12).timestamp(), visitors=True, since=moment(21))
    return output.getvalue()


class VisitorTest(unittest.TestCase):
    def test_return_is_a_new_launch_and_completion_counts_once(self):
        text = summary([
            shift(1, 1, "a"*64, 20, 23, "restart"),
            shift(2, 1, "a"*64, 21, 0, "completed"),
            shift(3, 2, "a"*64, 22, 9, "completed"),
            shift(4, 3, "b"*64, 20, 23),
            shift(5, 4, "b"*64, 21, 1),
            shift(6, 5, "c"*64, 22, played=False),
            shift(7, 6, None, 18),
            shift(8, 7, "d"*64, 22, test=True),
        ])
        self.assertIn("Запусков 6 · Смен 7", text)
        self.assertIn("Запусков с кодом браузера 5 · Без привязки 1", text)
        self.assertIn("Уникальных браузеров 3 · С действиями 2", text)
        self.assertIn("Запускали повторно 2", text)
        self.assertIn("Впервые в журнале 1 · Уже были раньше 2", text)
        self.assertIn("на следующий день 1/2", text)
        self.assertIn("среди игравших 1/2 (50.0%)", text)
        self.assertIn("запусков 2 · смен 3 · пройдено 2", text)
        self.assertNotIn("a"*64, text)

    def test_later_local_export_preserves_server_association(self):
        saved = shift(1, 2, "a"*64, 20, status="running")
        local = dict(saved, id=f"{1:032x}", launch=f"{2:032x}", status="completed")
        del local["visitor"]
        for records in ([saved, local], [local, saved]):
            text = summary(records)
            self.assertIn("Запусков 1 · Смен 1", text)
            self.assertIn("Уникальных браузеров 1", text)
            self.assertIn("среди игравших 1/1", text)

    def test_missing_and_conflicting_codes_do_not_invent_visitors(self):
        text = summary([shift(1, 1, None, 20), shift(2, 2, "invalid", 21),
                        shift(3, 3, "a"*64, 21), shift(4, 3, "b"*64, 21)])
        self.assertIn("Без привязки 3", text)
        self.assertIn("пока нет данных", text)
