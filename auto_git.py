import subprocess
import time

from pathlib import Path
from threading import Lock

from watchdog.observers import Observer
from watchdog.events import FileSystemEventHandler


# =========================
# CONFIGURATION
# =========================

PROJECT_DIR = Path(__file__).resolve().parent

CHECK_INTERVAL = 1
DEBOUNCE_SECONDS = 1

COMMIT_PREFIX = "auto: update"

IGNORE_DIRS = {
    ".git",
    "__pycache__",
    "Library",
    "Temp",
    "Logs",
    "obj",
    "bin",
    ".vs",
    ".venv",
    "venv"
}

git_lock = Lock()

last_local_change = 0

# Output state
idle_displayed = False
last_local_state = False
last_remote_state = False


# =========================
# GIT
# =========================

def git(*args):

    try:
        return subprocess.run(
            ["git", *args],
            cwd=PROJECT_DIR,
            capture_output=True,
            text=True,
            timeout=120
        )

    except subprocess.TimeoutExpired:
        print("[error] git timeout")
        return None

    except Exception as error:
        print(f"[error] {error}")
        return None


# =========================
# LOCAL CHANGE DETECTION
# =========================

def has_local_changes():

    result = git(
        "status",
        "--porcelain"
    )

    if result is None or result.returncode != 0:
        return None

    return bool(result.stdout.strip())


# =========================
# COMMIT AND PUSH
# =========================

def commit_and_push():

    print("\n[git] local changes detected")

    add = git("add", "-A")

    if add is None or add.returncode != 0:
        print("[error] git add failed")

        if add:
            print(add.stderr)

        return False

    staged = git(
        "diff",
        "--cached",
        "--quiet"
    )

    if staged is None:
        return False

    if staged.returncode == 0:
        print("[git] nothing to commit")
        return True

    timestamp = time.strftime(
        "%Y-%m-%d %H:%M:%S"
    )

    message = f"{COMMIT_PREFIX} ({timestamp})"

    commit = git(
        "commit",
        "-m",
        message
    )

    if commit is None or commit.returncode != 0:
        print("[error] commit failed")

        if commit:
            print(commit.stderr)

        return False

    print("[git] commit successful")

    print("[git] pushing...")

    push = git("push")

    if push is None or push.returncode != 0:
        print("[error] push failed")

        if push:
            print(push.stderr)

        return False

    print("[git] push successful")

    return True


# =========================
# REMOTE CHANGE DETECTION
# =========================

def check_remote():

    fetch = git(
        "fetch",
        "--all",
        "--prune"
    )

    if fetch is None or fetch.returncode != 0:

        print("[error] fetch failed")

        if fetch:
            print(fetch.stderr)

        return None

    upstream = git(
        "rev-parse",
        "--abbrev-ref",
        "--symbolic-full-name",
        "@{upstream}"
    )

    if upstream is None or upstream.returncode != 0:
        print("[error] upstream not configured")
        return None

    behind = git(
        "rev-list",
        "--count",
        "HEAD..@{upstream}"
    )

    if behind is None or behind.returncode != 0:
        return None

    remote_changes = int(
        behind.stdout.strip() or 0
    )

    if remote_changes > 0:

        print(
            f"\n[git] {remote_changes} remote "
            "commit(s) detected"
        )

        pull = git(
            "pull",
            "--rebase",
            "--autostash"
        )

        if pull is None or pull.returncode != 0:

            print("[error] pull failed")

            if pull:
                print(pull.stderr)

            return None

        print("[git] pull successful")

        return True

    return False


# =========================
# FILE WATCHER
# =========================

class ProjectWatcher(FileSystemEventHandler):

    def should_ignore(self, path):

        try:

            relative = Path(path).relative_to(
                PROJECT_DIR
            )

            return any(
                part in IGNORE_DIRS
                for part in relative.parts
            )

        except ValueError:

            return True

    def on_any_event(self, event):

        global last_local_change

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

        last_local_change = time.monotonic()


# =========================
# MAIN LOOP
# =========================

def main():

    global last_local_change
    global idle_displayed
    global last_local_state
    global last_remote_state

    check = git(
        "rev-parse",
        "--show-toplevel"
    )

    if check is None or check.returncode != 0:
        print("[error] not a git repository")
        raise SystemExit(1)

    actual_root = Path(
        check.stdout.strip()
    ).resolve()

    if actual_root != PROJECT_DIR.resolve():
        print("[error] script must be in project root")
        raise SystemExit(1)

    print("================================")
    print("         AUTO GIT SYNC")
    print("================================")
    print(f"Project : {PROJECT_DIR}")
    print(f"Interval: {CHECK_INTERVAL}s")
    print("Local   : COMMIT + PUSH")
    print("Remote  : FETCH + PULL")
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

            if not git_lock.acquire(blocking=False):
                time.sleep(CHECK_INTERVAL)
                continue

            try:

                # =====================
                # CHECK LOCAL
                # =====================

                local_changes = has_local_changes()

                if local_changes is None:
                    time.sleep(CHECK_INTERVAL)
                    continue

                if local_changes:

                    idle_displayed = False

                    elapsed = (
                        time.monotonic()
                        - last_local_change
                    )

                    if elapsed >= DEBOUNCE_SECONDS:

                        success = commit_and_push()

                        if success:
                            last_local_change = 0
                            last_local_state = False

                else:

                    last_local_state = False

                    # =====================
                    # CHECK REMOTE
                    # =====================

                    remote_changes = check_remote()

                    if remote_changes is None:
                        idle_displayed = False

                    elif remote_changes:

                        idle_displayed = False
                        last_remote_state = True

                    else:

                        last_remote_state = False

                        # =====================
                        # IDLE OUTPUT
                        # =====================

                        if not idle_displayed:

                            print(
                                "\n[git] no changes detected"
                            )

                            idle_displayed = True

            finally:

                git_lock.release()

            time.sleep(CHECK_INTERVAL)

    except KeyboardInterrupt:

        print("\n[system] stopping...")

        observer.stop()
        observer.join()

        print("[system] stopped")


# =========================
# ENTRY POINT
# =========================

if __name__ == "__main__":
    main()
