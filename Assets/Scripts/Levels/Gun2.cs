using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gun 2 · Bodrum Arsiv. Uc kat asagi: B1 (arsiv, karanlik) -> B2 (buhar koridoru, dosya yigini) -> B3 (sunucular, su baskini, IK).
// Once ihtiyac: karanlikta Deniz ilerlemez (sigorta), buhar geri iter (vana), IK dosya ister (dosya yigini).
// Istege bagli: Kidemli'nin ogutulmus ilk sozlesmesi (Madde 0 -> gizli son), Murat (kayip stajyer), eski kahve makinesi.
public static partial class Levels
{
    static readonly string[][] MuratLines = {
        new[] { "Murat|Bir ay oldu. Çıkışı arıyorum.", "Deniz|Panodaki Murat? Kayıp stajyer?", "Murat|Panoda mıyım? Fotoğrafım güzel mi?" },
        new[] { "Murat|Burada Wi-Fi çekiyor. Toplantı daveti çekmiyor. Cennet." },
        new[] { "Murat|Kopyalarım da buradaydı. Toplantıya aldılar. Hâlâ sunum yapıyorlar." },
        new[] { "Murat|Annem arıyor. Açmıyorum. \"Staj buldun mu\" diyecek." },
    };

    // v8: Murat'in yirtik demirbas defteri sayfasi. Son sutun (neye donustu) bazilarinda okunuyor.
    public const string DefterSayfa =
        "DEMİRBAŞ DEFTERİ · sayfa 3 (yırtık)\n\n" +
        "0029 · Kenan T. · Satış · 2003  →  Fotokopi\n" +
        "0031 · Sadık K. · Satış · 2023  →  ██████\n" +
        "0044 · Hüsnü B. · Muhasebe · 1998  →  Kahve mak.\n" +
        "0057 · Fikret T. · Resepsiyon · 2017  →  ██████\n\n" +
        "Kenarda Murat'ın yazısı: \"Hepsi kadrodan sonra. Ben imzalamadım.\"";

    static IEnumerator MuratTalk(int[] st)
    {
        var g = Game.I;
        if (g.dolmaYarim && !g.muratFed)
        {
            g.muratFed = true; g.dolmaYarim = false; g.defterSayfa = true;
            yield return UI.I.Talk("Murat|O koku... DOLMA mı?",
                "Deniz|Yarım kaldı. Muhasebe yarısını yedi.",
                "Murat|Bir aydır arşiv tozu yiyorum. Yarım dolma bayram.",
                "Murat|Al, karşılığında bunu. Defterden yırttım. Kimseye gösterme.");
            Sfx.Play("kagit", .6f);
            UI.I.Toast("+ Defter sayfası (Tab: oku)", 3f, UI.Green);
            yield return UI.I.Doc("DEFTER SAYFASI", DefterSayfa, null);
            yield return UI.I.Talk("Deniz|Hüsnü B... Kahve makinesi? Bu bir şaka mı?",
                "Murat|Kadroya geçenler bir şeye dönüşüyor. Ben o yüzden bodrumdayım.");
            Debug.Log("OFIS murat dolma -> defter sayfasi");
            yield break;
        }
        yield return Seq(st, 0, MuratLines, g.muratFed ? "Murat|Sayfayı kimseye gösterme. Özellikle sandalyelere." : "Murat|Burada kalırsam kadroya geçmem. Kadroya geçmezsem... bir şey olmam.");
    }

    public static Level Gun2()
    {
        var g = Game.I;
        var L = new Level("Gun2", "Gün 2 · Bodrum Arşiv", 64, 26);
        L.top = "t_arsiv_ust"; L.fill = "t_arsiv"; L.slab = "t_raf";
        L.inkMsg = "Bodrumu su bastı. Dosyalar da sen de ıslandın.";
        L.Fill(0, 63, 0, 1, '#');          // B3 zemini
        L.Fill(35, 44, 1, 1, '~');         // B3 su baskini
        L.Fill(7, 63, 8, 8, '#');          // B2 zemini (soldaki bosluk B3'e indirir)
        L.Fill(0, 56, 15, 15, '#');        // B1 zemini (sagdaki bosluk B2'ye indirir)
        L.Fill(0, 63, 23, 25, '#');        // tavan
        L.Fill(12, 15, 18, 18, '='); L.Fill(21, 24, 19, 19, '='); L.Fill(29, 31, 18, 18, '='); L.Fill(45, 48, 19, 19, '=');
        L.Fill(50, 53, 11, 11, '='); L.Fill(8, 11, 11, 11, '=');
        L.Fill(37, 38, 3, 3, '='); L.Fill(41, 42, 3, 3, '=');
        // gorev 019: geri cikis yollari (tek yonlu servis raflari, zikzak). Ziplama ~2.1 birim: her basamak 1 birim yukari.
        // B3 (ayak 2) -> 3 -> 4 -> ... -> 8 -> B2 (ayak 9): sol sutun x 0-1, sag sutun x 3-4 (bayrak ve dolap acik kalir)
        for (int r = 2; r <= 7; r++) { if (r % 2 == 0) L.Fill(0, 1, r, r, '='); else L.Fill(3, 4, r, r, '='); }
        // B2 (ayak 9) -> 10 -> ... -> 15 -> B1 (ayak 16): sag sutun x 60-61, sol sutun x 57-58 (B1'in kenarina bitisik)
        for (int r = 9; r <= 14; r++) { if (r % 2 == 1) L.Fill(60, 61, r, r, '='); else L.Fill(57, 58, r, r, '='); }
        L.Build();
        L.Sky("bg_arsiv_gok");
        L.Tiled("bg_raflar", new Vector2(0, 16), new Vector2(57, 7), -60, .85f);
        L.Tiled("bg_borular", new Vector2(7, 9), new Vector2(57, 6), -60, .9f);
        L.Tiled("bg_raflar", new Vector2(0, 2), new Vector2(64, 6), -60, .5f);
        L.spawn = new Vector2(2.2f, 16);
        L.Flag(1.2f, 16);

        // ---------- B1: merdiven sahanligi (aydinlik) ----------
        L.Sign("kapi_oda", .9f, 16, null, "Kapı", "Deniz|Lobiye dönersem Gün 1 yeniden başlar gibi geliyor.");
        L.Deco("ampul1", 3.2f, 22.1f, 5); L.Deco("isik_konisi", 3.2f, 18.4f, -5);
        var fuse = L.Deco("sigorta", 4.7f, 16.6f, 3);
        var spark = L.Deco("kivilcim0", 5.0f, 17.3f, 4);
        Anim.Add(spark, Art.Frames("kivilcim", 2), 9);
        var dark = DarkZone.Add(L.R, new Rect(7, 0, 57, 26));
        foreach (var bp in new[] { new Vector2(11, 22.1f), new Vector2(21, 22.1f), new Vector2(31, 22.1f), new Vector2(41, 22.1f), new Vector2(51, 22.1f),
                                   new Vector2(15, 14.1f), new Vector2(27, 14.1f), new Vector2(39, 14.1f), new Vector2(51, 14.1f),
                                   new Vector2(10, 7.1f), new Vector2(22, 7.1f), new Vector2(34, 7.1f), new Vector2(48, 7.1f), new Vector2(58, 7.1f) })
        {
            var b = L.Deco("ampul0", bp.x, bp.y, 5);
            var cone = L.Deco("isik_konisi", bp.x, bp.y - 3.7f, -5);
            dark.Bulb(b, cone);
        }
        // karanlik siniri: isik yokken Deniz ilerlemez
        var wall = new GameObject("KaranlikDuvar"); wall.transform.SetParent(L.R, false); wall.transform.position = new Vector2(7.75f, 19.5f);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(.4f, 7);
        var edge = Zone.Make(L.R, new Rect(6.6f, 16, 1, 3), "KaranlikKenari");
        bool told = false;
        edge.enter = p =>
        {
            if (dark.lit) return;
            g.AddNeed("isik", () => "Işıkları aç.", () => g.lights);
            if (!told) { told = true; g.StartCoroutine(g.Lock(UI.I.Talk("Deniz|Hiçbir şey görmüyorum.", "Deniz|Karanlıktan korkmam. Sadece... ışık lazım."))); }
            else Say(p.gameObject, "Karanlık.");
        };
        var wires = new bool[4];
        Interact.Add(fuse.gameObject, "Sigorta", () => Fuse(fuse, spark, wires, dark, wall), 1.4f);

        // ---------- B1: arsiv ----------
        L.Flag(9.5f, 16);
        // v8: vagon yok. Yol aniden degisir: raf devrilir, kutu duser (once titrer / golge belirir)
        TipShelf.Add(L.R, 19.2f, 16, new Rect(16.4f, 16, 1.6f, 3));
        FallBox.Add(L.R, 27.6f, 16, 21.2f, new Rect(26.2f, 16, 1.0f, 3), "Arşiv kutusu düştü. 1998 faturaları seni gömdü.");
        TipShelf.Add(L.R, 42.4f, 16, new Rect(44.6f, 16, 1.4f, 3));
        FallBox.Add(L.R, 50.8f, 16, 21.6f, new Rect(49.6f, 16, 1.0f, 3), "Kutu düştü. İçinden 400 toplantı tutanağı çıktı.");
        Dolap(L, 30.6f, 16, "KAHVE TERMOSU", TermosDoc, "joker_termos", () => GiveTermos(1), null, "g2_arsiv_ust");
        var kid = L.Npc("kidemli_idle", 33.4f, 16, "Kıdemli", UI.Yellow, true);
        L.Deco("sandalye", 34.6f, 16, 4);
        NeedBubble.Add(kid.transform, "ikon_yirtik", new Vector2(.1f, 1.65f), () => !g.kidemliHelp);
        var kn = new int[1];
        Interact.Add(kid.gameObject, "Konuş", () => KidemliArsiv(kn), 1.6f);
        var shred = L.Deco("ogutucu", 36.2f, 16, 3);
        var order = new[] { 3, 0, 5, 1, 4, 2 };
        Interact.Add(shred.gameObject, "Öğütücü", () => Shredder(order, kid), 1.4f);
        L.Deco("kutu_arsiv", 25.4f, 16, 2); L.Deco("kutu_arsiv", 26.2f, 16.6f, 2); L.Deco("kutu_arsiv", 49.5f, 16, 2);
        // gorev 017: acil kilitli kutu (2 atas -> +2 mazeret + 1 termos)
        var acil = L.Deco("kutu_arsiv", 38.6f, 16, 4);
        acil.color = new Color(1f, .78f, .72f);
        L.Label(acil.gameObject, "ACİL · KİLİTLİ", 1.25f, 15, new Color(1f, .6f, .55f));
        Interact.Add(acil.gameObject, "Kilide 2 Ataş", () => AcilKutu(acil), 1.6f);
        L.Deco("tabela_koyu", 55.3f, 17.2f, -2);

        // ---------- B2: Murat'in kampi, vana, buhar koridoru, dosya yigini ----------
        L.Flag(63.2f, 9);                    // gorev 019: geri cikis rafinin altindan saga alindi
        var murat = L.Npc("murat", 55.8f, 9, "Murat", new Color(.85f, .75f, .6f), true);
        L.Deco("murat_cadir", 58.6f, 9, 2);
        var mst = new int[1];
        NeedBubble.Add(murat.transform, "yarim_dolma", new Vector2(.1f, 1.65f), () => g.dolmaYarim && !g.muratFed);
        Interact.Add(murat.gameObject, "Konuş", () => MuratTalk(mst), 1.6f);
        var jet = SteamJet.Add(L.R, new Vector2(20.2f, 9.75f), 1, 24f);
        jet.chimney = new Vector2(20.6f, 14.4f);
        jet.halfH = 2.7f;
        L.Deco("baca", 20.6f, 12.9f, 3);
        jet.onTouch = () =>
        {
            g.AddNeed("buhar", () => "Buharı kes.", () => jet.off);
            if (Player.I) Say(Player.I.gameObject, "Sıcak!");
        };
        var valve = L.Deco("vana", 47.8f, 9.5f, 3);
        var rot = (int[])UI.PipeStart.Clone();
        Interact.Add(valve.gameObject, "Vana", () => Valve(jet, rot), 1.5f);
        var pile = L.Deco("dosya_yigini", 13.4f, 9, 3);
        var pileSt = new int[1];
        Interact.Add(pile.gameObject, "Yığın", () => Pile(pile, pileSt), 2.0f).radius = 1.9f;
        Dolap(L, 33.2f, 9, "MAZERET YEDEĞİ", "Bir klasör dolusu hazır mazeret.\n\n\"Sistem çöktü.\"\n\"Mail spam'e düşmüş.\"", "mazeret", () => GiveAmmo(2), null, "g2_arsiv_orta");
        FallBox.Add(L.R, 29.4f, 9, 14.0f, new Rect(28.0f, 9, 1.0f, 3), "Tavandan kutu düştü. Etiketi: \"KIRILACAK EŞYA DEĞİL\".");
        L.Deco("kutu_arsiv", 9.4f, 9, 2); L.Deco("tabela_koyu", 7.6f, 10.2f, -2);
        // geri cikis tabelalari + B2 sol kenarinda dosyasiz inme uyarisi (bir kez)
        UpSign(L, 6.0f, 4.8f, "↑ B2 ARŞİV");
        UpSign(L, 63.3f, 11.4f, "↑ B1");
        bool warned = false;
        var edgeB2 = Zone.Make(L.R, new Rect(7.2f, 9, 1.2f, 2), "B2Kenar");
        edgeB2.enter = p =>
        {
            if (warned || g.dosya || g.locked > 0) return;
            warned = true;
            Say(p.gameObject, "Dosyamı almadan inmemeliyim.");
            UI.I.Toast("Dosyamı yığından almadan inmemeliyim (yine de sol merdivenden çıkabilirim).", 3.2f, UI.Blue);
            Debug.Log("OFIS g2 kenar uyarisi");
        };

        // ---------- B3: sunucular, su, eski kahve makinesi, IK ----------
        L.Flag(3, 2);
        for (int i = 0; i < 6; i++) { var sv = L.Deco("sunucu0", 14 + i * 2.6f, 2, -2); Anim.Add(sv, Art.Frames("sunucu", 2), 1.5f + i * .3f); }
        FallBox.Add(L.R, 21.6f, 2, 7.2f, new Rect(20.2f, 2, 1.0f, 3), "Sunucu rafından kutu düştü. İçinde yedek yedekler.");
        FallBox.Add(L.R, 29.8f, 2, 7.2f, new Rect(28.4f, 2, 1.0f, 3), "Kutu düştü. \"Q3 Sinerji · Taslak 14\".");
        Dolap(L, 6.2f, 2, "MİNİ OYUN JOKERİ", JokerDoc, "joker_ipucu", () => GiveJoker(1), null, "g2_bodrum");
        Ambusher.Add(L, 50.2f, 2, new Rect(48.4f, 2, 1.1f, 3), 47.5f, 54.5f);
        var cm = L.Deco("kahve", 9.6f, 2, 3);
        Etiket.Add(cm.gameObject, "et_0007", "DMB-0007\nRemzi Ç. · Muhasebe\nKadro: 1987", new Vector2(.1f, .75f));
        int cups = 0;
        Interact.Add(cm.gameObject, "Kahve", () => OldCoffee(cm, () => cups++, () => cups), 1.9f);
        L.Flag(47, 2);
        L.Npc("ik", 56.3f, 2.55f, null, null, true, 6);
        var desk = L.Deco("ik_masa", 56f, 2, 7);
        L.Label(desk.gameObject, "İK", 2.3f, 19, Color.white);
        Interact.Add(desk.gameObject, "İK", () => Ik(L), 2.2f).radius = 2.1f;
        L.Deco("bitki", 60.5f, 2, 2);

        // koleksiyon + mazeret
        L.Atas(13.5f, 19.6f); L.Atas(22.5f, 20.6f); L.Atas(30f, 19.6f); L.Atas(46.5f, 20.6f); L.Atas(51.5f, 12.6f);
        L.Atas(28.5f, 9.6f); L.Atas(9.5f, 12.6f); L.Atas(39.8f, 5.2f); L.Atas(62.5f, 2.6f);
        L.Ammo(25, 16.6f); L.Ammo(40, 9.6f); L.Ammo(26, 2.6f);
        return L;
    }

    static IEnumerator Fuse(SpriteRenderer fuse, SpriteRenderer spark, bool[] st, DarkZone dark, GameObject wall)
    {
        var g = Game.I;
        if (g.lights) { yield return UI.I.Talk("Deniz|Işıkları ben açtım. Kimse görmedi. Normal."); yield break; }
        int r = 0;
        yield return UI.I.Wires(st, x => r = x);
        if (r != 1) yield break;
        g.lights = true;
        fuse.sprite = Art.S("sigorta_ac");
        spark.gameObject.SetActive(false);
        dark.Light();
        wall.SetActive(false);
        yield return new WaitForSeconds(1.1f);
        yield return UI.I.Talk("Deniz|Işık! Ve... çok fazla dosya.");
    }

    static IEnumerator KidemliArsiv(int[] n)
    {
        var g = Game.I;
        if (g.kidemliHelp)
        {
            yield return UI.I.Talk(n[0]++ == 0 ? "Kıdemli|Madde 0. Üç yıldır cebimdeymiş." : "Kıdemli|Sadık da okudu. O da şaşırdı.");
            yield break;
        }
        string[][] lines = {
            new[] { "Kıdemli|Arşiv benim. Üç yıldır düzenliyorum.", "Kıdemli|Bitmiyor. Ben de bitmiyorum." },
            new[] { "Deniz|Öğütücüde ne var?", "Kıdemli|İlk sözleşmem. Okumadan imzalamıştım.", "Kıdemli|Sonra İK öğüttü. Okuyamadan." },
            new[] { "Kıdemli|Sadık burada daha mutlu. Rutubeti seviyor." },
        };
        yield return UI.I.Talk(lines[Mathf.Min(n[0]++, lines.Length - 1)]);
    }

    static IEnumerator Shredder(int[] order, SpriteRenderer kid)
    {
        var g = Game.I;
        if (g.kidemliHelp) { yield return UI.I.Talk("Deniz|Öğütücü boş. Kıdemli ilk kez gülümsüyor."); yield break; }
        int r = 0;
        yield return UI.I.Shred(order, x => r = x);
        if (r != 1) yield break;
        g.kidemliHelp = true;
        Puff.Spawn((Vector2)kid.transform.position + Vector2.up, 10, kid.transform.parent, UI.Yellow);
        yield return UI.I.Talk(
            "Deniz|Kıdemli! İlk sözleşmen. Bantladım.",
            "Kıdemli|Madde 0... \"Stajyer istediği an reddedebilir.\"",
            "Kıdemli|Üç yıl. Tek cümle.",
            "Kıdemli|Teşekkür ederim. Kimse bana bir şey okumamıştı.",
            "Kıdemli|Üç yıldır kadro bekledim. Meğer beklemek beni insan tutmuş.");
        Debug.Log("OFIS kidemli sozlesme birlesti (Madde 0)");
    }

    static IEnumerator Valve(SteamJet jet, int[] rot)
    {
        if (jet.off) { yield return UI.I.Talk("Deniz|Buhar bacada. Koridor serin. Ben terledim."); yield break; }
        int r = 0;
        yield return UI.I.Pipes(rot, x => r = x);
        if (r != 1) yield break;
        jet.Stop();
        Sfx.Play("buhar", .5f);
        yield return UI.I.Talk("Deniz|Buhar bacaya gitti. Koridor açık.");
    }

    static IEnumerator Pile(SpriteRenderer pile, int[] st)
    {
        var g = Game.I;
        if (g.dosya) { yield return UI.I.Talk("Deniz|Geri kalanlar \"demirbaş\" dosyaları. Neden personel dosyası demirbaş olsun?"); yield break; }
        int r = 0;
        yield return UI.I.FilePull2(st, x => r = x);
        if (r != 1) yield break;
        g.dosya = true;
        pile.sprite = Art.S("dosya_yigini_bos");
        UI.I.Toast("+ Personel dosyan", 2.5f, UI.Green);
        yield return UI.I.Doc("PERSONEL DOSYASI · 0112",
            "Ad: Deniz\nGörev: Stajyer (aday)\nOrtalama: 2.45\nDemirbaş No: 0112 (REZERVE)\nPlanlanan yer: Lobi, merdiven başı.", "por_deniz", "REZERVE");
        yield return UI.I.Talk("Deniz|Ortalama 2.45. Hatırlatmasa olurdu.", "Deniz|\"Demirbaş No\"? Bana neden demirbaş numarası verilmiş?");
    }

    static IEnumerator OldCoffee(SpriteRenderer machine, Action add, Func<int> n)
    {
        var g = Game.I;
        if (n() > 0) { yield return UI.I.Talk("Kahve makinesi|Madde 2. Günde bir. 1998'den beri sayıyorum."); yield break; }
        add(); g.kahve++;
        Sfx.Play("kahve", .5f);
        Player.I.kafeinT = 8;
        yield return UI.I.Talk("Kahve makinesi|1998'den beri ilk müşteri.", "Deniz|Tadı da 1998.");
        Debug.Log("OFIS kahve (bodrum) toplam=" + g.kahve);
        Leak(machine, "İlk kadrolulardandım...");
    }

    static IEnumerator Ik(Level L)
    {
        var g = Game.I;
        if (g.signs >= 2 || L.done) yield break;
        if (!g.dosya) { yield return UI.I.Talk("İK|Dosya?", "Deniz|Arşivde bir yerde.", "İK|Dosyasız stajyer, stajyer sayılmaz."); yield break; }
        // v8: once kurumsal uyum testi. Aranan profili cevaplardan cikar; her kaybista ipucu biraz acilir.
        yield return UI.I.Talk(g.ikTries == 0
            ? new[] { "Deniz|Dosyam. İmza lütfen.", "İK|Önce Kişilik Envanteri. Kurumsal uyum testi.", "İK|Kendin ol. Ama bizim istediğimiz gibi." }
            : new[] { "İK|Tekrar mı? Bu sefer daha az kendin ol." });
        int ek = 0;
        yield return UI.I.Envanter(g.ikTries, x => ek = x);
        if (ek < 0) yield break;
        g.ikTries++;
        if (ek == 0)
        {
            yield return UI.I.Talk(g.ikTries == 1 ? "İK|Uyum düşük. Çok fazla insan gibisin." : "İK|Hâlâ fazla canlısın. Biraz daha sabit ol.");
            yield break;
        }
        yield return UI.I.Talk("İK|%98! Tam aradığımız profil.", "Deniz|Ofis sandalyesi mi?", "İK|Kadro için ideal. Şimdi son soru.", "İK|Not ortalaman silinmiş. Kaç?");
        int c = 0;
        yield return UI.I.Choice("İK", "Not ortalaman?", new[] { "2.45", "3.85" }, x => c = x, UI.autoFail ? 1 : 0);
        g.gpaHonest = c == 0;
        yield return GpaResult(g.gpaHonest);
        yield return UI.I.Talk("İK|İmza. Dosyanı bir daha kaybetme.", "Deniz|Ben kaybetmedim ki.");
        g.signs = 2;
        Player.I.SetPose("deniz_happy");
        Sfx.Play("jingle_imza", .7f);
        Puff.Spawn(Player.I.rb.position + Vector2.up, 12, L.R, UI.Yellow);
        UI.I.Toast("İMZA 2/3!", 3f, UI.Green);
        Debug.Log("OFIS imza 2 (IK) durust=" + g.gpaHonest);
        yield return new WaitForSeconds(1.2f);
        L.done = true;
    }

    // Gorev 018: not ortalamasi cevabinin aninda sonucu. Durust: +1 joker. Yalan: Ik yakalar, 1 mazeret (yoksa 1 atas) kesilir.
    public static IEnumerator GpaResult(bool honest)
    {
        var g = Game.I;
        if (honest)
        {
            // Durust cevap aninda odullendirilir: +1 mini oyun jokeri.
            yield return UI.I.Talk("İK|2.45. Dürüst. Bu katta nadir. Al bunu, lazım olur.");
            g.joker += 1;
            Sfx.Play("jingle_imza", .5f);
            UI.I.Toast("Dürüstlük ödülü: +1 Mini Oyun Jokeri", 2.6f, UI.Green);
            Debug.Log("OFIS gpa durust: joker=" + g.joker);
        }
        else
        {
            // Yalan aninda yakalanir: once 1 mazeret, mazeret yoksa 1 atas kesilir.
            yield return UI.I.Talk("İK|3.85? Bir saniye... dosyanın içindeki transkript 2.45 diyor!", "Deniz|Yuvarladım...",
                "İK|Kurumsal yuvarlama cezası: 1 Mazeret kesildi. İmzayı yine de veriyorum, yalan söyleyenler burada hızlı yükselir.");
            string ceza;
            if (g.ammo > 0) { g.ammo = Mathf.Max(0, g.ammo - 1); ceza = "-1 Mazeret"; }
            else if (g.SpendAtas(1)) ceza = "-1 Ataş";
            else ceza = "kesilecek bir şey bulunamadı";
            Sfx.Play("damga", .6f);
            View.I.Shake(.15f, .15f);
            UI.I.Toast("Yalan beyan cezası: " + ceza, 2.6f, UI.Red);
            Debug.Log($"OFIS gpa yalan: ceza={ceza} ammo={g.ammo} atas={g.atasCep}");
        }
    }

    // Geri cikis yon tabelasi: koyu tabela + sari ok yazisi.
    static void UpSign(Level L, float x, float y, string text)
    {
        var s = L.Deco("tabela_koyu", x, y, -2);
        L.Label(s.gameObject, text, 1.1f, 16, UI.Yellow);
    }

    // Arsivdeki acil kilitli kutu: 2 atasla acilir, bir kez.
    static IEnumerator AcilKutu(SpriteRenderer box)
    {
        var g = Game.I;
        if (g.dolapTaken.Contains("g2_acil_kutu")) { yield return UI.I.Talk("Deniz|Boş. Acil durum geçmiş."); yield break; }
        if (!g.SpendAtas(2)) { yield return UI.I.Talk($"Deniz|İki kilit, iki ataş. Bende {g.atasCep} tane var."); yield break; }
        g.dolapTaken.Add("g2_acil_kutu");
        box.color = Color.white;
        Sfx.Play("kapi_acil", .45f);
        Puff.Spawn((Vector2)box.transform.position + Vector2.up * .5f, 6, box.transform.parent, new Color(1f, .9f, .6f));
        Debug.Log("OFIS arsiv acil kutu acildi");
        yield return UI.I.Doc("ACİL DURUM KUTUSU", "\"Kriz anında açınız.\"\n\nİçinde: iki hazır mazeret ve hâlâ sıcak bir termos.\nKriz hiç bitmemiş belli ki.", "joker_termos");
        GiveAmmo(2); GiveTermos(1);
    }
}
