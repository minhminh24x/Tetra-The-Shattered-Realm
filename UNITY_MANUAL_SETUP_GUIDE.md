# Hướng Dẫn Hoàn Thiện Thủ Công Trong Unity Editor — Tetra: The Shattered Realm

Tài liệu này liệt kê **chi tiết từng bước cần thao tác thủ công trong Unity Editor (`6000.3.10f1`)** sau khi toàn bộ mã nguồn C# (Auth/Cloud Save, Player Mechanics, 4 Elemental Bosses, Final Boss Malakor, Void Keep Boss Rush, Hazards) và Web Portal (`WebLading`) đã được lập trình hoàn chỉnh.

---

## 1. Kiểm Tra Môi Trường, Compile & Bảo Mật Cloud Save

### 1.1. Mở Project và kiểm tra Console
1. Mở project bằng **Unity Hub → Unity `6000.3.10f1`**.
2. Chờ Unity import lại toàn bộ script mới và tự sinh lại `.csproj` (`Edit → Preferences → External Tools → Regenerate project files` nếu cần).
3. Mở **Console (`Ctrl+Shift+C`)** xác nhận **0 lỗi đỏ (Compile Errors)**.
4. Kiểm tra **Tags & Layers** (`Edit → Project Settings → Tags and Layers`):
   - **Tags bắt buộc:** `Player`, `Enemy`.
   - **Layers khuyến nghị:** `Player`, `Enemy`, `Ground`, `Environment`.

### 1.2. Cấu hình MongoDB Atlas an toàn (KHÔNG lộ mật khẩu lên GitHub)
`MongoDbManager.cs` đã hỗ trợ đọc cấu hình bên ngoài thay vì hardcode mật khẩu trong C#:
1. Tạo thư mục `Assets/StreamingAssets/` (nếu chưa có).
2. Tạo file `Assets/StreamingAssets/db_config.json` *(file này đã được `.gitignore` chặn, không bao giờ bị push lên GitHub)*:
   ```json
   {
     "connectionString": "mongodb+srv://<username>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority",
     "databaseName": "GameDB"
   }
   ```
3. *(Khuyên làm ngay)* Vào **MongoDB Atlas → Database Access** để **đổi mật khẩu** tài khoản DB cũ nếu trước đây file `WebLading/.env.example` đã từng bị đẩy lên public GitHub (mật khẩu cũ trong `.env.example` đã được xóa sạch).
4. Trong scene `Assets/Scenes/loginPage.unity`:
   - Kiểm tra GameObject chứa `MongoDbManager` và `AuthManager`.
   - (Tùy chọn) Kéo thêm 1 nút **Chơi Offline / Guest** vào field `guestPlayButton` của `AuthManager` để người chơi vẫn vào thử game được khi mất mạng.

---

## 2. Hoàn Thiện Prefab Nhân Vật (`Player`)

Mở Prefab nhân vật chính (đang gắn `PlayerMovement`, `PlayerHealth`, `PlayerCombat`, `PlayerStats`):

1. **`PlayerMovement`:**
   - Kiểm tra các thông số theo GDD:
     - `walkSpeed = 6`, `runSpeed = 8.5`, `jumpForce = 14`, `maxJump = 2`
     - `coyoteTime = 0.15`, `jumpBufferTime = 0.12`
     - `dashForce = 20`, `dashDuration = 0.2`, `dashCooldown = 1.5`, `dashManaCost = 10`
   - Đảm bảo `groundCheck` (Transform đặt dưới chân nhân vật) và `groundLayer` (tick `Ground` / `Environment`) đã được gán.
   - Đảm bảo `Rigidbody2D` có `Gravity Scale = 3.5` và `Freeze Rotation Z = true`.

2. **`PlayerHealth`:**
   - `iFrameDuration = 1.0`
   - `enableVoidRebirth = true`, `voidRebirthDelay = 2.0`, `fallbackHubScene = "hubMap"`
   - Kéo các thanh UI vào `healthBar`, `mpBar`, `expBar`.

3. **`PlayerElementalSkills` (Add Component mới lên Player):**
   - Kéo `castPoint` (có thể dùng chung `firePoint` của `PlayerSkillSpawner`).
   - `enemyLayer`: tick layer `Enemy`.
   - Kéo Prefab hiệu ứng/đạn vào:
     - `flameBurstPrefab`: Prefab cầu lửa có gắn `SkillProjectile` + `Collider2D (Is Trigger = true)`.
     - `earthSpikesVfxPrefab`: Prefab gai đất / VFX nổ đất (optional).
     - `aquaHealVfxPrefab`: Prefab vòng sáng hồi máu màu xanh (optional).
   - Khi test trong Editor có thể để `requireGemUnlock = false`; khi build bản hoàn chỉnh tick `requireGemUnlock = true` để mở khóa từng kỹ năng theo Gem.

4. **`KonamiCodeEasterEgg` (tùy chọn):**
   - Add Component `KonamiCodeEasterEgg` lên Player để hỗ trợ mã `↑ ↑ ↓ ↓ ← → ← → B A` mở hiệu ứng Golden Armor.

5. **Kiểm tra `SkillProjectile` & `SkillSlash` trên các prefab skill cũ (`fireSkill`, `crescentCross`, `flameCrescent`):**
   - Đảm bảo mỗi prefab có `Collider2D` (`Is Trigger = true`) để nhận va chạm và trừ máu quái/boss.

---

## 3. Tạo ScriptableObject & Prefab Cho 4 Elemental Bosses + Final Boss Malakor

Mỗi Boss đều dùng chung bộ khung **5 Component tiêu chuẩn**:
`Rigidbody2D` + `Collider2D` + `EnemyHealth` + `EnemyMovement` + `EnemyController` + **`<Element>BossController`** + **`BossDefeatHandler`**.
*(Và 1 Child Object tên `DetectSensor` gắn `CircleCollider2D (Is Trigger = true)` + `DetectSensor2D` bán kính ~12–16 unit).*

### Bước 3.1. Tạo các Asset `AI Behavior` & `EnemyData`
Chuột phải trong thư mục `Assets/Data/` → **Create → Game**:

| Boss | Menu tạo AI Behavior | File `EnemyData` (Max HP / Damage / EXP / Gold) |
| :--- | :--- | :--- |
| **Rannoch** (Map 1 - Earth) | `AI / Earth Boss Behavior` *(đã có)* | `RannochData`: `400 HP`, `20 DMG`, `250 EXP`, `100–150 Gold` |
| **Scylla** (Map 2 - Water) | `AI / Water Boss Behavior (Scylla)` | `ScyllaData`: `500 HP`, `22 DMG`, `350 EXP`, `120–160 Gold` |
| **Monstrosity** (Map 3 - Fire) | `AI / Fire Boss Behavior (Monstrosity)` | `MonstrosityData`: `650 HP`, `26 DMG`, `500 EXP`, `150–180 Gold` |
| **Sanctyrix** (Map 4 - Air) | `AI / Air Boss Behavior (Sanctyrix)` | `SanctyrixData`: `750 HP`, `28 DMG`, `650 EXP`, `160–200 Gold` |
| **Malakor** (Map 6 - Void) | `AI / Final Boss Behavior (Malakor)` | `MalakorData`: `2500 HP`, `35 DMG`, `1500 EXP`, `200–300 Gold` |

> Nhớ kéo asset **AI Behavior** tương ứng vào ô `Ai Behavior` của từng `EnemyData`.

### Bước 3.2. Dựng Prefab cho từng Boss

1. **Rannoch (`EarthBossController` — Map 1 / `Map1_Remake.unity`):**
   - Gán `rockPrefab` (Prefab tảng đá gắn `BoulderProjectile` + `Rigidbody2D` + `CircleCollider2D`).
   - Gán `firePoint` (Transform trước mặt Boss) và `shockwavePrefab` (tùy chọn).
   - Trên `BossDefeatHandler`: `bossId = "Rannoch"`, `unlockOverworldLevel = 2`, `gemPrefab` = Prefab Earth Gem (`GemPickup` + `GemType.Earth`).

2. **Scylla (`WaterBossController` — Map 2 / `Map2.unity`):**
   - Tạo Prefab đạn nước (`WaterBoltPrefab`): Sprite giọt nước + `CircleCollider2D (Is Trigger)` + `SlowWaterProjectile`.
   - Gán `waterProjectilePrefab`, `geyserWarningPrefab` (vòng tròn cảnh báo trên sàn), và `minionPrefab` (ví dụ Prefab Crab/Fish của Map 2 để Boss gọi khi `< 50% HP`).
   - Trên `BossDefeatHandler`: `bossId = "Scylla"`, `unlockOverworldLevel = 3`, `gemPrefab` = Prefab Water Gem (`GemType.Water`).

3. **Monstrosity (`FireBossController` — Map 3 / `map3.unity`):**
   - Gán `fireballPrefab` (Prefab cầu lửa gắn `Projectile2D` + `Rigidbody2D` + `Collider2D`) và `novaExplosionVfxPrefab` (Particle nổ lửa).
   - Trên `BossDefeatHandler`: `bossId = "Monstrosity"`, `unlockOverworldLevel = 4`, `gemPrefab` = Prefab Fire Gem (`GemType.Fire`).

4. **Sanctyrix (`AirBossController` — Map 4 Air Realm):**
   - Tạo Prefab lốc xoáy (`TornadoPrefab`): Sprite lốc xoáy + `BoxCollider2D (Is Trigger)` + `TornadoProjectile`.
   - Đặt `Rigidbody2D.Gravity Scale = 0` trên Sanctyrix.
   - Gán `tornadoPrefab` và (tùy chọn) mảng 3–4 điểm `aerialWaypoints` trên cao trong phòng Boss.
   - Trên `BossDefeatHandler`: `bossId = "Sanctyrix"`, `unlockOverworldLevel = 5`, `gemPrefab` = Prefab Wind Gem (`GemType.Wind`).

5. **Malakor (`MalakorBossController` — Map 6 The Void Keep):**
   - Tạo Prefab `VoidSafeZonePrefab`: Sprite vòng sáng màu vàng/xanh lục bán kính ~2.4 unit + `CircleCollider2D (Is Trigger = true)` + `VoidSafeZone`.
   - Kéo `earthBoulderPrefab`, `waterBoltPrefab`, `fireExplosionVfxPrefab`, `airTornadoPrefab`, và `voidSafeZonePrefab` vào Inspector của `MalakorBossController`.
   - Tạo 3–4 Empty GameObject trên mặt đất đấu trường làm `safeZoneAnchors[]` để vùng an toàn Phase 3 luôn xuất hiện ở nơi Player chạy tới được.

---

## 4. Dựng Các Scene Còn Thiếu & Gắn Bẫy Môi Trường

Các script bẫy môi trường nằm gọn trong `Assets/Code/Scripts/Gameplay/Hazards/`:

### 4.1. Map 1 (`Map1_Remake.unity` — Earth Realm)
- Đặt một số vùng đá rơi: tạo Empty Object + `BoxCollider2D (Is Trigger)` bên dưới trần hang, gắn `FallingRockHazard`, kéo cục đá con (có `Rigidbody2D` + `Collider2D`) vào `rockObject`.
- Đặt 1–2 `CheckpointTrigger` dọc đường đi trước phòng Boss Rannoch.

### 4.2. Map 2 (`Map2.unity` — Water Realm)
- **Vùng nước nổi:** Tạo object phủ lên vùng hồ nước, gắn `BoxCollider2D (Is Trigger)` + `WaterBuoyancyZone`.
- **Sàn băng trơn:** Tạo Trigger mỏng nằm sát bề mặt sàn băng, gắn `SlipperySurfaceZone`.
- **Mạch nước phun:** Đặt các điểm phun nước gắn `GeyserHazard` (kéo sprite/particle cột nước vào `activeWaterStreamObject` và `Collider2D` vào `damageCollider`).
- Đặt Boss **Scylla** cuối map.

### 4.3. Map 3 (`map3.unity` — Fire Realm)
- **Dung nham dâng:** Tạo Tilemap/Sprite dung nham ở đáy màn + `BoxCollider2D (Is Trigger)` + `RisingLavaController`.
- **Cột lửa phun định kỳ:** Đặt dọc hành lang với `FirePillarTrap` (chỉnh `startOffset` lệch nhau `0.5s–1.0s` để tạo nhịp né).
- **Quái Imp tự nổ:** Add Component `ExplodingImpDeath` lên prefab quái Imp của Map 3.
- Đặt Boss **Monstrosity** cuối map.

### 4.4. Map 4 — Air Realm (Tạo mới `Assets/Scenes/Map4_Air.unity`)
1. Duplicate một scene chuẩn (ví dụ `Map2.unity`) thành `Assets/Scenes/Map4_Air.unity` để kế thừa sẵn Camera (`Cinemachine` + `CinemachineConfiner2D`), HUD, EventSystem và Player Spawn.
2. Vẽ lại Tilemap các hòn đảo lơ lửng (`Assets/Tilemaps` & `Assets/Art`).
3. Đặt các vùng gió đẩy `AirWindZone` (ví dụ `windVelocity = (-4.5, 0)` thổi ngược hoặc `(0, 10)` luồng khí nâng lên).
4. Kéo một `BoxCollider2D (Is Trigger)` dài bên dưới đáy vực, gắn `AbyssHazardZone`.
5. Đặt quái bay (`FlyingAIBehavior`) và phòng Boss **Sanctyrix** ở cuối màn.
6. Mở `Assets/Scenes/overWorld.unity`, trỏ node Map 4 (`MapNode`) tới `sceneToLoad = "Map4_Air"` (`requiredLevel = 4`).

### 4.5. Map 6 — The Void Keep (Tạo mới `Assets/Scenes/Map6_VoidKeep.unity`)
1. Tạo scene đấu trường phẳng, rộng, không có hố sâu (để thuận tiện đánh Boss Rush và né *Void Collapse*).
2. Tạo GameObject `BossRushManager`, gắn `VoidKeepBossRushManager`:
   - Kéo Prefab 4 Boss vào `voidRannochPrefab`, `voidScyllaPrefab`, `voidMonstrosityPrefab`, `voidSanctyrixPrefab` *(script tự động kích hoạt chế độ Void Variant: 70% HP, tốc độ x2, hiệu ứng tím Hư Không!)*.
   - Kéo Prefab **Malakor** vào `malakorPrefab`.
   - Tạo 5 Empty Transform làm điểm spawn (`wave1SpawnLeft/Right`, `wave2SpawnLeft/Right`, `malakorSpawnPoint`).
   - Kéo `BossHealthBarUI` và `TextMeshProUGUI` thông báo giữa màn hình vào `bossHud` và `announcementText`.
3. Trong `Assets/Scenes/hubMap.unity`:
   - Kiểm tra `AncientGateManager` (cổng cổ đại trung tâm Hub): đặt `Portal` ngay phía sau cổng cổ đại dẫn sang `Map6_VoidKeep`. Khi người chơi đủ 4 Gem, cổng tự động mở collider cho phép bước vào trận cuối!

---

## 5. Gắn Thanh Máu Boss (`BossHealthBarUI`)

Trên UI Canvas của mỗi Scene có Boss:
1. Tạo Panel `BossHealthPanel` ở mép trên hoặc mép dưới màn hình gồm:
   - `BossNameText` (`TextMeshProUGUI`)
   - `PhaseText` (`TextMeshProUGUI`)
   - `BossHPSlider` (`Slider`)
   - `HPValueText` (`TextMeshProUGUI`)
2. Gắn script `BossHealthBarUI` lên Canvas/Panel, kéo 4 thành phần UI trên và `panelRoot` vào Inspector.
3. Với các Map 1–4, kéo trực tiếp Boss vào `initialBoss` (hoặc để `VoidKeepBossRushManager` tự bind trên Map 6).

---

## 6. Kiểm Tra Build Settings, Build `.exe` & Đưa Lên WebLading

1. Mở **File → Build Profiles (hoặc Build Settings)** và đảm bảo thứ tự Scene bật (`enabled`):
   - `0`: `Assets/Scenes/loginPage.unity`
   - `1`: `Assets/Scenes/menuGame.unity`
   - `2`: `Assets/Scenes/Cutscene.unity`
   - `3`: `Assets/Scenes/Tutorial.unity`
   - `4`: `Assets/Scenes/overWorld.unity`
   - `5`: `Assets/Scenes/hubMap.unity`
   - `6`: `Assets/Scenes/Map1_Remake.unity`
   - `7`: `Assets/Scenes/Map2.unity`
   - `8`: `Assets/Scenes/map3.unity`
   - `9`: `Assets/Scenes/Map4_Air.unity` *(mới thêm)*
   - `10`: `Assets/Scenes/Map6_VoidKeep.unity` *(mới thêm)*
2. Đảm bảo trong `loginPage.unity` có đủ các Singleton `DontDestroyOnLoad`:
   - `MongoDbManager`
   - `PlayerDataManager`
   - `GemManager`
   - `SceneTransitionManager`
   - `GameManager`
3. Chạy thử trọn vòng từ `loginPage` → Đăng ký tài khoản mới → `menuGame` → `hubMap` → đánh Boss → kiểm tra trên `WebLading` (`/me` và `/leaderboard`) xem HP/MP/Level/Gems/Bosses đã đồng bộ đúng chưa.
4. Chọn **Build (Windows x86_64)** → nén toàn bộ thư mục build thành `Tetra_Shattered_Realm_v1.0.zip` → copy vào `WebLading/public/downloads/` để nút **Tải Ngay** trên website (`https://game.minhminh24x.me/download`) hoạt động.

---

## 7. Checklist Triển Khai `WebLading` Lên Server (`game.minhminh24x.me`)

1. Trên server hosting (`WebLading/`), kiểm tra file `.env`:
   - `PORT=3000`
   - `SESSION_SECRET=<chuỗi bí mật ngẫu nhiên dài >= 32 ký tự>`
   - `MONGODB_URI=<connection string mới sau khi đổi password>`
   - `MONGODB_DB=GameDB`
2. Chạy `npm install` và khởi động lại service (`npm start` hoặc `pm2 restart weblading`).
3. Kiểm tra nhanh các trang: `/`, `/download`, `/leaderboard`, `/register`, `/login`, `/me`.
