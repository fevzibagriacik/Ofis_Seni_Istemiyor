using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gun 3 mini oyunlari: kisa secim (Choice), vinc kolu (Crank) ve asansor konusmasi (Pitch).

public partial class UI
{
    // =====================================================================================
    // ---------- secim: kisa soru, 2-3 cevap (← → + E / fare) ----------
    public IEnumerator Choice(string who, string q, string[] opts, Action<int> done, int autoPick = 0)
    {
        var b = Box(root, new Color(.03f, .03f, .07f, .55f)); Stretch(b.rectTransform); b.transform.SetAsLastSibling();
        var pan = Panel(b.transform, Navy);
        Place(pan.gameObject, Mid, Mid, new Vector2(0, -170), new Vector2(1000, 270));
        var pf = Panel(pan.transform, new Color(.24f, .27f, .40f));
        Place(pf.gameObject, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(18, 30), new Vector2(136, 136));
        var por = Make("P", pf.transform).AddComponent<Image>(); por.sprite = Art.S(Portrait(who)); por.preserveAspect = true; por.raycastTarget = false;
        Stretch(por.rectTransform, 8, 8, 8, 8);
        var nm = Txt(pan.transform, who, 26, NameColor(who), TextAnchor.UpperLeft, true);
        Place(nm.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(176, -16), new Vector2(700, 36));
        var qt = Txt(pan.transform, q, 30, Color.white, TextAnchor.UpperLeft);
        Place(qt.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(176, -58), new Vector2(790, 80));
        qt.horizontalOverflow = HorizontalWrapMode.Wrap;
        var bts = new Image[opts.Length];
        float w = Mathf.Min(260, 760f / opts.Length - 20);
        for (int i = 0; i < opts.Length; i++)
            bts[i] = Btn(pan.transform, opts[i], Blue, new Vector2(80 + (i - (opts.Length - 1) / 2f) * (w + 24), -70), new Vector2(w, 64), 28);
        StartCoroutine(Pop(pan.transform));
        int sel = 0, res = -1; float t = 0;
        Vector2 lastMouse = GameInput.MousePos();
        yield return null;
        while (res < 0)
        {
            t += Time.unscaledDeltaTime;
            if (Game.auto) { if (t > .5f) res = autoPick; }
            else
            {
                int dx = (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D) ? 1 : 0) - (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A) ? 1 : 0);
                if (dx != 0) { sel = Mathf.Clamp(sel + dx, 0, opts.Length - 1); Sfx.Play("blip", .3f); }
                bool click = GameInput.MouseDown(0), moved = PointerMoved(ref lastMouse);
                for (int i = 0; i < opts.Length; i++)
                    if ((moved || click) && Over(bts[i].rectTransform)) { if (sel != i) Sfx.Play("blip", .2f); sel = i; if (click) res = i; }
                if (t > .3f && (GameInput.KeyDown(KeyCode.E) || GameInput.KeyDown(KeyCode.Space) || GameInput.KeyDown(KeyCode.Return))) res = sel;
            }
            for (int i = 0; i < opts.Length; i++)
            {
                bts[i].color = i == sel ? new Color(.95f, .66f, .18f) : Blue;
                bts[i].transform.localScale = Vector3.one * (i == sel ? 1.06f : 1f);
            }
            yield return null;
        }
        Sfx.Play("sec", .4f);
        if (Game.auto) Game.I.Shot("secim_" + who);
        Destroy(b.gameObject);
        yield return null;
        done(res);
    }

    // =====================================================================================
    // ---------- vinc: kolu daire cizerek cevir; sepet cikar. Ruzgar esince cevirme: halat kayar ----------
    public IEnumerator Crank(float[] st, Action<int> done)   // 1 tepede, -1 birakti
    {
        var pr = Mini("VİNÇ", "Daire çiz: çevir.   Rüzgârda Space / sağ tık: fren.   Esc: bırak", new Color(.30f, .45f, .60f), new Vector2(940, 620), out var bg);
        var p = pr.transform;
        Vector2 C = new Vector2(190, -20); const float Rad = 118, Y0 = -230, Y1 = 200;
        // bina + sepet rayi
        Blk(p, new Color(.42f, .56f, .64f), new Vector2(-250, -15), new Vector2(170, 470), Mid);
        for (int i = 0; i < 6; i++) Blk(p, new Color(.66f, .82f, .9f), new Vector2(-250, -210 + i * 80), new Vector2(140, 56), Mid);
        Blk(p, new Color(.25f, .28f, .33f), new Vector2(-150, -15), new Vector2(6, 470), Mid);
        var gond = Spr(p, "sepet", new Vector2(-150, Y0), new Vector2(120, 40));
        Blk(p, WGrn, new Vector2(-150, Y1 + 34), new Vector2(46, 10), Mid);
        var wind = new Image[5];
        for (int i = 0; i < 5; i++) { wind[i] = Spr(p, "ruzgar", new Vector2(-40, -150 + i * 70), new Vector2(84, 12)); wind[i].enabled = false; }
        // kol
        var wheel = Spr(p, "ui_tabak", C, new Vector2(Rad * 2 + 40, Rad * 2 + 40));
        wheel.color = new Color(.62f, .68f, .75f);
        var spokes = new Image[4];
        for (int i = 0; i < 4; i++) spokes[i] = Bar(p, new Color(.35f, .38f, .45f));
        var knob = Blk(p, WRed, C + new Vector2(0, Rad), new Vector2(40, 40), Mid);
        var msg = Lbl(p, "", 34, Yellow, new Vector2(190, 225), new Vector2(400, 50), TextAnchor.MiddleCenter, true);
        // v8: fren kolu. Esintide basili tut; cevirirsen ip kayar, iki kayma = sepet dibe
        var brakeBg = Blk(p, new Color(.22f, .24f, .3f), new Vector2(390, -20), new Vector2(54, 200), Mid);
        var brakeLever = Blk(p, new Color(.7f, .72f, .78f), new Vector2(390, 40), new Vector2(70, 22), Mid);
        var brakeT = Lbl(p, "FREN", 20, Color.white, new Vector2(390, -138), new Vector2(120, 28), TextAnchor.MiddleCenter, true);
        float h = st[0], ang = 90, t = 0, wt = 0, slipT = 0, autoT = .8f, prevA = 0, sndT = 0;
        int ws = 0, res = -2, nextKey = 0, slips = 0, gustSlips = 0, drops = 0;
        bool grab = false, pinned = false;
        // gorev 017: 1 atasla disliyi sabitle -> ruzgarda ip kaymaz, ama sepet yari hizda cikar
        var pin = Panel(p, new Color(.55f, .58f, .66f));
        Place(pin.gameObject, Mid, Mid, new Vector2(190, -232), new Vector2(330, 46));
        var pinTx = Txt(pin.transform, "", 19, Color.white, TextAnchor.MiddleCenter, true); Stretch(pinTx.rectTransform, 6, 0, 6, 0);
        void PinLabel() => pinTx.text = pinned ? "Dişli sabit: yarı hız, kayma yok" : $"[Dişliyi Ataşla Sabitle — 1 Ataş]  G   ({Game.I.atasCep})";
        PinLabel();
        KeyCode[][] seq = { new[] { KeyCode.UpArrow, KeyCode.W }, new[] { KeyCode.RightArrow, KeyCode.D }, new[] { KeyCode.DownArrow, KeyCode.S }, new[] { KeyCode.LeftArrow, KeyCode.A } };
        StartCoroutine(CircleDemo(p, C, Rad));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = -1; break; }
            // ruzgar dongusu: 0 sakin 2.6 sn, 1 uyari .8 sn, 2 esinti 1.6 sn
            wt += dt;
            float wl = ws == 0 ? 2.6f : ws == 1 ? .8f : 1.6f;
            if (wt > wl) { wt = 0; ws = (ws + 1) % 3; if (ws == 1) Sfx.Play("ruzgar", .5f); if (ws == 0) gustSlips = 0; }
            for (int i = 0; i < 5; i++)
            {
                wind[i].enabled = ws > 0;
                float k = Mathf.Repeat(t * (ws == 2 ? 2.4f : .9f) + i * .37f, 1);
                wind[i].rectTransform.anchoredPosition = new Vector2(40 - k * 260, -150 + i * 70);
                wind[i].color = new Color(1, 1, 1, ws == 2 ? .95f : .45f);
            }
            float prog = 0;
            bool brake;
            if (Game.auto)
            {
                autoT -= dt;
                if (autoT <= 0 && (ws != 2 || autoFail)) prog = 330 * dt;
                brake = !autoFail && ws == 2;
                if (autoFail && drops >= 1) { res = -1; break; }
            }
            else
            {
                Vector2 m = LocalMouse(pr) - C;
                if (GameInput.MouseDown(0) && m.magnitude > 40 && m.magnitude < Rad + 70) { grab = true; prevA = Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg; }
                if (!GameInput.MouseHeld(0)) grab = false;
                if (grab && m.magnitude > 25)
                {
                    float a = Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg;
                    float d = Mathf.DeltaAngle(prevA, a);
                    prevA = a;
                    if (d < 0 && d > -70) prog = -d;
                }
                foreach (var kc in seq[nextKey])
                    if (GameInput.KeyDown(kc)) { prog += 90; nextKey = (nextKey + 1) % 4; break; }
                brake = GameInput.KeyHeld(KeyCode.Space) || GameInput.MouseHeld(1);
                if (!pinned && (GameInput.KeyDown(KeyCode.G) || (GameInput.MouseDown(0) && Over(pin.rectTransform))))
                {
                    if (Game.I.SpendAtas(1)) { pinned = true; pin.color = WGrn; Sfx.Play("kontrol", .45f); Debug.Log("OFIS vinc disli atasla sabitlendi"); }
                    else { Sfx.Play("hata", .35f); msg.text = "Ataş yok."; }
                    PinLabel();
                }
            }
            if (pinned) prog *= .5f;
            bool gust = ws == 2 && !pinned;   // sabit dislide esinti ipi kaydiramaz
            brakeLever.rectTransform.anchoredPosition = new Vector2(390, brake ? -60 : 40);
            brakeLever.color = brake ? WGrn : (ws == 2 ? WRed : new Color(.7f, .72f, .78f));
            brakeT.color = ws == 2 && !brake && Mathf.Repeat(t, .3f) < .15f ? WRed : Color.white;
            if (prog > 0 && !(brake && gust))
            {
                ang -= prog;
                sndT -= prog;
                if (sndT <= 0) { sndT = 45; Sfx.Play("kol", .35f, .1f); }
                if (gust)
                {
                    // esintide cevirmek: ip kayar
                    if (slipT <= 0)
                    {
                        slips++; gustSlips++;
                        h = Mathf.Max(0, h - .12f);
                        Sfx.Play("hata", .45f); Sfx.Play("cizim", .4f);
                        UiBurst(p, C, Red, 7, "ui_yildiz", 160f, 15f);
                        UiShake(pr, 8f, .2f);
                        slipT = .6f; msg.text = "İp kaydı!";
                        if (gustSlips >= 2)
                        {
                            // ikinci kayma: sepet dibe
                            drops++; gustSlips = 0; h = 0;
                            Sfx.Play("cokme", .6f); msg.text = "Sepet dibe indi!"; slipT = 1.4f;
                            Debug.Log("OFIS vinc: sepet dibe indi");
                        }
                    }
                }
                else h = Mathf.Min(1, h + prog / 360 * .12f);
            }
            else if (gust && !brake && h > 0)
            {
                // frensiz esinti: sepet hizla asagi kayar
                h = Mathf.Max(0, h - .16f * dt);
                if (slipT <= 0) msg.text = "Fren!";
                if (Mathf.Repeat(t, .25f) < dt) Sfx.Play("tekerlek", .25f, .2f);
            }
            else if (ws == 2 && brake && slipT <= 0) msg.text = "";
            if (slipT > 0) { slipT -= dt; if (slipT <= 0) msg.text = ""; }
            st[0] = h;
            float sway = slipT > 0 ? Mathf.Sin(t * 30) * 14 : ws == 2 ? Mathf.Sin(t * 8) * (brake ? 3 : 12) : 0;
            gond.rectTransform.anchoredPosition = new Vector2(-150 + sway, Mathf.Lerp(Y0, Y1, h));
            float r = ang * Mathf.Deg2Rad;
            knob.rectTransform.anchoredPosition = C + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * Rad;
            for (int i = 0; i < 4; i++)
            {
                float a2 = r + i * Mathf.PI / 2;
                Line(spokes[i], C, C + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * (Rad - 6), 14);
            }
            if (h >= 1) { res = 1; Sfx.Play("dogru", .5f); if (Game.auto) Game.I.Shot("mini_vinc"); yield return WaitR(.6f); }
            yield return null;
        }
        Destroy(bg);
        Debug.Log($"OFIS vinc {(res == 1 ? "tepede" : "birakti")} h={h:0.00} kayma={slips} dibe={drops}");
        done(res);
    }

    // =====================================================================================
    // ---------- asansor konusmasi: 40. kattan zemine; sozleri balonla yakala (← → / fare) ----------
    static readonly string[] Good = { "Sinerji", "Vizyon", "Çevik", "Ekosistem", "İnovasyon", "Dönüşüm", "Ölçeklenir", "Strateji", "Yapay zekâ", "Dijital" };
    static readonly string[] Bad = { "Maaş", "İzin", "Mesai", "Zam", "Sendika", "Hafta sonu" };

    public IEnumerator Pitch(Action<int> done)   // 1 ikna oldu, 0 zemine indi
    {
        var pr = Mini("ASANSÖR KONUŞMASI", "Balonu gezdir: iyi sözleri yakala.", new Color(.48f, .19f, .24f), new Vector2(980, 660), out var bg);
        var p = pr.transform;
        const float FloorY = -238, W = 860, Dur = 34f;
        Blk(p, new Color(.55f, .46f, .30f), new Vector2(0, -18), new Vector2(W, 520), Mid);
        Blk(p, new Color(.70f, .60f, .40f), new Vector2(0, -18), new Vector2(W - 30, 490), Mid);
        Blk(p, new Color(.35f, .28f, .20f), new Vector2(0, FloorY - 8), new Vector2(W, 16), Mid);
        var floorTx = Lbl(p, "40", 40, new Color(1f, .45f, .3f), new Vector2(0, 205), new Vector2(120, 50), TextAnchor.MiddleCenter, true);
        Blk(p, new Color(.1f, .08f, .07f), new Vector2(0, 205), new Vector2(110, 52), Mid).transform.SetSiblingIndex(floorTx.transform.GetSiblingIndex());
        var gm = Spr(p, "gm0", new Vector2(330, FloorY + 75), new Vector2(100, 150));
        var gmFace = Lbl(p, "", 40, Color.white, new Vector2(330, FloorY + 175), new Vector2(80, 50), TextAnchor.MiddleCenter, true);
        var den = Spr(p, "deniz_idle0", new Vector2(-330, FloorY + 75), new Vector2(100, 150));
        // ikna cubugu
        Blk(p, new Color(.12f, .1f, .1f), new Vector2(-300, 205), new Vector2(260, 30), Mid);
        var bar = Blk(p, WGrn, new Vector2(-430, 205), new Vector2(0, 24), new Vector2(0, .5f));
        Lbl(p, "İKNA", 20, Color.white, new Vector2(-300, 230), new Vector2(120, 24));
        var bub = Panel(p, Color.white);
        var bubR = Place(bub.gameObject, Mid, Mid, new Vector2(0, FloorY + 34), new Vector2(170, 46));
        var bubT = Txt(bub.transform, "...", 22, Ink, TextAnchor.MiddleCenter); Stretch(bubT.rectTransform);
        var words = new List<(RectTransform rt, Text tx, bool good, float vy)>();
        float x = 0, t = 0, ikna = 0, spawnT = .6f, faceT = 0;
        int res = -2, caught = 0, bads = 0;
        var rnd = new System.Random(Game.auto ? 3 : Environment.TickCount);
        StartCoroutine(KeyDemo(p, new Vector2(0, -120), new[] { "←", "→" }));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            int floor = Mathf.Max(0, 40 - Mathf.FloorToInt(t / Dur * 40));
            floorTx.text = floor.ToString();
            // kelime yagmuru
            spawnT -= dt;
            if (spawnT <= 0)
            {
                spawnT = Mathf.Lerp(.85f, .5f, t / Dur);
                bool good = rnd.NextDouble() < .62;
                string s = good ? Good[rnd.Next(Good.Length)] : Bad[rnd.Next(Bad.Length)];
                var w = Panel(p, new Color(.16f, .17f, .26f));
                var rt = Place(w.gameObject, Mid, Mid, new Vector2(-300 + (float)rnd.NextDouble() * 600, 170), new Vector2(150, 40));
                var tx = Txt(w.transform, s, 22, Color.white, TextAnchor.MiddleCenter, true); Stretch(tx.rectTransform);
                words.Add((rt, tx, good, 120 + t * 4 + (float)rnd.NextDouble() * 40));
            }
            // balon
            float target = x;
            if (Game.auto)
            {
                if (!autoFail)
                {
                    float best = 999; target = x;
                    foreach (var w in words) if (w.good && w.rt.anchoredPosition.y > FloorY + 30 && w.rt.anchoredPosition.y < 120 && w.rt.anchoredPosition.y < best) { best = w.rt.anchoredPosition.y; target = w.rt.anchoredPosition.x; }
                    foreach (var w in words) if (!w.good && w.rt.anchoredPosition.y < FloorY + 120 && w.rt.anchoredPosition.y > FloorY && Mathf.Abs(w.rt.anchoredPosition.x - target) < 120) target += w.rt.anchoredPosition.x > target ? -150 : 150;
                }
                else
                {
                    // bilerek kaybet: kotu sozlerin pesinden git
                    float best = 999;
                    foreach (var w in words) if (!w.good && w.rt.anchoredPosition.y > FloorY + 30 && w.rt.anchoredPosition.y < best) { best = w.rt.anchoredPosition.y; target = w.rt.anchoredPosition.x; }
                }
                x = Mathf.MoveTowards(x, Mathf.Clamp(target, -320, 320), 700 * dt);
            }
            else
            {
                float k = (GameInput.KeyHeld(KeyCode.RightArrow) || GameInput.KeyHeld(KeyCode.D) ? 1 : 0) - (GameInput.KeyHeld(KeyCode.LeftArrow) || GameInput.KeyHeld(KeyCode.A) ? 1 : 0);
                if (k != 0) x += k * 620 * dt;
                else if (GameInput.MouseHeld(0) || Mathf.Abs(GameInput.MouseDeltaX()) > .01f) x = Mathf.MoveTowards(x, LocalMouse(pr).x, 900 * dt);
                x = Mathf.Clamp(x, -340, 340);
            }
            bubR.anchoredPosition = new Vector2(x, FloorY + 34);
            for (int i = words.Count - 1; i >= 0; i--)
            {
                var w = words[i];
                w.rt.anchoredPosition += new Vector2(0, -w.vy * dt);
                Vector2 wp = w.rt.anchoredPosition;
                if (wp.y < FloorY + 60 && wp.y > FloorY + 10 && Mathf.Abs(wp.x - x) < 150)
                {
                    if (w.good) { ikna = Mathf.Min(1, ikna + .14f); caught++; Sfx.Play("kelime", .45f, .1f); gmFace.text = "+"; gmFace.color = WGrn; }
                    else { ikna = Mathf.Max(0, ikna - .2f); bads++; Sfx.Play("hata", .4f); gmFace.text = "!"; gmFace.color = WRed; bubT.text = w.tx.text + "?!"; }
                    if (w.good) bubT.text = w.tx.text;
                    faceT = .7f;
                    Destroy(w.rt.gameObject); words.RemoveAt(i); continue;
                }
                if (wp.y < FloorY - 20) { Destroy(w.rt.gameObject); words.RemoveAt(i); }
            }
            if (faceT > 0) { faceT -= dt; if (faceT <= 0) gmFace.text = ""; }
            gm.sprite = Art.S(Mathf.Repeat(t, 3.2f) < .12f ? "gm1" : "gm0");
            bar.rectTransform.sizeDelta = new Vector2(260 * ikna, 24);
            if (ikna >= 1) res = 1;
            else if (t >= Dur) res = 0;
            if (Game.auto && t > 6 && t - dt <= 6) Game.I.Shot("mini_asansor");
            yield return null;
        }
        if (res == 0) floorTx.text = "0";
        Sfx.Play(res == 1 ? "jingle_imza" : "asansor", .55f);
        yield return WaitR(.8f);
        Destroy(bg);
        Debug.Log($"OFIS asansor {(res == 1 ? "ikna" : "zemin")} yakalanan={caught} kotu={bads} t={t:0.0}");
        done(res);
    }

    // v8: son form Final8.cs'te.
}
