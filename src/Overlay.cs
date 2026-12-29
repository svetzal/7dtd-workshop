using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed class Diagnostics : IWorkshopView, IForgeAutomation, ICraftSubmission
    {
        List<Page> pages;
        GUIStyle title, body, hint;

        public int Scan(int reservePercent)
        {
            var world = GameManager.Instance.World;
            pages = Survey.Read(world, world.GetPrimaryPlayer(), reservePercent);
            Debug.Log($"[Workshop] Read {pages.Count - 5} stations and {pages[2].Lines.Count} item types.");
            return pages.Count;
        }

        public void ShowResults(List<string> results) => pages[pages.Count - 1].Lines.InsertRange(0, results);

        public string Submit(Recipe recipe, int count, int tier, int reservePercent)
        {
            var world = GameManager.Instance.World;
            return Survey.Submit(world, world.GetPrimaryPlayer(), recipe, count, tier, reservePercent);
        }

        public Func<string> CreatePass(int reservePercent)
        {
            var lit = new HashSet<TileEntityWorkstation>();
            var world = GameManager.Instance.World;
            return () => Survey.Replenish(world, world.GetPrimaryPlayer(), reservePercent, lit);
        }

        public int LineCount(int tab) => pages[tab].Lines.Count;

        static GUIStyle Text(int size, Color colour) => new GUIStyle(GUI.skin.label)
        {
            fontSize = size, normal = { textColor = colour }, richText = false,
            wordWrap = false, clipping = TextClipping.Clip
        };

        public void Draw(int tab, int offset, int rows, string status)
        {
            title ??= Text(24, Color.white);
            body ??= Text(17, Color.white);
            hint ??= Text(16, new Color(.91f, .84f, .64f));
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 680f);
            var matrix = GUI.matrix;
            var colour = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 940 * scale) / 2,
                (Screen.height - 614 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            try
            {
                var page = pages[tab];
                string controls = tab == 1
                    ? "Alt+\\ start / stop auto    Alt+Up reserve    Alt+Down refresh    Left / Right views    Esc close"
                    : "Left / Right views    Up / Down page    Alt+Down refresh    Esc close";
                int n = page.Lines.Count;
                GUI.color = new Color(0, 0, 0, .95f);
                GUI.DrawTexture(new Rect(0, 0, 940, 614), Texture2D.whiteTexture);
                GUI.color = new Color(.36f, .36f, .36f, .92f);
                GUI.DrawTexture(new Rect(2, 44, 936, 568), Texture2D.whiteTexture);
                GUI.color = new Color(.23f, .23f, .23f, .86f);
                for (int row = 0; row < rows; row += 2)
                    GUI.DrawTexture(new Rect(2, 97 + row * 25, 936, 25), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(26, 18, 880, 26),
                    $"WORKSHOP    /    {Report.Radius} m snapshot      {tab + 1} of {pages.Count}       {status}       " +
                    $"Rows {(n == 0 ? 0 : offset + 1)}-{Math.Min(offset + rows, n)} of {n}", hint);
                GUI.Label(new Rect(26, 48, 880, 38), page.Title, title);
                for (int i = 0; i < rows && i + offset < n; i++)
                    GUI.Label(new Rect(26, 97 + i * 25, 888, 25), page.Lines[offset + i], body);
                if (n == 0) GUI.Label(new Rect(26, 97, 880, 28), "Nothing found in range.", body);
                GUI.Label(new Rect(26, 572, 890, 30),
                    controls, hint);
            }
            finally
            {
                GUI.color = colour;
                GUI.matrix = matrix;
            }
        }
    }
}
