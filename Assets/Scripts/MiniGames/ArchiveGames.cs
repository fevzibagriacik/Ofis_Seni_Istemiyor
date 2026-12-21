using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Arsiv mini oyunlari: ogutulmus sozlesme seritleri (Shred) ve dosya yigini (FilePull2).

public partial class UI
{
    // =====================================================================================
    // ---------- ogutulmus sozlesme: seritleri sirala (iki seride tikla: yer degistir) ----------
    public IEnumerator Shred(int[] order, Action<int> done)   // 1 birlesti, -1 birakti
    {
        var pr = Mini("ÖĞÜTÜLMÜŞ SÖZLEŞME", "İki şeride tıkla: yer değiştir.   Esc: bırak", new Color(.40f, .42f, .50f), new Vector2(900, 650), out var bg);
        var p = pr.transform;
        const int N = 6; const float SW = 54, SH = 432;
        var tex = Art.S("ui_kidemli_sozlesme").texture;
        var strips = new RawImage[N]; var sx = new float[N];
        float gap = 12;
        float X(int slot) => (slot - (N - 1) / 2f) * (SW + gap);
        for (int i = 0; i < N; i++)
        {
            var g = Make("Serit" + i, p);
            var ri = g.AddComponent<RawImage>(); ri.texture = tex; ri.uvRect = new Rect(i / (float)N, 0, 1f / N, 1); ri.raycastTarget = false;
            Place(g, Mid, Mid, Vector2.zero, new Vector2(SW, SH));
            strips[i] = ri;
        }
        int SlotOf(int strip) => Array.IndexOf(order, strip);
        for (int i = 0; i < N; i++) sx[i] = X(SlotOf(i));
        var cur = Blk(p, new Color(1, .85f, .2f, .9f), new Vector2(0, -SH / 2 - 16), new Vector2(SW, 8), Mid);
        var selMark = Blk(p, new Color(.3f, .8f, 1f, .9f), new Vector2(0, SH / 2 + 14), new Vector2(SW, 8), Mid);
        selMark.enabled = false; cur.enabled = false;
        var msg = Lbl(p, "", 30, new Color(1f, .45f, .4f), new Vector2(0, -262), new Vector2(820, 44), TextAnchor.MiddleCenter, true);
        bool Solved() { for (int i = 0; i < N; i++) if (order[i] != i) return false; return true; }
        int sel = -1, cs = 0, res = -2; float t = 0, autoT = .8f, solvedT = -1;
        void Swap(int a, int b) { int x = order[a]; order[a] = order[b]; order[b] = x; Sfx.Play("kagit", .4f, .1f); }
        void Pick(int slot)
        {
            if (sel < 0) { sel = slot; Sfx.Play("blip", .35f); }
            else if (sel == slot) sel = -1;
            else { Swap(sel, slot); sel = -1; }
        }
        if (!Solved()) StartCoroutine(HandDemo(p, new Vector2(X(0), 40), new Vector2(X(2), 40), 2.8f, 1.4f));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (solvedT < 0 && QuitKey()) { res = -1; break; }
            if (solvedT < 0)
            {
                if (Game.auto)
                {
                    autoT -= dt;
                    if (autoT <= 0)
                    {
                        autoT = .3f;
                        if (autoFail) { Swap(0, 1); res = -1; break; }
                        for (int s = 0; s < N; s++) if (order[s] != s) { Swap(s, Array.IndexOf(order, s)); break; }
                    }
                }
                else
                {
                    if (GameInput.MouseDown(0))
                    {
                        Vector2 m = LocalMouse(pr);
                        for (int s = 0; s < N; s++) if (Mathf.Abs(m.x - X(s)) < SW / 2 + gap / 2 && Mathf.Abs(m.y) < SH / 2) { cur.enabled = false; Pick(s); }
                    }
                    int dx = (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D) ? 1 : 0) - (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A) ? 1 : 0);
                    if (dx != 0) { cs = Mathf.Clamp(cs + dx, 0, N - 1); cur.enabled = true; Sfx.Play("blip", .25f); }
                    if (cur.enabled && (GameInput.KeyDown(KeyCode.E) || GameInput.KeyDown(KeyCode.Space))) Pick(cs);
                }
                if (Solved())
                {
                    solvedT = 0; sel = -1; cur.enabled = false;
                    Sfx.Play("bant", .55f);
                }
            }
            else
            {
                solvedT += dt;
                gap = Mathf.MoveTowards(gap, 0, 40 * dt);
                if (solvedT > .5f && msg.text == "") { msg.text = "Madde 0: Stajyer, istediği an reddedebilir."; Sfx.Play("dogru", .5f); UiBurst(p, Vector2.zero, Yellow, 12, "ui_yildiz", 210f, 18f); UiRipple(p, Vector2.zero, Yellow, 50, 290, .42f); if (Game.auto) Game.I.Shot("mini_serit"); }
                if (solvedT > 1.2f && (Game.auto || Adv())) res = 1;
            }
            for (int i = 0; i < N; i++)
            {
                sx[i] = Mathf.Lerp(sx[i], X(SlotOf(i)), 1 - Mathf.Exp(-14 * dt));
                float lift = sel >= 0 && order[sel] == i ? 14 : 0;
                strips[i].rectTransform.anchoredPosition = new Vector2(sx[i], lift);
            }
            cur.rectTransform.anchoredPosition = new Vector2(X(cs), -SH / 2 - 16);
            selMark.enabled = sel >= 0;
            if (sel >= 0) selMark.rectTransform.anchoredPosition = new Vector2(X(sel), SH / 2 + 28);
            yield return null;
        }
        Destroy(bg);
        Debug.Log("OFIS serit " + (res == 1 ? "birlesti" : "birakti"));
        done(res);
    }

    // =====================================================================================
    // ---------- dosya yigini v2: 1) buyutecle etiketleri oku, kendi dosyani bul  2) dengeyi bozmadan cek ----------
    static readonly string[] PileLabels = {
        "FATURALAR · 2019", "SADIK K. · 0031 · DEMİRBAŞ", "TOPLANTI TUTANAKLARI (BOŞ)", "SELİN A. · 0083 · DEMİRBAŞ",
        "YOĞURT SORUŞTURMASI · GİZLİ", "MURAT · 0098 · KAYIP", "FİKRET T. · 0057 · DEMİRBAŞ", "Q3 SİNERJİ · TASLAK 14",
        "DENİZ · 0112 · REZERVE", "HÜSNÜ B. · 0044 · DEMİRBAŞ", "KUPA FATURASI · BURCU", "NEVİN Ö. · 0071 · DEMİRBAŞ",
        "KEREM D. · 0099 · DEMİRBAŞ", "BURAK Y. · 0102 · DEMİRBAŞ",
    };
    const int PileMine = 8;

    public IEnumerator FilePull2(int[] st, Action<int> done)   // 1 alindi, -1 birakti. st[0]=1: dosya bulundu
    {
        var pr = Mini("DOSYA YIĞINI", "", new Color(.45f, .38f, .26f), new Vector2(940, 660), out var bg);
        var p = pr.transform;
        var help = (Text)null;
        foreach (var tx in pr.GetComponentsInChildren<Text>()) if (tx.text == "") help = tx;
        const float FH = 30, FW = 300, BaseY = -262, X0 = -140;
        int N = PileLabels.Length;
        Color[] cols = { new Color(.79f, .58f, .35f), new Color(.54f, .60f, .65f), new Color(.85f, .72f, .48f), new Color(.66f, .40f, .25f), new Color(.60f, .62f, .55f), new Color(.79f, .76f, .71f) };
        Blk(p, new Color(.22f, .2f, .18f), new Vector2(X0, BaseY - 6), new Vector2(620, 12), Mid);
        var area = Make("Yigin", p);
        var areaR = Place(area, Mid, Mid, Vector2.zero, new Vector2(940, 660));
        var files = new RectTransform[N];
        var rr = new System.Random(7);
        float[] jitter = new float[N];
        for (int i = 0; i < N; i++) jitter[i] = rr.Next(-14, 14);
        // ayni yigin iki kez: kucuk (etiket okunmaz) + buyuk (mercekte okunur)
        void Build(Transform par, float s, RectTransform[] keep)
        {
            for (int i = 0; i < N; i++)
            {
                var f = Box(par, i == PileMine ? new Color(.66f, .50f, .30f) : cols[i % cols.Length]); f.raycastTarget = false;
                var fr = Place(f.gameObject, Mid, Mid, new Vector2(X0 + jitter[i], BaseY + i * FH + FH / 2) * s, new Vector2(FW, FH - 3) * s);
                if (keep != null) keep[i] = fr;
                if (s < 1.5f)
                {
                    var sc = Box(f.transform, new Color(.25f, .22f, .2f, .45f)); sc.raycastTarget = false;
                    Place(sc.gameObject, Mid, Mid, new Vector2(-20, 0), new Vector2(150, 4));
                }
                else
                {
                    var t = Txt(f.transform, PileLabels[i], Mathf.RoundToInt(8 * s), new Color(.12f, .1f, .1f), TextAnchor.MiddleCenter);
                    Stretch(t.rectTransform);
                }
            }
        }
        Build(area.transform, 1, files);
        const float Z = 2.6f, D = 260;
        var glass = Make("Buyutec", p);
        var glassR = Place(glass, Mid, Mid, Vector2.zero, new Vector2(D, D));
        var handle = Blk(glass.transform, new Color(.42f, .26f, .14f), new Vector2(D * .36f, -D * .36f), new Vector2(24, 110), new Vector2(.5f, 1));
        handle.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var ring = Make("Halka", glass.transform).AddComponent<Image>(); ring.sprite = Art.S("ui_lens"); ring.color = new Color(.22f, .24f, .32f); ring.raycastTarget = false;
        Place(ring.gameObject, Mid, Mid, Vector2.zero, new Vector2(D + 18, D + 18));
        var lens = Make("Cam", glass.transform).AddComponent<Image>(); lens.sprite = Art.S("ui_lens"); lens.color = new Color(1f, .99f, .94f); lens.raycastTarget = false;
        Place(lens.gameObject, Mid, Mid, Vector2.zero, new Vector2(D, D));
        lens.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var zoom = Make("Buyuk", lens.transform);
        var zoomR = Place(zoom, Mid, Mid, Vector2.zero, new Vector2(940, 660) * Z);
        Build(zoom.transform, Z, null);
        var msg = Lbl(p, "", 30, Yellow, new Vector2(240, 190), new Vector2(380, 90), TextAnchor.MiddleCenter, true);
        var level = Blk(p, new Color(.2f, .2f, .26f), new Vector2(260, 60), new Vector2(200, 26), Mid);
        var bubble = Blk(p, WGrn, new Vector2(260, 60), new Vector2(26, 18), Mid);
        level.gameObject.SetActive(false); bubble.gameObject.SetActive(false);
        int res = -2, wrongs = 0, falls = 0;
        bool found = st[0] == 1;
        float t = 0, autoT = .8f, msgT = 0;
        Vector2 m = new Vector2(X0, BaseY + 3 * FH);
        // --- 1) bul ---
        if (!found)
        {
            if (help) help.text = "Büyüteçle etiketleri oku. Kendi dosyana tıkla.   Esc: bırak";
            int autoAim = 0;
            while (res == -2 && !found)
            {
                float dt = Time.unscaledDeltaTime; t += dt;
                if (QuitKey()) { res = -1; break; }
                bool click = false; int target = -1;
                if (Game.auto)
                {
                    int want = autoAim == 0 ? 5 : PileMine;
                    Vector2 goal = new Vector2(X0 + jitter[want], BaseY + want * FH + FH / 2);
                    m = Vector2.MoveTowards(m, goal, 700 * dt);
                    if ((m - goal).sqrMagnitude < 1) { autoT -= dt; if (autoT <= 0) { click = true; target = want; autoAim++; autoT = .6f; } }
                }
                else { m = LocalMouse(areaR); click = GameInput.MouseDown(0); }
                glassR.anchoredPosition = m;
                zoomR.anchoredPosition = -m * Z;
                if (click && target < 0)
                    for (int i = 0; i < N; i++)
                    {
                        var fr = files[i];
                        if (Mathf.Abs(m.x - fr.anchoredPosition.x) < FW / 2 && Mathf.Abs(m.y - fr.anchoredPosition.y) < FH / 2) target = i;
                    }
                if (click && target >= 0)
                {
                    if (target == PileMine) { found = true; st[0] = 1; Sfx.Play("dogru", .45f); UiBurst(p, m, Yellow, 10, "ui_yildiz", 180f, 16f); UiRipple(p, m, Green, 30, 150, .35f); msg.text = "Bu benim. Sicil 0112.\n\"REZERVE\" ne demek?"; msgT = 2.5f; }
                    else
                    {
                        wrongs++; Sfx.Play("hata", .4f);
                        string lab = PileLabels[target];
                        msg.text = lab.Contains("MURAT") ? "Bu Murat'ın." : lab.Contains("DEMİRBAŞ") ? "Bir... demirbaşın dosyası?" : "Benim değil.";
                        msgT = 1.6f;
                    }
                }
                msgT -= dt; if (msgT <= 0) msg.text = "";
                yield return null;
            }
        }
        // --- 2) dengeyle cek ---
        if (res == -2)
        {
            glass.SetActive(false);
            if (help) help.text = "Dosyanı sağa sürükle. Yığın eğilirse bekle.   Esc: bırak";
            level.gameObject.SetActive(true); bubble.gameObject.SetActive(true);
            var mine = files[PileMine];
            Vector2 mineHome = mine.anchoredPosition;
            mine.GetComponent<Image>().color = new Color(.18f, .44f, .84f);
            var face = Spr(mine, "por_deniz", new Vector2(FW / 2 - 18, 0), new Vector2(24, 24));
            // ustteki dosyalar tek parca egilir
            var upGo = Make("Ust", area.transform);
            var up = Place(upGo, Mid, new Vector2(.5f, 0), new Vector2(X0, BaseY + (PileMine + 1) * FH), new Vector2(FW, (N - PileMine - 1) * FH));
            var upHome = new Vector2[N];
            for (int i = PileMine + 1; i < N; i++)
            {
                files[i].SetParent(upGo.transform, true);
                upHome[i] = files[i].anchoredPosition;
            }
            Spr(upGo.transform, "cay_bardak", new Vector2(40, (N - PileMine - 1) * FH / 2 + 16), new Vector2(26, 32));
            float off = 0, th = 0, thv = 0, collapseT = -1, outT = -1, grabDx = 0;
            bool grab = false;
            const float PullMax = 320;
            float noiseT = 1.2f;
            StartCoroutine(HandDemo(p, mineHome + new Vector2(100, -4), mineHome + new Vector2(200, -4), 2.6f, 1.6f));
            while (res == -2)
            {
                float dt = Time.unscaledDeltaTime; t += dt;
                if (QuitKey()) { res = -1; break; }
                if (collapseT >= 0)
                {
                    collapseT += dt;
                    up.localRotation = Quaternion.Euler(0, 0, Mathf.Sign(th) * Mathf.Min(80, 14 + collapseT * 160));
                    if (collapseT > 1.1f)
                    {
                        collapseT = -1; th = thv = 0; off = 0; grab = false;
                        up.localRotation = Quaternion.identity;
                        mine.anchoredPosition = mineHome;
                        Sfx.Play("kagit", .5f); msg.text = "";
                        if (Game.auto && autoFail && falls >= 1) { res = -1; break; }
                    }
                    yield return null; continue;
                }
                if (outT >= 0)
                {
                    outT += dt;
                    up.anchoredPosition = new Vector2(X0, BaseY + (PileMine + 1) * FH - Mathf.Clamp01(outT / .25f) * FH);
                    mine.anchoredPosition = mineHome + new Vector2(PullMax + 30 + outT * 260, Mathf.Sin(outT * 8) * 4);
                    if (outT > .9f) res = 1;
                    yield return null; continue;
                }
                float prev = off;
                if (Game.auto)
                {
                    autoT -= dt;
                    if (autoT <= 0 && (autoFail || Mathf.Abs(th) < 1.6f)) off = Mathf.Min(PullMax, off + (autoFail ? 900 : 150) * dt);
                }
                else
                {
                    Vector2 mm = LocalMouse(areaR);
                    Vector2 mp = mineHome + new Vector2(off, 0);
                    if (GameInput.MouseDown(0) && Mathf.Abs(mm.x - mp.x) < FW / 2 + 10 && Mathf.Abs(mm.y - mp.y) < FH) { grab = true; grabDx = mm.x - mp.x; }
                    if (!GameInput.MouseHeld(0)) grab = false;
                    if (grab) off = Mathf.Clamp(mm.x - grabDx - mineHome.x, off - 40, PullMax);
                    if (GameInput.KeyHeld(KeyCode.RightArrow) || GameInput.KeyHeld(KeyCode.D)) off = Mathf.Min(PullMax, off + 170 * dt);
                }
                off = Mathf.Max(off, prev);   // geri itilmez
                float v = (off - prev) / Mathf.Max(dt, .001f);
                // yigin ara ara kendiliginden sallanir; egikken cekmek egimi buyutur (bekle, dogrulsun)
                noiseT -= dt;
                if (noiseT <= 0) { noiseT = UnityEngine.Random.Range(1.3f, 2.4f); th += UnityEngine.Random.Range(3.5f, 6f) * (UnityEngine.Random.value < .5f ? -1 : 1); Sfx.Play("cizim", .35f); }
                float side = th >= 0 ? 1 : -1;
                float target = v * .25f * side * (1 + Mathf.Abs(th) * .15f) / 14f;
                th += (target - th) * (1 - Mathf.Exp(-dt / .35f));
                thv = Mathf.Sin(t * 9) * Mathf.Min(1.5f, Mathf.Abs(th) * .15f);
                up.localRotation = Quaternion.Euler(0, 0, th + thv);
                bubble.rectTransform.anchoredPosition = new Vector2(260 + Mathf.Clamp(th * 7, -90, 90), 60);
                bubble.color = Mathf.Abs(th) < 2 ? WGrn : Mathf.Abs(th) < 6 ? WYel : WRed;
                mine.anchoredPosition = mineHome + new Vector2(off, 0);
                if (Mathf.Abs(th) > 4 && Mathf.Repeat(t, .3f) < dt) Sfx.Play("cizim", .25f);
                if (Mathf.Abs(th) > 12)
                {
                    falls++; collapseT = 0; Sfx.Play("cokme", .6f); UiShake(pr, 11f, .28f); UiBurst(p, new Vector2(X0, 20), new Color(.85f, .82f, .75f), 10, "ui_yildiz", 190f, 16f); msg.text = "Yığın devrildi!";
                    Debug.Log("OFIS dosya yigini devrildi");
                }
                else if (off >= PullMax - .5f) { outT = 0; Sfx.Play("kagit", .6f); Sfx.Play("dogru", .45f); UiBurst(p, mine.anchoredPosition, Yellow, 12, "ui_yildiz", 200f, 18f); msg.text = "Dosyan!"; if (Game.auto) Game.I.Shot("mini_dosya"); }
                yield return null;
            }
        }
        Destroy(bg);
        Debug.Log($"OFIS dosya v2 {(res == 1 ? "alindi" : "birakti")} yanlis={wrongs} devrilme={falls}");
        done(res);
    }
}
