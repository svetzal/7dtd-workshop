import unittest
from report import read_session, render


class Timeline(unittest.TestCase):
    def test_vehicle_and_follow_up(self):
        html = render([dict(ms=0, event="stash.preview", unmatched=2, source="both"),
                       dict(ms=3200, event="stash.receipt", items=9, source="both"),
                       dict(ms=5000, event="container.open"), dict(ms=6100, event="bookmark")])
        for detail in ("2 stacks", "unload_vehicle", "0:03.2", "within a minute", '#e3', "Live or interrupted"):
            self.assertIn(detail, html)

    def test_no_false_matches(self):
        for interruption in ("workshop.close", "panel.find"):
            html = render([dict(ms=0, event="stash.preview", unmatched=0, source="backpack"),
                           dict(ms=500, event=interruption),
                           dict(ms=1000, event="stash.receipt", items=1, source="backpack"),
                           dict(ms=62000, event="container.open")])
            self.assertNotIn("first_haul", html)
            self.assertNotIn("within a minute", html)

    def test_interrupted_file(self):
        text = '{"ms":10,"event":"<script>"}\n{"ms":'
        self.assertIn("&lt;script&gt;", render(read_session(text)))
        with self.assertRaises(ValueError):
            read_session(text + "\n")
