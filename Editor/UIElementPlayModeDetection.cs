using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.LowLevel;

namespace UIElementHighlighterTool.Editor
{
    // Lets the shortcut work in the Game view during Play mode. Key presses there go to the game, not to
    // editor windows, so they are read with the game's own input from a system injected into the player loop.
    [InitializeOnLoad]
    public static class UIElementPlayModeDetection
    {
        // Marker type identifying the injected player loop system.
        private struct UIElementHighlighterPlayModeUpdate
        {
        }

        static UIElementPlayModeDetection()
        {
            #pragma warning disable UDR0001
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            #pragma warning restore UDR0001

            // A script recompile during Play mode reloads the domain, which resets the player loop.
            if (EditorApplication.isPlaying)
            {
                Install();
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Install();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                Uninstall();
                UIElementGameViewHighlight.Destroy();
            }
        }

        private static void Install()
        {
            PlayerLoopSystem rootLoop = PlayerLoop.GetCurrentPlayerLoop();
            if (rootLoop.subSystemList == null || ContainsSystem(rootLoop))
            {
                return;
            }

            for (int i = 0; i < rootLoop.subSystemList.Length; i++)
            {
                PlayerLoopSystem phase = rootLoop.subSystemList[i];
                if (phase.type != typeof(UnityEngine.PlayerLoop.Update))
                {
                    continue;
                }

                List<PlayerLoopSystem> phaseSystems = phase.subSystemList != null
                    ? new List<PlayerLoopSystem>(phase.subSystemList)
                    : new List<PlayerLoopSystem>();

                phaseSystems.Add(new PlayerLoopSystem
                {
                    type = typeof(UIElementHighlighterPlayModeUpdate),
                    updateDelegate = OnPlayerLoopUpdate
                });

                phase.subSystemList = phaseSystems.ToArray();
                rootLoop.subSystemList[i] = phase;
                PlayerLoop.SetPlayerLoop(rootLoop);
                return;
            }
        }

        private static void Uninstall()
        {
            PlayerLoopSystem rootLoop = PlayerLoop.GetCurrentPlayerLoop();
            if (rootLoop.subSystemList == null || !ContainsSystem(rootLoop))
            {
                return;
            }

            for (int i = 0; i < rootLoop.subSystemList.Length; i++)
            {
                PlayerLoopSystem phase = rootLoop.subSystemList[i];
                if (phase.subSystemList == null)
                {
                    continue;
                }

                List<PlayerLoopSystem> phaseSystems = new List<PlayerLoopSystem>(phase.subSystemList);
                if (phaseSystems.RemoveAll(system => system.type == typeof(UIElementHighlighterPlayModeUpdate)) == 0)
                {
                    continue;
                }

                phase.subSystemList = phaseSystems.ToArray();
                rootLoop.subSystemList[i] = phase;
            }

            PlayerLoop.SetPlayerLoop(rootLoop);
        }

        private static bool ContainsSystem(PlayerLoopSystem rootLoop)
        {
            foreach (PlayerLoopSystem phase in rootLoop.subSystemList)
            {
                if (phase.subSystemList == null)
                {
                    continue;
                }

                foreach (PlayerLoopSystem system in phase.subSystemList)
                {
                    if (system.type == typeof(UIElementHighlighterPlayModeUpdate))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void OnPlayerLoopUpdate()
        {
            // The editor also ticks the player loop outside Play mode.
            if (!Application.isPlaying)
            {
                return;
            }

            if (!UIElementClickDetection.IsEnabled)
            {
                UIElementGameViewHighlight.Hide();
                return;
            }

            UIElementGameViewHighlight.Refresh();

#if ENABLE_LEGACY_INPUT_MANAGER
            if (!IsShortcutPressed(UIElementHighlighterUtils.LoadShortcut()))
            {
                return;
            }

            Vector2 mousePosition = Input.mousePosition;
            if (!new Rect(0f, 0f, Screen.width, Screen.height).Contains(mousePosition))
            {
                return;
            }

            UIElementClickDetection.DetectElementsInGameView(mousePosition);
#endif
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private static bool IsShortcutPressed(UIElementHighlighterBinding binding)
        {
            bool mainPressed = binding.IsMouse
                ? Input.GetMouseButtonDown(binding.mouseButton)
                : Input.GetKeyDown(binding.mainKey);

            if (!mainPressed)
            {
                return false;
            }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                        Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

            return binding.ctrl == ctrl && binding.shift == shift && binding.alt == alt;
        }
#endif
    }
}
