using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace WorkshopGuide
{
    public sealed class GuideMod : IModApi
    {
        string directory;

        public void InitMod(Mod mod)
        {
            directory = mod.Path;
            ModEvents.GameStartDone.RegisterHandler(Attach);
        }

        void Attach(ref ModEvents.SGameStartDoneData data)
        {
            if (!GameManager.IsDedicatedServer)
                GameManager.Instance.gameObject.AddComponent<GuideCamera>().Root = directory;
        }
    }

    // Only the in-game HUD checks this flag. Leave the saved crosshair preference alone.
    internal sealed class CaptureCrosshair
    {
        NGuiWdwInGameHUD hud;
        bool visible;

        public void Hide(NGuiWdwInGameHUD current)
        {
            visible = current.showCrosshair;
            hud = current;
            hud.showCrosshair = false;
        }

        public void Restore()
        {
            if (ReferenceEquals(hud, null)) return;
            hud.showCrosshair = visible;
            hud = null;
        }
    }

    public sealed class GuideCamera : MonoBehaviour
    {
        internal string Root;
        internal static readonly (int Tab, string Name)[] scenes = {
            (WorkshopTabs.Home, "home"),
            (WorkshopTabs.Home, "expedition"),
            (WorkshopTabs.Home, "hunting-return"),
            (WorkshopTabs.Home, "order-stopped"),
            (WorkshopTabs.Progress, "order-review"),
            (WorkshopTabs.Progress, "order-resumed"),
            (WorkshopTabs.Craft, "plan"),
            (WorkshopTabs.Craft, "plan-ready"),
            (WorkshopTabs.Progress, "progress"),
            (WorkshopTabs.Forges, "forges"),
            (WorkshopTabs.Dew, "dew"),
            (WorkshopTabs.Inventory, "stash"),
            (WorkshopTabs.Inventory, "vehicle-stash"),
            (WorkshopTabs.Inventory, "prepare"),
            (WorkshopTabs.Inventory, "restock"),
            (WorkshopTabs.Inventory, "boxes"),
            (WorkshopTabs.Inventory, "storage"),
            (WorkshopTabs.Inventory, "stash-rules"),
            (WorkshopTabs.Inventory, "loadouts"),
            (WorkshopTabs.Inventory, "backpack-update"),
            (WorkshopTabs.Inventory, "toolbelt"),
            (WorkshopTabs.Inventory, "belt-upgrades"),
            (WorkshopTabs.Inventory, "find"),
            (WorkshopTabs.Inventory, "organize"),
            (WorkshopTabs.Bases, "locations"),
            (WorkshopTabs.Bases, "workstations"),
            (WorkshopTabs.Settings, "settings-crafting"),
            (WorkshopTabs.Settings, "settings-inventory"),
            (WorkshopTabs.Settings, "settings-shortcuts"),
            (WorkshopTabs.Inventory, "vehicle-receipt"),
            (WorkshopTabs.Inventory, "engine-missing"),
            (WorkshopTabs.Inventory, "engine-picker"),
            (WorkshopTabs.Inventory, "engine-boxes"),
            (WorkshopTabs.Inventory, "engine-choose"),
            (WorkshopTabs.Inventory, "engine-pinned"),
            (WorkshopTabs.Inventory, "engine-review"),
            (WorkshopTabs.Inventory, "engine-receipt"),
            (WorkshopTabs.Inventory, "hunting-save"),
            (WorkshopTabs.Inventory, "hunting-belt"),
            (WorkshopTabs.Inventory, "hunting-prepare"),
            (WorkshopTabs.Home, "hunting-ready"),
            (WorkshopTabs.Inventory, "gear-saved"),
            (WorkshopTabs.Inventory, "gear-preview"),
            (WorkshopTabs.Inventory, "gear-result"),
            (WorkshopTabs.Inventory, "repair-preview"),
            (WorkshopTabs.Inventory, "repair-result"),
            (WorkshopTabs.Inventory, "repair-details"),
            (WorkshopTabs.Progress, "kits-started"),
            (WorkshopTabs.Home, "first-home"),
            (WorkshopTabs.Inventory, "first-preview"),
            (WorkshopTabs.Inventory, "first-keeping"),
            (WorkshopTabs.Inventory, "first-receipt")
        };
        readonly CaptureCrosshair crosshair = new CaptureCrosshair();
        Diagnostics view;
        int index, painted, lastFrame;
        World world;
        string output;

        bool Ready() => Application.isFocused && GameManager.Instance.World != null &&
            ConnectionManager.Instance.IsSinglePlayer && GameManager.Instance.World.GetPrimaryPlayer() != null &&
            !LocalPlayerUI.AnyCursorWindowOpen();

        void Update()
        {
            if (view != null)
            {
                if (!Ready() || world != GameManager.Instance.World || Time.frameCount - lastFrame > 60) Abort();
                return;
            }
            if (!Input.GetKeyDown(KeyCode.F8) || !Ready()) return;
            try
            {
                world = GameManager.Instance.World;
                output = Path.Combine(Root, "shots", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(output);
                Bases.Open(Root, world, 15);
                crosshair.Hide(LocalPlayerUI.GetUIForPlayer(world.GetPrimaryPlayer()).nguiWindowManager.InGameHUD);
                File.WriteAllText(Path.Combine(output, "screen.txt"), $"{Screen.width}x{Screen.height}");
                index = 0;
                BeginScene();
            }
            catch (Exception error) { Abort(); Debug.LogException(error); }
        }

        void BeginScene()
        {
            painted = 0;
            lastFrame = Time.frameCount;
            view = Diagnostics.Example(scenes[index], LocalPlayerUI.GetUIForPlayer(world.GetPrimaryPlayer()).xui, Root);
        }

        void OnDisable()
        {
            if (view != null) Abort();
        }

        void EndCapture()
        {
            crosshair.Restore();
            view = null;
            world = null;
            Bases.Close();
        }

        void Abort()
        {
            EndCapture();
            Debug.LogWarning("[WorkshopGuide] Capture cancelled. Incomplete sets are ignored.");
        }

        void OnGUI()
        {
            if (view == null || Event.current.type != EventType.Repaint || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            var mouse = Event.current.mousePosition;
            var depth = GUI.depth;
            var color = GUI.color;
            var matrix = GUI.matrix;
            try
            {
                GUI.depth = -10000;
                GUI.matrix = Matrix4x4.identity;
                Event.current.mousePosition = new Vector2(-100, -100);
                var crop = Bounds(Screen.width, Screen.height);
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(crop.x, Screen.height - crop.yMax, crop.width, crop.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                view.Paint(scenes[index].Tab);
                if (++painted == 3) StartCoroutine(Save(crop, lastFrame));
            }
            catch (Exception error) { Abort(); Debug.LogException(error); }
            finally
            {
                GUI.depth = depth;
                GUI.matrix = matrix;
                GUI.color = color;
                Event.current.mousePosition = mouse;
            }
        }

        internal static Rect Bounds(int width, int height)
        {
            float scale = WorkshopLayout.Scale(width, height);
            int left = (int)Math.Ceiling((width - 940 * scale) / 2);
            int bottom = (int)Math.Ceiling((height - 614 * scale) / 2);
            int top = (int)Math.Floor((height + 674 * scale) / 2);
            return new Rect(left, bottom, width - 2 * left, top - bottom);
        }

        IEnumerator Save(Rect crop, int frame)
        {
            yield return new WaitForEndOfFrame();
            if (view == null) yield break;
            Texture2D image = null;
            try
            {
                if (frame != Time.frameCount || !Ready() || !crop.Equals(Bounds(Screen.width, Screen.height)))
                    throw new InvalidOperationException("Frame changed before capture.");
                image = new Texture2D((int)crop.width, (int)crop.height, TextureFormat.RGB24, false);
                image.ReadPixels(crop, 0, 0, false);
                image.Apply(false);
                File.WriteAllBytes(Path.Combine(output, scenes[index].Name + ".png"), image.EncodeToPNG());
                if (++index < scenes.Length) BeginScene();
                else
                {
                    EndCapture();
                    File.WriteAllText(Path.Combine(output, "version.txt"), typeof(GuideCamera).Assembly.GetName().Version.ToString(3));
                    Debug.Log("[WorkshopGuide] Screenshots saved in " + output);
                }
            }
            catch (Exception error) { Abort(); Debug.LogException(error); }
            finally { if (image) Destroy(image); }
        }
    }
}
