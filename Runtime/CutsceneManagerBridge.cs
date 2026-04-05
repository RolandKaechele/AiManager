#if AIMANAGER_CSM
using UnityEngine;
using CutsceneManager.Runtime;

namespace AiManager.Runtime
{
    /// <summary>
    /// Optional bridge between AiManager and CutsceneManager.
    /// Enable define <c>AIMANAGER_CSM</c> in Player Settings › Scripting Define Symbols.
    /// <para>
    /// Calls <see cref="AiManager.FreezeAll"/> when a cutscene starts and
    /// <see cref="AiManager.UnfreezeAll"/> when it ends or is skipped,
    /// preventing AI agents from moving or attacking during cinematics.
    /// </para>
    /// </summary>
    [AddComponentMenu("AiManager/Cutscene Manager Bridge")]
    [DisallowMultipleComponent]
    public class CutsceneManagerBridge : MonoBehaviour
    {
        private AiManager _ai;
        private CutsceneManager.Runtime.CutsceneManager _csm;

        private void Awake()
        {
            _ai  = GetComponent<AiManager>() ?? FindFirstObjectByType<AiManager>();
            _csm = GetComponent<CutsceneManager.Runtime.CutsceneManager>()
                   ?? FindFirstObjectByType<CutsceneManager.Runtime.CutsceneManager>();

            if (_ai  == null) Debug.LogWarning("[AiManager/CutsceneManagerBridge] AiManager not found.");
            if (_csm == null) Debug.LogWarning("[AiManager/CutsceneManagerBridge] CutsceneManager not found.");
        }

        private void OnEnable()
        {
            if (_csm == null) return;
            _csm.OnCutsceneStarted   += OnCutsceneStarted;
            _csm.OnCutsceneCompleted += OnCutsceneEnded;
            _csm.OnCutsceneAborted   += OnCutsceneEnded;
            _csm.OnCutsceneSkipped   += OnCutsceneEnded;
        }

        private void OnDisable()
        {
            if (_csm == null) return;
            _csm.OnCutsceneStarted   -= OnCutsceneStarted;
            _csm.OnCutsceneCompleted -= OnCutsceneEnded;
            _csm.OnCutsceneAborted   -= OnCutsceneEnded;
            _csm.OnCutsceneSkipped   -= OnCutsceneEnded;
        }

        private void OnCutsceneStarted(string sequenceId) => _ai?.FreezeAll();
        private void OnCutsceneEnded(string sequenceId)   => _ai?.UnfreezeAll();
    }
}
#else
namespace AiManager.Runtime
{
    /// <summary>No-op stub — enable define <c>AIMANAGER_CSM</c> to activate.</summary>
    [UnityEngine.AddComponentMenu("AiManager/Cutscene Manager Bridge")]
    public class CutsceneManagerBridge : UnityEngine.MonoBehaviour { }
}
#endif
