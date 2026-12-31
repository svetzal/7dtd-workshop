using InControl;
using UnityEngine;

namespace Workshop
{
    internal static class MenuInput
    {
        public static bool CloseOnKey(OneAxisInputControl menu, EventType type, KeyCode key)
        {
            if (type != EventType.KeyDown || key != KeyCode.Escape) return false;
            ConsumeEscape(menu, true);
            return true;
        }

        public static void ConsumeEscape(OneAxisInputControl menu, bool escapePressed)
        {
            if (escapePressed) menu?.ClearInputState();
        }
    }
}
