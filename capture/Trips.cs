using System;
using System.Linq;

namespace WorkshopGuide
{
    public sealed partial class Diagnostics
    {
        // Every frame starts with fresh example grids. No player slots or saved preferences.
        void SpecialistTrip(string scene)
        {
            navigation.Inventory = InventoryPage.Loadouts;
            var auger = Stack("meleeToolPickT3Auger", 1);
            auger.itemValue.Quality = 4;
            var bag = Slots(ItemStack.Empty);
            var box = Slots(auger);
            var belt = Slots(Stack("medicalFirstAidBandage", 5));
            var target = new Loadout { Belt = new[] { SavedItem.Capture(belt[0]) } };
            target.PinEquipment(SavedItem.Capture(auger));
            loadouts.Name(target, "Base Repair");
            LoadoutExchange Pack()
            {
                toolbelt = new StorageGrid(belt, "Toolbelt");
                inventory = new InventorySurvey(new StorageGrid(bag, "Backpack"), new StorageGrid(box, "Tools"));
                return new LoadoutExchange(target, toolbelt, inventory.Bag, inventory.Boxes, inventoryOptions.Mode, ItemLabel);
            }
            exchange = Pack();
            loadoutView = scene == "gear-saved" ? LoadoutView.Supplies : LoadoutView.Preview;
            supplies.AddRange(target.Equipment.Keys);
            if (scene == "gear-result") exchange.Apply(Pack(), () => {});
            readiness = new LoadoutReadiness(target, bag.CloneItems(), belt.CloneItems(), ItemLabel);
            if (scene == "gear-result")
                outcome = new LoadoutOutcome(target, exchange, readiness, "", Array.Empty<SupplyCraft>(), ItemLabel);
            else DescribePreparation(readiness);
        }

        void RepairTrip(string scene)
        {
            navigation.Inventory = InventoryPage.Loadouts;
            loadoutView = LoadoutView.Preview;
            var target = new Loadout { Keep = { ["resourceConcreteMix"] = 1000,
                ["resourceCobblestones"] = 500, ["ammoJunkTurretRegular"] = 100 } };
            loadouts.Name(target, "Base Repair");
            var bag = Slots(ItemStack.Empty, ItemStack.Empty, ItemStack.Empty);
            var box = Slots(Stack("resourceConcreteMix", 1000), Stack("resourceCobblestones", 500));
            toolbelt = new StorageGrid(Slots(ItemStack.Empty), "Toolbelt");
            LoadoutExchange Pack()
            {
                inventory = new InventorySurvey(new StorageGrid(bag, "Backpack"), new StorageGrid(box, "Materials"));
                return new LoadoutExchange(target, toolbelt, inventory.Bag, inventory.Boxes, inventoryOptions.Mode, ItemLabel);
            }
            exchange = Pack();
            var ammo = new SupplyCraft { Name = "ammoJunkTurretRegular", Summary = "Short of Lead for hand crafting" };
            if (scene != "repair-preview") exchange.Apply(Pack(), () => {});
            readiness = new LoadoutReadiness(target, bag.CloneItems(), Array.Empty<ItemStack>(), ItemLabel);
            if (scene == "repair-preview")
            {
                DescribePreparation(readiness);
                exchange.Preview.Add(ItemLabel(ammo.Name) + "   /   " + ammo.Summary);
                return;
            }
            outcome = new LoadoutOutcome(target, exchange, readiness, "", new[] { ammo }, ItemLabel);
            showDetails = scene == "repair-details";
        }

        void FirstHaul(string scene)
        {
            jobs.Clear();
            history.Jobs.Clear();
            loadouts = new Loadouts();
            readiness = null;
            stationRows.Clear();
            if (scene == "first-home") return;
            var bag = Slots(Stack("resourceWood", 30), Stack("resourceWood", 5));
            bag.SetLocked(1, true);
            inventory = new InventorySurvey(new StorageGrid(bag, "Backpack"),
                new StorageGrid(Slots(Stack("resourceWood", 200)), "Materials"));
            transfer = inventory.Plan(null, false, inventoryOptions.Mode, null, filter);
            SortTransfers();
            if (scene == "first-keeping") preview.Toggle(TransferGroup.Keeping, transfer.Lines);
            if (scene == "first-receipt") ApplyTransfer();
        }

        void Engine(string scene)
        {
            loadouts = new Loadouts();
            var box = new StorageGrid(Slots(ItemStack.Empty), "Parts");
            inventory = new InventorySurvey(new StorageGrid(Slots(Stack("smallEngine", 1)), "Backpack"), box);
            inventory.Containers.Add(new BoxChoice(0, "parts", "Parts", "100, 63, 52"));
            if (scene == "engine-pinned" || scene == "engine-review" || scene == "engine-receipt")
                box.Homes["smallEngine"] = new Home { Pinned = true };
            if (scene == "engine-boxes" || scene == "engine-choose" || scene == "engine-pinned")
            {
                navigation.Inventory = InventoryPage.Homes;
                boxChoices = BoxChoice.Sorted(inventory.Containers);
                boxDetail = scene != "engine-boxes";
                storageView = StorageView.Backpack;
                if (boxDetail) homeItems.AddRange(StorageRow.For(box, inventory.Boxes, inventory.Bag, storageView));
                return;
            }
            transfer = inventory.Plan(null, false, inventoryOptions.Mode, null, filter);
            SortTransfers();
            if (scene == "engine-picker")
            {
                pinLines.Add("smallEngine", transfer.Lines.Single());
                picker = PinDestination(Destinations());
            }
            if (scene == "engine-receipt") ApplyTransfer();
        }

        void Hunting(string scene)
        {
            jobs.Clear();
            history.Jobs.Clear();
            loadouts = new Loadouts();
            navigation.Inventory = InventoryPage.Loadouts;
            var rifle = Stack("gunRifleT1HuntingRifle", 1);
            rifle.itemValue.Quality = 4;
            var belt = Enumerable.Range(0, 10).Select(_ => ItemStack.Empty).ToArray();
            belt[0] = rifle;
            toolbelt = new StorageGrid(Slots(belt), "Toolbelt");
            inventory = new InventorySurvey(new StorageGrid(Slots(Stack("medicalFirstAidBandage", 5)), "Backpack"));
            loadoutName = "Hunting";
            if (scene == "hunting-save") { loadoutView = LoadoutView.Manage; return; }
            var target = Loadout.Capture(inventory.Bag, toolbelt, false);
            loadouts.Name(target, loadoutName);
            if (scene == "hunting-belt") { loadoutView = LoadoutView.Belt; return; }

            belt[0] = ItemStack.Empty;
            belt[1] = rifle;
            var bar = Slots(belt);
            var bag = Slots(ItemStack.Empty);
            var box = Slots(Stack("medicalFirstAidBandage", 8));
            LoadoutExchange Pack()
            {
                inventory = new InventorySurvey(new StorageGrid(bag, "Backpack"), new StorageGrid(box, "Medical"));
                toolbelt = new StorageGrid(bar, "Toolbelt");
                return new LoadoutExchange(target, toolbelt, inventory.Bag, inventory.Boxes, inventoryOptions.Mode, ItemLabel, false);
            }
            if (scene == "hunting-return")
            {
                readiness = new LoadoutReadiness(target, bag.CloneItems(), bar.CloneItems(), ItemLabel);
                return;
            }
            exchange = Pack();
            if (scene == "hunting-ready") exchange.Apply(Pack(), () => {});
            readiness = new LoadoutReadiness(target, bag.CloneItems(), bar.CloneItems(), ItemLabel);
            loadoutView = LoadoutView.Preview;
            DescribePreparation(readiness);
        }
    }
}
