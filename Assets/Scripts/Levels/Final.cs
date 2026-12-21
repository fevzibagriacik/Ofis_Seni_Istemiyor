using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Son gun · Kagit Dunyasi: Kadroya Gecis Formu'nun icinde 4 kat tirmanis.
// Dev muhurler (altinda kalma, ustune bin), murekkep, kutucuk platformlar (ustune basinca isaretlenir). Tepede dev GONDER: son form.
// Ayak yuksekligi: 1. kat 2, 2. kat 12, 3. kat 22, 4. kat 32.
public static partial class Levels
{
    public static Level Final()
    {
        var L = new Level("Final", "Son gün · Kadroya Geçiş Formu", 32, 40);
        L.top = "t_kagit_ust"; L.fill = "t_kagit"; L.slab = "t_form";
        L.inkMsg = "Mürekkebe düştün. Form ıslandı, sen de.";
        // 1. kat
        L.Fill(0, 31, 0, 0, '#');
        L.Fill(0, 10, 1, 1, '#'); L.Fill(11, 13, 1, 1, '~'); L.Fill(14, 31, 1, 1, '#');
        // 2. kat (sagdan girilir, soldan cikilir)
        L.Fill(0, 27, 10, 10, '#');
        L.Fill(0, 13, 11, 11, '#'); L.Fill(14, 16, 11, 11, '~'); L.Fill(17, 27, 11, 11, '#');
        // 3. kat (soldan girilir, sagdan cikilir)
        L.Fill(4, 31, 20, 20, '#');
        L.Fill(4, 11, 21, 21, '#'); L.Fill(12, 17, 21, 21, '~'); L.Fill(18, 31, 21, 21, '#');
        // 4. kat
        L.Fill(0, 27, 30, 31, '#');
        L.Fill(9, 10, 33, 33, '=');
        L.Build();
        L.Sky("bg_portal_gok");
        L.Layer("bg_cizgi", new Vector2(-10, -2), new Vector2(60, 48), new Vector2(.25f, .25f), -90);
        L.spawn = new Vector2(2.5f, 2);
        L.Flag(1.4f, 2);

        // 1. kat: murekkep cukuru, iki muhur, sagda yukari kutucuk
        Crusher.Add(L.R, 18.5f, 2, 7.4f, 1.3f, 0);
        Crusher.Add(L.R, 23f, 2, 7.4f, 1.3f, 1.4f);
        Checkbox(L, new Vector2(29.5f, 1), new Vector2(29.5f, 11), 2.2f, 1.2f);
        L.Atas(12.5f, 4.2f); L.Atas(20.8f, 2.6f); L.Ammo(26f, 2.6f);

        // 2. kat: muhurler + murekkep, solda yukari kutucuk
        L.Flag(26f, 12);
        Crusher.Add(L.R, 21f, 12, 17.4f, 1.1f, .5f);
        Crusher.Add(L.R, 9f, 12, 17.4f, 1.0f, 1.8f);
        Checkbox(L, new Vector2(1.5f, 11), new Vector2(1.5f, 21), 2.0f, 1.2f);
        L.Atas(15.5f, 14.4f); L.Atas(5f, 12.6f);

        // 3. kat: murekkep golu (kutucukla gec), muhur, sagda yukari kutucuk
        L.Flag(6f, 22);
        Checkbox(L, new Vector2(11.2f, 21.5f), new Vector2(18.8f, 21.5f), 2.4f, .8f);
        Crusher.Add(L.R, 24.5f, 22, 27.4f, .9f, .3f);
        Checkbox(L, new Vector2(30f, 21), new Vector2(30f, 31), 2.2f, 1.2f);
        L.Atas(15f, 24.6f); L.Atas(28f, 22.6f); L.Ammo(8f, 22.6f);

        // 4. kat: son muhur, dev kalem, GONDER
        L.Flag(25f, 32);
        Crusher.Add(L.R, 16f, 32, 37.4f, 1.0f, 0);
        L.Atas(9.5f, 35.4f);
        var pen = L.Deco("kalem_dev", 8.2f, 32, 2);
        pen.transform.localRotation = Quaternion.Euler(0, 0, -12);
        L.Deco("form_sayfa", 2.2f, 32, -2).transform.localScale = new Vector3(2.4f, 2.4f, 1);
        var send = L.Deco("gonder", 4.6f, 32, 4);
        send.gameObject.name = "gonder_dev";
        send.transform.localScale = new Vector3(1.6f, 1.6f, 1);
        L.Label(send.gameObject, "Kadroya Geçiş Formu", 2.1f, 18, UI.Yellow);
        Interact.Add(send.gameObject, "Gönder", () => Submit(L), 1.8f).radius = 2.2f;
        return L;
    }

    // Kutucuk platform: iki kutucuk yan yana, tek yonlu, iki nokta arasinda gider. Ustunde durunca isaretlenir.
    static void Checkbox(Level L, Vector2 a, Vector2 b, float speed, float wait)
    {
        var go = new GameObject("Kutucuk");
        go.transform.SetParent(L.R, false);
        var s1 = Art.Put("kutucuk", Vector2.zero, 8, go.transform); s1.transform.localPosition = new Vector3(-.5f, 0, 0);
        var s2 = Art.Put("kutucuk", Vector2.zero, 8, go.transform); s2.transform.localPosition = new Vector3(.5f, 0, 0);
        var col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(2f, .3f); col.offset = new Vector2(0, .85f);
        col.usedByEffector = true;
        var e = go.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 170;
        Mover.Add(go, a, b, speed, wait, true);
        var ck = go.AddComponent<CheckMark>(); ck.a = s1; ck.b = s2;
    }

    static IEnumerator Submit(Level L)
    {
        var g = Game.I;
        if (L.done) yield break;
        int r = 0;
        bool canRefuse = g.CoreLedgerCount() >= 8;   // gizli son: Demirbas Defteri'nin 8 ana kaydi da buyutecle okunmus olmali
        yield return UI.I.FinalForm(g.ffs, canRefuse, x => r = x, g.autoFinal);
        if (r == 0) yield break;
        if (r == 2)
        {
            yield return UI.I.Talk("Deniz|(Demirbaş Defteri'ni masaya koyar.)",
                "Deniz|Sekiz eski çalışanı eşyaya çevirdiniz. Sadık'tan Burak'a kadar hepsi defterde kayıtlı!",
                "Hoparlör|...Sayım durduruldu. SAYIM DURDURULDU!",
                "Hoparlör|Lütfen defteri bırakın. Defter de demirbaştır!",
                "Deniz|Madde 0: Stajyer istediği an reddedebilir. Reddediyorum. Hepsi adına.");
            g.ending = 2;
            L.done = true;
            yield break;
        }
        if (r == 1)
        {
            Sfx.Play("damga", .8f);
            View.I.Shake(.2f, .35f);
            Puff.Spawn(Player.I.rb.position + Vector2.up, 16, L.R, UI.Green);
            Player.I.SetPose("deniz_happy");
            yield return UI.I.Talk("Deniz|ONAYLANDI. Kadro!", "Deniz|Maaş kısmı boş mu kalmış?",
                "Deniz|Neden... oturmak istiyorum?", "Deniz|Dizlerim. Dört tane mi?");
            yield return Become(L);
            g.ending = 1;
            L.done = true;
            yield break;
        }
        // muhur kaydi: hak azalir
        if (g.ffs.tries >= 3) { g.ending = 3; L.done = true; yield break; }
        View.I.Shake(.12f, .2f);
        yield return UI.I.Talk(g.ffs.tries == 1 ? "Deniz|Mühür elimden kaydı. Sanki basılmamak istiyor." : "Deniz|Son hakkım. Bir kere daha kayarsa yerim dolar.");
    }

    // ================= sonlar =================
    public static SpriteRenderer epA, epB, epC;   // epilog oyunculari (ara sahne)

    // kadro: lobi, uc yil sonra. Kidemli Deniz merdivende oturur, yeni stajyer koliyle gelir.
    // kendi: bina disi, aksam. Deniz cikar; Kidemli'ye yardim ettiyse o ve Sadik kapida bekler.
    public static Level Epilog(string kind, Action onTalk)
    {
        var g = Game.I;
        Level L;
        epA = epB = epC = null;
        if (kind == "kadro")
        {
            L = new Level("Epilog", "3 yıl sonra", 24, 12);
            L.Fill(0, 23, 0, 1, '#');
            L.Build();
            L.Sky("bg_atriyum_gok");
            L.Layer("bg_sehir", new Vector2(-20, 0), new Vector2(120, 7.5f), new Vector2(.6f, .5f), -90);
            L.Layer("bg_cam", new Vector2(-5, 0), new Vector2(80, 30), new Vector2(.15f, .1f), -80, .9f);
            L.Deco("merdiven", 9, 1.9f, 3);
            L.Deco("resepsiyon", 14.5f, 2, 1);
            L.Npc("resepsiyonist", 14.8f, 2.55f, null, null, false, 0);
            L.Deco("pano", 4.2f, 3.2f, -4);
            epA = L.Npc("stajyer_koli", 0.6f, 2, null);
            epB = L.Deco("sandalye_deniz", 8.1f, 2, 6);          // Deniz: demirbas 0112
            L.Label(epB.gameObject, "DMB-0112", 1.35f, 15, new Color(1f, .55f, .5f));
            L.Deco("sandalye", 6.4f, 2, 5);                     // Sadik
            epC = L.Deco("kidemli_otur", 6.45f, 2 + 5f / 16, 6); // Kidemli, Sadik'in ustunde (Gun 1'deki gibi)
            L.Label(epC.gameObject, "Kıdemli", 1.6f, 17, UI.Yellow);
            L.spawn = new Vector2(1.2f, 2);
        }
        else
        {
            L = new Level("Epilog", "Kendi Yolun", 40, 12);
            L.top = "t_cephe_ust"; L.fill = "t_cephe";
            L.Fill(0, 39, 0, 1, '#');
            L.Build();
            L.Sky("bg_yuksek_gok");
            L.Layer("bg_sehir", new Vector2(-20, 0), new Vector2(120, 7.5f), new Vector2(.6f, .5f), -90);
            L.Tiled("bg_cephe", new Vector2(0, 2), new Vector2(6, 10), -60);
            L.Deco("kapi", 5.4f, 2, -2);
            L.Deco("bitki", 7f, 2, 2);
            L.spawn = new Vector2(4.6f, 2);
            float tx = 15;
            if (g.kidemliHelp)
            {
                epA = L.Npc("kidemli_idle", 11.5f, 2, "Kıdemli", UI.Yellow, true);
                epB = L.Deco("sandalye", 12.6f, 2, 4);
                tx = 10;
            }
            var z = Zone.Make(L.R, new Rect(tx, 2, 1.2f, 3), "Konusma");
            z.once = true;
            z.enter = p => onTalk?.Invoke();
        }
        return L;
    }

    // Ara sahne: bir figuru (iki kare) x'e yurut.
    public static IEnumerator Walk(SpriteRenderer sr, string baseName, float toX, float speed)
    {
        var bl = sr.GetComponent<Blink>(); if (bl) bl.enabled = false;
        float t = 0, y0 = sr.transform.position.y;
        while (sr && Mathf.Abs(sr.transform.position.x - toX) > .02f)
        {
            t += Time.deltaTime;
            var p = sr.transform.position;
            p.x = Mathf.MoveTowards(p.x, toX, speed * Time.deltaTime);
            p.y = y0 + (Mathf.Repeat(t, .36f) < .18f ? 0 : 1f / 16);
            sr.transform.position = p;
            sr.flipX = toX < p.x;
            sr.sprite = Art.S(baseName + ((int)(t * 6) % 2));
            yield return null;
        }
        if (sr) { var p = sr.transform.position; p.y = y0; sr.transform.position = p; sr.sprite = Art.S(baseName + "0"); }
        if (bl) bl.enabled = true;
    }
}

// Kutucuk: ustunde durunca isaretlenir (✓). Ayrilinca bos kalir; yalniz gorunum.
public class CheckMark : MonoBehaviour
{
    public SpriteRenderer a, b;
    bool on;
    void Update()
    {
        var p = Player.I;
        bool now = p && !p.dead && p.grounded && Mathf.Abs(p.rb.position.x - transform.position.x) < 1.15f &&
                   p.rb.position.y - (transform.position.y + 1f) > -.15f && p.rb.position.y - (transform.position.y + 1f) < .2f;
        if (now == on) return;
        on = now;
        a.sprite = b.sprite = Art.S(on ? "kutucuk_ok" : "kutucuk");
        if (on) Sfx.Play("cizim", .25f);
    }
}
