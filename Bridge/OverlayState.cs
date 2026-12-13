using System;
using BepInEx.Logging;
using CloverMod.Configuration;
using CloverMod.Core;
using UnityEngine;

namespace CloverMod.Bridge
{
    /// <summary>
    /// What the open overlay does to the game, the same as the IMGUI menu: free the cursor, stop camera input,
    /// pause while it is open (Pause while open), and on closing put the time scale back, or set the global game
    /// speed the player picked meanwhile. <see cref="Lost"/> undoes it all when the overlay goes away.
    /// </summary>
    internal sealed class OverlayState
    {
        private const string CameraReason = "CloverMod.Overlay";

        private readonly ModConfig config;
        private readonly ManualLogSource log;

        private bool open;
        private float previousTimeScale = 1f;
        private float targetGameSpeed = 1f;
        private bool gameSpeedChanged;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;

        public OverlayState(ModConfig config, ManualLogSource log)
        {
            this.config = config;
            this.log = log;
        }

        public bool Open => open;

        /// <summary>The game speed the slider shows: what the game ran at when the overlay opened, or the new target.</summary>
        public float TargetGameSpeed => gameSpeedChanged ? targetGameSpeed : (open ? targetGameSpeed : CurrentSpeed());

        public void Toggled(bool isOpen)
        {
            if (isOpen == open)
            {
                return;
            }

            if (isOpen)
            {
                previousCursorLock = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                previousTimeScale = Time.timeScale;
                targetGameSpeed = previousTimeScale > 0f ? previousTimeScale : 1f;
                gameSpeedChanged = false;
                open = true;

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (config.PauseWhileOpen.Value)
                {
                    Time.timeScale = 0f;
                }

                try
                {
                    CameraController.DisableReason_Add(CameraReason);
                }
                catch (Exception exception)
                {
                    log.LogWarning($"Could not disable camera input: {exception.Message}");
                }

                log.LogInfo("CloverMod overlay opened.");
                return;
            }

            open = false;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            Time.timeScale = gameSpeedChanged ? targetGameSpeed : previousTimeScale;

            try
            {
                CameraController.DisableReason_Remove(CameraReason);
            }
            catch (Exception exception)
            {
                log.LogWarning($"Could not restore camera input: {exception.Message}");
            }

            log.LogInfo("CloverMod overlay closed.");
        }

        /// <summary>The overlay went away (closed, panic key, crashed): close it as if hidden.</summary>
        public void Lost()
        {
            Toggled(false);
            gameSpeedChanged = false;
        }

        /// <summary>The same rules as the IMGUI menu's speed slider: 0.25x to 4x, applied at once unless the game is paused.</summary>
        public ActionResult SetGameSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                return ActionResult.Failure("Game speed must be a finite number.");
            }

            targetGameSpeed = Mathf.Clamp(speed, 0.25f, 4f);
            gameSpeedChanged = true;
            if (!open || !config.PauseWhileOpen.Value)
            {
                Time.timeScale = targetGameSpeed;
            }

            return ActionResult.Success($"Global game speed target set to {targetGameSpeed:0.00}x.");
        }

        /// <summary>Pause while open was switched: pause now, or run at the target speed.</summary>
        public void PauseChanged()
        {
            if (open)
            {
                Time.timeScale = config.PauseWhileOpen.Value ? 0f : TargetGameSpeed;
            }
        }

        /// <summary>Every frame after the game's own LateUpdate: keep the cursor free and the game paused while open.</summary>
        public void LateUpdate()
        {
            if (!open)
            {
                return;
            }

            if (config.PauseWhileOpen.Value && Time.timeScale > 0f)
            {
                // The game unpaused itself under the overlay (focus back, its own pause menu): remember
                // what it wanted so closing puts that back, and stay paused meanwhile.
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static float CurrentSpeed() => Time.timeScale > 0f ? Time.timeScale : 1f;
    }
}
