using UnityEngine;

namespace Workshop
{
    public sealed partial class Overlay
    {
        PlayerMoveController captured;
        bool clicked;
        GUIStyle buttonText;

        // Give the planner the pointer only while its tab is visible. Leave the
        // game's own modal windows and any other cursor override alone.
        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (!open || tab != 1 || !Application.isFocused || game == null ||
                LocalPlayerUI.AnyCursorWindowOpen())
            {
                ReleasePointer();
                return;
            }
            if (captured != null || game.GetCursorEnabledOverride()) return;
            var player = game.World?.GetPrimaryPlayer();
            if (player == null || player.MoveController == null || !player.MoveController.bCanControlOverride) return;
            captured = player.MoveController;
            captured.SetControllableOverride(false);
            game.SetCursorEnabledOverride(true, true);
        }

        void OnDisable() => ReleasePointer();

        void ReleasePointer()
        {
            clicked = false;
            if (ReferenceEquals(captured, null)) return;
            if (captured != null) captured.SetControllableOverride(true);
            captured = null;
            var game = GameManager.Instance;
            if (game != null) game.SetCursorEnabledOverride(false, LocalPlayerUI.AnyCursorWindowOpen());
        }

        void DrawAutoButton()
        {
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 680f);
            var rect = new Rect(Screen.width / 2f + 280 * scale, Screen.height / 2f - 263 * scale,
                162 * scale, 43 * scale);
            bool enabled = GUI.enabled;
            var color = GUI.color;
            try
            {
                GUI.enabled = enabled && captured != null && !stale && view.Current is IForgeAutomation;
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) clicked = true;
                if (Event.current.type != EventType.Repaint) return;
                bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
                var accent = run.Active ? new Color(.34f, .89f, .72f) : new Color(.65f, .73f, .79f);
                void Fill(Rect area, Color tint)
                {
                    GUI.color = tint;
                    GUI.DrawTexture(area, Texture2D.whiteTexture);
                }
                Fill(rect, hover ? Color.white : accent);
                var inner = new Rect(rect.x + scale, rect.y + scale, rect.width - 2 * scale, rect.height - 2 * scale);
                Fill(inner, hover ? new Color(.14f, .23f, .27f) : new Color(.08f, .14f, .18f));
                Fill(new Rect(rect.x + 12 * scale, rect.y + 11 * scale, 42 * scale, 21 * scale), accent);
                Fill(new Rect(rect.x + (run.Active ? 36 : 15) * scale, rect.y + 14 * scale, 15 * scale, 15 * scale), Color.black);
                buttonText ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                buttonText.fontSize = Mathf.RoundToInt(17 * scale);
                GUI.color = Color.white;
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
