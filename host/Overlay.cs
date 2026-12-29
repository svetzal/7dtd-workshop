using System;
using System.IO;
using UnityEngine;

namespace Workshop
{
    public sealed class WorkshopMod : IModApi
    {
        string payload;

        public void InitMod(Mod mod)
        {
            payload = Path.Combine(mod.Path, "Diagnostics.bytes");
            ModEvents.GameStartDone.RegisterHandler(Attach);
        }

        void Attach(ref ModEvents.SGameStartDoneData data)
        {
            var game = GameManager.Instance;
            if (!GameManager.IsDedicatedServer && !game.GetComponent<Overlay>())
                game.gameObject.AddComponent<Overlay>().Payload = payload;
        }
    }

    public sealed class Overlay : MonoBehaviour
    {
        internal string Payload;
        readonly ReloadableView view = new ReloadableView();
        bool open;
        bool stale;
        int tab, offset;
        int? stockpilePercent;
        const int Rows = 18;

        void Update()
        {
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool toggle = alt && Input.GetKeyDown(KeyCode.J);
            if (!open && !toggle) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            if (player == null || !ConnectionManager.Instance.IsSinglePlayer ||
                LocalPlayerUI.AnyCursorWindowOpen() || (toggle && open))
            {
                open = false;
                return;
            }
            bool changeTarget = alt && tab == 1 && Input.GetKeyDown(KeyCode.UpArrow);
            if (toggle || changeTarget || (alt && Input.GetKeyDown(KeyCode.DownArrow)))
            {
                open = true;
                int? target = changeTarget ? (stockpilePercent == 100 ? (int?)null : (stockpilePercent ?? 0) + 25) : stockpilePercent;
                try
                {
                    bool changed = view.Refresh(Payload, target);
                    if (changed) Debug.Log($"[Workshop] Loaded diagnostics revision {view.Revision}.");
                    stockpilePercent = target;
                    stale = false;
                }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    stale = true;
                }
                tab = toggle ? 0 : Math.Max(0, Math.Min(tab, view.Count - 1));
                offset = 0;
                return;
            }
            if (view.Count == 0) return;
            int step = (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0) -
                       (Input.GetKeyDown(KeyCode.LeftArrow) ? 1 : 0);
            if (step != 0)
            {
                tab = (tab + step + view.Count) % view.Count;
                offset = 0;
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) && offset + Rows < view.Current.LineCount(tab)) offset += Rows;
            if (Input.GetKeyDown(KeyCode.UpArrow)) offset = Math.Max(0, offset - Rows);
        }

        void OnGUI()
        {
            if (!open || Event.current.type != EventType.Repaint) return;
            if (view.Count == 0)
            {
                GUI.Box(new Rect(30, 60, 490, 36), "Workshop failed to load. Check the log and press Alt+Down to retry.");
                return;
            }
            view.Current.Draw(tab, offset, Rows, stale ? "Update failed - stale data" : $"Revision {view.Revision}");
        }
    }
}
