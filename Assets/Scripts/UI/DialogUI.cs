using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Diyalog kutusu (portreli), buyuk kartlar ve ekran karartma.

public partial class UI
{
    // ---------- diyalog ----------
    static Color NameColor(string who)
    {
        switch (who)
        {
            case "Deniz": return new Color(.55f, .80f, 1f);
            case "Kıdemli": return Yellow;
            case "Muhasebe": return new Color(.55f, .9f, .6f);
            case "Resepsiyon": return new Color(1f, .7f, .7f);
            case "Anlatıcı": return new Color(.78f, .75f, .90f);
            case "Annem": return new Color(1f, .6f, .7f);
            case "Kıdemli Deniz": return Yellow;
            case "İK": return new Color(.75f, .8f, 1f);
            case "Murat": return new Color(.85f, .75f, .6f);
            case "Genel Müdür": return new Color(1f, .45f, .4f);
            case "Sekreter": return new Color(1f, .75f, .85f);
            case "Cemil": return new Color(.7f, .85f, 1f);
            case "Stajyer": return new Color(.6f, .95f, .8f);
            default: return new Color(1f, .58f, .45f);
        }
    }

    static string Portrait(string who)
    {
        switch (who)
        {
            case "Deniz": return "por_deniz";
            case "Kıdemli": return "por_kidemli";
            case "Annem": return "por_annem";
            case "Portal": return "por_portal";
            case "Ekip Lideri": return "por_ekip";
            case "Turnike": return "por_turnike";
            case "Kahve makinesi": return "por_kahve";
            case "E-posta": return "por_eposta";
            case "İK": return "por_ik";
            case "Murat": return "por_murat";
            case "Genel Müdür": return "por_gm";
            case "Sekreter": return "por_sekreter";
            case "Cemil": return "por_cemil";
            case "Stajyer": return "por_stajyer";
            case "Kıdemli Deniz": return "por_deniz3";
            case "İlan": case "Not": case "Kupa": return "por_kagit";
            case "Resepsiyon": return "por_resepsiyon";
            case "Muhasebe": return "por_muhasebe";
            case "Yazıcı": case "Fotokopi": return "por_yazici";
            case "Otomat": return "por_otomat";
            case "Bitki": return "por_bitki";
            case "Sunucu": return "por_sunucu";
            default: return "por_anlatici";
        }
    }

    string lastSpeaker;
    public IEnumerator Say(string who, string line)
    {
        dlg.SetActive(true);
        dlg.transform.SetAsLastSibling();
        dname.text = who; dname.color = NameColor(who);
        dpor.sprite = Art.S(Portrait(who));
        if (who != lastSpeaker) { lastSpeaker = who; UiSquash(dpor.transform, 1.10f, .92f, .15f); }
        dhint.SetActive(false);
        yield return null;
        float t = 0;
        int n = 0, lastBlip = 0;
        while (n < line.Length)
        {
            t += Time.unscaledDeltaTime * cps;
            n = Mathf.Min(line.Length, Mathf.FloorToInt(t));
            if (n - lastBlip >= 2 && line[Mathf.Max(0, n - 1)] != ' ') { lastBlip = n; Sfx.Play("blip", .22f, .12f); }
            dbody.text = line.Substring(0, n) + "<color=#00000000>" + line.Substring(n) + "</color>";
            if (Adv()) break;
            yield return null;
        }
        dbody.text = line;
        yield return null;
        dhint.SetActive(true);
        if (Game.auto) yield return new WaitForSecondsRealtime(.35f);
        else while (!Adv()) yield return null;
        Sfx.Play("sec", .35f);
        yield return null;
    }

    // "Ad|metin" satirlari
    public IEnumerator Talk(params string[] lines)
    {
        foreach (var l in lines)
        {
            int i = l.IndexOf('|');
            yield return Say(i < 0 ? "Anlatıcı" : l.Substring(0, i), i < 0 ? l : l.Substring(i + 1));
        }
        dlg.SetActive(false);
    }

    public void HideDlg() { dlg.SetActive(false); lastSpeaker = null; }

    // ---------- kartlar ----------
    // Buyuk kart (olum, gun sonu, imza sayisi...): acik oldugu surece oyun kilitli, karakter yurumez.
    public IEnumerator Card(string title, string body, string hint = "Devam: Space", Color? bg = null, float minWait = .7f)
    {
        var g = Game.I;
        if (g) g.locked++;
        try
        {
            card.SetActive(true);
            card.transform.SetAsLastSibling();
            cBg.color = bg ?? Navy;
            cTitle.text = title; cBody.text = body; cHint.text = "";
            StartCoroutine(Pop(card.transform));
            yield return new WaitForSecondsRealtime(Game.auto ? .2f : minWait);
            cHint.text = hint;
            if (Game.auto) yield return new WaitForSecondsRealtime(.3f);
            else
            {
                yield return null;
                float k = 0;
                while (!Adv()) { k += Time.unscaledDeltaTime; cHint.color = new Color(1, 1, 1, Mathf.Repeat(k, .9f) < .6f ? .9f : .35f); yield return null; }
            }
            Sfx.Play("sec", .35f);
            card.SetActive(false);
            yield return null;
        }
        finally { if (g) g.locked = Mathf.Max(0, g.locked - 1); }
    }

    Color fadeRGB = Color.black;
    public void FadeColor(Color c) { fadeRGB = c; fade.color = new Color(c.r, c.g, c.b, fade.color.a); }
    public IEnumerator Fade(float to, float dur = .45f)
    {
        fade.transform.SetAsLastSibling();
        float from = fade.color.a, t = 0;
        fade.raycastTarget = to > .5f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            fade.color = new Color(fadeRGB.r, fadeRGB.g, fadeRGB.b, Mathf.Lerp(from, to, t / dur));
            yield return null;
        }
        fade.color = new Color(fadeRGB.r, fadeRGB.g, fadeRGB.b, to);
    }
}
