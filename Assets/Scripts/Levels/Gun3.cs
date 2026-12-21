using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gun 3 · Yonetim Kati. Lobi: yonetici asansoru izin ister (Madde 4) -> sokak: cam temizlik sepeti (vinc mini oyunu)
// -> cephe tirmanisi (pervazlar, hareketli sepetler, ruzgar, donen guvenlik kameralari, acil mail drone'lari) -> yonetim kati: sekreter (takvim) -> Genel Mudur (asansor konusmasi).
// Yururken yukseklik: pervaz (=) satir y -> ayak y+1. Sepet ust yuzu = sepet konumu.
public static partial class Levels
{
    static readonly string[][] CemilLines = {
        new[] { "Cemil|Molam. Bitince kırk kat cam silerim.", "Deniz|Ne zaman bitiyor?", "Cemil|Sözleşmede yazmıyor." },
        new[] { "Cemil|Genel Müdür'ü camdan gördüm. O beni görmedi." },
        new[] { "Cemil|Yukarıda rüzgâr başka. Burada mola başka." },
        new[] { "Cemil|Bu vinç benden eski. Ben de ondan yorgunum.", "Deniz|Kaç yıldır buradasın?", "Cemil|Kadroya geçmedim. O yüzden hâlâ yürüyorum." },
        new[] { "Cemil|Drone'lar ve kameralar cepheyi sahiplendi. İzinsiz cam silene ceza kesiyorlar." },
    };

    public static Level Gun3()
    {
        var g = Game.I;
        var L = new Level("Gun3", "Gün 3 · Yönetim Katı", 40, 52);
        L.top = "t_cephe_ust"; L.fill = "t_cephe"; L.slab = "t_pervaz";
        L.Fill(0, 39, 0, 1, '#');          // lobi + sokak (ayak 2)
        L.Fill(0, 12, 9, 9, '#');          // lobi tavani / sacak
        L.Fill(25, 39, 19, 19, '=');       // A0 20: cam temizlik rafi (dusenleri tutar)
        L.Fill(26, 28, 21, 21, '=');       // A 22
        L.Fill(30, 33, 23, 23, '=');       // B 24 (ruzgar sola)
        L.Fill(36, 38, 25, 25, '=');       // C 26
        L.Fill(26, 29, 33, 33, '=');       // D 34 (ruzgar saga)
        L.Fill(21, 23, 35, 35, '=');       // E 36
        L.Fill(34, 36, 39, 39, '=');       // G 40 (ruzgar sola)
        L.Fill(31, 33, 41, 41, '=');       // H 42
        L.Fill(0, 29, 42, 43, '#');        // yonetim kati (ayak 44)
        L.Fill(0, 29, 51, 51, '#');        // cati
        L.Build();
        L.Sky("bg_yuksek_gok");
        L.Layer("bg_sehir", new Vector2(-20, 0), new Vector2(120, 7.5f), new Vector2(.6f, .35f), -90);
        L.Layer("bg_bulut", new Vector2(-10, 14), new Vector2(80, 3.75f), new Vector2(.3f, .25f), -88, .8f);
        L.Tiled("bg_cephe", new Vector2(13, 2), new Vector2(27, 40), -60);
        L.Tiled("bg_cam", new Vector2(0, 2), new Vector2(13, 7), -59, .95f);
        L.Tiled("bg_yonetim", new Vector2(0, 44), new Vector2(30, 7), -58);
        for (int x = 0; x < 30; x++) L.Deco("t_hali_ust", x, 43, 1);
        L.spawn = new Vector2(2.5f, 2);
        L.Flag(1.4f, 2);
        L.root.AddComponent<MusicZone>().pick = p => p.y > 43 ? "muzik_yonetim" : (p.x < 13 && p.y < 9 ? "muzik_lobi" : "muzik_cephe");

        // ---------- lobi: yonetici asansoru ----------
        var lift = L.Deco("asansor_yon", 7.6f, 2, 3);
        L.Label(lift.gameObject, "40. KAT", 2.45f, 16, UI.Yellow);
        int lt = 0;
        Interact.Add(lift.gameObject, "Asansör", () => ExecLift(lt++), 2.2f);
        L.Deco("bitki", 11.6f, 2, 2);
        L.Deco("tabela_koyu", 4.6f, 3.6f, -2);

        // ---------- sokak: Cemil, sepet, vinc ----------
        var cemil = L.Npc("cemil", 18.4f, 2, "Cemil", new Color(.7f, .85f, 1f));
        var cst = new int[1];
        Interact.Add(cemil.gameObject, "Konuş", () => Seq(cst, 0, CemilLines, "Cemil|Molam bitmedi. Sözleşmede yazmıyor."), 1.6f);
        L.Deco("kutu_arsiv", 17.2f, 2, 2);
        var gd = Gondola.Add(L.R, new Vector2(22.6f, 2.25f), 42);
        Art.Put("vinc", Vector2.zero, 12, gd.transform).transform.localPosition = new Vector3(-1.0f, 0, 0);
        L.Deco("vinc", 22.6f, 41.0f, 3);
        var crank = new float[1];
        Interact.Add(gd.gameObject, "Vinç", () => CrankUp(L, gd, crank), 1.4f).radius = 2.0f;
        // sepet yukarida iken sokaga dusmek: ret (kontrol noktasi sepetin ustu)
        var street = Zone.Make(L.R, new Rect(13, 1.9f, 27, 1.2f), "Sokak");
        street.enter = p => { if (g.gondolaUp && g.locked == 0) g.Kill("Cepheden sokağa indin. En hızlı yol, ama sayılmaz.", "Kısa yoldan indin"); };

        // ---------- cephe ----------
        // gorev 018: kontrol noktalari kamera konisi, drone ve ruzgar disinda (dogar dogmaz yakalanma yok)
        L.Flag(26.8f, 22);                                                            // A pervazi: cam1 konisinin disi
        Gust.Add(L.R, new Rect(29.5f, 24, 5, 2.6f), -1, 0);
        var m1 = Gondola.Add(L.R, new Vector2(34, 26), 52);
        m1.m.a = new Vector2(34, 26); m1.m.b = new Vector2(34, 32); m1.m.speed = 1.7f; m1.m.wait = 1.1f; m1.m.paused = false;
        L.Flag(26.4f, 34);                                                            // D pervazinin sol ucu
        Gust.Add(L.R, new Rect(27.6f, 34, 3.2f, 2.6f), 1, 1.3f);                      // bayragi itmez
        var m2 = Gondola.Add(L.R, new Vector2(26, 38), 42);
        m2.m.a = new Vector2(26, 38); m2.m.b = new Vector2(33, 38); m2.m.speed = 2.0f; m2.m.wait = .9f; m2.m.paused = false;
        Gust.Add(L.R, new Rect(33.5f, 40, 4.5f, 2.6f), -1, .6f);
        // gorev 017: guvercinler yerine donen guvenlik kameralari (koni + Raycast2D) ve acil mail drone'lari (FSM + A*)
        var cam1 = SecurityCamera2D.Add(L.R, new Vector2(31.6f, 26.3f), 0f);         // B pervazinin ustu
        SecurityCamera2D.AddBox(L, cam1, 26.4f, 22);                                  // A pervazinda reset kutusu
        var cam2 = SecurityCamera2D.Add(L.R, new Vector2(23.2f, 38.2f), 2.3f);       // E pervazinin ustu
        cam2.sweep = 50f;
        cam2.range = 4.5f;                                                            // D pervazindaki bayraga uzanmaz
        SecurityCamera2D.AddBox(L, cam2, 28.6f, 34);                                  // D pervazinda reset kutusu
        CorporateDrone2D.contacts = 0;
        CorporateDrone2D.Add(L.R, new Vector2(30.5f, 37.2f), new Vector2(30.0f, 37.8f), new Vector2(33.5f, 37.8f));   // D bayraginin gorus menzili disinda
        CorporateDrone2D.Add(L.R, new Vector2(36.2f, 42.6f), new Vector2(34.5f, 43.2f), new Vector2(38.5f, 43.2f));
        L.Ammo(37.5f, 26.6f); L.Ammo(22.5f, 36.6f);
        L.Atas(26.4f, 23.4f); L.Atas(37.5f, 27.6f); L.Atas(27f, 35.4f); L.Atas(22f, 37.4f); L.Atas(35.5f, 41.4f); L.Atas(38.5f, 9f); L.Atas(5f, 10.6f);

        // ---------- yonetim kati ----------
        L.Flag(27.5f, 44);
        var door = L.Deco("gm_kapi", 3.4f, 44, 3);
        L.Label(door.gameObject, "Genel Müdür", 2.9f, 17, UI.Yellow);
        Interact.Add(door.gameObject, "Kapı", () => GmDoor(L), 2.4f).radius = 1.8f;
        L.Deco("asansor_yon", 8.6f, 44, 3);
        L.Npc("sekreter", 15.4f, 44.55f, null, null, false, 6);
        var desk = L.Deco("sekreter_masa", 15f, 44, 7);
        L.Label(desk.gameObject, "Sekreter", 1.9f, 17, new Color(1f, .75f, .85f));
        var cal = new int[2 * UI.CalCount]; cal[0] = -1;
        Interact.Add(desk.gameObject, "Sekreter", () => Secretary(cal), 1.8f).radius = 1.9f;
        L.Deco("tablo", 20.5f, 46.4f, -4); L.Deco("tablo", 25f, 46.6f, -4);
        Etiket.Add(door.gameObject, "et_0001", "Makam koltuğu: DMB-0001\nKurucu · Kadro: 1979\n\"Hâlâ buradayım.\"", new Vector2(.5f, 1.3f));
        Etiket.Add(desk.gameObject, "et_sekreter", "Masa: DMB-0074\nSevim A. · Sekreter\nKadro: 2013", new Vector2(-.6f, .5f));
        Dolap(L, 24.2f, 44, "TERMOS + TORPİL KARTI", "Yönetim katının acil çekmecesi.\n\nKahve Termosu (C: iç) ve Mini Oyun Jokeri.\nGenel Müdür'ün takvimi için tam zamanında.", "joker_termos", () => { GiveTermos(1); GiveJoker(1); }, null, "g3_yonetim");
        L.Deco("bitki", 11.4f, 44, 2); L.Deco("bitki", 29.2f, 44, 2);
        return L;
    }

    static IEnumerator ExecLift(int n)
    {
        var g = Game.I;
        if (n == 0)
            yield return UI.I.Talk(
                "Asansör|Yönetici asansörü. Kart okutun.",
                "Deniz|Ziyaretçi kartım var.",
                "Asansör|Madde 4: Asansör izne tabidir. İzniniz: yok.");
        else yield return UI.I.Talk(n % 2 == 1 ? "Asansör|İzin: hâlâ yok." : "Asansör|Merdiven de yok. Kırk kat. İyi günler.");
        g.AddNeed("yukari", () => "Yukarı başka yol bul.", () => g.gondolaUp);
    }

    static IEnumerator CrankUp(Level L, Gondola gd, float[] st)
    {
        var g = Game.I;
        if (g.gondolaUp) yield break;
        // sepete bin
        Player.I.Teleport(new Vector2(gd.rb.position.x + .4f, gd.rb.position.y + .05f));
        yield return new WaitForSeconds(.15f);
        int r = 0;
        yield return UI.I.Crank(st, x => r = x);
        if (r != 1) yield break;
        Sfx.Play("kol", .5f);
        yield return gd.MoveTo(20f, 3.6f);
        g.gondolaUp = true;
        g.checkpoint = new Vector2(gd.rb.position.x + .4f, 20.1f);
        Debug.Log("OFIS sepet yukarida (20. kat)");
        yield return UI.I.Talk("Deniz|Yirminci kat. Aşağı bakmıyorum.", "Deniz|Baktım.");
    }

    static IEnumerator Secretary(int[] cal)
    {
        var g = Game.I;
        if (g.randevu) { yield return UI.I.Talk("Sekreter|Randevunuz 14:00. Saat 13:59."); yield break; }
        if (cal[0] < 0)
            yield return UI.I.Talk(
                "Sekreter|Genel Müdür'ün takvimi dolu.",
                "Deniz|Beş dakika?",
                "Sekreter|Bulursanız sizin.");
        int r = 0;
        yield return UI.I.Calendar(cal, x => r = x);
        if (r != 1) yield break;
        g.randevu = true;
        UI.I.Toast("+ Randevu kartı", 2.5f, UI.Green);
        yield return UI.I.Talk("Sekreter|Beş dakika. Ama o aşağı iniyor olacak.", "Deniz|Asansörde mi konuşacağız?");
        if (!g.clues.Contains("cal_sayim"))
        {
            g.clues.Add("cal_sayim");
            yield return UI.I.Doc("TAKVİM · CUMA", "09:00  Sinerji kahvaltısı\n11:00  Vizyon\n14:00  Stajyer Deniz (5 dk)\n18:00  DEMİRBAŞ SAYIMI\n          Yeni kayıt: 0112 · Deniz\n          Yer: Lobi, merdiven başı", null);
            yield return UI.I.Talk("Deniz|Cuma 18:00. \"Yeni kayıt: Deniz\"...", "Deniz|Beni neye kaydediyorlar?");
        }
    }

    static IEnumerator GmDoor(Level L)
    {
        var g = Game.I;
        if (L.done || g.signs >= 3) yield break;
        if (!g.randevu)
        {
            yield return UI.I.Talk("Deniz|(Tık tık.)", "Genel Müdür|Randevu?", "Deniz|...", "Genel Müdür|Randevusuz stajyer, stajyer sayılmaz.");
            g.AddNeed("randevu", () => "Randevu al.", () => g.randevu);
            yield break;
        }
        yield return UI.I.Talk("Genel Müdür|Stajyer Deniz. Beş dakikan var.", "Genel Müdür|Ben iniyorum. Asansörde anlat.");
        while (true)
        {
            int r = 0;
            yield return UI.I.Pitch(x => r = x);
            if (r == 1) break;
            yield return UI.I.Talk("Genel Müdür|Zemin kat. Ben burada iniyorum.");
            int c = 0;
            yield return UI.I.Choice("Genel Müdür", "Bir tur daha?", new[] { "Evet", "Sonra" }, x => c = x);
            if (c != 0) yield break;
            yield return UI.I.Talk("Genel Müdür|Kırk kat. Son tur.");
        }
        yield return UI.I.Talk(
            "Genel Müdür|Sinerji. Vizyon. Çevik. İkna oldum.",
            "Genel Müdür|Ne imzaladığımı sorma.",
            "Deniz|Sormam. Kimse sormuyor.",
            "Genel Müdür|Harika. Cuma 18:00'de yerin hazır. Lobi, merdiven başı.",
            "Deniz|Masam orada mı?",
            "Genel Müdür|Masa değil. Yerin.");
        g.signs = 3;
        Player.I.SetPose("deniz_happy");
        Sfx.Play("jingle_imza", .7f);
        Puff.Spawn(Player.I.rb.position + Vector2.up, 12, L.R, UI.Yellow);
        UI.I.Toast("İMZA 3/3!", 3f, UI.Green);
        Debug.Log("OFIS imza 3 (Genel Mudur)");
        yield return new WaitForSeconds(1.2f);
        L.done = true;
    }
}
