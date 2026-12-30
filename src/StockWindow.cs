using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        int stockFrame = -1;
        float nextStockScan;
        readonly HashSet<WorkshopBase> stockSites = new HashSet<WorkshopBase>();
        StockSearch stock;
        List<StockSearch.Row> matches = new List<StockSearch.Row>();
        string stockQuery = "", coverage;
        int loadingSites;

        void ScanStock(World world, EntityPlayerLocal player)
        {
            stockSites.Clear();
            stock = new StockSearch();
            loadingSites = 0;
            foreach (var site in StockSearch.Areas(player.position, inventoryOptions.Remote))
            {
                stockSites.Add(site);
                if (!site.Ready(world)) { loadingSites++; continue; }
                foreach (var box in InventorySurvey.AccessibleBoxes(world, player, site))
                {
                    string name = string.IsNullOrWhiteSpace(box.Sign) ? "Box" : box.Sign;
                    stock.Add(site.Name, box.Key, $"{name} ({box.Coordinates})", box.Grid, ItemLabel);
                }
            }
            int outside = Bases.Locations.Count - stockSites.Count;
            coverage = $"{stock.Boxes} boxes    /    {stockSites.Count - loadingSites} areas scanned";
            if (loadingSites > 0) coverage += $"    /    {loadingSites} loading";
            if (outside > 0) coverage += $"    /    {outside} out of range (remote off)";
            matches = stock.Find(stockQuery, filter.Include);
            nextStockScan = Time.unscaledTime + (loadingSites > 0 ? .5f : 2f);
        }

        void DrawStock(int offset, int rows)
        {
            Text(new Rect(564, 49, 205, 38), $"{matches.Count} results", 16, Secondary, TextAnchor.MiddleCenter);
            Text(new Rect(10, 98, 213, 41), "Item, base or box", 17, Secondary);
            GUI.SetNextControlName("FindStock");
            baseField ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            string query = GUI.TextField(new Rect(215, 99, 596, 40), stockQuery, 64, baseField);
            Typing = GUI.GetNameOfFocusedControl() == "FindStock";
            if (Button(new Rect(817, 99, 113, 40), "Clear")) query = "";
            if (query != stockQuery)
            {
                stockQuery = query;
                matches = stock.Find(query, filter.Include);
                RequestedTab = WorkshopTabs.Inventory;
                offset = 0;
            }
            Text(new Rect(12, 143, 900, 32), coverage, 15, loadingSites > 0 ? Warn : Secondary);
            Text(new Rect(12, 176, 276, 29), "ITEM", 14, Secondary, bold: true);
            Text(new Rect(292, 176, 182, 29), "IN BOX   /   TOTAL", 14, Secondary, bold: true);
            Text(new Rect(478, 176, 448, 29), "BASE   /   BOX", 14, Secondary, bold: true);
            if (matches.Count == 0)
                Text(new Rect(8, 295, 920, 60), loadingSites > 0 ? "Still checking storage..." :
                    "No matches in scanned boxes. Check the category and search terms.", 17, Secondary, TextAnchor.MiddleCenter);
            for (int i = offset; i < matches.Count && i < offset + rows; i++)
            {
                var hit = matches[i];
                int y = 207 + (i - offset) * 51;
                Fill(new Rect(5, y, 930, 49), i % 2 == 0 ? Slate : Ink);
                Icon(new Rect(10, y, 48, 48), ItemClass.GetItemClass(hit.Name, false)?.GetIconName());
                Text(new Rect(62, y, 225, 49), hit.Item, 15, Color.white, wrap: true);
                Text(new Rect(292, y, 181, hit.Locked > 0 ? 25 : 49), $"{hit.Count:N0}   /   {hit.Total:N0}", 16, Color.white, bold: true);
                if (hit.Locked > 0) Text(new Rect(292, y + 24, 181, 23), $"{hit.Locked:N0} locked", 14, Warn);
                Text(new Rect(478, y, 450, 24), string.Join(" / ", hit.Sites), 14, Secondary);
                Text(new Rect(478, y + 23, 450, 25), hit.Box, 15);
            }
            Text(new Rect(12, 518, 919, 44), "Totals include locked items in matching boxes. Overlapping areas count each box once.", 15, Secondary);
        }
    }
}
