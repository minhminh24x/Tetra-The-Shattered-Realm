# Tetra: The Shattered Realm

> *"The 5th Element awakens to restore the Void-shattered core."*

A **2D Side-scrolling Action-Platformer & Light-RPG** built with **Unity 6** and **C#**, featuring dark fantasy pixel art, linear elemental realm progression, multi-phase boss fights, and cloud-synced player profiles via **MongoDB Atlas**.

Developed by **Group 6** for **PRU213 (Unity Game Development)** at **FPT University (Cantho Campus)**.

---

## 🌐 Play & Download

- **Official Landing Page:** [https://game.minhminh24x.me/](https://game.minhminh24x.me/)
- **Download Game (Windows Build):** [https://game.minhminh24x.me/download](https://game.minhminh24x.me/download)
- **Player Stats Dashboard & Account Registration:** [https://game.minhminh24x.me/login](https://game.minhminh24x.me/login) · [Register](https://game.minhminh24x.me/register) · [Leaderboard](https://game.minhminh24x.me/leaderboard)

---

## 👥 Team — Group 6

| Student Code | Member | Role / Focus |
| :--- | :--- | :--- |
| `CE180992` | **Le Minh Loc** | Lead Developer / Core Systems, Cloud Save, Boss & Level Integration |
| `CE180087` | **Tran Quoc Hung** | Gameplay Mechanics, Player Physics, Boss FSM & Skill Architecture |
| `CE182344` | **Nguyen Tan Phat** | Enemy AI (FSM), Assets & Animations, Water Physics & Boss Mechanics |
| `CE182045` | **Vo Hoang Thuan** | UI/UX Design, Audio & VFX Pooling, Tilemaps & Level Design |

- **Supervisor:** Quach Luyl Da (`DaLQ`)
- **Last Updated:** March 2026

---

## 📖 Game Overview & Story

**Aethelgard** was once a paradise sustained by the **Tetra Core**—a divine construct binding the four elemental forces (**Earth, Water, Fire, Air**) in balance. When **Malakor (The Void)** shattered the Core, the four Elemental Gems were scattered and the realm Guardians were corrupted.

You awaken as **The Knight (The Vessel)**—a hollow suit of armor embodying the **5th Element**. Unlike mortal beings, your hollow nature allows you to absorb and wield the volatile power of the Elemental Shards without being destroyed. Journey through four corrupted realms, reclaim the Gems, and descend into **The Void Keep** to defeat Malakor and restore the Tetra Core.

---

## ✨ Key Features

- **Linear Elemental Progression:**
  - **Hub (`Aethelgard`):** Safe zone with Shopkeeper NPC, Training area, ancient Pedestals, and Teleport Portals unlocked via Elemental Gems.
  - **Earth Realm:** Collapsing mines and falling rock hazards — Guardian: **Rannoch**.
  - **Water Realm:** Sunken temple with buoyancy physics, slippery floors, and geysers — Guardian: **Scylla**.
  - **Fire Realm:** Volcanic peaks, rising lava, and fire pillars — Guardian: **Monstrosity**.
  - **Air Realm:** Floating islands, wind currents, and abyss hazards — Guardian: **Sanctyrix**.
  - **The Void Keep:** Endgame Boss Rush (including enhanced Void variants) culminating in the final battle against **Malakor**.
- **Responsive 2D Platforming & Combat:**
  - Double jump, sprint/stamina management, coyote-time feel, knockback, and invincibility frames (I-Frames).
  - 3-hit melee sword combos paired with unlockable elemental skills (`SkillData` ScriptableObjects) powered by regenerating Mana.
- **Light-RPG Progression & Economy:**
  - Experience & leveling system with allocatable stats (**STR**, **AGI**, **DEF**, **INT**).
  - Inventory, equipment, hotbar consumables (Health/Mana Potions & Elixirs), enemy loot drops, and an NPC Shop.
- **Finite State Machine (FSM) AI & Multi-Phase Bosses:**
  - Four enemy archetypes (**Melee**, **Ranged**, **Tanker**, **Flying**) using `DetectSensor2D` and `AttackRange2D` (Idle → Patrol → Chase → Attack).
  - Multi-phase boss encounters with distinct attack patterns and threshold transitions.
- **Cloud Authentication & Persistent Save (`MongoDB Atlas`):**
  - Login/Registration inside Unity (`AuthManager`, `MongoDbManager`, `GameSession`) syncing `Users` and `PlayerProgress` collections directly to MongoDB Atlas.
- **Companion Web Portal (`WebLading/`):**
  - Redesigned Dark Fantasy Node.js + Express + EJS portal featuring the landing page, Windows download page, full **Register / Login / Logout** flow (PBKDF2-SHA256 hash compatible with Unity `PasswordHasher.cs`), Vessel profile dashboard (HP/MP/EXP, RPG stats, 4 Elemental Gems, defeated bosses), and live **Leaderboard**.

---

## 🎮 Controls

| Action | Key / Input |
| :--- | :--- |
| **Move Left / Right** | `A` / `D` (or `WASD` / Arrow Keys) |
| **Run / Sprint** | `Left Shift` |
| **Jump / Double Jump** | `Space` |
| **Melee Attack (Combo)** | `J` (or Left Click) |
| **Magic Skill / Modifier** | `Q` (or Right Click) |
| **Select / Use Skill Slots** | `1`, `2`, `3` |
| **Interact (NPC / Portal / Chest)** | `E` |

*(Bindings defined in [`Assets/Input/PlayerInputActions.inputactions`](Assets/Input/PlayerInputActions.inputactions), [`PlayerMovement.cs`](Assets/Code/Scripts/Player/PlayerMovement.cs), [`PlayerCombat.cs`](Assets/Code/Scripts/Player/PlayerCombat.cs), and [`PlayerController.cs`](Assets/Code/Scripts/Player/PlayerController.cs).)*

---

## 🛠️ Tech Stack

- **Game Engine:** Unity `6000.3.10f1` (Unity 6) — Universal Render Pipeline (URP `17.3.0`)
- **Language:** C#
- **Unity Packages:**
  - `com.unity.inputsystem` (`1.18.0`)
  - `com.unity.cinemachine` (`3.1.6`)
  - `com.unity.2d.animation`, `com.unity.2d.tilemap`, `com.unity.2d.tilemap.extras`, `com.unity.2d.aseprite`
  - `com.unity.ugui` / TextMeshPro
- **Database & Cloud:** MongoDB Atlas (`MongoDB.Driver` DLLs in `Assets/Plugins/MongoDB/`)
- **Web Portal (`WebLading/`):** Node.js, Express 4, EJS, `mongodb`, `bcryptjs`, `express-session`, `helmet`

---

## 📁 Repository Structure

```text
PRU_Final/
├── Assets/
│   ├── Art/                 # Pixel art sprites, textures, animations
│   ├── Audio/               # BGM and SFX clips
│   ├── Code/Scripts/        # C# gameplay, AI, Boss, Auth, Items, UI & Manager scripts
│   ├── Data/                # ScriptableObjects (Items, Skills, Enemies, etc.)
│   ├── Docs/                # Narrative & technical design notes
│   ├── Input/               # Unity Input System action maps
│   ├── Prefabs/             # Player, enemies, bosses, traps, UI prefabs
│   ├── Plugins/MongoDB/     # MongoDB .NET Driver DLLs for Unity
│   └── Scenes/              # Game scenes (loginPage, menuGame, Cutscene, Tutorial, hubMap, Map1_Remake, Map2, map3, overWorld, Scene_Boss...)
├── Packages/                # Unity package manifest & lockfile
├── ProjectSettings/         # Unity project & build settings
├── WebLading/               # Express + EJS Landing Page, Download & Player Dashboard
├── PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/
│   ├── Report_Unity game.docx    # Full Project Report (GDD & Technical Spec)
│   ├── PRU213_GR06_Present.pptx  # Final Defense Presentation Slides
│   ├── PRU213_GR06_Backlog.xlsx  # Weekly Sprint Backlog & Contribution Table
│   └── RRU213_GR06_VideoDemo.mp4 # Gameplay Demo Video (ignored in git if > GitHub limit)
└── README.md
```

---

## 🚀 Getting Started (Local Development)

### 1. Running the Unity Project

1. Install **Unity Hub** and **Unity `6000.3.10f1`** (see [`ProjectSettings/ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt)).
2. Clone this repository and open the root folder (`PRU_Final`) in Unity Hub.
3. Configure your MongoDB Atlas connection string in [`Assets/Code/Scripts/Auth/MongoDbManager.cs`](Assets/Code/Scripts/Auth/MongoDbManager.cs) (and ensure your IP is whitelisted in MongoDB Atlas).
4. Open [`Assets/Scenes/loginPage.unity`](Assets/Scenes/loginPage.unity) (or [`Assets/Scenes/menuGame.unity`](Assets/Scenes/menuGame.unity)) and press **Play**.

### 2. Running the Web Landing & Dashboard (`WebLading/`)

1. Navigate to `WebLading`:
   ```bash
   cd WebLading
   npm install
   ```
2. Create a `.env` file based on [`WebLading/.env.example`](WebLading/.env.example):
   ```env
   MONGODB_URI=<your-mongodb-atlas-connection-string>
   MONGODB_DB=GameDB
   SESSION_SECRET=<your-session-secret>
   ```
3. Start the server:
   ```bash
   npm run dev
   ```
4. Visit `http://localhost:3000` (or use the hosted site at [https://game.minhminh24x.me/](https://game.minhminh24x.me/)).

---

## 📄 Project Documentation

All official course submission materials are located in [`PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/`](PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/):

- **Project Report:** [`Report_Unity game.docx`](PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/Report_Unity%20game.docx)
- **Presentation Slides:** [`PRU213_GR06_Present.pptx`](PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/PRU213_GR06_Present.pptx)
- **Project Backlog & Contributions:** [`PRU213_GR06_Backlog.xlsx`](PRU213_GROUP06_LocLM_PhatNT_ThuanVH_HungTQ/PRU213_GR06_Backlog.xlsx)
- **Unity Editor Manual Integration Guide:** [`UNITY_MANUAL_SETUP_GUIDE.md`](UNITY_MANUAL_SETUP_GUIDE.md)
- **Video Demo:** `RRU213_GR06_VideoDemo.mp4`

---

<p align="center">
  Made with ❤️ by <strong>Group 6</strong> — FPT University (PRU213)
</p>
