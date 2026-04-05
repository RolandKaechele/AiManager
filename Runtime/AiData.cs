using System;
using System.Collections.Generic;
using UnityEngine;

namespace AiManager.Runtime
{
    // -------------------------------------------------------------------------
    // AiAlertLevel
    // -------------------------------------------------------------------------

    /// <summary>Global AI alert level used by all registered agents in the scene.</summary>
    public enum AiAlertLevel
    {
        /// <summary>No threats detected. Agents patrol normally.</summary>
        Quiet = 0,

        /// <summary>Something unusual was detected. Agents investigate.</summary>
        Suspicious = 1,

        /// <summary>A threat is confirmed. Agents move to intercept.</summary>
        Alert = 2,

        /// <summary>Active combat. All agents engage the target.</summary>
        Combat = 3
    }

    // -------------------------------------------------------------------------
    // AiAgentEntry
    // -------------------------------------------------------------------------

    /// <summary>
    /// A lightweight record for a registered AI agent.
    /// Serializable so it can be displayed in the Inspector.
    /// </summary>
    [Serializable]
    public class AiAgentEntry
    {
        [Tooltip("Unique instance id for this agent (e.g. 'guard_01').")]
        public string instanceId;

        [Tooltip("Reference to the agent's GameObject.")]
        public GameObject gameObject;

        [Tooltip("Whether this agent is currently frozen (e.g. during a cutscene).")]
        public bool frozen;
    }

    // -------------------------------------------------------------------------
    // BossEntry
    // -------------------------------------------------------------------------

    /// <summary>Tracks a registered boss and its current phase.</summary>
    [Serializable]
    public class BossEntry
    {
        [Tooltip("Unique identifier for the boss (e.g. 'seytania').")]
        public string bossId;

        [Tooltip("Total number of phases the boss has.")]
        public int totalPhases = 1;

        [Tooltip("Current (0-based) phase index.")]
        public int currentPhase = 0;
    }

    // -------------------------------------------------------------------------
    // AiBehaviorDefinition
    // -------------------------------------------------------------------------

    /// <summary>
    /// Data-driven AI behavior configuration.
    /// Loadable from JSON for modding support.
    /// </summary>
    [Serializable]
    public class AiBehaviorDefinition
    {
        [Tooltip("Unique identifier (e.g. 'patrol_guard').")]
        public string id;

        [Tooltip("Human-readable name.")]
        public string displayName;

        [Tooltip("Radius within which the agent can detect the player.")]
        public float detectionRadius = 10f;

        [Tooltip("Field-of-view half-angle in degrees for vision-cone detection.")]
        public float visionAngle = 60f;

        [Tooltip("Distance at which the agent actively chases the target.")]
        public float chaseRadius = 20f;

        [Tooltip("Movement speed while patrolling.")]
        public float patrolSpeed = 2f;

        [Tooltip("Movement speed while chasing.")]
        public float chaseSpeed = 5f;

        [Tooltip("Distance at which the agent can perform an attack.")]
        public float attackRange = 1.5f;

        [Tooltip("Seconds to wait at each patrol waypoint.")]
        public float waypointWaitTime = 1f;

        [Tooltip("Seconds before reverting from Suspicious back to Quiet after losing the target.")]
        public float suspicionCooldown = 4f;

        [Tooltip("Whether this agent is a boss (enables phase tracking).")]
        public bool isBoss = false;
    }

    // -------------------------------------------------------------------------
    // JSON wrapper
    // -------------------------------------------------------------------------

    [Serializable]
    internal class AiBehaviorManifestJson
    {
        public List<AiBehaviorDefinition> behaviors = new List<AiBehaviorDefinition>();
    }
}
