using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ColorSortMaster.Core
{
    /// <summary>
    /// Routes the Android back gesture / Escape key to the screen that is currently visible.
    /// Handlers return true when they consumed the press (e.g. closing a popup).
    /// </summary>
    public class BackButtonHandler : MonoBehaviour
    {
        public static event Func<bool> OnBack;

        private static BackButtonHandler _instance;

        public static void Ensure()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("BackButtonHandler");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BackButtonHandler>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void Update()
        {
            if (!BackPressed()) return;

            Delegate[] handlers = OnBack?.GetInvocationList();
            if (handlers == null) return;

            for (int i = handlers.Length - 1; i >= 0; i--)
            {
                if (handlers[i] is Func<bool> handler && handler())
                {
                    return;
                }
            }
        }

        private static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }
    }
}
