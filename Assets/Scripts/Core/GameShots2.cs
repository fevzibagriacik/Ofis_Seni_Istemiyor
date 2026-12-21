using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Otomatik test (-shots2): Gun 2, Gun 3, son gun ve sonlari kendi oynar, ekran goruntusu alir.

public partial class Game
{
    // Gorev 019: Gun 2 geri cikis. Gercek ziplamayla (sanal yon + ziplama tusu) B3 -> B2 ve B2 -> B1 tirmanir.
    IEnumerator Gun2ClimbTest()
    {
        var p = Player.I;
        Vector2 cp0 = checkpoint;
        // once tek ziplamanin yuksekligi (duz zeminde)
        p.Teleport(new Vector2(30f, 9.05f)); yield return Wait(.4f);
        float y0 = p.rb.position.y, ymax = y0;
        p.AutoJump();
        for (float k = 0; k < 1f; k += Time.deltaTime) { ymax = Mathf.Max(ymax, p.rb.position.y); yield return null; }
        Debug.Log($"OFIS test ziplama yuksekligi: {ymax - y0:0.00}");
        // B3 -> B2 (sol saft): ayak 3 (sol) 4 (sag) 5 6 7 8, sonra B2
        p.Teleport(new Vector2(1.0f, 2.05f)); yield return Wait(.5f);
        for (int h = 3; h <= 8; h++) yield return BotStep(new Vector2(h % 2 == 1 ? 1.0f : 4.0f, h), "g2 tirmanis ayak " + h);
        yield return BotStep(new Vector2(8.5f, 9), "g2 tirmanis B2");
        Shot("gun2_cikis");
        Vector2 b2 = p.rb.position;
        // B2 -> B1 (sag saft): ayak 10 (sag) 11 (sol) ... 15 (sol), sonra B1
        p.Teleport(new Vector2(61.0f, 9.05f)); yield return Wait(.5f);
        for (int h = 10; h <= 15; h++) yield return BotStep(new Vector2(h % 2 == 0 ? 61.0f : 58.0f, h), "g2 tirmanis ayak " + h);
        yield return BotStep(new Vector2(55.0f, 16), "g2 tirmanis B1");
        Shot("gun2_cikis_b1");
        Vector2 b1 = p.rb.position;
        Debug.Log($"OFIS test g2 geri cikis: B3->B2 {(b2.y > 8.9f && b2.x > 7f)} ({b2}) | B2->B1 {(b1.y > 15.9f && b1.x < 57f)} ({b1})");
        checkpoint = cp0;
        p.Teleport(new Vector2(2.2f, 16.05f)); yield return Wait(.4f);
    }

    // ---------- otomatik test (v7): -shots2 ----------
    IEnumerator Shots2()
    {
        Debug.Log("OFIS shots2 basladi");
        readContract = true; kahve = 1; signs = 1;
        ResetStory();
        Coroutine run;
        // -g3: yalniz Gun 3 ve sonrasi (hizli tekrar testi)
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-g3") >= 0) { signs = 2; goto gun3; }
        // ===== GUN 2 =====
        run = StartCoroutine(Gun2());
        while (level == null || level.name != "Gun2") yield return null;
        yield return Wait(1.2f); yield return WaitUnlocked(20);   // giris diyalogu bitsin
        Shot("gun2_baslangic");
        yield return Gun2ClimbTest();
        Debug.Log("OFIS test g2 hedef: " + CurrentGoal());
        Player.autoH = 1; yield return Wait(1.6f); Player.autoH = 0;
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g2 karanlik: x={Player.I.rb.position.x:0.00} (8'den kucuk olmali) hedef={CurrentGoal()}");
        Shot("gun2_karanlik");
        UI.autoFail = true; yield return Use("sigorta", new Vector2(4.2f, 16.05f)); UI.autoFail = false;
        yield return Use("sigorta", new Vector2(4.2f, 16.05f));
        yield return Wait(1.4f);
        Debug.Log($"OFIS test g2 isik={lights} hedef={CurrentGoal()}");
        Player.I.Teleport(new Vector2(12, 16.05f)); yield return Wait(.6f); Shot("gun2_arsiv");
        // v8: devrilen raf: tetige gir, raf oyuncuya devrilir (altinda kalirsan ret), sonra basamak olur
        int dr = deaths;
        Player.I.Teleport(new Vector2(15.0f, 16.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.42f); Player.autoH = 0;
        yield return Wait(.5f); Shot("gun2_raf");
        yield return Wait(1.2f); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g2 raf: ret {dr}->{deaths} konum={Player.I.rb.position}");
        yield return Use("kidemli_idle0", new Vector2(32.2f, 16.05f));
        yield return Use("kidemli_idle0", new Vector2(32.2f, 16.05f));
        yield return Use("ogutucu", new Vector2(35.0f, 16.05f));
        Debug.Log($"OFIS test g2 kidemli yardim={kidemliHelp}");
        Shot("gun2_kidemli");
        // buhar: koridora sagdan gir, geri itilmeli
        Player.I.Teleport(new Vector2(45.5f, 9.05f)); yield return Wait(.3f);
        Player.autoH = -1; yield return Wait(2.2f); Player.autoH = 0;
        Debug.Log($"OFIS test g2 buhar itti: x={Player.I.rb.position.x:0.00} (44'e yakin olmali) hedef={CurrentGoal()}");
        Shot("gun2_buhar");
        UI.autoFail = true; yield return Use("vana", new Vector2(47.0f, 9.05f)); UI.autoFail = false;
        yield return Use("vana", new Vector2(47.0f, 9.05f));
        Player.I.Teleport(new Vector2(45.5f, 9.05f)); yield return Wait(.3f);
        Player.autoH = -1; yield return Wait(3.2f); Player.autoH = 0;
        Debug.Log($"OFIS test g2 buhar kapali: x={Player.I.rb.position.x:0.00} (30'dan kucuk olmali)");
        dolmaYarim = true;   // test: Gun 1'den yarim dolma geldi say
        yield return Use("murat0", new Vector2(54.6f, 9.05f));
        Debug.Log($"OFIS test g2 murat: sayfa={defterSayfa} yarim={dolmaYarim}");
        UI.autoFail = true; yield return Use("dosya_yigini", new Vector2(14.2f, 9.05f)); UI.autoFail = false;
        yield return Use("dosya_yigini", new Vector2(14.2f, 9.05f));
        Debug.Log($"OFIS test g2 dosya={dosya} hedef={CurrentGoal()}");
        Player.I.Teleport(new Vector2(33, 2.05f)); yield return Wait(.8f); Shot("gun2_su");
        int d0 = deaths;
        Player.I.Teleport(new Vector2(37.5f, 2.6f)); yield return Wait(1.2f); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g2 su olum: {deaths - d0} (1 olmali) konum={Player.I.rb.position}");
        yield return Use("kahve", new Vector2(9.6f, 2.05f));
        Debug.Log($"OFIS test g2 kahve={kahve}");
        // v8: IK kapisinda pusucu: yururken cikar, mazeretle gider
        Ambusher ambI = null;
        foreach (var a in level.root.GetComponentsInChildren<Ambusher>()) ambI = a;
        Player.I.Teleport(new Vector2(46.6f, 2.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.6f); Player.autoH = 0;
        yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g2 pusucu: durum={(ambI ? ambI.state : -1)} x={Player.I.rb.position.x:0.0}");
        Player.I.Teleport(new Vector2(48.0f, 2.05f)); yield return Wait(.2f);
        Player.autoH = 1; yield return Wait(.05f); Player.autoH = 0;
        ammo = Mathf.Max(ammo, 1);
        Player.I.Throw(); yield return Wait(1.2f);
        Debug.Log($"OFIS test g2 pusucu mazeret: durum={(ambI ? ambI.state : -1)} (2 = gitti)");
        Player.I.Teleport(new Vector2(52, 2.05f)); yield return Wait(.6f); Shot("gun2_ik");
        int jk0 = joker;
        yield return Use("ik_masa", new Vector2(54.6f, 2.05f));
        Debug.Log($"OFIS test g2 ik 1. deneme: imza={signs} deneme={ikTries}");
        if (signs < 2) yield return Use("ik_masa", new Vector2(54.6f, 2.05f));
        Debug.Log($"OFIS test g2 imza={signs} durust={gpaHonest} bitti={level.done}");
        Debug.Log($"OFIS test gpa durust odul: joker {jk0}->{joker} (+1 olmali)");
        // gorev 018: yalan yolu. Once mazeret kesilir; mazeret yoksa atas kesilir.
        ammo = 2;
        yield return Levels.GpaResult(false);
        Debug.Log($"OFIS test gpa yalan ceza: mazeret 2->{ammo} (1 olmali)");
        ammo = 0; atasCep = 1;
        yield return Levels.GpaResult(false);
        Debug.Log($"OFIS test gpa yalan ceza (mazeret yok): atas 1->{atasCep} (0 olmali)");
        yield return run;
        yield return DayEnd(2);
        // ===== GUN 3 =====
        gun3:
        run = StartCoroutine(Gun3());
        while (level == null || level.name != "Gun3") yield return null;
        yield return Wait(1.2f); yield return WaitUnlocked(20);   // giris diyalogu bitsin
        Shot("gun3_baslangic");
        yield return Use("asansor_yon", new Vector2(7.6f, 2.05f));
        Debug.Log("OFIS test g3 hedef: " + CurrentGoal());
        yield return Use("cemil0", new Vector2(17.6f, 2.05f));
        Player.I.Teleport(new Vector2(20, 2.05f)); yield return Wait(.5f); Shot("gun3_sokak");
        // gorev 018: Toplanti Daveti bolge siniri. Davet kovalar; oyuncu kosup uzaklasinca takibi birakip devriyeye doner.
        {
            var dv = Davet.Add(level.R, new Vector2(25f, 4.5f), new Vector2(24f, 4.5f), new Vector2(27f, 4.5f), new[] { "Test toplantısı." });
            Davet.graceUntil = 0;
            Player.I.Teleport(new Vector2(27.5f, 2.05f));
            for (float k = 0; k < 3f && dv.fsmState == InviteState.Patrol; k += Time.deltaTime) yield return null;
            var dst = new List<InviteState> { dv.fsmState };
            float px = 27.5f, birakti = -1; bool kovaladi = false; int inv0 = invites;
            for (float k = 0; k < 9f && dv; k += Time.deltaTime)
            {
                if (px < 39.5f) { px = Mathf.Min(39.5f, px + 6f * Time.deltaTime); Player.I.Teleport(new Vector2(px, 2.05f)); }
                if (dst[dst.Count - 1] != dv.fsmState) dst.Add(dv.fsmState);
                if (dv.fsmState == InviteState.Chase) kovaladi = true;
                if (kovaladi && dv.fsmState == InviteState.Patrol) { birakti = k; break; }
                if (locked > 0) break;
                if (k > 1.2f && k < 1.25f) Shot("davet_kovaliyor");
                yield return null;
            }
            Debug.Log($"OFIS test davet takip: durumlar=[{string.Join(",", dst)}] birakti={birakti:0.0} sn davet_x={dv.transform.position.x:0.0} oyuncu_x={px:0.0} yakaladi={invites - inv0} (0 olmali)");
            yield return WaitUnlocked(30);
            yield return Wait(.3f); Shot("davet_birakti");
            yield return Wait(3f);
            Debug.Log($"OFIS test davet devriyeye donus: durum={dv.fsmState} evden uzaklik={Vector2.Distance(dv.transform.position, dv.home):0.0} (kucuk olmali)");
            Destroy(dv.gameObject);
        }
        UI.autoFail = true; yield return Use("Sepet", new Vector2(22.6f, 2.3f)); UI.autoFail = false;
        yield return Use("Sepet", new Vector2(22.6f, 2.3f));
        Debug.Log($"OFIS test g3 sepet: y={Player.I.rb.position.y:0.00} (20'ye yakin) yukari={gondolaUp} hedef={CurrentGoal()}");
        Shot("gun3_sepet");
        // gorev 017: donen guvenlik kamerasi. B pervazinda (kameranin alti) beklersen tarama yakalar -> ret.
        var cams = level.root.GetComponentsInChildren<SecurityCamera2D>();
        Debug.Log($"OFIS test g3 kamera sayisi={cams.Length} guvercin=yok");
        // gorev 018: guvenli dogus. Bayrakta dogan oyuncuyu 3 sn icinde kamera, drone ya da ruzgar yakalamamali (ruzgar acik).
        var drs = level.root.GetComponentsInChildren<CorporateDrone2D>();
        foreach (var cp in new[] { new Vector2(26.8f, 22), new Vector2(26.4f, 34) })
        {
            checkpoint = cp;
            Player.I.Teleport(cp + new Vector2(0, .05f)); yield return Wait(.2f);
            Kill("Test: kontrol noktasından doğuş.", "Test");
            yield return Wait(.5f); yield return WaitUnlocked(10);
            int dg = deaths;
            bool graceOn = Time.time < Player.respawnGraceUntil;
            Vector2 p0 = Player.I.rb.position; float kay = 0, ymin = 99;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                kay = Mathf.Max(kay, Mathf.Abs(Player.I.rb.position.x - p0.x)); ymin = Mathf.Min(ymin, Player.I.rb.position.y);
                if (k > 1f && k < 1.05f) Shot($"gun3_dogus_{cp.y}");
                yield return null;
            }
            Debug.Log($"OFIS test g3 guvenli dogus {cp}: dogus={p0} dokunulmaz={graceOn} 3 sn ret={deaths - dg} (0 olmali) temas={CorporateDrone2D.contacts} (0 olmali) kayma={kay:0.00} ymin={ymin:0.00} drone=[{string.Join(",", Array.ConvertAll(drs, d => d.fsmState.ToString()))}]");
        }
        checkpoint = new Vector2(26.8f, 22);   // kamera yakalayinca A bayraginda dogulsun
        int dc = deaths;
        var gusts = level.root.GetComponentsInChildren<Gust>();
        foreach (var gu in gusts) gu.enabled = false;   // B pervazi ruzgar bolgesinde: test sirasinda itmesin
        Player.I.Teleport(new Vector2(31.6f, 24.05f)); yield return Wait(.5f); Shot("gun3_kamera");
        for (float k = 0, nl = 0; k < 6f && deaths == dc; k += Time.deltaTime)
        {
            if (k >= nl) { nl += .5f; Debug.Log("OFIS test kamera iz: " + cams[0].Info() + $" kilit={locked} duraklat={UI.PauseBlock}"); }
            yield return null;
        }
        yield return Wait(.3f); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g3 kamera yakaladi: ret {dc}->{deaths} (1 artmali)");
        {
            int dk = deaths; Vector2 pk = Player.I.rb.position;
            for (float k = 0; k < 2.5f; k += Time.deltaTime) yield return null;
            Debug.Log($"OFIS test g3 kamera sonrasi dogus: konum={pk} 2.5 sn ret={deaths - dk} (0 olmali)");
        }
        // mazeret: kamera 6 sn kor, bu surede kameranin altinda durmak guvenli
        cams[0].Hit(); dc = deaths;
        Player.I.Teleport(new Vector2(31.6f, 24.05f));
        for (float k = 0; k < 4f; k += Time.deltaTime) yield return null;
        Debug.Log($"OFIS test g3 kamera kor: 4 sn altinda ret={deaths - dc} (0 olmali)");
        // atas kutusu: 2 atas -> kalici kapali (ataşi azsa once reddeder)
        int a0 = atasCep; atasCep = 1;
        Interact box1 = null;
        foreach (var x in level.root.GetComponentsInChildren<Interact>())
            if (x.gameObject.name == "kamera_kutu" && (box1 == null || Vector2.Distance(x.transform.position, new Vector2(26.4f, 22)) < Vector2.Distance(box1.transform.position, new Vector2(26.4f, 22)))) box1 = x;
        Player.I.Teleport(new Vector2(26.4f, 22.05f)); yield return Wait(.3f);
        box1.Run(); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g3 kutu 1 atasla: kapali={cams[0].Off} (false olmali) atas={atasCep}");
        atasCep = Mathf.Max(a0, 2);
        box1.Run(); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g3 kutu 2 atasla: kapali={cams[0].Off} (true olmali) atas {Mathf.Max(a0, 2)}->{atasCep}");
        yield return Wait(.3f); Shot("gun3_kamera_kutu");
        // drone: D pervazinda dur, ustteki drone gorur -> Alert -> Chase -> temas (itme). Sonra mazeret: sersem + Retreat.
        var drones = level.root.GetComponentsInChildren<CorporateDrone2D>();
        cams[1].ShortCircuit();
        CorporateDrone2D.contacts = 0; int dd = deaths;
        Player.I.Teleport(new Vector2(27.6f, 34.05f));
        var seen = new HashSet<DroneState>();
        for (float k = 0; k < 7f && CorporateDrone2D.contacts == 0 && deaths == dd; k += Time.deltaTime)
        {
            seen.Add(drones[0].fsmState);
            if (k > .9f && k < 1.0f) Shot("gun3_drone");
            yield return null;
        }
        seen.Add(drones[0].fsmState);
        Debug.Log($"OFIS test g3 drone: drone={drones.Length} durumlar=[{string.Join(",", seen)}] temas={CorporateDrone2D.contacts} ret={deaths - dd} konum={Player.I.rb.position}");
        yield return Wait(.6f); yield return WaitUnlocked(10);
        drones[0].Hit(); yield return Wait(.4f);
        Debug.Log($"OFIS test g3 drone mazeret: durum={drones[0].fsmState} (Retreat)");
        Shot("gun3_drone_sok");
        foreach (var dn in drones) dn.gameObject.SetActive(false);   // testin kalani icin drone'lar devre disi
        CorporateDrone2D.contacts = 0;
        foreach (var gu in gusts) gu.enabled = true;   // ruzgar testi icin geri ac
        // ruzgar: B pervazinda dur, esinti iterse x degisir
        Player.I.Teleport(new Vector2(32.5f, 24.05f));
        float x0 = Player.I.rb.position.x, xmin = x0, xmax = x0;
        for (float k = 0; k < 6; k += Time.deltaTime) { float x = Player.I.rb.position.x; xmin = Mathf.Min(xmin, x); xmax = Mathf.Max(xmax, x); yield return null; }
        Debug.Log($"OFIS test g3 ruzgar: x araligi {xmin:0.00}-{xmax:0.00} y={Player.I.rb.position.y:0.00} (itildi mi)");
        // sokaga dusme: ret, sepetin ustunde dogar
        int d3 = deaths;
        Player.I.Teleport(new Vector2(30, 6f)); yield return Wait(1.4f); yield return WaitUnlocked(10);
        Debug.Log($"OFIS test g3 sokak olum: {deaths - d3} (1 olmali) dogus={Player.I.rb.position}");
        foreach (var v in new[] { new Vector2(27.5f, 34.05f), new Vector2(22.5f, 36.05f), new Vector2(35.5f, 40.05f) })
        {
            Player.I.Teleport(v); yield return Wait(.9f); Shot($"gun3_cephe_{v.x}_{v.y}");
        }
        // pencere: H pervazindan yonetim katina zipla
        Player.I.Teleport(new Vector2(32.0f, 42.05f)); yield return Wait(.3f);
        Player.autoH = -1; Player.I.AutoJump(); yield return Wait(.7f); Player.autoH = 0; yield return Wait(.3f);
        Debug.Log($"OFIS test g3 pencere: pos={Player.I.rb.position} (y 44, x<30)");
        Player.I.Teleport(new Vector2(14, 44.05f)); yield return Wait(.8f); Shot("gun3_yonetim");
        yield return Use("gm_kapi", new Vector2(4.8f, 44.05f));
        Debug.Log("OFIS test g3 kapi hedef: " + CurrentGoal());
        UI.autoFail = true; yield return Use("sekreter_masa", new Vector2(16.6f, 44.05f)); UI.autoFail = false;
        yield return Use("sekreter_masa", new Vector2(16.6f, 44.05f));
        Debug.Log($"OFIS test g3 randevu={randevu} hedef={CurrentGoal()}");
        UI.autoFail = true;
        StartCoroutine(Later(38f, () => UI.autoFail = false));   // ilk asansor konusmasi kaybedilsin (34 sn), ikincisi kazanilsin
        Player.I.Teleport(new Vector2(4.8f, 44.05f)); yield return Wait(.3f);
        foreach (var x in level.root.GetComponentsInChildren<Interact>()) if (x.gameObject.name == "gm_kapi") x.Run();
        yield return WaitUnlocked(120);
        UI.autoFail = false;
        Debug.Log($"OFIS test g3 imza={signs} bitti={level.done}");
        yield return run;
        yield return DayEnd(3);
        // ===== SON GUN =====
        autoFinal = new[] { 1, -1, 1, -1, -1 };   // iki bilerek hata
        clues.RemoveWhere(c => c.StartsWith("et_"));
        for (int i = 0; i < 7; i++) clues.Add("et_" + Levels.Ledger[i].no);   // defter 7/8: sayim zorunlu
        var fin = StartCoroutine(FinalDay());
        while (level == null || level.name != "Final") yield return null;
        yield return Wait(1.2f); yield return WaitUnlocked(20);   // giris diyalogu bitsin
        Shot("sayim_baslangic");
        Debug.Log($"OFIS test sayim 7/8 giris: masa={Levels.sayim.revealed} (False olmali) hedef={CurrentGoal()}");
        UI.autoFail = true; yield return Use("sandalye", new Vector2(7.0f, 2.05f)); UI.autoFail = false;
        Debug.Log($"OFIS test sayim yanlis: hata={Levels.sayim.strikes} sayilan={Levels.SayimCount()}");
        foreach (var (nm, at) in new[] {
            ("cop_kutusu", new Vector2(3.6f, 2.05f)), ("fikret", new Vector2(11.4f, 2.05f)),
            ("otomat", new Vector2(16.8f, 2.05f)), ("kahve", new Vector2(23.6f, 9.05f)),
            ("yazici", new Vector2(25.4f, 9.05f)), ("bitki", new Vector2(29.6f, 9.05f)),
            ("turnike", new Vector2(19.8f, 2.05f)) })   // turnike 5/5'ten sonra: istege bagli esya sayimi tutmasin
        {
            yield return Use(nm, at);
            if (nm == "kahve") Shot("sayim_ikinci_kat");
        }
        Debug.Log($"OFIS test sayim: {Levels.SayimCount()}/{Levels.CoreCount} tamam={Levels.sayim.revealed} hedef={CurrentGoal()}");
        Player.I.Teleport(new Vector2(7.2f, 2.05f)); yield return Wait(.6f); Shot("sayim_tamam");
        yield return WaitUnlocked(25);
        Debug.Log($"OFIS test sayim veda={Levels.sayim.farewell}");
        // gorev 017: Demirbas Defteri 7/8 iken Madde 0 kilitli (ifsa edilemez)
        clues.RemoveWhere(c => c.StartsWith("et_"));
        for (int i = 0; i < 7; i++) clues.Add("et_" + Levels.Ledger[i].no);
        Debug.Log($"OFIS test defter 7/8: sayi={CoreLedgerCount()} ifsa={CoreLedgerCount() >= 8} (False olmali)");
        yield return UI.I.Inventory();
        yield return Use("sandalye_deniz", new Vector2(8.8f, 2.05f));
        Debug.Log($"OFIS test final 1. gonderim hak={3 - ffs.tries} bos=[{string.Join(",", ffs.pick)}] sorular=[{string.Join(",", ffs.qv)}]");
        autoFinal = null;
        yield return Use("sandalye_deniz", new Vector2(8.8f, 2.05f));
        yield return fin;
        kidemliHelp = true;
        // gorev 018 (a): 7/8 ile girilir, 8. etiket o gece okununca masa hemen acilir; masada Madde 0 buyutecle -> ifsa (sonuc 2)
        Levels.sayim = null;
        var oldL = level;
        autoFinal = new[] { -2, -1, -1, -1, -1 };
        fin = StartCoroutine(FinalDay());
        while (level == null || level == oldL || level.name != "Final") yield return null;
        yield return Wait(1.2f); yield return WaitUnlocked(20);
        Debug.Log($"OFIS test sayim 7/8 (2. tur): masa={Levels.sayim.revealed} (False olmali) hedef={CurrentGoal()}");
        clues.Add("et_" + Levels.Ledger[7].no);
        Levels.OnLedgerFull();
        yield return Wait(.5f); Shot("sayim_gece_8_8");
        Debug.Log($"OFIS test sayim gecesi 8/8: masa={Levels.sayim.revealed} (True olmali) sayilan={Levels.SayimCount()} hedef={CurrentGoal()}");
        yield return Use("sandalye_deniz", new Vector2(8.8f, 2.05f));
        yield return fin;
        Debug.Log($"OFIS test ifsa sonu (gece 8/8): son={ending} (2 olmali)");
        // gorev 018 (b): 8/8 ile girilir -> masa aciliste acik, sayim gerekmez; masada buyutecle ifsa
        Levels.sayim = null;
        oldL = level;
        autoFinal = new[] { -2, -1, -1, -1, -1 };
        fin = StartCoroutine(FinalDay());
        while (level == null || level == oldL || level.name != "Final") yield return null;
        yield return Wait(1.2f); yield return WaitUnlocked(20);
        Shot("sayim_8_giris");
        Debug.Log($"OFIS test sayim 8/8 giris: defter={CoreLedgerCount()} masa={Levels.sayim.revealed} (True olmali) sayilan={Levels.SayimCount()} (0) hedef={CurrentGoal()}");
        Player.I.Teleport(new Vector2(7.2f, 2.05f)); yield return Wait(.6f); Shot("sayim_8_masa");
        yield return WaitUnlocked(25);
        yield return Use("sandalye_deniz", new Vector2(8.8f, 2.05f));
        yield return fin;
        Debug.Log($"OFIS test ifsa sonu (8/8 giris): son={ending} (2 olmali)");
        yield return Ending(3);
        Debug.Log("OFIS shots2 bitti");
        Application.Quit();
    }
}
