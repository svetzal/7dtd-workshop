import unittest
from journey_review import catalog, comparison, evidence, friction


def event(kind, **details):
    return dict(event=kind, ms=0, details=details)


def click(label):
    return event("button", control=label)


def preview(source="backpack", unmatched=0):
    return dict(event="stash.preview", ms=0, source=source, unmatched=unmatched, items=5)


def receipt(source="backpack"):
    return dict(event="stash.receipt", ms=100, source=source, items=5)


class JourneyReview(unittest.TestCase):
    def test_order_and_boundaries(self):
        steps = [preview(unmatched=1), click("Pin to box..."), click("Selection"), preview(), receipt()]
        self.assertEqual(evidence(steps)[0]["place_engine"], [0, 2, 3, 4])
        for interruption in ("workshop.close", "stash.warning", "planner", "observer.gap", "panel.find"):
            self.assertEqual(evidence([preview(), event(interruption), receipt()])[0]["first_haul"], [0])
        self.assertEqual(evidence([preview(), receipt("vehicle")])[0], {"first_haul": [0]})
        self.assertEqual(evidence([preview("both"), receipt("both")])[0], {"unload_vehicle": [0, 1]})

    def test_switch_needs_a_different_loadout_and_an_explicit_result_check(self):
        events = [event("loadout.scan", name="Normal"),
                  event("loadout.saved", name="Base Repair", screen="Preview"),
                  event("loadout.scan", name="Base Repair"),
                  event("loadout.applied"), event("loadout.result", message="Base Repair   /   Applied   /   1 still to fix")]
        self.assertEqual(evidence(events)[0]["switch_loadout"], [4])
        self.assertEqual(evidence(events + [click("View details")])[0]["switch_loadout"], [4, 5])
        for interruption in ("workshop.close", "observer.gap", "planner", "loadout.failed"):
            self.assertEqual(evidence(events + [event(interruption), click("View details")])[0]["switch_loadout"], [4])
        for first in [event("loadout.scan", name="Base Repair"), event("panel.loadouts")]:
            self.assertNotIn("switch_loadout", evidence([first] + events[1:])[0])
        self.assertNotIn("switch_loadout", evidence(events[:-1] + [event("loadout.result", message="Normal ready.")])[0])

    def test_same_loadout_and_ready_required(self):
        sequence = [click("From backpack"), event("loadout.saved", name="Hunting", belt=[1]),
                    event("workshop.close"), event("loadout.result", message="Normal ready.")]
        self.assertEqual(evidence(sequence)[0]["return_to_hunting"], [1])
        sequence.append(event("loadout.result", message="Hunting ready. Restocked 5."))
        self.assertEqual(evidence(sequence)[0]["return_to_hunting"], [1, 4])

    def test_order_and_recovery_evidence(self):
        actions = [event("panel.craft"), click("Submit plan"), event("craft.queued", item="resourceRepairKit"),
                   event("panel.progress"), click("Resume"), click("Workshop order")]
        self.assertEqual(evidence(actions)[0], {"repair_kits": [0, 2, 3], "recover_order": [3, 4, 5]})
        actions[4] = click("Craft extra + resume")
        self.assertEqual(evidence(actions)[0]["recover_order"], [3, 4, 5])
        actions[2] = event("craft.failed", item="resourceRepairKit")
        self.assertEqual(evidence(actions)[0]["repair_kits"], [0])

    def test_recurrence_and_retirement_require_separate_completed_sessions(self):
        rows, source = catalog(True)
        for r in rows:
            if r["id"] in ("place_engine", "first_haul"):
                r["goal"] = "unload"
        actions = [event("panel.home"), event("panel.loadouts"), event("loadout.applied"),
                   event("panel.stash"), preview(unmatched=1), click("Back"), receipt()]
        past = [evidence(actions)]
        def report():
            return comparison(actions, past, rows, source, "mid")
        self.assertIn("excluded from counts", report())
        self.assertNotIn("home → loadouts", report())
        past.append(evidence(actions))
        self.assertIn("home → loadouts", report())
        self.assertNotIn("another path", report())
        actions.append(event("stop"))
        self.assertIn("This session is included", report())
        self.assertIn("another path", report())
        next(row for row in rows if row["id"] == "first_haul")["steps"] = ["new_step"]
        self.assertIn("Needs evidence mapping", report())
        self.assertNotIn("another path", report())

    def test_navigation_and_possible_manual_workaround(self):
        actions = [event("panel.home"), event("panel.loadouts"), event("panel.home"),
                   *[event("button", control=">", y=575)] * 13, preview(), event("container.open")]
        messages = dict(friction(actions))
        self.assertIn("Backtrack", messages[2])
        self.assertIn("13 consecutive", messages[3])
        self.assertIn("manual transfer", messages[16])
        self.assertFalse(list(friction([preview(), receipt(), event("container.open")])))
