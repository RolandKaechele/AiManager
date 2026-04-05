#if AIMANAGER_STM
using UnityEngine;
using StateManager.Runtime;

namespace AiManager.Runtime
{
    /// <summary>
    /// Optional bridge between AiManager and StateManager.
    /// Enable define <c>AIMANAGER_STM</c> in Player Settings › Scripting Define Symbols.
    /// <para>
    /// Calls <see cref="AiManager.FreezeAll"/> when the app enters
    /// <see cref="AppState.Cutscene"/>, <see cref="AppState.Dialogue"/>,
    /// <see cref="AppState.Paused"/>, or <see cref="AppState.MiniGame"/> states,
    /// and calls <see cref="AiManager.UnfreezeAll"/> when returning to
    /// <see cref="AppState.Gameplay"/>.
    /// </para>
    /// </summary>
    [AddComponentMenu("AiManager/State Manager Bridge")]
    [DisallowMultipleComponent]
    public class StateManagerBridge : MonoBehaviour
    {
        private AiManager _ai;
        private StateManager.Runtime.StateManager _state;

        private void Awake()
        {
            _ai    = GetComponent<AiManager>() ?? FindFirstObjectByType<AiManager>();
            _state = GetComponent<StateManager.Runtime.StateManager>()
                     ?? FindFirstObjectByType<StateManager.Runtime.StateManager>();

            if (_ai    == null) Debug.LogWarning("[AiManager/StateManagerBridge] AiManager not found.");
            if (_state == null) Debug.LogWarning("[AiManager/StateManagerBridge] StateManager not found.");
        }

        private void OnEnable()
        {
            if (_state != null) _state.OnStateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (_state != null) _state.OnStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(AppState previous, AppState next)
        {
            if (_ai == null) return;

            switch (next)
            {
                case AppState.Cutscene:
                case AppState.Dialogue:
                case AppState.Paused:
                case AppState.MiniGame:
                    _ai.FreezeAll();
                    break;

                case AppState.Gameplay:
                    _ai.UnfreezeAll();
                    break;
            }
        }
    }
}
#else
namespace AiManager.Runtime
{
    /// <summary>No-op stub — enable define <c>AIMANAGER_STM</c> to activate.</summary>
    [UnityEngine.AddComponentMenu("AiManager/State Manager Bridge")]
    public class StateManagerBridge : UnityEngine.MonoBehaviour { }
}
#endif
