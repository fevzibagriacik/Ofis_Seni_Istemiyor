using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Dunyadaki kisa beceri mini oyunlari: sulama, otomat (zamanlama + ataş kestirmesi), kafein testi, cay secimi, mikrodalga.

public partial class UI
{
    // ---------- sulama: utangac bitki kacar. Bardagi gezdir, damlalari saksiya dusur ----------
    // st[0]: bitkinin aldigi damla. Su biterse ilerleme kalir; yeni bardakla kaldigi yerden devam.
    // st[1]: Esc ile birakilan bardakta kalan su (binde; 0 = dolu bardak). Vazgecmek suyu yenilemez.
    public const int WaterNeed = 26;
    public IEnumerator Watering(int[] st, Action<int> done)   // 1 canlandi, 0 su bitti, -1 vazgecti
    {
        var pr = Mini("SULAMA", "A / D ya da fare: bardağı gezdir.   Esc: vazgeç", new Color(.22f, .52f, .30f), new Vector2(780, 610), out var bg);
        var p = pr.transform;
        Blk(p, new Color(.22f, .24f, .34f), new Vector2(0, -238), new Vector2(740, 10), Mid);
        var plant = Spr(p, st[0] >= WaterNeed / 2 ? "bitki_yari" : "bitki_kuru", new Vector2(0, -160), new Vector2(96, 144));
        var cup = Spr(p, "su_bardak", new Vector2(0, 178), new Vector2(64, 64));
        cup.rectTransform.localRotation = Quaternion.Euler(0, 0, -40);
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(-350, -40), new Vector2(22, 304), Mid);
        var life = Blk(p, new Color(.36f, .82f, .42f), new Vector2(-350, -190), new Vector2(16, 0), new Vector2(.5f, 0));
        Blk(p, new Color(.08f, .09f, .15f), new Vector2(350, -40), new Vector2(22, 304), Mid);
        var wat = Blk(p, new Color(.36f, .66f, 1f), new Vector2(350, -190), new Vector2(16, 300), new Vector2(.5f, 0));
        Lbl(p, "Bitki", 20, new Color(.6f, .95f, .6f), new Vector2(-350, -212), new Vector2(90, 26));
        Lbl(p, "Su", 20, new Color(.6f, .8f, 1f), new Vector2(350, -212), new Vector2(90, 26));
        var msg = Lbl(p, "", 24, Color.white, new Vector2(0, 100), new Vector2(730, 34), TextAnchor.MiddleCenter, true);
        var drops = new List<RectTransform>();
        var vel = new List<float>();
        float px = 0, pv = 110, turn = 1f, cx = 0, water = st[1] > 0 ? st[1] / 1000f : 1f, spawn = 0, t = 0, flinch = 0, msgT = 0;
        int hits = Mathf.Clamp(st[0], 0, WaterNeed - 1), res = 0, hits0 = hits;
        const int need = WaterNeed;
        bool shot = false;
        if (hits > 0) { msg.text = $"Kaldığın yerden: %{Mathf.RoundToInt(100f * hits / need)}"; msgT = 1.8f; }
        Vector2 lastMouse = GameInput.MousePos();
        yield return Release();
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (!Game.auto && QuitKey()) { res = -1; break; }
            // bitki: rastgele yon degistirir, damla degince bazen irkilir
            turn -= dt;
            if (turn <= 0)
            {
                turn = UnityEngine.Random.Range(.6f, 1.4f);
                pv = UnityEngine.Random.Range(70f, 150f) * (UnityEngine.Random.value < .5f ? -1 : 1);
            }
            flinch = Mathf.Max(0, flinch - dt);
            px += pv * (flinch > 0 ? 2.2f : 1f) * dt;
            if (px > 280) { px = 280; pv = -Mathf.Abs(pv); }
            if (px < -280) { px = -280; pv = Mathf.Abs(pv); }
            plant.rectTransform.anchoredPosition = new Vector2(px, -160);
            float prevCx = cx;
            // bardak: tus ya da fare
            float dir = (GameInput.KeyHeld(KeyCode.D) || GameInput.KeyHeld(KeyCode.RightArrow) ? 1 : 0) - (GameInput.KeyHeld(KeyCode.A) || GameInput.KeyHeld(KeyCode.LeftArrow) ? 1 : 0);
            // test: autoFail = ilk saniyeden sonra bitkiyi kacir (yarim sulama; ilerleme korunuyor mu?)
            if (Game.auto) cx = Mathf.MoveTowards(cx, Mathf.Clamp(autoFail && t > .9f ? (px > 0 ? -300 : 300) : px + pv * .8f - 18, -300, 300), 1400 * dt);
            else if (dir != 0) cx += dir * 440 * dt;
            else if ((GameInput.MousePos() - lastMouse).sqrMagnitude > 1) cx = LocalMouse(pr).x - 18;
            lastMouse = GameInput.MousePos();
            cx = Mathf.Clamp(cx, -300, 300);
            cup.rectTransform.anchoredPosition = new Vector2(cx, 178);
            cup.rectTransform.localRotation = Quaternion.Euler(0, 0, -40 - Mathf.Clamp((cx - prevCx) * 1.4f, -12f, 12f));
            // damlalar
            if (water > 0)
            {
                water -= dt / 6.5f;
                spawn -= dt;
                if (spawn <= 0)
                {
                    spawn = .075f;
                    var d = Spr(p, "ui_damla", new Vector2(cx + 18, 150), new Vector2(12, 18));
                    d.raycastTarget = false;
                    drops.Add(d.rectTransform);
                    vel.Add(0);
                }
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                vel[i] += 900 * dt;
                var dp = drops[i].anchoredPosition;
                dp.y -= vel[i] * dt;
                drops[i].anchoredPosition = dp;
                bool hit = dp.y < -110 && dp.y > -170 && Mathf.Abs(dp.x - px) < 46;
                if (hit || dp.y < -232)
                {
                    if (hit)
                    {
                        hits++;
                        Sfx.Play("su", .1f, .3f);
                        UiBurst(p, new Vector2(dp.x, -120), new Color(.50f, .84f, 1f), 3, "ui_damla", 115f, 10f);
                        UiSquash(plant.transform, 1.12f, .90f, .12f);
                        if (hits == need / 2) { plant.sprite = Art.S("bitki_yari"); Sfx.Play("buyume", .3f); UiBurst(p, new Vector2(px, -135), Green, 8, "ui_yildiz", 170f, 18f); }
                        if (UnityEngine.Random.value < .06f) { flinch = .35f; pv = -pv; msg.text = "Gıdıklanıyor!"; msgT = 1f; }
                    }
                    Destroy(drops[i].gameObject);
                    drops.RemoveAt(i); vel.RemoveAt(i);
                }
            }
            msgT -= dt;
            if (msgT <= 0) msg.text = "";
            life.rectTransform.sizeDelta = new Vector2(16, 300f * Mathf.Clamp01(hits / (float)need));
            wat.rectTransform.sizeDelta = new Vector2(16, 300f * Mathf.Clamp01(water));
            if (Game.auto && !shot && t > 1.2f) { shot = true; Game.I.Shot("mini_sulama"); }
            if (hits >= need) { res = 1; break; }
            if (water <= 0 && drops.Count == 0) break;
            yield return null;
        }
        foreach (var d in drops) if (d) Destroy(d.gameObject);
        st[0] = Mathf.Min(hits, need);
        st[1] = res < 0 ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Clamp01(water) * 1000)) : 0;
        Debug.Log($"OFIS sulama damla {hits0}->{hits}/{need}");
        if (res == 1) { plant.sprite = Art.S("bitki"); msg.text = "Canlandı!"; Sfx.Play("buyume", .6f); UiBurst(p, new Vector2(px, -130), Yellow, 12, "ui_yildiz", 220f, 20f); UiRipple(p, new Vector2(px, -145), Green, 40, 210, .42f); }
        else if (res == 0) { msg.text = $"Su bitti. Bitki %{Mathf.RoundToInt(100f * hits / need)} canlı. Kalanı sonraki bardakta."; Sfx.Play("hata", .45f); }
        if (res >= 0) yield return new WaitForSecondsRealtime(Game.auto ? .3f : 1.6f);
        Destroy(bg);
        done(res);
    }

    // ---------- otomat: igne gidip gelir. Yesilde E: cikolata bir raf iner. Kirmizida E: otomat egilir ----------
    public IEnumerator OtomatGame(Action<int> done)   // 0 cikolata dustu, 1 devrildi, 2 vazgecti
    {
        var pr = Mini("OTOMAT", "E: salla (doğru anda).   Esc: vazgeç", new Color(.70f, .20f, .22f), new Vector2(640, 620), out var bg);
        var p = pr.transform;
        var oto = Spr(p, "otomat", Vector2.zero, new Vector2(144, 240));
        var orr = oto.rectTransform;
        orr.pivot = new Vector2(.5f, 0);
        orr.anchoredPosition = new Vector2(-130, -128);
        var choc = Spr(oto.transform, "cikolata", new Vector2(-16, 74), new Vector2(42, 24));
        Lbl(p, "Denge", 22, Color.white, new Vector2(170, 150), new Vector2(160, 30));
        var pips = new Image[3];
        for (int i = 0; i < 3; i++) pips[i] = Blk(p, Green, new Vector2(130 + i * 40, 112), new Vector2(30, 30), Mid);
        var msg = Lbl(p, "", 26, Color.white, new Vector2(170, 30), new Vector2(300, 70), TextAnchor.MiddleCenter, true);
        const float half = 250, my = -196;
        Blk(p, new Color(.75f, .22f, .22f), new Vector2(0, my), new Vector2(half * 2, 30), Mid);
        var yel = Blk(p, new Color(.95f, .78f, .25f), new Vector2(0, my), new Vector2(150, 30), Mid);
        var grn = Blk(p, new Color(.25f, .75f, .40f), new Vector2(0, my), new Vector2(60, 30), Mid);
        var needle = Blk(p, Color.white, new Vector2(0, my), new Vector2(6, 50), Mid);
        float gc = 0, t = 0, speed = 2.0f, cool = 0, wob = 0;
        int step = 0, tilt = 0, res = 2;
        bool shot = false;
        // gorev 017: atasla teli buk (2 atas) -> zamanlama oynamadan cikolata duser
        var bend = Panel(p, new Color(.35f, .40f, .54f));
        Place(bend.gameObject, Mid, Mid, new Vector2(170, -64), new Vector2(284, 66));
        var bendTx = Txt(bend.transform, "", 16, Color.white, TextAnchor.MiddleCenter, true); Stretch(bendTx.rectTransform, 8, 4, 8, 4);
        void BendLabel() => bendTx.text = $"Ataşla Teli Bük (2 Ataş)\n[B]  Ataş: {Game.I.atasCep}";
        BendLabel();
        void NewGreen()
        {
            gc = UnityEngine.Random.Range(-half + 40, half - 40);
            yel.rectTransform.anchoredPosition = new Vector2(gc, my);
            grn.rectTransform.anchoredPosition = new Vector2(gc, my);
        }
        NewGreen();
        yield return Release();
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt; cool -= dt;
            if (!Game.auto && QuitKey()) break;
            float nx = Mathf.Sin(t * speed) * (half - 6);
            needle.rectTransform.anchoredPosition = new Vector2(nx, my);
            float d = Mathf.Abs(nx - gc);
            if (!Game.auto && (GameInput.KeyDown(KeyCode.B) || (GameInput.MouseDown(0) && Over(bend.rectTransform))))
            {
                if (Game.I.SpendAtas(2))
                {
                    step = 3; msg.text = "Tel büküldü. Düştü!";
                    Sfx.Play("otomat", .6f);
                    UiFloatText(p, new Vector2(-130, 80), "ATAŞ!", Yellow, 26);
                    Debug.Log("OFIS otomat atasla teli bukuldu");
                    res = 0; break;
                }
                Sfx.Play("hata", .35f); msg.text = "İki ataş lazım."; BendLabel();
            }
            bool press = Game.auto ? (autoFail ? d > 120 : d < 10) : TapKey();
            if (press && cool <= 0)
            {
                cool = .3f;
                Sfx.Play("sallama", .5f, .1f);
                if (d <= 30)
                {
                    step++; wob = .3f;
                    msg.text = step < 3 ? "Tık!" : "Düştü!";
                    Sfx.Play("otomat", .5f);
                    choc.rectTransform.anchoredPosition = new Vector2(-16, 74 - 48 * step);
                    UiBurst(p, new Vector2(nx, my), Yellow, 8, "ui_yildiz", 170f, 16f);
                    UiRipple(p, new Vector2(nx, my), Green, 24, 110, .3f);
                    UiFloatText(p, new Vector2(-130, 80), step < 3 ? "TIK!" : "DÜŞTÜ!", Yellow, 26);
                    UiSquash(oto.transform, 1.08f, .94f, .16f);
                    speed += .4f;
                    NewGreen();
                }
                else if (d <= 75) { msg.text = "Gıcırt."; wob = .15f; }
                else
                {
                    tilt++; wob = .2f;
                    msg.text = tilt < 3 ? "Otomat sana eğildi!" : "GIIICIRT!";
                    pips[tilt - 1].color = Red;
                    UiBurst(p, new Vector2(nx, my), Red, 7, "ui_yildiz", 160f, 15f);
                    UiShake(pr, 9f, .22f);
                    Sfx.Play("dusme", .35f);
                }
                if (Game.auto && !shot) { shot = true; Game.I.Shot("mini_otomat"); }
            }
            wob = Mathf.Max(0, wob - dt);
            orr.localRotation = Quaternion.Euler(0, 0, tilt * 7f + Mathf.Sin(t * 60) * 5f * wob / .3f);
            if (step >= 3) { res = 0; break; }
            if (tilt >= 3) { res = 1; break; }
            yield return null;
        }
        if (res == 0)
        {
            UiBurst(p, new Vector2(-146, -100), Yellow, 12, "ui_yildiz", 200f, 18f);
            for (float k = 0; k < .35f; k += Time.unscaledDeltaTime) { choc.rectTransform.anchoredPosition = new Vector2(-16, Mathf.Lerp(-70, -100, k / .35f)); yield return null; }
            yield return new WaitForSecondsRealtime(Game.auto ? .2f : .6f);
        }
        else if (res == 1)
        {
            for (float k = 0; k < .3f; k += Time.unscaledDeltaTime) { orr.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(21, 85, k / .3f)); yield return null; }
            Sfx.Play("dusme", .7f);
            yield return new WaitForSecondsRealtime(Game.auto ? .2f : .5f);
        }
        Destroy(bg);
        done(res);
    }

    // ---------- kafein testi: titreyen noktayi kayan halkanin icinde tut (5 sn) ----------
    public IEnumerator SteadyHand(Action<bool> done)
    {
        var pr = Mini("KAFEİN TESTİ", "Fareyle titreyen noktayı halkada tut.", new Color(.45f, .30f, .18f), new Vector2(660, 580), out var bg);
        var p = pr.transform;
        Blk(p, new Color(.07f, .08f, .14f), new Vector2(0, -6), new Vector2(600, 400), Mid);
        var ring = Spr(p, "ui_halka", Vector2.zero, new Vector2(128, 128));
        var dot = Blk(p, Color.white, Vector2.zero, new Vector2(14, 14), Mid);
        Blk(p, new Color(.2f, .2f, .3f), new Vector2(0, -226), new Vector2(400, 12), Mid);
        var outBar = Blk(p, Red, new Vector2(-200, -226), new Vector2(0, 12), new Vector2(0, .5f));
        var msg = Lbl(p, "", 26, Color.white, new Vector2(0, 176), new Vector2(560, 32), TextAnchor.MiddleCenter, true);
        float t = 0, outT = 0;
        const float dur = 5f, limit = 1.2f;
        bool shot = false;
        yield return Release();
        while (t < dur && outT < limit)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            Vector2 rc = new Vector2(Mathf.Sin(t * 1.3f) * 200, Mathf.Sin(t * 1.9f + 1f) * 120 - 6);
            ring.rectTransform.anchoredPosition = rc;
            Vector2 aim = Game.auto ? rc : LocalMouse(pr);
            float amp = Mathf.Lerp(10, 30, t / dur);
            Vector2 jit = new Vector2(Mathf.PerlinNoise(t * 7, 0) - .5f, Mathf.PerlinNoise(0, t * 7) - .5f) * 2 * amp;
            Vector2 dp = new Vector2(Mathf.Clamp(aim.x + jit.x, -300, 300), Mathf.Clamp(aim.y + jit.y, -206, 194));
            dot.rectTransform.anchoredPosition = dp;
            bool inside = (dp - rc).magnitude < 54;
            if (!inside) outT += dt;
            ring.color = inside ? new Color(.45f, .95f, .55f) : new Color(1f, .45f, .45f);
            outBar.rectTransform.sizeDelta = new Vector2(400 * Mathf.Clamp01(outT / limit), 12);
            msg.text = Mathf.CeilToInt(dur - t).ToString();
            if (Game.auto && !shot && t > 1.5f) { shot = true; Game.I.Shot("mini_kafein"); }
            yield return null;
        }
        bool ok = outT < limit;
        msg.text = ok ? "Titremedin. Şimdilik." : "Elin titredi.";
        Sfx.Play(ok ? "dogru" : "hata", .5f);
        yield return new WaitForSecondsRealtime(Game.auto ? .3f : 1f);
        Destroy(bg);
        done(ok);
    }

    // ---------- v6 cay secimi: uc bardak. Resepsiyonistin balonundaki renk hangisi? ----------
    public IEnumerator TeaPick(Action<int> done)   // 0 acik, 1 tavsan kani, 2 katran, -1 vazgecti
    {
        var pr = Mini("ÇAY", "← → seç   E: al   Esc: vazgeç", new Color(.62f, .22f, .14f), new Vector2(620, 440), out var bg);
        var p = pr.transform;
        string[] spr = { "cay_acik", "cay_bardak", "cay_koyu" };
        var order = new List<int> { 0, 1, 2 };
        for (int i = 2; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); int tmp = order[i]; order[i] = order[j]; order[j] = tmp; }
        var frame = Blk(p, Yellow, new Vector2(0, 20), new Vector2(150, 210), Mid);
        var slots = new Image[3];
        var steams = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            slots[i] = Panel(p, new Color(.16f, .18f, .30f));
            Place(slots[i].gameObject, Mid, Mid, new Vector2((i - 1) * 175, 20), new Vector2(136, 196));
            Spr(slots[i].transform, spr[order[i]], new Vector2(0, -10), new Vector2(84, 126));
            steams[i] = Spr(slots[i].transform, "buhar_ince0", new Vector2(0, 72), new Vector2(36, 44));
        }
        int cur = 1, res = -1;
        Vector2 lastMouse = GameInput.MousePos();
        yield return Release();
        StartCoroutine(KeyDemo(p, new Vector2(0, -140), new[] { "←", "→", "E" }));
        float autoT = 0, teaT = 0;
        while (true)
        {
            teaT += Time.unscaledDeltaTime;
            if (Game.auto)
            {
                autoT += Time.unscaledDeltaTime;
                int want = order.IndexOf(autoFail ? 2 : 1);
                if (autoT > .5f && cur != want) { cur = want; autoT = .35f; }
                if (autoT > .9f) { res = order[cur]; break; }
            }
            else
            {
                if (QuitKey()) break;
                if (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A)) { cur = (cur + 2) % 3; Sfx.Play("sec", .3f); }
                if (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D)) { cur = (cur + 1) % 3; Sfx.Play("sec", .3f); }
                bool click = GameInput.MouseDown(0), moved = PointerMoved(ref lastMouse);
                for (int i = 0; i < 3; i++)
                    if ((moved || click) && Over(slots[i].rectTransform)) { if (cur != i) Sfx.Play("sec", .2f); cur = i; if (click) { res = order[i]; break; } }
                if (res >= 0) break;
                if (TapKey()) { res = order[cur]; break; }
            }
            frame.rectTransform.anchoredPosition = new Vector2((cur - 1) * 175, 20);
            frame.transform.localScale = Vector3.one * (1f + .025f * Mathf.Sin(teaT * 6f));
            for (int i = 0; i < 3; i++)
            {
                slots[i].transform.localScale = Vector3.one * (i == cur ? 1.05f : 1f);
                steams[i].sprite = Art.S((int)(teaT * 2.4f + i) % 2 == 0 ? "buhar_ince0" : "buhar_ince1");
                steams[i].color = new Color(1, 1, 1, i == cur ? .85f : .45f);
            }
            yield return null;
        }
        if (Game.auto) { frame.rectTransform.anchoredPosition = new Vector2((cur - 1) * 175, 20); Game.I.Shot("mini_cay"); }
        if (res >= 0) { Sfx.Play("cay", .5f); UiBurst(p, new Vector2((cur - 1) * 175, 30), Yellow, 8, "ui_yildiz", 150f, 15f); yield return new WaitForSecondsRealtime(Game.auto ? .15f : .35f); }
        Destroy(bg);
        done(res);
    }

    // ---------- v6 mikrodalga: tabagi cevir, dort dolmayi ilik yap ----------
    // Ust taraftaki isik isitir. Kucuk dolma cabuk, buyuk yavas isinir; isiktan cikan yavasca sogur.
    // Hepsi yesil bantta (ilik) bir an durunca biter. Biri 85'i gecerse patlar: deneme biter.
    static readonly float[] DolK = { 1.6f, 1.15f, .8f, .55f };
    static readonly float[] DolS = { 34, 44, 54, 66 };
    public IEnumerator Microwave(Action<int> done)   // 1 ilik, 0 patladi, -1 vazgecti
    {
        var pr = Mini("DOLMA · ILIK", "← → tabağı çevir   Esc: vazgeç", new Color(.45f, .48f, .58f), new Vector2(780, 600), out var bg);
        var p = pr.transform;
        Vector2 C = new Vector2(-140, 6);
        Blk(p, new Color(.62f, .66f, .74f), C, new Vector2(400, 404), Mid);
        Blk(p, new Color(.10f, .12f, .19f), C, new Vector2(380, 384), Mid);
        var plate = Spr(p, "ui_tabak", C, new Vector2(300, 300));
        // isik: ustte turuncu dilim (radyal dolgu), tabagin ustune biner: isitan bolge belli olsun
        var glow = Make("Isik", p).AddComponent<Image>();
        glow.sprite = Art.S("ui_tabak"); glow.type = Image.Type.Filled; glow.fillMethod = Image.FillMethod.Radial360;
        glow.fillOrigin = (int)Image.Origin360.Top; glow.fillClockwise = true; glow.fillAmount = 76f / 360f; glow.raycastTarget = false;
        Place(glow.gameObject, Mid, Mid, C, new Vector2(370, 370));
        glow.rectTransform.localRotation = Quaternion.Euler(0, 0, 38);
        Blk(p, new Color(1f, .62f, .2f), C + new Vector2(0, 182), new Vector2(90, 14), Mid);
        var dol = new Image[4]; var ring = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90 * Mathf.Deg2Rad;
            Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 92;
            ring[i] = Spr(plate.transform, "ui_halka", at, new Vector2(DolS[i] + 16, DolS[i] + 16));
            dol[i] = Spr(plate.transform, "ui_dolma", at, new Vector2(DolS[i], DolS[i]));
        }
        // termometreler: her dolmaya bir cubuk, yesil bant ilik
        const float BH = 300, BY = -150, TMax = 90;
        var bars = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            float x = 140 + i * 62;
            Blk(p, new Color(.08f, .09f, .15f), new Vector2(x, BY), new Vector2(30, BH), new Vector2(.5f, 0));
            Blk(p, new Color(.23f, .70f, .45f, .45f), new Vector2(x, BY + BH * 45 / TMax), new Vector2(40, BH * 20 / TMax), new Vector2(.5f, 0));
            bars[i] = Blk(p, Color.white, new Vector2(x, BY), new Vector2(22, 0), new Vector2(.5f, 0));
            Spr(p, "ui_dolma", new Vector2(x, BY - 26), new Vector2(DolS[i] * .55f, DolS[i] * .55f));
        }
        Blk(p, new Color(1, .3f, .25f, .7f), new Vector2(232, BY + BH * 85 / TMax), new Vector2(250, 3), Mid);   // patlama cizgisi
        var msg = Lbl(p, "", 34, Yellow, new Vector2(-140, 230), new Vector2(380, 44), TextAnchor.MiddleCenter, true);
        float[] T = { 6, 6, 6, 6 };
        float rot = 45, okT = 0, autoHold = 0, hum = 0;
        int res = 0, tgt = 0;
        int[] seq = { 3, 2, 1, 0 };
        float[] stop = { 52, 56, 58, 60 };
        bool quit = false, shot = false;
        yield return Release();
        StartCoroutine(KeyDemo(p, C + new Vector2(0, -232), new[] { "←", "→" }));
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            if (!Game.auto && QuitKey()) { quit = true; break; }
            float turn = 0;
            if (Game.auto)
            {
                // test: buyukten kucuge sirayla isiga getir; autoFail: kucugu isikta birak (patlar)
                if (autoFail) { float want = 90 - 0 * 90; turn = Mathf.Clamp(Mathf.DeltaAngle(rot, want) / 8f, -1, 1); }
                else
                {
                    int j = tgt < 4 ? seq[tgt] : seq[3];
                    float want = tgt < 4 ? 90 - j * 90 : 90 - j * 90 + 45;
                    float err = Mathf.DeltaAngle(rot, want);
                    turn = Mathf.Abs(err) < 2 ? 0 : Mathf.Clamp(err / 8f, -1, 1);
                    if (tgt < 4 && T[j] >= stop[j]) tgt++;
                }
            }
            else turn = (GameInput.KeyHeld(KeyCode.LeftArrow) || GameInput.KeyHeld(KeyCode.A) ? 1 : 0) - (GameInput.KeyHeld(KeyCode.RightArrow) || GameInput.KeyHeld(KeyCode.D) ? 1 : 0);
            rot += turn * 150 * dt;
            plate.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
            glow.color = new Color(1f, .62f, .2f, .30f + .08f * Mathf.Sin(Time.unscaledTime * 6));
            hum -= dt; if (hum <= 0) { hum = .5f; Sfx.Play("mikrodalga", .12f); }
            bool allOk = true;
            for (int i = 0; i < 4; i++)
            {
                float w = Mathf.Clamp01(1 - Mathf.Abs(Mathf.DeltaAngle(rot + i * 90, 90)) / 38f);
                T[i] = Mathf.Max(6, T[i] + (w * DolK[i] * 30 - 1.2f) * dt);
                Color c = T[i] < 45 ? Color.Lerp(new Color(.55f, .75f, 1f), new Color(.85f, .92f, 1f), T[i] / 45) : T[i] <= 65 ? UI.Green : Color.Lerp(new Color(1f, .62f, .25f), Red, (T[i] - 65) / 20);
                ring[i].color = c;
                dol[i].color = T[i] < 45 ? new Color(.75f, .85f, 1f) : T[i] <= 65 ? Color.white : new Color(1f, .7f, .6f);
                bars[i].color = c;
                bars[i].rectTransform.sizeDelta = new Vector2(22, BH * Mathf.Min(T[i], TMax) / TMax);
                if (T[i] < 45 || T[i] > 65) allOk = false;
                if (T[i] >= 85) { res = -2; tgt = i; }
            }
            if (Game.auto && !shot && T[3] > 30) { shot = true; Game.I.Shot("mini_dolma"); }
            if (res == -2)
            {
                res = 0;
                dol[tgt].sprite = Art.S("toz"); dol[tgt].color = new Color(.35f, .6f, .3f);
                StartCoroutine(Pop(dol[tgt].transform));
                UiBurst(p, C, new Color(.38f, .72f, .35f), 14, "ui_yildiz", 230f, 18f);
                UiShake(pr, 12f, .3f);
                msg.text = "PAT!";
                Sfx.Play("patlama", .55f); View.I.Shake(.06f, .3f);
                Debug.Log($"OFIS dolma patladi: {tgt} T=[{T[0]:0},{T[1]:0},{T[2]:0},{T[3]:0}]");
                yield return new WaitForSecondsRealtime(Game.auto ? .4f : 1.4f);
                break;
            }
            okT = allOk ? okT + dt : 0;
            if (okT > .8f)
            {
                res = 1;
                msg.text = "Ilık!";
                UiBurst(p, C, Green, 12, "ui_yildiz", 200f, 18f);
                UiRipple(p, C, Green, 60, 320, .42f);
                Sfx.Play("ding", .6f);
                Debug.Log($"OFIS dolma ilik: T=[{T[0]:0},{T[1]:0},{T[2]:0},{T[3]:0}]");
                yield return new WaitForSecondsRealtime(Game.auto ? .4f : 1.2f);
                break;
            }
            yield return null;
        }
        if (quit) res = -1;
        Destroy(bg);
        done(res);
    }
}
