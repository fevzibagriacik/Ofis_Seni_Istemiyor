using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Imza formunda yanlis cevaplanan satirlarin dunyadaki sonuclari (kapi carpmasi, masraf kesintisi, toplanti...).

public static partial class Levels
{
    // ---------- yanlis form satirlarinin sonuclari ----------
    // Her yanlis satir kendi olayini dogurur: 0 maas -> ret zarfi yagmuru, 1 vesikalik -> flasla yeniden cekim,
    // 2 Soru #1 ve 3 Soru #2 -> sorunun turune gore bes olaydan biri (QuestionEvent).
    // Sorular form kapanirken kaydedilir: form yeniden acilip sorular degisse de dogru olay calisir.
    // Oyuncu olurse kalan olaylar iptal.
    public static IEnumerator Consequences(Level L, List<int> wrong)
    {
        var g = Game.I;
        g.formEvents = true;
        int d0 = g.deaths;
        var fs = g.fs;
        var slot = (int[])fs.qSlot.Clone(); var no = (int[])fs.qNo.Clone(); var pick = (int[])fs.pick.Clone();
        bool Alive() => g.deaths == d0 && g.level == L && !L.done && Player.I && !Player.I.dead;
        yield return new WaitForSeconds(.5f);
        foreach (int row in wrong)
        {
            while (g.locked > 0) yield return null;
            if (!Alive()) break;
            Debug.Log("OFIS sonuc olay " + row);
            if (row == 0) yield return ZarfRain(L, Alive);
            else if (row == 1) yield return FlashPhoto(L);
            else { int q = row - 2; yield return QuestionEvent(L, slot[q], no[q], pick[q]); }
            yield return new WaitForSeconds(.8f);
        }
        g.formEvents = false;
        Debug.Log($"OFIS sonuc bitti: olum={g.deaths - d0} pos={(Player.I ? Player.I.rb.position : Vector2.zero)}");
    }

    static IEnumerator QuestionEvent(Level L, int slot, int no, int pick)
    {
        Debug.Log($"OFIS soru olayi tur={slot} soru={no} cevap={pick}");
        string shout = UI.Pool[slot][no].shout;
        switch (slot)
        {
            case 0: return DoorSlam(L, shout);
            case 1: return KafeinTest(no == 0 && pick > Mathf.Clamp(Game.I.kahve, 0, 2), no == 0);
            case 2: return Masraf(L, shout, no);
            case 3: return Madde73();
            default: return LateMeeting();
        }
    }

    static IEnumerator DoorSlam(Level L, string shout)
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk("Ekip Lideri|" + shout));
        var p = Player.I;
        if (!p || p.dead) yield break;
        // kapi carpar: oyuncu asansor boslugunun ustunden geri savrulur
        if (p.rb.position.x > 58.5f) p.Teleport(new Vector2(60.2f, p.rb.position.y));
        Sfx.Play("dusme", .6f);
        View.I.Shake(.3f, .4f);
        p.Knock(new Vector2(-18f, 8f));
        UI.I.Toast("Kapı çarpıldı. Sen de.", 2.5f, UI.Red);
    }

    // Kahve makinesi her sayiyi sayar (1998'den beri): yanlis sayi -> el titremesi testi
    static IEnumerator KafeinTest(bool over, bool coffee)
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk(
            !coffee ? "Kahve makinesi|(Uzaktan) Bzzt! SAYI HATASI. Saymayı benden öğren." :
            over ? "Kahve makinesi|(Uzaktan) Bzzt! ABARTMA TESPİT EDİLDİ." : "Kahve makinesi|(Uzaktan) Bzzt! YALAN TESPİT EDİLDİ.",
            "Kahve makinesi|Kafein testi. Elin titremesin."));
        bool ok = true;
        yield return g.Lock(UI.I.SteadyHand(r => ok = r));
        if (!ok) g.Kill("Kafein testi: Elin titredi. Kalbin de.", "Kahve makinesi raporladı");
    }

    static IEnumerator Masraf(Level L, string shout, int v)
    {
        var g = Game.I;
        string who = v == 0 ? "Muhasebe|(Alt kattan) " : v == 1 ? "Kıdemli|(Çok aşağıdan) " : v == 3 ? "Otomat|(Uzaktan tıkırtı) " : "Yazıcı|(Kâğıt hışırtısı) ";
        yield return g.Lock(UI.I.Talk(who + shout, "Muhasebe|Kırtasiye masrafı kesiyorum."));
        if (g.atasCep >= 2)
        {
            // atasler muhasebeye gider: geri almak icin mutfaga in
            g.atasCep -= 2;
            for (int i = 0; i < 2; i++)
            {
                var a = Pickup.Add(L.R, "atas0", new Vector2(31.6f + i * .9f, 2.6f), () => Game.I.GotAtas(), "atas");
                Anim.Add(a.GetComponent<SpriteRenderer>(), Art.Frames("atas", 2), 3);
            }
            UI.I.Toast("-2 ataş: Muhasebe'nin masasına gitti.", 3f, UI.Red);
        }
        else if (g.ammo > 0) { g.ammo--; UI.I.Toast("-1 mazeret: kırtasiye masrafı.", 3f, UI.Red); }
        else UI.I.Toast("Kesecek bir şey bulamadı. Deftere yazdı.", 3f, UI.Red);
    }

    static IEnumerator Madde73()
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk(
            "Ekip Lideri|Madde 7.3: Bilmeceyi bilemeyen stajyer üç kat aşağı iner.",
            "Deniz|Hangi sözleşme?",
            "Ekip Lideri|Okumadan imzaladığın."));
        yield return g.Lock(Demote());
        UI.I.Toast("Mutfağa iade edildin.", 3f, UI.Red);
    }

    static IEnumerator Demote()
    {
        yield return UI.I.Fade(1, .3f);
        if (Player.I) Player.I.Teleport(new Vector2(48.6f, 2.05f));
        Sfx.Play("dusme", .5f);
        yield return new WaitForSeconds(.2f);
        yield return UI.I.Fade(0, .4f);
    }

    static IEnumerator LateMeeting()
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk("Takvim|Toplantı başladı. Geç kaldın.", "Deniz|Saat kaç ki?", "Takvim|Toplantı saati."));
        bool ok = true;
        g.invites++;
        yield return g.Lock(UI.I.Meeting("\"Geç Kalanlarla Hızlı Senkron\"", r => ok = r));
        if (!ok) g.Kill("14:00 toplantısında uyudun. Tutanağa geçtin.", "Toplantı tutanağı");
        else UI.I.Toast("Toplantı bitti. Karar: yeni toplantı 16:00.", 3f, UI.Blue);
    }

    // Vesikalik gulumsuyordu: IK flasla yeniden ceker. Goz kamasir, kisa sure ekran beyaz; kapidan biri cikar.
    static IEnumerator FlashPhoto(Level L)
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk("İK|(Hoparlör) Vesikalığınız resmî değil. Yeniden çekiyoruz.", "İK|Gülümsemeyin. Kıpırdamayın. Var olmayın."));
        Sfx.Play("fotokopi", .7f);
        yield return UI.I.Fade(1, .05f);
        UI.I.FadeColor(Color.white);
        yield return new WaitForSeconds(.15f);
        yield return UI.I.Fade(0, 1.6f);
        UI.I.FadeColor(Color.black);
        UI.I.Toast("Flaş! Gözlerin kamaştı.", 2.5f, UI.Red);
        var p = Player.I;
        if (p && !p.dead)
        {
            var d = Davet.Add(L.R, p.rb.position + new Vector2(-3.5f, 2.5f), p.rb.position + new Vector2(-6, 2), p.rb.position + new Vector2(2, 3), Invites);
            d.life = 10f; d.speed = 3.8f;
            Puff.Spawn(d.transform.position, 8, L.R, new Color(1f, .8f, .8f));
        }
        yield return new WaitForSeconds(1f);
    }

    static IEnumerator ZarfRain(Level L, Func<bool> alive)
    {
        var g = Game.I;
        yield return g.Lock(UI.I.Talk("İK|(Hoparlör) Maaş beklentiniz için teşekkürler.", "İK|Başka adaylarla ilerliyoruz. Hepsiyle."));
        Sfx.Play("alarm", .45f);
        UI.I.Toast("Ret yağmuru! Kaç!", 2.5f, UI.Red);
        for (int i = 0; i < 12 && alive(); i++)
        {
            var p = Player.I;
            Vector2 c = View.I.cam.transform.position;
            float x = Mathf.Clamp(p.rb.position.x + UnityEngine.Random.Range(-4.5f, 4.5f), c.x - View.HalfW + 1, c.x + View.HalfW - 1);
            if (i % 3 == 0) x = p.rb.position.x;   // her ucuncusu tam ustune
            float gy = Aile.Ground(x, p.rb.position.y + 1.5f);
            var w = new GameObject("RetIsaret");
            w.transform.SetParent(L.R, false);
            w.transform.position = new Vector2(x, gy);
            WorldLabel.Add(w, "!", new Vector2(0, .2f), 26, UI.Red);
            UnityEngine.Object.Destroy(w, .7f);
            yield return new WaitForSeconds(.4f);
            if (!alive()) break;
            Flyer.Drop(L.R, "zarf0", new Vector2(x, c.y + View.HalfH + .6f), 8f, c.y - View.HalfH - 2,
                "Maaş beklentisi: var. Pozisyon: yok.", "Ret zarfı yağmuru");
            yield return new WaitForSeconds(.3f);
        }
        yield return new WaitForSeconds(1.2f);
    }
}
