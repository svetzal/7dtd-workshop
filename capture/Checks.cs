using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Reflection;

namespace WorkshopGuide
{
    public sealed partial class Diagnostics
    {
        static void Main()
        {
            var crosshair = new CaptureCrosshair();
            var hud = (NGuiWdwInGameHUD)FormatterServices.GetUninitializedObject(typeof(NGuiWdwInGameHUD));
            foreach (bool initial in new[] { true, false })
            {
                hud.showCrosshair = initial;
                crosshair.Hide(hud);
                if (hud.showCrosshair) throw new Exception("Crosshair visible during capture");
                crosshair.Restore();
                if (hud.showCrosshair != initial) throw new Exception("Capture changed crosshair visibility");
            }
            var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
            Bases.Open(".", world, 15);
            if (Bases.Selected.Name != "Home" || Bases.Selected.Radius != 15 ||
                Bases.Selected.Reserve != 25 || !Bases.Selected.ShutDownIdle)
                throw new Exception("Capture needs the packaged Home base with idle shutdown enabled");
            foreach (var (width, height) in new[] { (1280, 800), (1920, 1080), (3456, 2234), (1024, 640) })
            {
                var crop = GuideCamera.Bounds(width, height);
                float scale = WorkshopLayout.Scale(width, height);
                if (crop.x < 0 || crop.y < 0 || crop.xMax > width || crop.yMax > height ||
                    Math.Abs(crop.width - 940 * scale) > 2 || Math.Abs(crop.height - 644 * scale) > 2 ||
                    Math.Abs(crop.yMax - height / 2f - 337 * scale) > 1)
                    throw new Exception("Crop cut off navigation or included the HUD");
            }
            var registry = (Dictionary<string, ItemClass>)typeof(ItemClass).GetField("nameToItem",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
            ItemClass.MaxStackSizeModifier = 1;
            string[] names = { "", "resourceRepairKit", "resourceForgedIron", "resourceDuctTape", "resourceGlue",
                "resourceBone", "drinkJarBoiledWater", "resourceCloth", "ammo762mmBulletBall", "foodVegetableStew",
                "medicalFirstAidBandage", "resourceLockPick", "resourceWood" };
            ItemClass.list = new ItemClass[names.Length];
            for (int i = 1; i < names.Length; i++)
            {
                var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
                item.pName = item.localizedName = names[i];
                typeof(XMLData.Item.ItemData).GetField("pId", BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic).SetValue(item, i);
                item.Stacknumber = new DataItem<int>(6000);
                ItemClass.list[i] = registry[names[i]] = item;
            }
            var home = Example(WorkshopTabs.Home, null, ".");
            if (home.history.ActiveOrders != 1 || !home.readiness.Ready || home.stationRows.Count(s => s.Working) != 2)
                throw new Exception("Home needs ready supplies and active work");
            var row = Example(WorkshopTabs.Craft, null, ".").jobs.Single();
            var water = row.Tree.Single(r => r.Blocked);
            if (water.Depth != 2 || water.Need - water.Have != 4 || row.Warning == null)
                throw new Exception("Missing nested water shortage");
            var stash = home.inventory.Plan(null, false, StashMode.Expand, home.loadouts.Active, null);
            if (stash.Lines.Count != 6 || stash.Total != 355 || stash.Lines[0].Note != "Locked slot" ||
                stash.Lines[1].Note != "Keep for Hunting" || !stash.Lines[2].Routes.Single().Contains("Pinned") ||
                !stash.Lines[3].Routes.Single().Contains("Category"))
                throw new Exception("Missing stash examples");
            Console.WriteLine("Home, Plan, Stash and four capture sizes passed.");
        }
    }
}
