<p align="center">
  <img src="docs/screenshots/Windy Hills Pixel Logo.png" alt="Windy Hills" width="600">
</p>

🎮 **Windy Hills**, Unity 6 (2D URP) ile geliştirilmiş, **Deep Q-Network (Double DQN)** tabanlı öğrenen bir boss'a karşı mücadele edilen 2D aksiyon-platformer oyunudur.
- 🕹️ Oyun itch.io linki: [Windy Hills](https://aerofocus-studio.itch.io/windy-hills)
- 🎬 Youtube oynanış videosu: [Gameplay Trailer](https://youtu.be/g2SWjwHM-j0)
---

## ✨ Özellikler

- 🏃 **Akıcı 2D Platformer Mekaniği**
  - ⚡ Coyote time, jump buffer, baş köşe düzeltmesi (corner correction) ve sürtünmesiz fizik ile pürüzsüz hareket.
  - ⚔️ Mouse yönüne göre 360° nişan alan yakın dövüş slash saldırısı ve görsel efektleri.
  - 💥 Hasar alma flash & invulnerability (i-frame) görsel geri bildirimi.
- 🎨 **Piksel-Art Görseller & Tilemap**
  - 🚶 Karakter `Idle` / `Walk` sprite animasyonları.
  - 🧱 16 parçalı `WindyHillsRuleTile` ile otomatik köşe/kenar birleştiren 2D Tilemap arenası, arka plan katmanı ve alttan geçilebilen tek yönlü (`PlatformEffector2D`) platformlar.
- 🧠 **Double DQN Tabanlı Öğrenen Boss AI**
  - 👁️ 15 boyutlu gözlem uzayı (işaretli mesafe, hızlar, can oranları, saldırı cooldown durumları, oyuncu saldırı durumu ve arena duvar konumu).
  - 🎯 Cooldown action masking, episode bazlı epsilon azaltma ve gradyan kırpması (gradient clipping).
  - 👹 Boss saldırıları: **Projectile** 🔮, **Ground Slam** 💢 (zemin uyarı + şok dalgası VFX) ve **Dash Attack** 💨 (yön göstergesi telegraph).
- 🚀 **Hızlandırılmış Paralel Eğitim Sistemi**
  - 🏟️ Aynı anda **1–64 paralel arena** ve **1x–50x** zaman ölçeği ile tek ortak DQN ağı üzerinde hızlı eğitim.
  - 🤖 İnsan benzeri otomatik sparring botu, **rendersiz eğitim modu (`F2`)** ve yerel model/log kaydı.
- 🎵 **Müzik Sistemi**
  - 🎧 `AudioManager` üzerinden DSP hassasiyetinde giriş (`ArenaMusic_Intro`) + dikişsiz tam-enstrüman döngüsü (`ArenaMusic_Loop`).

---

## ⌨️ Kontroller

| Tuş / Girdi | Aksiyon |
| :--- | :--- |
| ⬅️➡️ `A` / `D` veya `←` / `→` | Hareket |
| ⬆️ `Space` / `W` / `↑` | Zıplama |
| 🖱️ `Sol Tık` veya `Enter` | Mouse yönüne Slash saldırısı |
| ⏸️ `ESC` | Duraklatma / Ana Menü |
| ⏩ `F1` | Hızlı Paralel Eğitimi Aç / Kapat |
| 🙈 `F2` | Rendersiz (Headless) Eğitim Aç / Kapat |
| 🎚️ `[` / `]` | Eğitim Hızını Azalt / Artır |

---

## 🎯 Oyun Modları (Ana Menü)

- 🎓 **Eğitimli Başla (`Pretrained`):** Yerelde kayıtlı `EnemyDQNModel.json` dosyasını `epsilon = 0` (saf çıkarım) modunda yükler.
- 🌱 **Eğitimsiz Başla (`Untrained`):** Sıfır ağırlıklarla boss'a karşı oynayarak canlı eğitim başlatır.
- ⚡ **Hızlı Paralel Eğitim (`FastParallelTraining`):** Menüden seçilen hız ve paralel arena sayısıyla otomatik sparring botuna karşı boss'u hızla eğitir ve modeli kaydeder.

---

## 🛠️ Kurulum ve Çalıştırma

1. 📋 **Gereksinimler:**
   - 🧩 **Unity Editor:** `6000.3.25f1` (Unity 6)
   - 🔧 .NET SDK (isteğe bağlı, `Tests.Core` birim testleri için)
2. 📥 Depoyu klonlayın:
   ```bash
   git clone <repo-url>
   cd Windy-Hills
   ```
3. 🚪 Projeyi **Unity Hub** üzerinden açın.
4. ▶️ Başlangıç sahnesi olarak `Assets/_Project/Scenes/MainMenu.unity` sahnesini açın ve **Play** butonuna basın.

---

## 📁 Proje Yapısı

```text
Windy-Hills/
├── Assets/
│   ├── _Project/
│   │   ├── Animations/        # Idle, Walk klipleri ve Player Animator Controller
│   │   ├── Art/               # Karakter sprite sheet'leri ve 16x16 tileset
│   │   ├── Audio/             # ArenaMusic_Intro.wav ve ArenaMusic_Loop.wav
│   │   ├── Prefabs/Gameplay/  # Player, Enemy, Bullet prefab'ları
│   │   ├── Scenes/            # MainMenu.unity ve Arena.unity
│   │   ├── Scripts/           # UI, Audio, Tilemap populator ve Editor araçları
│   │   └── Tiles/             # WindyHillsRuleTile.asset
│   └── Scripts/
│       ├── AI/                # EnemyAIState, EnemyAIAction, EnemyAIReward, Environment
│       ├── Core/              # CombatManager, EpisodeManager, DamageFlash
│       ├── DQN/               # QNetwork, DQNAgent, ReplayBuffer, EnemyDQNTrainer, FastBossTrainer
│       ├── Enemy/             # EnemyController, Movement, Sensor, AttackController & VFX
│       └── Player/            # PlayerController, PlayerCombat, PlayerHealth, SlashVFX
├── TrainingData/
│   ├── Models/                # EnemyDQNModel.json (eğitilmiş DQN ağırlıkları)
│   └── Logs/                  # TrainingLog.csv (episode bazlı ödül & epsilon kayıtları)
└── Tests.Core/                # Çekirdek sözleşme testleri
```

---

## 📊 Eğitim Verileri

- 💾 Eğitilen model ağırlıkları otomatik olarak `TrainingData/Models/EnemyDQNModel.json` dosyasına kaydedilir (her 25 episode'da bir, eğitim durdurulduğunda ve çıkışta).
- 📈 Episode istatistikleri `TrainingData/Logs/TrainingLog.csv` dosyasında tutulur.

---

## 📸 Ekran Görüntüleri

### 🏠 Ana Menü
![Windy Hills Main Menu](docs/screenshots/MainMenu.jpeg)

### 🏟️ Arena & Boss Fight
![Windy Hills Arena](docs/screenshots/Arena.png)
---

## 👥 Geliştiriciler

- 🧠 [Mustafa Yusuf Daşdemir](https://github.com/m-YUSUF-d) — Boss AI & Deep Q-Network (DQN)
- ⚙️ [Enes Tanrıverdi](https://github.com/enestanriverdi) — Oynanış, Fizik & Sistem Mimarisi
- 🎨 [Muhammet Erdem Aycin](https://github.com/Erdemaycinn) — Sanat, Animasyon, Tilemap & Ses
