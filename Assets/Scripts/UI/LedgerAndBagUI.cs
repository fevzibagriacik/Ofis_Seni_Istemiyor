using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Canta (Tab): esyalar ve jokerler; Demirbas Defteri (8 ana kayit + ek notlar); belge penceresi.

public partial class UI
{
    // =====================================================================================
    // ---------- canta: esyalar + kisa aciklama ----------
    bool invOpen;
    public static bool InvOpen => I && I.invOpen;

    struct ItemInfo { public string sprite, name, desc; public Func<string> doc; public Action use; }

    static List<ItemInfo> OwnedItems()
    {
        var g = Game.I;
        var L = new List<ItemInfo>();
        void Add(bool has, string s, string n, string d, Func<string> doc = null) { if (has) L.Add(new ItemInfo { sprite = s, name = n, desc = d, doc = doc }); }
        bool gun1 = g.level != null && g.level.name == "Gun1";
        Add(true, "mazeret", $"Mazeret  {g.ammo}/{Game.MaxAmmo}", "F: at. Toplantı davetini ve \"Bir dakikan var mı?\"cıyı savuşturur. Kaçamazsın, atarsın.");
        Add(true, "atas0", $"Ataş  {g.atasCep}", "Kilit, reset deliği, sıkışan tel, kamera kutusu... Ofiste her şey ataşla çözülür.");
        if (g.joker > 0) L.Add(new ItemInfo { sprite = "joker_ipucu", name = $"Mini Oyun Jokeri  ×{g.joker}", desc = "Muhasebe, İK bandı, Genel Müdür takvimi: H ile ipucu ya da 1 hata affı." });
        if (g.termos > 0) L.Add(new ItemInfo { sprite = "joker_termos", name = $"Kahve Termosu  ×{g.termos}", desc = "Tıkla ya da C: iç. 15 sn hız ve yüksek zıplama.", use = () => g.DrinkTermos() });
        Add(g.koli, "koli_ikon", "Ret mektubu kolisi", "1.204 mektup. Elin dolu: sandalye itilmez, kart okutulmaz.");
        Add(gun1 && !g.dolmaDone, "sefer_tasi", "Annemin dolması", "Soğuk. Annem ısıtmamı istiyor. Kırk tane, saymış.");
        Add(gun1 && g.dolmaDone && !g.muhFed, "sefer_tasi", "Ilık dolma", "Mikrodalgadan. Kokusu bütün mutfağı sardı. Paylaşılır.");
        Add(g.dolmaYarim, "yarim_dolma", "Yarım dolma", "Muhasebe yarısını yedi. Kalanı ılık. Aç birine iyi gelir.");
        Add(g.cay, "cay_bardak", "Tavşan kanı çay", "Dökmeden, soğutmadan götür.");
        Add(g.kart, "ziyaretci", "Ziyaretçi kartı", "Turnikeyi açar. Stajyer kartı \"3 iş günü\".");
        Add(g.kupon, "kupon", "Kahve kuponu", "Makine yine sayar ama itiraz etmez.");
        Add(g.cikolata, "cikolata", "Çikolata", "Otomattan, sallanarak. Kıdemli çikolatayı sever.");
        Add(g.bardak && !g.su, "bardak", "Zimmetli bardak", "Demirbaş 0203. Muhasebe'den, imzayla. Su doldurulur.");
        Add(g.su, "su_bardak", "Su", "Zimmetli bardakta. Kurumuş bitkiye.");
        Add(g.buyutec, "buyutec", "Büyüteç", "Muhasebe'nin. Q: aç/kapa. Küçük yazıyı ve etiketleri okur.");
        Add(g.form, "form_sayfa", "İmza Talep Formu", "Buruşuk. Ekip Lideri'ne.");
        Add(g.dosya, "dosya_ikon", "Personel dosyan", "Sicil 0112. Kenarında \"REZERVE\" damgası var. Ne için?");
        Add(g.randevu, "randevu_kart", "Randevu kartı", "Genel Müdür. 5 dakika. Asansörde.");
        Add(g.defterSayfa, "defter_sayfa", "Defter sayfası", "Murat'tan. Demirbaş defterinden yırtılmış. Tıkla: oku.", () => Levels.DefterSayfa);
        Add(g.defter, "defter", "Sayım listesi", "Şirketin resmî sayım kaydı. Tıkla: oku. (Kendi defterin: Demirbaş Defteri sekmesi)", () => Levels.DefterText());
        return L;
    }

    void InvTick()
    {
        var g = Game.I;
        if (invOpen || paused || g == null) return;
        if (!GameInput.InventoryPressed()) return;
        if (Game.auto || g.level == null || !g.showStats || g.locked > 0 || g.level.done || !Player.I || Player.I.dead) return;
        StartCoroutine(Inventory());
    }

    // Canta iki sekme: 0 Canta & Jokerler, 1 Demirbas Defteri. A/D ya da sekmeye tikla; Tab / Esc kapatir.
    static int invTab;
    public static readonly (string id, string line)[] ExtraNotes = {
        ("et_0001", "DMB-0001 · Kurucu · 1979  →  Makam koltuğu. \"Hâlâ buradayım.\""),
        ("et_0007", "DMB-0007 · Remzi Ç. · Muhasebe · 1987  →  Bodrumdaki eski kahve makinesi"),
        ("et_0012", "DMB-0012 · Ayten H. · Çay ocağı · 2009  →  Su sebili"),
        ("et_sekreter", "DMB-0074 · Sevim A. · Sekreter · 2013  →  Yönetim katı sekreter masası"),
    };

    public IEnumerator Inventory()
    {
        var g = Game.I;
        invOpen = true; g.locked++;
        GameObject dim = null;
        Action after = null;   // cantadan kullanilan esya: canta kapaninca (kilit kalkinca) calisir
        try
        {
            Sfx.Play("kagit", .45f);
            var b = Box(root, new Color(0, 0, 0, .6f)); Stretch(b.rectTransform); b.transform.SetAsLastSibling();
            dim = b.gameObject;
            const float W = 1080, H = 640;
            var pan = Panel(b.transform, Navy);
            Place(pan.gameObject, Mid, Mid, new Vector2(0, 6), new Vector2(W, H));
            var hint = Txt(pan.transform, "A / D: sekme    Tab / Esc: kapat", 19, new Color(1, 1, 1, .6f), TextAnchor.UpperRight);
            Place(hint.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(420, 28));
            var tabs = new Image[2];
            string[] tabName = { "ÇANTA & JOKERLER", $"DEMİRBAŞ DEFTERİ  {g.CoreLedgerCount()}/8" };
            for (int i = 0; i < 2; i++)
            {
                tabs[i] = Panel(pan.transform, new Color(.16f, .18f, .32f));
                Place(tabs[i].gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + i * 330, -12), new Vector2(320, 48));
                var tt = Txt(tabs[i].transform, tabName[i], 24, Color.white, TextAnchor.MiddleCenter, true);
                Stretch(tt.rectTransform, i == 1 ? 46 : 8, 0, 8, 0);
            }
            Icon(tabs[1].transform, "defter_kitap", new Vector2(-128, 0), new Vector2(34, 34), Mid);
            var page = new GameObject[2];
            var docBtns = new List<(RectTransform, Func<string>, string, Action)>();
            // --- sayfa 0: canta ---
            page[0] = Make("Canta", pan.transform); Stretch((RectTransform)page[0].transform);
            var items = OwnedItems();
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float x = (i % 2 == 0) ? -265 : 265, y = H / 2 - 112 - (i / 2) * 88;
                var row = Panel(page[0].transform, new Color(.16f, .18f, .32f));
                var rr = Place(row.gameObject, Mid, Mid, new Vector2(x, y), new Vector2(516, 80));
                var slot = Panel(row.transform, new Color(.10f, .11f, .22f));
                Place(slot.gameObject, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, 0), new Vector2(62, 62));
                Icon(slot.transform, it.sprite, Vector2.zero, new Vector2(42, 42), Mid);
                var nm = Txt(row.transform, it.name, 22, Color.white, TextAnchor.UpperLeft, true);
                Place(nm.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -5), new Vector2(420, 28));
                var ds = Txt(row.transform, it.desc, 17, new Color(.82f, .86f, .96f), TextAnchor.UpperLeft);
                Place(ds.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -31), new Vector2(424, 46));
                ds.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (it.doc != null || it.use != null) docBtns.Add((rr, it.doc, it.name, it.use));
            }
            // --- sayfa 1: Demirbas Defteri (8 ana kayit + ek notlar) ---
            page[1] = Make("Defter", pan.transform); Stretch((RectTransform)page[1].transform);
            for (int i = 0; i < Levels.Ledger.Length; i++)
            {
                var e = Levels.Ledger[i];
                bool known = g.clues.Contains("et_" + e.no);
                float x = (i % 2 == 0) ? -265 : 265, y = H / 2 - 112 - (i / 2) * 88;
                var row = Panel(page[1].transform, known ? new Color(.95f, .92f, .82f) : new Color(.16f, .18f, .32f));
                Place(row.gameObject, Mid, Mid, new Vector2(x, y), new Vector2(516, 80));
                var l1 = Txt(row.transform, known ? $"DMB-{e.no} · {e.name}" : "???", 22, known ? new Color(.55f, .18f, .2f) : new Color(1, 1, 1, .55f), TextAnchor.UpperLeft, !known);
                Place(l1.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -5), new Vector2(490, 28));
                var l2 = Txt(row.transform, known ? $"{e.job}  →  {e.obj}\n\"{e.quirk}\"" : "Henüz incelenmedi (Büyüteçle eşyalara bak)", 17, known ? Ink : new Color(.7f, .74f, .86f), TextAnchor.UpperLeft);
                Place(l2.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -31), new Vector2(490, 46));
                l2.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var ekT = Txt(page[1].transform, "Ek Notlar", 22, Yellow, TextAnchor.UpperLeft, true);
            Place(ekT.gameObject, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 112), new Vector2(400, 28));
            var ek = new System.Text.StringBuilder();
            foreach (var (id, line) in ExtraNotes) if (g.clues.Contains(id)) ek.Append(line).Append('\n');
            var ekB = Txt(page[1].transform, ek.Length > 0 ? ek.ToString().TrimEnd() : "Ek not yok. Başka eşyaların da etiketi olabilir.", 17, new Color(.82f, .86f, .96f), TextAnchor.UpperLeft);
            Place(ekB.gameObject, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 18), new Vector2(1020, 92));
            ekB.horizontalOverflow = HorizontalWrapMode.Wrap;

            int tab = Mathf.Clamp(invTab, 0, 1);
            void Show()
            {
                for (int i = 0; i < 2; i++)
                {
                    page[i].SetActive(i == tab);
                    tabs[i].color = i == tab ? new Color(.30f, .36f, .62f) : new Color(.12f, .13f, .24f);
                    tabs[i].GetComponentInChildren<Text>().color = i == tab ? Yellow : new Color(1, 1, 1, .7f);
                }
                invTab = tab;
            }
            Show();
            StartCoroutine(Pop(pan.transform));
            if (Game.auto)
            {
                for (int k = 0; k < 2; k++) { tab = k; Show(); yield return new WaitForSecondsRealtime(.35f); Game.I.Shot(k == 0 ? "canta" : $"demirbas_defteri_{g.CoreLedgerCount()}"); }
            }
            else
            {
                yield return null;
                while (true)
                {
                    if (GameInput.KeyDown(KeyCode.Tab) || GameInput.KeyDown(KeyCode.I) || GameInput.KeyDown(KeyCode.Escape)) break;
                    int prev = tab;
                    if (GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.LeftArrow)) tab = 0;
                    if (GameInput.KeyDown(KeyCode.D) || GameInput.KeyDown(KeyCode.RightArrow)) tab = 1;
                    bool closeNow = false;
                    if (GameInput.MouseDown(0))
                    {
                        for (int i = 0; i < 2; i++) if (Over(tabs[i].rectTransform)) tab = i;
                        if (tab == 0 && prev == 0)
                            foreach (var (r, doc, nm, use) in docBtns)
                                if (Over(r))
                                {
                                    if (use != null) { after = use; closeNow = true; break; }
                                    dim.SetActive(false); yield return Doc(nm.ToUpperInvariant(), doc(), null); if (dim) dim.SetActive(true); break;
                                }
                    }
                    if (closeNow) break;
                    if (tab != prev) { Sfx.Play("blip", .3f); Show(); }
                    yield return null;
                }
            }
            Sfx.Play("sec", .35f);
        }
        finally
        {
            if (dim) Destroy(dim);
            invOpen = false; g.locked = Mathf.Max(0, g.locked - 1);
            pauseFreeFrame = Time.frameCount + 1;
        }
        after?.Invoke();
    }

    // =====================================================================================
    // ---------- belge penceresi (dolaptan cikan kart, defter sayfasi) ----------
    public IEnumerator Doc(string title, string body, string photo, string stampText = null)
    {
        var b = Box(root, new Color(.02f, .02f, .05f, .72f)); Stretch(b.rectTransform); b.transform.SetAsLastSibling();
        var paper = Panel(b.transform, Paper);
        Place(paper.gameObject, Mid, Mid, new Vector2(0, 10), new Vector2(820, 470));
        var head = Panel(paper.transform, new Color(.42f, .26f, .52f));
        Place(head.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(804, 56));
        var ht = Txt(head.transform, title, 28, Color.white, TextAnchor.MiddleLeft, true);
        Stretch(ht.rectTransform, 20, 0, 20, 0);
        float tx = 34;
        if (photo != null)
        {
            var fr = Panel(paper.transform, new Color(.3f, .32f, .42f));
            Place(fr.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -86), new Vector2(150, 150));
            Icon(fr.transform, photo, Vector2.zero, new Vector2(130, 130), Mid);
            tx = 204;
        }
        var bt = Txt(paper.transform, body, 24, Ink, TextAnchor.UpperLeft);
        Place(bt.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(tx, -84), new Vector2(800 - tx - 30, 330));
        bt.horizontalOverflow = HorizontalWrapMode.Wrap;
        var cl = Txt(paper.transform, "Space: kapat", 19, new Color(.4f, .4f, .5f), TextAnchor.LowerRight);
        Stretch(cl.rectTransform, 20, 14, 24, 0);
        if (stampText != null)
        {
            var st = Txt(paper.transform, stampText, 46, new Color(.75f, .12f, .14f, .9f), TextAnchor.MiddleCenter);
            st.horizontalOverflow = HorizontalWrapMode.Overflow;
            var so = st.gameObject.AddComponent<Outline>(); so.effectColor = new Color(.75f, .12f, .14f, .9f);
            Place(st.gameObject, Mid, Mid, new Vector2(140, -130), new Vector2(600, 70));
            st.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
        }
        StartCoroutine(Pop(paper.transform));
        Sfx.Play("kagit", .5f);
        yield return null;
        float t = 0;
        if (Game.auto) { yield return new WaitForSecondsRealtime(.5f); Game.I.Shot("belge_" + title.Split(' ')[0]); }
        else while (!(t > .35f && Adv())) { t += Time.unscaledDeltaTime; yield return null; }
        Sfx.Play("sec", .35f);
        Destroy(b.gameObject);
        yield return null;
    }
}
