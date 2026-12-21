using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Gun 1 bolum kurulumu: plaza atriyumu, mutfak, 3. kat. Nesneler, NPC'ler ve etkilesimler burada dizilir.

public static partial class Levels
{
    // ================= GUN 1: PLAZA ATRIYUMU =================
    // Zemin kat lobi (pano, Kidemli, resepsiyon zili, otomat), 2. kat (fotokopi, kahve, islak zemin, lamba),
    // alt kat mutfak (su sebili, Muhasebe, kurumus bitki -> sarmasik yolu), 3. kat (kupa, yazici, Ekip Lideri).
    // Ipucu az: nesneler denenerek cozulur.
    static readonly string[] Invites = {
        "\"Hızlı senkron\" · Süre: 2 saat 15 dk",
        "\"Q3 Sinerji Atölyesi\" · Kamera açık",
        "\"Bu bir e-posta olabilirdi\"",
        "\"Toplantı hakkında ön toplantı\"",
    };

    public static Level Gun1()
    {
        var L = new Level("Gun1", "Gün 1 · Oryantasyon", 64, 23);
        L.rail = true;
        L.Fill(0, 63, 0, 1, '#');
        // v8: 2. kat zemini kati: mutfaga yukaridan atlanmaz, tek yol turnike. Sol uc (17-18) lobiye inis.
        L.Fill(17, 18, 8, 8, '=');
        L.Fill(19, 44, 8, 8, '#');
        L.Fill(46, 55, 15, 15, '=');
        L.Fill(59, 63, 15, 15, '=');
        L.Build();
        L.Sky("bg_atriyum_gok");
        L.Layer("bg_sehir", new Vector2(-20, 0), new Vector2(120, 7.5f), new Vector2(.6f, .5f), -90);
        L.Layer("bg_cam", new Vector2(-5, 0), new Vector2(80, 30), new Vector2(.15f, .1f), -80, .9f);
        foreach (float x in new[] { 4f, 24f, 46f })
        {
            var s = L.Deco("bg_isik", x, -1, -70);
            s.transform.localScale = new Vector3(1.2f, 2.2f, 1);
        }
        L.spawn = new Vector2(2.5f, 2);
        L.Flag(1.5f, 2);
        var mz = L.root.AddComponent<MusicZone>();
        mz.pick = p => p.y >= 14.5f && p.x >= 56f ? "muzik_patron" : p.y >= 7.5f ? "muzik_ofis" : "muzik_lobi";

        // ---------- zemin kat: lobi ----------
        L.Deco("bitki", 0.8f, 2, 2);
        var pano = L.Deco("pano", 4.2f, 3.1f, -2);
        string[][] notes = {
            new[] { "Not|KAYIP: Stajyer Murat. Son görülme: cam asansör." },
            new[] { "Not|Lütfen bitkileri sulayın. Onlar da çalışan. —Yönetim" },
            new[] { "Not|Fotokopiyle kendinizi çoğaltmayın. Geçen ay 3 Murat oldu." },
            new[] { "Not|Mutfaktaki yoğurt kimin? SON UYARI." },
            new[] { "Not|\"Tümünü yanıtla\" tuşu söküldü. Gerekçe: 4 Mart." },
        };
        var panoSt = new int[1];
        Interact.Add(pano.gameObject, "Oku", () => Seq(panoSt, 0, notes, "Not|Yeni not yok. Yoğurt hâlâ orada."), 1.5f).radius = 1.9f;
        Etiket.Add(pano.gameObject, "et_pano", "Cuma 18:00 · DEMİRBAŞ SAYIMI\nKadrolu personel yerinde dursun.", new Vector2(.5f, .35f));
        // cop kutusu: Deniz lobiye ret mektubu kolisiyle girer (yavas, az ziplar). Kagit top mini oyunuyla kolisini bosaltir.
        var cop = L.Deco("cop_kutusu", 3.1f, 2, 3);
        var copSt = new int[2];   // [0] basket sayisi (yarim kalsa da korunur), [1] tanisma
        Interact.Add(cop.gameObject, "At", () => PaperToss(cop, copSt), 1.1f);
        Etiket.Add(cop.gameObject, "et_0083", "DMB-0083\nSelin A. · Arşiv\nKadro: 2021", new Vector2(.1f, .42f));

        // v6: Kidemli'nin sandalyesi Sadik kacti; yuruyen merdivenin ilk basamaginda oturuyor, merdiven kapali.
        // Sadik'i (dunyada itilen sandalye) ona ulastirinca masasina doner, merdiven acilir.
        var kid = Art.Put("kidemli_otur", new Vector2(KidX, 2), 8, L.R);
        kid.flipX = true;
        L.Label(kid.gameObject, "Kıdemli", 1.15f, 17, UI.Yellow);
        NeedBubble.Add(kid.transform, "ikon_sandalye", new Vector2(.15f, 1.5f), () => !Game.I.sadikHome);
        // Kidemli ipucu vermez; kendinden bahseder. Cikolataya mazeret verir.
        var kst = new int[2]; bool fed = false;
        string[][] kl = {
            new[] { "Kıdemli|LinkedIn'de unvanım \"Kıdemli Stajyer\". Kendim yazdım.", "Deniz|Onaylayan oldu mu?", "Kıdemli|Annem. İki kere." },
            new[] { "Kıdemli|İlk günümde bir stajyer arkadaşım vardı. Adı Sadık'tı.", "Kıdemli|Kadroya geçti. Bir daha hiç görmedim.",
                    "Kıdemli|Aynı hafta bu sandalye geldi. Ona benziyordu, adını koydum.", "Deniz|Sandalye arkadaşına mı benziyordu?", "Kıdemli|Duruşu aynı. Sessiz. Hep yanımda." },
            new[] { "Kıdemli|Annem her akşam soruyor: \"Kadroya ne zaman?\"", "Kıdemli|\"Pazartesi\" diyorum. Üç yıldır Pazartesi." },
            new[] { "Kıdemli|Öğle arası yürüyen merdiveni izliyorum.", "Deniz|Neden?", "Kıdemli|Burada yürüyen tek şey o." },
            new[] { "Kıdemli|Hayalim bir toplantıda söz almak.", "Deniz|Hiç almadın mı?", "Kıdemli|Bir kere \"Sesim geliyor mu?\" dedim. Gelmiyormuş." },
        };
        Interact.Add(kid.gameObject, "Konuş", () =>
        {
            var g = Game.I;
            if (g.cikolata)
            {
                g.cikolata = false; fed = true;
                Sfx.Play("dogru", .5f);
                return KidemliChoc();
            }
            if (!g.sadikHome)
                return kst[0]++ == 0
                    ? UI.I.Talk("Kıdemli|Bu sandalyenin adı Sadık. Üç yıldır yanımda.", "Kıdemli|...Yanımdaydı. Kaçtı.", "Deniz|Sandalyeye ad mı verdin?", "Kıdemli|O da bana destek oldu. Belimden.")
                    : UI.I.Talk("Kıdemli|Sadık gelirse kalkarım.");
            return Seq(kst, 1, kl, fed ? "Kıdemli|Çikolata iyiydi. Sadık da selam söyledi." : "Kıdemli|Biz buradayız. Sadık ve ben.");
        }, 1.9f);
        // Sadik: kacak sandalye (resepsiyonla otomat arasinda). Oyuncu yuruyerek iter, birakinca kayar.
        // Kidemli'nin yanina yavasca gelirse Kidemli yakalar.
        var sadik = L.Deco("sandalye", 15.8f, 2, 4);
        var sad = Sadik.Add(sadik);
        Etiket.Add(sadik.gameObject, "et_0031", "DMB-0031\nSadık K. · Satış\nKadro: 2023", new Vector2(-.05f, .6f));
        float denyT = 0;
        sad.canPush = () => !Game.I.koli;
        sad.onDeny = () =>
        {
            if (Time.time < denyT) return;
            denyT = Time.time + 1.8f;
            Say(Player.I.gameObject, "Elim dolu.");
            Sfx.Play("sec", .3f);
        };
        float fastT = 0;
        sad.dock = (x, v) =>
        {
            if (Mathf.Abs(x - KidX) > .7f) return false;
            if (Mathf.Abs(v) >= 2.2f)
            {
                if (Mathf.Abs(x - KidX) > .2f) return false;
                if (Time.time > fastT) { fastT = Time.time + 1.5f; Say(kid.gameObject, "Yavaş!"); Sfx.Play("hata", .3f); }
                return false;
            }
            Game.I.StartCoroutine(Game.I.Lock(SadikHome(kid, sad)));
            return true;
        };

        var esc1 = Escalator(L, new Vector2(9, 2), false, null);
        float bumpT = 0; bool told = false;
        esc1.blocked = () => !Game.I.sadikHome && !sad.pushing;
        esc1.onBlocked = () =>
        {
            if (Time.time < bumpT) return;
            bumpT = Time.time + 1.2f;
            Game.I.AddNeed("sadik", () => "Kıdemli'ye oturacak yer bul.", () => Game.I.sadikHome);
            if (!told)
            {
                told = true;
                Game.I.StartCoroutine(Game.I.Lock(UI.I.Talk(
                    "Kıdemli|Sandalyem Sadık kaçtı. Merdiven de oturulur.",
                    "Deniz|Geçebilir miyim?",
                    "Kıdemli|Sadık gelirse kalkarım.")));
            }
            else { Player.I.Knock(new Vector2(-4f, 3f)); Say(kid.gameObject, "Dolu."); Sfx.Play("sec", .4f); }
        };

        // resepsiyon: zil -> gorevliyle "goz goze gelme" mini oyunu. Kazanirsan ziyaretci karti (turnike acilir).
        L.Deco("resepsiyon", 13.5f, 2, 1);
        var rec = L.Deco("resepsiyonist0", 13.4f, 1.9f, 0);
        var zil = L.Deco("zil", 14.6f, 3.1f, 4);
        var fik = L.Deco("fikret", 12.25f, 3.1f, 2);
        Etiket.Add(fik.gameObject, "et_0057", "DMB-0057\nFikret T. · Resepsiyon\nKadro: 2017", new Vector2(.12f, .3f));
        var recSt = new int[2];
        var recB = new GameObject("ResepsiyonBalon"); recB.transform.SetParent(L.R, false); recB.transform.position = new Vector2(12.9f, 3.3f);
        NeedBubble.Add(recB.transform, "cay_bardak", Vector2.zero, () => !Game.I.kart);   // telefonda: "cay bile icemedim"

        Interact.Add(zil.gameObject, "Zile bas", () => Reception(L, rec, recSt), 1.0f).radius = 1.5f;

        var oto = Otomat.Add(L, 17.6f);
        Etiket.Add(oto.gameObject, "et_0066", "DMB-0066\nOğuz V. · Satın alma\nKadro: 2019", new Vector2(.35f, 1.0f));

        // turnike + cam bariyer: ziyaretci kartiyla acilir
        var tur = L.Deco("turnike", 20, 2, 4);
        var bar = new GameObject("CamBariyer"); bar.transform.SetParent(L.R, false); bar.transform.position = new Vector2(20, 5.25f);
        bar.AddComponent<BoxCollider2D>().size = new Vector2(.4f, 6.5f);
        var glass = L.Deco("t_cam", 19.75f, 2, 3); glass.drawMode = SpriteDrawMode.Tiled; glass.size = new Vector2(.5f, 6.5f);
        Interact.Add(tur.gameObject, "Kart okut", () => Turnstile(bar, glass), 2.2f).radius = 1.6f;
        Etiket.Add(tur.gameObject, "et_0099", "DMB-0099\nKerem D. · Güvenlik\nKadro: 2015", new Vector2(0, .85f));

        // ---------- 2. kat ----------
        L.Flag(18.5f, 9);
        var foto = L.Deco("fotokopi", 20.6f, 9, 3);
        int copies = 0;
        Interact.Add(foto.gameObject, "Kullan", () => Copier(L, foto.transform.position, copies++ == 0), 1.7f);
        var kahve = L.Deco("kahve", 22.9f, 9, 4);
        Interact.Add(kahve.gameObject, "Kullan", () => Coffee(kahve), 2.0f);
        Etiket.Add(kahve.gameObject, "et_0044", "DMB-0044\nHüsnü B. · Muhasebe\nKadro: 1998", new Vector2(.1f, .75f));
        // cay ocagi: tavsan kani cay mini oyunu. Cay resepsiyona goturulebilir.
        var cayO = L.Deco("cay_ocagi", 24.7f, 9, 3);
        Interact.Add(cayO.gameObject, "Demle", () => Tea(), 1.7f);
        L.Deco("islak", 26.5f, 9, 4);
        var slip = Zone.Make(L.R, new Rect(27, 9, 7, 1), "Kaygan");
        slip.stay = p => p.slipT = .12f;
        var slipSnd = Zone.Make(L.R, new Rect(28, 9, 1, 1), "KayganSes");
        slipSnd.enter = p => Sfx.Play("dongu", .4f);
        L.Deco("bitki", 37, 9, 2);
        Lamp.Add(L.R, new Vector2(38.5f, 15.45f), 23);
        var cam2 = new GameObject("CamBolme"); cam2.transform.SetParent(L.R, false); cam2.transform.position = new Vector2(44.8f, 12.25f);
        cam2.AddComponent<BoxCollider2D>().size = new Vector2(.4f, 6.5f);
        var cg2 = L.Deco("t_cam", 44.55f, 9, 3); cg2.drawMode = SpriteDrawMode.Tiled; cg2.size = new Vector2(.5f, 6.5f);

        Davet.Add(L.R, new Vector2(31, 12.5f), new Vector2(26, 12.5f), new Vector2(39, 13.5f), Invites);
        // 2. kat -> 3. kat merdiveni bakimda: 3. kata tek yol mutfaktaki bitkiden (sarmasik).
        var esc2 = L.Deco("merdiven", 40, 8.9f, 3);
        esc2.color = new Color(.55f, .55f, .62f);
        var bak = L.Deco("bakimda", 40.9f, 9, 5);
        L.Deco("bakimda", 46.55f, 16, 5);   // ust ucta da bariyer
        Interact.Add(bak.gameObject, "İncele", () =>
        {
            Game.I.AddNeed("kat3", () => "3. kata başka yol bul.", () => Player.I && Player.I.rb.position.y > 14f);
            return UI.I.Talk("Merdiven|Bakımda. Tahmini bitiş: 3 iş günü.", "Deniz|Herkes 3 iş günü diyor.");
        }, 1.2f).radius = 1.6f;

        // ---------- alt kat sag: mutfak ----------
        L.Flag(36.5f, 2);
        var sebil = L.Deco("su_sebili", 28.2f, 2, 3);
        Interact.Add(sebil.gameObject, "Kullan", () => Water(), 1.9f);
        Etiket.Add(sebil.gameObject, "et_0012", "DMB-0012\nAyten H. · Çay ocağı\nKadro: 2009", new Vector2(0, .9f));
        // v8: mutfak kapisindan "Bir dakikan var mi?" cikar. Mazeret (F) savusturur.
        Ambusher.Add(L, 23.6f, 2, new Rect(21.3f, 2, 1.2f, 3), 21.0f, 27.5f);
        var muh = Art.Put("dedikodu0", new Vector2(30.2f, 2), 8, L.R);
        muh.flipX = true;
        Anim.Add(muh, Art.Frames("dedikodu", 2), 1.5f);
        L.Label(muh.gameObject, "Muhasebe", 1.3f, 17, UI.Yellow);
        var gst = new int[3];
        var psst = Psst.Add(muh.gameObject, "Pşşt!", 7f);
        NeedBubble.Add(muh.transform, "sefer_tasi", new Vector2(-.1f, 1.75f), () => !Game.I.muhFed);
        Interact.Add(muh.gameObject, "Konuş", () => Gossip(gst, psst.gameObject), 1.9f);
        // mikrodalga: annemin dolmasini ilik isit
        L.Deco("masa_kucuk", 33.9f, 2, 2);
        var mw = L.Deco("mikrodalga", 33.9f, 2.75f, 3);
        var mwSt = new int[3];
        Interact.Add(mw.gameObject, "Isıt", () => Dolma(mwSt), 1.2f);

        Dolap(L, 37.7f, 2, "MİNİ OYUN JOKERİ", JokerDoc, "joker_ipucu", () => GiveJoker(1), null, "g1_mutfak");
        var plant = L.Deco("bitki_kuru", 51.2f, 2, 3);
        Etiket.Add(plant.gameObject, "et_0102", "DMB-0102\nBurak Y. · Stajyer\nKadro: 2025", new Vector2(.15f, .55f));
        bool grown = false;
        var plantSt = new int[2];   // [0] sulama ilerlemesi (damla, su bitse de kalir), [1] birakilan bardaktaki su
        var pit = Interact.Add(plant.gameObject, "İncele", null, 2.0f);
        pit.act = () =>
        {
            if (grown) return UI.I.Talk("Bitki|(Hışırtı.) Sağ ol.");
            Game.I.AddNeed("bitki", () => Game.I.su ? "Bitkiyi sula." : "Bitkiye su bul.", () => grown);
            return PlantUse(L, plant, plantSt, () => grown = true);
        };
        Davet.Add(L.R, new Vector2(45, 5f), new Vector2(40, 4.5f), new Vector2(50, 6f), Invites);

        // asansor (sahte yol)
        Elevator.Add(L.R, 57.5f, 2, 11);
        var shaft = L.Deco("t_cam", 56.5f, 2, -7); shaft.drawMode = SpriteDrawMode.Tiled; shaft.size = new Vector2(2, 21);

        // ---------- 3. kat ----------
        L.Flag(47.5f, 16);
        L.Deco("masa_kucuk", 50f, 16, 2);
        var kupa = L.Deco("kupa", 50.3f, 16.75f, 3);
        Interact.Add(kupa.gameObject, "İncele", () => UI.I.Talk(
            "Kupa|\"Dünyanın En İyi Ekip Lideri: BURCU\"",
            "Deniz|Kendine almış."), 1.0f).radius = 1.6f;
        var printer = Printer.Add(L.R, new Vector2(53.5f, 16), 46f);
        var page = L.Deco("form_sayfa", 53.5f, 16.75f, 7);
        page.gameObject.SetActive(false);
        Interact.Add(printer.gameObject, "Kullan", () => PrinterUse(printer, page), 1.9f);
        Etiket.Add(printer.gameObject, "et_0071", "DMB-0071\nNevin Ö. · Sekreter\nKadro: 2012", new Vector2(.2f, .7f));
        var amb3 = Ambusher.Add(L, 55.2f, 16, new Rect(54.0f, 16, .8f, 3), 47f, 55.5f);
        amb3.when = () => Game.I.form;
        L.Deco("bitki", 62.6f, 16, 2);
        var door = L.Deco("kapi", 61, 16, 3);
        L.Label(door.gameObject, "Ekip Lideri", 2.25f, 19, Color.white);
        Interact.Add(door.gameObject, "Kapıyı çal", () => Leader(L, page), 2.95f);

        // koleksiyon + mazeret paketleri
        L.Atas(15.5f, 4.4f); L.Atas(24.5f, 12.8f); L.Atas(30.5f, 9.6f); L.Atas(34.6f, 10.4f);
        L.Atas(43f, 11.4f); L.Atas(50.5f, 18.2f); L.Atas(57.5f, 11.7f); L.Atas(63f, 2.6f); L.Atas(51.2f, 12.3f);
        L.Ammo(16.1f, 2.6f); L.Ammo(37.5f, 9.6f); L.Ammo(49f, 16.6f); L.Ammo(40f, 2.6f);
        return L;
    }

    const float KidX = 9.35f;   // Kidemli'nin oturdugu ilk basamak (yuruyen merdiven 1)
}
