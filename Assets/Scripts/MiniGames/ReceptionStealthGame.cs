using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Resepsiyon mini oyunu: Ziyaretci Kartini gizlice cek (kirmizi isik / yesil isik).
// Gorevli telefondayken (yesil) basili tut, kart sana kayar. Sari: bakmak uzere. Kirmizi: sana bakiyor, cekersen yakalanirsin.
// Sira sabri (18 sn) hep akar: beklemekle de kazanilmaz. 3 yakalanma ya da sabir bitince kaybedersin.

public partial class UI
{
    static readonly string[] Phone = {
        "Evet anneciğim... yedim. Çorba.",
        "Fikret'i suladım. Fikret benim bitkim.",
        "Dokuz yıldır bu masadayım. Masa da yoruldu.",
        "Kart mı? Bugün kimse istemedi.",
        "Ben çay insanıyım. Kahve makinesine selam vermem.",
        "Dizide ne oldu? Söyleme! ...Söyle.",
    };
    public const float RecPatience = 18f;   // sira sabri (sn)
    const float RecPull = .19f;              // basili tutunca saniyede kart ilerlemesi (~5,3 sn)

    public IEnumerator ReceptionGame(Action<int> done)   // 0 kart alindi, 1 yakalandi (guvenlik), 2 vazgecti, 3 sabir bitti
    {
        var pr = Mini("RESEPSİYON", "Telefondayken Space / E / tık basılı tut: kartı çek.   Esc: vazgeç", new Color(.72f, .32f, .38f), new Vector2(900, 640), out var bg);
        var p = pr.transform;
        Spr(p, "mbg_resepsiyon", new Vector2(0, -10), new Vector2(864, 488));
        var por = Spr(p, "por_resepsiyon_tel", new Vector2(-205, 60), new Vector2(210, 210));
        var ask = Lbl(p, "?", 64, Yellow, new Vector2(-150, 182), new Vector2(60, 70), TextAnchor.MiddleCenter, true);
        ask.enabled = false;
        var bub = Panel(p, Paper);
        Place(bub.gameObject, Mid, Mid, new Vector2(110, 168), new Vector2(330, 92));
        var bt = Txt(bub.transform, "", 21, Ink, TextAnchor.MiddleCenter);
        Stretch(bt.rectTransform, 12, 6, 12, 6);
        bt.horizontalOverflow = HorizontalWrapMode.Wrap;
        // kart: gorevlinin onunden (uzak) sana (yakin) kayar
        Vector2 cardFar = new Vector2(-110, -64), cardNear = new Vector2(20, -196);
        var card = Spr(p, "ziyaretci", cardFar, new Vector2(64, 46));
        var hand = Spr(p, "ui_el", cardFar + new Vector2(30, -40), new Vector2(44, 56));
        hand.enabled = false;
        // isik: yesil / sari / kirmizi
        var lamps = new Image[3];
        Color[] lampOn = { new Color(.30f, .85f, .45f), new Color(.98f, .80f, .25f), new Color(.95f, .28f, .26f) };
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(392, 128), new Vector2(52, 140), Mid);
        for (int i = 0; i < 3; i++) lamps[i] = Blk(p, new Color(.2f, .2f, .26f), new Vector2(392, 82 + i * 46), new Vector2(34, 34), Mid);
        // ust: sira sabri; sol ust: yakalanma; alt: kart ilerlemesi
        Lbl(p, "Sıra sabrı", 20, new Color(1, .85f, .7f), new Vector2(-300, 236), new Vector2(160, 26));
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(60, 236), new Vector2(504, 20), Mid);
        var pat = Blk(p, new Color(.95f, .62f, .28f), new Vector2(-190, 236), new Vector2(500, 14), new Vector2(0, .5f));
        var caughtP = new Image[3];
        for (int i = 0; i < 3; i++) { caughtP[i] = Spr(p, "ui_x", new Vector2(-400 + i * 34, 196), new Vector2(28, 28)); caughtP[i].color = new Color(1, 1, 1, .18f); }
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(0, -238), new Vector2(504, 22), Mid);
        var prog = Blk(p, Green, new Vector2(-250, -238), new Vector2(0, 16), new Vector2(0, .5f));
        Sprite tel = Art.S("por_resepsiyon_tel"), bak = Art.S("por_resepsiyon_bak"), yan = Art.S("por_resepsiyon_yan"), kiz = Art.S("por_resepsiyon_kizgin");

        int state = 0, bad = 0, li = UnityEngine.Random.Range(0, Phone.Length), res = 2;   // state: 0 telefonda (yesil), 1 bakmak uzere (sari), 2 bakiyor (kirmizi)
        float st = UnityEngine.Random.Range(1.4f, 2.4f), lineT = 0, patience = RecPatience, progress = 0, angry = 0, t = 0, caughtCool = 0;
        bool shot = false, caughtThisLook = false;
        yield return Release();
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (!Game.auto && QuitKey()) break;
            st -= dt; angry -= dt; caughtCool -= dt;
            patience -= dt;
            // durum makinesi: yesil -> sari (0.45 sn) -> kirmizi (0.9-1.5 sn) -> yesil
            if (st <= 0)
            {
                if (state == 0) { state = 1; st = .45f; Sfx.Play("blip", .35f); UiSquash(por.transform, 1.06f, .95f, .14f); }
                else if (state == 1) { state = 2; st = UnityEngine.Random.Range(.9f, 1.5f); caughtThisLook = false; bt.text = "Hm?"; }
                else { state = 0; st = UnityEngine.Random.Range(1.4f, 2.4f); lineT = 0; }
            }
            if (state == 0 && angry <= 0) { lineT -= dt; if (lineT <= 0) { lineT = 2.6f; bt.text = Phone[li++ % Phone.Length]; } }
            por.sprite = angry > 0 ? kiz : state == 2 ? bak : state == 1 ? yan : tel;
            ask.enabled = state == 1;
            for (int i = 0; i < 3; i++) lamps[i].color = i == state ? lampOn[i] : new Color(.2f, .2f, .26f);

            bool hold;
            if (Game.auto) hold = autoFail ? state == 2 : state == 0 && st > .15f;   // bilerek kaybet: hep bakarken ceker
            else hold = HoldKey();
            hand.enabled = hold;
            if (hold)
            {
                if (state == 2 && !caughtThisLook && caughtCool <= 0)
                {
                    // yakalandin: kart geri kayar, gorevli kizar
                    caughtThisLook = true; caughtCool = .8f;
                    bad++; angry = 1.0f;
                    caughtP[bad - 1].color = Color.white; StartCoroutine(Pop(caughtP[bad - 1].transform));
                    progress = Mathf.Max(0, progress - .15f);
                    bt.text = bad < 3 ? "Ne yapıyorsunuz orada?!" : "GÜVENLİK!";
                    UiShake(pr, 10f, .25f);
                    UiBurst(p, Vector2.Lerp(cardFar, cardNear, progress), Red, 7, "ui_yildiz", 150f, 14f);
                    Sfx.Play("hata", .5f);
                    st = Mathf.Max(st, .9f);   // biraz daha bakar
                }
                else if (state != 2) progress = Mathf.Min(1, progress + RecPull * dt);
            }
            card.rectTransform.anchoredPosition = Vector2.Lerp(cardFar, cardNear, progress);
            card.rectTransform.localScale = Vector3.one * Mathf.Lerp(.8f, 1.3f, progress);
            hand.rectTransform.anchoredPosition = card.rectTransform.anchoredPosition + new Vector2(26, -34);
            prog.rectTransform.sizeDelta = new Vector2(500 * progress, 16);
            pat.rectTransform.sizeDelta = new Vector2(500 * Mathf.Clamp01(patience / RecPatience), 14);
            pat.color = patience < 5 && Mathf.Repeat(t, .4f) < .2f ? Red : new Color(.95f, .62f, .28f);
            if (Game.auto && !shot && t > 1.2f) { shot = true; Game.I.Shot("mini_resepsiyon"); }
            if (progress >= 1) { res = 0; break; }
            if (bad >= 3) { res = 1; break; }
            if (patience <= 0) { res = 3; break; }
            yield return null;
        }
        hand.enabled = false; ask.enabled = false;
        if (res == 0) { bt.text = "...evet anneciğim. Kimse kart istemedi."; Sfx.Play("kontrol", .5f); UiBurst(p, cardNear, Yellow, 12, "ui_yildiz", 200f, 18f); UiFloatText(p, cardNear + new Vector2(0, 50), "KART SENDE!", Yellow, 26); }
        else if (res == 3) { por.sprite = kiz; bt.text = "İşiniz yoksa sırayı tutmayın!"; Sfx.Play("hata", .5f); }
        if (res != 2) yield return new WaitForSecondsRealtime(Game.auto ? .3f : 1.3f);
        Debug.Log($"OFIS resepsiyon gizli cekme sonuc={res} yakalanma={bad} ilerleme={progress:0.00} sabir={patience:0.0}");
        Destroy(bg);
        done(res);
    }
}
