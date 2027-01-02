using System;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        BeltUpgrades suggestions, review;
        int reviewPage;
        string reviewMessage;

        BeltUpgrades CarriedUpgrades(EntityPlayerLocal player) =>
            loadouts?.Active?.Belt.Length > 0
                ? new BeltUpgrades(loadouts.Active, player.inventory.ItemGrid, player.bag.ItemGrid) : null;

        void ReadCarried(EntityPlayerLocal player)
        {
            readiness = loadouts.Active == null ? null : Readiness(player, loadouts.Active);
            suggestions = CarriedUpgrades(player);
        }

        bool ReviewButton(Rect area)
        {
            if (!(suggestions?.Offers.Count > 0) ||
                !Button(area, $"Upgrades ({suggestions.Offers.Count})", true)) return false;
            review = suggestions;
            reviewPage = 0;
            reviewMessage = null;
            return true;
        }

        void DecideUpgrade(BeltUpgrades.Offer only, bool decline = false)
        {
            var player = GameManager.Instance.World.GetPrimaryPlayer();
            try
            {
                CheckInventoryAccess(player);
                review.Apply(CarriedUpgrades(player), () => loadouts.Save(loadoutDirectory), only, decline);
                reviewMessage = decline ? "Skipped. Your gear and saved slot are unchanged." :
                    only == null ? "All upgrades saved." : $"Updated toolbelt slot {only.Slot + 1}.";
            }
            catch (InvalidOperationException error) { reviewMessage = error.Message; }
            catch (Exception error)
            {
                Debug.LogException(error);
                reviewMessage = "Could not save upgrades. Check your gear and refresh.";
            }
            if (player == null) { review = null; return; }
            ReadCarried(player);
            review = suggestions;
            reviewPage = 0;
            RefreshInventory();
        }

        void DrawUpgradeReview()
        {
            var offers = review.Offers;
            Text(new Rect(16, 44, 620, 48), $"Suggested upgrades   /   {loadouts.Active.Name}", 21, bold: true);
            if (Button(new Rect(773, 49, 154, 38), "Back")) { review = null; return; }
            if (offers.Count == 0)
            {
                Text(new Rect(16, 100, 910, 55), reviewMessage, 18, wrap: true);
                return;
            }
            Text(new Rect(16, 96, 910, 50), "Update loadout saves the equipped item. Equip & save swaps tools and moves mods and dye to the new tool.", 16, wrap: true);
            const int size = 6;
            int y = 150;
            foreach (var offer in offers.Skip(reviewPage * size).Take(size))
            {
                Fill(new Rect(6, y, 928, 56), Slate);
                Text(new Rect(16, y, 530, 30), $"#{offer.Slot + 1}   {ItemLabel(offer.Saved.Name)}   Q{offer.Saved.Quality}  >  Q{offer.Candidate.Quality}", 17, bold: true);
                Text(new Rect(16, y + 28, 530, 25), offer.Equipped ? "Equipped   /   No items move" :
                    $"Backpack #{offer.Source + 1}   /   Old tool goes here", 15, Secondary);
                if (Button(new Rect(550, y + 5, 221, 46), offer.Equipped ? "Update loadout" : "Equip & save"))
                { DecideUpgrade(offer); return; }
                if (Button(new Rect(779, y + 5, 145, 46), "Skip"))
                { DecideUpgrade(offer, true); return; }
                y += 60;
            }
            Text(new Rect(16, 514, 636, 48), reviewMessage ?? "Skip hides this suggestion for this loadout. Back leaves it available.", 16, wrap: true);
            if (offers.Count > 1 && Button(new Rect(662, 515, 263, 46), $"Accept all upgrades ({offers.Count})"))
            { DecideUpgrade(null); return; }
            if (reviewPage > 0 && Button(new Rect(10, 575, 40, 31), "<")) reviewPage--;
            if (offers.Count > size)
                Text(new Rect(57, 575, 70, 31), $"{reviewPage + 1} / {(offers.Count + size - 1) / size}", 16);
            if ((reviewPage + 1) * size < offers.Count && Button(new Rect(128, 575, 40, 31), ">")) reviewPage++;
        }
    }
}
