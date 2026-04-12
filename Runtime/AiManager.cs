using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace AiManager.Runtime
{
    /// <summary>
    /// <b>AiManager</b> is the global AI coordination layer for the scene.
    ///
    /// <para><b>Responsibilities:</b>
    /// <list type="number">
    ///   <item>Maintain the global <see cref="AiAlertLevel"/> and broadcast level changes.</item>
    ///   <item>Register and deregister AI agents; freeze/unfreeze all agents at once.</item>
    ///   <item>Track a shared player-target for swarm/group AI behaviours.</item>
    ///   <item>Track boss registration and phase progression.</item>
    ///   <item>Provide static vision-cone and distance-check utility methods.</item>
    ///   <item>Optionally merge <see cref="AiBehaviorDefinition"/> data from JSON for modding.</item>
    /// </list>
    /// </para>
    ///
    /// <para><b>Modding / JSON:</b> Enable <c>loadFromJson</c> and place an
    /// <c>ai_behaviors.json</c> in <c>StreamingAssets/</c>.
    /// JSON entries are <b>merged by id</b>: JSON overrides Inspector entries with the same id
    /// and can add new ones.</para>
    ///
    /// <para><b>Optional integration defines:</b>
    /// <list type="bullet">
    ///   <item><c>AIMANAGER_EM</c>  — EventManager: fires <c>ai.alertlevel.changed</c> and <c>ai.boss.phase.changed</c> as GameEvents.</item>
    ///   <item><c>AIMANAGER_STM</c> — StateManager: freezes all agents when <c>Cutscene</c> or <c>Dialogue</c> is active.</item>
    ///   <item><c>AIMANAGER_CSM</c> — CutsceneManager: freezes all agents on cutscene start; unfreezes on end/skip.</item>
    ///   <item><c>AIMANAGER_MLF</c> — MapLoaderFramework: deregisters all agents on chapter change.</item>
    /// </list>
    /// </para>
    /// </summary>
    [AddComponentMenu("AiManager/AI Manager")]
    [DisallowMultipleComponent]
#if ODIN_INSPECTOR
    public class AiManager : SerializedMonoBehaviour
#else
    public class AiManager : MonoBehaviour
#endif
    {
        // ─── Inspector ───────────────────────────────────────────────────────────

        [Header("Alert Level")]
        [Tooltip("Initial alert level when the scene starts.")]
        [SerializeField] private AiAlertLevel initialAlertLevel = AiAlertLevel.Quiet;

        [Header("Behavior Definitions")]
        [Tooltip("AI behavior definitions (id, radii, speeds). JSON entries are merged on top by id.")]
        [SerializeField] private List<AiBehaviorDefinition> behaviors = new List<AiBehaviorDefinition>();

        [Header("Modding / JSON")]
        [Tooltip("When enabled, merge behavior definitions from a JSON file in StreamingAssets/ at startup.")]
        [SerializeField] private bool loadFromJson = false;

        [Tooltip("Path relative to StreamingAssets/ (e.g. 'ai_behaviors/' or 'ai_behaviors.json').")]
        [SerializeField] private string jsonPath = "ai_behaviors/";

        [Header("Debug")]
        [Tooltip("Log all state transitions and registrations to the Unity Console.")]
        [SerializeField] private bool verboseLogging = false;

        // ─── Events ──────────────────────────────────────────────────────────────

        /// <summary>Fired when the global alert level changes. Parameters: previous, new level.</summary>
        public event Action<AiAlertLevel, AiAlertLevel> OnAlertLevelChanged;

        /// <summary>Fired when a boss phase advances. Parameters: bossId, new phase index.</summary>
        public event Action<string, int> OnBossPhaseChanged;

        /// <summary>Fired when the frozen state of all agents changes. Parameter: isFrozen.</summary>
        public event Action<bool> OnAiFrozenChanged;

        // ─── State ───────────────────────────────────────────────────────────────

        private AiAlertLevel _alertLevel;
        private bool _frozen;
        private GameObject _globalTarget;

        private readonly List<AiAgentEntry> _agents = new List<AiAgentEntry>();
        private readonly Dictionary<string, AiAgentEntry> _agentIndex = new Dictionary<string, AiAgentEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, BossEntry> _bosses = new Dictionary<string, BossEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AiBehaviorDefinition> _behaviorIndex = new Dictionary<string, AiBehaviorDefinition>(StringComparer.OrdinalIgnoreCase);

        // ─── Properties ──────────────────────────────────────────────────────────

        /// <summary>Current global AI alert level.</summary>
        public AiAlertLevel AlertLevel => _alertLevel;

        /// <summary>Whether all registered AI agents are currently frozen.</summary>
        public bool IsAiFrozen => _frozen;

        /// <summary>The shared player-target used by swarm/group AI agents. Null if no target.</summary>
        public GameObject GlobalTarget => _globalTarget;

        /// <summary>Read-only list of all currently registered AI agents.</summary>
        public IReadOnlyList<AiAgentEntry> Agents => _agents;

        // ─── Unity lifecycle ─────────────────────────────────────────────────────

        private void Awake()
        {
            BuildBehaviorIndex();
            if (loadFromJson) LoadJson();
            _alertLevel = initialAlertLevel;
        }

        // ─── Alert Level API ──────────────────────────────────────────────────────

        /// <summary>
        /// Sets the global alert level. Fires <see cref="OnAlertLevelChanged"/> if the value changes.
        /// </summary>
        public void SetAlertLevel(AiAlertLevel level)
        {
            if (_alertLevel == level) return;
            var previous = _alertLevel;
            _alertLevel = level;

            if (verboseLogging)
                Debug.Log($"[AiManager] AlertLevel: {previous} → {level}");

            OnAlertLevelChanged?.Invoke(previous, level);
        }

        /// <summary>Raises the global alert level by one step (up to <see cref="AiAlertLevel.Combat"/>).</summary>
        public void EscalateAlertLevel()
        {
            if (_alertLevel < AiAlertLevel.Combat)
                SetAlertLevel(_alertLevel + 1);
        }

        /// <summary>Lowers the global alert level by one step (down to <see cref="AiAlertLevel.Quiet"/>).</summary>
        public void DeescalateAlertLevel()
        {
            if (_alertLevel > AiAlertLevel.Quiet)
                SetAlertLevel(_alertLevel - 1);
        }

        /// <summary>Immediately resets the alert level to <see cref="AiAlertLevel.Quiet"/>.</summary>
        public void ResetAlertLevel() => SetAlertLevel(AiAlertLevel.Quiet);

        // ─── Agent Registration API ───────────────────────────────────────────────

        /// <summary>
        /// Registers an AI agent by instance id. If an agent with the same id is already
        /// registered its entry is updated in place.
        /// </summary>
        public void RegisterAgent(string instanceId, GameObject agentObject)
        {
            if (string.IsNullOrEmpty(instanceId)) return;

            if (_agentIndex.TryGetValue(instanceId, out var existing))
            {
                existing.gameObject = agentObject;
                existing.frozen = _frozen;
                return;
            }

            var entry = new AiAgentEntry
            {
                instanceId = instanceId,
                gameObject = agentObject,
                frozen = _frozen
            };
            _agents.Add(entry);
            _agentIndex[instanceId] = entry;

            if (verboseLogging)
                Debug.Log($"[AiManager] Agent registered: {instanceId}");
        }

        /// <summary>Deregisters the agent with the given instance id.</summary>
        public void DeregisterAgent(string instanceId)
        {
            if (!_agentIndex.TryGetValue(instanceId, out var entry)) return;
            _agents.Remove(entry);
            _agentIndex.Remove(instanceId);

            if (verboseLogging)
                Debug.Log($"[AiManager] Agent deregistered: {instanceId}");
        }

        /// <summary>Deregisters all agents and clears the registry.</summary>
        public void DeregisterAllAgents()
        {
            _agents.Clear();
            _agentIndex.Clear();

            if (verboseLogging)
                Debug.Log("[AiManager] All agents deregistered.");
        }

        // ─── Freeze / Unfreeze API ────────────────────────────────────────────────

        /// <summary>
        /// Freezes all registered AI agents (e.g. during a cutscene).
        /// Sets <see cref="IsAiFrozen"/> to <c>true</c> and fires <see cref="OnAiFrozenChanged"/>.
        /// </summary>
        public void FreezeAll()
        {
            if (_frozen) return;
            _frozen = true;
            foreach (var a in _agents) a.frozen = true;

            if (verboseLogging)
                Debug.Log("[AiManager] All agents frozen.");

            OnAiFrozenChanged?.Invoke(true);
        }

        /// <summary>
        /// Unfreezes all registered AI agents.
        /// Sets <see cref="IsAiFrozen"/> to <c>false</c> and fires <see cref="OnAiFrozenChanged"/>.
        /// </summary>
        public void UnfreezeAll()
        {
            if (!_frozen) return;
            _frozen = false;
            foreach (var a in _agents) a.frozen = false;

            if (verboseLogging)
                Debug.Log("[AiManager] All agents unfrozen.");

            OnAiFrozenChanged?.Invoke(false);
        }

        // ─── Global Target API ────────────────────────────────────────────────────

        /// <summary>
        /// Sets the shared player-target for all AI agents (used by swarm/group behaviours).
        /// Pass <c>null</c> to clear the target.
        /// </summary>
        public void SetGlobalTarget(GameObject target)
        {
            _globalTarget = target;

            if (verboseLogging)
                Debug.Log($"[AiManager] GlobalTarget set to: {(target != null ? target.name : "null")}");
        }

        // ─── Boss Phase API ───────────────────────────────────────────────────────

        /// <summary>Registers a boss with the given id and total phase count.</summary>
        public void RegisterBoss(string bossId, int totalPhases)
        {
            if (string.IsNullOrEmpty(bossId) || totalPhases < 1) return;

            if (_bosses.ContainsKey(bossId))
            {
                Debug.LogWarning($"[AiManager] Boss '{bossId}' already registered — re-registering.");
            }

            _bosses[bossId] = new BossEntry { bossId = bossId, totalPhases = totalPhases, currentPhase = 0 };

            if (verboseLogging)
                Debug.Log($"[AiManager] Boss registered: {bossId} ({totalPhases} phases)");
        }

        /// <summary>
        /// Advances the boss to the next phase.
        /// Fires <see cref="OnBossPhaseChanged"/> when the phase changes.
        /// Does nothing if the boss is already in the final phase.
        /// </summary>
        public void AdvanceBossPhase(string bossId)
        {
            if (!_bosses.TryGetValue(bossId, out var boss)) return;
            if (boss.currentPhase >= boss.totalPhases - 1) return;

            boss.currentPhase++;

            if (verboseLogging)
                Debug.Log($"[AiManager] Boss '{bossId}' phase: {boss.currentPhase}");

            OnBossPhaseChanged?.Invoke(bossId, boss.currentPhase);
        }

        /// <summary>Returns the current (0-based) phase index for the boss, or -1 if not found.</summary>
        public int GetBossPhase(string bossId) =>
            _bosses.TryGetValue(bossId, out var boss) ? boss.currentPhase : -1;

        /// <summary>Returns the total number of phases for the boss, or 0 if not found.</summary>
        public int GetBossTotalPhases(string bossId) =>
            _bosses.TryGetValue(bossId, out var boss) ? boss.totalPhases : 0;

        /// <summary>Returns <c>true</c> when the boss is in its final phase.</summary>
        public bool IsBossFinalPhase(string bossId) =>
            _bosses.TryGetValue(bossId, out var boss) && boss.currentPhase >= boss.totalPhases - 1;

        // ─── Behavior Definition API ──────────────────────────────────────────────

        /// <summary>Returns the <see cref="AiBehaviorDefinition"/> for the given id, or null.</summary>
        public AiBehaviorDefinition GetBehavior(string id) =>
            _behaviorIndex.TryGetValue(id, out var def) ? def : null;

        /// <summary>Read-only behavior index keyed by id.</summary>
        public IReadOnlyDictionary<string, AiBehaviorDefinition> Behaviors => _behaviorIndex;

        // ─── Vision Cone Utility ──────────────────────────────────────────────────

        /// <summary>
        /// Returns <c>true</c> when <paramref name="target"/> is inside the vision cone defined by
        /// <paramref name="origin"/>, <paramref name="forward"/>, <paramref name="halfAngle"/> and
        /// <paramref name="radius"/>.
        /// </summary>
        /// <param name="origin">Position of the observer (AI agent).</param>
        /// <param name="forward">Forward direction of the observer.</param>
        /// <param name="halfAngle">Half-angle of the vision cone in degrees.</param>
        /// <param name="radius">Maximum detection radius.</param>
        /// <param name="target">Position of the target to check.</param>
        public static bool IsInVisionCone(Vector3 origin, Vector3 forward, float halfAngle, float radius, Vector3 target)
        {
            Vector3 toTarget = target - origin;
            float distance = toTarget.magnitude;
            if (distance > radius) return false;
            float angle = Vector3.Angle(forward, toTarget);
            return angle <= halfAngle;
        }

        /// <summary>
        /// Returns <c>true</c> when <paramref name="target"/> is within <paramref name="radius"/>
        /// of <paramref name="origin"/> (2D/3D squared-distance check).
        /// </summary>
        public static bool IsWithinRadius(Vector3 origin, float radius, Vector3 target) =>
            (target - origin).sqrMagnitude <= radius * radius;

        // ─── Internal ─────────────────────────────────────────────────────────────

        private void BuildBehaviorIndex()
        {
            _behaviorIndex.Clear();
            foreach (var b in behaviors)
            {
                if (b == null || string.IsNullOrEmpty(b.id)) continue;
                _behaviorIndex[b.id] = b;
            }
        }

        private void LoadJson()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, jsonPath);
            if (Directory.Exists(fullPath))
            {
                foreach (var file in Directory.GetFiles(fullPath, "*.json", SearchOption.TopDirectoryOnly))
                    MergeAiBehaviorsFromFile(file);
            }
            else if (File.Exists(fullPath))
            {
                MergeAiBehaviorsFromFile(fullPath);
            }
            else
            {
                Debug.LogWarning($"[AiManager] JSON not found: {fullPath}");
            }
        }

        private void MergeAiBehaviorsFromFile(string path)
        {
            try
            {
                var manifest = JsonUtility.FromJson<AiBehaviorManifestJson>(File.ReadAllText(path));
                if (manifest?.behaviors == null) return;
                foreach (var b in manifest.behaviors)
                {
                    if (b == null || string.IsNullOrEmpty(b.id)) continue;
                    _behaviorIndex[b.id] = b;
                }
                Debug.Log($"[AiManager] Merged from {path}.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AiManager] Failed to load JSON: {ex.Message}");
            }
        }
    }
}
