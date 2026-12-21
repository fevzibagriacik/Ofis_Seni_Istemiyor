using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Muhasebe mini oyunu: Fis Ayiklama. Ofis giderini onayla (sol, A), absurt yonetici masrafini reddet (sag, D).
// Her fise ~6 sn; sure dolarsa hata. 5 dogru = kazandin, 3 hata = "Yanlis fisle gelme!". Mini Oyun Jokeri (H): 1 hatayi siler
// ya da hata yoksa bu fisin dogru kutusunu parlatir. Ucuncu fisten sonra bazi masraflar ofis fisi kagidina yazilir: kaleme bak.

public partial class UI
{
    static readonly string[] FisOfis = {
        "A4 Kâğıt · 420 TL", "Yazıcı Toneri · 1.200 TL", "Çay & Şeker · 310 TL", "Stajyer Ataşları · 85 TL",
        "Tükenmez Kalem · 190 TL", "Su Damacanası · 150 TL", "Klasör Seti · 260 TL",
    };
    static readonly string[] FisLuks = {
        "Yat Yakıtı (Sinerji) · 84.000 TL", "VIP Golf Dersi · 29.000 TL", "Altın Kahve Fincanı · 9.500 TL", "Vizyon Spa Tatili · 45.000 TL",
        "Kedi İçin Makam Koltuğu · 18.000 TL", "Havalı Kupa (Kendime) · 4.200 TL", "Motivasyon DJ'i · 32.000 TL",
    };
    public const int FisNeed = 5, FisLives = 3;
    const float FisTime = 6f;

    public IEnumerator ReceiptGame(Action<int> done)   // 1 kazandi, 0 uc hata (kovuldu), -1 vazgecti
    {
        var pr = Mini("MUHASEBE · FİŞ AYIKLAMA", "A / ← / sol kutu: ONAYLA     D / → / sağ kutu: REDDET     Esc: vazgeç", new Color(.22f, .52f, .34f), new Vector2(900, 640), out var bg);
        var p = pr.transform;
        Spr(p, "mbg_fis", new Vector2(0, -10), new Vector2(864, 488));
        var por = Spr(p, "por_muhasebe", new Vector2(-330, 178), new Vector2(110, 110));
        Vector2 left = new Vector2(-278, -72), right = new Vector2(282, -72), mid = new Vector2(2, -60);
        var lBox = Btn(p, "ONAYLA", new Color(.18f, .52f, .32f, .92f), left + new Vector2(0, 92), new Vector2(196, 40), 22);
        var rBox = Btn(p, "REDDET", new Color(.66f, .18f, .18f, .92f), right + new Vector2(0, 92), new Vector2(196, 40), 22);
        Lbl(p, "Ofis gideri", 20, new Color(.8f, 1f, .85f), left + new Vector2(0, -150), new Vector2(220, 26));
        Lbl(p, "Yönetici masrafı", 20, new Color(1f, .8f, .8f), right + new Vector2(0, -150), new Vector2(220, 26));
        var lHit = Blk(p, new Color(1, 1, 1, 0), left, new Vector2(228, 260), Mid);
        var rHit = Blk(p, new Color(1, 1, 1, 0), right, new Vector2(228, 260), Mid);
        // ust: hata hakki (3 X) ve dogru sayaci; lamba seridinde konusma
        var lives = new Image[FisLives];
        for (int i = 0; i < FisLives; i++) lives[i] = Spr(p, "ui_x", new Vector2(250 + i * 38, 196), new Vector2(30, 30));
        var score = Lbl(p, "", 26, Yellow, new Vector2(330, 152), new Vector2(200, 32), TextAnchor.MiddleCenter, true);
        var say = Lbl(p, "Fişler birikti. Hadi.", 21, Color.white, new Vector2(2, 184), new Vector2(200, 80), TextAnchor.MiddleCenter, true);
        // fis: kagit + kalem yazisi; altinda sure cubugu
        var fis = Spr(p, "fis_ofis", mid, new Vector2(192, 224));
        var strip = Panel(fis.transform, Paper);
        Place(strip.gameObject, Mid, Mid, new Vector2(0, -38), new Vector2(240, 74));
        var fisT = Txt(strip.transform, "", 21, Ink, TextAnchor.MiddleCenter);
        Stretch(fisT.rectTransform, 8, 4, 8, 4);
        fisT.horizontalOverflow = HorizontalWrapMode.Wrap;
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(2, -232), new Vector2(264, 14), Mid);
        var timer = Blk(p, Yellow, new Vector2(-128, -232), new Vector2(260, 10), new Vector2(0, .5f));
        Image jokB = null;
        if (Game.I && Game.I.joker > 0) jokB = Btn(p, "", new Color(.62f, .48f, .12f), new Vector2(-330, 104), new Vector2(150, 44), 20);
        void JokLabel() { if (jokB) { jokB.GetComponentInChildren<Text>().text = $"JOKER (H) ×{Game.I.joker}"; jokB.gameObject.SetActive(Game.I.joker > 0); } }
        JokLabel();

        var bagOfis = new List<int>(); var bagLuks = new List<int>();
        int good = 0, errs = 0, res = -1, n = 0;
        bool shot = false, quit = false;
        void Lives() { for (int i = 0; i < FisLives; i++) lives[i].color = i < errs ? Color.white : new Color(1, 1, 1, .18f); score.text = $"{good}/{FisNeed}"; }
        Lives();
        yield return Release();
        while (good < FisNeed && errs < FisLives)
        {
            // yeni fis: tur ve kalem karisik; 3. fisten sonra bazen kagit yaniltir
            bool lux = n < 2 ? n == 1 : UnityEngine.Random.value < .5f;
            var bag = lux ? bagLuks : bagOfis; var src = lux ? FisLuks : FisOfis;
            if (bag.Count == 0) { for (int i = 0; i < src.Length; i++) bag.Add(i); Shuffle(bag); }
            string item = src[bag[0]]; bag.RemoveAt(0);
            bool disguise = n >= 2 && UnityEngine.Random.value < .35f;
            fis.sprite = Art.S(lux != disguise ? "fis_luks" : "fis_ofis");
            fisT.text = item.Replace(" · ", "\n");
            n++;
            // ustten kayarak gelir
            for (float k = 0; k < .22f; k += Time.unscaledDeltaTime) { fis.rectTransform.anchoredPosition = Vector2.Lerp(mid + new Vector2(0, 260), mid, k / .22f); yield return null; }
            fis.rectTransform.anchoredPosition = mid; fis.rectTransform.localRotation = Quaternion.identity;
            float t = 0, limit = Mathf.Max(4.6f, FisTime - (good + errs) * .2f), autoAt = UnityEngine.Random.Range(.5f, 1.1f);
            int pick = 0;   // -1 sol (onayla), 1 sag (reddet), 2 sure doldu, 9 vazgec
            bool hinted = false;
            while (pick == 0)
            {
                float dt = Time.unscaledDeltaTime; t += dt;
                timer.rectTransform.sizeDelta = new Vector2(260 * Mathf.Clamp01(1 - t / limit), 10);
                timer.color = t > limit - 1.5f && Mathf.Repeat(t, .3f) < .15f ? Red : Yellow;
                if (Game.auto)
                {
                    if (!shot && t > .35f) { shot = true; Game.I.Shot("mini_fis"); }
                    if (t > autoAt) pick = (autoFail ? !lux : lux) ? 1 : -1;
                }
                else
                {
                    if (QuitKey()) pick = 9;
                    else if (GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.LeftArrow) || (GameInput.MouseDown(0) && (Over(lHit.rectTransform) || Over(lBox.rectTransform)))) pick = -1;
                    else if (GameInput.KeyDown(KeyCode.D) || GameInput.KeyDown(KeyCode.RightArrow) || (GameInput.MouseDown(0) && (Over(rHit.rectTransform) || Over(rBox.rectTransform)))) pick = 1;
                    else if (jokB && Game.I.joker > 0 && (GameInput.KeyDown(KeyCode.H) || (GameInput.MouseDown(0) && Over(jokB.rectTransform))))
                    {
                        // joker: hata varsa birini sil; yoksa dogru kutuyu parlat
                        Game.I.joker--; JokLabel();
                        Sfx.Play("kontrol", .5f);
                        if (errs > 0) { errs--; Lives(); UiFloatText(p, new Vector2(290, 160), "-1 HATA", Green, 24); say.text = "Bunu görmedim."; }
                        else if (!hinted) { hinted = true; StartCoroutine(Flash(lux ? rBox : lBox, 1.6f)); say.text = "Psst. Şu kutu."; }
                        Debug.Log($"OFIS fis joker kullanildi kalan={Game.I.joker} hata={errs}");
                    }
                }
                if (pick == 0 && t >= limit) pick = 2;
                yield return null;
            }
            if (pick == 9) { quit = true; break; }
            bool ok = pick != 2 && (pick == 1) == lux;
            Vector2 to = pick == -1 ? left : pick == 1 ? right : mid + new Vector2(0, -300);
            for (float k = 0; k < .18f; k += Time.unscaledDeltaTime) { fis.rectTransform.anchoredPosition = Vector2.Lerp(mid, to, k / .18f); fis.rectTransform.localRotation = Quaternion.Euler(0, 0, pick * -20 * k / .18f); yield return null; }
            if (ok)
            {
                good++;
                Sfx.Play("dogru", .45f);
                UiBurst(p, to, Yellow, 9, "ui_yildiz", 170f, 16f);
                UiFloatText(p, to + new Vector2(0, 90), lux ? "REDDEDİLDİ!" : "ONAY!", lux ? Red : Green, 24);
                por.sprite = Art.S("por_muhasebe_fisilti");
                say.text = lux ? "Yat mı? Bu şirkette?!" : "Tamam. Kalem kalem.";
            }
            else
            {
                errs++;
                Sfx.Play("hata", .5f);
                UiShake(pr, 9f, .22f);
                por.sprite = Art.S("por_muhasebe_sok");
                say.text = pick == 2 ? "Uyuma! Fiş bekliyor." : disguise ? "Kâğıda bakma, kaleme bak!" : lux ? "Bu yönetici masrafı!" : "Bu ofis gideri!";
                StartCoroutine(Flash(lux ? rBox : lBox, .9f));   // dogrusu yanip soner
            }
            Lives();
            yield return new WaitForSecondsRealtime(Game.auto ? .2f : .55f);
            por.sprite = Art.S("por_muhasebe");
        }
        if (!quit)
        {
            if (good >= FisNeed) { res = 1; say.text = "Sen fiş okumayı biliyorsun."; por.sprite = Art.S("por_muhasebe_fisilti"); Sfx.Play("kontrol", .55f); UiBurst(p, mid, Yellow, 14, "ui_yildiz", 220f, 20f); }
            else if (errs >= FisLives) { res = 0; say.text = "Yanlış fişle gelme, çık dışarı!"; por.sprite = Art.S("por_muhasebe_sok"); Sfx.Play("hata", .55f); }
            if (Game.auto) Game.I.Shot(res == 1 ? "mini_fis_tamam" : "mini_fis_hata");
            yield return new WaitForSecondsRealtime(Game.auto ? .3f : 1.4f);
        }
        Debug.Log($"OFIS fis ayiklama sonuc={res} dogru={good} hata={errs} fis={n}");
        Destroy(bg);
        done(res);
    }

    // Dogru dugmeyi goster: yanip soner, buyur.
    IEnumerator Flash(Image b, float dur = .9f)
    {
        Color c0 = b.color;
        for (float k = 0; k < dur && b; k += Time.unscaledDeltaTime)
        {
            b.color = Mathf.Repeat(k, .22f) < .11f ? Color.Lerp(c0, Color.white, .55f) : c0;
            b.transform.localScale = Vector3.one * 1.1f;
            yield return null;
        }
        if (b) { b.color = c0; b.transform.localScale = Vector3.one; }
    }
}
