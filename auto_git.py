import subprocess
import time
from pathlib import Path
from threading import Timer, Lock
from watchdog.observers import Observer
from watchdog.events import FileSystemEventHandler

# =========================
# CONFIGURATION
# =========================

PROJECT_DIR = Path(r"/home/syamsul_kece/Documents/Projects/Beyond-the-fall")

DEBOUNCE_SECONDS = 1
POLL_INTERVAL = 1

COMMIT_PREFIX = "auto: update"

IGNORE_DIRS = {
    ".git",
    "__pycache__",
    "Library",
    "Temp",
    "Logs",
    "obj",
    "bin",
    ".vs"
}

# =========================
# GIT
# =========================

def git(*args):
    return subprocess.run(
        ["git", *args],
        cwd=PROJECT_DIR,
        capture_output=True,
        text=True
    )


def commit_and_push():
    print("\n[git] checking changes...")

    status = git("status", "--porcelain")

    if status.returncode != 0:
        print("[error]", status.stderr)
        return

    if not status.stdout.strip():
        print("[git] no changes detected")
        return

    add = git("add", "-A")

    if add.returncode != 0:
        print("[error]", add.stderr)
        return

    timestamp = time.strftime("%Y-%m-%d %H:%M:%S")
    message = f"{COMMIT_PREFIX} ({timestamp})"

    commit = git("commit", "-m", message)

    if commit.returncode != 0:
        print("[error]", commit.stderr)
        return

    print("[git] commit successful")

    push = git("push")

    if push.returncode != 0:
        print("[error] push failed:")
        print(push.stderr)
        return

    print("[git] push successful")


# =========================
# FILE WATCHER
# =========================

class ProjectWatcher(FileSystemEventHandler):

    def __init__(self):
        self.timer = None
        self.lock = Lock()

    def should_ignore(self, path):
        try:
            relative = Path(path).relative_to(PROJECT_DIR)
            return any(
                part in IGNORE_DIRS
                for part in relative.parts
            )
        except ValueError:
            return True

    def on_any_event(self, event):
        if event.is_directory:
            return

        if self.should_ignore(event.src_path):
            return

        if event.event_type not in {
            "modified",
            "created",
            "deleted",
            "moved"
        }:
            return

        print(f"[watcher] {event.event_type}: {event.src_path}")

        with self.lock:
            if self.timer:
                self.timer.cancel()

            self.timer = Timer(
                DEBOUNCE_SECONDS,
                commit_and_push
            )

            self.timer.start()


# =========================
# MAIN
# =========================

if __name__ == "__main__":

    if not (PROJECT_DIR / ".git").exists():
        print("[error] project is not a git repository")
        raise SystemExit(1)

    print("================================")
    print("       AUTO GIT WATCHER")
    print("================================")
    print(f"Project: {PROJECT_DIR}")
    print(f"Debounce: {DEBOUNCE_SECONDS}s")
    print("Status: RUNNING")
    print("Press CTRL+C to stop")
    print("================================")

    observer = Observer()

    handler = ProjectWatcher()

    observer.schedule(
        handler,
        str(PROJECT_DIR),
        recursive=True
    )

    observer.start()

    try:
        while True:
            time.sleep(POLL_INTERVAL)

    except KeyboardInterrupt:
        observer.stop()
        print("\n[watcher] stopped")

    observer.join()
