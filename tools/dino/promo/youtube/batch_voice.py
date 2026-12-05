"""Slice 435 item 9: speaks the YouTube card lines through the Gemini Batch API instead of one request per line.

    node voice-lines.mjs --book all --lang all > ../../../../tmp/lines.json
    python batch_voice.py --lines ../../../../tmp/lines.json [--dry-run] [--state <file>] [--chunk 200] [--wait-minutes 60]

Same input, voices, styles, accent lines and output files as make_voice.py (voice/<lang>/<key>.m4a, an existing file is kept), but every missing line goes into
batch jobs built with premade-audio's batch.py helpers (Slice 246): batch jobs are not counted against the 100-requests-a-day cap of gemini-3.8-flash-tts, so the
daily cap is never a reason to wait. Only a 429 (the monthly spending cap) or an auth error stops the run.

The submitted batch names are written to a state file (default tmp/youtube-voice-batch-state.json, git-ignored) before polling; a rerun polls them instead of submitting
again, and a submit whose answer was lost is looked up by its display name first. If the wait runs out (exit 8) rerun the same command. A line that failed inside a
succeeded job is a FAIL line and is requested again by the next run, up to MAX_KEY_ATTEMPTS (2) failures per line, counted in the state file's "attempts"
(delete a key there to try it once more).
"""
import argparse
import json
import os
import subprocess
import sys
import tempfile
import time
import urllib.parse
import uuid

import make_voice
from make_voice import EXIT_FAILED, EXIT_NO_FFMPEG, EXIT_NO_KEY, EXIT_OK, EXIT_QUOTA
from adapter_base import HttpError, Request
from adapter_gemini import BATCH_BASE, MODEL, Gemini
from batch import (LIST_MAX_PAGES, LIST_PAGE_SIZE, LISTING_TOKEN_KEY, batch_body, batch_request, checked_batch, chunk_entries, entry_audio,
                   is_final, job_entries, job_succeeded, listed_display_name, listing_items, state_name)

encode = make_voice.encode
STATE_FILE = os.path.join(make_voice.REPO_ROOT, "tmp", "youtube-voice-batch-state.json")
EXIT_PENDING = 8  # as batch.py EXIT_BATCH_PENDING: the wait ran out with a batch still running
EXIT_REFUSED = 9  # as batch.py EXIT_BATCH_REFUSED: HTTP 400 on submit
DEFAULT_CHUNK = 200
DEFAULT_POLL_SECONDS = 20.0
DEFAULT_WAIT_MINUTES = 60.0
HTTP_REFUSED = (400, 401, 403)
HTTP_POLL_REFUSED = (401, 403)  # a poll the key is not allowed to make: stop, never retry
HTTP_JOB_GONE = (404, 410)
DISPLAY_ID_LENGTH = 8
MAX_KEY_ATTEMPTS = 2  # as batch.py: a line that failed this often inside succeeded jobs is not requested (and paid for) again


def line_key(line):
    """The batch entry's key and the log name of a line."""
    return f"{line['language']}/{line['key']}"


def plan_lines(lines, voice_folder, log):
    """(todo, failed): todo = {key: (line, voice, style)} for every line with no clip yet; failed counts lines with no narrator (a FAIL line each)."""
    todo, failed = {}, 0
    for line in lines:
        key = line_key(line)
        if os.path.isfile(make_voice.target_path(line, voice_folder)):
            log(f"keep {key}: already made")
            continue
        try:
            voice, style = make_voice.narrator_delivery(make_voice.book_for(line), line["language"])
        except make_voice.DELIVERY_ERRORS as error:
            log(f"FAIL {key}: no narrator for {make_voice.book_for(line)}: {error!r}")
            failed += 1
            continue
        todo[key] = (line, voice, style)
    return todo, failed


def build_entries(todo):
    """[(key, generateContent body)], the shape batch.chunk_entries and batch.batch_body take."""
    return [(key, batch_request(line["text"], voice, style)) for key, (line, voice, style) in todo.items()]


class VoiceBatch:
    def __init__(self, adapter, state_path, ffmpeg, voice_folder=None, log=print, sleep=time.sleep, clock=time.monotonic,
                 chunk=DEFAULT_CHUNK, poll_seconds=DEFAULT_POLL_SECONDS, wait_minutes=DEFAULT_WAIT_MINUTES):
        self.adapter, self.state_path, self.ffmpeg, self.voice_folder, self.log = adapter, state_path, ffmpeg, voice_folder, log
        self.sleep, self.clock, self.chunk = sleep, clock, max(1, chunk)
        self.poll_seconds, self.wait_seconds = poll_seconds, wait_minutes * 60
        self.failed = 0
        self.attempts = {}

    # ---- transport -----------------------------------------------------------------------------------------------------------------

    def call(self, method, url, body=None):
        data = json.dumps(body, ensure_ascii=False).encode("utf8") if body is not None else None
        raw, _ = self.adapter.transport(Request(url, {"x-goog-api-key": self.adapter.key(), "Content-Type": "application/json"}, data, method))
        return json.loads(raw)

    def submit(self, entries, display_name):
        return self.call("POST", f"{BATCH_BASE}/models/{MODEL}:batchGenerateContent", batch_body(entries, display_name))["name"]

    def fetch(self, name):
        return self.call("GET", f"{BATCH_BASE}/{urllib.parse.quote(name, safe='/')}")

    def find_by_display_name(self, display_name):
        """The account's batch with this display name, or ''; a listing that cannot be read raises (never taken for 'not found')."""
        token = ""
        for _ in range(LIST_MAX_PAGES):
            listing = self.call("GET", f"{BATCH_BASE}/batches?pageSize={LIST_PAGE_SIZE}" + (f"&pageToken={urllib.parse.quote(token)}" if token else ""))
            for item in listing_items(listing):
                if listed_display_name(item) == display_name:
                    return item["name"]
            token = listing.get(LISTING_TOKEN_KEY) or ""
            if not token:
                return ""
        raise ValueError(f"the batches listing has more than {LIST_MAX_PAGES} pages; {display_name} was not found in the ones read")

    # ---- state file ----------------------------------------------------------------------------------------------------------------

    def read_state(self):
        """{"batches": [{"name", "keys"}], "intent": {"display_name", "keys"} or None}. Only a missing file is empty; an unreadable one raises (its batches are paid for)."""
        if not os.path.exists(self.state_path):
            return {"batches": [], "intent": None}
        with open(self.state_path, encoding="utf8") as f:
            data = json.load(f)
        batches = [checked_batch(entry) for entry in data["batches"]]
        intent = data.get("intent")
        if intent is not None:
            checked_batch(intent, name_key="display_name")
        self.attempts = {str(key): int(count) for key, count in (data.get("attempts") or {}).items()}
        return {"batches": batches, "intent": intent}

    def save_state(self, batches, intent=None):
        if not batches and not intent and not self.attempts:
            if os.path.isfile(self.state_path):
                os.remove(self.state_path)
            return
        os.makedirs(os.path.dirname(self.state_path) or ".", exist_ok=True)
        data = {"batches": batches, **({"intent": intent} if intent else {}), **({"attempts": self.attempts} if self.attempts else {})}
        with open(self.state_path + ".tmp", "w", encoding="utf8") as f:
            json.dump(data, f, indent=1)
        os.replace(self.state_path + ".tmp", self.state_path)

    # ---- the run -------------------------------------------------------------------------------------------------------------------

    def drop_capped(self, todo):
        """todo without the lines that already failed MAX_KEY_ATTEMPTS times inside a succeeded job (each is a FAIL line and is not requested, or paid for, again)."""
        kept = {}
        for key, value in todo.items():
            if self.attempts.get(key, 0) >= MAX_KEY_ATTEMPTS:
                self.log(f"FAIL {key}: failed {self.attempts[key]} times in succeeded batches; not requested again. Remove it from \"attempts\" in {self.state_path} to try once more")
                self.failed += 1
            else:
                kept[key] = value
        return kept

    def fail_key(self, key, reason):
        """A FAIL line for a key whose job succeeded; counted toward MAX_KEY_ATTEMPTS."""
        self.log(f"FAIL {key}: {reason}")
        self.failed += 1
        self.attempts[key] = self.attempts.get(key, 0) + 1

    def fail_batch(self, batch):
        """A whole job that failed or vanished: every one of its lines counts toward MAX_KEY_ATTEMPTS, as a per-line failure does."""
        self.failed += len(batch["keys"])
        for key in batch["keys"]:
            self.attempts[key] = self.attempts.get(key, 0) + 1

    def forget_made(self, todo, state):
        """Drops attempt counts of lines whose clip now exists (they are no longer in todo) and saves the state when that changed it."""
        stale = [key for key in self.attempts if key not in todo]
        for key in stale:
            del self.attempts[key]
        if stale:
            self.save_state(state["batches"], state["intent"])

    def run(self, todo):
        """Submits the missing lines, polls every pending batch and writes the clips. Returns an exit code."""
        try:
            state = self.read_state()
        except (OSError, ValueError, KeyError, TypeError) as error:
            self.log(f"stopped: the state file {self.state_path} is not usable ({type(error).__name__}: {error}); nothing is submitted. Fix or move it, then rerun")
            return EXIT_FAILED
        self.forget_made(todo, state)
        todo = self.drop_capped(todo)
        if not todo and not state["batches"] and not state["intent"]:
            return EXIT_FAILED if self.failed else EXIT_OK  # nothing to send or poll: no key needed
        if self.adapter.missing():
            self.log(f"skipped: no key ({', '.join(self.adapter.missing())}); nothing sent")
            return EXIT_NO_KEY
        try:
            pending = self.resolve_intent(state)
            covered = {key for batch in pending for key in batch["keys"]}
            fresh = [entry for entry in build_entries(todo) if entry[0] not in covered]
            pending += self.submit_all(fresh, pending)
            self.poll_all(pending, todo)
        except StopRun as stop:
            self.log(str(stop))
            return stop.code
        except (OSError, ValueError, KeyError, TypeError, AttributeError) as error:
            self.log(f"stopped: an answer or the saved state had an unexpected shape ({type(error).__name__}: {error}); the state file {self.state_path} is kept, so rerun")
            return EXIT_FAILED
        return EXIT_FAILED if self.failed else EXIT_OK

    def resolve_intent(self, state):
        """A submit that was started and whose answer was lost is looked up by display name before anything is sent again."""
        pending, intent = state["batches"], state["intent"]
        if intent:
            try:
                name = self.find_by_display_name(intent["display_name"])
            except (HttpError, OSError, ValueError) as error:
                raise StopRun(f"an earlier submit ({intent['display_name']}) may have gone through and the batch list could not be read ({error}); nothing is submitted again, rerun", EXIT_FAILED) from error
            if name:
                self.log(f"the earlier submit {intent['display_name']} was created as {name}; polling it")
                pending.append({"name": name, "keys": list(intent["keys"])})
            else:
                self.log(f"the earlier submit {intent['display_name']} is not in the account's batches; submitting its lines again")
        self.save_state(pending)
        return pending

    def submit_all(self, entries, pending):
        added = []
        for chunk in chunk_entries(entries, self.chunk):
            display_name = f"yt-voice-{len(pending) + len(added) + 1}-{uuid.uuid4().hex[:DISPLAY_ID_LENGTH]}"
            keys = [key for key, _ in chunk]
            self.save_state(pending + added, {"display_name": display_name, "keys": keys})  # written before the POST
            name = self.submit_checked(chunk, display_name, pending + added)
            added.append({"name": name, "keys": keys})
            self.save_state(pending + added)
            self.log(f"submitted {name}: {len(chunk)} requests")
        return added

    def submit_checked(self, chunk, display_name, kept):
        try:
            return self.submit(chunk, display_name)
        except HttpError as error:
            if error.code == 429:
                self.save_state(kept)
                raise StopRun(f"batch submit hit a 429 ({error}); that is the spending cap, nothing waits it out", EXIT_QUOTA) from error
            if error.code in HTTP_REFUSED:
                self.save_state(kept)
                raise StopRun(f"batch submit refused, not retrying: {error}", EXIT_REFUSED if error.code == 400 else EXIT_QUOTA) from error
            raise StopRun(f"batch submit {display_name} failed ({error}); it may have been created, rerun to look for it", EXIT_FAILED) from error
        except (OSError, ValueError, KeyError) as error:
            raise StopRun(f"batch submit {display_name} got no usable answer ({type(error).__name__}: {error}); rerun to look for it", EXIT_FAILED) from error

    def poll_all(self, pending, todo):
        deadline = self.clock() + self.wait_seconds
        while pending:
            for batch in list(pending):
                if self.poll_one(batch, todo):
                    pending.remove(batch)
                    self.save_state(pending)
            if not pending:
                return
            if self.clock() + self.poll_seconds > deadline:
                raise StopRun(f"still running after {self.wait_seconds / 60:g} min ({', '.join(b['name'] for b in pending)}); rerun the same command to resume", EXIT_PENDING)
            self.sleep(self.poll_seconds)

    def poll_one(self, batch, todo):
        """True when the batch is final and handled (its state entry can go)."""
        try:
            job = self.fetch(batch["name"])
        except HttpError as error:
            if error.code in HTTP_POLL_REFUSED:
                raise StopRun(f"polling {batch['name']} refused, not retrying: {error}", EXIT_QUOTA) from error
            if error.code in HTTP_JOB_GONE:
                self.log(f"FAIL {batch['name']} no longer exists ({error}); its {len(batch['keys'])} lines stay missing")
                self.fail_batch(batch)
                return True
            self.log(f"poll of {batch['name']} failed ({error}); trying again")
            return False
        except (OSError, ValueError) as error:
            self.log(f"poll of {batch['name']} failed ({type(error).__name__}: {error}); trying again")
            return False
        if not is_final(job):
            self.log(f"{batch['name']}: {state_name(job) or 'running'}")
            return False
        if not job_succeeded(job):
            self.log(f"FAIL {batch['name']} ended {state_name(job) or 'with no state and no results'}; its {len(batch['keys'])} lines stay missing")
            self.fail_batch(batch)
            return True
        self.save_results(batch, job, todo)
        return True

    def save_results(self, batch, job, todo):
        """One clip per result entry; a key with an error, no audio or no result is a FAIL line (the next run requests it again)."""
        wanted = set(batch["keys"])
        for entry in job_entries(job):
            key = (entry.get("metadata") or {}).get("key", "")
            if key not in wanted:
                self.log(f"result for an unknown key {key!r} ignored")
                continue
            if key not in todo:
                wanted.discard(key)  # made another way, or held back by the attempt cap: not a failure of this batch
                self.log(f"result for {key!r} ignored (no longer wanted)")
                continue
            wanted.discard(key)
            self.write_clip(key, todo[key][0], entry)
        for key in sorted(wanted):
            self.fail_key(key, "no result returned")

    def write_clip(self, key, line, entry):
        try:
            wav = entry_audio(entry)
        except ValueError as error:
            self.fail_key(key, str(error))
            return
        out = make_voice.target_path(line, self.voice_folder)
        os.makedirs(os.path.dirname(out), exist_ok=True)
        with tempfile.TemporaryDirectory() as scratch:
            path = os.path.join(scratch, "clip.wav")
            with open(path, "wb") as f:
                f.write(wav)
            try:
                encode.to_m4a(self.ffmpeg, path, out)
            except (encode.EncodeError, OSError, subprocess.SubprocessError) as error:  # SilentClipError is an EncodeError; ffprobe/ffmpeg failures are SubprocessErrors
                self.fail_key(key, f"encoding failed: {error}")
                return
        self.attempts.pop(key, None)
        self.log(f"made {key}")


class StopRun(Exception):
    """The run ends now with `code`; the message says why."""

    def __init__(self, message, code):
        super().__init__(message)
        self.code = code


def run(lines, adapter, ffmpeg, state_path=STATE_FILE, dry_run=False, log=print, voice_folder=None, **options):
    """Plans the lines, then (unless dry_run) batches them. The worst exit code wins; a line with no narrator counts as a failure."""
    todo, failed = plan_lines(lines, voice_folder, log)
    if dry_run:
        for key, (_, voice, _) in todo.items():
            log(f"would batch {key} with {voice}")
        return EXIT_FAILED if failed else EXIT_OK
    code = VoiceBatch(adapter, state_path, ffmpeg, voice_folder, log, **options).run(todo)
    return max(code, EXIT_FAILED if failed else EXIT_OK)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Speak the YouTube card lines through the Gemini Batch API.")
    parser.add_argument("--lines", required=True, help="JSON from voice-lines.mjs")
    parser.add_argument("--dry-run", action="store_true", help="list what would be batched; sends nothing")
    parser.add_argument("--state", default=STATE_FILE, help="the batch state file")
    parser.add_argument("--chunk", type=int, default=DEFAULT_CHUNK, help="requests per batch job")
    parser.add_argument("--wait-minutes", type=float, default=DEFAULT_WAIT_MINUTES, help="how long to poll before stopping with exit 8")
    args = parser.parse_args(argv)
    with open(args.lines, encoding="utf8") as f:
        lines = json.load(f)
    try:
        make_voice.check_lines(lines)
    except ValueError as error:
        print(f"bad lines file {args.lines}: {error}")
        return EXIT_FAILED
    ffmpeg = encode.find_ffmpeg()
    if not ffmpeg and not args.dry_run:
        print("ffmpeg not found (PATH or $FFMPEG)")
        return EXIT_NO_FFMPEG
    return run(lines, Gemini(), ffmpeg, args.state, args.dry_run, chunk=args.chunk, wait_minutes=args.wait_minutes)


if __name__ == "__main__":
    sys.exit(main())
