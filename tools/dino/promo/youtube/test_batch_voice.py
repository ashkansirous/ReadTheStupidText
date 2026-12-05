"""Offline tests for batch_voice.py: a fake transport stands in for the Batch API; no key, no network, no ffmpeg run. python -I -W error -m unittest discover -s tools/dino/promo/youtube -p "test_*.py" """
import base64
import io
import json
import os
import sys
import tempfile
import unittest
import wave

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import batch_voice  # noqa: E402
from adapter_base import HttpError  # noqa: E402

LINES = [
    {"language": "en", "key": "grown-ups", "text": "Grown-ups: more stories.", "book": None},
    {"language": "fa", "key": "title-lion-and-mouse", "text": "x", "book": "lion-and-mouse"},
]
KEYS = ["en/grown-ups", "fa/title-lion-and-mouse"]


def wav_b64():
    out = io.BytesIO()
    with wave.open(out, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(24000)
        w.writeframes(b"\x10\x20" * 100)
    return base64.b64encode(out.getvalue()).decode()


def good(key):
    return {"metadata": {"key": key}, "response": {"candidates": [{"content": {"parts": [{"inlineData": {"data": wav_b64()}}]}}]}}


class FakeAdapter:
    """Records every request; `jobs` maps a batch name to the job JSON the GET answers; `submit_error` is raised by the POST."""

    def __init__(self, jobs=None, submit_error=None, listing=None):
        self.jobs, self.submit_error, self.listing = jobs or {}, submit_error, listing or {}
        self.requests = []

    def key(self):
        return "k"

    def missing(self):
        return []

    def transport(self, request):
        self.requests.append(request)
        if request.method == "POST":
            if self.submit_error:
                raise self.submit_error
            return json.dumps({"name": "batches/one"}).encode(), "application/json"
        if "/batches?" in request.url:
            return json.dumps(self.listing).encode(), "application/json"
        return json.dumps(self.jobs[request.url.rsplit("/v1beta/", 1)[1]]).encode(), "application/json"

    def posts(self):
        return [r for r in self.requests if r.method == "POST"]


def done(*entries):
    return {"metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": {"inlinedResponses": {"inlinedResponses": list(entries)}}}


class BatchVoiceTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.state = os.path.join(self.folder.name, "state.json")
        self.logs = []
        self.encoded = []
        self.original = batch_voice.encode.to_m4a
        batch_voice.encode.to_m4a = lambda ffmpeg, wav, out: (self.encoded.append(out), open(out, "wb").close())

    def tearDown(self):
        batch_voice.encode.to_m4a = self.original
        self.folder.cleanup()

    def run_batch(self, adapter, lines=LINES, **options):
        voices = os.path.join(self.folder.name, "voice")
        return batch_voice.run(lines, adapter, "ffmpeg", self.state, log=self.logs.append, voice_folder=voices, sleep=lambda _: None, **options)

    def test_every_missing_line_goes_in_one_batch_job_and_the_clips_are_written(self):
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_OK)
        self.assertEqual(len(adapter.posts()), 1)
        body = json.loads(adapter.posts()[0].body)
        items = body["batch"]["input_config"]["requests"]["requests"]
        self.assertEqual([i["metadata"]["key"] for i in items], KEYS)
        self.assertEqual(len(self.encoded), 2)
        self.assertFalse(os.path.exists(self.state))  # nothing pending: the state file goes away

    def test_the_request_carries_the_narrator_voice_and_the_accent_line(self):
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.run_batch(adapter)
        items = json.loads(adapter.posts()[0].body)["batch"]["input_config"]["requests"]["requests"]
        fa = items[1]["request"]
        self.assertEqual(fa["generationConfig"]["speechConfig"]["voiceConfig"]["prebuiltVoiceConfig"]["voiceName"], "Hali")
        self.assertTrue(fa["contents"][0]["parts"][0]["speech_metadata"]["style"].endswith("standard Tehrani accent"))

    def test_existing_clips_are_kept_and_not_batched(self):
        path = batch_voice.make_voice.target_path(LINES[0], os.path.join(self.folder.name, "voice"))
        os.makedirs(os.path.dirname(path))
        open(path, "wb").close()
        adapter = FakeAdapter({"batches/one": done(good(KEYS[1]))})
        self.run_batch(adapter)
        items = json.loads(adapter.posts()[0].body)["batch"]["input_config"]["requests"]["requests"]
        self.assertEqual([i["metadata"]["key"] for i in items], [KEYS[1]])

    def test_nothing_missing_sends_nothing(self):
        adapter = FakeAdapter()
        with tempfile.TemporaryDirectory() as voices:
            for line in LINES:
                path = batch_voice.make_voice.target_path(line, voices)
                os.makedirs(os.path.dirname(path), exist_ok=True)
                open(path, "wb").close()
            code = batch_voice.run(LINES, adapter, "ffmpeg", self.state, log=self.logs.append, voice_folder=voices)
        self.assertEqual(code, batch_voice.EXIT_OK)
        self.assertEqual(adapter.requests, [])

    def test_lines_are_split_into_chunks(self):
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.run_batch(adapter, chunk=1)
        self.assertEqual(len(adapter.posts()), 2)

    def test_a_result_with_an_error_is_a_fail_line_and_the_exit_is_failed(self):
        adapter = FakeAdapter({"batches/one": done(good(KEYS[0]), {"metadata": {"key": KEYS[1]}, "error": {"code": 500}})})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertEqual(len(self.encoded), 1)
        self.assertTrue(any(line.startswith(f"FAIL {KEYS[1]}") for line in self.logs))

    def test_a_key_missing_from_the_results_is_a_fail_line(self):
        adapter = FakeAdapter({"batches/one": done(good(KEYS[0]))})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertIn(f"FAIL {KEYS[1]}: no result returned", self.logs)

    def test_a_failed_job_fails_its_lines(self):
        adapter = FakeAdapter({"batches/one": {"metadata": {"state": "BATCH_STATE_FAILED"}}})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertEqual(self.encoded, [])

    def test_the_wait_running_out_keeps_the_state_and_exits_pending(self):
        adapter = FakeAdapter({"batches/one": {"metadata": {"state": "BATCH_STATE_RUNNING"}}})
        ticks = iter(range(0, 100000, 1000))
        code = self.run_batch(adapter, clock=lambda: next(ticks), wait_minutes=1, poll_seconds=20)
        self.assertEqual(code, batch_voice.EXIT_PENDING)
        with open(self.state, encoding="utf8") as f:
            self.assertEqual(json.load(f)["batches"], [{"name": "batches/one", "keys": KEYS}])

    def test_a_rerun_polls_the_pending_batch_instead_of_submitting_again(self):
        with open(self.state, "w", encoding="utf8") as f:
            json.dump({"batches": [{"name": "batches/one", "keys": KEYS}]}, f)
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_OK)
        self.assertEqual(adapter.posts(), [])
        self.assertEqual(len(self.encoded), 2)

    def test_a_lost_submit_is_found_by_its_display_name_before_anything_is_sent_again(self):
        with open(self.state, "w", encoding="utf8") as f:
            json.dump({"batches": [], "intent": {"display_name": "yt-voice-1-abc", "keys": KEYS}}, f)
        listing = {"operations": [{"name": "batches/lost", "metadata": {"displayName": "yt-voice-1-abc"}}]}
        adapter = FakeAdapter({"batches/lost": done(*[good(k) for k in KEYS])}, listing=listing)
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_OK)
        self.assertEqual(adapter.posts(), [])

    def test_a_429_on_submit_stops_as_quota_and_does_not_wait(self):
        adapter = FakeAdapter(submit_error=HttpError(429, "HTTP 429: monthly spending cap"))
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_QUOTA)
        self.assertEqual(len(adapter.posts()), 1)

    def test_a_400_on_submit_is_refused_and_not_retried(self):
        adapter = FakeAdapter(submit_error=HttpError(400, "HTTP 400: bad request"))
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_REFUSED)
        self.assertFalse(os.path.exists(self.state))

    def test_a_server_error_on_submit_keeps_the_intent_for_the_next_run(self):
        adapter = FakeAdapter(submit_error=HttpError(503, "HTTP 503"))
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        with open(self.state, encoding="utf8") as f:
            self.assertEqual(json.load(f)["intent"]["keys"], KEYS)

    def test_a_corrupt_state_file_stops_before_any_request(self):
        with open(self.state, "w", encoding="utf8") as f:
            f.write("{not json")
        adapter = FakeAdapter()
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertEqual(adapter.requests, [])

    def test_dry_run_and_no_key_send_nothing(self):
        adapter = FakeAdapter()
        self.assertEqual(self.run_batch(adapter, dry_run=True), batch_voice.EXIT_OK)
        self.assertEqual(adapter.requests, [])
        self.assertTrue(all(line.startswith("would batch") for line in self.logs))
        adapter.missing = lambda: ["GEMINI_API_KEY"]
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_NO_KEY)
        self.assertEqual(adapter.requests, [])

    def test_a_line_that_keeps_failing_in_succeeded_jobs_is_requested_at_most_twice(self):
        for _ in range(batch_voice.MAX_KEY_ATTEMPTS):
            adapter = FakeAdapter({"batches/one": done(good(KEYS[0]))})
            self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
            self.assertEqual(len(adapter.posts()), 1)
        with open(self.state, encoding="utf8") as f:
            self.assertEqual(json.load(f)["attempts"], {KEYS[1]: batch_voice.MAX_KEY_ATTEMPTS})
        adapter = FakeAdapter({"batches/one": done(good(KEYS[1]))})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertEqual(adapter.requests, [])
        self.assertTrue(any("not requested again" in line for line in self.logs))

    def test_a_result_for_a_line_made_another_way_is_ignored_not_failed(self):
        pending = {"batches": [{"name": "batches/one", "keys": KEYS}]}
        with open(self.state, "w", encoding="utf8") as f:
            json.dump(pending, f)
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.assertEqual(self.run_batch(adapter, lines=LINES[:1]), batch_voice.EXIT_OK)
        self.assertFalse(any(line.startswith("FAIL") for line in self.logs))

    def test_a_whole_job_that_fails_counts_toward_the_attempt_cap(self):
        for _ in range(batch_voice.MAX_KEY_ATTEMPTS):
            adapter = FakeAdapter({"batches/one": {"metadata": {"state": "BATCH_STATE_FAILED"}}})
            self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
            self.assertEqual(len(adapter.posts()), 1)
        adapter = FakeAdapter()
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertEqual(adapter.requests, [])

    def test_a_failure_count_of_a_line_whose_clip_exists_is_dropped(self):
        with open(self.state, "w", encoding="utf8") as f:
            json.dump({"batches": [], "attempts": {KEYS[1]: 2}}, f)
        self.assertEqual(self.run_batch(FakeAdapter(), lines=[]), batch_voice.EXIT_OK)
        self.assertFalse(os.path.exists(self.state))

    def test_a_clip_that_is_finally_made_clears_its_failure_count(self):
        with open(self.state, "w", encoding="utf8") as f:
            json.dump({"batches": [], "attempts": {KEYS[1]: 1}}, f)
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_OK)
        self.assertFalse(os.path.exists(self.state))

    def test_an_ffprobe_failure_is_a_fail_line_not_a_traceback(self):
        def broken(ffmpeg, wav, out):
            raise batch_voice.subprocess.CalledProcessError(1, "ffprobe")
        batch_voice.encode.to_m4a = broken
        adapter = FakeAdapter({"batches/one": done(*[good(k) for k in KEYS])})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertTrue(any("encoding failed" in line for line in self.logs))

    def test_with_every_clip_made_and_no_key_the_run_is_ok(self):
        adapter = FakeAdapter()
        adapter.missing = lambda: ["GEMINI_API_KEY"]
        with tempfile.TemporaryDirectory() as voices:
            for line in LINES:
                path = batch_voice.make_voice.target_path(line, voices)
                os.makedirs(os.path.dirname(path), exist_ok=True)
                open(path, "wb").close()
            code = batch_voice.run(LINES, adapter, "ffmpeg", self.state, log=self.logs.append, voice_folder=voices)
        self.assertEqual(code, batch_voice.EXIT_OK)

    def test_an_unexpected_poll_answer_is_not_blamed_on_the_state_file(self):
        adapter = FakeAdapter({"batches/one": {"metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": 5}})
        self.assertEqual(self.run_batch(adapter), batch_voice.EXIT_FAILED)
        self.assertFalse(any("is not usable" in line for line in self.logs))
        self.assertTrue(os.path.exists(self.state))

    def test_a_line_with_no_narrator_is_a_fail_line_and_the_rest_go_on(self):
        lines = [{"language": "en", "key": "title-none", "text": "x", "book": "no-such-book"}, LINES[0]]
        adapter = FakeAdapter({"batches/one": done(good(KEYS[0]))})
        self.assertEqual(self.run_batch(adapter, lines=lines), batch_voice.EXIT_FAILED)
        self.assertEqual(len(self.encoded), 1)


if __name__ == "__main__":
    unittest.main()
