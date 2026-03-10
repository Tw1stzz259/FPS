# Unity FPS Project

A first-person shooter game built with Unity.

## Project Setup

### Prerequisites
- Unity 2022.3 or later
- Universal Render Pipeline (URP)

### Required Asset Store Packages

This project uses the following asset store packages which are excluded from version control:

1. **CombatGirlsCharacterPack** - Character models and animations
2. **Low Poly FPS Pack** - Environment and props
3. **Low Poly Weapon Bundle Pack 3** - Weapon models
4. **UniGLTF** and **VRM10** - 3D model import plugins

### Installation Steps

1. **Clone the repository:**
   ```bash
   git clone https://github.com/Tw1stzz259/FPS.git
   cd FPS
   ```

2. **Import required asset store packages:**
   - Purchase/download the packages listed above from the Unity Asset Store
   - Import them into the project via Package Manager or Assets > Import Package

3. **Open in Unity:**
   - Open Unity Hub
   - Add the project folder
   - Open the project

4. **Open the scene:**
   - Navigate to `Assets/Scenes/SampleScene.unity`
   - Press Play to test

## Project Structure

```
Assets/
├── Scripts/           # Custom C# scripts
│   ├── FSM/          # Finite State Machine system
│   ├── Player/       # Player controller and states
│   ├── Pool/         # Object pooling system
│   └── Weapons/      # Weapon controller
├── Scenes/           # Game scenes
├── Model/            # VRM models (custom)
├── Animation/        # Animation clips
├── Animator/         # Animator controllers
├── Material/         # Custom materials
├── Res/              # Game resources
└── Settings/         # Unity settings
```

## Features

- **Player Controller:** State-based FPS movement
- **Weapon System:** Basic shooting mechanics
- **Object Pooling:** Efficient bullet management
- **VRM Support:** Anime-style character models
- **Input System:** Unity's new Input System

## Script Overview

### Finite State Machine
- `StateMachine.cs` - Base state machine
- `StateEntity.cs` - State entity base class
- `EntityStateBase.cs` - Base state class

### Player States
- `PlayerIdleState.cs` - Idle state
- `PlayerMoveState.cs` - Movement state
- `PlayerAirState.cs` - Jumping/falling state
- `PlayerLandState.cs` - Landing state

### Weapon System
- `WeaponController.cs` - Weapon handling
- `BulletPoolManager.cs` - Bullet pooling
- `PooledBullet.cs` - Pooled bullet behavior

## License

This project is for personal/educational use. Asset store packages are subject to their respective licenses.

## Note

This repository contains only custom code and assets. Asset store packages must be purchased separately from the Unity Asset Store.