#if UNITY_EDITOR
using AiManager.Runtime;
using UnityEditor;
using UnityEngine;

namespace AiManager.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="AiManager.Runtime.AiManager"/>.
    /// Shows AI agent list, alert level controls, boss phase info, and freeze state at runtime.
    /// </summary>
    [CustomEditor(typeof(AiManager.Runtime.AiManager))]
    public class AiManagerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Open JSON Editor")) AiJsonEditorWindow.ShowWindow();

            EditorGUILayout.Space(6);

            var loadFromJsonProp = serializedObject.FindProperty("loadFromJson");
            if (loadFromJsonProp != null && !loadFromJsonProp.boolValue)
            {
                EditorGUILayout.HelpBox(
                    "JSON loading is disabled. Enable 'Load From Json' to support modded AI behavior definitions.",
                    MessageType.Info);
            }

            if (!Application.isPlaying) return;

            var mgr = (AiManager.Runtime.AiManager)target;

            EditorGUILayout.Space(4);

            // ── Alert Level ─────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Alert Level", mgr.AlertLevel.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("AI Frozen",   mgr.IsAiFrozen ? "YES" : "no");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Escalate"))   mgr.EscalateAlertLevel();
            if (GUILayout.Button("Deescalate")) mgr.DeescalateAlertLevel();
            if (GUILayout.Button("Reset"))      mgr.ResetAlertLevel();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Freeze All"))   mgr.FreezeAll();
            if (GUILayout.Button("Unfreeze All")) mgr.UnfreezeAll();
            EditorGUILayout.EndHorizontal();

            // ── Agents ──────────────────────────────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"Registered Agents: {mgr.Agents.Count}", EditorStyles.miniBoldLabel);

            foreach (var agent in mgr.Agents)
            {
                if (agent == null) continue;
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"  {agent.instanceId}");
                EditorGUILayout.LabelField(agent.frozen ? "frozen" : "active", GUILayout.Width(55));
                if (GUILayout.Button("Dereg.", GUILayout.Width(55)))
                    mgr.DeregisterAgent(agent.instanceId);
                EditorGUILayout.EndHorizontal();
            }

            // ── Global Target ───────────────────────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Global Target",
                mgr.GlobalTarget != null ? mgr.GlobalTarget.name : "(none)",
                EditorStyles.miniBoldLabel);
        }
    }
}
#endif
