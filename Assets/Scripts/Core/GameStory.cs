using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hikaye akisi: Gun 2, Gun 3, son gun ve uc son (Kadro, Kendi Yolun, Pozisyon Doldu).

public partial class Game
{
    public bool lights, dosya, kidemliHelp, gpaHonest = true, gondolaUp, randevu;
    public FinalState ffs = new FinalState();
    public int ending;
    public int[] autoFinal;          // test: son formda verilecek cevaplar (-1 dogru, -2 reddet)
    bool retryFinal;
    static readonly string[] EndNames = { "Erken Uyku", "Kadro", "Kendi Yolun (Şirketi İfşa Ettin)", "Pozisyon Doldu" };

    void ResetStory()
    {
        lights = dosya = kidemliHelp = gondolaUp = randevu = false;
        gpaHonest = true;
        ffs = new FinalState();
        ending = 0;
        ResetV8();
    }

    // ---------- kaydet / kaldigin yerden ----------
    void SaveDay(int d)
    {
        if (auto) return;   // otomatik test oyuncunun kaydina dokunmaz
        PlayerPrefs.SetInt("ofis_gun", d);
        PlayerPrefs.SetInt("ofis_okudu", readContract ? 1 : 0);
        PlayerPrefs.SetInt("ofis_kidemli", kidemliHelp ? 1 : 0);
        PlayerPrefs.SetInt("ofis_durust", gpaHonest ? 1 : 0);
        PlayerPrefs.SetInt("ofis_kahve", kahve);
        PlayerPrefs.SetInt("ofis_ret", deaths);
        PlayerPrefs.SetInt("ofis_atas", atasTotal); PlayerPrefs.SetInt("ofis_atasmax", atasMaxTotal);
        SaveV8();
        PlayerPrefs.Save();
    }

    IEnumerator FromDay(int d)
    {
        readContract = PlayerPrefs.GetInt("ofis_okudu", 0) == 1;
        kidemliHelp = PlayerPrefs.GetInt("ofis_kidemli", 0) == 1;
        gpaHonest = PlayerPrefs.GetInt("ofis_durust", 1) == 1;
        kahve = PlayerPrefs.GetInt("ofis_kahve", 1);
        deaths = PlayerPrefs.GetInt("ofis_ret", 0);
        atasTotal = PlayerPrefs.GetInt("ofis_atas", 0); atasMaxTotal = PlayerPrefs.GetInt("ofis_atasmax", 0);
        LoadV8();
        signs = Mathf.Clamp(d - 1, 1, 3);
        ResetDayItems();
        yield return Story(d);
    }

    void ResetDayItems() { dosya = false; lights = false; gondolaUp = false; randevu = false; }

    IEnumerator Story(int from)
    {
        if (from <= 2) { yield return Gun2(); yield return DayEnd(2); }
        if (from <= 3) { yield return Gun3(); yield return DayEnd(3); }
        yield return FinalDay();
    }

    // ---------- Gun 2: Bodrum Arsiv ----------
    IEnumerator Gun2()
    {
        SaveDay(2);
        UI.I.Hud("", "");
        su = cikolata = form = kart = cay = kupon = koli = false; dolmaDone = true;
        Sfx.Music("muzik_arsiv");
        yield return UI.I.Card("GÜN 2", "Hedef: İK'nın imzası.", "Başla: Space");
        yield return Enter(Levels.Gun2(), "Bodrumdaki İK'dan imza al.", "muzik_arsiv");
        AddNeed("dosya", () => "Arşivden dosyanı bul.", () => dosya);
        yield return Lock(UI.I.Talk(
            "Ekip Lideri|İK imzası için personel dosyan lazım.",
            "Deniz|Dosyam nerede?",
            "Ekip Lideri|Arşivde. İK de bodrumda. Kolay gelsin.",
            "Deniz|Işıklar...?",
            "Ekip Lideri|(Telefonu kapattı.)"));
        while (!level.done) yield return null;
        yield return new WaitForSeconds(.4f);
    }

    // ---------- Gun 3: Yonetim Kati ----------
    IEnumerator Gun3()
    {
        SaveDay(3);
        UI.I.Hud("", "");
        dosya = false;
        Sfx.Music("muzik_lobi");
        yield return UI.I.Card("GÜN 3", "Hedef: Genel Müdür'ün imzası.", "Başla: Space");
        yield return Enter(Levels.Gun3(), "40. kattaki Genel Müdür'den imza al.", "muzik_lobi");
        yield return Lock(UI.I.Talk(
            "Deniz|Son imza. Genel Müdür. 40. kat.",
            "Deniz|Asansörle çıkarım. Ne olabilir ki?"));
        while (!level.done) yield return null;
        yield return new WaitForSeconds(.4f);
    }

    // ---------- Son gun: Kagit Dunyasi + Kadroya Gecis Formu ----------
    IEnumerator FinalDay()
    {
        SaveDay(4);
        bool first = true;
        while (true)
        {
            ffs = new FinalState(); ending = 0; retryFinal = false;
            signs = 3; dosya = randevu = false;
            UI.I.Hud("", "");
            Sfx.Music("muzik_oda");
            if (first) yield return UI.I.Card("SON GÜN", "Cuma 18:00 · Demirbaş Sayımı", "Başla: Space");
            yield return Enter(Levels.Sayim(!first), "Demirbaşları say.", "muzik_arsiv");
            // gorev 018: Demirbas Defteri 8/8 ise sayim zorunlu degil, merdiven basindaki masa hemen acilir
            bool full8 = CoreLedgerCount() >= 8;
            if (full8) Levels.OpenTableEarly(level);
            if (Levels.sayim.revealed) { mainGoal = full8 ? Levels.Goal8 : "Kadroya Geçiş Formu: merdiven başında."; UI.I.Goal(mainGoal); }
            AddNeed("sayim", () => $"Demirbaşları say: {Levels.SayimCount()}/{Levels.CoreCount}", () => Levels.sayim != null && Levels.sayim.revealed);
            if (first && full8)
                yield return Lock(UI.I.Talk(
                    "Hoparlör|Stajyer Deniz. Üç imzanız tamam.",
                    "Hoparlör|Kadroya geçmeden son görev: Cuma Demirbaş Sayımı.",
                    "Deniz|Sekiz eşyanın sekizini de zaten Demirbaş Defteri'ne kaydettim! Merdiven başındaki masaya gidip sözleşmeye yakından bakayım..."));
            else if (first)
                yield return Lock(UI.I.Talk(
                    "Hoparlör|Stajyer Deniz. Üç imzanız tamam.",
                    "Hoparlör|Kadroya geçmeden son görev: Cuma Demirbaş Sayımı. Eşyaları kontrol et (eksik kanıtları Q büyüteçle toplayabilirsin).",
                    "Deniz|Eşyaları sayacağım, sonra kadro. Kolay.",
                    "Hoparlör|Her demirbaşı kendi kaydıyla eşleştirin."));
            first = false;
            while (!level.done) yield return null;
            yield return new WaitForSeconds(.5f);
            yield return Ending(ending);
            if (!retryFinal) break;
        }
    }

    // ---------- sonlar ----------
    IEnumerator Ending(int e)
    {
        UI.I.Hud("", "");
        string body = "";
        Color col = new Color(.12f, .36f, .24f);
        if (e == 1)
        {
            Sfx.Music("muzik_son");
            yield return UI.I.Card("KADRO!", "Deniz kadroya geçti.\nDemirbaş No: 0112.", "Devam: Space", col, 1.2f);
            yield return EpilogKadro();
            body = "Deniz kadroya geçti. Yeri: Lobi, merdiven başı.\nHer Cuma 18:00'de sayılıyor. Hiç eksik çıkmadı.";
        }
        else if (e == 2)
        {
            Sfx.Music("muzik_son");
            yield return EpilogKendi();
            body = (kidemliHelp
                ? "Deniz ve Kıdemli \"Okuyan Stajyer\"i kurdu.\nİlk kurs: sözleşmeyi sonuna kadar okumak.\nSadık da ortak."
                : "Deniz reddetti ve eve yürüdü.\nO gece sayımda bir eksik vardı: 0112.")
                + "\nDemirbaş Defteri ertesi gün gazetedeydi: sekiz eşya, sekiz isim.";
        }
        else
        {
            col = new Color(.42f, .12f, .14f);
            Sfx.Music("muzik_oda");
            yield return UI.I.Card("POZİSYON DOLDU", "Üç hatalı form.\nYerine Murat alındı.", "Devam: Space", col, 1.2f);
            yield return EpilogDoldu();
            body = "Bir yıl sonra. Yine başvuru sezonu. 37 sekme.\nLobide yeni bir sandalye var: DMB-0112.";
        }
        Unload();
        showStats = false;
        int found = RecordEnding(e);
        int pick = 0;
        yield return UI.I.EndCard("SON: " + EndNames[e].ToUpper(), body + $"\n\nBulunan sonlar: {found}/4", col, r => pick = r);
        retryFinal = pick == 1;
    }

    static int testEnds;   // otomatik testte bulunan sonlar (kayda yazilmaz)
    int RecordEnding(int e)
    {
        int mask;
        if (auto) mask = testEnds |= 1 << e;
        else
        {
            mask = PlayerPrefs.GetInt("ofis_sonlar", 0) | (1 << e);
            PlayerPrefs.SetInt("ofis_sonlar", mask);
            if (e > 0) PlayerPrefs.SetInt("ofis_gun", 4);
            PlayerPrefs.Save();
        }
        int n = 0;
        for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) n++;
        Debug.Log($"OFIS son {e} ({EndNames[e]}) bulunan={n}/4");
        return n;
    }

    // Kadro: uc yil sonra lobide. Ara sahne: yeni stajyer koliyle gelir, merdivende oturan Kidemli Deniz'e gider. Gun 1 diyalogu aynalanir.
    IEnumerator EpilogKadro()
    {
        var L = Levels.Epilog("kadro", null);
        yield return Enter(L, "", "muzik_son");
        showStats = false;
        UI.I.Hud("3 yıl sonra", "");
        locked++;
        try
        {
            if (Player.I) Player.I.sr.enabled = false;
            View.I.target = Levels.epA.transform;
            yield return new WaitForSeconds(.5f);
            yield return Levels.Walk(Levels.epA, "stajyer_koli", 4.4f, 2.2f);
            if (auto) Shot("son_kadro");
            yield return UI.I.Talk(
                "Stajyer|Merhaba? Bugün ilk günüm.",
                "Kıdemli|Hoş geldin. Ben Kıdemli. Altı yıldır stajyerim.",
                "Stajyer|Altı yıl mı?!",
                "Kıdemli|Şanslıyım. Kadroya geçenlere bir bak.",
                "Stajyer|Kim geçti?",
                "Kıdemli|Deniz. Şurada. Merdiven başında.",
                "Stajyer|...O bir sandalye.",
                "Kıdemli|Kadrolu sandalye. Saygılı ol.");
            // Deniz sensin: A / D ile gicirda
            var hintGo = new GameObject("Ipucu"); hintGo.transform.SetParent(Levels.epB.transform, false);
            var hint = WorldLabel.Add(hintGo, "A / D", new Vector2(0, 2.1f), 18, Color.white);
            float w = 0; bool squeak = false;
            while (w < (auto ? .8f : 10f) && !squeak)
            {
                w += Time.deltaTime;
                hint.visible = Mathf.Repeat(w, .8f) < .55f;
                if (GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.D) || GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.RightArrow)) squeak = true;
                yield return null;
            }
            Destroy(hintGo);
            Sfx.Play("sikisma", .6f);
            yield return Levels.Wobble(Levels.epB.transform);
            yield return UI.I.Talk(
                "Deniz|(Gıcırt.)",
                "Stajyer|Gıcırdadı!",
                "Kıdemli|Seni sevdi. Otur. Belden destek verir.");
            yield return Levels.Walk(Levels.epA, "stajyer_koli", 7.4f, 1.6f);
            yield return UI.I.Talk(
                "Deniz|(Belinden destek ver. Hep birinin yanında ol.)",
                "Deniz|(Bu cümleyi bir defterde okumuştum.)",
                "Stajyer|Kadroya Geçiş Formu'nu kime vereceğim?",
                "Kıdemli|Önce sayıma gir. Cuma, 18:00.");
            if (!gpaHonest) yield return UI.I.Talk("Stajyer|Bu sandalyenin etiketinde \"Ortalama: 3.85\" yazıyor.", "Kıdemli|Demirbaşlar da yalan söyler.");
            yield return UI.I.Fade(1, .6f);
        }
        finally { locked = Mathf.Max(0, locked - 1); }
    }

    // Kendi Yolun: binadan cik. Kidemli'nin sozlesmesini birlestirdiysen o ve Sadik kapida bekler.
    IEnumerator EpilogKendi()
    {
        bool talked = false;
        var L = Levels.Epilog("kendi", () => talked = true);
        yield return Enter(L, "", "muzik_son");
        showStats = false;
        UI.I.Hud("Kendi Yolun", "");
        float t = 0;
        while (!talked && t < (auto ? 8f : 900f))
        {
            t += Time.deltaTime;
            if (auto) Player.autoH = 1;
            yield return null;
        }
        Player.autoH = 0;
        if (auto) Shot("son_kendi");
        if (kidemliHelp)
            yield return Lock(UI.I.Talk(
                "Kıdemli|Reddettin mi? Gerçekten?",
                "Deniz|Madde 0. Senin sözleşmende de vardı.",
                "Kıdemli|Üç yıl... Sadık, toparlan. Gidiyoruz."));
        if (kidemliHelp && Levels.epB)
        {
            Sfx.Play("damga", .5f);
            L.Label(Levels.epB.gameObject, "DMB-0031 · SERBEST", 1.3f, 15, UI.Green);
            yield return Levels.Wobble(Levels.epB.transform);
            yield return Lock(UI.I.Talk(
                "Sadık|(Gıcırt.)",
                "Kıdemli|Üç yıl sonra ilk kez sesini duydum.",
                "Anlatıcı|O gün binadan iki stajyer ve bir sandalye çıktı. Sayımda üç eksik vardı."));
        }
        else
            yield return Lock(UI.I.Talk(
                "Deniz|Reddettim. Kimse reddetmez. Ben ettim.",
                "Anlatıcı|O gece sayımda bir eksik vardı: 0112.",
                "Anlatıcı|Deniz o gün eve yürüdü. İlk kez erken."));
        yield return UI.I.Fade(1, .6f);
    }

    // Pozisyon Doldu: bir yil sonra oda. Prologun basi.
    IEnumerator EpilogDoldu()
    {
        yield return Enter(Levels.Oda(), "", "muzik_oda");
        showStats = false;
        UI.I.Hud("Bir yıl sonra", "");
        if (auto) { yield return Wait(.6f); Shot("son_doldu"); }
        yield return Lock(UI.I.Talk(
            "Anlatıcı|Bu Deniz. Hâlâ son sınıf. Eksik tek şey: staj.",
            "Anlatıcı|14 gün kaldı. 0 teklif. 37 sekme.",
            "Deniz|Bugün bulacağım. Hissediyorum.",
            "Anlatıcı|Murat da öyle demişti.",
            "Anlatıcı|Murat kadroya geçti. Lobide, merdiven başında. Çok rahat bir sandalye."));
        yield return UI.I.Fade(1, .6f);
    }
}
