# AiManager

A modular global AI coordination manager for Unity.  
Manages alert levels, registers AI agents, tracks boss phases, provides vision-cone utilities, and supports JSON behavior definitions for modding.


## Features

- **Global alert level** — `Quiet / Suspicious / Alert / Combat`; escalate, deescalate or reset with a single call
- **Agent registry** — register/deregister AI agents by instance id; track frozen state per agent
- **Freeze / Unfreeze all** — pause all registered agents during cutscenes, dialogue, or paused state
- **Global target** — shared player-target reference for swarm/group AI behaviours
- **Boss phase tracking** — register a boss with total phases; advance and query phase at runtime
- **Vision-cone utilities** — static `IsInVisionCone()` and `IsWithinRadius()` helpers
- **Behavior definitions** — JSON-loadable `AiBehaviorDefinition` configs (radii, speeds, angles)
- **JSON / Modding** — load and merge behavior definitions from `StreamingAssets/ai_behaviors/`
- **CutsceneManager integration** — auto-freeze agents on cutscene start/end (activated via `AIMANAGER_CSM`)
- **StateManager integration** — auto-freeze during Cutscene/Dialogue/Paused states (activated via `AIMANAGER_STM`)
- **MapLoaderFramework integration** — deregister all agents on chapter change (activated via `AIMANAGER_MLF`)
- **EventManager integration** — fires `ai.alertlevel.changed`, `ai.boss.phase.changed`, `ai.frozen`, `ai.unfrozen` (activated via `AIMANAGER_EM`)
- **Custom Inspector** — alert level controls and agent list with Freeze/Unfreeze/Deregister at runtime
- **Odin Inspector integration** — `SerializedMonoBehaviour` base for full Inspector serialization (activated via `ODIN_INSPECTOR`)


## Installation

### Option A — Unity Package Manager (Git URL)

1. Open **Window → Package Manager**
2. Click **+** → **Add package from git URL…**
3. Enter:

   ```
   https://github.com/RolandKaechele/AiManager.git
   ```

### Option B — Clone into Assets

```bash
git clone https://github.com/RolandKaechele/AiManager.git Assets/AiManager
```

### Option C — npm / postinstall

```bash
cd Assets/AiManager
npm install
```

`postinstall.js` creates the required `StreamingAssets/` folder and optionally copies example JSON files.


## Scene Setup

1. Attach `AiManager` to a persistent GameObject.
2. (Optional) Define behavior definitions in the Inspector or via JSON.
3. (Optional) Add bridge components on the same GameObject for cross-module integration.


## Quick Start

### 1. Inspector fields

| Field | Default | Description |
| ----- | ------- | ----------- |
| `initialAlertLevel` | `Quiet` | Alert level set on Awake |
| `behaviors` | *(empty)* | Built-in behavior definitions |
| `loadFromJson` | `false` | Merge from `StreamingAssets/ai_behaviors/` on Awake |
| `jsonPath` | `"ai_behaviors/"` | Folder relative to `StreamingAssets/` containing `.json` files to merge. Falls back to single-file mode if the value points to an existing file. |
| `verboseLogging` | `false` | Log all transitions to the Console |

### 2. Alert level management

```csharp
var ai = FindFirstObjectByType<AiManager.Runtime.AiManager>();

ai.SetAlertLevel(AiAlertLevel.Alert);     // set directly
ai.EscalateAlertLevel();                  // Quiet → Suspicious → Alert → Combat
ai.DeescalateAlertLevel();                // Combat → Alert → Suspicious → Quiet
ai.ResetAlertLevel();                     // back to Quiet
AiAlertLevel level = ai.AlertLevel;
```

### 3. Register AI agents

```csharp
// Call from each enemy/NPC Awake or Start
ai.RegisterAgent("guard_01", this.gameObject);

// Deregister on destroy
ai.DeregisterAgent("guard_01");
```

### 4. Freeze / unfreeze

```csharp
ai.FreezeAll();    // pause all agents (e.g. cutscene started)
ai.UnfreezeAll();  // resume all agents

bool frozen = ai.IsAiFrozen;
```

### 5. Shared target (swarm AI)

```csharp
ai.SetGlobalTarget(playerGameObject);
GameObject target = ai.GlobalTarget;
```

### 6. Boss phases

```csharp
ai.RegisterBoss("seytania", totalPhases: 3);
ai.AdvanceBossPhase("seytania");              // moves to next phase

int phase      = ai.GetBossPhase("seytania");         // 0-based
int total      = ai.GetBossTotalPhases("seytania");
bool isFinal   = ai.IsBossFinalPhase("seytania");
```

### 7. Vision-cone check (static utility)

```csharp
bool inView = AiManager.Runtime.AiManager.IsInVisionCone(
    origin:    guard.transform.position,
    forward:   guard.transform.forward,
    halfAngle: 60f,
    radius:    10f,
    target:    player.transform.position
);
```

### 8. Behavior definitions

```csharp
var def = ai.GetBehavior("patrol_guard");
float speed = def?.chaseSpeed ?? 5f;
```

### 9. React to events

```csharp
ai.OnAlertLevelChanged += (prev, next) => Debug.Log($"Alert: {prev}→{next}");
ai.OnBossPhaseChanged  += (bossId, phase) => Debug.Log($"{bossId} phase {phase}");
ai.OnAiFrozenChanged   += frozen => Debug.Log(frozen ? "AI frozen" : "AI resumed");
```


## JSON / Modding

Enable `loadFromJson` and place one or more `.json` files in `StreamingAssets/ai_behaviors/`.
All `*.json` files in the folder are loaded and merged by `id` at startup.

**Example:** `StreamingAssets/ai_behaviors/patrol_guard.json` *(one file per behavior, named by `id`)*

```json
{
  "behaviors": [
    {
      "id": "patrol_guard",
      "displayName": "Patrol Guard",
      "detectionRadius": 10.0,
      "visionAngle": 60.0,
      "chaseRadius": 20.0,
      "patrolSpeed": 2.0,
      "chaseSpeed": 5.0,
      "attackRange": 1.5,
      "waypointWaitTime": 1.5,
      "suspicionCooldown": 4.0,
      "isBoss": false
    }
  ]
}
```

JSON and Inspector entries are merged by `id`. JSON entries with a matching id override Inspector data; new ids are appended.


## Runtime API

| Member | Description |
| ------ | ----------- |
| `AlertLevel` | Current global AI alert level |
| `IsAiFrozen` | Whether all agents are frozen |
| `GlobalTarget` | Shared player-target GameObject |
| `Agents` | `IReadOnlyList<AiAgentEntry>` of registered agents |
| `Behaviors` | `IReadOnlyDictionary<string, AiBehaviorDefinition>` keyed by id |
| `SetAlertLevel(level)` | Set alert level; fires `OnAlertLevelChanged` |
| `EscalateAlertLevel()` | Raise by one step, up to Combat |
| `DeescalateAlertLevel()` | Lower by one step, down to Quiet |
| `ResetAlertLevel()` | Reset to Quiet |
| `RegisterAgent(id, go)` | Add an agent to the registry |
| `DeregisterAgent(id)` | Remove an agent from the registry |
| `DeregisterAllAgents()` | Clear the entire registry |
| `FreezeAll()` | Freeze all agents; fires `OnAiFrozenChanged(true)` |
| `UnfreezeAll()` | Unfreeze all agents; fires `OnAiFrozenChanged(false)` |
| `SetGlobalTarget(go)` | Set the shared player-target |
| `RegisterBoss(id, phases)` | Register a boss with total phase count |
| `AdvanceBossPhase(id)` | Move boss to next phase; fires `OnBossPhaseChanged` |
| `GetBossPhase(id)` | Current 0-based phase index |
| `GetBossTotalPhases(id)` | Total phase count |
| `IsBossFinalPhase(id)` | True when the boss is on its last phase |
| `GetBehavior(id)` | Lookup a behavior definition by id |
| `IsInVisionCone(...)` | *(static)* Vision-cone check |
| `IsWithinRadius(...)` | *(static)* Distance check |
| `OnAlertLevelChanged` | `event Action<AiAlertLevel, AiAlertLevel>` |
| `OnBossPhaseChanged` | `event Action<string, int>` — bossId, new phase |
| `OnAiFrozenChanged` | `event Action<bool>` — isFrozen |


## Optional Integrations

### CutsceneManager (`AIMANAGER_CSM`)

Attach `CutsceneManagerBridge` to the same GameObject as AiManager.
Requires `AIMANAGER_CSM` define and [CutsceneManager](https://github.com/RolandKaechele/CutsceneManager).

Freezes all agents on `OnSequenceStarted`; unfreezes on `OnSequenceCompleted` or `OnSequenceSkipped`.

### StateManager (`AIMANAGER_STM`)

Attach `StateManagerBridge` to the same GameObject as AiManager.
Requires `AIMANAGER_STM` define and [StateManager](https://github.com/RolandKaechele/StateManager).

Freezes all agents when `AppState` enters `Cutscene`, `Dialogue`, `Paused`, or `MiniGame`; unfreezes on `Gameplay`.

### MapLoaderFramework (`AIMANAGER_MLF`)

Attach `MapLoaderBridge` to the same GameObject as AiManager.  
Requires `AIMANAGER_MLF` define and [MapLoaderFramework](https://github.com/RolandKaechele/MapLoaderFramework).

Calls `DeregisterAllAgents()` and `ResetAlertLevel()` on `OnChapterChanged`.

### EventManager (`AIMANAGER_EM`)

Attach `EventManagerBridge` to the same GameObject as AiManager.
Requires `AIMANAGER_EM` define and [EventManager](https://github.com/RolandKaechele/EventManager).

| Event | When | Value |
| ----- | ---- | ----- |
| `ai.alertlevel.changed` | `SetAlertLevel()` | `intValue` = new level (0–3) |
| `ai.boss.phase.changed` | `AdvanceBossPhase()` | `stringValue` = bossId; `intValue` = new phase |
| `ai.frozen` | `FreezeAll()` | — |
| `ai.unfrozen` | `UnfreezeAll()` | — |

### EventManager reverse bridge (`EVENTMANAGER_AIM`)

`AiEventBridge` in EventManager subscribes to AiManager and re-broadcasts events on the global bus. Activate define on the **EventManager** side.


## Defines Reference

| Define | Dependency | Effect |
| ------ | ---------- | ------ |
| `AIMANAGER_CSM` | CutsceneManager | Freeze/unfreeze on cutscene start/end |
| `AIMANAGER_STM` | StateManager | Freeze/unfreeze on modal state changes |
| `AIMANAGER_MLF` | MapLoaderFramework | Deregister agents on chapter change |
| `AIMANAGER_EM` | EventManager | Fire `ai.*` events |
| `EVENTMANAGER_AIM` | EventManager | EventManager re-broadcasts AI events |
| `SPAWNMANAGER_AIM` | SpawnManager | Register/deregister spawned objects as AI agents via SpawnManager |
| `ODIN_INSPECTOR` | Odin Inspector (Asset Store) | `SerializedMonoBehaviour`; `[ReadOnly]` on runtime fields |


## Editor Tools

Open via **JSON Editors → AI Manager** in the Unity menu bar, or via the **Open JSON Editor** button in the AiManager Inspector.

| Action | Result |
| ------ | ------ |
| **Load** | Reads all `*.json` from `StreamingAssets/ai_behaviors/`; creates the folder if missing |
| **Edit** | Add / remove / reorder entries using the Inspector list |
| **Save** | Writes each entry as `<id>.json` to `StreamingAssets/ai_behaviors/`; entries without an `id` are skipped. Calls `AssetDatabase.Refresh()` |

With **ODIN_INSPECTOR** active, the list uses Odin's enhanced drawer (drag-to-sort, collapsible entries).


## Dependencies

| Dependency | Required | Notes |
| ---------- | -------- | ----- |
| Unity 2022.3+ | ✓ | |
| CutsceneManager | optional | Required when `AIMANAGER_CSM` is defined |
| StateManager | optional | Required when `AIMANAGER_STM` is defined |
| MapLoaderFramework | optional | Required when `AIMANAGER_MLF` is defined |
| EventManager | optional | Required when `AIMANAGER_EM` is defined |
| Odin Inspector | optional | Required when `ODIN_INSPECTOR` is defined |


## Repository

[https://github.com/RolandKaechele/AiManager](https://github.com/RolandKaechele/AiManager)
