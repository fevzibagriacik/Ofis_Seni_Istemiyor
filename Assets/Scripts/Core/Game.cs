using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Oyun akisi ve durum: baslik, prolog, gunler, olum/yeniden dogma, hedef satiri.
// Sahnedeki tek bilesen budur; geri kalan her sey koddan kurulur.

public partial class Game : MonoBehaviour
{
    public static Game I;
    public static bool auto;          // -shots: otomatik test, ekran goruntusu alir
    static bool shots2;               // -shots2: v7 testi (Gun 2, Gun 3, son gun, sonlar)
    public int deaths, signs, kahve, invites, ammo, calendarLeft = 14, atasTotal, atasMaxTotal;
    public bool readContract, showStats;
    public bool su, cikolata, form, formAsked, kart;   // Gun 1 esyalari (kart: ziyaretci karti)
    public bool cay, kupon;                            // v5: tavsan kani cay (resepsiyona), Kidemli'nin kahve kuponu
    public bool koli, sadikHome, dolmaDone;           // v6: ret mektubu kolisi (baslangicta elde), Sadik Kidemli'de, dolma isindi
    public float cayLevel, cayHeat; public int cayKind;   // v6: tasinan cay: doluluk 0-1, sicaklik 0-1, tur (0 acik, 1 tavsan kani, 2 katran)
    public bool formEvents;                           // yanlis form cevaplarinin sonuclari suruyor
    public FormState fs = new FormState();            // imza formu: kapatilinca kalinan yer korunur
    public const int MaxAmmo = 5;                     // mazeret cebi: fazlasi birikmez
    public int locked;
    public Level level;

    // Mazeret ekle (cep sinirli). Eklenen miktari dondurur.
    public int AddAmmo(int n)
    {
        int before = ammo;
        ammo = Mathf.Min(MaxAmmo, ammo + n);
        return ammo - before;
    }

    // ---------- v6 hedef satiri: ana hedef + oyuncunun takildigi engeller ----------
    // Engel, oyuncu ona takilinca eklenir (cozum soylenmez). En son eklenen cozulmemis engel gosterilir; yoksa ana hedef.
    class Need { public string key; public Func<string> text; public Func<bool> solved; }
    readonly List<Need> needs = new List<Need>();
    public string mainGoal = "";
    string shownGoal;

    public void AddNeed(string key, Func<string> text, Func<bool> solved)
    {
        if (needs.Exists(n => n.key == key) || solved()) return;
        needs.Add(new Need { key = key, text = text, solved = solved });
        Debug.Log("OFIS hedef engel: " + key + " -> " + text());
    }

    public string CurrentGoal()
    {
        needs.RemoveAll(n => n.solved());
        return needs.Count > 0 ? needs[needs.Count - 1].text() : mainGoal;
    }

    void Update()
    {
        JokerTick();
        if (level == null || !showStats || level.done || !(level.name.StartsWith("Gun") || level.name == "Final")) return;
        string gl = CurrentGoal();
        if (gl != shownGoal) { shownGoal = gl; UI.I.Goal(gl, true); }
    }

    public Vector2 checkpoint;
    string shotDir;
    int shotN;

    static readonly string[] deathTitles = {
        "Başvurunuz olumsuz sonuçlandı",
        "Sizi havuzda tutacağız",
        "Pozisyon doldu (yine)",
        "İlginiz için teşekkürler",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null && FindObjectOfType<Game>() == null) new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        Application.targetFrameRate = 60;
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-shots") auto = true;
            if (args[i] == "-shots2") { auto = true; shots2 = true; }
            if (args[i] == "-shotdir" && i + 1 < args.Length) shotDir = args[i + 1];
        }
        Art.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Art.titleFont = Resources.Load<Font>("Fonts/PixelifySans");
        if (Art.titleFont == null) Art.titleFont = Art.font;
        Physics2D.gravity = new Vector2(0, -9.81f);
        Sfx.Create();
        View.Create();
        UI.Create();
    }

    IEnumerator Start()
    {
        if (auto) { yield return shots2 ? Shots2() : Shots(); yield break; }
        while (true) yield return Run();
    }

    IEnumerator Run()
    {
        deaths = signs = kahve = invites = atasTotal = atasMaxTotal = 0; showStats = false;
        su = cikolata = form = formAsked = kart = formEvents = false;
        cay = kupon = false;
        koli = sadikHome = dolmaDone = false;
        fs = new FormState();
        ResetStory();
        int pick = 0;
        yield return UI.I.Title(d => pick = d);
        if (pick >= 2) { yield return FromDay(pick); yield break; }
        yield return Oda();
        yield return Portal();
        bool ok = false;
        UI.I.Hud("", "");
        showStats = false;
        Unload();
        yield return UI.I.Contract(r => ok = r);
        if (!ok) { yield return SecretEnd(); yield break; }
        if (readContract) UI.I.Toast("Madde 0'ı gördün. Nadir stajyer.", 4f, UI.Green);
        yield return Gun1();
        yield return DayEnd(1);
        yield return Story(2);
    }

    // ---------- bolumler ----------
    IEnumerator Oda()
    {
        yield return Enter(Levels.Oda(), "Laptopa git, E'ye bas.", "muzik_oda");
        yield return Lock(UI.I.Talk(
            "Anlatıcı|Bu Deniz. Son sınıf. Eksik tek şey: staj.",
            "Anlatıcı|14 gün kaldı. 0 teklif. 37 sekme.",
            "Deniz|Bugün bulacağım. Hissediyorum."));
        StartCoroutine(Later(3f, () => { if (level != null && level.name == "Oda" && !level.done) UI.I.Mom("Staj buldun mu?"); }));
        while (!level.done) yield return null;
        yield return new WaitForSeconds(.3f);
    }

    IEnumerator Portal()
    {
        yield return Enter(Levels.Portal(), "Şifre parçalarını topla (0/4)", "muzik_portal");
        yield return Lock(UI.I.Talk(
            "Deniz|Portalın İÇİNE mi çekildim?",
            "Portal|Hoş geldin! Önce güçlü bir şifre. Parçaları topla."));
        while (!level.done) yield return null;
        yield return new WaitForSeconds(.3f);
    }

    IEnumerator Gun1()
    {
        UI.I.Hud("", "");
        Sfx.Music("muzik_lobi");
        yield return UI.I.Card("GÜN 1", "Hedef: Ekip Lideri'nin imzası.", "Başla: Space");
        koli = true;
        yield return Enter(Levels.Gun1(), "3. kattaki Ekip Lideri'nden imza al.", "muzik_lobi");
        AddNeed("koli", () => "Elindeki koliden kurtul.", () => !koli);
        StartCoroutine(MomNag());
        yield return Lock(UI.I.Talk(
            "Kıdemli|Hoş geldin! Ben de stajyerim.",
            "Deniz|Ne zamandır?",
            "Kıdemli|Üç yıl. Bir tavsiye ister misin?",
            "Deniz|Lütfen.",
            "Kıdemli|Hayır. Ben de kendim buldum."));
        while (!level.done) yield return null;
        yield return new WaitForSeconds(.4f);
    }

    // v6: Annem dolmayi sorar (sefer tasi cantada). Isitilana kadar ara ara mesaj; sonra susar.
    static readonly string[] Nag = {
        "Dolmanı ısıttın mı?",
        "Soğuk yeme. Midene oturur.",
        "Mikrodalga yok mu orada? Sor birine.",
        "Kırk dolma koydum. Saydım.",
        "Ben de şimdi ılık ılık yiyorum.",
    };

    IEnumerator MomNag()
    {
        var L = level;
        int i = 0;
        float t = auto ? 6f : 24f;
        while (level == L && L != null && !dolmaDone && !L.done)
        {
            if (locked == 0 && !UI.PauseBlock) t -= Time.deltaTime;
            if (t <= 0)
            {
                t = auto ? 999f : 38f;
                UI.I.Mom(Nag[i++ % Nag.Length], 4f);
                Debug.Log("OFIS annem dolma: " + Nag[(i - 1) % Nag.Length]);
            }
            yield return null;
        }
    }

    IEnumerator DayEnd(int day)
    {
        UI.I.Hud("", "");
        CountAtas();
        Sfx.Music("");
        Sfx.Play("jingle_gunsonu", .7f);
        yield return UI.I.Card($"GÜN {day} BİTTİ",
            $"İmza {signs}/3     Ret {deaths}\nAtaş {atasTotal}/{atasMaxTotal}     Toplantı {invites}\nKahve {kahve}",
            "Devam: Space", null, 1.2f);
        Unload();
    }

    IEnumerator SecretEnd()
    {
        Sfx.Play("jingle_gunsonu", .7f);
        int found = RecordEnding(0);
        yield return UI.I.Card("SON: ERKEN UYKU",
            $"Deniz sözleşmeyi reddetti.\nStaj yok. Ama ilk kez 8 saat uyudu.\n\nBulunan sonlar: {found}/4",
            "Başlığa dön: Space", new Color(.1f, .32f, .2f), 1.5f);
    }

    // ---------- yardimcilar ----------
    IEnumerator Enter(Level L, string goal, string music)
    {
        yield return UI.I.Fade(1, .3f);
        CountAtas();
        Unload();
        level = L;
        Ambience.Decorate(L);
        checkpoint = L.spawn;
        ammo = 3;
        var p = Player.Spawn(L.spawn, L.R);
        View.I.target = p.transform;
        View.I.bounds = L.Bounds;
        View.I.Snap();
        showStats = true;
        needs.Clear(); mainGoal = goal; shownGoal = goal;
        UI.I.Hud(L.area, goal);
        GameStateManager.SetState(GameState.Playing);
        Sfx.Music(music);
        yield return null;
        yield return UI.I.Fade(0, .45f);
    }

    void CountAtas()
    {
        if (level == null) return;
        atasTotal += level.atasGot; atasMaxTotal += level.atasMax;
        level.atasGot = level.atasMax = 0;
    }

    void Unload()
    {
        if (level != null) Destroy(level.root);
        level = null;
        View.I.target = null;
    }

    public IEnumerator Lock(IEnumerator e)
    {
        locked++;
        try { yield return e; }
        finally { locked = Mathf.Max(0, locked - 1); UI.I.HideDlg(); }
    }

    IEnumerator Later(float t, Action a) { yield return new WaitForSeconds(t); a(); }

    public void Kill(string reason, string title = null)
    {
        var p = Player.I;
        if (!p || p.dead) return;
        if (level != null && level.done) return;   // bolum bitti (imza/gun sonu kartlari): artik olum yok
        Debug.Log("OFIS olum: " + (title ?? "?") + " | " + reason);
        StartCoroutine(Die(reason, title ?? deathTitles[UnityEngine.Random.Range(0, deathTitles.Length)]));
    }

    // Durdurma menusu: bolumun en basina don, kontrol noktasi bolum baslangici olur (olumdeki sahne sifirlamalari da yapilir).
    public void RestartLevelFromStart()
    {
        var p = Player.I;
        if (!p || level == null) return;
        checkpoint = level.spawn;
        p.Respawn(level.spawn);
        foreach (var l in level.root.GetComponentsInChildren<Lamp>()) l.ResetLamp();
        foreach (var f in level.root.GetComponentsInChildren<Flyer>()) Destroy(f.gameObject);
        level.onRespawn?.Invoke();
        Davet.graceUntil = Mathf.Max(Davet.graceUntil, Time.time + 1.5f);
        Debug.Log($"OFIS bolum bastan: {level.name} dogus={level.spawn}");
    }

    IEnumerator Die(string reason, string title)
    {
        var p = Player.I;
        deaths++;
        locked++;
        GameStateManager.SetState(GameState.GameOver);
        yield return p.DieAnim();
        yield return UI.I.Card(title, reason, "Tekrar dene: Space", new Color(.42f, .12f, .14f), .6f);
        p.Respawn(checkpoint);
        foreach (var l in level.root.GetComponentsInChildren<Lamp>()) l.ResetLamp();
        foreach (var f in level.root.GetComponentsInChildren<Flyer>()) Destroy(f.gameObject);
        level.onRespawn?.Invoke();
        Davet.graceUntil = Mathf.Max(Davet.graceUntil, Time.time + 1.5f);   // dogar dogmaz toplantiya cagrilma
        locked = Mathf.Max(0, locked - 1);
        GameStateManager.SetState(GameState.Playing);
    }
}
