import unittest
from review import comparison
from journeys import MAP, match, checkpoints


class Journeys(unittest.TestCase):
    def test_recheck_keeps_its_position_when_earlier_images_are_missing(self):
        steps = MAP["place_engine"]
        results = checkpoints(steps, {"engine-review", "engine-receipt", "engine-choose"})
        self.assertEqual([(s["position"], s["interaction_id"], s["result"]) for s in results],
                         [(3, "review_haul", "REVIEW"), (4, "stash", "REVIEW")])
        self.assertEqual(results[0]["screenshot"], "engine-review.png")

    def test_reordered_steps_or_unrelated_images_stop_review(self):
        story = dict(id="first_haul", steps=["stash", "review_haul"])
        with self.assertRaisesRegex(ValueError, "step order"):
            match({"first_haul": MAP["first_haul"]}, [story])
        with self.assertRaisesRegex(ValueError, "checkpoint"):
            match({"first_haul": [dict(interaction="stash", frames=["preview"], checkpoint="home")]},
                  [dict(id="first_haul", steps=["stash"])])


class Review(unittest.TestCase):
    def test_version_does_not_hide_changes_to_navigation_or_body(self):
        def frame(*coordinates):
            data = bytearray(940 * 644 * 3)
            for x, y in coordinates:
                data[(y * 940 + x) * 3] = 255
            return 940, 644, bytes(data)

        self.assertIn("Unchanged", comparison(frame(), frame((875, 12))))
        self.assertIn("2 changed pixels", comparison(frame(), frame((875, 12), (154, 12), (875, 38))))
        self.assertIn("Review framing", comparison(frame(), (1880, 1288, b"")))
