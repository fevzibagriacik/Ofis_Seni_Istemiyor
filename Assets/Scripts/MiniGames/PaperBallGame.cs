using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Kagit top mini oyunu: ret mektuplarini sapanla kacan cop kutusuna at.

public partial class UI
{
    // ---------- v6 kagit top: koli dolusu ret mektubunu cope at. Fare: topu tut, geri cek, birak (sapan) ----------
    // 3 basket. Ilk basketten sonra cop kutusu tekerlek takip kacar; ikinciden sonra hizlanir, zikzak yapar.
    // Top sinirsiz (1.204 mektup). Esc: birak; basketler st[0]'da kalir, sonra kalinan yerden.
    public IEnumerator PaperBall(int[] st, Action<int> done)   // 1 koli bitti, -1 birakti
    {
        var pr = Mini("KÂĞIT TOP", "Fare: topu tut, geri çek, bırak.   Esc: bırak", new Color(.30f, .42f, .58f), new Vector2(900, 580), out var bg);
        var p = pr.transform;
        const float G = 900, K = 5.2f, MaxPull = 170, Half = 34, FloorY = -215;
        Vector2 start = new Vector2(-300, -110);
        Blk(p, new Color(.22f, .24f, .34f), new Vector2(0, FloorY), new Vector2(860, 8), new Vector2(.5f, 1));
        Spr(p, "deniz_idle0", new Vector2(-340, FloorY + 60), new Vector2(64, 120));
        Spr(p, "koli", new Vector2(-392, FloorY + 34), new Vector2(72, 66));
        var bin = Spr(p, "cop_kutusu", new Vector2(270, FloorY + 44), new Vector2(74, 88));
        var msg = Lbl(p, "", 30, Yellow, new Vector2(0, 120), new Vector2(600, 40), TextAnchor.MiddleCenter, true);
        var ball = Spr(p, "kagit_top", start, new Vector2(30, 30));
        var dots = new Image[7];
        for (int i = 0; i < dots.Length; i++) { float sz = Mathf.Lerp(9f, 4.5f, i / 6f); dots[i] = Blk(p, new Color(1, 1, 1, Mathf.Lerp(.75f, .25f, i / 6f)), start, new Vector2(sz, sz), Mid); dots[i].enabled = false; }
        var band = Blk(p, new Color(1, 1, 1, .35f), start, new Vector2(4, 0), new Vector2(.5f, 0));   // sapan lastigi
        var icons = new Image[3];
        for (int i = 0; i < 3; i++) icons[i] = Spr(p, "kagit_top", new Vector2(330 + i * 34, 196), new Vector2(26, 26));
        int hits = st[0];
        float binTop = 0, binX = 270, stageT = 0;
        // kutu hareketi: zamana bagli (otomatik test onceden hesaplayabilsin)
        float BinAt(int stage, float tau) =>
            stage == 0 ? 270 : stage == 1 ? 240 + 110 * Mathf.Sin(1.4f * tau) : 240 + 120 * Mathf.Sin(2.3f * tau + .8f * Mathf.Sin(1.1f * tau));
        void SetStage()
        {
            for (int i = 0; i < 3; i++) icons[i].color = i < hits ? new Color(1, 1, 1, .2f) : Color.white;
            bool wheels = hits >= 1;
            bin.sprite = Art.S(wheels ? "cop_kutusu_teker" : "cop_kutusu");
            bin.rectTransform.sizeDelta = wheels ? new Vector2(74, 104) : new Vector2(74, 88);
            binTop = wheels ? FloorY + 85 : FloorY + 70;
            stageT = 0;
        }
        SetStage();
        // ucus benzetimi: verilen hizla agiz yuksekligini asagi gectigi an ve x
        bool Arrive(Vector2 v, out float t, out float x)
        {
            float a = .5f * G, b = -v.y, c = binTop - start.y;     // a t^2 + b t + c = 0
            float disc = b * b - 4 * a * c;
            t = 0; x = 0;
            if (disc < 0) return false;
            t = (-b + Mathf.Sqrt(disc)) / (2 * a);
            x = start.x + v.x * t;
            return true;
        }
        Vector2 AutoPull(bool good)
        {
            float ang = 55 * Mathf.Deg2Rad, target = BinAt(Mathf.Min(hits, 2), stageT);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float sp = 600;
            for (int it = 0; it < 5; it++)
            {
                float lo = 200, hi = MaxPull * K;
                for (int k = 0; k < 30; k++) { float mid = (lo + hi) / 2; Arrive(dir * mid, out _, out float xm); if (xm < target) lo = mid; else hi = mid; }
                sp = (lo + hi) / 2;
                Arrive(dir * sp, out float ta, out _);
                target = BinAt(Mathf.Min(hits, 2), stageT + ta);
            }
            if (!good) sp *= .78f;
            return dir * sp / K;
        }
        yield return Release();
        // canli gosterim: hayalet el topu tutup geri ceker, birakir
        if (hits == 0)
        {
            var hand = Spr(p, "ui_el", start + new Vector2(8, -14), new Vector2(44, 56));
            float t = 0;
            while (t < 2.2f && !(t > .15f && !Game.auto && AnyInput()))
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01((Mathf.Repeat(t, 1.1f) - .15f) / .6f);
                Vector2 pull = new Vector2(-110, -75) * Mathf.SmoothStep(0, 1, k);
                hand.rectTransform.anchoredPosition = start + pull * .5f + new Vector2(8, -14);
                ball.rectTransform.anchoredPosition = start + pull * .5f;
                hand.color = new Color(1, 1, 1, Mathf.Repeat(t, 1.1f) > .95f ? .2f : .9f);
                Vector2 v = -pull * K;
                for (int i = 0; i < dots.Length; i++) { float tt = (i + 1) * .06f; dots[i].enabled = k > .05f; dots[i].rectTransform.anchoredPosition = start + new Vector2(v.x * tt, v.y * tt - .5f * G * tt * tt); }
                yield return null;
            }
            Destroy(hand.gameObject);
            foreach (var d in dots) d.enabled = false;
            ball.rectTransform.anchoredPosition = start;
        }
        int res = 0, autoN = 0;
        bool quit = false, shot = false;
        while (hits < 3 && !quit)
        {
            // nisan: fareyle topu tut, geri cek
            bool drag = false;
            Vector2 pullV = Vector2.zero;
            float autoT = 0;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                stageT += dt;
                binX = BinAt(Mathf.Min(hits, 2), stageT);
                bin.rectTransform.anchoredPosition = new Vector2(binX, bin.rectTransform.sizeDelta.y / 2 + FloorY);
                if (!Game.auto && QuitKey()) { quit = true; break; }
                if (Game.auto)
                {
                    autoT += dt;
                    if (autoT > .45f)
                    {
                        // autoFail: ilk atis basket, sonraki ikisi kisa, sonra birakir
                        if (autoFail && autoN >= 3) { quit = true; break; }
                        pullV = AutoPull(!(autoFail && autoN >= 1));
                        autoN++;
                        break;
                    }
                }
                else
                {
                    Vector2 m = LocalMouse(pr);
                    if (!drag && GameInput.MouseDown(0) && (m - start).magnitude < 90) drag = true;
                    if (drag)
                    {
                        pullV = Vector2.ClampMagnitude(start - m, MaxPull);
                        if (!GameInput.MouseHeld(0)) { drag = false; if (pullV.magnitude > 18) break; pullV = Vector2.zero; }
                    }
                }
                Vector2 v0 = pullV * K;
                ball.rectTransform.anchoredPosition = start - pullV * .35f;
                band.rectTransform.anchoredPosition = start;
                band.rectTransform.sizeDelta = new Vector2(4, drag ? pullV.magnitude * .35f : 0);
                band.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-pullV.y, -pullV.x) * Mathf.Rad2Deg - 90);
                for (int i = 0; i < dots.Length; i++)
                {
                    float tt = (i + 1) * .06f;
                    dots[i].enabled = drag && pullV.magnitude > 18;
                    dots[i].rectTransform.anchoredPosition = start + new Vector2(v0.x * tt, v0.y * tt - .5f * G * tt * tt);
                }
                yield return null;
            }
            foreach (var d in dots) d.enabled = false;
            band.rectTransform.sizeDelta = new Vector2(4, 0);
            if (quit) break;
            // ucus
            Sfx.Play("firlat", .45f);
            Vector2 vel = pullV * K, q = start, prev;
            bool inBin = false;
            float ft = 0;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                ft += dt; stageT += dt;
                binX = BinAt(Mathf.Min(hits, 2), stageT);
                bin.rectTransform.anchoredPosition = new Vector2(binX, bin.rectTransform.sizeDelta.y / 2 + FloorY);
                prev = q;
                q = start + new Vector2(vel.x * ft, vel.y * ft - .5f * G * ft * ft);
                ball.rectTransform.anchoredPosition = q;
                ball.rectTransform.localRotation = Quaternion.Euler(0, 0, -ft * 540);
                if (Game.auto && !shot && hits >= 1 && ft > .3f) { shot = true; Game.I.Shot("mini_kagit_top"); }
                if (prev.y > binTop && q.y <= binTop && Mathf.Abs(q.x - binX) < Half) { inBin = true; break; }
                if (q.y < FloorY + 10 || q.x > 440 || q.x < -440) break;
                yield return null;
            }
            Debug.Log($"OFIS kagit top: basket={inBin} x={q.x:0} kutu={binX:0} asama={Mathf.Min(hits, 2)}");
            if (inBin)
            {
                hits++; st[0] = hits;
                Sfx.Play("cop", .6f);
                UiSquash(bin.transform, 1.2f, .82f, .2f);
                UiBurst(p, new Vector2(binX, binTop + 12), Yellow, 10, "ui_yildiz", 190f, 16f);
                UiRipple(p, new Vector2(binX, binTop), Green, 26, 130, .34f);
                UiFloatText(p, new Vector2(binX, binTop + 36), hits >= 3 ? "TEMİZ!" : "BASKET!", Yellow, 26);
                msg.text = "";
                if (hits < 3) { Sfx.Play("kutu_kac", .45f); SetStage(); }
            }
            else { msg.text = q.x < binX ? "Kısa." : "Uzun."; Sfx.Play("hata", .35f); UiBurst(p, new Vector2(q.x, FloorY + 14), new Color(.8f, .82f, .88f), 5, "ui_yildiz", 110f, 11f); }
            ball.rectTransform.localRotation = Quaternion.identity;
            ball.rectTransform.anchoredPosition = start;
            for (float w = 0; w < (Game.auto ? .25f : .6f); w += Time.unscaledDeltaTime)
            {
                stageT += Time.unscaledDeltaTime;
                bin.rectTransform.anchoredPosition = new Vector2(BinAt(Mathf.Min(hits, 2), stageT), bin.rectTransform.sizeDelta.y / 2 + FloorY);
                yield return null;
            }
            msg.text = "";
        }
        if (hits >= 3) { res = 1; Sfx.Play("kontrol", .5f); for (int i = 0; i < 3; i++) icons[i].color = new Color(1, 1, 1, .2f); yield return new WaitForSecondsRealtime(Game.auto ? .3f : .9f); }
        else res = -1;
        Destroy(bg);
        done(res);
    }
}
