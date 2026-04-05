#if AIMANAGER_MLF
using UnityEngine;
using MapLoaderFramework.Runtime;

namespace AiManager.Runtime
{
    /// <summary>
    /// Optional bridge between AiManager and MapLoaderFramework.
    /// Enable define <c>AIMANAGER_MLF</c> in Player Settings › Scripting Define Symbols.
    /// <para>
    /// Calls <see cref="AiManager.DeregisterAllAgents"/> and
    /// <see cref="AiManager.ResetAlertLevel"/> whenever the active chapter changes
    /// (<see cref="MapLoaderManager.OnChapterChanged"/>), ensuring stale agent
    /// references are cleaned up when a new map is loaded.
    /// </para>
    /// </summary>
    [AddComponentMenu("AiManager/Map Loader Bridge")]
    [DisallowMultipleComponent]
    public class MapLoaderBridge : MonoBehaviour
    {
        private AiManager _ai;
        private MapLoaderManager _mlf;

        private void Awake()
        {
            _ai  = GetComponent<AiManager>() ?? FindFirstObjectByType<AiManager>();
            _mlf = GetComponent<MapLoaderManager>() ?? FindFirstObjectByType<MapLoaderManager>();

            if (_ai  == null) Debug.LogWarning("[AiManager/MapLoaderBridge] AiManager not found.");
            if (_mlf == null) Debug.LogWarning("[AiManager/MapLoaderBridge] MapLoaderManager not found.");
        }

        private void OnEnable()
        {
            if (_mlf != null) _mlf.OnChapterChanged += OnChapterChanged;
        }

        private void OnDisable()
        {
            if (_mlf != null) _mlf.OnChapterChanged -= OnChapterChanged;
        }

        private void OnChapterChanged(int previous, int current)
        {
            _ai?.DeregisterAllAgents();
            _ai?.ResetAlertLevel();
        }
    }
}
#else
namespace AiManager.Runtime
{
    /// <summary>No-op stub — enable define <c>AIMANAGER_MLF</c> to activate.</summary>
    [UnityEngine.AddComponentMenu("AiManager/Map Loader Bridge")]
    public class MapLoaderBridge : UnityEngine.MonoBehaviour { }
}
#endif
