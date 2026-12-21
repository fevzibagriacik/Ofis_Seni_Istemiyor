using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Gun 1 mutfak ve 3. kat olaylari: sebil, Muhasebe (fis ayiklama), bitki, yazici, Ekip Lideri.

public static partial class Levels
{
    // Su sebili: v8 bardak lazim (plastik bardak kaldirildi). Zimmetli bardak Muhasebe'den, imzayla.
    static int sebilJoke;
    static IEnumerator Water()
    {
        var g = Game.I;
        if (g.su) { yield return UI.I.Talk("Deniz|Bardak zaten dolu."); yield break; }
        if (!g.bardak)
        {
            g.AddNeed("bardak", () => "Bardak bul.", () => Game.I.bardak);
            Sfx.Play("su", .3f);
            yield return UI.I.Talk(sebilJoke++ == 0
                ? new[] { "Sebil|(Glu glu.)", "Deniz|Bardak yok.", "Not|Plastik bardak kaldırıldı. Sürdürülebilirlik! Bardak için Muhasebe'ye zimmet." }
                : new[] { "Sebil|(Glu glu. Bardaksız olmaz.)" });
            yield break;
        }
        Sfx.Play("su", .6f);
        g.su = true;
        UI.I.Toast("+ Su", 2f, new Color(.2f, .45f, .7f));
        yield return UI.I.Talk("Deniz|Zimmetli bardakta zimmetsiz su.");
    }

    // Muhasebe: fis ayiklama mini oyunu. Basarirsa buyutec + zimmetli bardak verir; sonra sadece kendinden bahseder.
    static readonly string[][] MuhChat = {
        new[] { "Muhasebe|Excel dün klavyede uyumuş. 47 sayfa \"fffff\" yazmış.", "Muhasebe|Benim raporlarımdan anlamlı." },
        new[] { "Muhasebe|Tekne için fiş biriktiriyorum.", "Deniz|Teknen var mı?", "Muhasebe|Fişim var." },
        new[] { "Muhasebe|Saat 15:00'te yoga. Masanın altında.", "Muhasebe|Kimse bilmiyor. Sen hariç. Bak, şimdi sen de suç ortağısın." },
    };

    // st[0]: 0 ac, 1 doydu (fisler ayiklanmadi), 2 fisler bitti. st[1]: sohbet sirasi. st[2]: ac haldeyken konusma sayisi
    static IEnumerator Gossip(int[] st, GameObject psst)
    {
        var g = Game.I;
        if (st[0] == 2) { yield return Seq(st, 1, MuhChat, "Muhasebe|Excel uyuyor. Fişler bekliyor. Sen de git."); yield break; }
        if (st[0] == 0)
        {
            if (!g.dolmaDone)
            {
                g.AddNeed("muh", () => "Muhasebe'nin karnı aç.", () => Game.I.muhFed);
                yield return UI.I.Talk(st[2]++ == 0
                    ? new[] { "Muhasebe|Pşşt! Gel. Bir şey anlatacağım...", "Muhasebe|(Midesi guruldadı.)", "Muhasebe|Öğle arası bütçeden kesildi. Fişim var, yemeğim yok.", "Muhasebe|Aç karnına dedikodu olmaz." }
                    : new[] { "Muhasebe|(Midesi guruldadı. Sefer tasına bakıyor.)" });
                yield break;
            }
            yield return UI.I.Talk("Deniz|Annemin dolması. Ilık.",
                "Muhasebe|DOLMA! Biber mi yaprak mı?",
                "Deniz|Biber.",
                "Muhasebe|Yarısını yiyorum. Yarısı sana. Muhasebe böyle çalışır.");
            g.muhFed = true; g.dolmaYarim = true;
            st[0] = 1;
            Sfx.Play("dogru", .45f);
            UI.I.Toast("Yarım dolma kaldı.", 2.2f, new Color(.25f, .5f, .3f));
            yield return UI.I.Talk("Muhasebe|Karnım doydu, fişler doymadı. Ayıkla şunları.", "Muhasebe|Ofis gideri onay. Yönetici saçmalığı ret.");
        }
        else yield return UI.I.Talk("Muhasebe|Yine mi? Tamam. Bu sefer kalemi oku.");
        int r = 0;
        yield return UI.I.ReceiptGame(x => r = x);
        Debug.Log("OFIS fis oyun=" + r);
        if (r != 1) yield break;
        st[0] = 2;
        if (psst) psst.SetActive(false);
        yield return UI.I.Talk("Muhasebe|Al, bu büyüteç senin. Fişlerin küçük yazısından gözüm gitti.",
            "Muhasebe|Bir de bardak. Zimmetli. Kaybedersen maaşından.",
            "Deniz|Maaşım yok ki.",
            "Muhasebe|O zaman dikkat et.");
        g.buyutec = true; g.bardak = true;
        Sfx.Play("kontrol", .6f);
        UI.I.Toast("+ Büyüteç   (Q: aç / kapa)", 3.2f, UI.Green);
        UI.I.Toast("+ Zimmetli bardak", 2.6f, new Color(.2f, .45f, .7f));
        int got = g.AddAmmo(1);
        if (got > 0) UI.I.Toast("+1 mazeret: \"Muhasebeyle görüşmedeydim.\"", 2.5f, new Color(.30f, .40f, .55f));
        Debug.Log("OFIS muhasebe: buyutec + bardak");
    }

    // Kurumus bitki: once su lazim, sonra utangac bitkiyi sulama mini oyunu. Canlanirsa sarmasik buyur.
    // st[0] damla sayisi bardaklar arasinda korunur: her seferinde bastan sulanmaz.
    static IEnumerator PlantUse(Level L, SpriteRenderer plant, int[] st, Action onGrow)
    {
        var g = Game.I;
        if (!g.su)
        {
            yield return UI.I.Talk(st[0] > 0 ? "Deniz|Biraz canlandı. Bir bardak daha lazım." : "Deniz|Kurumuş. Benim CV'm gibi.");
            yield break;
        }
        int r = 0;
        yield return UI.I.Watering(st, x => r = x);
        Debug.Log($"OFIS sulama oyun={r} damla={st[0]}/{UI.WaterNeed}");
        if (st[0] >= UI.WaterNeed / 2 && r != 1) plant.sprite = Art.S("bitki_yari");
        if (r < 0) yield break;   // vazgecti: su elde kalir, ilerleme de
        g.su = false;
        if (r == 1) yield return Plant(L, plant, onGrow);
        else yield return UI.I.Talk("Deniz|Biraz canlandı. Bir bardak daha lazım.");
    }

    // Canlanan bitki: sarmasik tavana uzar, yapraklari basamak olur (3. kata gizli yol).
    static IEnumerator Plant(Level L, SpriteRenderer plant, Action onGrow)
    {
        onGrow();
        Sfx.Play("su", .6f);
        yield return new WaitForSeconds(.5f);
        plant.sprite = Art.S("bitki");
        Sfx.Play("buyume", .7f);
        View.I.Shake(.05f, 1.4f);
        var stem = L.Deco("sarmasik", 51.2f, 3.3f, 2);
        stem.drawMode = SpriteDrawMode.Tiled;
        stem.size = new Vector2(1, .05f);
        float[] ly = { 4.0f, 5.8f, 7.6f, 9.4f, 11.2f, 13.0f, 14.8f };
        // Not: bitis kosulu ayri bayrakla; float karsilastirmasi (Min ile kirpilan deger) Mono'da sonsuz donguye girebiliyor.
        const float maxH = 12.1f;
        float h = 0;
        int li = 0;
        bool full = false;
        while (!full)
        {
            h += 8f * Time.deltaTime;
            if (h >= maxH) { h = maxH; full = true; }
            stem.size = new Vector2(1, Mathf.Max(.05f, h));
            while (li < ly.Length && 3.3f + h >= ly[li]) { Leaf(L, li % 2 == 0 ? 50.5f : 51.9f, ly[li], li % 2 == 0); li++; }
            yield return null;
        }
        while (li < ly.Length) { Leaf(L, li % 2 == 0 ? 50.5f : 51.9f, ly[li], li % 2 == 0); li++; }
        L.Deco("cicek", 51.2f, 15.1f, 3);
        Debug.Log("OFIS sarmasik buyudu");
        yield return UI.I.Talk("Deniz|Sanırım bir şey başlattım.");
        Leak(plant, "Stajım bitti mi?");
    }

    static void Leaf(Level L, float x, float y, bool left)
    {
        var sr = L.Deco("yaprak", x, y - .44f, 4);
        sr.flipX = !left;
        var c = sr.gameObject.AddComponent<BoxCollider2D>();
        c.size = new Vector2(1.2f, .25f); c.offset = new Vector2(0, .44f - .125f); c.usedByEffector = true;
        var e = sr.gameObject.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 170;
        Sfx.Play("parca", .3f, .2f);
        Puff.Spawn(new Vector2(x, y), 4, L.R, new Color(.5f, .9f, .5f));
    }

    static readonly int[] printerJoke = new int[1];
    // Ekip Lideri formu yaziciya gonderir: kagit sikisir, E'ye bas bas cek.
    static IEnumerator PrinterUse(Printer pr, SpriteRenderer page)
    {
        var g = Game.I;
        if (!g.formAsked || g.form || g.signs > 0)
        {
            string[][] j = {
                new[] { "Yazıcı|Toner: %3. Sabır: %0." },
                new[] { "Yazıcı|A4 değil bu. A4'ün kuzeni." },
                new[] { "Yazıcı|Yazdırılıyor: oryantasyon, 47 sayfa. Kapak boş." },
            };
            yield return Seq(printerJoke, 0, j, "Yazıcı|(Küs. Konuşmuyor.)");
            yield break;
        }
        pr.jammed = true;
        Sfx.Play("sikisma", .6f);
        yield return UI.I.Talk("Yazıcı|KÂĞIT SIKIŞTI.");
        // gorev 017: reset deligine atas sok (1 atas) -> sikisma tek hamlede acilir
        if (g.atasCep >= 1)
        {
            int c = 0;
            yield return UI.I.Choice("Yazıcı", "Kâğıt sıkıştı. Ne yapacaksın?", new[] { "Elle çek (E'ye bas bas)", "Reset Deliğine Ataş Sok — 1 Ataş" }, x => c = x);
            if (c == 1 && g.SpendAtas(1))
            {
                Sfx.Play("kontrol", .5f);
                Debug.Log("OFIS yazici atasla acildi");
                yield return UI.I.Talk("Yazıcı|(Klik.) Sıkışma giderildi. Teşekkürler, değerli çalışan.", "Deniz|Bir ataş. On yıllık teknoloji.");
                page.gameObject.SetActive(false);
                g.form = true; pr.jammed = false;
                UI.I.Toast("+ İmza Talep Formu", 2.5f, UI.Green);
                Leak(pr.GetComponentInChildren<SpriteRenderer>(), "Yine bana kaldı.");
                yield break;
            }
        }
        var lbl = WorldLabel.Add(pr.gameObject, "Çek! [E] 0/8", new Vector2(0, 1.7f), 24, UI.Yellow);
        int n = 0; float at = 0;
        Vector3 p0 = page.transform.position;
        yield return null;
        while (n < 8)
        {
            at += Time.deltaTime;
            bool press = GameInput.KeyDown(KeyCode.E) || GameInput.KeyDown(KeyCode.Space) || (Game.auto && at > .12f);
            if (press)
            {
                at = 0; n++;
                Sfx.Play(n % 3 == 0 ? "sikisma" : "kagit", .5f, .2f);
                View.I.Shake(.04f, .1f);
                page.transform.position = p0 + new Vector3(-.04f * n, .02f * n, 0);
                lbl.text.text = $"Çek! [E] {n}/8";
            }
            yield return null;
        }
        UnityEngine.Object.Destroy(lbl);
        page.gameObject.SetActive(false);
        g.form = true; pr.jammed = false;
        Sfx.Play("kontrol", .6f);
        UI.I.Toast("+ İmza Talep Formu", 2.5f, UI.Green);
        yield return UI.I.Talk("Deniz|Biraz buruşuk. Kimse fark etmez.");
        Leak(pr.GetComponentInChildren<SpriteRenderer>(), "Yine bana kaldı.");
    }

    static IEnumerator Leader(Level L, SpriteRenderer page)
    {
        var g = Game.I;
        if (g.signs > 0) yield break;
        if (g.formEvents) { yield return UI.I.Talk("Ekip Lideri|Önce sonuçlarına katlan."); yield break; }
        if (!g.formAsked)
        {
            g.formAsked = true;
            yield return UI.I.Talk(
                "Ekip Lideri|İmza mı? Önce İmza Talep Formu.",
                "Deniz|Form nerede?",
                "Ekip Lideri|Yazıcıya gönderdim. Yazıcı bana küs.");
            page.gameObject.SetActive(true);
            Sfx.Play("kagit", .5f);
            Game.I.AddNeed("form", () => Game.I.form ? "Formu Ekip Lideri'ne götür." : "Formu bul.", () => Game.I.signs > 0);
            yield break;
        }
        if (!g.form) { yield return UI.I.Talk("Ekip Lideri|Form yoksa ben de yokum."); yield break; }
        yield return UI.I.Talk(g.fs.tries == 0 ? "Ekip Lideri|Doldur. Kapının altından izliyorum." : "Ekip Lideri|Yine mi sen? Doldur bakalım.");
        g.fs.tries++;
        int res = 0;
        yield return UI.I.FormGame2(g.fs, r => res = r);
        Debug.Log($"OFIS form sonuc={res} yanlis=[{string.Join(",", g.fs.wrong)}]");
        if (res == 0) { yield return UI.I.Talk("Ekip Lideri|Acele etme. Ben de etmiyorum."); yield break; }
        if (res < 0)
        {
            yield return UI.I.Talk(
                $"Ekip Lideri|{g.fs.wrong.Count} hata. Formu geri yolluyorum.",
                "Ekip Lideri|Hatalarının sonuçları da yolda.");
            g.StartCoroutine(Consequences(L, new List<int>(g.fs.wrong)));
            yield break;
        }
        g.form = false;
        yield return UI.I.Talk(
            "Ekip Lideri|Eksiksiz bir form. İlk defa görüyorum.",
            "Ekip Lideri|İmza. Saat 17:58, çıkabilirsin.");
        g.signs = 1;
        Player.I.SetPose("deniz_happy");
        Sfx.Play("jingle_imza", .7f);
        Puff.Spawn(Player.I.rb.position + Vector2.up, 12, L.R, UI.Yellow);
        UI.I.Toast("İMZA 1/3!", 3f, UI.Green);
        yield return new WaitForSeconds(1.2f);
        L.done = true;
    }
}
