"""Summarise CLOCK WORK shifts from player files, a browser export, or private Sites rows."""
import argparse
import base64
from collections import Counter, defaultdict
from datetime import datetime, timedelta, timezone
import gzip
import hashlib
import json
import os
from pathlib import Path
import re
from statistics import median, mean
import sys
import time

FINAL = {"completed", "closed", "restart", "quit", "title"}
MOSCOW = timezone(timedelta(hours=3))
REASONS = {"completed": "пройдена", "closed": "закрыта", "quit": "выход",
           "restart": "заново", "title": "в меню", "paused": "пауза", "hidden": "в фоне",
           "left": "ушёл со страницы", "running": "играет"}
WATCH = {"Gagik": "карманные", "Nina": "ремешок", "Gia": "электронные",
         "Seda": "гранёные", "Astafiy": "будильник"}
AREA = {"Desk": "мастерская", "Visit": "приём", "Return": "выдача", "Repair": "ремонт"}
STEP = {
    "Watching": "до первого стука", "Knocking": "ожидание открытия окна", "Opening": "открытие окна",
    "Approach": "разговор", "Payment": "принять деньги", "Windup": "замах", "Flight": "бросок",
    "Suspended": "ловля", "Reaction": "после броска", "Offer": "взять часы", "Taking": "приём часов",
    "Booking": "запись", "Ask": "спросить имя", "Answer": "ответ", "Write": "запись в тетрадь",
    "Receipt": "квитанция", "Select": "выбрать заказ", "Place": "передать часы", "Thanks": "проверка клиентом",
    "Leaving": "уход клиента", "Ledger": "тетрадь", "ChooseOrder": "выбор заказа", "Waiting": "ожидание клиента",
    "Signing": "закрытие смены", "Complete": "готово", "Inspect": "осмотр", "Examine": "осмотр",
    "LiftCrystal": "снять стекло", "FetchGlass": "найти стекло", "TakeGlass": "взять стекло", "FitGlass": "заменить стекло",
    "Unlatch": "открыть крышку", "Diagnose": "проверка механизма", "Unfasten": "открутить винты",
    "LiftBridge": "снять мост", "Extract": "извлечь колесо", "Fetch": "найти деталь", "Replace": "поставить колесо",
    "RefitBridge": "вернуть мост", "Fasten": "закрутить винты", "Wind": "завод", "Regulate": "настройка хода",
    "Close": "закрыть крышку", "Closing": "закрытие", "TurnOver": "перевернуть", "Unscrew": "снять винты",
    "LiftPlate": "снять крышку", "RemoveFault": "снять деталь", "TakeSpare": "взять запчасть", "Install": "установить деталь",
    "Press": "проверка контакта", "ReturnPlate": "вернуть крышку", "Refit": "вернуть винты", "FaceUp": "перевернуть",
    "FitStrap": "установить ремешок", "Centre": "центрирование", "CheckJam": "проверка заедания",
    "TestHand": "проверка стрелки", "Seal": "фиксация", "WindAlarm": "завод будильника", "Rhythm": "ритм",
    "SetAlarm": "настройка звонка", "Prove": "проверка", "Ready": "готово"
}


def duration(ms):
    minutes, seconds = divmod(int(ms) // 1000, 60)
    return f"{minutes:02}:{seconds:02}"


def describe(stage):
    return " / ".join(AREA.get(x, WATCH.get(x, STEP.get(x, x))) for x in stage.split("."))


def key_for(value):
    # Local exports carry the original random ID, while the collector stores its SHA-256.
    return hashlib.sha256(value.encode("ascii")).hexdigest() if len(value) == 32 else value


def history(row):
    """Native files contain objects. In the private table long timelines are gzip + base64."""
    steps = row.get("steps", [])
    if isinstance(steps, str):
        steps += row.get("continuation") or ""
        if steps.startswith("gzip:"):
            steps = gzip.decompress(base64.b64decode(steps[5:])).decode("utf-8")
        steps = json.loads(steps)
    for point in steps:
        if isinstance(point, dict):
            yield point["atMs"], point["step"], point["mistakes"]
        else:
            yield point


def load(paths, include_tests=False):
    """Ignore repeat imports and stale checkpoints. Never count an export as a new launch."""
    latest = {}
    browsers = {}
    for arg in paths:
        path = Path(arg)
        for file in sorted(path.glob("*.json")) if path.is_dir() else [path]:
            try:
                content = json.loads(file.read_text(encoding="utf-8-sig"))
            except (OSError, ValueError) as error:
                print(file, error, file=sys.stderr)
                continue
            if isinstance(content, dict):
                content = content.get("rows", [content])
            if not isinstance(content, list):
                continue
            for row in content:
                if not isinstance(row, dict) or not all(k in row for k in (
                        "id", "launch", "status", "elapsedMs", "stage", "stageAtMs", "updated", "started")):
                    continue
                if row.get("test") and not include_tests:
                    continue
                rank = (row["status"] in FINAL, row.get("sequence", 0), row["elapsedMs"], row["updated"])
                key = key_for(row["id"])
                # The local export can be newer than the matching server snapshot.
                code = row.pop("visitor", None)
                if isinstance(code, str) and re.fullmatch(r"[a-f0-9]{64}", code):
                    browsers[key] = code
                if key not in latest or rank > latest[key][0]:
                    latest[key] = rank, row
    for key, browser in browsers.items():
        latest[key][1]["visitor"] = browser
    return sorted((entry[1] for entry in latest.values()), key=lambda r: (r["started"], r["updated"]))


def visitor_report(rows, now, details=False, since=None):
    """A restart belongs to its original launch, even when it crosses midnight."""
    launches = defaultdict(list)
    for row in rows:
        launches[key_for(row["launch"])].append(row)
    grouped = defaultdict(list)
    unknown = 0
    for attempts in launches.values():
        codes = {r["visitor"] for r in attempts if r.get("visitor")}
        if len(codes) != 1:
            unknown += 1
            continue
        grouped[next(iter(codes))].append(attempts)

    print(f"Запусков с кодом браузера {len(launches)-unknown} · Без привязки {unknown}")
    if not grouped:
        print("Для подсчёта уникальных браузеров пока нет данных.")
        return
    today = datetime.fromtimestamp(now, MOSCOW).date()
    active = passed = repeats = next_day = eligible = new = returning = 0
    lines = []
    for number, visits in enumerate(grouped.values(), 1):
        starts = [datetime.fromtimestamp(v[0]["started"], MOSCOW) for v in visits]
        first = starts[0].date()
        attempts = [r for visit in visits for r in visit]
        wins = sum(r["status"] == "completed" for r in attempts)
        played = any(r.get("firstInputMs", -1) >= 0 for r in attempts)
        repeats += len(visits) > 1
        active += played
        passed += played and wins > 0
        # A partial second day would make the return rate appear lower in the morning.
        if first + timedelta(days=1) < today:
            eligible += 1
            next_day += any(d.date() == first + timedelta(days=1) for d in starts[1:])
        if since and starts[-1] >= since:
            if starts[0] >= since:
                new += 1
            else:
                returning += 1
        if details:
            elapsed = sum(r["elapsedMs"] for r in attempts)
            lines.append(f"  №{number} · {starts[0]:%d.%m.%Y %H:%M} → {starts[-1]:%d.%m.%Y %H:%M}"
                         f" · запусков {len(visits)} · смен {len(attempts)} · пройдено {wins}"
                         f" · {duration(elapsed)}" + ("" if played else " · без действий"))
    print(f"Уникальных браузеров {len(grouped)} · С действиями {active} · "
          f"Запускали один раз {len(grouped)-repeats} · Запускали повторно {repeats}")
    if active:
        print(f"Прошли хотя бы раз среди игравших {passed}/{active} ({100 * passed / active:.1f}%)")
    if eligible:
        print(f"Повторный запуск на следующий день {next_day}/{eligible} "
              f"({100 * next_day / eligible:.1f}%, только полные дни по МСК)")
    if since:
        print(f"С {since:%d.%m.%Y %H:%M} МСК · Впервые в журнале {new} · Уже были раньше {returning}")
    if details:
        print("Браузеры по первому и последнему запуску (МСК)")
        print(*lines, sep="\n")


def report(rows, now, timeline=False, visitors=False, since=None):
    total = len(rows)
    launches = len({key_for(r["launch"]) for r in rows})
    complete = [r["elapsedMs"] for r in rows if r["status"] == "completed"]
    engaged = sum(r.get("firstInputMs", -1) >= 0 for r in rows)
    print(f"Запусков {launches} · Смен {total} · С действиями {engaged} · Без действий {total-engaged}")
    if not rows:
        return
    visitor_report(rows, now, visitors, since)
    print(f"Пройдено {len(complete)}/{total} ({100 * len(complete) / total:.1f}%) · "
          f"Начато заново до финала {sum(r['status']=='restart' for r in rows)}")
    if complete:
        print(f"Прохождение   медиана {duration(median(complete))} · среднее {duration(mean(complete))}"
              f" · от {duration(min(complete))} до {duration(max(complete))}")
    catches = Counter(r.get("outcome") for r in rows)
    print(f"Поймали {catches['CaughtCleanly']} · Уронили {catches['DroppedAndDamaged']}")
    exits = Counter()
    longest = Counter()
    print("\nПоследняя запись (UTC) · Статус · В игре · На этапе · Выдано · Этап")
    for row in rows:
        status = row["status"]
        elapsed = row["elapsedMs"]
        stamp = datetime.fromtimestamp(row["updated"], timezone.utc).strftime("%Y-%m-%d %H:%M:%S")
        reason = REASONS.get(status, status)
        if status == "running" and now - row.get("received", row["updated"]) > 30:
            reason = "нет связи ≈"
        if status == "left" or status in FINAL and status != "completed":
            exits[row["stage"]] += 1
        print(f"{stamp} · {reason} · {duration(elapsed)} · {duration(elapsed-row['stageAtMs'])} · "
              f"{row.get('served',0)}/{row.get('total','?')} · {describe(row['stage'])}"
              f" · {row.get('control','?')} · ошибок {row.get('mistakes',0)}")
        try:
            trace = list(history(row))
        except (ValueError, KeyError, TypeError, OSError, EOFError):
            print("  История этапов обрезана, показана сводка.", file=sys.stderr)
            continue
        if timeline:
            print("  Действий", row.get("actions",0), "· пауз", row.get("pauses",0),
                  "· инструмент", row.get("tool","—"), "· ракурс", row.get("view","—"))
        trace.append((elapsed, "", row.get("mistakes",0)))
        times = Counter()
        for (start, name, errors), (end, _, after) in zip(trace, trace[1:]):
            if name.startswith("Repair."):
                times[name] += end-start
            if timeline:
                print(f"  {duration(start)}  +{(end-start)/1000:5.1f} с  {describe(name)}"
                      + (f"  ошибок +{after-errors}" if after > errors else ""))
        if times:
            longest[times.most_common(1)[0][0]] += 1
    for heading, counts in [("На чём вышли или перезапустили", exits),
                            ("Где провели больше всего времени в ремонте", longest)]:
        if counts:
            print("\n" + heading + " (смен)")
            for stage, count in counts.most_common(5):
                print(f"  {count:3}  {describe(stage)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", nargs="*", help="JSON files or a directory of saved shifts")
    parser.add_argument("--steps", action="store_true", help="print the individual timelines")
    parser.add_argument("--visitors", action="store_true", help="also list visits by browser without exposing IDs")
    parser.add_argument("--since", type=datetime.fromisoformat,
                        help="count new and returning browsers since YYYY-MM-DD or YYYY-MM-DDTHH:MM (Moscow time)")
    parser.add_argument("--include-tests", action="store_true", help="include marked web QA runs")
    args = parser.parse_args()
    default = Path(os.environ.get("USERPROFILE", Path.home())) / "AppData/LocalLow/Mandragora/CLOCK WORK/Shifts"
    if not args.files and not default.is_dir():
        parser.error("Укажите файл выгрузки или папку с записями смен.")
    since = args.since
    if since:
        since = since.astimezone(MOSCOW) if since.tzinfo else since.replace(tzinfo=MOSCOW)
    report(load(args.files or [default], args.include_tests), time.time(), args.steps, args.visitors, since)


if __name__ == "__main__":
    main()
