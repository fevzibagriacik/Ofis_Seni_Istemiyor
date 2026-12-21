using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Gun 1 lobi olaylari: resepsiyon, turnike, fotokopi, kahve, kagit top, Sadik, cay ve dolma.

public static partial class Levels
{
    // Resepsiyon zili: kart yoksa mini oyun (st[0]: tanisildi mi, st[1]: sohbet sirasi).
    static readonly string[][] RecChat = {
        new[] { "Resepsiyon|Fikret'i gördün mü? Masadaki bitki. Bugün neşeli." },
        new[] { "Resepsiyon|Annem bugün üç kere aradı. Normalde beş.", "Resepsiyon|Merak ediyorum, iyi mi." },
        new[] { "Resepsiyon|Ben çay insanıyım.", "Resepsiyon|Kahve makinesine selam vermem. O da vermez." },
        new[] { "Resepsiyon|Dokuz yıldır bu masadayım.", "Deniz|Hiç kalkmadın mı?", "Resepsiyon|Kalktım. Bir kere. Zil çaldı." },
    };

    static IEnumerator Reception(Level L, SpriteRenderer rec, int[] st)
    {
        var g = Game.I;
        Sfx.Play("zil", .6f);
        yield return Rise(rec, 2.75f);
        if (g.cay && g.cayKind != 1)
        {
            // yanlis cay: resepsiyonist balonundaki rengi ister (tavsan kani)
            g.cay = false;
            yield return UI.I.Talk(g.cayKind == 0 ? "Resepsiyon|Bu su gibi. Ben tavşan kanı içerim." : "Resepsiyon|Bu katran. Tavşan kanı olacaktı.",
                "Deniz|(Kendisi içer.)");
            Debug.Log("OFIS resepsiyon cay reddetti tur=" + g.cayKind);
        }
        else if (g.cay)
        {
            // tavsan kani cay: resepsiyonist yumusar
            g.cay = false;
            Sfx.Play("cay", .5f);
            if (!g.kart)
            {
                yield return UI.I.Talk("Deniz|Size çay getirdim.",
                    "Resepsiyon|Bu... tavşan kanı mı?",
                    "Resepsiyon|Dokuz yıldır kimse bana çay getirmedi.",
                    "Resepsiyon|Al. Ziyaretçi kartı. Kimseye söyleme.");
                g.kart = true;
                Sfx.Play("kontrol", .6f);
                UI.I.Toast("+ Ziyaretçi kartı", 2.5f, UI.Green);
                Debug.Log("OFIS resepsiyon cay -> kart");
            }
            else
            {
                yield return UI.I.Talk("Resepsiyon|Çay mı? Bana mı?",
                    "Resepsiyon|Al bunu. Acil durum mazeretim: \"Çaydaydım.\"");
                int got = g.AddAmmo(1);
                UI.I.Toast(got > 0 ? "+1 mazeret: \"Çaydaydım.\"" : "Cebin dolu.", 2.5f, new Color(.30f, .40f, .55f));
            }
        }
        else if (g.kart)
        {
            yield return Seq(st, 1, RecChat, "Resepsiyon|Fikret bugün çok neşeli. Değil mi Fikret?");
        }
        else
        {
            if (st[0] == 0)
            {
                st[0] = 1;
                yield return UI.I.Talk("Resepsiyon|(Telefonda) ...çay bile içemedim anneciğim. Bir saniye.",
                    "Resepsiyon|Kart mı? Sıra var.",
                    "Deniz|Kimse yok ki.",
                    "Resepsiyon|Telefondakiler sırada.",
                    "Deniz|(Kart masada duruyor. Telefona dalınca...)");
            }
            g.AddNeed("kart", () => "Ziyaretçi kartı bul.", () => Game.I.kart || (Player.I && Player.I.rb.position.x > 21f));
            int r = 2;
            yield return UI.I.ReceptionGame(x => r = x);
            Debug.Log("OFIS resepsiyon oyun=" + r);
            if (r == 0)
            {
                g.kart = true;
                Sfx.Play("kontrol", .6f);
                UI.I.Toast("+ Ziyaretçi kartı", 2.5f, UI.Green);
                yield return UI.I.Talk("Deniz|(Ziyaretçi kartı cebimde. Stajyer kartı \"3 iş günü\".)",
                    "Resepsiyon|(Telefonda) ...yok anneciğim, kimse kart istemedi.");
            }
            else if (r == 3)
            {
                rec.sprite = Art.S("resepsiyonist1");
                yield return UI.I.Talk("Resepsiyon|Sıradaki! ...Telefondaki.");
            }
            else if (r == 1)
            {
                rec.sprite = Art.S("resepsiyonist1");
                bool coming = false;
                foreach (var d in L.R.GetComponentsInChildren<Davet>()) if (d.life > 0) coming = true;
                if (coming) yield return UI.I.Talk("Resepsiyon|Güvenlik zaten yolda!");
                else
                {
                    yield return UI.I.Talk("Resepsiyon|GÜVENLİK! ...Yani, Toplantı Daveti!");
                    Sfx.Play("alarm", .5f);
                    var d = Davet.Add(L.R, new Vector2(14.5f, 5.5f), new Vector2(9f, 4f), new Vector2(19f, 5f), Invites);
                    d.life = 12f; d.speed = 3f;
                    Puff.Spawn(new Vector2(14.5f, 5.5f), 8, L.R, new Color(1f, .8f, .8f));
                }
            }
        }
        yield return Rise(rec, 1.9f);
        rec.sprite = Art.S("resepsiyonist0");
    }

    // Turnike: ziyaretci kartiyla bir kez acilir, cam bariyer kalkar.
    static IEnumerator Turnstile(GameObject bar, SpriteRenderer glass)
    {
        if (!Game.I.kart)
        {
            Game.I.AddNeed("kart", () => "Ziyaretçi kartı bul.", () => Game.I.kart || (Player.I && Player.I.rb.position.x > 21f));
            yield return UI.I.Talk("Turnike|Bip. Kart 3 iş gününde tanımlanır.", "Deniz|Staj 20 gün. 3'ü kapıda mı?", "Turnike|Bip.");
            yield break;
        }
        if (!bar.activeSelf) { yield return UI.I.Talk("Turnike|Bip. Hâlâ ziyaretçi."); yield break; }
        Sfx.Play("kontrol", .6f);
        yield return UI.I.Talk("Turnike|Bip! Hoş geldiniz, ZİYARETÇİ.", "Deniz|Stajyerim ben.", "Turnike|Bip. Ziyaretçi.");
        Sfx.Play("kapi_acil", .6f);
        bar.SetActive(false);
        Vector2 p0 = glass.transform.position;
        for (float t = 0; t < .5f; t += Time.deltaTime)
        {
            glass.transform.position = p0 + Vector2.up * t * t * 24;
            glass.color = new Color(1, 1, 1, 1 - t / .5f);
            yield return null;
        }
        glass.gameObject.SetActive(false);
        Debug.Log("OFIS turnike acildi");
    }

    static IEnumerator Copier(Level L, Vector2 at, bool first)
    {
        Sfx.Play("fotokopi", .6f);
        if (first) yield return UI.I.Talk("Deniz|Yüzümü taradım. Neden yaptım bunu?");
        else yield return new WaitForSeconds(.5f);
        if (Kopya.all.Count >= 2) { yield return UI.I.Talk("Fotokopi|Toner bitti. Kopyalarınız yeterli."); yield break; }
        Sfx.Play("kopya", .6f);
        Kopya.Spawn(L.R, at + new Vector2(.9f, 0), 17.4f, 33.6f, 1);
    }

    static IEnumerator Coffee(SpriteRenderer machine)
    {
        var g = Game.I;
        if (g.kahve == 0)
        {
            g.kahve = 1;
            yield return UI.I.Talk("Kahve makinesi|Bzzt. Günlük hak: 1/1.");
            Player.I.kafeinT = 12f;
            Sfx.Play("kafein", .6f);
            View.I.Shake(.06f, .4f);
            UI.I.Toast("KAFEİN!", 2.5f, new Color(.45f, .30f, .18f));
            yield return UI.I.Talk("Deniz|Kalbim 200 atıyor. Uçabilirim sanki.");
            Leak(machine, "412...");
        }
        else if (g.kupon)
        {
            // Kidemli'nin kuponu: makine sayar ama itiraz etmez
            g.kupon = false; g.kahve++;
            yield return UI.I.Talk("Deniz|Bir tane daha? Kuponum var.", "Kahve makinesi|...Bzzt. Kupon geçerli. (Sayıyor.)");
            Player.I.kafeinT = 12f;
            Sfx.Play("kafein", .6f);
            View.I.Shake(.06f, .4f);
            UI.I.Toast("KAFEİN! (kuponlu)", 2.5f, new Color(.45f, .30f, .18f));
        }
        else
        {
            yield return UI.I.Talk("Deniz|Bir tane daha?", "Kahve makinesi|Hayır.");
            g.Kill("Madde 2: Günde 1 kahve. Makine saydı.", "Kahve makinesi kuralı uyguladı");
        }
    }

    // ---------- v6: once ihtiyac. Her mini oyun oyuncunun takildigi bir seyi cozer ----------
    // Kagit top: koli dolusu ret mektubunu cope at (3 basket). Ilk basketten sonra kutu kacmaya baslar.
    // Basketler yarim kalsa da korunur (st[0]). Koli bitince Deniz hafifler.
    static IEnumerator PaperToss(SpriteRenderer bin, int[] st)
    {
        var g = Game.I;
        if (!g.koli) { yield return UI.I.Talk("Çöp kutusu|(Seni izliyor.)"); yield break; }
        if (st[1] == 0)
        {
            st[1] = 1;
            yield return UI.I.Talk("Deniz|1.204 ret mektubu. Hepsi \"ilginiz için teşekkürler\".");
        }
        int r = 0;
        yield return UI.I.PaperBall(st, x => r = x);
        Debug.Log($"OFIS kagit top oyun={r} basket={st[0]}");
        if (r == 1)
        {
            g.koli = false;
            bin.sprite = Art.S("cop_kutusu_teker");
            Sfx.Play("kontrol", .5f);
            UI.I.Toast("Koli boşaldı. Eller serbest.", 2.5f, UI.Green);
            yield return UI.I.Talk("Deniz|Hafifledim. Çöp kutusu küstü ama.");
            Leak(bin, "İçime atıyorum...");
        }
    }

    // Sadik, Kidemli'ye ulasti: Kidemli oturur, masasina doner, merdiveni birakir. Odul: kahve kuponu.
    static IEnumerator SadikHome(SpriteRenderer kid, Sadik sad)
    {
        var g = Game.I;
        sad.col.enabled = false;
        Sfx.Play("dogru", .5f);
        kid.sprite = Art.S("kidemli_idle0");
        yield return UI.I.Talk("Kıdemli|SADIK!",
            "Kıdemli|Üç yıl... Bir an bile şüphe etmedim.",
            "Kıdemli|Merdiven senin. Al, bir de kahve kuponu.");
        g.kupon = true;
        UI.I.Toast("+ Kahve kuponu", 2.5f, new Color(.55f, .42f, .2f));
        // Kidemli Sadik'a oturur, birlikte masaya kayarlar
        kid.sprite = Art.S("kidemli_otur");
        Vector2 a = sad.rb.position, b = new Vector2(6.4f, 2);
        Sfx.Play("tekerlek", .5f);
        for (float t = 0; t < 1.3f; t += Time.deltaTime)
        {
            Vector2 q = Vector2.Lerp(a, b, Mathf.SmoothStep(0, 1, t / 1.3f));
            sad.transform.position = q;
            kid.transform.position = q + new Vector2(.05f, 5f / 16);
            yield return null;
        }
        sad.transform.position = b; kid.transform.position = b + new Vector2(.05f, 5f / 16);
        g.sadikHome = true;
        Debug.Log("OFIS sadik eve dondu, merdiven acik");
        Leak(sad.GetComponent<SpriteRenderer>(), "Buradayım.");
    }

    // Cay ocagi: hangi cay? (resepsiyonistin balonundaki renk). Sonra bardak elde: dokmeden, sogutmadan resepsiyona.
    static IEnumerator Tea()
    {
        var g = Game.I;
        if (g.cay) { yield return UI.I.Talk("Deniz|Elimde zaten çay var."); yield break; }
        int k = -1;
        yield return UI.I.TeaPick(x => k = x);
        Debug.Log("OFIS cay secim=" + k);
        if (k < 0) yield break;
        g.cay = true; g.cayKind = k; g.cayLevel = 1f; g.cayHeat = 1f;
        Sfx.Play("cay", .6f);
    }

    // Mikrodalga: annemin dolmasi. Tabagi cevir, dort dolmayi ilik yap. Annem susar.
    static IEnumerator Dolma(int[] st)
    {
        var g = Game.I;
        if (g.dolmaDone) { yield return UI.I.Talk("Mikrodalga|(Hâlâ biber kokuyor. Bütün mutfak biliyor.)"); yield break; }
        int r = 0;
        yield return UI.I.Microwave(x => r = x);
        Debug.Log("OFIS dolma oyun=" + r);
        if (r == 1)
        {
            g.dolmaDone = true;
            UI.I.Mom("Ellerine sağlık bana. Ilık mı? Aferin. Paylaş ama, çok koydum.");
            UI.I.Toast("+ Ilık dolma", 2.5f, new Color(.25f, .5f, .3f));
            yield return UI.I.Talk("Deniz|Ilık dolma. Kokusu bütün mutfağı sardı.");
        }
        else if (r == 0) yield return UI.I.Talk("Deniz|Annem bilmesin.");
    }
}
