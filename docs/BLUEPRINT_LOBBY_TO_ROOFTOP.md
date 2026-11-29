# Blueprint: Lobby → Level 3 → Level 4 → Level 5 → Rooftop

Dokumen ini merangkum hasil audit project **IntoTheVoid** (Unity `6000.5.10f1`) dan keputusan desain final untuk alur lanjutan dari **Lobby** hingga **Rooftop Finale**.

---

## 1. Ringkasan Alur Game

| Fase | Scene | Akses / Trigger Masuk | Aktivitas & Item Utama | Mekanik Save (Vending Machine) |
| :--- | :--- | :--- | :--- | :--- |
| **Lobby Arrival** | `Assets/Scenes/Lobby.unity` | Transisi dari `Level_02.unity` via lift | Cari **1 `Coin`** di area Lobby yang sudah terbuka (misal Ruang Staff / Janitor / Koridor) → ke Vending Machine | **Save Game** + **1x reward `Key_Floor3`** |
| **Level 3** | `Assets/Scenes/Lobby.unity` (Lantai Atas) | Buka pintu tangga menuju lantai atas pakai `Key_Floor3` | Eksplor 1 lantai atas, kumpulkan notes opsional, hindari **Dweller**, ambil **`Key_RestoBar`** + `Coin` → turun ke Lobby | **Save Game** (konsumsi 1 `Coin`) |
| **Level 4** | `Assets/Scenes/Lobby.unity` (Resto & Bar) | Buka pintu **Restaurant & Bar** pakai `Key_RestoBar` | Eksplor Resto & Bar dengan ancaman **Dweller aktif patroli**, kumpulkan notes opsional, ambil `Coin` + **`Key_Ballroom`** → kembali ke Lobby | **Save Game** (konsumsi 1 `Coin`) |
| **Level 5** | `Assets/Scenes/Lobby.unity` (Ballroom) | Buka pintu **Ballroom** pakai `Key_Ballroom` | Ambil `Coin` (untuk save terakhir) → baca **Note Terakhir (`Note_Lv5_Final`)** → **Deceiver** muncul & mengejar nyata → lari ke titik pelarian → **Scripted Capture / Drag** | **Save Game** (checkpoint terakhir sebelum chase) |
| **Rooftop Finale** | `Assets/Scenes/RooftopNight.unity` | Otomatis dari sequence Drag di akhir Level 5 | Jalan mendekati **Architect** → dialog → UI pilihan 2 tombol (`Hold Architect's Hand` vs `Jump`) → **Ending Screen Sequence** → `Main_menu` | — |

---

## 2. Keputusan Desain Final

### A. Arsitektur Scene (`Lobby.unity` sebagai Shared Hub)
- **Level 3, 4, dan 5** seluruhnya berjalan di dalam `Assets/Scenes/Lobby.unity` tanpa loading screen antar-level.
- **Level 3** dibangun sebagai **1 lantai tambahan di atas Lobby**, diakses langsung lewat **pintu tangga yang terkunci (`Key_Floor3`)**.

### B. Ekonomi Koin, Save System, & Respawn
- **Koin Pertama di Lobby:** Ditemukan di area lain yang terbuka di dalam scene `Lobby` (bukan dibawa dari `Level_02`, dan tidak diberikan otomatis via script).
- **Save Eksklusif Vending Machine + `Coin`:**
  - Auto-save pada `LockedDoorInteractable` dan `ChestInteractable` dimatikan agar save hanya terjadi saat player memasukkan `Coin` ke Vending Machine.
  - Pada fase `LobbyArrival`, interaksi Vending Machine pertama kali melakukan **Save Game** sekaligus memberikan **`Key_Floor3`** (1 kali). Pada fase selanjutnya, Vending Machine hanya melakukan **Save Game**.
- **Aturan Death & Respawn (`PlayerDeath`):**
  - Saat player mati di Lobby / Level 3–5, `PlayerDeath` otomatis memuat save Vending Machine terakhir melalui `SaveManager`.
  - Jika player mati sebelum pernah melakukan save di Lobby, scene di-restart ke kondisi awal `Lobby`.

### C. Safe Room & Aturan Musuh
- **Lobby / Vending Machine sebagai Safe Room:**
  - **Level 3:** **Dweller** (`Assets/Material and Art/Characters/Prefabs/dweller [colored] fix1.prefab`) hanya berpatroli dan mengejar di lantai atas (tidak turun tangga ke Lobby).
  - **Level 4:** **Dweller** berpatroli aktif di area `Restaurant & Bar` / lorong penghubung, dan berhenti mengejar jika player masuk ke `SafeZone` di area Lobby / Vending Machine.
  - **Level 5:** **Deceiver** (`Assets/Material and Art/Characters/deciever [colored].fbx`) menjadi musuh utama klimaks di Ballroom dan sekitarnya.

### D. Peran Notes (Mengikuti Pola `Level_01`)
- Mengikuti pola `NotePickup` di `Level_01.unity` (`Note_01`), notes di **Level 3 & 4** bersifat **opsional** (lore & petunjuk, tersimpan ke `PlayerInventory`).
- Khusus **Note Terakhir (`Note_Lv5_Final`)** di **Level 5 (Ballroom)** bersifat **wajib** dan menjadi pemicu munculnya **Deceiver** serta fase chase klimaks.

### E. Mekanik Level 5 ("Kena Drag ke Rooftop")
1. Setelah `Note_Lv5_Final` ditutup, **Deceiver** spawn dan mengejar player secara nyata.
2. Jika tertangkap di tengah kejaran, player **mati** (`PlayerDeath`) dan respawn di save Vending Machine terakhir.
3. Jika player berhasil lari mencapai **titik pelarian** (misal ujung koridor / tangga / lift), terpicu `ScriptedCaptureTrigger`:
   - Input player dikunci (`GameEvents.IsInputBlocked = true`) dan `PlayerDeath.IsInvulnerable = true`.
   - Putar animasi/camera shake + SFX seretan (*drag*) + fade to black.
   - Update progres ke `StoryPhase.RooftopFinale` dan load `RooftopNight`.

### F. Rooftop Finale (`RooftopNight.unity`)
1. Player berjalan mendekati **Architect** (`Assets/Material and Art/Characters/architect [colored].fbx`) untuk memicu dialog.
2. Di akhir dialog, tampil UI **2 tombol gaya `HorrorUI`**:
   - **`Hold Architect's Hand`**
   - **`Jump`**
3. Setelah pemain memilih, tampil **Ending Screen Sequence** full-screen bergaya `HorrorUI` (konsisten dengan UI intro di `Level2Intro.cs` / `LobbyIntro.cs`):
   - Teks dibagi menjadi **beberapa screen per paragraf**.
   - Setiap pergantian/kemunculan paragraf memainkan **audio "tack"** (suara menyerupai klik keyboard).
   - Setelah paragraf terakhir selesai, kembali ke `Main_menu`.

---

## 3. Audit Technical Debt & Perbaikan Sistem Saat Ini

Dari pengecekan scene dan script eksisting, berikut komponen yang perlu diperbaiki sebelum/saat implementasi:

1. **Save & Load System (`SaveManager.cs`, `SaveData.cs`):**
   - Tambahkan penyimpanan `StoryPhase`, `completedIds` (pintu terbuka, item/note terambil, reward vending machine), dan `collectedNotes` ke `SaveData`.
   - Ubah `SaveManager.LoadRoutine()` dari `LoadSceneMode.Additive` menjadi `LoadSceneMode.Single` agar konsisten dengan `SceneController` dan `ElevatorInteractable`.
   - Sambungkan `SaveManager.Load()` ke `PlayerDeath` (respawn) dan tombol **Continue** di menu utama.
2. **Vending Machine (`VendingMachineInteractable.cs`):**
   - Ubah dari reward hardcoded `SodaCan` menjadi phase-based Save Point (konsumsi `Coin`, simpan game, dan beri `Key_Floor3` 1x saat fase `LobbyArrival`).
3. **Interactables Persistent (`LockedDoorInteractable.cs`, `ItemPickup.cs`, `NotePickup.cs`, `ChestInteractable.cs`):**
   - Matikan `GameEvents.SaveRequested?.Invoke()` di `LockedDoorInteractable` dan `ChestInteractable`.
   - Tambahkan `persistentId` yang dicek terhadap `GameProgressionManager` saat `Start()` agar pintu yang sudah terbuka tidak terkunci kembali dan item/note yang sudah diambil tidak respawn setelah load.
4. **Database Asset (`ItemDatabase.cs`, `NoteDatabase.cs`):**
   - Buat asset `ItemDatabase.asset` dan `NoteDatabase.asset` di `Assets/Resources/Data/` dengan standarisasi ID:
     - Mata uang save: `Coin`
     - Kunci progres: `Key_Floor3`, `Key_RestoBar`, `Key_Ballroom`
     - Notes: `Note_Lv3_01`, `Note_Lv3_02`, `Note_Lv4_01`, `Note_Lv4_02`, `Note_Lv5_Final`
5. **Setup Scene `Lobby.unity`:**
   - Pasang `LevelManager` (`PauseManager`, `HorrorInventoryUI`, `MusicPlayer`), `PlayerDeath`, trigger `CameraArea`, dan `NavMeshSurface`.
   - Pasang `VendingMachineInteractable` dan `LockedDoorInteractable` untuk pintu tangga (`Key_Floor3`), `Restaurant & Bar` (`Key_RestoBar`), serta `Ballroom` (`Key_Ballroom`).
   - Bersihkan komponen copy dari Level 1 pada `lift/Elevator/ElevatoPanel` (`requiredKeyId = Key_01`, `targetScene = Level_02`) dan hapus `LetterInteractable` di `lift/Elevator`.
6. **Build Settings (`EditorBuildSettings.asset`):**
   - Daftarkan `Assets/Scenes/RooftopNight.unity` ke `ProjectSettings/EditorBuildSettings.asset`.

---

## 4. Arsitektur Script Baru

- **`GameProgressionManager.cs`** (`DontDestroyOnLoad`):
  - Menyimpan `StoryPhase` (`Level1`, `Level2`, `LobbyArrival`, `Level3Floor`, `Level4RestoBar`, `Level5Ballroom`, `RooftopFinale`) dan `HashSet<string> completedIds`.
  - Sinkron dengan `SaveData` saat Save/Load.
- **`LobbyPhaseDirector.cs`** (di `Lobby.unity`):
  - Mengaktifkan/menonaktifkan konten per fase (`Phase_LobbyArrival`, `Phase_Level3`, `Phase_Level4`, `Phase_Level5`), musuh, serta trigger transisi fase.
- **`SafeZone.cs`**:
  - Trigger area di Lobby / Vending Machine yang memberitahu `EnemyAI` untuk menghentikan chase dan kembali patroli ketika player masuk Safe Zone.
- **`BallroomChaseController.cs` & `ScriptedCaptureTrigger.cs`**:
  - Mendengarkan penutupan `Note_Lv5_Final` untuk memunculkan **Deceiver** dan mengaktifkan trigger pelarian menuju cutscene drag ke `RooftopNight`.
- **`RooftopEndingController.cs` & `EndingScreenSequence.cs`** (di `RooftopNight.unity`):
  - Mengatur trigger jarak ke **Architect**, dialog pembuka, UI 2 pilihan `HorrorUI`, dan sequence layar epilog per paragraf dengan SFX "tack" sebelum kembali ke `Main_menu`.

---

## 5. Roadmap Implementasi (6 Tahap)

| Tahap | Ruang Lingkup | Hasil Utama |
| :--- | :--- | :--- |
| **Tahap 1** | Core Progression & Save System | `GameProgressionManager`, update `SaveData` & `SaveManager`, respawn `PlayerDeath`, `ItemDatabase.asset` & `NoteDatabase.asset` |
| **Tahap 2** | Interactables & Lobby Hub | Update `VendingMachineInteractable`, `LockedDoorInteractable`, `ItemPickup`, `NotePickup`, `SafeZone`; pasang `LevelManager`, `PlayerDeath`, `CameraArea`, Vending Machine & pintu terkunci di `Lobby.unity` |
| **Tahap 3** | Level 3 (1 Lantai Atas + Dweller) | Layout 1 lantai di atas Lobby, pintu tangga `Key_Floor3`, `NavMeshSurface`, patroli Dweller, notes, `Key_RestoBar`, `Coin` |
| **Tahap 4** | Level 4 (Resto & Bar) | Pintu `Key_RestoBar`, patroli Dweller lantai 1 + `SafeZone`, notes, `Key_Ballroom`, `Coin` |
| **Tahap 5** | Level 5 (Ballroom + Drag ke Rooftop) | Pintu `Key_Ballroom`, `Coin`, `Note_Lv5_Final`, `Deceiver` prefab & chase, `ScriptedCaptureTrigger` → `RooftopNight` |
| **Tahap 6** | Rooftop Finale | Daftarkan `RooftopNight.unity` ke Build Settings, setup `Architect`, UI 2 pilihan, `EndingScreenSequence` (SFX "tack") → `Main_menu` |
