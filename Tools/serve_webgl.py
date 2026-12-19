"""Local, standard-library WebGL preview for The Last Minute."""

import argparse
import functools
import gzip
import ipaddress
import socket
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import re
import sys
import threading
from urllib.request import build_opener, ProxyHandler
import webbrowser


class UnityFiles(SimpleHTTPRequestHandler):
    def log_message(self, fmt, *args):
        if len(args) > 1 and str(args[1]) not in ("200", "304"):
            super().log_message(fmt, *args)

    def guess_type(self, filename):
        filename = str(filename).removesuffix(".unityweb")
        if filename.endswith(".wasm"):
            return "application/wasm"
        if filename.endswith(".js"):
            return "application/javascript"
        if filename.endswith(".data"):
            return "application/octet-stream"
        return super().guess_type(filename)

    def send_head(self):
        path = Path(self.translate_path(self.path)).resolve()
        root = Path(self.directory).resolve()
        if not path.is_relative_to(root) or (path != root and path.is_dir()):
            self.send_error(404)
            return None
        self.packed = path.suffix == ".unityweb" and path.is_file()
        self.video_remaining = None
        self.video_file = path.suffix.lower() == ".mp4" and path.is_file()
        if self.video_file:
            requested = self.headers.get("Range", "")
            match = re.fullmatch(r"bytes=(\d*)-(\d*)", requested)
            if match and (match[1] or match[2]):
                size = path.stat().st_size
                if match[1]:
                    start = int(match[1])
                    finish = min(size - 1, int(match[2])) if match[2] else size - 1
                else:
                    start = max(0, size - int(match[2]))
                    finish = size - 1
                if start > finish or start >= size:
                    self.send_response(416)
                    self.send_header("Content-Range", f"bytes */{size}")
                    self.send_header("Content-Length", "0")
                    self.end_headers()
                    return None
                try:
                    stream = path.open("rb")
                except OSError:
                    self.send_error(404)
                    return None
                stream.seek(start)
                self.video_remaining = finish - start + 1
                self.send_response(206)
                self.send_header("Content-Type", "video/mp4")
                self.send_header("Content-Length", str(self.video_remaining))
                self.send_header("Content-Range", f"bytes {start}-{finish}/{size}")
                self.end_headers()
                return stream
        return super().send_head()

    def end_headers(self):
        if getattr(self, "packed", False):
            self.send_header("Content-Encoding", "gzip")
        if getattr(self, "video_file", False):
            self.send_header("Accept-Ranges", "bytes")
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def copyfile(self, source, outputfile):
        remaining = self.video_remaining
        if remaining is None:
            return super().copyfile(source, outputfile)
        try:
            while remaining:
                data = source.read(min(remaining, 64 * 1024))
                if not data:
                    break
                outputfile.write(data)
                remaining -= len(data)
        except (BrokenPipeError, ConnectionResetError):
            # Changing a channel cancels the previous video request.
            pass


def check_build(root, base):
    """Check compression and payload via HTTP, including the WebAssembly header."""
    urlopen = build_opener(ProxyHandler({})).open
    with urlopen(base, timeout=12) as request:
        page = request.read().decode("utf-8")
    for suffix in ("loader.js", "framework.js.unityweb", "wasm.unityweb", "data.unityweb"):
        path = next((root / "Build").glob("*." + suffix))
        if path.name not in page:
            raise RuntimeError("The launcher does not refer to " + path.name)
        with urlopen(base + "Build/" + path.name, timeout=15) as request:
            data = request.read()
            if path.suffix == ".unityweb":
                if request.headers.get("Content-Encoding") != "gzip":
                    raise RuntimeError("Missing encoding on " + path.name)
                data = gzip.decompress(data)
            if not data:
                raise RuntimeError("Empty file " + path.name)
            if suffix.startswith("wasm") and (
                data[:4] != b"\x00asm" or request.headers.get_content_type() != "application/wasm"
            ):
                raise RuntimeError("Invalid WebAssembly response")
            print(f"OK  {path.name}  {len(data):,} bytes decoded")


def local_address(selection):
    """Choose one private adapter. Local preview remains loopback-only by default."""
    if selection is None:
        return "127.0.0.1"
    ranges = tuple(map(ipaddress.ip_network, ("192.168.0.0/16", "10.0.0.0/8", "172.16.0.0/12")))
    if selection == "auto":
        try:
            addresses = socket.getaddrinfo(socket.gethostname(), None, socket.AF_INET, socket.SOCK_STREAM)
            candidates = list(dict.fromkeys(entry[4][0] for entry in addresses))
        except OSError:
            candidates = []
    else:
        candidates = [selection]
    private = []
    for subnet in ranges:
        for host in candidates:
            try:
                if ipaddress.IPv4Address(host) in subnet:
                    private.append(host)
            except ValueError:
                continue
    if not private:
        sys.exit("No private IPv4 address found. Connect to Wi-Fi or specify --lan followed by your PC's Wi-Fi IPv4 address.")
    if len(private) > 1:
        print("More than one network found. To choose another, run with --lan ADDRESS. Options:", *private)
    return private[0]


def main():
    base = Path(__file__).resolve().parent.parent
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=base / "Builds" / "WebGL")
    parser.add_argument("--port", type=int, default=1927)
    parser.add_argument("--no-browser", action="store_true")
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--lan", nargs="?", const="auto", metavar="ADDRESS",
                        help="Share this build on one private IPv4 adapter for a phone on trusted Wi-Fi.")
    args = parser.parse_args()
    root = args.root.resolve()
    if not (root / "index.html").is_file():
        sys.exit(f"Could not find {root}/index.html. Build the WebGL player first.")
    handler = functools.partial(UnityFiles, directory=str(root))
    host = local_address(None if args.check else args.lan)
    try:
        server = ThreadingHTTPServer((host, 0 if args.check else args.port), handler)
    except OSError:
        server = ThreadingHTTPServer((host, 0), handler)
    url = f"http://{host}:{server.server_port}/"
    with server:
        print("The Last Minute  " + url, flush=True)
        if args.check:
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            try:
                check_build(root, url)
            finally:
                server.shutdown()
            return
        print("Keep this window open while playing. Press Ctrl+C to stop.", flush=True)
        if args.lan:
            print("Open the address above on your phone on the same trusted Wi-Fi network.", flush=True)
        if not args.no_browser and not args.lan:
            webbrowser.open(url)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
