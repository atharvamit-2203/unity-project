# Jumanji VR Game - Complete Implementation Guide

## 🎮 Project Overview

This is a complete Jumanji VR game framework built on Unity with support for both desktop and VR platforms. The game includes jungle exploration, enemy encounters, collectibles, objectives, and an immersive first-person experience.

## 📦 Core Systems Implemented

### 1. **Game State Manager** (`GameStateManager.cs`)
Centralized control for game flow.
- **Game States**: Menu, Playing, Paused, GameOver, LevelComplete
- **Features**: 
  - Automatic pause/resume with Escape key
  - Time scale management
  - State change notifications

**Usage**:
```csharp
GameStateManager.Instance.SetGameState(GameStateManager.GameState.Playing);
GameStateManager.Instance.PauseGame();
GameStateManager.Instance.GameOver();
```

### 2. **Player Health System** (`PlayerHealth.cs`)
Tracks player wellbeing and death.
- **Features**:
  - Configurable health and max health
  - Invulnerability periods after damage
  - Health regeneration support
  - Death callback

**Usage**:
```csharp
playerHealth.TakeDamage(10);
playerHealth.Heal(5);
float healthPercent = playerHealth.GetHealthPercent();
```

### 3. **Inventory System** (`InventorySystem.cs`)
Manage items, equipment, and consumables.
- **Features**:
  - Item stacking support
  - Max inventory slots
  - Item queries (HasItem, GetCount, etc.)
  - Inventory change notifications

**Usage**:
```csharp
var item = new InventoryItem("id", "name", "desc", icon, 1, 1);
InventorySystem.Instance.AddItem(item);
bool hasItem = InventorySystem.Instance.HasItem("item_id", 1);
```

### 4. **Interaction System** 
Multiple scripts work together for interactive environments:

#### `InteractableObject.cs` (Base Class)
- Defines interaction types: Pickup, Activate, Examine, Door, Lever
- Handles object highlighting when in range
- Override callbacks for custom interactions

#### `InteractionManager.cs`
- Raycasts ahead of player to detect interactable objects
- Shows prompts when looking at objects
- Triggers interactions on keypress (default: E)

#### `PickupableItem.cs` (Subclass)
- Automatically adds items to inventory when picked up
- Destroys game object after pickup

**Usage**:
```csharp
public class MyInteractable : InteractableObject
{
    protected override void HandleActivate()
    {
        // Custom interaction logic
    }
}
```

### 5. **Enemy AI System** (`AICharacter.cs` + `EnemyAI.cs`)
Intelligent enemies with patrol, chase, and attack behaviors.

#### Base Class: `AICharacter`
- **AI States**: Idle, Patrolling, Chasing, Attacking, Fleeing
- **Features**:
  - NavMesh-based pathfinding
  - Player detection and pursuit
  - Melee attacks with cooldown
  - Health and damage system
  - Patrol point system

#### Specific Enemies:
- **TigerAI**: 80 health, 25 damage, 20m detection range, pounce attack
- **MonkeyAI**: 30 health, 8 damage, 12m range, flees when threatened
- **SnakeAI**: 20 health, 15 damage (venomous), 10m range, slower movement

**Setup in Scene**:
1. Add enemy GameObject
2. Add NavMeshAgent component
3. Add appropriate script (TigerAI, MonkeyAI, etc.)
4. Set patrol points in inspector
5. Bake NavMesh for the scene

### 6. **Weapon System** (`Weapon.cs`, `WeaponManager.cs`)

#### Weapon Classes:
- **MeleeWeapon**: Swing attacks with radius damage (machete, spear)
- **RangedWeapon**: Projectile-based attacks (bow, gun)

#### WeaponManager
- Manages multiple weapons
- Switch weapons with Tab or number keys
- Handle attack input

**Setup**:
```csharp
// Create weapon in scene
// Attach MeleeWeapon or RangedWeapon script
// WeaponManager finds and manages automatically
```

### 7. **Damage System** (`DamageDealer.cs`)
Handles damage interactions with enemies and destructibles.
- Cooldown between hits
- Works with IDestructible interface
- Optional 3D audio positioning

### 8. **Objectives & Collectibles**

#### ObjectiveSystem (`ObjectiveSystem.cs`)
- Track main objectives (kill X enemies, reach location, etc.)
- Track collectibles (items to find)
- Completion notifications

**Usage**:
```csharp
ObjectiveSystem.Instance.AddObjective("id", "Title", "Description");
ObjectiveSystem.Instance.CompleteObjective("id");
ObjectiveSystem.Instance.CollectibleFound();
```

#### Collectible (`Collectible.cs`)
- Marks items as collectibles
- Triggers visual/audio effects when collected
- Updates progress tracker

### 9. **Audio Manager** (`AudioManager.cs`)
Centralized audio system.
- **Audio Types**: Music, Ambient (looping), SFX
- **Features**:
  - Volume control per type
  - Master volume
  - 3D spatial audio support
  - Multiple simultaneous SFX

**Usage**:
```csharp
AudioManager.Instance.PlayMusic(musicClip);
AudioManager.Instance.PlaySFX(sfxClip, position, volume);
AudioManager.Instance.PlayAmbient(ambientClip);
AudioManager.Instance.SetMasterVolume(0.8f);
```

### 10. **HUD/UI System** (`HUD.cs`)
Displays vital information to player.
- **Displays**:
  - Health bar and text
  - Current weapon ammo count
  - Collectibles progress
  - Objectives progress
  - Pause menu toggling

**Setup**:
1. Create Canvas in scene
2. Add HUD script
3. Assign UI Text and Image references in inspector

## 🎯 Quick Setup Guide

### Basic Scene Setup:

1. **Create the Player**:
   - Scene will auto-spawn via `JumanjiRuntimeBootstrap`
   - Ensures compatibility with existing player systems

2. **Add Enemies**:
   - Place GameObject
   - Add NavMeshAgent
   - Add TigerAI, MonkeyAI, or SnakeAI
   - Set patrol points

3. **Add Pickupables**:
   - Create GameObject with collider
   - Add PickupableItem script
   - Configure item properties

4. **Add Collectibles**:
   - Create GameObject with collider
   - Add Collectible script

5. **Setup Objectives**:
   ```csharp
   ObjectiveSystem.Instance.AddObjective("gather_supplies", "Gather Supplies", "Collect all 5 supplies");
   ObjectiveSystem.Instance.SetCollectibleTotal(5);
   ```

6. **Add Weapons**:
   - Create weapon GameObject with collider (trigger)
   - Add MeleeWeapon or RangedWeapon
   - Add to Player's WeaponManager slots

7. **Setup Audio**:
   - Create AudioManager GameObject
   - Attach AudioManager script
   - Configure volume levels

8. **Create HUD**:
   - Create Canvas
   - Add HUD script
   - Link UI elements

## 🎮 Player Controls

| Key | Action |
|-----|--------|
| WASD | Move |
| Mouse | Look Around |
| Left Shift | Sprint |
| Space | Jump |
| E | Interact |
| Mouse Click | Attack |
| Tab | Switch Weapon |
| 1-9 | Quick weapon select |
| Escape | Pause/Unpause |

## 🏗️ Architecture Diagram

```
Jumanji Game Framework
├── Player Controller (First-person, movement, look)
│   ├── Interaction Manager (Detect & trigger interactions)
│   ├── Weapon Manager (Manage active weapons)
│   ├── Health System (Track damage)
│   └── Inventory System (Carry items)
│
├── Game State Manager (Overall game flow)
│   ├── Playing
│   ├── Paused
│   ├── GameOver
│   └── LevelComplete
│
├── Enemy AI System (Smart jungle creatures)
│   ├── Tiger (Aggressive, strong)
│   ├── Monkey (Skittish, evasive)
│   └── Snake (Venomous, quick)
│
├── Objective System (Track goals)
│   ├── Main Objectives
│   └── Collectibles
│
└── Support Systems
    ├── Audio Manager (Music, SFX, ambience)
    ├── HUD/UI (Player information display)
    └── Damage System (Hit detection)
```

## 📝 Extending the System

### Adding a New Enemy Type:
```csharp
public class LionAI : AICharacter
{
    protected override void Awake()
    {
        base.Awake();
        maxHealth = 100f;
        detectionRange = 25f;
        attackDamage = 30f;
    }
    
    protected override void Attack()
    {
        // Custom attack behavior
    }
}
```

### Adding a New Interaction:
```csharp
public class LeverInteractable : InteractableObject
{
    [SerializeField] private GameObject[] objectsToToggle;
    
    protected override void HandleActivate()
    {
        foreach (var obj in objectsToToggle)
        {
            obj.SetActive(!obj.activeSelf);
        }
    }
}
```

### Adding a New Weapon:
```csharp
public class FlamethrowerWeapon : RangedWeapon
{
    protected override void Attack()
    {
        // Create cone of fire
    }
}
```

## ⚠️ Important Notes

1. **NavMesh**: Bake the NavMesh for each scene before running
   - Window > AI > Navigation > Bake

2. **Layers & Tags**: 
   - Set up proper layers for enemies and interactables
   - Use tags for quick identification

3. **Prefabs**: Create prefabs for:
   - Enemies (TigerPrefab, MonkeyPrefab, SnakePrefab)
   - Collectibles
   - Weapons
   - Items

4. **VR Support**: 
   - XR rigs are detected and won't spawn default player
   - XR Interaction Toolkit can be integrated for hand interaction

5. **Performance**:
   - Limit enemy count based on target platform
   - Use object pooling for projectiles
   - Optimize audio sources

## 🔧 Debugging

Enable debug output in:
- `JumanjiExplorerController.cs` - Player movement
- `AICharacter.cs` - Enemy behavior
- `GameStateManager.cs` - Game state changes
- `AudioManager.cs` - Audio playback

Use Debug.Log throughout code to trace execution.

## 📞 Common Issues & Solutions

| Issue | Solution |
|-------|----------|
| Enemies not moving | Check NavMesh is baked, NavMeshAgent enabled |
| Interactions not working | Verify collider is trigger, InteractionManager in scene |
| Audio not playing | Check AudioManager exists, clips are assigned |
| Health bar not updating | Verify HUD UI elements are linked in inspector |
| Can't pickup items | Check InventorySystem is in scene, collider is trigger |

## 🚀 Next Steps

1. Create level designs with unique environments
2. Add more enemy varieties and behaviors
3. Implement special weapons and power-ups
4. Create boss fights
5. Add story/narrative elements
6. Optimize for VR with proper hand interactions
7. Add visual effects (particles, lighting)
8. Implement save/load system

---

**Version**: 1.0
**Last Updated**: 2024
**Status**: Core systems complete, ready for content creation
