using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Kucuk yazi mini oyunu (MADDE 7): onay kutusu dipnota kacar; buyutecle gercek kutuyu bul.

public partial class UI
{
    // ---------- kucuk yazi: kutu dipnota kacti. Buyutecle oku, gercek kutuyu bul, tikla ----------
    // Tuzak kutular: kampanya maili (spam yagar), hafta sonu gonullu (atolye daveti, kisa donma),
    // ruhumu devrederim (mercek buga yapar). Esc: kapat (kutu dipnotta kalir, sonra yine aranir).
    static readonly string[] Fine = {
        "Madde 7.a: Stajyer, staj süresince stajyerdir.",
        "İşbu form, formun formu niteliğindedir.",
        "Kahve hakkı günde 1 (bir) adettir. Makine sayar.",
        "Toplantılar, toplantı gerektirmeyen konuları da kapsar.",
        "Şirket, şirket içi espri hakkını saklı tutar.",
        "Stajyer, \"3 iş günü\" ifadesini sorgulamaz.",
        "Ofis bitkileri çalışan statüsündedir. Sulanır.",
        "Asansör kullanımı Madde 4 ile yasaklanmıştır.",
        "Maaş beklentisi, beklenti olarak kalır.",
        "Fotokopiyle çoğalan stajyerler tek kişi sayılır.",
        "Yazıcıya küsmek yasaktır. Yazıcı küsebilir.",
        "Kart 3 (üç) iş gününde çıkar. Belki.",
        "Mutfaktaki yoğurt şirket malıdır. SON UYARI.",
        "Bu maddeyi okuyan stajyer, okumuş sayılır.",
        "Sandalyelere isim vermek serbesttir.",
        "Muhasebe, fişleri sayma hakkını saklı tutar.",
        "Gülümseyen vesikalık fotoğraflar reddedilir.",
        "Esneme, toplantıya katılım sayılmaz.",
        "İşbu metnin puntosu bilerek küçük seçilmiştir.",
        "Mesai 09:00'da başlar. Bitişi belirsizdir.",
        "Stajyer, Ekip Lideri'nin kupasına dokunmaz.",
        "Pazartesi, haftanın ilk günü kabul edilir.",
        "Klimanın derecesi Muhasebe'ye sorulur.",
        "Ret mektupları geri dönüşüme gönderilir.",
        "Demirbaşlar yerinden oynatılmaz. Kaçan sandalye bildirilir.",
        "Yıllık sayım Cuma 18:00'dedir. Sayılan, sayılmış sayılır.",
        "\"Tümünü yanıtla\" kullanımı Madde 9 ile cezalandırılır.",
        "Toplantı notları toplantıdan önce yazılır.",
    };
    const string FineClue = "Madde 12: Kadroya geçen personel demirbaşa kaydedilir.";
    static readonly string[] FineBox = {
        "Okudum, anladım, kabul.",
        "Kampanya ve fırsat e-postaları istiyorum (günde 40).",
        "Hafta sonları da gönüllü gelirim.",
        "Ruhumu şirkete devrederim (iade yok).",
    };

    public IEnumerator FinePrint(Action<bool> done)
    {
        var pr = Mini("MADDE 7 · ZORUNLU EK", "Büyüteçle oku. Doğru kutuya tıkla.   Esc: kapat", new Color(.36f, .38f, .50f), new Vector2(900, 600), out var bg);
        var p = pr.transform;
        const float Z = 3f, D = 250f;
        Vector2 PS = new Vector2(820, 430);
        var paper = Panel(p, Paper);
        var paperR = Place(paper.gameObject, Mid, Mid, new Vector2(0, -12), PS);
        var msg = Lbl(p, "", 22, Yellow, new Vector2(0, -246), new Vector2(860, 30), TextAnchor.MiddleCenter, true);

        // satirlar: 2 sutun x 14 satir; 4 kutu rastgele yerlerde (biri gercek)
        var slots = new List<int>();
        for (int i = 0; i < 28; i++) if (i % 14 != 0) slots.Add(i);
        for (int i = slots.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); int tmp = slots[i]; slots[i] = slots[j]; slots[j] = tmp; }
        var boxSlot = new int[4];
        for (int b = 0; b < 4; b++) boxSlot[b] = slots[b];
        var lineText = new string[28];
        var fine = new List<string>(Fine);
        for (int i = fine.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); var tmp = fine[i]; fine[i] = fine[j]; fine[j] = tmp; }
        for (int i = 0, k = 0; i < 28; i++) lineText[i] = fine[k++ % fine.Count];
        // v8: ipucu maddesi her zaman bir metin satirinda (kutu olmayan)
        int clueSlot = slots[4 + UnityEngine.Random.Range(0, slots.Count - 4)];
        lineText[clueSlot] = FineClue;
        Vector2 SlotPos(int i) => new Vector2(-392 + (i / 14) * 404, 168 - (i % 14) * 25);

        var baseBox = new Image[4];
        var zoomBox = new Image[4];
        // ayni icerik iki kez kurulur: kucuk (sayfa) ve Z kat buyuk (mercegin icinde)
        void Build(Transform par, float s, Image[] boxes)
        {
            bool small = s < 1.5f;   // v8: sayfada yazi okunmaz (cizgiler); yalniz mercekte okunur
            if (small)
            {
                var tb = Box(par, new Color(.55f, .55f, .62f)); tb.raycastTarget = false;
                Place(tb.gameObject, Mid, new Vector2(0, .5f), new Vector2(-392, 196), new Vector2(210, 4));
            }
            else
            {
                var title = Txt(par, "MADDE 7 · AYRINTILAR (lütfen dikkatle okuyunuz)", Mathf.RoundToInt(8 * s), new Color(.45f, .45f, .52f), TextAnchor.MiddleLeft);
                Place(title.gameObject, Mid, new Vector2(0, .5f), new Vector2(-392, 196) * s, new Vector2(800, 22) * s);
            }
            for (int i = 0; i < 28; i++)
            {
                Vector2 at = SlotPos(i);
                int bi = Array.IndexOf(boxSlot, i);
                string s0 = bi >= 0 ? FineBox[bi] : lineText[i];
                float tx = bi >= 0 ? 13 : 0;
                if (bi >= 0)
                {
                    var bx = Make("Kutu", par).AddComponent<Image>();
                    bx.sprite = Art.S("ui_check0"); bx.preserveAspect = true; bx.raycastTarget = false;
                    Place(bx.gameObject, Mid, Mid, (at + new Vector2(5, 0)) * s, new Vector2(9, 9) * s);
                    if (small) bx.color = new Color(1, 1, 1, 0);   // kutular da yalniz mercekte gorunur
                    boxes[bi] = bx;
                }
                if (small)
                {
                    // okunmayan karalama: kelime boylarinda gri cizgiler
                    float cx = at.x + tx, maxX = at.x + 372;
                    foreach (var wd in s0.Split(' '))
                    {
                        float ww = Mathf.Max(3, wd.Length * 3.6f);
                        if (cx + ww > maxX) break;
                        var sc = Box(par, new Color(.66f, .66f, .72f)); sc.raycastTarget = false;
                        Place(sc.gameObject, Mid, new Vector2(0, .5f), new Vector2(cx, at.y), new Vector2(ww, 3));
                        cx += ww + 3;
                    }
                }
                else
                {
                    var t = Txt(par, s0, Mathf.RoundToInt(7 * s), s0 == FineClue ? new Color(.55f, .18f, .16f) : new Color(.50f, .50f, .56f), TextAnchor.MiddleLeft);
                    Place(t.gameObject, Mid, new Vector2(0, .5f), (at + new Vector2(tx, 0)) * s, new Vector2(380 - tx, 20) * s);
                }
            }
        }
        Build(paper.transform, 1f, baseBox);

        // buyutec: halka + sap + maskeli cam (icinde buyuk kopya)
        var glass = Make("Buyutec", paper.transform);
        var glassR = Place(glass, Mid, Mid, Vector2.zero, new Vector2(D, D));
        var handle = Blk(glass.transform, new Color(.42f, .26f, .14f), new Vector2(D * .36f, -D * .36f), new Vector2(26, 120), new Vector2(.5f, 1));
        handle.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var ring = Make("Halka", glass.transform).AddComponent<Image>();
        ring.sprite = Art.S("ui_lens"); ring.color = new Color(.22f, .24f, .32f); ring.raycastTarget = false;
        Place(ring.gameObject, Mid, Mid, Vector2.zero, new Vector2(D + 20, D + 20));
        var lens = Make("Cam", glass.transform).AddComponent<Image>();
        lens.sprite = Art.S("ui_lens"); lens.color = new Color(1f, .99f, .94f); lens.raycastTarget = false;
        Place(lens.gameObject, Mid, Mid, Vector2.zero, new Vector2(D, D));
        lens.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var zoom = Make("Buyuk", lens.transform);
        var zoomR = Place(zoom, Mid, Mid, Vector2.zero, PS * Z);
        Build(zoom.transform, Z, zoomBox);
        var fog = Box(lens.transform, new Color(1, 1, 1, 0));
        fog.raycastTarget = false;
        Stretch(fog.rectTransform);
        var sheen = Blk(glass.transform, new Color(1, 1, 1, .16f), new Vector2(-46, 56), new Vector2(54, 18), Mid);
        sheen.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);
        Blk(glass.transform, new Color(.8f, .2f, .2f, .5f), Vector2.zero, new Vector2(6, 6), Mid);   // merkez noktasi
        // efekt katmani (mercegin de ustunde)
        var fx = Make("Efekt", p);
        Place(fx, Mid, Mid, new Vector2(0, -12), PS);
        var banner = Panel(fx.transform, Red);
        Place(banner.gameObject, Mid, Mid, new Vector2(0, 20), new Vector2(760, 110));
        var bannerT = Txt(banner.transform, "CUMARTESİ 09:00 · Gönüllü Sinerji Atölyesi\nKatılımın onaylandı. Kahvaltı yok.", 26, Color.white, TextAnchor.MiddleCenter, true);
        Stretch(bannerT.rectTransform, 10, 0, 10, 0);
        banner.gameObject.SetActive(false);

        var spam = new List<RectTransform>();
        var spamV = new List<Vector2>();
        var used = new bool[4];
        float freeze = 0, fogT = 0, spamT = 0, spamSpawn = 0, msgT = 0, t = 0;
        int res = -1;
        bool shot = false, autoClicked0 = false;
        Vector2 m = Vector2.zero;
        Sfx.Play("kagit", .45f);
        yield return Release();
        while (res < 0)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (!Game.auto && QuitKey()) { res = 0; break; }
            bool click = false; int target = -1;
            if (freeze <= 0)
            {
                if (Game.auto)
                {
                    // test: once spam tuzagi, sonra gercek kutu
                    int want = !autoClicked0 ? 1 : 0;
                    Vector2 goal = t < .6f ? SlotPos(clueSlot) + new Vector2(150, 0) : SlotPos(boxSlot[want]) + new Vector2(5, 0);
                    m = Vector2.MoveTowards(m, goal, 900 * dt);
                    if ((m - goal).sqrMagnitude < 1 && t > (autoClicked0 ? 3.2f : .8f)) { click = true; target = want; autoClicked0 = true; }
                }
                else
                {
                    m = LocalMouse(paperR);
                    click = GameInput.MouseDown(0);
                }
                m = new Vector2(Mathf.Clamp(m.x, -PS.x / 2, PS.x / 2), Mathf.Clamp(m.y, -PS.y / 2, PS.y / 2));
            }
            glassR.anchoredPosition = m;
            zoomR.anchoredPosition = -m * Z;
            if (!Game.I.clues.Contains("fp_madde12") && Mathf.Abs(m.y - SlotPos(clueSlot).y) < 14 && m.x > SlotPos(clueSlot).x - 20 && m.x < SlotPos(clueSlot).x + 380)
            {
                Game.I.clues.Add("fp_madde12");
                Sfx.Play("blip", .4f);
                Debug.Log("OFIS kucuk yazi ipucu okundu: " + FineClue);
            }
            if (click && target < 0)
                for (int b = 0; b < 4; b++) if (Over(baseBox[b].rectTransform, 9)) target = b;
            if (click && target >= 0)
            {
                if (target == 0)
                {
                    baseBox[0].sprite = zoomBox[0].sprite = Art.S("ui_check1");
                    msg.text = "Kutu yakalandı: Okudum, anladım, kabul.";
                    Sfx.Play("kontrol", .55f);
                    UiBurst(fx.transform, m, Yellow, 10, "ui_yildiz", 190f, 18f);
                    UiRipple(fx.transform, m, Green, 32, 160, .38f);
                    StartCoroutine(Pop(glass.transform));
                    if (Game.auto) { yield return null; Game.I.Shot("kucuk_yazi_tamam"); }
                    for (float w = Game.auto ? .3f : .9f; w > 0 && (Game.auto || !QuitKey()); w -= Time.unscaledDeltaTime) yield return null;   // Esc mesaji gecer
                    res = 1;
                    break;
                }
                if (used[target]) { msg.text = "Zaten işaretli. Geri alınamaz."; msgT = 1.6f; Sfx.Play("hata", .35f); }
                else
                {
                    used[target] = true;
                    baseBox[target].sprite = zoomBox[target].sprite = Art.S("ui_check1");
                    Sfx.Play("hata", .45f);
                    UiBurst(fx.transform, m, Red, 7, "ui_yildiz", 150f, 15f);
                    msgT = 2.6f;
                    if (target == 1) { msg.text = "Abonelik başarılı! Günde 40 kampanya maili."; spamT = 2.6f; Sfx.Play("bildirim", .5f); }
                    else if (target == 2) { msg.text = "Hafta sonu gönüllülüğün kaydedildi."; banner.gameObject.SetActive(true); StartCoroutine(Pop(banner.transform)); freeze = 1.6f; Sfx.Play("alarm", .4f); }
                    else { msg.text = "Ruhun İK'ya iletildi. Fotokopisi alındı."; fogT = 2.6f; Sfx.Play("fotokopi", .5f); }
                    Debug.Log("OFIS kucuk yazi tuzak " + target);
                }
            }
            // efektler
            if (freeze > 0) { freeze -= dt; if (freeze <= 0) banner.gameObject.SetActive(false); }
            fogT = Mathf.Max(0, fogT - dt);
            fog.color = new Color(.92f, .94f, .97f, Mathf.Clamp01(fogT / 2.6f) * .95f);
            if (spamT > 0)
            {
                spamT -= dt; spamSpawn -= dt;
                if (spamSpawn <= 0)
                {
                    spamSpawn = .07f;
                    var e = Spr(fx.transform, "mail", new Vector2(UnityEngine.Random.Range(-390f, 390f), 250), new Vector2(46, 34));
                    spam.Add(e.rectTransform);
                    spamV.Add(new Vector2(UnityEngine.Random.Range(-60f, 60f), -UnityEngine.Random.Range(260f, 420f)));
                }
            }
            for (int i = spam.Count - 1; i >= 0; i--)
            {
                var sp = spam[i];
                sp.anchoredPosition += spamV[i] * dt;
                sp.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((t + i) * 6) * 18);
                if (sp.anchoredPosition.y < -250) { Destroy(sp.gameObject); spam.RemoveAt(i); spamV.RemoveAt(i); }
            }
            if (Game.auto && !shot && spamT > 0 && spam.Count > 10) { shot = true; Game.I.Shot("kucuk_yazi"); }
            msgT -= dt;
            if (msgT <= 0 && res < 0) msg.text = "";
            yield return null;
        }
        Destroy(bg);
        Debug.Log("OFIS kucuk yazi " + (res == 1 ? "bulundu" : "kapatildi"));
        done(res == 1);
    }
}
