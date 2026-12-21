using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gun 1 Imza Talep Formu (karma): maas kaydiricisi, vesikalik, iki degisen soru, kacan onay kutusu, imza.

// Imza formunun kalici durumu: cevaplar, imza, son kontroldeki dogru/yanlis isaretleri.
// Form kapatilip yeniden acildiginda kalinan yerden devam edilir.
public class FormState
{
    public float maas = 25000;
    public int photo = -1;                   // cekilen ifade: -1 yok, 0 notr (dogru)
    // iki degisen soru (gorev 019): [0] Soru #1, [1] Soru #2. Turleri (slot) her zaman farkli.
    public int[] qSlot = { -1, -1 }, qNo = new int[2], pick = { -1, -1 };   // turu, numarasi, verilen cevap (secenek no)
    public int[][] order = new int[2][];     // seceneklerin ekrandaki sirasi
    public bool qChange;                     // herhangi bir satir yanlis: form yeniden acilinca iki soru da degisir
    public int rev = 1;                      // revizyon numarasi: her yanlis denemede artar
    public bool check;
    public int cbFlee;                       // onay kutusu: 0 yerinde, 1 dipnota (kucuk yaziya) kacti
    public bool goFled;                      // KONTROL ET bir kez yana kacti mi
    public Color32[] sig;
    public int inked;
    public int[] mark = new int[6];          // 0 bilinmiyor, 1 dogru, -1 yanlis (son KONTROL ET)
    public readonly List<int> wrong = new List<int>();
    public int tries;
}

public partial class UI
{
    // ---------- imza talep formu: tek sayfa, alti satir ----------
    // 0 maas (inatci kaydirici), 1 vesikalik (canli kamera), 2 Soru #1, 3 Soru #2, 4 kacan onay kutusu, 5 imza.
    // Yalniz 0-3 yanlis olabilir; 4 ve 5 ya tamamdir ya eksik.
    static readonly string[] VesS = { "ves_duz", "ves_gul", "ves_goz", "ves_esne" };
    const float MaasMax = 25000;
    static readonly Color OptCol = new Color(.84f, .86f, .93f), SelCol = new Color(.52f, .66f, .96f);
    const int Rows = 6;
    public static bool FormOk(FormState fs, int row) => row == 0 ? fs.maas <= 0 : row == 1 ? fs.photo == 0
        : row == 2 || row == 3 ? fs.pick[row - 2] == FormQ(fs, row - 2).right() : row == 4 ? fs.check : fs.inked >= 40;

    public IEnumerator FormGame2(FormState fs, Action<int> result)   // 1 onaylandi, -1 reddedildi (fs.wrong), 0 kapatildi
    {
        FormRoll(fs);
        string prevMusic = Sfx.Current;
        Sfx.Music("muzik_form", .38f);
        var bgI = Box(root, new Color(.03f, .03f, .07f, .82f));
        Stretch(bgI.rectTransform);
        bgI.transform.SetAsLastSibling();
        var paper = Panel(bgI.transform, Paper);
        var pr = Place(paper.gameObject, Mid, Mid, Vector2.zero, new Vector2(1000, 700));
        var P = paper.transform;
        var head = Panel(P, Red);
        Place(head.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(984, 62));
        var ht = Txt(head.transform, fs.rev > 1 ? $"İMZA TALEP FORMU · Revizyon #{fs.rev}" : "İMZA TALEP FORMU", 32, Color.white, TextAnchor.MiddleLeft, true);
        Stretch(ht.rectTransform, 22, 0, 22, 0);
        Vector2 TL = new Vector2(0, 1), Lft = new Vector2(0, .5f);
        float[] rowY = { -108, -200, -292, -374, -454, -532 };
        string[] rowQ = { "1. Beklenen maaş", "2. Vesikalık (resmî)", "3. " + FormQ(fs, 0).q, "4. " + FormQ(fs, 1).q, "5. Okudum, anladım, kabul.", "6. İmza" };
        var marks = new Image[Rows];
        for (int i = 0; i < Rows; i++)
        {
            bool qRow = i == 2 || i == 3;
            var t = Txt(P, rowQ[i], qRow ? 20 : 25, Ink, TextAnchor.MiddleLeft);
            Place(t.gameObject, TL, Lft, new Vector2(34, rowY[i]), new Vector2(436, 80));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            marks[i] = Make("Isaret", P).AddComponent<Image>();
            marks[i].preserveAspect = true; marks[i].raycastTarget = false;
            Place(marks[i].gameObject, TL, Mid, new Vector2(964, rowY[i]), new Vector2(40, 40));
        }

        // 1) maas: kaydirici yaylidir. Sifira yaklastikca agirlasir, sifirda birakilmazsa geri kacar.
        var track = Box(P, new Color(.36f, .40f, .55f));
        var trR = Place(track.gameObject, TL, Lft, new Vector2(500, rowY[0] + 8), new Vector2(400, 12));
        var knob = Panel(P, Blue);
        var knR = Place(knob.gameObject, TL, Mid, new Vector2(900, rowY[0] + 8), new Vector2(30, 48));
        var maasT = Txt(P, "", 20, Ink, TextAnchor.MiddleLeft);
        Place(maasT.gameObject, TL, Lft, new Vector2(500, rowY[0] - 32), new Vector2(420, 26));

        // 2) vesikalik: canli goruntu (yuz ifadesi degisir), CEK ile yakala
        var cam = Panel(P, new Color(.25f, .27f, .36f));
        Place(cam.gameObject, TL, Mid, new Vector2(548, rowY[1]), new Vector2(100, 100));
        var live = Icon(cam.transform, VesS[0], Vector2.zero, new Vector2(88, 88), Mid);
        Blk(cam.transform, new Color(.9f, .2f, .2f), new Vector2(38, 38), new Vector2(8, 8), Mid);
        var cekB = Btn(P, "ÇEK", new Color(.85f, .3f, .3f), Vector2.zero, new Vector2(110, 56), 26);
        Place(cekB.gameObject, TL, Mid, new Vector2(670, rowY[1]), new Vector2(110, 56));
        var pf = Panel(P, Color.white);
        Place(pf.gameObject, TL, Mid, new Vector2(800, rowY[1]), new Vector2(84, 96));
        var shotImg = Icon(pf.transform, VesS[0], new Vector2(0, 6), new Vector2(72, 72), Mid);

        // 3-4) iki degisen soru: her biri kendi secenek dugmeleri
        var optB = new Image[2][];
        for (int q = 0; q < 2; q++)
        {
            int optN = fs.order[q].Length;
            float optW = optN == 4 ? 106 : 146;
            optB[q] = new Image[optN];
            for (int i = 0; i < optN; i++)
            {
                string s = FormQ(fs, q).o[fs.order[q][i]];
                optB[q][i] = Panel(P, OptCol);
                Place(optB[q][i].gameObject, TL, Mid, new Vector2(480 + optW / 2 + i * (optW + 8), rowY[2 + q]), new Vector2(optW, 52));
                Stretch(Txt(optB[q][i].transform, s, s.Length > (optN == 4 ? 6 : 8) ? 18 : 24, Ink, TextAnchor.MiddleCenter).rectTransform, 4, 0, 4, 0);
            }
        }

        // 5) kutu yaklasinca dipnota (kucuk yaziya) kacar; dipnota tiklayinca buyutecle aranir
        var cb = Make("Kutu", P).AddComponent<Image>();
        cb.preserveAspect = true; cb.raycastTarget = false;
        Vector2 cbHome = new Vector2(520, rowY[4]), cbFoot = new Vector2(44, -594);
        var cbR = Place(cb.gameObject, TL, Mid, cbHome, new Vector2(50, 50));
        var cbN = Txt(P, "", 17, new Color(.42f, .44f, .54f), TextAnchor.MiddleLeft);
        Place(cbN.gameObject, TL, Lft, new Vector2(60, -594), new Vector2(440, 24));

        // 6) imza tuvali
        var sf = Panel(P, new Color(.55f, .58f, .70f));
        Place(sf.gameObject, TL, Mid, new Vector2(720, rowY[5]), new Vector2(440, 84));
        const int TW = 106, TH = 26;
        var tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = fs.sig;
        if (px == null)
        {
            px = new Color32[TW * TH];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        }
        tex.SetPixels32(px); tex.Apply();
        var raw = Make("Imza", sf.transform).AddComponent<RawImage>();
        raw.texture = tex; raw.raycastTarget = false;
        Stretch(raw.rectTransform, 8, 8, 8, 8);
        var sigHint = Txt(sf.transform, fs.inked >= 40 ? "" : "çiz", 22, new Color(.62f, .64f, .72f), TextAnchor.MiddleCenter);
        Stretch(sigHint.rectTransform);
        bool texDirty = false, hasLast = false;
        Vector2 lastUv = Vector2.zero;
        float drawSfx = 0;
        var ink = new Color32(30, 34, 70, 255);
        void Paint(Vector2 uv)
        {
            int cx = Mathf.Clamp((int)(uv.x * TW), 0, TW - 1), cy = Mathf.Clamp((int)(uv.y * TH), 0, TH - 1);
            for (int dx = 0; dx < 2; dx++)
                for (int dy = 0; dy < 2; dy++)
                {
                    int x = Mathf.Min(TW - 1, cx + dx), y = Mathf.Min(TH - 1, cy + dy);
                    if (px[y * TW + x].r == 255) { px[y * TW + x] = ink; fs.inked++; texDirty = true; }
                }
        }
        void Stroke(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x * TW, a.y * TH), new Vector2(b.x * TW, b.y * TH))));
            for (int i = 0; i <= steps; i++) Paint(Vector2.Lerp(a, b, i / (float)steps));
        }

        // alt satir: Kapat, durum, KONTROL ET (form tamamlaninca ilk yaklasmada bir kez yana kacar)
        var closeB = Btn(P, "Kapat", new Color(.45f, .47f, .56f), new Vector2(-380, -290), new Vector2(180, 58), 24);
        Vector2 goHome = new Vector2(345, -290), goAway = new Vector2(80, -290);
        var checkB = Btn(P, "KONTROL ET", Green, fs.goFled ? goAway : goHome, new Vector2(250, 58), 26);
        var status = Lbl(P, "", 21, new Color(.78f, .18f, .2f), new Vector2(-165, -290), new Vector2(230, 52));
        var flash = Box(bgI.transform, new Color(1, 1, 1, 0)); flash.raycastTarget = false; Stretch(flash.rectTransform);

        int res = 0, face = 0, autoStep = 0;
        float shakeT = 0, faceT = 0, flashT = 0, autoT = 0, clickT = 0;
        bool wantCheck = false, quit = false, drag = false, fleeNow = false, wantFine = false, cbAway = false;
        bool Full() => fs.photo >= 0 && fs.pick[0] >= 0 && fs.pick[1] >= 0 && fs.check && fs.inked >= 40;
        void Refresh()
        {
            for (int q = 0; q < 2; q++)
                for (int i = 0; i < optB[q].Length; i++) optB[q][i].color = fs.pick[q] == fs.order[q][i] ? SelCol : OptCol;
            for (int i = 0; i < Rows; i++)
            {
                marks[i].enabled = fs.mark[i] != 0;
                if (fs.mark[i] != 0) marks[i].sprite = Art.S(fs.mark[i] > 0 ? "ui_ok" : "ui_x");
            }
            cb.sprite = Art.S(fs.check ? "ui_check1" : "ui_check0");
            bool fled = !fs.check && fs.cbFlee > 0;
            cbR.anchoredPosition = fled ? cbFoot : cbHome;
            cbR.sizeDelta = Vector2.one * (fled ? 18 : 50);
            cbN.text = fled ? "* Kutu dipnota kaçtı. Aramak için tıkla." : "";
            shotImg.enabled = fs.photo >= 0;
            if (fs.photo >= 0) shotImg.sprite = Art.S(VesS[fs.photo]);
        }
        void ShowMaas()
        {
            knR.anchoredPosition = new Vector2(500 + 400 * (fs.maas / MaasMax), rowY[0] + 8);
            float shown = Mathf.Round(fs.maas / 1000) * 1000;
            maasT.text = shown.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", ".") + " TL";
        }
        // hedef: oyuncunun cektigi yer. Cekilirken direnc, birakilinca yay.
        void MoveMaas(float target, float dt)
        {
            float old = fs.maas;
            if (drag)
            {
                float heavy = Mathf.Lerp(9000, 32000, fs.maas / MaasMax);   // sifira yakin agir
                fs.maas = Mathf.MoveTowards(fs.maas, target, heavy * dt);
                if (fs.maas < 250) fs.maas = 0;
            }
            else if (fs.maas > 0) fs.maas = Mathf.MoveTowards(fs.maas, MaasMax, 45000 * dt);
            if (old == fs.maas) return;
            fs.mark[0] = 0; marks[0].enabled = false;
            clickT -= dt;
            if (clickT <= 0) { clickT = .07f; Sfx.Play("blip", .2f, .15f); }
            if (fs.maas == 0) { Sfx.Play("sec", .45f); UiSquash(knR, .8f, 1.25f, .18f); }
        }
        void Snap()
        {
            fs.photo = face; fs.mark[1] = 0;
            flashT = .5f;
            Sfx.Play("fotokopi", .5f); Sfx.Play("kontrol", .3f);
            Refresh();
        }
        void Pick(int q, int option)
        {
            if (fs.pick[q] != option) Sfx.Play("sec", .35f);
            fs.pick[q] = option; fs.mark[2 + q] = 0;
            Refresh();
        }
        void Kontrol()
        {
            var miss = new List<string>();
            if (fs.photo < 0) miss.Add("2");
            if (fs.pick[0] < 0) miss.Add("3");
            if (fs.pick[1] < 0) miss.Add("4");
            if (!fs.check) miss.Add("5");
            if (fs.inked < 40) miss.Add("6");
            if (miss.Count > 0)
            {
                status.text = "Eksik: " + string.Join(", ", miss);
                Sfx.Play("hata", .45f);
                shakeT = .35f;
                return;
            }
            status.text = "";
            wantCheck = true;
        }

        Refresh(); ShowMaas();
        yield return null;
        while (!wantCheck && !quit)
        {
            float dt = Time.unscaledDeltaTime;
            faceT -= dt;
            if (faceT <= 0)   // ifade degisir: notr seyrek ve kisa
            {
                int nf = UnityEngine.Random.value < .3f ? 0 : UnityEngine.Random.Range(1, 4);
                if (nf == face) nf = (nf + 1) % 4;
                face = nf;
                faceT = face == 0 ? UnityEngine.Random.Range(.45f, .7f) : UnityEngine.Random.Range(.5f, 1.1f);
                live.sprite = Art.S(VesS[face]);
            }
            if (flashT > 0) { flashT -= dt; flash.color = new Color(1, 1, 1, Mathf.Clamp01(flashT / .5f) * .9f); }
            if (!Game.auto)
            {
                bool down = GameInput.MouseDown(0), held = GameInput.MouseHeld(0);
                if (QuitKey() || (down && Over(closeB.rectTransform))) { quit = true; break; }
                if (!fs.goFled && Full() && Over(checkB.rectTransform, 10))
                {
                    fs.goFled = true; down = false;
                    status.text = "Emin misin?";
                    Sfx.Play("kutu_kac", .5f, .1f);
                }
                if (down)
                {
                    if (Over(knR, 10) || Over(trR, 18)) drag = true;
                    if (Over(cekB.rectTransform)) Snap();
                    for (int q = 0; q < 2; q++)
                        for (int i = 0; i < optB[q].Length; i++) if (Over(optB[q][i].rectTransform)) Pick(q, fs.order[q][i]);
                    if (Over(checkB.rectTransform)) Kontrol();
                    if (!fs.check && fs.cbFlee > 0 && (Over(cbR, 10) || Over(cbN.rectTransform))) wantFine = true;
                }
                if (!held) drag = false;
                MoveMaas(Mathf.Clamp01(LocalMouse(trR).x / 400f) * MaasMax, dt);
                // form acilirken imlec kutunun ustunde kalmis olabilir: kutu ancak disaridan yaklasinca ya da tiklaninca kacar
                bool near = Over(cbR, 14);
                if (!near) cbAway = true;
                if (!fs.check && fs.cbFlee == 0 && !drag && near && (cbAway || down)) fleeNow = true;
                var rr = raw.rectTransform;
                if (held && !drag && Over(rr))
                {
                    var lm = LocalMouse(rr);
                    var uv = new Vector2((lm.x - rr.rect.xMin) / rr.rect.width, (lm.y - rr.rect.yMin) / rr.rect.height);
                    if (hasLast) Stroke(lastUv, uv); else Paint(uv);
                    lastUv = uv; hasLast = true;
                    drawSfx -= dt;
                    if (drawSfx <= 0) { drawSfx = .09f; Sfx.Play("cizim", .25f, .2f); }
                }
                else hasLast = false;
            }
            else
            {
                // otomatik test: autoFail ise maasi birakir, gulerken cekilir, iki soruyu da yanlis cevaplar
                autoT += dt;
                if (autoStep == 0 && autoT > .3f)
                {
                    Game.I.Shot("form_bos");
                    if (!autoFail) fs.maas = 0;
                    if (fs.photo < 0) { face = autoFail ? 1 : 0; Snap(); }
                    for (int q = 0; q < 2; q++) if (fs.pick[q] < 0) Pick(q, (FormQ(fs, q).right() + (autoFail ? 1 : 0)) % fs.order[q].Length);
                    Game.I.Shot("form_iki_soru");
                    autoStep++;
                }
                else if (autoStep == 1 && autoT > .9f) { if (!fs.check) { if (fs.cbFlee == 0) fleeNow = true; else wantFine = true; } autoStep++; }
                else if (autoStep == 2 && autoT > 1.3f)
                {
                    if (fs.inked < 40)
                        for (int i = 0; i < 40; i++)
                        {
                            float u = i / 40f;
                            var a = new Vector2(.1f + .8f * u, .5f + .3f * Mathf.Sin(u * 18));
                            if (i > 0) Stroke(lastUv, a);
                            lastUv = a;
                        }
                    fs.goFled = true; status.text = "Emin misin?";
                    autoStep++;
                }
                else if (autoStep == 3 && autoT > 1.8f) { Game.I.Shot("form_dolu"); Kontrol(); autoStep++; }
            }
            ShowMaas();
            if (texDirty) { tex.SetPixels32(px); tex.Apply(); texDirty = false; sigHint.enabled = false; }
            checkB.rectTransform.anchoredPosition = Vector2.Lerp(checkB.rectTransform.anchoredPosition, fs.goFled ? goAway : goHome, 1 - Mathf.Exp(-16 * dt));
            foreach (var row in optB) foreach (var b in row) b.transform.localScale = Vector3.one * (Over(b.rectTransform) ? 1.05f : 1f);
            foreach (var b in new[] { closeB, checkB, cekB }) b.transform.localScale = Vector3.one * (Over(b.rectTransform) ? 1.05f : 1f);
            if (shakeT > 0)
            {
                shakeT -= dt;
                pr.anchoredPosition = new Vector2(Mathf.Sin(shakeT * 70) * 12 * Mathf.Clamp01(shakeT / .35f), 0);
                if (shakeT <= 0) pr.anchoredPosition = Vector2.zero;
            }
            // kutu kacar (dipnota ziplar), sonra kucuk yazi mini oyunu acilir
            if (fleeNow)
            {
                fleeNow = false; fs.cbFlee = 1;
                Sfx.Play("kutu_kac", .5f, .1f);
                float hop = Game.auto ? .6f : .9f;
                for (float k = 0; k < hop && !quit; k += Time.unscaledDeltaTime)
                {
                    float u = Mathf.Clamp01(k / .4f);
                    cbR.anchoredPosition = Vector2.Lerp(cbHome, cbFoot, u) + Vector2.up * Mathf.Sin(u * Mathf.PI) * 70;
                    cbR.sizeDelta = Vector2.one * Mathf.Lerp(50, 18, u);
                    cbR.localRotation = Quaternion.Euler(0, 0, u * 360);
                    if (u >= 1) status.text = "Kutu dipnota kaçtı!";
                    if (!Game.auto && QuitKey()) quit = true;   // kutu kacarken de Esc calissin
                    yield return null;
                }
                cbR.localRotation = Quaternion.identity;
                Refresh();
                wantFine = !quit;
            }
            if (wantFine)
            {
                wantFine = false; drag = false;
                bool found = false;
                yield return FinePrint(r => found = r);
                if (found) { fs.check = true; status.text = ""; Sfx.Play("sec", .45f); }
                Refresh();
                yield return null;   // kapatma tiklamasi forma tasinmasin
            }
            if (!quit) yield return null;
        }

        if (wantCheck)
        {
            fs.wrong.Clear();
            for (int i = 0; i < Rows; i++)
            {
                bool ok = FormOk(fs, i);
                fs.mark[i] = ok ? 1 : -1;
                if (!ok) fs.wrong.Add(i);
                marks[i].sprite = Art.S(ok ? "ui_ok" : "ui_x");
                marks[i].enabled = true;
                StartCoroutine(Pop(marks[i].transform));
                Sfx.Play(ok ? "dogru" : "hata", .4f);
                if (!ok)
                {
                    // gorev 017: her yanlis satirda formun icinde aninda kirmizi ceza damgasi + hangi ceza geliyor
                    var pen = Txt(P, "RED — Ceza: " + PenaltyName(fs, i), 19, new Color(.78f, .10f, .12f), TextAnchor.MiddleRight, true);
                    pen.horizontalOverflow = HorizontalWrapMode.Overflow;
                    Place(pen.gameObject, TL, new Vector2(1, .5f), new Vector2(936, rowY[i] - 30), new Vector2(470, 26));
                    pen.rectTransform.localRotation = Quaternion.Euler(0, 0, 3);
                    StartCoroutine(Pop(pen.transform));
                    Sfx.Play("damga", .45f);
                    UiShake((RectTransform)P, 6f, .15f);
                }
                yield return WaitR(Game.auto ? .12f : .38f);
            }
            bool pass = fs.wrong.Count == 0;
            res = pass ? 1 : -1;
            if (!pass) status.text = fs.wrong.Count + " hata. Sonuçları yolda.";
            if (Game.auto) Game.I.Shot(pass ? "form_kontrol" : "form_kontrol_hata");
            yield return WaitR(Game.auto ? .15f : .4f);
            var stampCol = pass ? new Color(.82f, .12f, .14f, .95f) : new Color(.55f, .10f, .12f, .95f);
            var stamp = Txt(P, pass ? "ONAYLANDI" : "REDDEDİLDİ", 92, stampCol, TextAnchor.MiddleCenter);
            stamp.horizontalOverflow = HorizontalWrapMode.Overflow;
            var so = stamp.gameObject.AddComponent<Outline>();
            so.effectColor = stampCol; so.effectDistance = new Vector2(3, -3);
            Place(stamp.gameObject, Mid, Mid, new Vector2(40, -20), new Vector2(860, 130));
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12);
            for (float k = 0; k < .14f; k += Time.unscaledDeltaTime) { stamp.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, k / .14f); yield return null; }
            stamp.transform.localScale = Vector3.one;
            Sfx.Play("damga", .8f);
            for (float k = .3f; k > 0; k -= Time.unscaledDeltaTime) { pr.anchoredPosition = new Vector2(0, -Mathf.Sin(k * 40) * 10 * k / .3f); yield return null; }
            pr.anchoredPosition = Vector2.zero;
            if (Game.auto) { yield return WaitR(.3f); Game.I.Shot(pass ? "form_onay" : "form_red"); }
            yield return WaitR(Game.auto ? .4f : 1.4f);
            if (!pass)   // yanlis satirlar bastan; dogru olanlar, kutu ve imza kalir. Herhangi bir yanlista iki soru da yenilenir.
            {
                if (fs.wrong.Contains(0)) { fs.maas = MaasMax; fs.mark[0] = 0; }
                if (fs.wrong.Contains(1)) { fs.photo = -1; fs.mark[1] = 0; }
                fs.qChange = true; fs.mark[2] = fs.mark[3] = 0;
                fs.rev++;
            }
        }
        if (fs.maas > 0) fs.maas = MaasMax;   // yay: birakilan kaydirici basa doner
        fs.sig = px;
        Destroy(tex);
        Destroy(bgI.gameObject);
        Sfx.Music(prevMusic);
        result(res);
    }

    // Yanlis satirin dunyadaki cezasinin kisa adi (FormConsequences ile ayni eslesme).
    static string PenaltyName(FormState fs, int row)
    {
        if (row == 0) return "Ret zarfı yağmuru!";
        if (row == 1) return "Vesikalık flaşı!";
        switch (fs.qSlot[row - 2])
        {
            case 0: return "Ekip Lideri kapıyı çarpacak!";
            case 1: return "Kafein testi!";
            case 2: return "Kırtasiye masrafı kesintisi!";
            case 3: return "Madde 7.3: mutfağa iade!";
            default: return "Geç kalınan toplantı!";
        }
    }
}
