using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace WorkshopObserver
{
    public sealed class ObserverMod : IModApi
    {
        Recorder recorder;

        public void InitMod(Mod mod)
        {
            ModEvents.PlayerSpawnedInWorld.RegisterHandler(Spawn);
            ModEvents.WorldShuttingDown.RegisterHandler(Shutdown);
        }

        void Spawn(ref ModEvents.SPlayerSpawnedInWorldData data)
        {
            if (GameManager.IsDedicatedServer || !data.IsLocalPlayer) return;
            var game = GameManager.Instance;
            recorder = game.GetComponent<Recorder>() ?? game.gameObject.AddComponent<Recorder>();
            recorder.Control.Spawn(data.IsLocalPlayer, ConnectionManager.Instance?.IsSinglePlayer == true);
        }

        void Shutdown(ref ModEvents.SWorldShuttingDownData data) => recorder?.Leave();
    }

    public sealed class Recorder : MonoBehaviour
    {
        internal readonly SoloRecording Control = new SoloRecording();
        Session session;
        Type overlay;
        float next, marked, failed;

        void Update()
        {
            try
            {
                bool alt = Application.isFocused &&
                    (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
                bool toggle = alt && Input.GetKeyDown(KeyCode.F9);
                var game = GameManager.Instance;
                bool solo = ConnectionManager.Instance?.IsSinglePlayer == true;
                var player = solo ? game?.World?.GetPrimaryPlayer() : null;
                if (!Control.Update(solo, player?.bag?.ItemGrid != null, toggle))
                {
                    Stop();
                    return;
                }
                float now = Time.realtimeSinceStartup;
                if (session == null)
                {
                    overlay = AppDomain.CurrentDomain.GetAssemblies()
                        .Select(a => a.GetType("Workshop.Overlay")).FirstOrDefault(t => t != null);
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    if (!Path.IsPathRooted(home)) throw new IOException();
                    string folder = Path.Combine(home, ".workshop-observer");
                    Directory.CreateDirectory(folder);
                    string file = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-") + Guid.NewGuid().ToString("N") + ".jsonl";
                    session = new Session(new StreamWriter(new FileStream(Path.Combine(folder, file),
                        FileMode.CreateNew, FileAccess.Write, FileShare.Read)), now);
                    next = marked = 0;
                }
                if (alt && Input.GetKeyDown(KeyCode.F10))
                {
                    session.Bookmark(now);
                    marked = now + 2;
                }
                if (now < next) return;
                next = now + .1f;
                var box = LocalPlayerUI.GetUIForPlayer(player)?.xui?.LootContainer;
                session.Sample(now, player.bag.ItemGrid, box?.ItemGrid,
                    overlay == null ? null : game.GetComponent(overlay));
            }
            catch (Exception) { Stop(); Failure(); }
        }

        void OnGUI()
        {
            float now = Time.realtimeSinceStartup;
            if (session != null || now < failed)
                GUI.Box(new Rect(12, 12, 250, 32), session == null ? "Observer stopped (error)" :
                    now < marked ? "Observer recording • bookmarked" : "Observer recording • Alt+F9 stops");
        }

        void Failure()
        {
            Control.Pause();
            failed = Time.realtimeSinceStartup + 6;
            Debug.LogWarning("[WorkshopObserver] Recording stopped. Check disk access and Workshop compatibility.");
        }

        void OnDisable() => Stop();

        internal void Leave()
        {
            Control.Leave();
            Stop();
        }

        void Stop()
        {
            var previous = session;
            session = null;
            try { previous?.Finish(Time.realtimeSinceStartup); }
            catch (Exception) { Failure(); }
        }
    }
}
