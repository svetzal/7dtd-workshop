using UnityEngine;

namespace Workshop
{
    internal enum Delivery { Manual, Local, Remote }
    internal enum Ingredients { StorageFirst, BackpackFirst, StorageOnly }

    internal static class Settings
    {
        const string Prefix = "Workshop.";
        public static RecipePreference Preference { get; private set; }
        public static int Radius { get; private set; } = 15;
        public static Delivery Pickup { get; private set; } = Delivery.Local;
        public static Ingredients Sources { get; private set; } = Ingredients.StorageFirst;

        public static void Load() => Set(PlayerPrefs.GetInt(Prefix + "Radius", 15),
            PlayerPrefs.GetInt(Prefix + "Delivery", 1), PlayerPrefs.GetInt(Prefix + "Ingredients", 0),
            PlayerPrefs.GetInt(Prefix + "RecipePreference", 0));

        internal static void Set(int radius, int delivery, int sources, int preference = 0)
        {
            Preference = preference >= 0 && preference <= 2 ? (RecipePreference)preference : RecipePreference.Selected;
            Radius = radius >= 5 && radius <= 30 && radius % 5 == 0 ? radius : 15;
            Pickup = delivery >= 0 && delivery <= 2 ? (Delivery)delivery : Delivery.Local;
            Sources = sources >= 0 && sources <= 2 ? (Ingredients)sources : Ingredients.StorageFirst;
        }

        public static void Save(int radius, Delivery delivery, Ingredients sources, RecipePreference preference)
        {
            Set(radius, (int)delivery, (int)sources, (int)preference);
            PlayerPrefs.SetInt(Prefix + "RecipePreference", (int)Preference);
            PlayerPrefs.SetInt(Prefix + "Radius", Radius);
            PlayerPrefs.SetInt(Prefix + "Delivery", (int)Pickup);
            PlayerPrefs.SetInt(Prefix + "Ingredients", (int)Sources);
            PlayerPrefs.Save();
        }

        public static bool CanDeliver(Vector3 player, Vector3 origin, WorkshopBase site = null)
        {
            int radius = site?.Radius ?? Radius;
            return Pickup == Delivery.Remote || (Pickup == Delivery.Local && (player - origin).sqrMagnitude <= radius * radius);
        }
    }
}
