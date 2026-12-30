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
            payload = Path.Combine(mod.Path, "WorkshopPlans.bytes");
            ModEvents.GameStartDone.RegisterHandler(Attach);
            ModEvents.WorldShuttingDown.RegisterHandler(XUiC_WorkshopPlan.ResetPlan);
            ModEvents.WorldShuttingDown.RegisterHandler(Shutdown);
        }

        void Shutdown(ref ModEvents.SWorldShuttingDownData data)
        {
            WorkshopBase.Release();
            GameManager.Instance?.GetComponent<Overlay>()?.EndSession();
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
        internal void EndSession()
        {
            open = false;
            run.Stop();
            WorkshopBase.Release();
            ReleasePointer();
        }

        float nextBaseCheck;
        bool open, pinClicked;
        bool stale, submit;
        int tab, offset;
        const int Rows = 6;

        void Update()
        {
            bool pin = pinClicked;
            pinClicked = false;
            bool request = submit;
            submit = false;
            bool click = clicked;
            clicked = false;
            int? selection = selectedButton;
            selectedButton = null;
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool toggle = (alt && Input.GetKeyDown(KeyCode.J)) || (open && Input.GetKeyDown(KeyCode.Escape));
            var activity = view.Current as IWorkshopActivity;
            bool background = !stale && activity?.HasWork == true;
            if (!open && !toggle && !run.Active && !background && !WorkshopBase.Pinned) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            bool solo = player != null && ConnectionManager.Instance.IsSinglePlayer;
            WorkshopBase.CheckSession(world, solo);
            if (WorkshopBase.Pinned && open && Time.unscaledTime >= nextBaseCheck)
            {
                nextBaseCheck = Time.unscaledTime + 1;
                WorkshopBase.Ready(world);
            }
            bool blocked = !solo || LocalPlayerUI.AnyCursorWindowOpen();
            bool planner = !blocked && open && tab == 1 && !toggle;
            if (planner && !selection.HasValue && alt && Input.GetKeyDown(KeyCode.UpArrow))
                selection = (run.ReserveIndex + 1) % ForgeRun.Reserves.Length;
            bool changeReserve = planner && selection.HasValue && selection.Value != run.ReserveIndex;
            var editor = view.Current as IPlanEditor;
            bool dispatch = editor?.InvalidQuantity != true && request && open && !toggle && !blocked && !stale && captured != null &&
                tab == 0 && view.Current is ICraftSubmission && Application.isFocused &&
                !player.IsDead() && !GameManager.Instance.IsPaused();
            bool changeBase = pin && open && tab == 0 && !blocked && !toggle && !stale &&
                captured != null && Application.isFocused && !player.IsDead() && !GameManager.Instance.IsPaused();
            bool wasPinned = WorkshopBase.Pinned;
            bool refresh = changeBase || dispatch || toggle || (open && alt && Input.GetKeyDown(KeyCode.DownArrow));
            if (planner && !changeReserve && (click || (alt && Input.GetKeyDown(KeyCode.Backslash))))
                run.Toggle(world, view.Current as IForgeAutomation, stale);
            if (changeBase)
            {
                try
                {
                    if (wasPinned)
                    {
                        run.Stop();
                        WorkshopBase.Forget(GameIO.GetSaveGameDir());
                    }
                    else if (view.Current is IForgeAutomation automation)
                    {
                        WorkshopBase.Remember(GameIO.GetSaveGameDir(), world, player.position, activity?.Radius ?? 15);
                        if (!run.Active) run.Toggle(world, automation, false);
                        Debug.Log($"[Workshop] Base pinned at {WorkshopBase.Coordinates}");
                    }
                }
                catch (Exception failure)
                {
                    run.Stop("Pin failed - check game log");
                    Debug.LogException(failure);
                }
            }
            if (run.Active)
            {
                try
                {
                    run.Tick(world, solo, blocked || refresh || changeReserve || player.IsDead() ||
                        GameManager.Instance.IsPaused(), Time.unscaledTime);
                }
                catch (Exception failure) { Debug.LogException(failure); }
            }
            if (background && !blocked && !refresh && !changeReserve &&
                Application.isFocused && !player.IsDead() && !GameManager.Instance.IsPaused())
            {
                try { activity.Tick(world, player, Time.unscaledTime); }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    stale = true;
                    run.Stop();
                }
            }
            if (blocked || (toggle && open))
            {
                open = false;
                return;
            }
            if (!open && !toggle) return;
            if (changeReserve || refresh)
            {
                open = true;
                int reserve = changeReserve ? ForgeRun.Reserves[selection.Value] : run.Reserve;
                try
                {
                    if (changeReserve) run.Select(selection.Value);
                    var results = dispatch
                        ? XUiC_WorkshopPlan.SubmitPlan((ICraftSubmission)view.Current)
                        : null;
                    bool changed = view.Refresh(Payload, reserve);
                    if (results != null && view.Current is ICraftSubmission updated) updated.ShowResults(results);
                    if (changed)
                    {
                        run.Stop();
                        Debug.Log($"[Workshop] Loaded diagnostics revision {view.Revision}.");
                    }
                    if (!WorkshopBase.Pinned && !changeBase && view.Current is IWorkshopActivity current &&
                        WorkshopBase.Restore(GameIO.GetSaveGameDir(), world, current.Radius))
                        view.Current.Scan(reserve);
                    stale = false;
                }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    run.Stop();
                    stale = true;
                }
                if (toggle) tab = 0;
                offset = 0;
                return;
            }
            if (view.Count == 0) return;
            if (editor?.Changed == true && !stale)
            {
                try { view.Current.Scan(run.Reserve); }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    run.Stop();
                    stale = true;
                }
            }
            int step = (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0) -
                       (Input.GetKeyDown(KeyCode.LeftArrow) ? 1 : 0);
            if (editor?.Typing == true) step = 0;
            if (editor?.RequestedTab != null)
            {
                step = editor.RequestedTab.Value - tab;
                editor.RequestedTab = null;
            }
            if (step != 0)
            {
                tab = (tab + step + view.Count) % view.Count;
                offset = 0;
            }
            offset = WorkshopLayout.ClampPage(offset, Rows, view.Current.LineCount(tab));
            int page = editor?.PageStep ?? 0;
            if (editor != null) editor.PageStep = 0;
            if ((page > 0 || Input.GetKeyDown(KeyCode.DownArrow)) && offset + Rows < view.Current.LineCount(tab)) offset += Rows;
            if (page < 0 || Input.GetKeyDown(KeyCode.UpArrow)) offset = Math.Max(0, offset - Rows);
        }

        void DrawBase()
        {
            if (tab != 0 || !(view.Current is IForgeAutomation)) return;
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && captured != null && !stale;
                var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(18 * scale), fontStyle = FontStyle.Bold };
                string label = WorkshopBase.Pinned ? $"Stop base   {WorkshopBase.Coordinates}" : "Pin base here + Auto";
                if (GUI.Button(new Rect(Screen.width / 2f - 78 * scale, Screen.height / 2f - 258 * scale,
                    320 * scale, 40 * scale), label, style)) pinClicked = true;
            }
            finally { GUI.enabled = enabled; }
        }

        void DrawSubmit()
        {
            if (view.Count == 0 || tab != 0 || !(view.Current is ICraftSubmission)) return;
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && captured != null && !stale && XUiC_WorkshopPlan.Jobs.Count > 0 &&
                    (view.Current as IPlanEditor)?.InvalidQuantity != true;
                var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(19 * scale), fontStyle = FontStyle.Bold };
                if (GUI.Button(new Rect(Screen.width / 2f + 256 * scale, Screen.height / 2f - 258 * scale,
                    186 * scale, 40 * scale), "Submit plan", style)) submit = true;
            }
            finally { GUI.enabled = enabled; }
        }

        void OnGUI()
        {
            if (!open) return;
            if (view.Count == 0)
            {
                GUI.Box(new Rect(30, 60, 490, 36), "Workshop failed to load. Check the log and press Alt+Down to retry.");
                return;
            }
            string status = stale ? "Update failed - stale data" : WorkshopBase.Pinned ? $"Base {WorkshopBase.ActiveChunks}/{WorkshopBase.RequiredChunks} chunks" : $"Revision {view.Revision}";
            if (run.Active || tab == 1) status += "     Auto " + run.Status;
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && captured != null && !stale;
                view.Current.Draw(tab, offset, Rows, status);
            }
            finally { GUI.enabled = enabled; }
            DrawBase();
            DrawSubmit();
            if (tab == 1) DrawForgeControls();
        }
    }
}
