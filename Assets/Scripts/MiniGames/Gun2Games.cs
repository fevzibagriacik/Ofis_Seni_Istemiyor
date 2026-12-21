using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gun 2 mini oyunlari: sigorta kablolari (Wires) ve buhar borulari (Pipes).

public partial class UI
{
    // =====================================================================================
    // ---------- sigorta: kablolari ayni renk vidaya bagla (fare: surukle) ----------
    // Yanlis vidada kivilcim; kablo geri doner. Bagli kablolar st'de kalir (yarim kalsa da).
    public IEnumerator Wires(bool[] st, Action<int> done)   // 1 isik geldi, -1 birakti
    {
        var pr = Mini("SİGORTA", "Kabloyu aynı renge götür.   Esc: bırak", new Color(.42f, .36f, .22f), new Vector2(880, 580), out var bg);
        var p = pr.transform;
        Color[] col = { WRed, WYel, WBlu, WGrn };
        int[] right = { 2, 0, 3, 1 };
        float[] ys = { 140, 45, -50, -145 };
        Blk(p, new Color(.16f, .17f, .22f), new Vector2(0, -2), new Vector2(760, 400), Mid);
        var lamp = Spr(p, "ampul0", new Vector2(0, 196), new Vector2(36, 64));
        var ends = new Image[4]; var lines = new Image[4];
        Vector2 L(int i) => new Vector2(-290, ys[i]);
        Vector2 Rt(int j) => new Vector2(290, ys[j]);
        int TermOf(int i) { for (int j = 0; j < 4; j++) if (right[j] == i) return j; return 0; }
        for (int i = 0; i < 4; i++)
        {
            Blk(p, col[i] * .75f, new Vector2(-345, ys[i]), new Vector2(90, 14), Mid);
            lines[i] = Bar(p, col[i]); lines[i].enabled = false;
            Spr(p, "ui_vida", Rt(i), new Vector2(44, 44));
            Blk(p, col[right[i]], Rt(i) + new Vector2(40, 0), new Vector2(20, 30), Mid);
        }
        for (int i = 0; i < 4; i++) ends[i] = Blk(p, col[i], L(i), new Vector2(28, 28), Mid);
        var drag = Bar(p, Color.white); drag.enabled = false;
        var spark = Spr(p, "kivilcim0", Vector2.zero, new Vector2(56, 56)); spark.enabled = false;
        void Draw()
        {
            for (int i = 0; i < 4; i++)
            {
                lines[i].enabled = st[i];
                if (st[i]) { Line(lines[i], L(i), Rt(TermOf(i)), 12); ends[i].rectTransform.anchoredPosition = Rt(TermOf(i)) - new Vector2(22, 0); }
                else ends[i].rectTransform.anchoredPosition = L(i);
            }
        }
        Draw();
        int first = Array.IndexOf(st, false);
        if (first >= 0) StartCoroutine(HandDemo(p, L(first), Rt(TermOf(first))));
        int held = -1, res = -2, autoN = 0; float t = 0, sparkT = 0, autoT = .7f;
        void Spark(int j) { spark.rectTransform.anchoredPosition = Rt(j); sparkT = .45f; Sfx.Play("kivilcim", .5f); }
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = -1; break; }
            if (Game.auto)
            {
                autoT -= dt;
                if (autoT <= 0)
                {
                    autoT = .35f;
                    if (autoFail) { if (autoN++ == 0) Spark(0); else { res = -1; break; } }
                    else { int i = Array.IndexOf(st, false); if (i >= 0) { st[i] = true; Sfx.Play("boru", .5f); UiBurst(p, Rt(TermOf(i)), col[i], 7, "ui_yildiz", 150f, 15f); Draw(); } }
                }
            }
            else
            {
                Vector2 m = LocalMouse(pr);
                if (held < 0 && GameInput.MouseDown(0))
                    for (int i = 0; i < 4; i++) if (!st[i] && (m - L(i)).magnitude < 36) held = i;
                if (held >= 0)
                {
                    drag.enabled = true; drag.color = col[held]; Line(drag, L(held), m, 12);
                    ends[held].rectTransform.anchoredPosition = m;
                    if (!GameInput.MouseHeld(0))
                    {
                        int j = -1;
                        for (int k = 0; k < 4; k++) if ((m - Rt(k)).magnitude < 48) j = k;
                        if (j >= 0 && right[j] == held) { st[held] = true; Sfx.Play("boru", .5f); UiBurst(p, Rt(j), col[held], 8, "ui_yildiz", 160f, 16f); UiRipple(p, Rt(j), col[held], 20, 95, .3f); }
                        else if (j >= 0) { Spark(j); UiBurst(p, Rt(j), Yellow, 6, "ui_yildiz", 160f, 14f); }
                        held = -1; drag.enabled = false; Draw();
                    }
                }
            }
            if (sparkT > 0) { sparkT -= dt; spark.enabled = sparkT > 0; spark.sprite = Art.S("kivilcim" + ((int)(t * 14) % 2)); }
            if (Array.TrueForAll(st, x => x)) res = 1;
            yield return null;
        }
        if (res == 1)
        {
            Draw();
            lamp.sprite = Art.S("ampul1");
            UiBurst(p, new Vector2(0, 196), Yellow, 12, "ui_yildiz", 200f, 18f);
            UiRipple(p, new Vector2(0, 196), Yellow, 30, 180, .4f);
            Sfx.Play("dogru", .5f);
            if (Game.auto) Game.I.Shot("mini_sigorta");
            yield return WaitR(.8f);
        }
        Destroy(bg);
        Debug.Log("OFIS sigorta " + (res == 1 ? "tamam" : "birakti") + " bagli=" + Array.FindAll(st, x => x).Length);
        done(res);
    }

    // =====================================================================================
    // ---------- vana: borulari cevir, buhari bacaya ver (koridordan uzaklastir) ----------
    // 5x3 boru; tikla = 90 derece cevir. Buharin ulastigi borular aydinlanir. Dondurmeler rot'ta kalir.
    static readonly int[] PipeType = { 1, 1, 0, 0, 1,
                                       0, 1, 0, 1, 0,
                                       1, 0, 1, 1, 0 };
    public static readonly int[] PipeStart = { 2, 0, 1, 3, 2,
                                               1, 0, 0, 2, 1,
                                               0, 3, 1, 2, 3 };
    static readonly int[] PipeGoal = { -1, 3, 0, 0, 1, 0, 1, -1, -1, -1, -1, -1, -1, -1, -1 };

    static bool PipeOpen(int type, int rot, int side)
    {
        int s0 = type == 0 ? 1 : 2, s1 = 3;
        return (s0 + rot) % 4 == side || (s1 + rot) % 4 == side;
    }

    static List<int> PipeTrace(int[] rot, out bool ok)
    {
        var path = new List<int>(); ok = false;
        int r = 1, c = 0, from = 3;
        for (int guard = 0; guard < 20; guard++)
        {
            int i = r * 5 + c;
            if (!PipeOpen(PipeType[i], rot[i], from)) break;
            path.Add(i);
            int exit = -1;
            for (int s = 0; s < 4; s++) if (s != from && PipeOpen(PipeType[i], rot[i], s)) exit = s;
            if (exit < 0) break;
            int nr = r + (exit == 2 ? 1 : exit == 0 ? -1 : 0), nc = c + (exit == 1 ? 1 : exit == 3 ? -1 : 0);
            if (nr < 0) { ok = c == 4; break; }
            if (nr > 2 || nc < 0 || nc > 4 || path.Contains(nr * 5 + nc)) break;
            r = nr; c = nc; from = (exit + 2) % 4;
        }
        return path;
    }

    public IEnumerator Pipes(int[] rot, Action<int> done)   // 1 buhar bacada, -1 birakti
    {
        var pr = Mini("VANA", "Tıkla: çevir. Buhar bacaya.   Esc: bırak", new Color(.48f, .30f, .26f), new Vector2(900, 620), out var bg);
        var p = pr.transform;
        const float S = 100;
        Vector2 Pos(int i) => new Vector2(-200 + (i % 5) * S, 70 - (i / 5) * S);
        Blk(p, new Color(.12f, .11f, .10f), new Vector2(0, -30), new Vector2(S * 5 + 20, S * 3 + 20), Mid);
        var tiles = new Image[15]; var ang = new float[15];
        for (int i = 0; i < 15; i++)
        {
            tiles[i] = Spr(p, PipeType[i] == 0 ? "ui_boru_duz" : "ui_boru_kose", Pos(i), new Vector2(S - 4, S - 4));
            ang[i] = -90 * rot[i];
            tiles[i].rectTransform.localRotation = Quaternion.Euler(0, 0, ang[i]);
        }
        Blk(p, new Color(.55f, .50f, .44f), Pos(5) + new Vector2(-S * .8f, 0), new Vector2(S * .6f, 34), Mid);
        Spr(p, "vana", Pos(5) + new Vector2(-S * 1.25f, 0), new Vector2(64, 72));
        var src = Spr(p, "buhar", Pos(5) + new Vector2(-S * .75f, 40), new Vector2(24, 48));
        Blk(p, new Color(.55f, .50f, .44f), Pos(4) + new Vector2(0, S * .7f), new Vector2(34, S * .45f), Mid);
        var chim = Spr(p, "baca", Pos(4) + new Vector2(0, S * 1.05f), new Vector2(40, 80));
        var cur = Blk(p, new Color(1, .85f, .2f, .5f), Pos(0), new Vector2(S, S), Mid);
        cur.transform.SetSiblingIndex(tiles[0].transform.GetSiblingIndex());
        cur.enabled = false;
        int sel = 5, res = -2, autoIdx = 0, autoN = 0; float t = 0, autoT = .8f, okT = 0;
        bool ok = false;
        List<int> path = PipeTrace(rot, out ok);
        void Turn(int i) { rot[i] = (rot[i] + 1) % 4; Sfx.Play("boru", .45f, .08f); UiRipple(p, Pos(i), new Color(.85f, .92f, 1f, .6f), 26, 94, .22f); path = PipeTrace(rot, out ok); }
        StartCoroutine(HandDemo(p, Pos(5) + new Vector2(40, -60), Pos(5) + new Vector2(10, -10)));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = -1; break; }
            if (!ok)
            {
                if (Game.auto)
                {
                    autoT -= dt;
                    if (autoT <= 0)
                    {
                        autoT = .16f;
                        if (autoFail) { if (autoN++ < 3) Turn(7); else { res = -1; break; } }
                        else
                        {
                            while (autoIdx < 15 && (PipeGoal[autoIdx] < 0 || rot[autoIdx] == PipeGoal[autoIdx] || PipeType[autoIdx] == 0 && rot[autoIdx] % 2 == PipeGoal[autoIdx] % 2)) autoIdx++;
                            if (autoIdx < 15) Turn(autoIdx);
                        }
                    }
                }
                else
                {
                    if (GameInput.MouseDown(0))
                        for (int i = 0; i < 15; i++)
                        {
                            Vector2 d = LocalMouse(pr) - Pos(i);
                            if (Mathf.Abs(d.x) < S / 2 && Mathf.Abs(d.y) < S / 2) { sel = i; cur.enabled = false; Turn(i); }
                        }
                    int dx = (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D) ? 1 : 0) - (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A) ? 1 : 0);
                    int dy = (GameInput.KeyDown(KeyCode.DownArrow) || GameInput.KeyDown(KeyCode.S) ? 1 : 0) - (GameInput.KeyDown(KeyCode.UpArrow) || GameInput.KeyDown(KeyCode.W) ? 1 : 0);
                    if (dx != 0 || dy != 0)
                    {
                        int c = Mathf.Clamp(sel % 5 + dx, 0, 4), r = Mathf.Clamp(sel / 5 + dy, 0, 2);
                        sel = r * 5 + c; cur.enabled = true; Sfx.Play("blip", .3f);
                    }
                    if (cur.enabled && (GameInput.KeyDown(KeyCode.E) || GameInput.KeyDown(KeyCode.Space))) Turn(sel);
                }
            }
            cur.rectTransform.anchoredPosition = Pos(sel);
            for (int i = 0; i < 15; i++)
            {
                ang[i] = Mathf.MoveTowardsAngle(ang[i], -90 * rot[i], 900 * dt);
                tiles[i].rectTransform.localRotation = Quaternion.Euler(0, 0, ang[i]);
                int k = path.IndexOf(i);
                bool lit = k >= 0;
                tiles[i].color = lit ? Color.Lerp(new Color(.75f, .92f, 1f), Color.white, .5f + .5f * Mathf.Sin(t * 6 - k)) : Color.white;
            }
            src.rectTransform.anchoredPosition = Pos(5) + new Vector2(-S * .75f, 40 + Mathf.Repeat(t * 40, 20));
            if (ok)
            {
                okT += dt;
                chim.color = new Color(.7f, 1f, .75f);
                if (okT > .2f && okT - dt <= .2f) { Sfx.Play("buhar", .5f); Sfx.Play("dogru", .45f); UiBurst(p, Pos(4) + new Vector2(0, S * 1.1f), Color.white, 10, "ui_yildiz", 180f, 18f); if (Game.auto) Game.I.Shot("mini_vana"); }
                if (okT > 1.1f) res = 1;
            }
            yield return null;
        }
        Destroy(bg);
        Debug.Log("OFIS vana " + (res == 1 ? "baca" : "birakti") + " rot=" + string.Join("", rot));
        done(res);
    }
}
