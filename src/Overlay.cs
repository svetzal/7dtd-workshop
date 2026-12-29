using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed class WorkshopMod : IModApi
    {
        public void InitMod(Mod mod) => ModEvents.GameStartDone.RegisterHandler(Attach);

        static void Attach(ref ModEvents.SGameStartDoneData data)
        {
            var game = GameManager.Instance;
            if (!GameManager.IsDedicatedServer && !game.GetComponent<Overlay>())
                game.gameObject.AddComponent<Overlay>();
        }
    }

    public sealed class Overlay : MonoBehaviour
    {
        List<Page> pages;
        int tab, offset;
        int? stockpilePercent;
        const int Rows = 18;
        GUIStyle title, body, hint;

        void Update()
        {
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool toggle = alt && Input.GetKeyDown(KeyCode.J);
            if (pages == null && !toggle) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            if (player == null || !ConnectionManager.Instance.IsSinglePlayer ||
                LocalPlayerUI.AnyCursorWindowOpen() || (toggle && pages != null))
            {
                pages = null;
                return;
            }
            bool changeTarget = alt && tab == 1 && Input.GetKeyDown(KeyCode.UpArrow);
            if (changeTarget) stockpilePercent = stockpilePercent == 100 ? (int?)null : (stockpilePercent ?? 0) + 25;
            if (toggle || changeTarget || (alt && Input.GetKeyDown(KeyCode.DownArrow)))
            {
                try
                {
                    pages = Survey.Read(world, player, stockpilePercent);
                    Debug.Log($"[Workshop] Read {pages.Count - 4} stations and {pages[2].Lines.Count} item types.");
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    pages = new List<Page> { new Page("Scan failed. See the game log.") };
                }
                tab = toggle ? 0 : Math.Min(tab, pages.Count - 1);
                offset = 0;
                return;
            }
            int step = (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0) -
                       (Input.GetKeyDown(KeyCode.LeftArrow) ? 1 : 0);
            if (step != 0)
            {
                tab = (tab + step + pages.Count) % pages.Count;
                offset = 0;
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) && offset + Rows < pages[tab].Lines.Count) offset += Rows;
            if (Input.GetKeyDown(KeyCode.UpArrow)) offset = Math.Max(0, offset - Rows);
        }

        static GUIStyle Text(int size, Color colour) => new GUIStyle(GUI.skin.label)
        {
            fontSize = size, normal = { textColor = colour }, richText = false,
            wordWrap = false, clipping = TextClipping.Clip
        };

        void OnGUI()
        {
            if (pages == null || Event.current.type != EventType.Repaint) return;
            title ??= Text(24, Color.white);
            body ??= Text(17, new Color(.9f, .94f, .96f));
            hint ??= Text(16, new Color(.48f, .87f, .79f));
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 680f);
            var matrix = GUI.matrix;
            var colour = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 940 * scale) / 2,
                (Screen.height - 614 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            try
            {
                var page = pages[tab];
                int n = page.Lines.Count;
                GUI.color = new Color(.04f, .07f, .1f, .97f);
                GUI.DrawTexture(new Rect(0, 0, 940, 614), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(26, 18, 880, 26),
                    $"WORKSHOP    /    {Report.Radius} m snapshot      {tab + 1} of {pages.Count}                                      " +
                    $"Rows {(n == 0 ? 0 : offset + 1)}-{Math.Min(offset + Rows, n)} of {n}", hint);
                GUI.Label(new Rect(26, 48, 880, 38), page.Title, title);
                for (int i = 0; i < Rows && i + offset < n; i++)
                    GUI.Label(new Rect(26, 97 + i * 25, 888, 25), page.Lines[offset + i], body);
                if (n == 0) GUI.Label(new Rect(26, 97, 880, 28), "Nothing found in range.", body);
                GUI.Label(new Rect(26, 572, 890, 30),
                    "Left / Right   switch view       Up / Down   page       Alt+Down   refresh       Alt+J   close", hint);
            }
            finally
            {
                GUI.color = colour;
                GUI.matrix = matrix;
            }
        }
    }
}
