# Ofis Seni İstemiyor

CSE 4213 Game Programming — Final Project  
**Track:** 2D Track · **Engine:** Unity 6.3 LTS (`6000.3.30f1`)

Bir bilgisayar mühendisliği son sınıf öğrencisinin (Deniz) staj bulma ve kurumsal ofiste hayatta kalma mücadelesini kuru mizah ve 16px pixel-art stiliyle anlatan 2D platformer ve sürprizli ofis mini oyunları koleksiyonu.

---

## Kontroller (Keyboard & Gamepad · Unity Input System)

| Eylem | Klavye | Gamepad |
|---|---|---|
| Hareket | `A / D` veya `← / →` | Sol Analog / D-Pad |
| Zıplama / Çift Zıplama (Kafeinli) | `Space` / `W` / `↑` | South (A / ×) |
| Tek Yönlü Platformdan İnme | `S + Space` | D-Pad Down + South |
| Etkileşim | `E` | West (X / □) |
| Mazeret Fırlatma | `F` veya `J` | East (B / ○) |
| Büyüteç Merceği | `Q` | Left Shoulder (LB / L1) |
| Çanta / Demirbaş Defteri | `Tab` veya `I` | North (Y / △) |
| Kahve Termosu iç | `C` (veya çantada tıkla) | — |
| Mini oyunda joker / ipucu | `H` | — |
| Duraklat / Ses / Son kontrol noktası / Bölümü baştan başla | `Esc` veya `P` | Start |
| Mini oyunda seç / onayla | Oklar, `E` / `Space` | D-Pad / Sol Analog, South veya West |
| Mini oyundan çık | `Esc` | East (B / ○) |
| Mini oyunda imleç ve tıklama | Fare | Sağ Analog + RT (sağ tık: LT) |

Yalnız Kadroya Geçiş Formu'nda ad yazmak için klavye gerekir. Diğer her şey gamepad ile de yapılır; sağ çubuk imleci gezdirir, sağ tetik tıklar.

---

## CSE 4213 — 2D Track Rubrik Eşleştirmesi

| Kriter | Puan | Uygulama ve Dosya Konumu |
|---|---|---|
| **NPC & Enemy AI** | 25 | **3 farklı 5-durumlu FSM NPC:**<br>1. `Toplantı Daveti` (`Assets/Scripts/AI/MeetingInviteAI.cs` — `Davet`): `Patrol` → `Alert` → `Chase` → `Attack` → `Flee`.<br>2. `Bir Dakikan Var Mı?` (`Assets/Scripts/AI/CorridorAmbusherAI.cs` — `Ambusher`): `Patrol` → `Investigate` → `Chase` → `Attack` → `Retreat`.<br>3. `Acil Mail Drone` (`Assets/Scripts/AI/CorporateDrone2D.cs`, Gün 3 cephe): `Patrol` → `Alert` → `Chase` (A\*) → `Attack` → `Retreat`.<br>• **Görüş konisi:** Dönen güvenlik kamerası (`Assets/Scripts/AI/SecurityCamera2D.cs`): tarama konisi + `Physics2D.Raycast` görüş hattı, mazeretle kör olur, ataşla kısa devre.<br>• **Algılama:** Menzil + `Physics2D.Raycast` görüş hattı (`Assets/Scripts/AI/NpcPerception2D.cs`, `Ground` katmanı engeller).<br>• **Yol Bulma:** 2D ızgara **A\*** algoritması (`Assets/Scripts/AI/GridAStar2D.cs`, 8-yönlü / 4-yönlü, köşe kesme engelli, Scene View gizmo görselleştirmeli).<br>• **ScriptableObject & Inspector:** `Assets/Scripts/AI/NpcBehaviorConfig.cs` (`Resources/Data/MeetingInviteConfig.asset`, `CorridorNpcConfig.asset`, `DroneNpcConfig.asset`); `maxChaseDistanceFromHome` bölge sınırı ile Davet ve drone, oyuncu bölgeden uzaklaşınca takibi bırakıp devriyesine döner.<br>• **Güvenli doğuş:** Kontrol noktasında doğunca 2.2 sn kamera ve drone kilitlenmez; kameralar taramaya, drone'lar evine sıfırlanır (`Player.Respawn`). |
| **Player Control & Game Feel** | 15 | **Unity New Input System (`com.unity.inputsystem`)**: `Assets/Scripts/Core/GameInput.cs` (klavye + gamepad).<br>Coyote time, jump buffering, değişken zıplama yüksekliği, ivme eğrileri, ekran sarsıntısı, koşu/iniş tozları ve squash-and-stretch. Parametreler `Resources/Data/PlayerConfig.asset` ScriptableObject'inde. |
| **Core Loop & Game State** | 10 | Merkezi `GameStateManager` (`Assets/Scripts/Core/GameStateManager.cs`: `MainMenu`, `Playing`, `Paused`, `Dialogue`, `MiniGame`, `GameOver`, `Victory`). Başlık ekranı, duraklatma, kontrol noktasından yeniden başlatma, ölüm/tekrar deneme ve 4 farklı son. |
| **Level Design (Tilemap)** | 10 | 6 bölüm (`Oda`, `Kariyer Portalı`, `Gün 1 Plaza`, `Gün 2 Bodrum Arşiv`, `Gün 3 Yönetim Katı`, `Son Gün Sayım Gecesi`). Her bölüm `Level.Build()` içinde gerçek Unity **`Grid` + `Tilemap` + `TilemapCollider2D` + `CompositeCollider2D`** ile kurulur. |
| **2D Physics & Interaction** | 8 | `Rigidbody2D` (Continuous + Interpolate), `BoxCollider2D`, `CompositeCollider2D`, `PlatformEffector2D`, `Trigger` bölgeleri ve özel katmanlar (`Ground`, `OneWay`, `Player`, `NPC`). Etkileşimli nesneler: kapılar, yürüyen merdivenler, asansör/sepet, toplanabilir eşyalar, itilen sandalye, mazeret füzesi. |
| **UI & HUD** | 8 | **Event tabanlı HUD** (`Assets/Scripts/Core/GameEvents.cs` + `UI.cs`): HUD yalnızca değer değiştiğinde event ile güncellenir (kare başı metin tahsisi yok). Klavye/fare/gamepad uyumlu menüler ve okunur koyu zemin plakaları. |
| **Visuals & Animation** | 7 | Gerçek **`Animator` + `AnimatorController`** (`Resources/Anim/Deniz.controller` — `Idle`, `Run`, `Jump`, `Fall`, `Hurt` durumları ve `Speed/Grounded/Vy/Hurt` geçişleri). Tutarlı 16px pixel-art stili, ortam atmosferi (`Ambience.cs`), UI/dünya parçacık efektleri (`MiniFX.cs`, `Puff`). |
| **Audio** | 5 | Bölgeye göre dinamik müzik (`MusicZone`) ve tüm eylemler için özel ses efektleri (`Sfx.cs`). Duraklatma menüsünde kalıcı Müzik ve Efekt ses düzeyi ayarı (`UI/PauseAndControlsUI.cs`). |
| **Code Architecture** | 7 | Klasörlere ayrılmış tek amaçlı dosyalar: `Scripts/Core/` (oyun akışı, olaylar, giriş), `Scripts/AI/` (FSM NPC'ler, A\*, algılama), `Scripts/Levels/` (her gün ayrı dosya), `Scripts/World/` (dünya nesneleri), `Scripts/MiniGames/` (her mini oyun ayrı dosya), `Scripts/UI/`, `Scripts/Player/`; `ScriptableObject` veri varlıkları (`Resources/Data/`), `GameEvents` olay veri yolu ve `IHit` arayüzü. |
| **Build, Stability & Performance** | 5 | Standalone Windows 64-bit build (`Build/OfisSeniIstemiyor.exe`), 0 Console hatası, otomatik `-shots` ve `-shots2` uçtan uca test doğrulaması. |

---

## Etkileşimli & Sürprizli Mini Oyunlar
- **Kariyer Portalı · İK İnceliyor (15 sn hayatta kalma):** CV yüklendikten sonra inceleme alanında 15 saniye kal. Anne Balonu iter, mesaj yağdırır, arar (`F` ile 6 sn susar); sağ kapının üstünden dönüşümlü yükseklikte ret zarfları uçar (yüksek zarf rafa çıkanı, alçak zarf yerde duranı vurur). Alandan itilirsen sayım durur ve +3 sn eklenir; ölürsen sayım baştan. Süre bitince kapı açılır.
- **İmza Talep Formu:** Tek sayfa, 6 satır: maaş kaydırıcısı, vesikalık, 28 soruluk havuzdan farklı türde 2 değişen soru, kaçan onay kutusu ve imza. Herhangi bir yanlışta ceza gelir, form yeni revizyonla iki yeni soruyla döner.
- **Kâğıt Top (Sapan):** Tekerlek takıp kaçan çöp kutusuna ret mektuplarını atma.
- **Sulama:** Gıdıklanıp kaçan utangaç bitkiyi su damlalarıyla canlandırma.
- **Muhasebe · Fiş Ayıklama:** Ofis giderini onayla, yönetici masrafını reddet; kâğıda değil kaleme bak.
- **Mikrodalga (Dolma):** 4 farklı boy dolmayı tabağı çevirerek patlatmadan ılık yapma.
- **Resepsiyon · Gizli Kart Çekme:** Görevli telefondayken kartı çek, başını çevirince bırak.
- **Otomat:** Zamanlama oyunu (ya da 2 ataşla teli bük).
- **Sigorta, Vana, Kilit, Dosya Yığını, Öğütülmüş Sözleşme, Vinç, Asansör Konuşması:** Fiziksel refleks ve bulmaca mini oyunları.
- **Genel Müdür'ün Takvimi:** 9 hamlelik kaydırmalı bulmaca; ipucu düğmesi anlık tahtadan BFS ile sonraki doğru hamleyi gösterir.
- **İK Damga Bandı:** Konveyörden akan kartları damgalarken Deniz'in portresinin yavaşça ofis sandalyesine dönüşmesi.
- **Sayım Gecesi — Anı Odaklama:** Hareketli hatıra objesini mercekle netleştirerek eski çalışanların anısını açığa çıkarma.
- **Kadroya Geçiş Formu — Sallanan Demirbaş Mührü:** Adın `DMB-0112`'ye dönüşmesi, kamerada sandalye çıkması ve sallanan mühür. Demirbaş Defteri 8/8 ise Sayım Gecesi'nde sayım beklemeden merdiven başındaki masa açılır; formda büyüteçle `Madde 0`: şirketi ifşa et ve reddet (gizli son).
- **Demirbaş Defteri, Jokerler ve Ataş:** Büyüteçle okunan 8 eşya etiketi deftere işlenir; kilitli dolaplardan Mini Oyun Jokeri ve Kahve Termosu çıkar; ataş kilit, yazıcı, vinç, kamera kutusu ve takvim ipucunda kullanılır.

---

## Üçüncü Parti Varlıklar (Credits)
- **Font:** [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans) (SIL Open Font License 1.1) — `Assets/Resources/Fonts/PixelifySans.ttf`.
- **Tüm piksel görseller ve sentezlenmiş ses efektleri/müzikler:** Proje için özel olarak üretilmiştir.
