using UnityEngine;

namespace Workshop
{
    public interface IInventoryView
    {
        void PreviewInventory(bool restock, bool prepare);
        string ApplyBackpack(InventoryAction action);
        void RefreshInventory();
        bool CanLoadStorage(EntityPlayerLocal player);
    }

    public static class InventoryKeys
    {
        static readonly KeyCode[] keys = { KeyCode.None, KeyCode.K, KeyCode.L, KeyCode.I,
            KeyCode.O, KeyCode.U, KeyCode.H, KeyCode.B, KeyCode.N, KeyCode.M, KeyCode.P };

        public static bool ImmediatePrepare => PlayerPrefs.GetInt("Workshop.ImmediatePrepare", 0) == 1;
        public static bool Spend => PlayerPrefs.GetInt("Workshop.PrepareSpend", 0) == 1;
        public static bool Vehicle => PlayerPrefs.GetInt("Workshop.PrepareVehicle", 0) == 1;
        public static bool Notify => PlayerPrefs.GetInt("Workshop.PrepareNotify", 1) == 1;
        public static void TogglePrepare() => PlayerPrefs.SetInt("Workshop.ImmediatePrepare", ImmediatePrepare ? 0 : 1);
        public static void ToggleSpend() => PlayerPrefs.SetInt("Workshop.PrepareSpend", Spend ? 0 : 1);
        public static void ToggleVehicle() => PlayerPrefs.SetInt("Workshop.PrepareVehicle", Vehicle ? 0 : 1);
        public static void ToggleNotify() => PlayerPrefs.SetInt("Workshop.PrepareNotify", Notify ? 0 : 1);

        static int PrepareIndex => Mathf.Clamp(PlayerPrefs.GetInt("Workshop.PrepareKey", keys.Length - 1), 0, keys.Length - 1);
        public static string PrepareLabel => PrepareIndex == 0 ? "Off" : "Alt+" + keys[PrepareIndex];
        internal static bool PreparePressed => PrepareIndex != 0 && Input.GetKeyDown(keys[PrepareIndex]);
        internal static InventoryAction PrepareAction => InventoryShortcut.ChoosePrepare(
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift), ImmediatePrepare, Spend);

        static string ModeKey(bool restock) => restock ? "Workshop.ImmediateRestock" : "Workshop.ImmediateStash";
        public static bool Immediate(bool restock) => PlayerPrefs.GetInt(ModeKey(restock), 0) == 1;
        public static bool CraftShortage => PlayerPrefs.GetInt("Workshop.ImmediateCraft", 0) == 1;

        public static void ToggleImmediate(bool restock) =>
            PlayerPrefs.SetInt(ModeKey(restock), Immediate(restock) ? 0 : 1);
        public static void ToggleCraft() => PlayerPrefs.SetInt("Workshop.ImmediateCraft", CraftShortage ? 0 : 1);

        internal static InventoryAction ActionFor(bool restock) => InventoryShortcut.Choose(restock,
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
            Immediate(false), Immediate(true), CraftShortage);

        static string Preference(bool restock) => restock ? "Workshop.RestockKey" : "Workshop.StashKey";
        static int Index(bool restock) => Mathf.Clamp(PlayerPrefs.GetInt(Preference(restock), restock ? 2 : 1), 0, keys.Length - 1);
        public static string Label(bool restock) => Index(restock) == 0 ? "Off" : "Alt+" + keys[Index(restock)];

        public static void Cycle(bool? restock)
        {
            int next = restock.HasValue ? Index(restock.Value) : PrepareIndex;
            do next = (next + 1) % keys.Length;
            while (next != 0 && ((restock != true && next == Index(true)) ||
                (restock != false && next == Index(false)) || (restock.HasValue && next == PrepareIndex)));
            PlayerPrefs.SetInt(restock.HasValue ? Preference(restock.Value) : "Workshop.PrepareKey", next);
            PlayerPrefs.Save();
        }

        internal static bool Pressed(bool restock)
        {
            var key = keys[Index(restock)];
            return key != KeyCode.None && Input.GetKeyDown(key);
        }
    }
}
