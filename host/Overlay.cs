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

    public sealed partial class Overlay : MonoBehaviour
    {
        internal string Payload;
        readonly ReloadableView view = new ReloadableView();
        readonly ForgeRun run = new ForgeRun();
        bool open;
        bool stale;
        int tab, offset;
        int? stockpilePercent;
        const int Rows = 18;

        void Update()
        {
            bool click = clicked;
            clicked = false;
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool toggle = alt && Input.GetKeyDown(KeyCode.J);
            if (!open && !toggle && !run.Active) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            bool solo = player != null && ConnectionManager.Instance.IsSinglePlayer;
            bool blocked = !solo || LocalPlayerUI.AnyCursorWindowOpen();
            bool configure = !blocked && open && tab == 1 && !toggle &&
                (click || (alt && Input.GetKeyDown(KeyCode.Backslash)));
            if (configure) run.Toggle(world, view.Current as IForgeAutomation, stockpilePercent, stale);
            bool refresh = toggle || (open && alt && Input.GetKeyDown(KeyCode.DownArrow));
            bool changeTarget = open && alt && tab == 1 && Input.GetKeyDown(KeyCode.UpArrow);
            if (run.Active)
            {
                try
                {
                    run.Tick(world, solo, blocked || refresh || changeTarget || player.IsDead() ||
                        GameManager.Instance.IsPaused(), Time.unscaledTime);
                }
                catch (Exception failure) { Debug.LogException(failure); }
            }
            if (blocked || (toggle && open))
            {
                open = false;
                return;
            }
            if (!open && !toggle) return;
            if (changeTarget || refresh)
            {
                open = true;
                int? target = changeTarget ? (stockpilePercent == 100 ? (int?)null : (stockpilePercent ?? 0) + 25) : stockpilePercent;
                try
                {
                    bool changed = view.Refresh(Payload, target);
                    if (changed || changeTarget) run.Stop();
                    if (changed) Debug.Log($"[Workshop] Loaded diagnostics revision {view.Revision}.");
                    stockpilePercent = target;
                    stale = false;
                }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    run.Stop();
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
            if (!open) return;
            if (Event.current.type != EventType.Repaint)
            {
                if (tab == 1 && view.Count > 1) DrawAutoButton();
                return;
            }
            if (view.Count == 0)
            {
                GUI.Box(new Rect(30, 60, 490, 36), "Workshop failed to load. Check the log and press Alt+Down to retry.");
                return;
            }
            string status = stale ? "Update failed - stale data" : $"Revision {view.Revision}";
            if (run.Active || tab == 1) status += "     Auto " + run.Status;
            view.Current.Draw(tab, offset, Rows, status);
            if (tab == 1) DrawAutoButton();
        }
    }
}
