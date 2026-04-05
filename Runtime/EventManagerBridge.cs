#if AIMANAGER_EM
using UnityEngine;
using EventManager.Runtime;

namespace AiManager.Runtime
{
    /// <summary>
    /// Optional bridge between AiManager and EventManager.
    /// Enable define <c>AIMANAGER_EM</c> in Player Settings › Scripting Define Symbols.
    /// <para>
    /// Fires the following named <see cref="GameEvent"/>s:
    /// <list type="bullet">
    ///   <item><c>"ai.alertlevel.changed"</c> — <see cref="GameEvent.intValue"/> = new <see cref="AiAlertLevel"/> (int).</item>
    ///   <item><c>"ai.boss.phase.changed"</c> — <see cref="GameEvent.stringValue"/> = bossId; <see cref="GameEvent.intValue"/> = new phase.</item>
    ///   <item><c>"ai.frozen"</c>             — fired when all agents are frozen.</item>
    ///   <item><c>"ai.unfrozen"</c>           — fired when all agents are unfrozen.</item>
    /// </list>
    /// </para>
    /// </summary>
    [AddComponentMenu("AiManager/Event Manager Bridge")]
    [DisallowMultipleComponent]
    public class EventManagerBridge : MonoBehaviour
    {
        [Tooltip("Event name fired when the global alert level changes.")]
        [SerializeField] private string alertLevelChangedEvent = "ai.alertlevel.changed";

        [Tooltip("Event name fired when a boss phase advances.")]
        [SerializeField] private string bossPhaseChangedEvent = "ai.boss.phase.changed";

        [Tooltip("Event name fired when all AI agents are frozen.")]
        [SerializeField] private string aiFrozenEvent = "ai.frozen";

        [Tooltip("Event name fired when all AI agents are unfrozen.")]
        [SerializeField] private string aiUnfrozenEvent = "ai.unfrozen";

        private EventManager.Runtime.EventManager _events;
        private AiManager _ai;

        private void Awake()
        {
            _events = GetComponent<EventManager.Runtime.EventManager>()
                      ?? FindFirstObjectByType<EventManager.Runtime.EventManager>();
            _ai     = GetComponent<AiManager>() ?? FindFirstObjectByType<AiManager>();

            if (_events == null) Debug.LogWarning("[AiManager/EventManagerBridge] EventManager not found.");
            if (_ai     == null) Debug.LogWarning("[AiManager/EventManagerBridge] AiManager not found.");
        }

        private void OnEnable()
        {
            if (_ai == null) return;
            _ai.OnAlertLevelChanged += OnAlertLevelChanged;
            _ai.OnBossPhaseChanged  += OnBossPhaseChanged;
            _ai.OnAiFrozenChanged   += OnAiFrozenChanged;
        }

        private void OnDisable()
        {
            if (_ai == null) return;
            _ai.OnAlertLevelChanged -= OnAlertLevelChanged;
            _ai.OnBossPhaseChanged  -= OnBossPhaseChanged;
            _ai.OnAiFrozenChanged   -= OnAiFrozenChanged;
        }

        private void OnAlertLevelChanged(AiAlertLevel previous, AiAlertLevel next) =>
            _events?.Fire(new GameEvent(alertLevelChangedEvent, (int)next));

        private void OnBossPhaseChanged(string bossId, int phase) =>
            _events?.Fire(new GameEvent(bossPhaseChangedEvent, bossId) { intValue = phase });

        private void OnAiFrozenChanged(bool frozen) =>
            _events?.Fire(frozen ? aiFrozenEvent : aiUnfrozenEvent);
    }
}
#else
namespace AiManager.Runtime
{
    /// <summary>No-op stub — enable define <c>AIMANAGER_EM</c> to activate.</summary>
    [UnityEngine.AddComponentMenu("AiManager/Event Manager Bridge")]
    public class EventManagerBridge : UnityEngine.MonoBehaviour { }
}
#endif
