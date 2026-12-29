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
            payload = Path.Combine(mod.Path, "WorkshopJobs.bytes");
            ModEvents.GameStartDone.RegisterHandler(Attach);
            ModEvents.WorldShuttingDown.RegisterHandler(XUiC_WorkshopPlan.ResetPlan);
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
        bool stale, submit;
        int? craftReserveIndex;
        int tab, offset;
        const int Rows = 18;

        void Update()
        {
            bool request = submit;
            submit = false;
            bool click = clicked;
            clicked = false;
            int? selection = selectedButton;
            selectedButton = null;
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool toggle = (alt && Input.GetKeyDown(KeyCode.J)) || (open && Input.GetKeyDown(KeyCode.Escape));
            if (!open && !toggle && !run.Active) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            bool solo = player != null && ConnectionManager.Instance.IsSinglePlayer;
            bool blocked = !solo || LocalPlayerUI.AnyCursorWindowOpen();
            bool planner = !blocked && open && tab == 1 && !toggle;
            if (planner && !selection.HasValue && alt && Input.GetKeyDown(KeyCode.UpArrow))
                selection = (run.ReserveIndex + 1) % ForgeRun.Reserves.Length;
            bool changeReserve = planner && selection.HasValue && selection.Value != run.ReserveIndex;
            bool dispatch = request && open && !toggle && !blocked && !stale && captured != null &&
                tab == view.Count - 1 && view.Current is ICraftSubmission && Application.isFocused &&
                !player.IsDead() && !GameManager.Instance.IsPaused();
            bool refresh = dispatch || toggle || (open && alt && Input.GetKeyDown(KeyCode.DownArrow));
            if (planner && !changeReserve && (click || (alt && Input.GetKeyDown(KeyCode.Backslash))))
                run.Toggle(world, view.Current as IForgeAutomation, stale);
            if (run.Active)
            {
                try
                {
                    run.Tick(world, solo, blocked || refresh || changeReserve || player.IsDead() ||
                        GameManager.Instance.IsPaused(), Time.unscaledTime);
                }
                catch (Exception failure) { Debug.LogException(failure); }
            }
            if (blocked || (toggle && open))
            {
                craftReserveIndex = null;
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
                    var results = dispatch
                        ? XUiC_WorkshopPlan.SubmitPlan((ICraftSubmission)view.Current,
                            ForgeRun.Reserves[craftReserveIndex ?? run.ReserveIndex])
                        : null;
                    bool changed = view.Refresh(Payload, reserve);
                    if (results != null && view.Current is ICraftSubmission updated) updated.ShowResults(results);
                    if (changeReserve) run.Select(selection.Value);
                    if (changed) run.Stop();
                    if (changed) Debug.Log($"[Workshop] Loaded diagnostics revision {view.Revision}.");
                    stale = false;
                }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    run.Stop();
                    stale = true;
                }
                tab = toggle ? 0 : dispatch ? view.Count - 1 : Math.Max(0, Math.Min(tab, view.Count - 1));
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

        void DrawSubmit()
        {
            if (view.Count == 0 || tab != view.Count - 1 || !(view.Current is ICraftSubmission)) return;
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 680f);
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && captured != null && !stale && XUiC_WorkshopPlan.Jobs.Count > 0;
                var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(19 * scale), fontStyle = FontStyle.Bold };
                int index = craftReserveIndex ?? run.ReserveIndex;
                if (GUI.Button(new Rect(Screen.width / 2f + 20 * scale, Screen.height / 2f - 258 * scale,
                    225 * scale, 40 * scale), $"Keep / box   {ForgeRun.Reserves[index]}%", style))
                    craftReserveIndex = (index + 1) % ForgeRun.Reserves.Length;
                if (GUI.Button(new Rect(Screen.width / 2f + 256 * scale, Screen.height / 2f - 258 * scale,
                    186 * scale, 40 * scale), "Submit plan", style)) submit = true;
            }
            finally { GUI.enabled = enabled; }
        }

        void OnGUI()
        {
            if (!open) return;
            if (Event.current.type != EventType.Repaint)
            {
                DrawSubmit();
                if (tab == 1 && view.Count > 1) DrawForgeControls();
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
            DrawSubmit();
            if (tab == 1) DrawForgeControls();
        }
    }
}
