import unittest
from report import read_session, render


class Timeline(unittest.TestCase):
    def test_forge_pause_names_the_cause(self):
        html = render([dict(ms=0, event="forge.auto", details={
            "location": "Base 2", "state": "paused", "reason": "Workshop error"})])
        self.assertIn("Base 2 · Auto-load paused · Workshop error", html)

    def test_automatic_stages_are_separate_from_submissions_and_pickup(self):
        events = [dict(ms=i, event="craft." + name, details={"plan": 1})
                  for i, name in enumerate(["queued", "stage", "stage", "completed"])]
        self.assertIn("Submissions 1 · Automatic stages 2 · Station orders completed 1 · Delivered 0", render(events))
        self.assertNotIn("Delivered 0", render(events[:1]))

    def test_shared_shortages_ignore_repeated_checks(self):
        plan = dict(ms=10, event="craft.shortage", details={"item": "Glue", "ingredient": "Water"})
        skip = dict(ms=20, event="craft.skipped", details={"item": "Stew", "reason": "Water   /   Short 4"})
        self.assertNotIn("Shared shortages", render([plan, plan]))
        for reason in ("Water   /   Short 4", "Need 2   /   Water   /   Short 4",
                       "Need 1,000   /   Hand craft needs 1,000 Water (4 locked)"):
            skip["details"]["reason"] = reason
            self.assertIn("Water · Glue, Stew", render([plan, skip, skip]))

    def test_vehicle_and_follow_up(self):
        html = render([dict(ms=0, event="stash.preview", unmatched=2, source="both"),
                       dict(ms=3200, event="stash.receipt", items=9, source="both"),
                       dict(ms=5000, event="container.open"), dict(ms=6100, event="bookmark")])
        for detail in ("2 stacks", "9 items · 0:03.2 from latest preview", "0 button clicks", "within a minute", '#e3', "Live or interrupted"):
            self.assertIn(detail, html)

        self.assertNotIn("unload_vehicle", html)

    def test_seed_recovery_shows_evidence_without_assigning_a_goal(self):
        html = render([dict(ms=0, event="stash.preview", unmatched=4, items=0, source="backpack"),
                       dict(ms=100, event="panel.storage"),
                       *[dict(ms=i*1000, event="button", details={"control": "Store here"}) for i in range(1, 5)],
                       dict(ms=5000, event="panel.stash"),
                       dict(ms=6000, event="stash.preview", unmatched=0, items=7, source="backpack"),
                       dict(ms=9000, event="stash.receipt", items=7, source="backpack")], "mid")
        for text in ("4 stacks", "4 consecutive clicks · Store here", "4 button clicks", "mid",
                     "7 items · 0:03.0 from latest preview"):
            self.assertIn(text, html)
        self.assertNotIn("first_haul", html)

    def test_interrupted_preview_has_no_duration(self):
        for interruption in ("workshop.close", "panel.find"):
            html = render([dict(ms=0, event="stash.preview", unmatched=0, source="backpack"),
                           dict(ms=500, event=interruption),
                           dict(ms=1000, event="stash.receipt", items=1, source="backpack"),
                           dict(ms=62000, event="container.open")])
            self.assertNotIn("from latest preview", html)
            self.assertNotIn("within a minute", html)

    def test_backtrack_and_container_visit_without_receipt(self):
        events = [dict(ms=0, event="panel.stash"), dict(ms=100, event="panel.storage"),
                  dict(ms=200, event="panel.stash"),
                  dict(ms=300, event="stash.preview", items=5, source="backpack", unmatched=0)]
        visit = dict(ms=500, event="container.open")
        html = render(events + [visit])
        self.assertIn("Backtrack", html)
        self.assertIn("without a receipt", html)
        self.assertNotIn("without a receipt", render(events + [
            dict(ms=400, event="stash.receipt", items=5, source="backpack"), visit]))

    def test_interrupted_file(self):
        text = '{"ms":10,"event":"<script>"}\n{"ms":'
        self.assertIn("&lt;script&gt;", render(read_session(text)))
        with self.assertRaises(ValueError):
            read_session(text + "\n")
