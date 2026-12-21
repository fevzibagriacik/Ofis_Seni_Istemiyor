using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Otomatik test (-shots): prolog ve Gun 1'i kendi oynar, ekran goruntusu alir.

public partial class Game
{
    // ---------- otomatik test: -shots -shotdir <klasor> ----------
    public void Shot(string n)
    {
        if (string.IsNullOrEmpty(shotDir)) return;
        Directory.CreateDirectory(shotDir);
        View.I.Shot(Path.Combine(shotDir, $"{++shotN:00}_{n}.png"));
        Debug.Log("OFIS shot " + n);
    }

    IEnumerator Wait(float t) { yield return new WaitForSecondsRealtime(t); }

    // Gorev 020: Kariyer Portali "IK Inceliyor" etabi. Once alana girmeden baslamadigini, sonra olumde sifirlandigini,
    // alan disina itilince +3 sn ceza ve duraklamayi dogrular; ardindan bot sol rafta zarflardan zıplayarak kacip sureyi bitirir.
    IEnumerator IkReviewTest()
    {
        var p = Player.I;
        var rv = HrReview.I;
        var aile = level.root.GetComponentInChildren<Aile>();
        Gate g4 = null;
        foreach (var gt in level.root.GetComponentsInChildren<Gate>()) if (Mathf.Abs(gt.transform.position.x - 70) < .5f) g4 = gt;
        Mover z2 = null;
        foreach (var m in level.root.GetComponentsInChildren<Mover>()) if (Mathf.Abs(m.a.x - 58) < .1f) z2 = m;
        if (rv == null) { Debug.Log("OFIS test ik: HrReview yok!"); yield break; }
        // 0) CV'yi gercekten yukle (ped uzerinde dur, sagdan gelen ret zarflarindan zipla): CV kapisi acilsin, kontrol noktasi gecerli olsun
        var cv = level.root.GetComponentInChildren<UploadPad>();
        float tc = Time.time; int cvJ = 0, cvD = deaths;
        p.Teleport(new Vector2(49.8f, 4.05f)); yield return Wait(.3f);
        while (cv && !cv.Done && Time.time - tc < 45f)
        {
            if (Game.I.locked > 0 || p.dead) { Player.autoH = 0; yield return null; continue; }
            Vector2 pp = p.rb.position;
            bool jump = false;
            foreach (var f in level.root.GetComponentsInChildren<Flyer>())
            {
                float dx = f.transform.position.x - pp.x;
                if (dx > -.2f && dx < 1.6f && f.transform.position.y < pp.y + .9f) jump = true;
            }
            if (jump && p.grounded) { p.AutoJump(); cvJ++; }
            Player.autoH = p.grounded && Mathf.Abs(49.8f - pp.x) > .3f ? Mathf.Sign(49.8f - pp.x) : 0;
            yield return null;
        }
        Player.autoH = 0;
        yield return Wait(.6f);
        Debug.Log($"OFIS test cv yukleme: tamam={(cv && cv.Done)} sure={Time.time - tc:0.0} sn ziplama={cvJ} olum={deaths - cvD} hedef={CurrentGoal()}");
        ammo = 0;
        int d0 = deaths;

        // 1) alanin solunda (x 53.2) bekle: sayim baslamamali, anne saldirmamali
        p.Teleport(new Vector2(53.2f, 4.05f)); yield return Wait(.8f);
        Debug.Log($"OFIS test ik giris oncesi: basladi={rv.started} (False olmali) anne_aktif={(aile && aile.when != null && aile.when())}");

        // 2) alana yuru: sayim baslasin
        Player.autoH = 1;
        for (float k = 0; k < 2f && !rv.started; k += Time.deltaTime) yield return null;
        Player.autoH = 0;
        Debug.Log($"OFIS test ik basladi: basladi={rv.started} kalan={rv.left:0.0} hedef={CurrentGoal()} kapi={(g4 ? g4.GetComponent<WorldLabel>().text.text : "-")}");

        // 3) olum: sayim 15'e doner ve alana tekrar girilene kadar beklemede kalir
        yield return Wait(1.2f);
        float lk = rv.left;
        Kill("Test: İK sayacı sıfırlama", "Test");
        yield return Wait(.3f); yield return WaitUnlocked(10); yield return Wait(.3f);
        Debug.Log($"OFIS test ik olum sifirlama: once={lk:0.0} sonra={rv.left:0.0} (15 olmali) basladi={rv.started} (False olmali) zarf={CountIkFlyers()}");

        // 4) hayatta kalma botu: checkpoint'ten yuru, sol rafa cik, zarflar yaklasinca zipla
        float t0 = Time.time, startedAt = -1; bool shot = false, penaltyDone = false; int jumps = 0, duaN = 0;
        const float shelfX = 58.3f;
        while (!rv.done && Time.time - t0 < 70f)
        {
            if (Game.I.locked > 0 || p.dead || UI.PauseBlock) { Player.autoH = 0; yield return null; continue; }
            if (rv.started && startedAt < 0) startedAt = Time.time;
            Vector2 pp = p.rb.position;
            if (!shot && startedAt > 0 && Time.time - startedAt > 1.6f)
            {
                shot = true; Shot("portal_ik_inceleme");
                if (aile) { Vector2 cc = View.I.cam.transform.position; Vector2 ap = aile.transform.position; Debug.Log($"OFIS test aile ekranda: {Mathf.Abs(ap.x - cc.x) <= View.HalfW && Mathf.Abs(ap.y - cc.y) <= View.HalfH} anne_aktif={aile.when()}"); }
            }
            // ceza testi: ~5 sn sonra alanin disina isinla, +3 sn eklenmeli ve sayim durmali
            if (!penaltyDone && startedAt > 0 && Time.time - startedAt > 5f && !rv.outside)
            {
                penaltyDone = true;
                float before = rv.left;
                Player.autoH = 0;   // yon tusu birakilmazsa karakter isinlandiktan sonra yurumeye devam eder
                p.Teleport(new Vector2(52.6f, 4.05f)); yield return Wait(.4f);
                float after = rv.left; yield return Wait(1.0f);
                Debug.Log($"OFIS test ik alan disi: once={before:0.0} sonra={after:0.0} (+3, en fazla 15) 1sn_sonra={rv.left:0.0} (ayni kalmali) disarida={rv.outside} ceza={rv.penalties}");
                continue;
            }
            foreach (var pk in level.root.GetComponentsInChildren<Pickup>()) if (pk.name == "dua" && pk.GetInstanceID() != lastDua) { lastDua = pk.GetInstanceID(); duaN++; }
            bool ground = p.grounded && pp.y < 4.5f, shelf = p.grounded && Mathf.Abs(pp.y - 5f) < .2f && pp.x > 56.8f && pp.x < 60.2f;
            // yaklasan IK zarfi: yuksekse raftayken, alcaksa yerdeyken zipla
            foreach (var f in level.root.GetComponentsInChildren<Flyer>())
            {
                if (f.name != "IK_Zarf") continue;
                float dx = f.transform.position.x - pp.x, fy = f.transform.position.y;
                bool high = fy > 5f;
                if (dx > -.2f && dx < 1.7f && p.grounded && ((high && shelf) || (!high && ground))) { p.AutoJump(); jumps++; break; }
            }
            if (!p.grounded) { float dx = shelfX - pp.x; Player.autoH = Mathf.Abs(dx) > .25f ? Mathf.Sign(dx) : 0; }
            else if (shelf) Player.autoH = Mathf.Abs(shelfX - pp.x) > .3f ? Mathf.Sign(shelfX - pp.x) : 0;
            else if (pp.x < 56.3f) Player.autoH = 1;
            else if (pp.x > 61.5f) Player.autoH = -1;
            else { p.AutoJump(); Player.autoH = Mathf.Sign(shelfX - pp.x); }
            yield return null;
        }
        Player.autoH = 0;
        yield return Wait(1.0f);
        Debug.Log($"OFIS test ik bitti: tamam={rv.done} sure={Time.time - t0:0.0} sn kapi_acik={(g4 == null || !g4.gameObject.activeSelf)} z2_aktif={(z2 && z2.gameObject.activeSelf)} zarf_kalan={CountIkFlyers()} ucan_zarf={rv.flyersSpawned} ceza={rv.penalties} olum={deaths - d0 - 1} ziplama={jumps} dua={duaN} anne_aktif={(aile && aile.when())} hedef={CurrentGoal()}");
        Shot("portal_kapi_acik");
    }
    int lastDua;
    int CountIkFlyers() { int n = 0; foreach (var f in level.root.GetComponentsInChildren<Flyer>()) if (f.name == "IK_Zarf") n++; return n; }

    // Gorev 019: gercek ziplama botu. Istenirse once kalkis noktasina yuru, hedef rafa dogru zipla,
    // havada hedefe yonel (sanal yon tusu), indikten sonra hedef x'e yuru.
    IEnumerator BotStep(Vector2 to, string tag, float launchX = float.NaN)
    {
        var p = Player.I;
        if (!float.IsNaN(launchX))
            for (float k = 0; k < 2f && Mathf.Abs(launchX - p.rb.position.x) > .15f; k += Time.deltaTime)
            {
                Player.autoH = Mathf.Sign(launchX - p.rb.position.x);
                yield return null;
            }
        p.AutoJump();
        for (float k = 0; k < 1.4f; k += Time.deltaTime)
        {
            float dx = to.x - p.rb.position.x;
            Player.autoH = Mathf.Abs(dx) > .25f ? Mathf.Sign(dx) : 0;
            if (k > .2f && p.grounded) break;
            yield return null;
        }
        for (float k = 0; k < 1.5f && p.grounded && Mathf.Abs(to.x - p.rb.position.x) > .2f; k += Time.deltaTime)
        {
            Player.autoH = Mathf.Sign(to.x - p.rb.position.x);
            yield return null;
        }
        Player.autoH = 0; yield return Wait(.25f);
        Debug.Log($"OFIS test {tag}: pos={p.rb.position} yerde={p.grounded}");
    }

    static Transform FindDeep(Transform t, string n)
    {
        foreach (Transform c in t) { if (c.name == n) return c; var r = FindDeep(c, n); if (r) return r; }
        return null;
    }

    IEnumerator WaitUnlocked(float max)
    {
        float t = 0;
        yield return null;
        while (locked > 0 && t < max) { t += Time.unscaledDeltaTime; yield return null; }
    }

    // Test: bir nesnenin E etkilesimini calistir, bitmesini bekle.
    IEnumerator Use(string objName, Vector2 stand)
    {
        Player.I.Teleport(stand);
        yield return Wait(.3f);
        Interact it = null;
        foreach (var x in level.root.GetComponentsInChildren<Interact>()) if (x.gameObject.name == objName) it = x;
        if (it == null) { Debug.Log("OFIS test: nesne yok " + objName); yield break; }
        it.Run();
        yield return WaitUnlocked(25);
    }

    // Test: asansorle bir tur. Cikis boyunca oyuncu yerde mi, kabine gore pixel kaymasi, durunca sicrama.
    IEnumerator ElevatorTest(bool legacy)
    {
        var el = level.root.GetComponentInChildren<Elevator>();
        if (!el) { Debug.Log("OFIS test asansor: yok"); yield break; }
        float w = 0;
        while (el.Busy && w < 20) { w += Time.unscaledDeltaTime; yield return null; }
        Player.legacyPlatform = legacy;
        Player.I.Teleport(new Vector2(57.5f, 2.05f));
        w = 0;
        while (el.Dir != 1 && w < 4) { w += Time.unscaledDeltaTime; yield return null; }
        int frames = 0, air = 0, jit = 0;
        float last = float.NaN; w = 0;
        while (el.Dir == 1 && w < 12)
        {
            w += Time.unscaledDeltaTime;
            yield return null;
            frames++;
            if (!Player.I.grounded) air++;
            float rel = Player.I.Vis.position.y - el.Cabin.position.y;
            if (!float.IsNaN(last) && Mathf.Abs(rel - last) > .001f) jit++;
            last = rel;
        }
        float rest = Player.I.rb.position.y - el.transform.position.y, hop = 0;
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
        {
            hop = Mathf.Max(hop, Player.I.rb.position.y - el.transform.position.y - rest);
            yield return null;
        }
        Debug.Log($"OFIS test asansor {(legacy ? "eski" : "yeni")}: kare={frames} havada={air} goreli_titreme={jit} durunca_sicrama={hop:0.000}");
        w = 0;
        while (el.Busy && w < 20) { w += Time.unscaledDeltaTime; yield return null; }
        Player.legacyPlatform = false;
    }

    IEnumerator Shots()
    {
        var title = StartCoroutine(UI.I.Title());
        yield return title;

        yield return Enter(Levels.Oda(), "Laptopa git, E'ye bas.", "muzik_oda");
        StartCoroutine(Lock(UI.I.Talk("Anlatıcı|Bu Deniz. Son sınıf. Eksik tek şey: staj.")));
        yield return Wait(.9f); Shot("oda_diyalog");
        yield return Wait(1f);

        yield return Enter(Levels.Portal(), "Şifre parçalarını topla (0/4)", "muzik_portal");
        // sifre parcalari: uzerlerine isinla, toplanmalari gerekir
        foreach (var v in new[] { new Vector2(9.5f, 5.1f), new Vector2(14.5f, 7.4f), new Vector2(19.5f, 5.1f), new Vector2(24.5f, 6.1f) })
        {
            Player.I.Teleport(v); yield return Wait(.25f);
        }
        Shot("portal_sifre");
        Player.I.Teleport(new Vector2(33f, 4.1f));
        yield return Wait(1.2f); Shot("portal_captcha");
        // kutuyu kovala: zarfin sagina gec, mazeretle sersemlet, yakala
        Player.I.Teleport(new Vector2(38.4f, 4.05f));
        yield return Wait(.15f);
        Player.I.Throw();
        yield return Wait(.25f);
        Player.autoH = 1; yield return Wait(1.2f); Player.autoH = 0;
        Debug.Log($"OFIS test captcha: pos={Player.I.rb.position} ret={deaths} kapali_kapi={level.root.GetComponentsInChildren<Gate>().Length}");
        Shot("portal_captcha2");
        Player.I.Teleport(new Vector2(49.8f, 4.1f));
        yield return Wait(2.5f); Shot("portal_yukleme");
        var cvPad = level.root.GetComponentInChildren<UploadPad>();
        float cv0 = cvPad ? cvPad.Progress : -1;
        Kill("Test: CV sıfırlama", "Test");
        yield return Wait(.3f); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test cv sifirlama: once={cv0:0.00} sonra={(cvPad ? cvPad.Progress : -1):0.00} (0'a yakin olmali)");
        // gorev 020: IK inceleme (15 sn hayatta kalma). Sure hizlandirilmaz; bot gercek ziplama ve yon tusuyla hayatta kalir.
        yield return IkReviewTest();
        yield return WaitUnlocked(12);
        StartCoroutine(Lock(UI.I.Talk("Portal|Hoş geldin! Önce güçlü bir şifre. Parçaları topla.")));
        yield return Wait(1.4f); Shot("portal_diyalog");
        yield return Wait(1f);
        Player.I.Teleport(new Vector2(81, 4.1f));
        foreach (var it in level.root.GetComponentsInChildren<Interact>()) if (it.prompt == "Başvuruyu gönder") it.Run();
        yield return Wait(2.2f); Shot("portal_gonder");
        yield return Wait(3f);

        CountAtas();
        Unload();
        bool ok = false;
        var c = StartCoroutine(UI.I.Contract(r => ok = r));
        yield return Wait(.5f); Shot("sozlesme");
        yield return c;
        Debug.Log("OFIS test sozlesme: kabul=" + ok);

        koli = true;
        yield return Enter(Levels.Gun1(), "3. kattaki Ekip Lideri'nden imza al.", "muzik_lobi");
        AddNeed("koli", () => "Elindeki koliden kurtul.", () => !koli);
        StartCoroutine(MomNag());
        StartCoroutine(Lock(UI.I.Talk("Kıdemli|Üç yıl. Bir tavsiye ister misin?")));
        yield return Wait(1.5f); Shot("gun1_kidemli");
        yield return WaitUnlocked(5);
        Debug.Log("OFIS test hedef basta: " + CurrentGoal());
        // v6: koli: yavas yurur
        Player.I.Teleport(new Vector2(4.5f, 2.05f)); yield return Wait(.3f);
        float kx0 = Player.I.rb.position.x;
        Player.autoH = 1; yield return Wait(.5f); Player.autoH = 0;
        float koliDx = Player.I.rb.position.x - kx0;
        yield return Use("pano", new Vector2(4.2f, 2.05f));
        yield return Use("kidemli_otur", new Vector2(8.4f, 2.05f));
        // v6: kagit top: once 1 basket + birak (ilerleme kalir), sonra kalan 2 basket: koli biter
        UI.autoFail = true;
        yield return Use("cop_kutusu", new Vector2(3.1f, 2.05f));
        UI.autoFail = false;
        Debug.Log($"OFIS test kagit top yarim: koli={koli}");
        yield return Use("cop_kutusu", new Vector2(3.1f, 2.05f));
        Player.I.Teleport(new Vector2(4.5f, 2.05f)); yield return Wait(.3f);
        kx0 = Player.I.rb.position.x;
        Player.autoH = 1; yield return Wait(.5f); Player.autoH = 0;
        Debug.Log($"OFIS test kagit top: koli={koli} yurume koliyle={koliDx:0.00} kolisiz={Player.I.rb.position.x - kx0:0.00} hedef={CurrentGoal()}");
        // v6: merdiven: Kidemli ilk basamakta oturuyor -> binilmez, hedef engeli
        Player.I.Teleport(new Vector2(8.45f, 2.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.5f); Player.autoH = 0;
        yield return Wait(.6f); Shot("gun1_merdiven_dolu");
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test merdiven dolu: binildi={(Player.I.riding != null)} y={Player.I.rb.position.y:0.0} hedef={CurrentGoal()}");
        // v6: Sadik: dunyada it, dogru yerde birak; Kidemli yakalar, masasina doner
        var sad = level.root.GetComponentInChildren<Sadik>();
        Player.I.Teleport(new Vector2(sad.rb.position.x + .65f, 2.05f)); yield return Wait(.3f);
        Player.autoH = -1;
        float sw = 0; bool shotS = false;
        while (sw < 6 && !sad.home)
        {
            sw += Time.unscaledDeltaTime;
            float glide = sad.vx * sad.vx / (2 * sad.decel);
            if (Player.autoH != 0 && sad.rb.position.x - glide - 9.35f <= .05f) Player.autoH = 0;
            if (!shotS && sw > .5f) { shotS = true; Shot("gun1_sadik_it"); }
            yield return null;
        }
        Player.autoH = 0;
        yield return Wait(.3f); yield return WaitUnlocked(15);
        Debug.Log($"OFIS test sadik: eve={sadikHome} kupon={kupon} sandalye_x={sad.transform.position.x:0.0} hedef={CurrentGoal()}");
        yield return Wait(.3f); Shot("gun1_sadik_masada");
        Player.I.Teleport(new Vector2(8.45f, 2.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.4f); Player.autoH = 0;
        yield return Wait(3f);
        Debug.Log($"OFIS test merdiven acik: y={Player.I.rb.position.y:0.0} (9 ust kat)");
        // v6: cay: yanlis cay (katran) -> resepsiyon reddeder
        UI.autoFail = true;
        yield return Use("cay_ocagi", new Vector2(24.2f, 9.05f));
        UI.autoFail = false;
        Debug.Log($"OFIS test cay secim: cay={cay} tur={cayKind}");
        yield return Use("zil", new Vector2(14.0f, 2.05f));
        Debug.Log($"OFIS test yanlis cay: kart={kart} cay={cay}");
        // tavsan kani: ust kattan dus (sert inis dokar), ziplarsan da dokulur -> elden gider
        yield return Use("cay_ocagi", new Vector2(24.2f, 9.05f));
        Player.I.Teleport(new Vector2(17.9f, 9.05f)); yield return Wait(.2f);
        Player.autoH = -1; yield return Wait(.35f); Player.autoH = 0;
        yield return Wait(1.0f);
        float lv1 = cayLevel;
        Player.I.AutoJump(); yield return Wait(.8f);
        Player.I.AutoJump(); yield return Wait(.8f);
        Debug.Log($"OFIS test cay dokme: dusunce={lv1:0.00} iki ziplama sonra cay={cay} seviye={cayLevel:0.00}");
        // tekrar: bu kez dikkatli (tek dusus) -> resepsiyona tasi -> kart
        yield return Use("cay_ocagi", new Vector2(24.2f, 9.05f));
        Player.I.Teleport(new Vector2(17.9f, 9.05f)); yield return Wait(.2f);
        Player.autoH = -1; yield return Wait(.35f); Player.autoH = 0;
        yield return Wait(.25f); Shot("gun1_cay_tasima");
        yield return Wait(.8f);
        Player.I.Teleport(new Vector2(14.0f, 2.05f)); yield return Wait(.2f);
        Debug.Log($"OFIS test cay tasindi: seviye={cayLevel:0.00} sicak={cayHeat:0.00}");
        yield return Use("zil", new Vector2(14.0f, 2.05f));
        Debug.Log($"OFIS test cay->kart: kart={kart} cay={cay}");
        kart = false;   // zil oyununu da sina
        // resepsiyon: once bilerek kaybet (guvenlik -> toplanti daveti), sonra kazan (ziyaretci karti)
        UI.autoFail = true;
        yield return Use("zil", new Vector2(14.0f, 2.05f));
        UI.autoFail = false;
        int inv0 = invites; float w = 0;
        while (invites == inv0 && w < 8) { w += Time.unscaledDeltaTime; yield return null; }
        yield return WaitUnlocked(20);
        yield return null;   // Destroy kare sonunda isler
        int guv = 0;
        foreach (var dv in level.root.GetComponentsInChildren<Davet>()) if (dv.life > 0) guv++;
        Debug.Log($"OFIS test guvenlik->toplanti: davet={invites} ret={deaths} guvenlik_kaldi={guv} tanima={Mathf.Max(0, Davet.graceUntil - Time.time):0.0}sn");
        yield return Wait(.5f);
        yield return Use("zil", new Vector2(14.0f, 2.05f));
        Debug.Log("OFIS test kart: " + kart);
        yield return Use("turnike", new Vector2(19.3f, 2.05f));
        Player.I.Teleport(new Vector2(19.0f, 2.05f)); yield return Wait(.3f);
        Player.autoH = 1; yield return Wait(1f); Player.autoH = 0;
        Debug.Log($"OFIS test turnike gecis: x={Player.I.rb.position.x:0.0} (>21 gecti)");
        Shot("gun1_turnike");
        // v8: mutfak kapisinda "Bir dakikan var mı?": atlanmaz, mazeretle gider
        yield return WaitUnlocked(10);
        Ambusher ambK = null;
        foreach (var a in level.root.GetComponentsInChildren<Ambusher>()) if (a.minX < 25) ambK = a;
        Debug.Log($"OFIS test pusucu: durum={(ambK ? ambK.state : -1)} (1 = cikti) x={Player.I.rb.position.x:0.0}");
        Player.I.Teleport(new Vector2(21.2f, 2.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.05f); Player.autoH = 0;
        ammo = Mathf.Max(ammo, 1);
        Player.I.Throw(); yield return Wait(1.2f);
        Debug.Log($"OFIS test pusucu mazeret: durum={(ambK ? ambK.state : -1)} (2 = gitti)");
        // v5: durdurma menusu: zaman durur, karakter yurumez, ses ayari degisir (test sonunda eski haline)
        {
            int m0 = Sfx.musicStep, e0 = Sfx.sfxStep;
            Vector2 pp0 = Player.I.rb.position;
            UI.I.SetPause(true);
            Player.autoH = 1;
            yield return Wait(.6f); Shot("durdur");
            float pdx = Player.I.rb.position.x - pp0.x;
            UI.I.PauseAdjust(1, -3); UI.I.PauseAdjust(2, -1);
            Debug.Log($"OFIS test durdur: timeScale={Time.timeScale} dx={pdx:0.00} muzik {m0}->{Sfx.musicStep} efekt {e0}->{Sfx.sfxStep}");
            Sfx.SetVolumes(m0, e0);
            UI.I.SetPause(false);
            Player.autoH = 0;
            yield return Wait(.2f);
            Debug.Log($"OFIS test durdur kapandi: timeScale={Time.timeScale}");
            // gorev 019: "Son kontrol noktasi" ve "Bolumu bastan basla" (cift onay)
            Vector2 cpS = checkpoint;
            Player.I.Teleport(pp0 + new Vector2(3, 0)); yield return Wait(.2f);
            UI.I.SetPause(true); yield return Wait(.2f);
            UI.I.PauseRun(4); yield return Wait(.3f);
            Debug.Log($"OFIS test durdur kontrol noktasi: pos={Player.I.rb.position} hedef={cpS} acik={UI.paused}");
            UI.I.SetPause(true); yield return Wait(.2f);
            UI.I.PauseRun(5); yield return Wait(.3f); Shot("durdur_bolum_onay");
            bool stillPaused = UI.paused;
            UI.I.PauseRun(5); yield return Wait(.3f);
            Debug.Log($"OFIS test durdur bolum basi: ilk_basista_durdu={stillPaused} pos={Player.I.rb.position} spawn={level.spawn} kontrol={checkpoint}");
            checkpoint = cpS;
            Player.I.Teleport(pp0); yield return Wait(.3f);
        }
        // otomat: once bilerek kaybet (devrilir), sonra kazan (cikolata) -> Kidemli +2 mazeret
        UI.autoFail = true;
        int d0 = deaths;
        yield return Use("otomat", new Vector2(16.7f, 2.05f));
        UI.autoFail = false;
        yield return Wait(.6f); Shot("gun1_otomat_devrildi");
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test otomat devrildi: ret {d0}->{deaths}");
        yield return Use("otomat", new Vector2(16.7f, 2.05f));
        Player.I.Teleport(new Vector2(16.3f, 2.05f)); yield return Wait(.3f);
        Debug.Log("OFIS test cikolata: " + cikolata);
        Shot("gun1_otomat");
        ammo = 1;
        yield return Use("kidemli_otur", new Vector2(6.9f, 2.05f));
        Debug.Log($"OFIS test kidemli cikolata: mazeret 1->{ammo} cikolata={cikolata}");
        // fotokopi: kagit kopya
        yield return Use("fotokopi", new Vector2(19.8f, 9.05f));
        yield return Wait(.8f); Shot("gun1_kopya");
        Debug.Log("OFIS test kopya: " + Kopya.all.Count);
        yield return Use("bakimda", new Vector2(40.4f, 9.05f));
        Debug.Log("OFIS test hedef bakimda: " + CurrentGoal());
        Debug.Log($"OFIS test bakimda: merdiven_bileseni={level.root.GetComponentsInChildren<Escalator>().Length} (1 olmali)");
        // bundan sonra davetler karismasin
        foreach (var dv in level.root.GetComponentsInChildren<Davet>()) dv.Stun(90, "Test");
        // v5: asansor titremesi: eski mantik ve yeni mantik ayni yolculukta olculur
        yield return ElevatorTest(true);
        yield return ElevatorTest(false);
        // v5: kahve 1 + kuponla 2. kahve (olum yok)
        int kd = deaths;
        yield return Use("kahve", new Vector2(22.3f, 9.05f));
        yield return Use("kahve", new Vector2(22.3f, 9.05f));
        Debug.Log($"OFIS test kahve kupon: kahve={kahve} kupon={kupon} olum={deaths - kd}");
        // v8: zorunlu akis: Muhasebe ac (dolma ister), sebil bardak ister
        yield return Use("dedikodu0", new Vector2(29.4f, 2.05f));
        Debug.Log($"OFIS test muhasebe ac: hedef={CurrentGoal()} buyutec={buyutec}");
        yield return Use("su_sebili", new Vector2(28.4f, 2.05f));
        Debug.Log($"OFIS test sebil bardaksiz: su={su} hedef={CurrentGoal()}");
        // v6: mikrodalga tabagi (once patlat, sonra ilik)
        UI.autoFail = true;
        yield return Use("mikrodalga", new Vector2(33.4f, 2.05f));
        UI.autoFail = false;
        int ma = ammo;
        yield return Use("mikrodalga", new Vector2(33.4f, 2.05f));
        Debug.Log($"OFIS test dolma: bitti={dolmaDone} mazeret {ma}->{ammo}");
        foreach (var dv in level.root.GetComponentsInChildren<Davet>()) dv.Stun(90, "Test");
        // mutfak: dolma -> Muhasebe (buyutec + bardak) -> sebil -> bitki -> sarmasik
        Player.I.Teleport(new Vector2(29.3f, 2.05f)); yield return Wait(.6f); Shot("gun1_mutfak");
        int am = ammo;
        yield return Use("dedikodu0", new Vector2(29.4f, 2.05f));
        Debug.Log($"OFIS test sohbet: mazeret {am}->{ammo} tok={muhFed} yarim={dolmaYarim} buyutec={buyutec} bardak={bardak}");
        yield return Use("su_sebili", new Vector2(28.4f, 2.05f));
        Debug.Log("OFIS test su (bardakla): " + su);
        // v8: buyutec: sebil etiketini oku
        Etiket et12 = null;
        foreach (var e in Etiket.all) if (e && e.id == "et_0012") et12 = e;
        if (et12)
        {
            UI.lensAuto = et12.Point; yield return Wait(1.0f); Shot("gun1_buyutec");
            UI.lensAuto = null; yield return Wait(.2f);
        }
        Debug.Log($"OFIS test buyutec: etiket_bulundu={(et12 != null)} okundu={clues.Contains("et_0012")} toplam={clues.Count}");
        // gorev 017: atasla kilitli dolap (mutfak): personel karti yerine +1 Mini Oyun Jokeri
        atasCep = 2; int jk = joker;
        yield return Use("dolap", new Vector2(37.0f, 2.05f));
        Debug.Log($"OFIS test dolap: atas={atasCep} joker {jk}->{joker} (1 artmali)");
        yield return Use("dolap", new Vector2(37.0f, 2.05f));
        Debug.Log($"OFIS test dolap tekrar: joker={joker} (artmamali)");
        UI.autoFail = true;   // yarim sulama: su biter, ilerleme kalmali
        yield return Use("bitki_kuru", new Vector2(50.4f, 2.05f));
        UI.autoFail = false;
        Debug.Log("OFIS test yarim sulama: su=" + su + " hedef=" + CurrentGoal());
        yield return Use("su_sebili", new Vector2(28.4f, 2.05f));
        yield return Use("bitki_kuru", new Vector2(50.4f, 2.05f));
        Player.I.Teleport(new Vector2(50.5f, 9.5f)); yield return Wait(.5f); Shot("gun1_sarmasik");
        // tirmanma: ilk yapraga koy, ziplayip ikinciye gec
        Player.I.Teleport(new Vector2(50.5f, 4.1f)); yield return Wait(.4f);
        Debug.Log($"OFIS test yaprak1: pos={Player.I.rb.position} grounded={Player.I.grounded}");
        Player.I.AutoJump(); yield return Wait(.12f); Player.autoH = 1; yield return Wait(.22f); Player.autoH = 0; yield return Wait(.6f);
        Debug.Log($"OFIS test yaprak2: pos={Player.I.rb.position} grounded={Player.I.grounded}");
        // yazici kagidi tirmanma testini bozmasin: once sustur, havadaki kagitlar bitsin
        var prn = level.root.GetComponentInChildren<Printer>(); bool pj = prn && prn.jammed; if (prn) prn.jammed = true;
        Player.I.Teleport(new Vector2(50.5f, 14.9f)); yield return Wait(1.6f);
        int r0 = deaths;
        Player.I.AutoJump(); yield return Wait(.9f);
        Debug.Log($"OFIS test sarmasik->3.kat: pos={Player.I.rb.position} grounded={Player.I.grounded} olum={deaths - r0}");
        if (prn) prn.jammed = pj;
        // 3. kat: kupa, kapi (form istenir), yazici (sikisma), kapi (form oyunu -> imza)
        yield return Use("kupa", new Vector2(50.3f, 16.05f));
        yield return Use("kapi", new Vector2(60.5f, 16.05f));
        Debug.Log("OFIS test hedef kapi: " + CurrentGoal());
        Player.I.Teleport(new Vector2(52.4f, 16.05f)); yield return Wait(.4f); Shot("gun1_yazici_form");
        yield return Use("yazici", new Vector2(52.6f, 16.05f));
        Debug.Log("OFIS test form esyasi: " + form + " hedef=" + CurrentGoal());
        // v8: form alininca 3. katta pusucu cikar
        Ambusher amb3 = null;
        foreach (var a in level.root.GetComponentsInChildren<Ambusher>()) if (a.minX > 40) amb3 = a;
        Player.I.Teleport(new Vector2(52.8f, 16.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.7f); Player.autoH = 0;
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test pusucu3: durum={(amb3 ? amb3.state : -1)} x={Player.I.rb.position.x:0.0}");
        Player.I.Teleport(new Vector2(53.4f, 16.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.05f); Player.autoH = 0;
        ammo = Mathf.Max(ammo, 1);
        Player.I.Throw(); yield return Wait(1.2f);
        Debug.Log($"OFIS test pusucu3 mazeret: durum={(amb3 ? amb3.state : -1)} (2 = gitti)");
        foreach (var dv in level.root.GetComponentsInChildren<Davet>()) dv.Stun(200, "Test");
        UI.autoFail = true;
        yield return Use("kapi", new Vector2(60.5f, 16.05f));
        UI.autoFail = false;
        int fr = deaths; float fw = 0, fshot = 0; int fn = 0;
        while (formEvents && fw < 90)
        {
            fw += Time.unscaledDeltaTime; fshot += Time.unscaledDeltaTime;
            if (fshot > 2.5f && fn < 8 && locked == 0) { fshot = 0; Shot("gun1_sonuc" + fn++); }
            yield return null;
        }
        yield return WaitUnlocked(15);
        Debug.Log($"OFIS test form red: yanlis=[{string.Join(",", fs.wrong)}] bitti={!formEvents} olum={deaths - fr} pos={Player.I.rb.position}");
        // gorev 019: iki soru (turleri farkli); yanlistan sonra ikisi de yenilenmeli
        string ilkSorular = $"{fs.qSlot[0]}.{fs.qNo[0]},{fs.qSlot[1]}.{fs.qNo[1]}";
        var ilkSlot = (int[])fs.qSlot.Clone();
        Debug.Log($"OFIS test form iki soru: [{ilkSorular}] turler_farkli={fs.qSlot[0] != fs.qSlot[1]} yenilenecek={fs.qChange} rev={fs.rev}");
        // soru satiri ayrica: yanlis bilmece -> Madde 7.3, mutfaga iade
        var svNo = (int[])fs.qNo.Clone(); var svPick = (int[])fs.pick.Clone();
        fs.qSlot[0] = 3; fs.qNo[0] = 0; fs.pick[0] = 1;
        yield return Levels.Consequences(level, new System.Collections.Generic.List<int> { 2 });
        fs.qSlot = (int[])ilkSlot.Clone(); fs.qNo = svNo; fs.pick = svPick;   // test mudahalesini geri al: yenileme gercek onceki sorulara gore olsun
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test madde7.3: pos={Player.I.rb.position} (mutfak ~48.6,2)");
        Player.I.Teleport(new Vector2(60.5f, 16.05f)); yield return Wait(.5f);
        yield return Use("kapi", new Vector2(60.5f, 16.05f));
        Debug.Log($"OFIS test imza: {signs}/3 done={level.done} deneme={fs.tries}");
        Debug.Log($"OFIS test form yenilendi: ilk=[{ilkSorular}] ikinci=[{fs.qSlot[0]}.{fs.qNo[0]},{fs.qSlot[1]}.{fs.qNo[1]}] turler_yeni={System.Array.IndexOf(ilkSlot, fs.qSlot[0]) < 0 && System.Array.IndexOf(ilkSlot, fs.qSlot[1]) < 0} rev={fs.rev}");
        bool doneAt = level.done;
        Vector2 ip = Player.I.rb.position;
        Player.autoH = 1; yield return Wait(.6f); Player.autoH = 0;
        Debug.Log($"OFIS test imza sonrasi kilit: dx={Player.I.rb.position.x - ip.x:0.00} (0 olmali)");
        level.done = false;   // sonraki fizik testleri icin (gun sonundan once geri acilir)
        if (prn) prn.jammed = true;   // sonraki gorsel testlerde kagit vurmasin
        foreach (var v in new[] { new Vector2(22, 9), new Vector2(31, 9), new Vector2(50, 16) })
        {
            Player.I.Teleport(v);
            yield return Wait(.8f); Shot($"gun1_{v.x}_{v.y}");
        }
        // mazeret: davete at
        Player.I.Teleport(new Vector2(27, 9.05f));
        yield return Wait(.8f);
        Player.I.Throw();
        yield return Wait(.3f); Shot("gun1_mazeret");
        foreach (var dv in level.root.GetComponentsInChildren<Davet>()) dv.Stun(90, "Test");
        // kafein + cift zipla
        yield return WaitUnlocked(10);
        Player.I.Teleport(new Vector2(21, 9.05f));
        Player.I.kafeinT = 5;
        yield return Wait(.3f);
        Player.I.AutoJump(); yield return Wait(.3f); Player.I.AutoJump(); yield return Wait(.25f);
        Debug.Log($"OFIS test cift: y={Player.I.rb.position.y}");
        Shot("gun1_cift");
        yield return Wait(1f);
        // fizik testi: baslangictan saga yuru, 1. yuruyen merdivenle 2. kata cik
        Player.I.Teleport(new Vector2(3, 2.05f));
        yield return Wait(.5f);
        Player.autoH = 1;
        yield return Wait(4.5f);
        Debug.Log($"OFIS test merdiven1: pos={Player.I.rb.position} grounded={Player.I.grounded}");
        Player.autoH = 0;
        Kill("Madde 2: Günde 1 kahve. Makine saydı.", "Kahve makinesi kuralı uyguladı");
        yield return Wait(1.15f); Shot("olum_karti");
        yield return Wait(1.5f);
        yield return WaitUnlocked(10);
        level.done = doneAt;
        Vector2 ep = Player.I.rb.position;
        Player.autoH = 1;
        var d = StartCoroutine(DayEnd(1));
        yield return Wait(.6f); Shot("gun_sonu");
        Debug.Log($"OFIS test gun sonu kilit: dx={(Player.I ? Player.I.rb.position.x - ep.x : 0):0.00} kilit={locked}");
        yield return d;
        Player.autoH = 0;
        Debug.Log("OFIS shots bitti");
        Application.Quit();
    }
}
