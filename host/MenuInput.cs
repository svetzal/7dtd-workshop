using InControl;

namespace Workshop
{
    internal static class MenuInput
    {
        public static void ConsumeEscape(OneAxisInputControl menu, bool escapePressed)
        {
            if (escapePressed) menu?.ClearInputState();
        }
    }
}
