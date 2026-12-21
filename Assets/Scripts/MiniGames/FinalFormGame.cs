using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Son gun Kadroya Gecis Formu: ad alani, fotograf, sallanan muhur; Madde 0 (8/8 defter) ile Sirketi Ifsa Et.

// v7 mini oyunlari (Gun 2, Gun 3, son gun). Her biri once dunyada bir ihtiyacla acilir (karanlik, buhar, dosya...).
// Az yazi: tek satir yardim + canli gosterim (hayalet el / tus). Otomatik testte kendi oynar; UI.autoFail = bilerek kaybet.
public class FinalState
{
    public int[] pick = { -1, -1, -1, -1, -1 };
    public int[] mark = new int[5];          // 0 bilinmiyor, 1 dogru, -1 yanlis (son gonderim)
    public int[] qv = { -1, -1, -1, -1, -1 };   // v8: her satirin havuzdaki sorusu (yanlis olan degisir)
    public readonly List<int> wrong = new List<int>();
    public int tries;
    public string name = "";                 // v8: ad alani (numaraya donusur)
    public bool photo;                       // v8: fotograf cekildi mi
}

// Son form: KADROYA GECIS FORMU (Coktan secmeli soru yok — 3 fiziksel/surprizli adim!)
// 1) Ad alani: yazdigin ad "DMB-0112"ye donusur.
// 2) Fotograf: cekince Deniz yerine sandalye cikar.
// 3) Sallanan DEMIRBAS muhru: yesil alanda damgala (Kadro sonu), 3 iska = Pozisyon Doldu,
//    YA DA buyutecle (Q) alttaki Madde 0'i oku: Demirbas Defteri 8/8 ise SIRKETI IFSA ET & REDDET (gizli son).
public class FinQv
{
    public string q; public string[] o; public int right;
    public FinQv(string q, int right, params string[] o) { this.q = q; this.right = right; this.o = o; }
}

public partial class UI
{
    static readonly string[] FineLines = {
        "Ek-12: Bu form demirbaş kayıt formudur. İmza ile personel envantere girer.",
        "Kayıtlı demirbaş yerinden oynatılmaz. Bakım: yılda bir yağlama.",
        "Maaş: Demirbaşlar maaş almaz. Sorulursa gıcırdar.",
        "Madde 0: 8/8 KANIT TAMAM — ŞİRKETİ İFŞA ET & REDDET",
    };
    // Madde 0: Demirbas Defteri 8/8 degilse ifsa icin kanit yetersiz; 8/8 ise kirmizi parlar ve tiklanir.
    static string FineHidden => $"Madde 0: İfşa için kanıt yetersiz. Demirbaş Defteri: {(Game.I ? Game.I.CoreLedgerCount() : 0)}/8";
    const string FineRefuse = "Madde 0: <color=#C0302A>8/8 KANIT TAMAM — ŞİRKETİ İFŞA ET & REDDET</color>";

    public IEnumerator FinalForm(FinalState fs, bool canRefuse, Action<int> done, int[] autoPick = null)   // 1 onay, -1 hata, 2 reddet, 0 kapatti
    {
        string prevMusic = Sfx.Current;
        Sfx.Music("muzik_form", .38f);
        var bgI = Box(root, new Color(.03f, .03f, .07f, .82f)); Stretch(bgI.rectTransform); bgI.transform.SetAsLastSibling();
        var paper = Panel(bgI.transform, Paper);
        Place(paper.gameObject, Mid, Mid, Vector2.zero, new Vector2(1040, 690));
        var P = paper.transform; var PR = paper.rectTransform;
        var head = Panel(P, Red);
        Place(head.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(1024, 62));
        var ht = Txt(head.transform, "KADROYA GEÇİŞ FORMU", 32, Color.white, TextAnchor.MiddleLeft, true); Stretch(ht.rectTransform, 22, 0, 22, 0);
        var tt = Txt(head.transform, $"Hak {3 - fs.tries}/3", 24, new Color(1, 1, 1, .9f), TextAnchor.MiddleRight); Stretch(tt.rectTransform, 22, 0, 22, 0);

        // --- 1) Ad (DMB-0112'ye donusur) + 2) Fotograf (Sandalye cikar) ---
        Lbl(P, "1. Ad Soyad", 22, Ink, new Vector2(-410, 232), new Vector2(170, 40), TextAnchor.MiddleLeft);
        var nameBox = Blk(P, Color.white, new Vector2(-155, 232), new Vector2(330, 48), Mid);
        var nameT = Lbl(P, fs.name, 26, fs.name != "" ? new Color(.55f, .18f, .2f) : Ink, new Vector2(-150, 232), new Vector2(316, 44), TextAnchor.MiddleLeft);
        var nameNote = Lbl(P, fs.name != "" ? "Ad gerekmez. Numara yeterli." : "Adını yaz...", 17, Red, new Vector2(-155, 196), new Vector2(330, 24), TextAnchor.MiddleLeft);

        Lbl(P, "2. Fotoğraf", 22, Ink, new Vector2(105, 232), new Vector2(130, 40), TextAnchor.MiddleLeft);
        var shoot = Btn(P, "ÇEK", Blue, new Vector2(228, 232), new Vector2(96, 46), 22);
        Blk(P, new Color(.80f, .82f, .88f), new Vector2(328, 230), new Vector2(72, 82), Mid);
        var photoImg = Spr(P, "silu", new Vector2(328, 228), new Vector2(58, 70));
        photoImg.color = new Color(.3f, .3f, .38f, .45f);
        var photoNote = Lbl(P, "", 18, WGrn, new Vector2(422, 230), new Vector2(110, 26), TextAnchor.MiddleLeft);
        void ShowPhoto() { photoImg.sprite = Art.S("sandalye_deniz"); photoImg.color = Color.white; photoNote.text = "Uygun."; }
        if (fs.photo) ShowPhoto();

        // --- 3) FIZIKSEL DEMIRBAS MUHRU (sallanan damga hizalama — coktan secmeli soru yok!) ---
        var sealBox = Panel(P, new Color(.88f, .85f, .78f));
        Place(sealBox.gameObject, Mid, Mid, new Vector2(0, 32), new Vector2(920, 230));
        Lbl(sealBox.transform, "3. KADRO MÜHRÜ · Kırmızı mühür yeşil kutudayken DAMGALA!", 23, Ink, new Vector2(0, 82), new Vector2(880, 34));
        const float half = 360f;
        Blk(sealBox.transform, new Color(.74f, .71f, .64f), new Vector2(0, 14), new Vector2(half * 2, 54), Mid);
        var targetSeal = Blk(sealBox.transform, new Color(.22f, .68f, .40f, .85f), new Vector2(0, 14), new Vector2(132, 54), Mid);
        Lbl(targetSeal.transform, "ONAY", 20, Color.white, Vector2.zero, new Vector2(120, 34));
        var stampObj = Panel(sealBox.transform, Red);
        var stampR = Place(stampObj.gameObject, Mid, Mid, new Vector2(-half, 14), new Vector2(124, 64));
        var stampTxt = Txt(stampObj.transform, "DEMİRBAŞ", 19, Color.white, TextAnchor.MiddleCenter, true);
        Stretch(stampTxt.rectTransform, 4, 0, 4, 0);
        var stampBtn = Btn(sealBox.transform, "MÜHÜR BAS  (Space / Tık)", Red, new Vector2(0, -68), new Vector2(360, 56), 24);

        // --- Altta kucuk yazi (yalniz buyutecle Q -> Madde 0 REDDEDEBILIR) ---
        const float FL = -490, FW = 580, LH = 22, Z = 2.4f;
        float[] fy = { -188, -210, -232, -254 };
        var fineLines = new string[4];
        for (int i = 0; i < 4; i++) fineLines[i] = i == 3 && !canRefuse ? FineHidden : FineLines[i];
        var lensFrame = Blk(P, new Color(.12f, .12f, .16f), Vector2.zero, new Vector2(436, 70), Mid);
        var lensIn = Blk(lensFrame.transform, Paper, Vector2.zero, new Vector2(424, 58), Mid);
        lensIn.gameObject.AddComponent<RectMask2D>();
        var zt = Txt(lensIn.transform, "", 26, Ink, TextAnchor.MiddleLeft);
        zt.horizontalOverflow = HorizontalWrapMode.Overflow; zt.supportRichText = true;
        var ztr = zt.rectTransform;
        ztr.anchorMin = ztr.anchorMax = new Vector2(.5f, .5f); ztr.pivot = new Vector2(0, .5f);
        ztr.sizeDelta = new Vector2(FW * Z + 300, 50);

        var cw = new float[4];
        for (int i = 0; i < 4; i++) { zt.text = fineLines[i]; cw[i] = zt.preferredWidth / Z / Mathf.Max(1, fineLines[i].Length); }
        zt.text = "";
        lensFrame.gameObject.SetActive(false);
        float len3 = cw[3] * fineLines[3].Length;
        for (int i = 0; i < 4; i++)
        {
            float x = FL;
            foreach (var wd in fineLines[i].Split(' '))
            {
                float ww = wd.Length * cw[i];
                if (x + ww > FL + FW) break;
                Blk(P, new Color(.55f, .56f, .62f, .55f), new Vector2(x + ww / 2, fy[i]), new Vector2(ww, 5), Mid);
                x += ww + cw[i];
            }
        }
        for (int i = 0; i < 3; i++) Spr(P, "imza_serit", new Vector2(-450 + i * 86, -298), new Vector2(72, 30));
        Lbl(P, "İmzalar: Ekip Lideri · İK · Genel Müdür", 18, new Color(.3f, .32f, .4f), new Vector2(-280, -328), new Vector2(440, 26), TextAnchor.MiddleLeft);
        if (Game.I.buyutec) Lbl(P, "Q: büyüteç (alt yazıyı oku)", 18, new Color(.45f, .46f, .55f), new Vector2(180, -328), new Vector2(280, 26), TextAnchor.MiddleLeft);
        var msg = Lbl(P, "", 22, Red, new Vector2(0, -142), new Vector2(820, 32), TextAnchor.MiddleCenter);

        int res = -9, li = -1, autoStage = 0;
        float t = 0, autoT = .5f, nameIdle = 0, sealX = 0, stampX = -half;
        bool lensOn = false, nameFocus = fs.name == "", morphing = false, seen0 = false;
        string typed = "";
        Vector2 autoLens = new Vector2(FL, fy[3]);

        bool Ready() => fs.name != "" && fs.photo;
        IEnumerator Morph()
        {
            morphing = true; nameFocus = false;
            var chars = typed.ToCharArray();
            for (int k = 0; k < chars.Length; k++) { chars[k] = "0112"[k % 4]; nameT.text = new string(chars); Sfx.Play("blip", .2f, .3f); yield return WaitR(.07f); }
            yield return WaitR(.25f);
            fs.name = "DMB-0112"; nameT.text = fs.name; nameT.color = new Color(.55f, .18f, .2f);
            nameNote.text = "Ad gerekmez. Numara yeterli.";
            Sfx.Play("damga", .5f);
            Debug.Log("OFIS final form ad -> DMB-0112");
            morphing = false;
        }
        IEnumerator Flash()
        {
            Sfx.Play("fotokopi", .5f);
            var fl = Box(P, Color.white); Stretch(fl.rectTransform);
            for (float k = 0; k < .32f; k += Time.unscaledDeltaTime) { fl.color = new Color(1, 1, 1, 1 - k / .32f); yield return null; }
            Destroy(fl.gameObject);
            fs.photo = true; ShowPhoto();
            Sfx.Play("sikisma", .35f);
        }
        void SetLens(bool on) { lensOn = on; lensFrame.gameObject.SetActive(on); Sfx.Play("blip", .3f); if (on) lensFrame.transform.SetAsLastSibling(); }
        yield return null;

        while (res == -9)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = 0; break; }

            // Sallanan muhur
            sealX = Mathf.Sin(t * .7f) * 90f;
            targetSeal.rectTransform.anchoredPosition = new Vector2(sealX, 14);
            stampX = Mathf.Sin(t * (2.6f + fs.tries * .55f)) * (half - 64);
            stampR.anchoredPosition = new Vector2(stampX, 14);
            bool aligned = Mathf.Abs(stampX - sealX) < 76f;

            bool tryStamp = false;
            if (Game.auto)
            {
                autoT -= dt;
                if (autoT <= 0)
                {
                    autoT = .25f;
                    if (autoStage == 0) { if (fs.name == "" && !morphing) { typed = "DENİZ"; nameT.text = typed; StartCoroutine(Morph()); autoT = .9f; } autoStage = 1; }
                    else if (autoStage == 1) { if (!fs.photo) StartCoroutine(Flash()); autoStage = 2; autoT = .5f; }
                    else if (autoStage == 2) { autoStage = 3; SetLens(true); autoLens = new Vector2(FL, fy[3]); }
                    else if (autoStage == 3)
                    {
                        autoT = 0;
                        autoLens.x += 280 * dt;
                        if (autoLens.x > FL + len3 * .6f)
                        {
                            Game.I.Shot("final_form_lens");
                            autoStage = 4; autoT = .25f;
                        }
                    }
                    else if (autoStage == 4)
                    {
                        if (autoPick != null && autoPick[0] == -2 && canRefuse) res = 2;
                        else if (!morphing && Ready())
                        {
                            SetLens(false);
                            bool wantFail = autoPick != null && autoPick[0] == 1;
                            if (wantFail && !aligned) tryStamp = true;
                            else if (!wantFail && aligned) tryStamp = true;
                        }
                    }
                }
            }
            else
            {
                if (fs.name == "" && !morphing)
                {
                    if (GameInput.MouseDown(0)) nameFocus = Over(nameBox.rectTransform);
                    if (nameFocus)
                        foreach (char ch in GameInput.Typed())
                        {
                            if (ch == '\b') { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); nameIdle = 0; }
                            else if ((char.IsLetter(ch) || ch == ' ') && typed.Length < 16) { typed += char.ToUpper(ch); Sfx.Play("kelime", .2f, .2f); nameIdle = 0; }
                        }
                    nameIdle += dt;
                    nameT.text = typed + (nameFocus && Mathf.Repeat(t, .8f) < .4f ? "_" : "");
                    if (typed.Trim().Length >= 2 && nameIdle > .75f) StartCoroutine(Morph());
                }
                if (!fs.photo && GameInput.MouseDown(0) && Over(shoot.rectTransform)) StartCoroutine(Flash());
                if (!nameFocus && Game.I.buyutec && GameInput.KeyDown(KeyCode.Q)) SetLens(!lensOn);
                if (!nameFocus && !lensOn && (GameInput.KeyDown(KeyCode.Space) || (GameInput.MouseDown(0) && (Over(stampBtn.rectTransform) || Over(sealBox.rectTransform)))))
                    tryStamp = true;
                if (lensOn && li == 3 && GameInput.MouseDown(0))
                {
                    if (canRefuse) res = 2;
                    else { Sfx.Play("hata", .35f); msg.text = $"Kanıt yetersiz. Demirbaş Defteri: {Game.I.CoreLedgerCount()}/8 (Tab)"; }
                }
            }

            if (tryStamp)
            {
                if (!Ready())
                {
                    msg.text = "Önce adını yaz ve fotoğrafını çek!";
                    Sfx.Play("hata", .4f);
                }
                else if (aligned)
                {
                    res = 1;
                    Sfx.Play("damga", .65f);
                    UiBurst(sealBox.transform, new Vector2(stampX, 14), Yellow, 14, "ui_yildiz", 220f, 18f);
                    UiRipple(sealBox.transform, new Vector2(stampX, 14), Green, 40, 240, .4f);
                    msg.color = WGrn; msg.text = "ONAYLANDI · DEMİRBAŞ 0112";
                    if (Game.auto) Game.I.Shot("final_form_onay");
                    yield return WaitR(1.1f);
                }
                else
                {
                    res = -1; fs.tries++; tt.text = $"Hak {3 - fs.tries}/3";
                    Sfx.Play("hata", .55f);
                    UiShake(sealBox.rectTransform, 12f, .25f);
                    msg.color = Red; msg.text = "Mühür kaydı! Onay kutusuna denk getir.";
                    if (Game.auto) Game.I.Shot("final_form_hata");
                    yield return WaitR(1.0f);
                }
            }

            if (lensOn)
            {
                Vector2 m = Game.auto ? autoLens : LocalMouse(PR);
                lensFrame.rectTransform.anchoredPosition = m;
                li = -1;
                for (int i = 0; i < 4; i++) if (Mathf.Abs(m.y - fy[i]) < LH / 2 && m.x > FL - 60 && m.x < FL + FW + 60) li = i;
                if (li >= 0)
                {
                    zt.text = li == 3 && canRefuse ? FineRefuse : fineLines[li];
                    ztr.anchoredPosition = new Vector2(-(m.x - FL) * Z, 0);
                    if (li == 3 && !seen0) { seen0 = true; Debug.Log("OFIS final form madde0 goruldu"); }
                }
                else zt.text = "";
            }
            nameBox.color = nameFocus ? new Color(1f, .98f, .86f) : Color.white;
            stampBtn.color = Ready() ? (aligned ? Green : Red) : new Color(.45f, .45f, .52f);
            yield return null;
        }

        Debug.Log($"OFIS final form sonuc={res} hak={3 - fs.tries} madde0={seen0}");
        Destroy(bgI.gameObject);
        Sfx.Music(prevMusic);
        yield return null;
        done(res);
    }
}
