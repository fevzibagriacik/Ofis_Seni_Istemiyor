using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Atasla kilit acma mini oyunu: atasi dogru aciya getir, basili tutup cevir.

public partial class UI
{
    // =====================================================================================
    // ---------- atasla kilit: ataşı doğru açıya getir, basılı tutup çevir; zorlarsan bükülür ----------
    public IEnumerator Lockpick(Action<int> done)   // 1 acildi, -1 birakti / atas bitti
    {
        var g = Game.I;
        var pr = Mini("KİLİT", "Fare: ataşı çevir.   Basılı tut: kilidi çevir.   Esc: bırak", new Color(.36f, .38f, .46f), new Vector2(860, 600), out var bg);
        var p = pr.transform;
        Vector2 C = new Vector2(0, -10);
        var body = Spr(p, "ui_tabak", C, new Vector2(330, 330)); body.color = new Color(.78f, .66f, .32f);
        var cylGo = Make("Silindir", p);
        var cyl = Place(cylGo, Mid, Mid, C, new Vector2(220, 220));
        var cylImg = cylGo.AddComponent<Image>(); cylImg.sprite = Art.S("ui_tabak"); cylImg.color = new Color(.62f, .52f, .24f); cylImg.raycastTarget = false;
        var hole = Blk(cylGo.transform, new Color(.12f, .1f, .08f), new Vector2(0, -6), new Vector2(26, 90), Mid);
        Blk(cylGo.transform, new Color(.12f, .1f, .08f), new Vector2(0, 30), new Vector2(46, 46), Mid);
        var wrench = Bar(p, new Color(.35f, .38f, .45f));
        var pick = Bar(p, new Color(.86f, .9f, .96f));
        var pickTip = Bar(p, new Color(1, 1, 1));
        var atT = Lbl(p, "", 26, Color.white, new Vector2(-284, 198), new Vector2(240, 40), TextAnchor.MiddleLeft, true);
        var msg = Lbl(p, "", 30, Yellow, new Vector2(0, 198), new Vector2(520, 44), TextAnchor.MiddleCenter, true);
        float sweet = UnityEngine.Random.Range(-70f, 70f), a = 0, turn = 0, strain = 0, t = 0, msgT = 0, autoT = .6f;
        int res = -2, bent = 0;
        StartCoroutine(HandDemo(p, C + new Vector2(-120, 140), C + new Vector2(120, 140), 2.6f, 1.6f));
        while (res == -2)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (QuitKey()) { res = -1; break; }
            bool hold;
            if (Game.auto)
            {
                autoT -= dt;
                float goal = autoFail ? sweet + 55 : sweet + 2;
                a = Mathf.MoveTowards(a, Mathf.Clamp(goal, -90, 90), 160 * dt);
                hold = autoT <= 0 && Mathf.Abs(a - Mathf.Clamp(goal, -90, 90)) < 1;
                if (autoFail && bent >= 1) { res = -1; break; }
            }
            else
            {
                Vector2 m = LocalMouse(pr) - C;
                if (m.magnitude > 30) a = Mathf.Clamp(Mathf.Atan2(m.x, m.y) * Mathf.Rad2Deg, -90, 90);
                hold = GameInput.MouseHeld(0) || GameInput.KeyHeld(KeyCode.Space);
                if (GameInput.KeyHeld(KeyCode.A) || GameInput.KeyHeld(KeyCode.LeftArrow)) a = Mathf.Max(-90, a - 70 * dt);
                if (GameInput.KeyHeld(KeyCode.D) || GameInput.KeyHeld(KeyCode.RightArrow)) a = Mathf.Min(90, a + 70 * dt);
            }
            float diff = Mathf.Abs(a - sweet);
            float allowed = 90 * Mathf.Clamp01(1 - (diff - 5) / 38f);
            if (hold)
            {
                turn = Mathf.MoveTowards(turn, allowed, 120 * dt);
                if (turn >= allowed - .5f && allowed < 89) strain += dt * 1.15f; else strain = Mathf.Max(0, strain - dt * .5f);
            }
            else { turn = Mathf.MoveTowards(turn, 0, 200 * dt); strain = Mathf.Max(0, strain - dt * 1.5f); }
            if (strain > 1)
            {
                strain = 0; turn = 0; bent++;
                g.atasCep = Mathf.Max(0, g.atasCep - 1);
                Sfx.Play("hata", .5f); Sfx.Play("cizim", .4f);
                UiBurst(p, C, Red, 8, "ui_yildiz", 170f, 15f);
                UiShake(pr, 9f, .22f);
                View.I.Shake(.05f, .15f);
                msg.text = "Ataş büküldü!"; msgT = 1.4f;
                Debug.Log("OFIS kilit: atas buküldü, kalan=" + g.atasCep);
                if (g.atasCep <= 0) { msg.text = "Ataşın kalmadı."; yield return WaitR(.9f); res = -1; break; }
            }
            if (turn >= 89) { res = 1; break; }
            msgT -= dt; if (msgT <= 0 && msg.text != "") msg.text = "";
            atT.text = $"Ataş: {g.atasCep}";
            float shake = strain > .05f ? Mathf.Sin(t * 70) * 3 * strain : 0;
            cyl.localRotation = Quaternion.Euler(0, 0, -turn + shake * .3f);
            float r = (a + shake) * Mathf.Deg2Rad;
            Vector2 tip = C + new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * 40, tail = C + new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * 250;
            Line(pick, tip, tail, 10);
            Line(pickTip, tip, tip + new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * 16, 6);
            float wr = (-turn - 90) * Mathf.Deg2Rad;
            Line(wrench, C + new Vector2(Mathf.Cos(wr), Mathf.Sin(wr)) * 30, C + new Vector2(Mathf.Cos(wr), Mathf.Sin(wr)) * 180, 14);
            pick.color = Color.Lerp(new Color(.86f, .9f, .96f), WRed, strain);
            yield return null;
        }
        if (res == 1)
        {
            Sfx.Play("kapi_acil", .55f); Sfx.Play("dogru", .45f);
            UiBurst(p, C, Yellow, 12, "ui_yildiz", 200f, 18f);
            UiRipple(p, C, Green, 50, 260, .4f);
            msg.text = "Açıldı!";
            if (Game.auto) Game.I.Shot("mini_kilit");
            yield return WaitR(.6f);
        }
        Destroy(bg);
        Debug.Log($"OFIS kilit {(res == 1 ? "acildi" : "birakti")} bukulen={bent}");
        done(res);
    }
}
