# AGENTS.md - MasterCombatCoreVisual AI Agent Guide

## Project Overview
**MasterCombatCoreVisual** is a Unity 2022.3.62 C# project implementing a **visual node graph-based combat system**. It uses a custom visual scripting framework with editable graph structures that execute combat logic at runtime, combined with an extensible action/handler system for behaviors.

## Architecture: The Big Picture

### Core Components & Data Flow

1. **Visual Graph System** (Core abstraction - read first)
   - **`GraphObject`** (Assets/SoftKitty/Shared/Scripts/Core/Graph/GraphObject.cs): ScriptableObject asset that stores the graph structure
   - **`Root`**: Top-level node containing all other nodes; manages graph state, entities, and variables
   - **Node Types**: `NodeBase`, `VariableClass`, `MathClass`, `CustomNode`, `EntityClass`, `Handler`, `Action`, `Branch`, `Condition`
   - **`GraphInstance`** (Assets/SoftKitty/Shared/Scripts/Core/Graph/GraphInstance.cs): MonoBehaviour that instantiates and runs a GraphObject at runtime
   - **Key Concept**: Graph executes via `Root.Execute()` → traverses connected nodes → collects results from Handlers/Actions

2. **Runtime State Management**
   - `RootRuntimeState`: Instance-based variables (entities, dynamic floats) via dictionaries
   - `DynamicFloat`: Named float variables (uid → float) stored per instance, NOT saved to asset
   - `GraphRuntimeState`: Node calculation cache to prevent redundant evaluation
   - Entities are referenced by string tags ("Player", "Enemy", etc.) and retrieved dynamically

3. **Combat-Specific Layer** (Assets/SoftKitty/MasterCombatCore/)
   - **`CombatDamage`** (extends GraphInstance): Damage detection via physics (raycast, collider, sphere) + graph execution
   - **`CombatManager`**: Static manager for over-time effects (damage over time, buffs, etc.)
   - **OverTimeEffectInstance**: Handles repeating effect execution via coroutines
   - **Damage Calculation**: Graph-driven; CombatDamage uses GraphObject to determine which entity takes damage, how much, and triggers post-damage actions

4. **Extensibility Pattern**
   - **Custom Actions** (Assets/SoftKitty/Shared/Scripts/CustomClass/Action/): Classes inheriting from `Action` base
     - Examples: `AnimationAction`, `TransformAction`, `AttributeChangeAction`, `PlaySoundAction`, `EventAction`
     - Each has `Execute()` method called by Root during graph execution
   - **Custom Handlers** (Assets/SoftKitty/Shared/Scripts/CustomClass/Handler/): Classes inheriting from `Handler` (condition/state checker)
     - Examples: `AttributeValueHandler`, `DistanceHandler`, `RaycastHandler`, `OverTimeEffectHandler`
     - Return boolean or trigger conditions for branching
   - **Custom Root** (Assets/SoftKitty/Shared/Scripts/CustomClass/Root/): `CombatRoot` extends `Root` for domain-specific setup
   - **Interface Files**: Each custom class includes `*_interface.txt` documenting input/output ports and parameters

## Critical Developer Workflows

### 1. Adding a New Action or Handler
```csharp
// Create file: Assets/SoftKitty/Shared/Scripts/CustomClass/Action/MyCustomAction.cs
public class MyCustomAction : Action {
    public override void Execute(GraphRuntimeState _runtime) {
        // Get entities/variables from Root
        Entity dealer = mRoot.rootRuntime.GetInvolvedEntity("Dealer");
        float dmg = mRoot.rootRuntime.DynamicVariableDic.ContainsKey("Damage") ? 
            mRoot.rootRuntime.DynamicVariableDic["Damage"] : 0F;
        // Perform action
    }
}
// Register in GraphObject's ActionClassNames list (done automatically on first use in editor)
```

### 2. Creating a Combat Scenario
1. Create GraphObject asset via `Assets > Soft Kitty > Node Graph Object`
2. Edit graph in custom editor (add Root, connect Handlers → Actions → Handlers)
3. Create CombatDamage MonoBehaviour, assign GraphObject, configure physics detection
4. On trigger, CombatDamage executes graph: `mGraph.mRoot.Execute()`

### 3. Debugging Graph Execution
- **Debug Level**: Set `SGD_Settings.Instance.DebugLevel` (0-3) to control verbosity
- **Graph Debug Text**: `Root.GraphDebugTexts` collects execution trace per node
- **Copy debug strings** from Console and paste into editor's Graph Debug Mode to visualize node results

### 4. Managing Instance Variables
```csharp
// Setting dynamic variables (per-execution)
rootRuntime.SetDynamicVariableFloat("MyVar", 42F);
// Getting entities (tags: "Dealer", "Target", "Player", custom tags)
Entity target = rootRuntime.GetInvolvedEntity("Target");
```

## Project-Specific Conventions

### Naming & Organization
- **UIDs**: Nodes use auto-generated IDs like "Node0", "Node1" (via `Root.GetAvailableUid()`)
- **Folder Structure**: `Assets/SoftKitty/` → `MasterCombatCore/` (combat-specific) + `Shared/` (reusable)
- **Namespaces**: 
  - `SoftKitty` (base framework)
  - `SoftKitty.MasterCombatCore` (combat extensions)

### Port System
- **PortSetting**: Defines input/output connections on nodes
  - `inputPort`: Where data flows INTO the node
  - `outputPort`: Where data flows OUT (connected to other nodes)
  - Port names must match: ActionOut → ActionIn, ConditionOut → ConditionIn, etc.

### Entity Management
- Entities are **NOT stored on the graph asset**; they're **runtime references**
- String tags allow graph reuse across different entity pairs
- Entity lookup: `rootRuntime.GetInvolvedEntity(tag)` returns `null` if not set

### Physics Detection (CombatDamage-specific)
- **PhysicsTypes**: Trigger (OnTriggerStay), Rigidbody (OnTriggerStay), Raycast, SphereCast, Overlap
- **PhysicsInterval**: Check every N frames to reduce overhead
- **Filter**: Combine LayerMask + TagFilter to limit detection
- **Cooldown**: DamageCoolDown prevents rapid-fire multi-hits on same target

## Integration Points & Cross-Component Communication

1. **GraphInstance → Custom Node Execution**
   - Override `GraphInstance.OnRootExecuted()` to hook post-graph logic
   - Access `mGraph.mRoot` to read node results or modify runtime state

2. **CombatDamage → CombatManager → OverTimeEffectInstance**
   - `OverTimeEffectAction` calls `CombatManager.ExecuteOverTimeEffect()`
   - OverTimeEffectInstance runs coroutine: repeated graph execution via `Root.Execute()`

3. **Entity Component Integration**
   - `CombatDamage.DealerEntity` / `TargetEntity`: References to `EntityComponent` on targets
   - Actions modify entity attributes via reflection or direct property access

4. **Sound & Animation via Actions**
   - `PlaySoundAction`: Delegates to `SoundManager.PlaySound()`
   - `AnimationAction`: Triggers `Animator.SetBool/SetInt/SetTrigger()`

5. **External Event System**
   - `EventAction`: Sends `SendMessage()` to game objects for loose coupling

## Key Files Reference

| File | Purpose |
|------|---------|
| `Root.cs` | Graph node structure, execution logic, entity/variable management |
| `GraphInstance.cs` | Runtime instantiation, MonoBehaviour integration |
| `CombatDamage.cs` | Physics detection + graph-driven damage; example of GraphInstance use |
| `CombatManager.cs` | Static registry for over-time effects |
| `Handler.cs`, `Action.cs`, `CustomNode.cs` | Base classes for extensibility |
| `CustomClass/Action/*`, `CustomClass/Handler/*` | Built-in implementations (18 actions, 15 handlers) |

## Common Pitfalls & Patterns

1. **Dynamic Variables vs. Graph Properties**: Variables are instance-only, not saved. For persistent data, use Assets or ScriptableObjects.
2. **Entity Null Checks**: Always check `rootRuntime.GetInvolvedEntity(tag) != null` before use.
3. **Node Execution Order**: Defined by connections; branching logic via Handlers controlling which Actions execute.
4. **Caching**: `NodeRuntimeState` caches results within same frame (`lastHash`); cleared on Root execution.
5. **Reflection Usage**: Some custom nodes use reflection to dynamically call methods; be cautious with obfuscation.

## Build & Runtime
- **Unity Version**: 2022.3.62 LTS
- **C# / .NET**: Uses standard Unity APIs (MonoBehaviour, Physics, Coroutines)
- **No External Dependencies**: Pure Unity + custom visual scripting layer
- **Editor Tools**: Custom hierarchy context menus, graph visualization (see Editor/ folders)

