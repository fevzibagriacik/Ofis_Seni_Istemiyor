using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Prolog bolumleri: Deniz'in odasi ve Kariyer Portali (sifre, captcha, CV yukleme, aile balonu).

public static partial class Levels
{
    // ================= PROLOG 1: ODA =================
    public static Level Oda()
    {
        var L = new Level("Oda", "Prolog · Deniz'in odası", 22, 10);
        L.top = "t_ahsap_ust"; L.fill = "t_ahsap";
        L.Fill(0, 21, 0, 1, '#');
        L.Build();
        L.Sky("bg_oda_gok");
        L.Deco("pencere_gece", 8, 4.2f, -8);
        L.Deco("poster", 13, 4.6f, -8);
        L.Deco("yatak", 3.5f, 2, 2);
        L.Deco("bitki", 20.6f, 2, 2);
        L.spawn = new Vector2(6, 2);

        L.Sign("kapi_oda", 1.2f, 2, null, "Kapı",
            "Annem|Staj bulmadan çıkma. Yemek soğuyor.",
            "Deniz|Bu ikisi çelişiyor anne.");

        var laptop = L.Deco("masa_laptop", 16, 2, 3);
        L.Label(laptop.gameObject, "Laptop · 37 sekme", 1.6f);
        Interact.Add(laptop.gameObject, "Laptopu aç", () => Laptop(L), 2.3f, true);
        return L;
    }

    static IEnumerator Laptop(Level L)
    {
        yield return UI.I.Talk(
            "Deniz|\"Kolay Başvur\". Tek tık. Ne olabilir ki?",
            "Anlatıcı|Kolay değildi.");
        Sfx.Play("trambolin", .6f);
        View.I.Shake(.15f, .5f);
        L.done = true;
    }

    // ================= PROLOG 2: KARIYER PORTALI =================
    // Hesap duvarlari mini gorev: 1) sifre parcalarini topla, 2) kacan "robot degilim" kutusunu yakala,
    // 3) CV yuklenirken pedin ustunde kal (ret zarflarindan ziplayarak kac).
    public static Level Portal()
    {
        var L = new Level("Portal", "Prolog · Kariyer Portalı", 98, 16);
        L.top = "t_kagit_ust"; L.fill = "t_kagit"; L.slab = "t_form";
        L.inkMsg = "CV'n ıslandı. Not ortalaman da.";
        L.Fill(0, 97, 0, 1, '~');
        L.Fill(0, 6, 0, 3, '#');
        L.Fill(27, 44, 0, 3, '#');
        L.Fill(48, 70, 0, 3, '#');
        L.Fill(74, 97, 0, 3, '#');
        // gorev 020: IK inceleme alaninda iki alcak kacinma rafi (tek yonlu; zemin ayak 4, raflar ayak 5).
        L.Fill(57, 59, 4, 4, '=');
        L.Fill(64, 66, 4, 4, '=');
        L.Build();
        L.Sky("bg_portal_gok");
        L.Layer("bg_cizgi", new Vector2(-10, -2), new Vector2(130, 24), new Vector2(.25f, .25f), -90);
        L.spawn = new Vector2(2.5f, 4);
        L.Flag(4.5f, 4);

        // Kolay Basvur kartlari: 4. kart sahte (ustune basinca duser)
        float[,] cards = { { 9.5f, 5 }, { 14.5f, 6 }, { 19.5f, 5 }, { 24.5f, 6 } };
        for (int i = 0; i < 4; i++)
        {
            var sr = L.Deco("kart", cards[i, 0], cards[i, 1] - .75f, 4);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3, .3f); col.offset = new Vector2(0, .6f); col.usedByEffector = true;
            var e = sr.gameObject.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 170;
            L.Label(sr.gameObject, i == 3 ? "1.204 başvuru" : "Kolay Başvur", 1.0f, 16, i == 3 ? new Color(1f, .75f, .75f) : (Color?)null);
            if (i == 3) GhostCard.Add(sr.gameObject);
        }

        // 1) Sifre: 4 parca kartlarin ustunde
        L.Flag(28.5f, 4);
        var g1 = Gate.Add(L, 31, "Şifre: _ _ _ _");
        string[] part = { "A", "7", "#", ":(" };
        Vector2[] pp = { new Vector2(9.5f, 5.7f), new Vector2(14.5f, 8.0f), new Vector2(19.5f, 5.7f), new Vector2(24.5f, 6.7f) };
        bool[] got = new bool[4];
        int n1 = 0;
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            Pickup.Add(L.R, "sifre" + i, pp[i], () =>
            {
                got[k] = true; n1++;
                string s = "Şifre:";
                for (int j = 0; j < 4; j++) s += " " + (got[j] ? part[j] : "_");
                g1.Text(s);
                if (k == 3) UI.I.Toast("Parça: 1 hayal kırıklığı", 2.5f, UI.Blue);
                if (n1 < 4) UI.I.Goal($"Şifre parçalarını topla ({n1}/4)");
                else
                {
                    g1.Open();
                    UI.I.Toast("Şifre kabul. Asla hatırlamayacaksın.", 3f, UI.Green);
                    UI.I.Goal("Robot olmadığını kanıtla.");
                }
            });
        }

        var z1 = Art.Put("zarf0", new Vector2(37, 4.3f), 9, L.R);
        Anim.Add(z1, Art.Frames("zarf", 2), 5);
        Mover.Add(z1.gameObject, new Vector2(37, 4.2f), new Vector2(37, 8.2f), 2.6f, .5f);
        var c1 = z1.gameObject.AddComponent<BoxCollider2D>(); c1.isTrigger = true;
        Hazard(z1.gameObject, "\"Sizi aday havuzumuzda tutacağız.\"");

        // 2) Ben robot degilim kutusu
        var g2 = Gate.Add(L, 42, "Robot musun?");
        Captcha.Add(L.R, 39.5f, 4, 31.7f, 41.2f, () =>
        {
            g2.Open();
            UI.I.Goal("CV'ni yükle.");
        });

        // 3) CV yukleme pedi
        L.Flag(49.5f, 4);
        var g3 = Gate.Add(L, 52, "CV gerekli");
        var cvPad = UploadPad.Add(L, 48.4f, 51.2f, 4, 52, () =>
        {
            g3.Open();
            UI.I.Goal("İK inceliyor: 15 sn (Alandan ayrılma!)");
        });
        L.onRespawn += cvPad.ResetUpload;   // olunce CV yuklemesi bastan

        // 4) IK inceleme: alana girince 15 sn hayatta kal. Anne Balonu iter, ret zarflari ucar; sure bitince kapi acilir.
        var g4 = Gate.Add(L, 70, "İK İnceliyor: 15 sn");
        HrReview.Strip(L.R, 54f, 69.5f, 4.02f, new Color(1f, .86f, .3f, .9f));   // alan sinirini gosteren ince sari serit
        var areaSign = new GameObject("IK_Alan_Etiketi"); areaSign.transform.SetParent(L.R, false);
        areaSign.transform.position = new Vector2(55.2f, 4f);
        L.Label(areaSign, "İNCELEME ALANI →", 2.3f, 16, UI.Yellow);

        var z2 = Art.Put("zarf0", new Vector2(59, 4.35f), 9, L.R);
        Anim.Add(z2, Art.Frames("zarf", 2), 5);
        Mover.Add(z2.gameObject, new Vector2(58, 4.35f), new Vector2(68, 4.35f), 2.4f, .3f);
        var c2 = z2.gameObject.AddComponent<BoxCollider2D>(); c2.isTrigger = true;
        Hazard(z2.gameObject, "\"Başka bir adayla ilerliyoruz.\" Adayın adı: Yapay Zekâ.");

        var aile = Aile.Add(L.R, new Rect(53, 3, 19, 12), new[] {
            "Staj buldun mu?",
            "Komşunun oğlu NASA'da staj bulmuş. Ay'da.",
            "Dayın \"biz stajsız çalıştık\" diyor. Dayın çalışmadı.",
            "Teyzen sordu ne iş yapıyorsun diye. \"Başvuru\" dedim.",
            "Yemek soğudu. Ben de.",
            "CV'ne \"bulaşık makinesini boşaltır\" yaz.",
            "LinkedIn'de seni beğendim. 3 kere.",
            "Kuzenin yüksek lisansa başlamış. Sen?",
            "Ahmet amcanın şirketinde staj varmış. Şirket yokmuş.",
            "İş görüşmesinde gülümse. Ama çok değil.",
            "Babana sordum. O da bilmiyor staj ne.",
            "Kahvaltı ettin mi? Staj buldun mu? Sırayla cevapla.",
            "Mavi tik gördüm. Neden cevap yok?",
            "Gece 3'te başvuru yapılmaz. Uyu!",
            "Kombiyi kapattın mı?",
            "Komşu \"Hâlâ mı arıyor?\" dedi. Ne diyeyim?",
            "Bayramda soracaklar. Hazırlıklı ol.",
            "Sen küçükken bilgisayarı çok severdin. Bak işte.",
            "Ceket giy. Online da olsa.",
            "Staj buldun mu? Bulunca söyle. Bulmadan da söyle." });
        aile.firstDelay = .6f; aile.gapMin = 1.8f; aile.gapMax = 2.5f;
        HrReview.Add(L, g4, z2.gameObject, aile);

        L.Flag(75.5f, 4);
        L.Sign("not", 77.5f, 4, "İlan", "Oku",
            "İlan|Stajyer aranıyor: 5 yıl deneyim, 3 dil, 0 maaş beklentisi.",
            "Deniz|Sıfır maaş kısmında çok iyiyim.");

        var send = L.Deco("gonder", 82, 4, 4);
        L.Label(send.gameObject, "GÖNDER", 1.2f, 24, Color.white);
        Interact.Add(send.gameObject, "Başvuruyu gönder", () => Send(L, send.gameObject), 2.2f, true);

        var spam = new GameObject("Spam"); spam.transform.SetParent(L.R, false); spam.transform.position = new Vector2(93, 7.5f);
        L.Label(spam, "Spam klasörü", 0, 20, new Color(.75f, .75f, .8f));

        // koleksiyon
        L.Atas(12f, 7.6f); L.Atas(36.2f, 9.2f); L.Atas(46f, 6.6f); L.Atas(65f, 6.8f); L.Atas(86.5f, 4.6f);
        L.Ammo(54.5f, 4.6f);   // anneyi F ile 6 sn susturmak icin
        return L;
    }

    static IEnumerator Send(Level L, GameObject btn)
    {
        var p = Player.I;
        yield return UI.I.Talk("Deniz|Gönderiyorum. Bu sefer oldu.");
        btn.GetComponent<SpriteRenderer>().color = new Color(.7f, .7f, .7f);
        p.rb.bodyType = RigidbodyType2D.Kinematic;
        Vector2[] pts = { p.rb.position, new Vector2(85, 4), new Vector2(88.5f, 4), new Vector2(92, 4) };
        string[] msgs = { "Başvurunuz alındı.", "550 aday arasında...", "...Spam'e düştü." };
        for (int i = 1; i < pts.Length; i++)
        {
            Art.Put("trambolin", pts[i], 3, L.R);
            UI.I.Toast(msgs[i - 1], 3f, UI.Blue);
            Sfx.Play("trambolin", .6f, .05f);
            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime / .8f;
                Vector2 q = Vector2.Lerp(pts[i - 1], pts[i], t) + Vector2.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * (3.5f + i);
                p.rb.position = q; p.transform.position = q;
                yield return null;
            }
        }
        p.rb.bodyType = RigidbodyType2D.Dynamic;
        p.rb.linearVelocity = Vector2.zero;
        Sfx.Play("inis", .5f);
        yield return new WaitForSeconds(.4f);
        var mail = L.Deco("mail", 94.5f, 4, 4);
        L.Label(mail.gameObject, "1 yeni e-posta (spam)", .9f, 18, UI.Yellow);
        Interact.Add(mail.gameObject, "Oku", () => Mail(L), 1.7f, true);
        Sfx.Play("bildirim", .6f);
    }

    static IEnumerator Mail(Level L)
    {
        yield return UI.I.Talk(
            "E-posta|TEBRİKLER!!! Staja KABUL EDİLDİNİZ (dolandırıcılık değildir)",
            "Deniz|Spam'de ama... gerçek gibi.",
            "Anlatıcı|Gerçekti. Ekinde bir sözleşme vardı.");
        Sfx.Play("jingle_imza", .6f);
        L.done = true;
    }

    static void Hazard(GameObject g, string msg)
    {
        var z = g.AddComponent<Zone>();
        z.enter = p => { if (Game.I.locked == 0) Game.I.Kill(msg, "Ret zarfı çarptı"); };
    }
}
