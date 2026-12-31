using UnityEngine;

namespace Workshop
{
    public sealed partial class Overlay
    {
        PlayerMoveController captured;
        bool clicked;
        int? selectedButton;
        GUIStyle buttonText;

        // Keep the pointer across Workshop tabs. Leave the
        // game's own modal windows and any other cursor override alone.
        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (!open || !Application.isFocused || game == null ||
                LocalPlayerUI.AnyCursorWindowOpen())
            {
                ReleasePointer();
                return;
            }
            if (captured != null || game.GetCursorEnabledOverride()) return;
            var player = game.World?.GetPrimaryPlayer();
            if (player == null || player.MoveController == null || !player.MoveController.bCanControlOverride) return;
            captured = player.MoveController;
            InControl.InputManager.OnUpdate += ConsumeEscape;
            captured.SetControllableOverride(false);
            game.SetCursorEnabledOverride(true, true);
        }

        // InControl has sampled Menu here, before the game dispatches global hotkeys.
        // Keep Unity's Escape press for Overlay.Update, even if it runs later.
        void ConsumeEscape(ulong tick, float delta)
        {
            if (captured != null)
                MenuInput.ConsumeEscape(captured.playerInput?.Menu, Input.GetKeyDown(KeyCode.Escape));
        }

        void OnDisable() => EndSession();

        void ReleasePointer()
        {
            submit = false;
            clicked = false;
            selectedButton = null;
            if (ReferenceEquals(captured, null)) return;
            InControl.InputManager.OnUpdate -= ConsumeEscape;
            if (captured != null) captured.SetControllableOverride(true);
            captured = null;
            var game = GameManager.Instance;
            if (game != null) game.SetCursorEnabledOverride(false, LocalPlayerUI.AnyCursorWindowOpen());
        }

        void DrawForgeControls()
        {
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            var rect = new Rect(Screen.width / 2f + 280 * scale, Screen.height / 2f - 263 * scale,
                162 * scale, 43 * scale);
            bool enabled = GUI.enabled;
            var color = GUI.color;
            try
            {
                GUI.enabled = enabled && captured != null && !stale && view.Current is IForgeAutomation;
                bool repaint = Event.current.type == EventType.Repaint;
                var gold = new Color(.91f, .84f, .64f);
                var grey = new Color(.86f, .86f, .86f);
                var dark = new Color(.16f, .16f, .16f);
                var hoverFill = new Color(.42f, .38f, .28f);
                void Fill(Rect area, Color tint)
                {
                    GUI.color = tint;
                    GUI.DrawTexture(area, Texture2D.whiteTexture);
                }
                buttonText ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                buttonText.fontSize = Mathf.RoundToInt(17 * scale);
                float left = Screen.width / 2f - 286 * scale;
                if (repaint)
                {
                    GUI.color = Color.white;
                    buttonText.normal.textColor = Color.white;
                    GUI.Label(new Rect(left, rect.y, 98 * scale, rect.height), "Keep / box", buttonText);
                }
                left += 102 * scale;
                for (int i = 0; i < ForgeRun.Reserves.Length; i++)
                {
                    int percent = ForgeRun.Reserves[i];
                    float width = 86 * scale;
                    var option = new Rect(left, rect.y, width, rect.height);
                    left += width + 4 * scale;
                    if (GUI.Button(option, GUIContent.none, GUIStyle.none)) selectedButton = i;
                    if (!repaint) continue;
                    bool selected = run.ReserveIndex == i;
                    bool over = GUI.enabled && option.Contains(Event.current.mousePosition);
                    Fill(option, selected ? gold : over ? hoverFill : dark);
                    GUI.color = Color.white;
                    buttonText.normal.textColor = selected ? Color.black : over ? Color.white : grey;
                    GUI.Label(option, $"{percent}%", buttonText);
                }
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) clicked = true;
                if (!repaint) return;
                bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
                var accent = run.Active ? gold : grey;
                Fill(rect, hover ? Color.white : accent);
                var inner = new Rect(rect.x + scale, rect.y + scale, rect.width - 2 * scale, rect.height - 2 * scale);
                Fill(inner, hover ? hoverFill : dark);
                Fill(new Rect(rect.x + 12 * scale, rect.y + 11 * scale, 42 * scale, 21 * scale), accent);
                Fill(new Rect(rect.x + (run.Active ? 36 : 15) * scale, rect.y + 14 * scale, 15 * scale, 15 * scale), Color.black);
                buttonText.normal.textColor = Color.white;
                GUI.color = Color.white;
                buttonText.fontSize = Mathf.RoundToInt(14 * scale);
                GUI.Label(new Rect(rect.x + 56 * scale, rect.y, 103 * scale, rect.height), run.ButtonLabel, buttonText);
            }
            finally
            {
                GUI.color = color;
                GUI.enabled = enabled;
            }
        }
    }
}
