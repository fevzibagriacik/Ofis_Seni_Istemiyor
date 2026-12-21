using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// v8 son gun: SAYIM GECESI. Cuma 18:00, Gun 1 lobisi gece. Demirbas defterinde 8 kayit (numara, ad, gorev, huy).
// Zorunlu 5 esya (Gun 1'de bag kurulanlar): yuzlesme karti, 3 sikli "bu kimdi?". Yanlis sik yalniz soner, ceza yok.
// Istege bagli 3 esya (cop kutusu, otomat, turnike): kart acilmaz, dogrudan animsar.
// Dogru: SAYILDI + esyanin eski sahibi ve hatirasi yukselir.
// 5/5 olunca son satir: "0112 · Deniz · merdiven basi" -> Kidemli ile vedalasma, bos sandalyede Kadroya Gecis Formu.
public static partial class Levels
{
    public class SEnt { public string no, name, job, obj, quirk, said, ani; public bool core => ani != null; }   // obj: donustugu esya (Demirbas Defteri)
    public static readonly SEnt[] Ledger = {
        new SEnt { no = "0031", obj = "Sandalye", name = "Sadık K.",  job = "Satış · 2023",      ani = "ani_kravat", quirk = "Belden destek verirdi. Hep birinin yanında.", said = "Sadık|(Gıcırt.) ...Yoruldun mu, dostum?" },
        new SEnt { no = "0044", obj = "Kahve makinesi", name = "Hüsnü B.",  job = "Muhasebe · 1998",   ani = "ani_gozluk", quirk = "Her şeyi sayardı. Günde bir.",               said = "Kahve makinesi|(Hüsnü B.) 1998'den beri herkesin hakkını saydım. İlk kez biri beni saydı." },
        new SEnt { no = "0057", obj = "Resepsiyon bitkisi", name = "Fikret T.", job = "Resepsiyon · 2017", ani = "ani_fincan", quirk = "Masadan hiç kalkmazdı. Yine de neşeliydi.",  said = "Fikret|(Fikret T.) Dokuz yıl aynı masada. En azından güneş görüyorum." },
        new SEnt { no = "0066", obj = "Otomat", name = "Oğuz V.",   job = "Satın alma · 2019", quirk = "Parayı alır, malı vermezdi.",                said = "Otomat|(Oğuz V.) Paranı aldım. Hâlâ bende. Başka bir şeyim kalmadı ki." },
        new SEnt { no = "0071", obj = "Yazıcı", name = "Nevin Ö.",  job = "Sekreter · 2012",   ani = "ani_klips",  quirk = "Kâğıt sıkıştırır, küserdi.",                 said = "Yazıcı|(Nevin Ö.) Küs değilim. Sadece biri yanıma gelsin diye sıkışıyordum." },
        new SEnt { no = "0083", obj = "Çöp kutusu", name = "Selin A.",  job = "Arşiv · 2021",      quirk = "Her şeyi içine atardı. Sonra kaçardı.",      said = "Çöp kutusu|(Selin A.) Her şeyi içime attım. Sonunda beni bir köşeye attılar." },
        new SEnt { no = "0099", obj = "Turnike", name = "Kerem D.",  job = "Güvenlik · 2015",   quirk = "Kimseyi geçirmezdi. \"Bip.\"",               said = "Turnike|(Kerem D.) Bip. Seni de geçirmeyecektim. Keşke geçirmeseydim." },
        new SEnt { no = "0102", obj = "Mutfak bitkisi", name = "Burak Y.",  job = "Stajyer · 2025",    ani = "ani_rozet",  quirk = "Geçen yılın stajyeri. Çok çalıştı, kurudu.", said = "Bitki|(Burak Y.) Beni suladın, Deniz. Teşekkürler." },
    };

    public static readonly string[] WrongLines = {
        "Kayıt uyuşmadı. Excel'e göre bu bir masa.",
        "Yanlış. Bu demirbaş seni tanımadı.",
        "Uyuşmadı. Muhasebe şu an bir yerde ağlıyor.",
        "Hayır. O kayıt geçen yıl emekli oldu. Hâlâ burada ama.",
    };

    public class SayimState
    {
        public bool[] counted = new bool[8];
        public int strikes;      // yalniz kayit icin; ceza yok
        public bool revealed, farewell;
        public readonly List<GameObject> marks = new List<GameObject>();
    }
    public static SayimState sayim;
    public static SpriteRenderer deniChair;
    const float DenizX = 8.1f;   // merdiven basi: Deniz'in yeri (0112)

    // Canta: defter (sayilanlar isaretli)
    public static string DefterText()
    {
        var sb = new System.Text.StringBuilder("DEMİRBAŞ DEFTERİ · SAYIM\n\n");
        for (int i = 0; i < Ledger.Length; i++)
        {
            var e = Ledger[i];
            bool c = sayim != null && sayim.counted[i];
            sb.Append($"{e.no} · {e.name} · {e.job}{(c ? "   [SAYILDI]" : "")}\n      \"{e.quirk}\"\n");
        }
        sb.Append(sayim != null && sayim.revealed ? "0112 · Deniz · Stajyer · 2026   → Yer: Lobi, merdiven başı" : "0112 · ██████ (son satır, katlanmış)");
        return sb.ToString();
    }

    public static Level Sayim(bool keep = false)
    {
        var g = Game.I;
        if (!keep || sayim == null) sayim = new SayimState();
        sayim.marks.Clear(); sayim.strikes = 0;
        g.defter = true;
        var L = new Level("Final", "Son gün · Sayım Gecesi", 40, 16);
        L.rail = true;
        L.Fill(0, 39, 0, 1, '#');
        L.Fill(17, 39, 8, 8, '=');
        L.Build();
        L.Sky("bg_atriyum_gok");
        L.Layer("bg_sehir", new Vector2(-20, 0), new Vector2(120, 7.5f), new Vector2(.6f, .5f), -90);
        L.Layer("bg_cam", new Vector2(-5, 0), new Vector2(80, 30), new Vector2(.15f, .1f), -80, .9f);
        // gece: oyuncunun etrafinda isik, gerisi karanlik
        NightLight.Add(L.R);
        deniChair = null;
        var moon = Art.Put("px", new Vector2(20, -2), -85, L.R);
        moon.transform.localScale = new Vector3(48 * 16, 22 * 16, 1);
        moon.color = new Color(.05f, .06f, .2f, .5f);
        L.spawn = new Vector2(1.6f, 2);
        L.Flag(.9f, 2);

        // ---------- zemin: pano, cop kutusu, Kidemli + Sadik, resepsiyon + Fikret, otomat, turnike ----------
        var pano = L.Deco("pano", 4.2f, 3.1f, -2);
        var pst = new int[1];
        string[][] notes = {
            new[] { "Not|BU GECE SAYIM. Kadrolu personel yerinde dursun. Stajyerler dokunmasın." },
            new[] { "Not|Sayım sırasında kahve makinesine \"Kaçıncı?\" diye sormayın. Alınıyor." },
            new[] { "Not|Geçen sayımda bir sandalye fazla çıktı. Sahibi aranıyor. Sandalye değil, sahibi." },
        };
        Interact.Add(pano.gameObject, "Oku", () => Seq(pst, 0, notes, "Not|Yeni not yok. Pano da sayılıyor."), 1.5f).radius = 1.9f;
        var objs = new List<(int entry, SpriteRenderer sr, string what)>();
        objs.Add((5, L.Deco("cop_kutusu", 2.9f, 2, 3), "Çöp kutusu"));
        var kid = L.Npc("kidemli_idle", 5.3f, 2, null, null, false);
        objs.Add((0, L.Deco("sandalye", 6.4f, 2, 4), "Sandalye"));   // adi yazma: kartta cevabi ele verir
        L.Deco("merdiven", 9, 1.9f, 3);
        L.Deco("resepsiyon", 13.5f, 2, 1);
        objs.Add((2, L.Deco("fikret", 12.25f, 3.1f, 2), "Resepsiyon bitkisi"));
        objs.Add((3, L.Deco("otomat", 17.6f, 2, 2), "Otomat"));
        objs.Add((6, L.Deco("turnike", 20.6f, 2, 4), "Turnike"));
        // ---------- 2. kat: kahve makinesi, yazici, bitki ----------
        objs.Add((1, L.Deco("kahve", 22.9f, 9, 4), "Kahve makinesi"));
        L.Deco("masa_kucuk", 26.2f, 9, 2);
        objs.Add((4, L.Deco("yazici", 26.2f, 9.75f, 3), "Yazıcı"));
        objs.Add((7, L.Deco("bitki", 30.4f, 9, 3), "Suladığın bitki"));
        var esc = Escalator(L, new Vector2(9, 2), false, null);

        var kst = new int[1];
        string[][] kl = {
            new[] { "Kıdemli|Gece mi? Ben hep buradayım. Sadık da.", "Deniz|Sayım varmış.", "Kıdemli|Her Cuma. Kadrolular yerinde durur. Ben stajyerim, gezebilirim." },
            new[] { "Kıdemli|Sayımda hep bir şey eksik çıkar. Geçen sefer Murat'tı." },
        };
        Interact.Add(kid.gameObject, "Konuş", () => sayim.counted[0]
            ? UI.I.Talk("Kıdemli|Sadık. Üç yıl. Yanımdaymış. Gerçekten yanımdaymış.")
            : Seq(kst, 0, kl, "Kıdemli|Sadık bu gece çok sessiz."), 1.6f);

        foreach (var o in objs)
        {
            var oo = o;
            // gece de buyutecle (Q) okunabilsin: Gun 1'de eksik kalan defter kaydi burada tamamlanir
            var le = Ledger[oo.entry]; var jy = le.job.Split(new[] { " · " }, StringSplitOptions.None);
            Etiket.Add(oo.sr.gameObject, "et_" + le.no, $"DMB-{le.no}\n{le.name} · {jy[0]}\nKadro: {jy[1]}", new Vector2(0, (oo.sr.sprite ? oo.sr.sprite.bounds.size.y : 1) * .5f));
            if (sayim.counted[oo.entry]) MarkCounted(oo.sr, oo.entry);
            Interact.Add(oo.sr.gameObject, "Say", () => Count(L, oo.entry, oo.sr, oo.what, kid), (oo.sr.sprite ? oo.sr.sprite.bounds.size.y : 1) + .3f).radius = 1.6f;
        }
        L.Ammo(14.6f, 2.6f);
        if (sayim.revealed) PlaceChair(L);
        return L;
    }

    public const int CoreCount = 5;
    public static int SayimCount()
    {
        int n = 0;
        if (sayim != null) for (int i = 0; i < Ledger.Length; i++) if (Ledger[i].core && sayim.counted[i]) n++;
        return n;
    }

    static IEnumerator Count(Level L, int entry, SpriteRenderer sr, string what, SpriteRenderer kid)
    {
        var g = Game.I;
        var S = sayim;
        if (S.counted[entry]) { yield return UI.I.Talk(Ledger[entry].said); yield break; }
        var e = Ledger[entry];
        if (e.core)
        {
            bool ok = false;
            yield return UI.I.FaceCard(sr.sprite, what, S, entry, x => ok = x);
            if (!ok) yield break;
        }
        S.counted[entry] = true;
        Sfx.Play("damga", .6f);
        Debug.Log($"OFIS sayim dogru {what} = {e.no} ({SayimCount()}/{CoreCount})");
        float top = sr.sprite ? sr.sprite.bounds.size.y : 1;
        g.StartCoroutine(Wobble(sr.transform));
        // eski sahibi ve hatirasi yukselir, kaybolur
        g.StartCoroutine(Ghost(L, (Vector2)sr.transform.position + Vector2.up * (top * .5f), e, () => { if (sr) MarkCounted(sr, entry); }));   // etiket yuzu kapatmasin: siluetten sonra
        yield return new WaitForSeconds(.9f);
        yield return UI.I.Talk(e.said);
        if (entry == 0)
            yield return UI.I.Talk("Kıdemli|Sadık K. Satış. 2023... Üç yıldır yanımdaymış.",
                "Deniz|Kadroya geçmek... demirbaş olmak.");
        if (entry == 7)
            yield return UI.I.Talk("Bitki|(Burak Y.) Geçen yıl ben de 3 imza topladım. Sonra kurudum.",
                "Bitki|(Burak Y.) Sen kuruma. Kaçabilirsen kaç.");
        if (SayimCount() == CoreCount && !S.revealed) yield return Reveal(L);
    }

    // Kadro: Deniz sandalyeye karisir
    public static IEnumerator Become(Level L)
    {
        var p = Player.I;
        Sfx.Play("buyume", .5f);
        for (int i = 0; i < 3; i++) { View.I.Shake(.06f, .15f); yield return new WaitForSeconds(.3f); }
        if (p) { Puff.Spawn(p.rb.position + Vector2.up * .6f, 18, L.R, Color.white); p.sr.enabled = false; }
        if (deniChair) { Sfx.Play("sikisma", .6f); yield return Wobble(deniChair.transform); }
        yield return UI.I.Talk("Deniz|(Gıcırt.)", "Kıdemli|...Deniz?", "Kıdemli|Sadık. Yanına biri geldi.");
    }
    public static IEnumerator Wobble(Transform tr)
    {
        for (float t = 0; t < .5f && tr; t += Time.deltaTime) { tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 50) * 6 * (1 - t / .5f)); yield return null; }
        if (tr) tr.localRotation = Quaternion.identity;
    }

    static void MarkCounted(SpriteRenderer sr, int entry)
    {
        var mk = new GameObject("Sayildi"); mk.transform.SetParent(sr.transform, false);
        float top = sr.sprite ? sr.sprite.bounds.size.y : 1;
        WorldLabel.Add(mk, "SAYILDI · " + Ledger[entry].no, new Vector2(0, top + .35f), 15, new Color(1f, .45f, .4f));
        sayim.marks.Add(mk);
    }

    static IEnumerator Ghost(Level L, Vector2 at, SEnt e, Action after)
    {
        var fr = Art.Frames("silu_parilti", 2);
        var sr = Art.Put("silu_parilti0", at, 30, L.R);
        var ani = e.core ? Art.Put(e.ani, at, 31, L.R) : null;
        WorldLabel.Add(sr.gameObject, e.name, new Vector2(0, e.core ? 2.45f : 1.45f), 16, new Color(.85f, .92f, 1f));
        Sfx.Play("esneme", .3f);
        const float Dur = 2.8f;
        bool shot = false;
        for (float t = 0; t < Dur && sr; t += Time.deltaTime)
        {
            float a = Mathf.Clamp01(t < .4f ? t / .4f : (Dur - t) / 1.2f);
            Vector2 p = at + Vector2.up * t * .5f;
            sr.transform.position = p;
            if (Game.auto && !shot && t > .7f) { shot = true; Game.I.Shot("siluet_" + e.no); }
            sr.sprite = fr[(int)(t * 5) % 2];
            sr.color = new Color(1, 1, 1, a * .85f);
            if (ani)
            {
                ani.transform.position = p + new Vector2(0, 1.45f + Mathf.Sin(t * 4) * .06f);
                ani.color = new Color(1, 1, 1, a);
            }
            yield return null;
        }
        if (sr) UnityEngine.Object.Destroy(sr.gameObject);
        if (ani) UnityEngine.Object.Destroy(ani.gameObject);
        after();
    }

    // 5/5: son satir acilir, merdiven basinda bos sandalye ve form belirir
    static IEnumerator Reveal(Level L)
    {
        sayim.revealed = true;
        yield return UI.I.Talk("Hoparlör|Sayım tamam. Eksik: 0.", "Hoparlör|Yeni kayıt: 0112 · Deniz · Stajyer. Yer: Lobi, merdiven başı.");
        PlaceChair(L);
        Debug.Log("OFIS sayim tamam: form merdiven basinda");
    }

    // Kidemli ile son konusma: Deniz sandalyesine vardiginda (uzaktan degil, yan yana)
    static IEnumerator Farewell()
    {
        yield return UI.I.Talk(
            "Deniz|Benim adımı taşıyan bir sandalye. Sadık'ın yanında.",
            "Kıdemli|Deniz... Üç yıldır stajyerim diye utanıyordum.",
            "Kıdemli|Meğer burada insan kalmanın tek yolu kadroya geçmemekmiş.",
            "Deniz|Peki ya dışarısı?",
            "Kıdemli|Dışarıda maaş yok ama... en azından üstüne oturmuyorlar.");
        Debug.Log("OFIS sayim: Kidemli ile vedalasma");
    }

    // Sandalyeye sagdan gelen oyuncu veda bolgesine girmez: veda oynamadiysa formdan once burada oynar.
    static IEnumerator FarewellThenForm(Level L)
    {
        if (!sayim.farewell)
        {
            sayim.farewell = true;
            yield return Farewell();
        }
        yield return Submit(L);
    }

    public const string Goal8 = "8/8 kanıt tamam! Merdiven başındaki masaya git.";

    // Demirbas Defteri 8/8 ise sayim zorunlu degil: masa (sandalye + form) hemen acilir.
    public static bool OpenTableEarly(Level L)
    {
        if (L == null || L.name != "Final" || sayim == null || sayim.revealed) return false;
        sayim.revealed = true;
        PlaceChair(L);
        Game.I.mainGoal = Goal8;
        UI.I.Goal(Goal8, true);
        Debug.Log("OFIS sayim: defter 8/8, masa erken acildi");
        return true;
    }

    // Sayim gecesi buyutecle 8. kayit okununca cagrilir.
    public static void OnLedgerFull()
    {
        if (OpenTableEarly(Game.I.level))
            UI.I.Toast("8/8 Demirbaş Defteri tamam! Merdiven başındaki masa açıldı!", 3f, UI.Green);
    }

    static void PlaceChair(Level L)
    {
        var g = Game.I;
        var chair = L.Deco("sandalye_deniz", DenizX, 2, 5);
        deniChair = chair;
        var form = L.Deco("form_sayfa", DenizX + .05f, 3.0f, 6);
        Puff.Spawn(new Vector2(DenizX, 2.6f), 10, L.R, Color.white);
        Sfx.Play("kagit", .6f);
        Etiket.Add(chair.gameObject, "et_0112", "DMB-0112\nDeniz · Stajyer\nKadro: bugün", new Vector2(0, .6f));
        L.Label(form.gameObject, "Kadroya Geçiş Formu", 1.35f, 16, UI.Yellow);
        Interact.Add(chair.gameObject, "Form", () => FarewellThenForm(L), 1.6f).radius = 1.4f;
        if (!sayim.farewell)
        {
            var z = Zone.Make(L.R, new Rect(4.6f, 2, 4.2f, 2), "Veda");
            z.stay = p =>
            {
                if (sayim.farewell || Game.I.locked > 0) return;   // son esya Sadik ise once onun konusmasi bitsin
                sayim.farewell = true;
                Game.I.StartCoroutine(Game.I.Lock(Farewell()));
            };
        }
        g.mainGoal = "Kadroya Geçiş Formu: merdiven başında.";
        UI.I.Goal(g.mainGoal, true);
    }
}

// Gece: oyuncunun etrafinda yumusak isik dairesi, disarisi karanlik (calisma zamaninda uretilen doku).
public class NightLight : MonoBehaviour
{
    SpriteRenderer hole; readonly List<SpriteRenderer> rim = new List<SpriteRenderer>();
    const float R = 5.5f;
    static Sprite holeSprite;
    public static NightLight Add(Transform parent)
    {
        var go = new GameObject("Gece"); go.transform.SetParent(parent, false);
        var n = go.AddComponent<NightLight>();
        if (holeSprite == null)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + .5f) / S * 2 - 1, dy = (y + .5f) / S * 2 - 1;
                    float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, 1f, Mathf.Sqrt(dx * dx + dy * dy)));
                    px[y * S + x] = new Color32(5, 8, 30, (byte)(a * 215));
                }
            tex.SetPixels32(px); tex.Apply();
            holeSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(.5f, .5f), S / (2 * R));
        }
        n.hole = new GameObject("Isik").AddComponent<SpriteRenderer>();
        n.hole.transform.SetParent(go.transform, false);
        n.hole.sprite = holeSprite; n.hole.sortingOrder = 60;
        for (int i = 0; i < 4; i++)
        {
            var sr = Art.Put("px", Vector2.zero, 60, go.transform);
            sr.color = new Color32(5, 8, 30, 215);
            n.rim.Add(sr);
        }
        return n;
    }
    void LateUpdate()
    {
        var p = Player.I;
        Vector2 c = p ? p.rb.position + Vector2.up * .9f : (Vector2)transform.position;
        hole.transform.position = c;
        const float F = 40;
        Set(rim[0], new Rect(c.x - F, c.y + R, 2 * F, F));
        Set(rim[1], new Rect(c.x - F, c.y - R - F, 2 * F, F));
        Set(rim[2], new Rect(c.x - F, c.y - R, F - R, 2 * R));
        Set(rim[3], new Rect(c.x + R, c.y - R, F - R, 2 * R));
    }
    static void Set(SpriteRenderer sr, Rect r)
    {
        sr.transform.position = new Vector2(r.center.x, r.y);
        sr.transform.localScale = new Vector3(r.width * 16, r.height * 16, 1);
    }
}

public partial class UI
{
    // Ani Odaklama: coktan secmeli yerine hareketli hatira nesnesini mercekle takip edip netlestirme mini oyunu!
    public IEnumerator FaceCard(Sprite obj, string what, Levels.SayimState S, int right, Action<bool> done)
    {
        var L = Levels.Ledger;
        var e = L[right];
        var pr = Mini("DEMİRBAŞ DEFTERİ", "Fare / WASD: merceği hatıranın üstünde tut ve netleştir.   Esc: kapat", new Color(.42f, .26f, .52f), new Vector2(900, 580), out var bg);
        var p = pr.transform;

        // Koyu odak alani (esya silueti + hareket eden hatira nesnesi + mercek halkasi)
        var arena = Blk(p, new Color(.07f, .08f, .15f, .92f), new Vector2(0, 12), new Vector2(820, 330), Mid);
        var bgObj = Spr(arena.transform, "px", new Vector2(0, 0), new Vector2(190, 190));
        bgObj.sprite = obj; bgObj.color = new Color(1, 1, 1, .16f);

        var mem = Spr(arena.transform, e.ani, Vector2.zero, new Vector2(92, 92));
        mem.color = new Color(1, 1, 1, .35f);

        var ring = Spr(arena.transform, "ui_dalga", Vector2.zero, new Vector2(138, 138));
        ring.color = Yellow;
        var cross = Blk(ring.transform, new Color(1, 1, 1, .4f), Vector2.zero, new Vector2(8, 8), Mid);

        var titleLbl = Lbl(p, what + "  —  \"" + e.quirk + "\"", 22, Paper, new Vector2(0, 200), new Vector2(840, 32), TextAnchor.MiddleCenter, true);
        Blk(p, new Color(.14f, .15f, .24f), new Vector2(0, -182), new Vector2(540, 26), Mid);
        var focusFill = Blk(p, Yellow, new Vector2(-270, -182), new Vector2(0, 20), new Vector2(0, .5f));
        var msg = Lbl(p, "Anı bulanık... merceği üstünde tut!", 22, Yellow, new Vector2(0, -216), new Vector2(760, 32), TextAnchor.MiddleCenter, true);

        bool ok = false;
        float t = 0, focus = 0, tickT = 0;
        Vector2 lens = Vector2.zero;
        yield return Release();
        while (true)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (!Game.auto && QuitKey()) break;

            // Hatira yavasca ve gizemlice 8-cizerek suzulur
            Vector2 target = new Vector2(Mathf.Sin(t * 1.35f + right) * 255f, Mathf.Sin(t * 2.1f + right * 2) * 95f);
            mem.rectTransform.anchoredPosition = target;

            if (Game.auto)
            {
                lens = Vector2.MoveTowards(lens, target, 620f * dt);
            }
            else
            {
                Vector2 m = LocalMouse(arena.rectTransform);
                float kx = (GameInput.KeyHeld(KeyCode.D) || GameInput.KeyHeld(KeyCode.RightArrow) ? 1 : 0) - (GameInput.KeyHeld(KeyCode.A) || GameInput.KeyHeld(KeyCode.LeftArrow) ? 1 : 0);
                float ky = (GameInput.KeyHeld(KeyCode.W) || GameInput.KeyHeld(KeyCode.UpArrow) ? 1 : 0) - (GameInput.KeyHeld(KeyCode.S) || GameInput.KeyHeld(KeyCode.DownArrow) ? 1 : 0);
                if (kx != 0 || ky != 0) lens += new Vector2(kx, ky) * 420f * dt;
                else lens = Vector2.Lerp(lens, m, 1f - Mathf.Exp(-14f * dt));
                lens = new Vector2(Mathf.Clamp(lens.x, -360, 360), Mathf.Clamp(lens.y, -140, 140));
            }
            ring.rectTransform.anchoredPosition = lens;

            bool locked = Vector2.Distance(lens, target) < 76f;
            if (locked)
            {
                focus = Mathf.Min(1f, focus + dt / (Game.auto ? .55f : 1.25f));
                ring.color = Color.Lerp(Yellow, Green, focus);
                tickT -= dt;
                if (tickT <= 0) { tickT = .18f; Sfx.Play("blip", .25f, .15f); }
            }
            else
            {
                focus = Mathf.Max(0f, focus - dt * .35f);
                ring.color = new Color(1f, .86f, .4f, .65f);
            }

            mem.color = new Color(1, 1, 1, Mathf.Lerp(.30f, 1f, focus));
            mem.rectTransform.localScale = Vector3.one * Mathf.Lerp(.82f, 1.18f, focus);
            focusFill.rectTransform.sizeDelta = new Vector2(540f * focus, 20);
            focusFill.color = Color.Lerp(Yellow, Green, focus);
            msg.text = locked ? $"Odaklanıyor... %{Mathf.RoundToInt(focus * 100)}" : "Merceği hatıranın üstünde tut!";

            if (focus >= 1f) { ok = true; break; }
            yield return null;
        }

        if (ok)
        {
            msg.text = $"HATIRLANDI: {e.no} · {e.name} ({e.job})";
            msg.color = Green;
            Sfx.Play("cizim", .55f);
            UiBurst(arena.transform, mem.rectTransform.anchoredPosition, Yellow, 14, "ui_yildiz", 200f, 18f);
            UiRipple(arena.transform, mem.rectTransform.anchoredPosition, Green, 40, 230, .4f);
            UiSquash(mem.transform, 1.32f, 1.32f, .25f);
            if (Game.auto) { yield return null; Game.I.Shot("yuzlesme_" + e.ani.Substring(4)); }
            yield return new WaitForSecondsRealtime(Game.auto ? .35f : 1.05f);
        }
        Destroy(bg);
        done(ok);
    }
}
