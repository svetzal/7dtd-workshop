import unittest
from review import comparison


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
