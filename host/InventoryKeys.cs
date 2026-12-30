using UnityEngine;

namespace Workshop
{
    public interface IInventoryView
    {
        void PreviewInventory(bool restock);
        void RefreshInventory();
        bool CanLoadStorage(EntityPlayerLocal player);
    }

    public static class InventoryKeys
    {
        public const int Tab = 5;
        static readonly KeyCode[] keys = { KeyCode.None, KeyCode.K, KeyCode.L, KeyCode.I,
            KeyCode.O, KeyCode.U, KeyCode.H, KeyCode.B, KeyCode.N, KeyCode.M };

        static string Preference(bool restock) => restock ? "Workshop.RestockKey" : "Workshop.StashKey";
        static int Index(bool restock) => Mathf.Clamp(PlayerPrefs.GetInt(Preference(restock), restock ? 2 : 1), 0, keys.Length - 1);
        public static string Label(bool restock) => Index(restock) == 0 ? "Off" : "Alt+" + keys[Index(restock)];

        public static void Cycle(bool restock)
        {
            int next = (Index(restock) + 1) % keys.Length;
            if (next != 0 && next == Index(!restock)) next = (next + 1) % keys.Length;
            PlayerPrefs.SetInt(Preference(restock), next);
            PlayerPrefs.Save();
        }

        internal static bool Pressed(bool restock)
        {
            var key = keys[Index(restock)];
            return key != KeyCode.None && Input.GetKeyDown(key);
        }
    }
}
