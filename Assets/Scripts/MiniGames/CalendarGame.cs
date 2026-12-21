using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Genel Mudur'un takvimi: toplantilari kaydir, SEN blogu kapiya ciksin. Orta zorluk: en kisa cozum 9 kaydirma / 15 kare.
// Ipucu (H ya da dugme, 1 Joker veya 2 Atas): anlik tahtadan BFS calisir, sonraki dogru hamlenin blogunu sari cerceve + okla gosterir.

public partial class UI
{
    // =====================================================================================
    // ---------- randevu: Genel Mudur'un takvimi. Toplantilari kaydir, kirmizi (SEN) kapiya ciksin ----------
    class CalBlock { public string name; public int c, r, len; public bool hor; public Image img; public Vector2 vis; }
    // gorev 017: orta zorluk dizilis. BFS ile dogrulandi: en kisa cozum 9 kaydirma / 15 kare adim (+ kapidan cikis).
    // (ad, sutun, satir, uzunluk, yatay mi)
    static readonly (string, int, int, int, bool)[] CalStart = {
        ("SEN", 0, 2, 2, true),
        ("Yönetim Kurulu", 2, 4, 3, true),
        ("Bütçe", 4, 0, 3, false),
        ("Strateji", 0, 4, 2, false),
        ("Brifing", 5, 2, 2, false),
        ("Kahve", 1, 0, 2, false),
        ("Golf", 3, 1, 2, false),
        ("Zoom", 2, 2, 2, false),
        ("Sinerji", 3, 3, 2, true),
        ("Vizyon", 2, 0, 2, true),
    };
    public static int CalCount => CalStart.Length;

    public IEnumerator Calendar(int[] st, Action<int> done)   // 1 randevu bulundu, -1 birakti. st: bloklarin yeri (kapatinca korunur; st[0] < 0 = ilk acilis)
    {
        var pr = Mini("GENEL MÜDÜR'ÜN TAKVİMİ", "Kırmızıyı kapıya çıkar.   R: baştan   H: ipucu   Esc: bırak", new Color(.48f, .19f, .24f), new Vector2(940, 660), out var bg);
        var p = pr.transform;
        const float CS = 78; Vector2 O = new Vector2(-235, 205);   // sol ust hucre merkezi
        Vector2 Cell(float c, float r) => O + new Vector2(c * CS, -r * CS);
        Blk(p, new Color(.93f, .90f, .84f), Cell(2.5f, 2.5f), new Vector2(CS * 6 + 12, CS * 6 + 12), Mid);
        for (int i = 0; i < 6; i++)
        {
            Lbl(p, new[] { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" }[i], 20, new Color(1, 1, 1, .7f), Cell(i, -.75f), new Vector2(70, 26));
            Lbl(p, (9 + i).ToString("00") + ":00", 18, new Color(1, 1, 1, .6f), Cell(-.95f, i), new Vector2(70, 26));
            for (int j = 0; j < 6; j++) Blk(p, new Color(.86f, .83f, .77f), Cell(i, j), new Vector2(CS - 6, CS - 6), Mid);
        }
        var door = Spr(p, "gm_kapi", Cell(6.35f, 2), new Vector2(56, 70));
        var blocks = new List<CalBlock>();
        Color[] bc = { new Color(.30f, .40f, .62f), new Color(.38f, .55f, .45f), new Color(.55f, .42f, .62f), new Color(.62f, .48f, .30f) };
        foreach (var s in CalStart)
        {
            var b = new CalBlock { name = s.Item1, c = s.Item2, r = s.Item3, len = s.Item4, hor = s.Item5 };
            bool me = b.name == "SEN";
            b.img = Panel(p, me ? WRed : bc[blocks.Count % 4]);
            Vector2 sz = b.hor ? new Vector2(b.len * CS - 10, CS - 10) : new Vector2(CS - 10, b.len * CS - 10);
            Place(b.img.gameObject, Mid, Mid, Vector2.zero, sz);
            var tx = Txt(b.img.transform, me ? "SEN · 5 dk" : b.name, me ? 22 : 20, Color.white, TextAnchor.MiddleCenter, true);
            if (b.hor) Stretch(tx.rectTransform, 4, 0, 4, 0);
            else
            {
                // dikey blok: yazi kutusu once yatay boyutta kurulur, sonra doner (kelime bolunmesin)
                var tr = tx.rectTransform;
                tr.anchorMin = tr.anchorMax = new Vector2(.5f, .5f); tr.anchoredPosition = Vector2.zero;
                tr.sizeDelta = new Vector2(b.len * CS - 18, CS - 10);
                tr.localRotation = Quaternion.Euler(0, 0, 90);
            }
            b.vis = Center(b);
            blocks.Add(b);
        }
        Vector2 Center(CalBlock b) => b.hor ? Cell(b.c + (b.len - 1) / 2f, b.r) : Cell(b.c, b.r + (b.len - 1) / 2f);
        bool Free(int c, int r, CalBlock self)
        {
            if (c < 0 || c > 5 || r < 0 || r > 5) return false;
            foreach (var b in blocks)
            {
                if (b == self) continue;
                for (int k = 0; k < b.len; k++) if ((b.hor ? b.c + k : b.c) == c && (b.hor ? b.r : b.r + k) == r) return false;
            }
            return true;
        }
        bool Step(CalBlock b, int d)   // d = +1 sag/asagi, -1 sol/yukari
        {
            int nc = b.hor ? (d > 0 ? b.c + b.len : b.c - 1) : b.c, nr = b.hor ? b.r : (d > 0 ? b.r + b.len : b.r - 1);
            if (b.name == "SEN" && b.hor && nc >= 6 && b.r == 2) { b.c += d; return true; }   // kapidan cikis
            if (!Free(nc, nr, b)) return false;
            if (b.hor) b.c += d; else b.r += d;
            Sfx.Play("blip", .25f, .1f);
            return true;
        }
        // yarim kalan dizilis geri gelir (otomatik testte cozum basitten baslar)
        if (st != null && st[0] >= 0 && !(Game.auto && !autoFail))
            for (int i = 0; i < blocks.Count; i++) { blocks[i].c = st[2 * i]; blocks[i].r = st[2 * i + 1]; blocks[i].vis = Center(blocks[i]); }
        var me0 = blocks[0];
        CalBlock held = null; int sel = 0; float grabV = 0, t = 0, autoT = .9f; int res = -2, ai = 0, moves = 0;
        var selFrame = Blk(p, new Color(1, .85f, .2f, .0f), Vector2.zero, Vector2.one, Mid);
        (int, int)[] auto = {   // (blok, yon): dogrulanmis en kisa cozum, kare kare (9 kaydirma)
            (1, -1), (4, 1), (7, -1), (8, -1), (2, 1), (2, 1), (2, 1), (9, 1), (9, 1), (6, -1), (7, -1),
            (0, 1), (0, 1), (0, 1), (0, 1), (0, 1), (0, 1) };
        // --- ipucu: dugme + sari cerceve + ok ---
        var hintBtn = Panel(p, new Color(.62f, .48f, .12f));
        Place(hintBtn.gameObject, Mid, Mid, new Vector2(0, -258), new Vector2(640, 40));
        var hintTx = Txt(hintBtn.transform, "", 21, Color.white, TextAnchor.MiddleCenter, true); Stretch(hintTx.rectTransform);
        var hintFrame = Blk(p, new Color(1, .85f, .1f, 0), Vector2.zero, Vector2.one, Mid);
        var hintArrow = Lbl(p, "", 46, new Color(1, .85f, .1f), Vector2.zero, new Vector2(70, 70));
        int hintBlock = -1, hintDir = 0, hintAt = -1; bool hintShot = false;
        void HintLabel() => hintTx.text = $"İpucu: 1 Joker ya da 2 Ataş (H)    Joker {Game.I.joker} · Ataş {Game.I.atasCep}";
        HintLabel();
        void AskHint()
        {
            var g = Game.I;
            if (hintBlock >= 0) return;   // zaten bir ipucu acik
            var (hb, hd) = CalHint(blocks);
            if (hb < 0) { Sfx.Play("hata", .3f); return; }
            string paid;
            if (g.UseJoker()) paid = "Joker";
            else if (g.SpendAtas(2)) paid = "2 ataş";
            else { Sfx.Play("hata", .35f); hintTx.text = "Joker ya da 2 ataş lazım."; return; }
            hintBlock = hb; hintDir = hd; hintAt = blocks[hb].hor ? blocks[hb].c : blocks[hb].r;
            Sfx.Play("ding", .4f);
            HintLabel();
            Debug.Log($"OFIS takvim ipucu ({paid}): {blocks[hb].name} {(hd > 0 ? "+1" : "-1")}");
        }
        StartCoroutine(HandDemo(p, Cell(5, 1.5f), Cell(5, .5f), 2.8f, 1.4f));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = -1; break; }
            if (me0.c >= 6) { res = 1; break; }
            // ipucu gosterilen blok hareket edince ipucu kapanir
            if (hintBlock >= 0 && (blocks[hintBlock].hor ? blocks[hintBlock].c : blocks[hintBlock].r) != hintAt) hintBlock = -1;
            if (Game.auto)
            {
                autoT -= dt;
                if (autoT <= 0)
                {
                    autoT = .2f;
                    // test: ipucu ilk karede istenir ve onerdigi hamle cozumun ilk hamlesiyle uyumlu mu loglanir
                    if (!autoFail && ai == 0 && hintAt < 0) { Game.I.joker = Mathf.Max(Game.I.joker, 1); AskHint(); autoT = .4f; }
                    else if (!autoFail && ai == 0 && !hintShot) { hintShot = true; Game.I.Shot("mini_takvim_ipucu"); }
                    else if (autoFail) { if (ai++ == 0) Step(blocks[2], 1); else { res = -1; break; } }
                    else if (ai < auto.Length) { var (bi, d) = auto[ai++]; if (Step(blocks[bi], d)) moves++; }
                }
            }
            else
            {
                Vector2 m = LocalMouse(pr);
                if (GameInput.MouseDown(0))
                    foreach (var b in blocks)
                    {
                        var rt = b.img.rectTransform; Vector2 c0 = Center(b);
                        if (Mathf.Abs(m.x - c0.x) < rt.sizeDelta.x / 2 && Mathf.Abs(m.y - c0.y) < rt.sizeDelta.y / 2) { held = b; sel = blocks.IndexOf(b); grabV = b.hor ? m.x : -m.y; }
                    }
                if (!GameInput.MouseHeld(0)) held = null;
                if (held != null)
                {
                    float v = held.hor ? m.x : -m.y;
                    while (v - grabV > CS * .5f) { if (Step(held, 1)) { grabV += CS; moves++; } else { grabV = v - CS * .5f; break; } }
                    while (v - grabV < -CS * .5f) { if (Step(held, -1)) { grabV -= CS; moves++; } else { grabV = v + CS * .5f; break; } }
                }
                if (GameInput.KeyDown(KeyCode.Tab) || GameInput.KeyDown(KeyCode.Q)) { sel = (sel + 1) % blocks.Count; Sfx.Play("blip", .3f); }
                if (GameInput.KeyDown(KeyCode.H) || (GameInput.MouseDown(0) && Over(hintBtn.rectTransform))) { AskHint(); if (hintBlock >= 0) sel = hintBlock; }
                if (GameInput.KeyDown(KeyCode.R))
                {
                    for (int i = 0; i < blocks.Count; i++) { blocks[i].c = CalStart[i].Item2; blocks[i].r = CalStart[i].Item3; }
                    held = null; hintBlock = -1; Sfx.Play("cizim", .4f);
                }
                var sb = blocks[sel];
                int kd = 0;
                if (sb.hor) kd = (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D) ? 1 : 0) - (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A) ? 1 : 0);
                else kd = (GameInput.KeyDown(KeyCode.DownArrow) || GameInput.KeyDown(KeyCode.S) ? 1 : 0) - (GameInput.KeyDown(KeyCode.UpArrow) || GameInput.KeyDown(KeyCode.W) ? 1 : 0);
                if (kd != 0 && Step(sb, kd)) moves++;
            }
            foreach (var b in blocks)
            {
                b.vis = Vector2.Lerp(b.vis, Center(b), 1 - Mathf.Exp(-18 * dt));
                b.img.rectTransform.anchoredPosition = b.vis;
            }
            var s2 = blocks[sel].img.rectTransform;
            selFrame.rectTransform.anchoredPosition = s2.anchoredPosition;
            selFrame.rectTransform.sizeDelta = s2.sizeDelta + new Vector2(12, 12);
            selFrame.color = new Color(1, .85f, .2f, Game.auto ? 0 : .55f + .3f * Mathf.Sin(t * 6));
            selFrame.transform.SetSiblingIndex(s2.GetSiblingIndex());
            if (hintBlock >= 0)
            {
                var hb = blocks[hintBlock]; var hr = hb.img.rectTransform;
                hintFrame.rectTransform.anchoredPosition = hr.anchoredPosition;
                hintFrame.rectTransform.sizeDelta = hr.sizeDelta + new Vector2(18, 18);
                hintFrame.color = new Color(1, .85f, .1f, .65f + .3f * Mathf.Sin(t * 9));
                hintFrame.transform.SetSiblingIndex(hr.GetSiblingIndex());
                Vector2 dir = hb.hor ? new Vector2(hintDir, 0) : new Vector2(0, -hintDir);
                hintArrow.text = hb.hor ? (hintDir > 0 ? "→" : "←") : (hintDir > 0 ? "↓" : "↑");
                hintArrow.rectTransform.anchoredPosition = hr.anchoredPosition + dir * ((hb.hor ? hr.sizeDelta.x : hr.sizeDelta.y) / 2 + 30 + 6 * Mathf.Sin(t * 8));
                hintArrow.transform.SetAsLastSibling();
            }
            else { hintFrame.color = Color.clear; hintArrow.text = ""; }
            yield return null;
        }
        if (res == 1)
        {
            Sfx.Play("kapi_acil", .5f); Sfx.Play("dogru", .45f);
            for (float k = 0; k < .5f; k += Time.unscaledDeltaTime) { me0.img.rectTransform.anchoredPosition += new Vector2(500 * Time.unscaledDeltaTime, 0); yield return null; }
            if (Game.auto) Game.I.Shot("mini_takvim");
        }
        if (st != null) for (int i = 0; i < blocks.Count; i++) { st[2 * i] = blocks[i].c; st[2 * i + 1] = blocks[i].r; }
        Destroy(bg);
        Debug.Log($"OFIS takvim {(res == 1 ? "randevu" : "birakti")} hamle={moves}");
        done(res);
    }

    // Ipucu: tahtanin anlik durumundan BFS. Her blok tek eksende kayar: durum = her blogun kayan koordinati (3 bit).
    // Hedef: SEN 4. sutuna ulasti (sag tarafi kapi, cikis serbest). Donus: (blok, yon); cozum yoksa (-1, 0).
    static (int, int) CalHint(List<CalBlock> blocks)
    {
        int n = blocks.Count;
        if (blocks[0].c >= 4) return (0, 1);
        int Enc(int[] v) { int k = 0; for (int i = 0; i < n; i++) k |= v[i] << (3 * i); return k; }
        var cur = new int[n];
        for (int i = 0; i < n; i++) cur[i] = blocks[i].hor ? blocks[i].c : blocks[i].r;
        int start = Enc(cur);
        var first = new Dictionary<int, int> { [start] = -1 };   // durum -> bu duruma goturen ilk hamle (blok*2 + yon)
        var q = new Queue<int>(); q.Enqueue(start);
        var occ = new bool[6, 6]; var v = new int[n];
        while (q.Count > 0)
        {
            int s = q.Dequeue();
            for (int i = 0; i < n; i++) v[i] = (s >> (3 * i)) & 7;
            System.Array.Clear(occ, 0, occ.Length);
            for (int i = 0; i < n; i++)
                for (int k = 0; k < blocks[i].len; k++)
                {
                    int c = blocks[i].hor ? v[i] + k : blocks[i].c, r = blocks[i].hor ? blocks[i].r : v[i] + k;
                    occ[c, r] = true;
                }
            for (int i = 0; i < n; i++)
                for (int d = -1; d <= 1; d += 2)
                {
                    var b = blocks[i];
                    int nc = b.hor ? (d > 0 ? v[i] + b.len : v[i] - 1) : b.c, nr = b.hor ? b.r : (d > 0 ? v[i] + b.len : v[i] - 1);
                    if (nc < 0 || nc > 5 || nr < 0 || nr > 5 || occ[nc, nr]) continue;
                    v[i] += d; int t = Enc(v); v[i] -= d;
                    if (first.ContainsKey(t)) continue;
                    int mv = first[s] < 0 ? i * 2 + (d > 0 ? 1 : 0) : first[s];
                    if (i == 0 && v[0] + d >= 4) return (mv / 2, mv % 2 == 1 ? 1 : -1);
                    first[t] = mv; q.Enqueue(t);
                }
        }
        return (-1, 0);
    }
}
