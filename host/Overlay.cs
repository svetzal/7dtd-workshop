using System;
using System.IO;
using System.Linq;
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
            ModEvents.PlayerSpawnedInWorld.RegisterHandler(Spawn);
            ModEvents.WorldShuttingDown.RegisterHandler(XUiC_WorkshopPlan.ResetPlan);
            ModEvents.WorldShuttingDown.RegisterHandler(Shutdown);
        }

        void Spawn(ref ModEvents.SPlayerSpawnedInWorldData data)
        {
            if (data.IsLocalPlayer && ConnectionManager.Instance.IsSinglePlayer && Bases.Nearby == null)
                GameManager.Instance.GetComponent<Overlay>()?.StartMonitoring();
        }

        void Shutdown(ref ModEvents.SWorldShuttingDownData data)
        {
            Bases.Close();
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
        ForgeRun run => Bases.Selected?.Run;
        internal void StartMonitoring()
        {
            try
            {
                var save = GameIO.GetSaveGameDir();
                if (!File.Exists(Path.Combine(save, "WorkshopOrders.bin")) &&
                    !File.Exists(Path.Combine(save, "WorkshopDraft.bin")) &&
                    !File.Exists(Path.Combine(save, "WorkshopBases.txt")) &&
                    !File.Exists(Path.Combine(save, "WorkshopBase.txt"))) return;
                view.Refresh(Payload, 25);
                Bases.Restore((IForgeAutomation)view.Current);
                stale = false;
            }
            catch (Exception error) { stale = true; Debug.LogException(error); }
        }

        internal void EndSession()
        {
            pendingTransfer = null;
            open = false;
            Bases.Suspend();
            ReleasePointer();
        }

        (InventoryShortcut Shortcut, WorkshopBase Site, EntityPlayerLocal Player)? pendingTransfer;

        void FinishTransfer(World world, EntityPlayerLocal player, bool interrupted)
        {
            var request = pendingTransfer.Value;
            pendingTransfer = null;
            if (player != request.Player || request.Site != Bases.Selected) return;
            string message;
            try
            {
                var storage = (IInventoryView)view.Current;
                message = request.Shortcut.Advance(Time.unscaledTime, interrupted,
                    !interrupted && storage.CanLoadStorage(player), () => request.Site.Ready(world),
                    storage.ApplyBackpack, request.Site.Name);
                if (message == null) pendingTransfer = request;
                if (string.IsNullOrEmpty(message)) return;
            }
            catch (InvalidOperationException error) { message = error.Message; }
            catch (Exception error)
            {
                Debug.LogException(error);
                message = "Check your backpack and Workshop before trying again.";
            }
            GameManager.ShowTooltip(player, message, false, false, 3f);
        }

        bool open, clearTextFocus;
        bool stale, submit;
        int tab, offset;
        const int Rows = WorkshopLayout.Rows;

        void Update()
        {
            bool request = submit;
            submit = false;
            bool click = clicked;
            clicked = false;
            int? selection = selectedButton;
            selectedButton = null;
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool prepare = alt && !open && InventoryKeys.PreparePressed;
            bool shortcut = prepare || (alt && !open && (InventoryKeys.Pressed(false) || InventoryKeys.Pressed(true)));
            bool toggle = shortcut || (alt && Input.GetKeyDown(KeyCode.J)) || (open && Input.GetKeyDown(KeyCode.Escape));
            var activity = view.Current as IWorkshopActivity;
            bool background = !stale && activity?.HasWork == true;
            if (!pendingTransfer.HasValue && !open && !toggle && !background && !Bases.Locations.Any(b => b.Active || b.Automatic)) return;
            var world = GameManager.Instance.World;
            var player = world?.GetPrimaryPlayer();
            bool solo = player != null && ConnectionManager.Instance.IsSinglePlayer;
            Bases.Manage(world, solo, open && tab == WorkshopTabs.Craft && XUiC_WorkshopPlan.Jobs.Count > 0,
                (open && (tab == WorkshopTabs.Forges || tab == WorkshopTabs.Dew)) || ((pendingTransfer.HasValue || (open && tab == WorkshopTabs.Inventory)) && solo &&
                    view.Current is IInventoryView inventory && inventory.CanLoadStorage(player)), site => activity?.NeedsBase(site) == true);
            bool blocked = !solo || LocalPlayerUI.AnyCursorWindowOpen();
            bool planner = run != null && !blocked && open && tab == WorkshopTabs.Forges && !toggle;
            if (planner && !selection.HasValue && alt && Input.GetKeyDown(KeyCode.UpArrow))
                selection = (run.ReserveIndex + 1) % ForgeRun.Reserves.Length;
            bool changeReserve = planner && selection.HasValue && selection.Value != run.ReserveIndex;
            var editor = view.Current as IPlanEditor;
            bool dispatch = editor != null && !editor.ChoosingLocation && !editor.InvalidQuantity && request && open && !toggle && !blocked && !stale && captured != null &&
                tab == WorkshopTabs.Craft && view.Current is ICraftSubmission && Application.isFocused &&
                !player.IsDead() && !GameManager.Instance.IsPaused();
            bool refreshKey = open && alt && Input.GetKeyDown(KeyCode.DownArrow);
            if (refreshKey && !stale && tab == WorkshopTabs.Inventory && view.Current is IInventoryView organizer)
            {
                organizer.RefreshInventory();
                refreshKey = false;
                offset = 0;
            }
            bool refresh = dispatch || toggle || refreshKey;
            if (planner && !stale && !changeReserve && (click || (alt && Input.GetKeyDown(KeyCode.Backslash))) &&
                view.Current is IForgeAutomation automation)
            {
                try { Bases.Toggle(automation); }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    GameManager.ShowTooltip(player, "Could not save Auto-load. Previous setting kept.", false, false, 4f);
                }
            }
            foreach (var site in Bases.Locations)
            {
                if (!site.Automatic) continue;
                try
                {
                    site.Run.Tick(world, solo, blocked || refresh || changeReserve || player.IsDead() ||
                        GameManager.Instance.IsPaused(), Time.unscaledTime);
                }
                catch (Exception failure) { Debug.LogException(failure); }
            }
            bool suspended = blocked || !Application.isFocused || player.IsDead() || GameManager.Instance.IsPaused();
            if (pendingTransfer.HasValue)
            {
                FinishTransfer(world, player, suspended || toggle);
            }
            if (background && suspended)
                foreach (var site in Bases.Locations) site.ResetIdle();
            if (background && !suspended && !refresh && !changeReserve)
            {
                try { activity.Tick(world, player, Time.unscaledTime); }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    stale = true;
                    Bases.PauseAll("Background update failed");
                }
            }
            if (blocked || (toggle && open))
            {
                clearTextFocus = open && !blocked && editor?.Typing == true;
                open = false;
                return;
            }
            if (!open && !toggle) return;
            if (changeReserve || refresh)
            {
                open = true;
                int reserve = changeReserve ? ForgeRun.Reserves[selection.Value] : (run?.Reserve ?? 25);
                try
                {
                    if (changeReserve) Bases.SetReserve(selection.Value);
                    if (dispatch && !editor.ReviewSubmission(reserve)) return;
                    var results = dispatch
                        ? XUiC_WorkshopPlan.SubmitPlan((ICraftSubmission)view.Current)
                        : null;
                    bool changed = view.Refresh(Payload, reserve);
                    if (results != null && view.Current is ICraftSubmission updated) updated.ShowResults(results);
                    Bases.Restore((IForgeAutomation)view.Current, changed);
                    if (changed) Debug.Log($"[Workshop] Loaded diagnostics revision {view.Revision}.");
                    stale = false;
                    if (shortcut && view.Current is IInventoryView storage)
                    {
                        bool restock = InventoryKeys.Pressed(true);
                        var action = prepare ? InventoryKeys.PrepareAction : InventoryKeys.ActionFor(restock);
                        // Select the source before checking range, even if the last inventory view was Find.
                        storage.PreviewInventory(restock, prepare);
                        if (action != InventoryAction.Preview)
                        {
                            open = false;
                            if (!suspended)
                                pendingTransfer = (new InventoryShortcut(action, Time.unscaledTime), Bases.Selected, player);
                            return;
                        }
                    }
                }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    Bases.PauseAll("Refresh failed");
                    stale = true;
                }
                if (toggle) tab = WorkshopTabs.Opening(shortcut && !stale && view.Current is IInventoryView,
                    XUiC_WorkshopPlan.Jobs.Count > 0 || stale || view.Count <= WorkshopTabs.Home);
                offset = 0;
                return;
            }
            if (view.Count == 0) return;
            if (editor?.Changed == true && !stale && run != null)
            {
                try { view.Current.Scan(run.Reserve); }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    Bases.PauseAll("Scan failed");
                    stale = true;
                }
            }
            int step = (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0) -
                       (Input.GetKeyDown(KeyCode.LeftArrow) ? 1 : 0);
            if (editor?.Typing == true) step = 0;
            if (editor?.RequestedTab != null)
            {
                offset = 0;
                step = editor.RequestedTab.Value - tab;
                editor.RequestedTab = null;
            }
            if (step != 0)
            {
                tab = (tab + step + view.Count) % view.Count;
                offset = 0;
            }
            int page = editor?.PageStep ?? 0;
            if (editor != null) editor.PageStep = 0;
            if (page == 0 && !alt && Input.GetKeyDown(KeyCode.DownArrow)) page = 1;
            if (Input.GetKeyDown(KeyCode.UpArrow)) page = -1;
            offset = WorkshopLayout.TurnPage(offset, page, view.Current.LineCount(tab));
        }

        void DrawSubmit()
        {
            if (view.Count == 0 || tab != WorkshopTabs.Craft || !(view.Current is ICraftSubmission) || (view.Current as IPlanEditor)?.ChoosingLocation == true) return;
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
            // Update can close the overlay before IMGUI receives its keyboard event.
            if (clearTextFocus)
            {
                clearTextFocus = false;
                GUI.FocusControl(null);
                GUIUtility.keyboardControl = 0;
            }
            if (!open) return;
            // A focused IMGUI text field can receive Escape without a matching Input edge.
            var key = Event.current;
            if (MenuInput.CloseOnKey(captured?.playerInput?.Menu, key.rawType, key.keyCode))
            {
                GUI.FocusControl(null);
                GUIUtility.keyboardControl = 0;
                if (key.type != EventType.Used) key.Use();
                open = false;
                ReleasePointer();
                return;
            }
            if (view.Count == 0)
            {
                GUI.Box(new Rect(30, 60, 490, 36), "Workshop failed to load. Check the log and press Alt+Down to retry.");
                return;
            }
            string status = stale ? "Update failed - stale data" : tab == WorkshopTabs.Forges && Bases.Selected != Bases.Nearby ? $"{Bases.Selected.Name}   {Bases.Selected.ActiveChunks}/{Bases.Selected.RequiredChunks} chunks" : $"Revision {view.Revision}";
            if (run != null && tab == WorkshopTabs.Forges) status += "     Auto " + run.Status;
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && captured != null && !stale;
                view.Current.Draw(tab, offset, Rows, status);
            }
            finally { GUI.enabled = enabled; }
            DrawSubmit();
            if (tab == WorkshopTabs.Forges && run != null) DrawForgeControls();
        }
    }
}
