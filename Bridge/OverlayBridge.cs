using System;
using BepInEx.Logging;
using CloverMod.Configuration;
using CloverMod.Core;
using CloverMod.Patches;
using Laniakea.Bridge;
using UnityEngine.SceneManagement;

namespace CloverMod.Bridge
{
    /// <summary>
    /// The plugin's side of the Laniakea overlay: connects to the CloverMod menu, runs its button presses,
    /// keeps the settings in step, publishes live values and exports the game art. <see cref="Poll"/> runs every
    /// frame; when the menu goes away every effect of the open overlay is undone.
    /// </summary>
    internal sealed class OverlayBridge : IDisposable
    {
        private readonly LaniakeaLink link;
        private readonly ManualLogSource log;
        private readonly OverlayState state;
        private readonly LivePublisher publisher;
        private readonly SettingsSync sync;
        private readonly CommandRouter router;
        private readonly ArtExporter art;
        private bool disposed;

        public OverlayBridge(GameActions actions, ModConfig config, ManualLogSource log)
        {
            this.log = log;
            link = LaniakeaLink.Connect(BridgeContract.BridgeName);
            link.Log += line => log.LogInfo("[Laniakea] " + line);
            link.CallbackFailed += exception => log.LogError("[Laniakea] " + exception);

            state = new OverlayState(config, log);
            publisher = new LivePublisher(link, actions);
            sync = new SettingsSync(link, config, actions, state, publisher, log);
            router = new CommandRouter(link, actions, config, state, publisher, sync);
            art = new ArtExporter(link, log);

            router.Register();
            link.MenuConnected += OnConnected;
            link.MenuLost += OnLost;
            link.MenuToggled += OnToggled;
            link.Changed += (name, value) => sync.Changed(name, value);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>True while the CloverMod menu is connected.</summary>
        public bool Connected => link.Connected;

        /// <summary>True while the overlay is shown over the game.</summary>
        public bool Open => state.Open;

        public void Poll()
        {
            if (disposed)
            {
                return;
            }

            link.Poll();
            publisher.Tick();
            art.Tick();
        }

        public void LateUpdate()
        {
            if (!disposed)
            {
                state.LateUpdate();
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            state.Lost();
            router.Dispose();
            link.Dispose();
        }

        private void OnConnected()
        {
            log.LogInfo("CloverMod overlay connected.");
            SlotMachineAutoPatch.Suspended = false;
            publisher.Reset();
            sync.Connected();
            art.Reset();
            art.Queue();
            if (link.MenuOpen)
            {
                OnToggled(true);
            }
        }

        private void OnLost()
        {
            log.LogInfo("CloverMod overlay disconnected; restoring the game.");
            state.Lost();
            router.ResetConfirmations();
            SlotMachineAutoPatch.Suspended = true;
            SlotMachineAutoPatch.StopAutoMode();
            AnimationSpeedSafetyPatch.RestoreRequestedSpeed();
        }

        private void OnToggled(bool open)
        {
            router.ResetConfirmations();
            state.Toggled(open);
            if (open)
            {
                router.LoadInputs();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (link.Connected)
            {
                art.Queue();
                publisher.InvalidateCatalogs();
            }
        }
    }
}
