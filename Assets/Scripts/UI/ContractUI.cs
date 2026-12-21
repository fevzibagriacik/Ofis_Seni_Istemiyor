using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Prolog sozlesmesi: kisa maddeler, kabul yalniz yesil dugmeyle; Madde 0 Reddet dugmesi kacar.

public partial class UI
{
    // ---------- sozlesme ----------
    // Kisa maddeler + simge. Asagi indikce takvim akar. Kabul yalniz yesil butona tiklayarak (Enter yok).
    // En altta minik Madde 0: Reddet butonu belirir ama fareden 3 kez kacar.
    static readonly string[,] Maddeler = {
        { "turnike", "Kart 3 iş gününde çıkar." },
        { "kahve", "Kahve: günde 1. Makine sayar." },
        { "davet0", "Toplantı reddedilemez." },
        { "asansor", "Asansör izne tabidir." },
        { "yazici", "Yazıcı her zaman haklıdır." },
        { "islak", "Fazla mesai, mesai sayılmaz." },
        { "kidemli_idle0", "Staj süresi: belirsiz." },
        { "not", "Bu sözleşme okunmuş sayılır." },
    };
    static readonly Vector2[] RejPos = { new Vector2(240, -262), new Vector2(530, 160), new Vector2(-530, -210), new Vector2(530, -262) };
    static readonly string[] RejText = { "Reddet", "Emin misin?", "Bir daha düşün", "Peki. Reddet." };

    public IEnumerator Contract(Action<bool> done)
    {
        Sfx.Music("muzik_form", .32f);
        var bg = Box(root, new Color(.06f, .07f, .13f, 1));
        Stretch(bg.rectTransform);
        var win = Panel(bg.transform, Paper);
        Place(win.gameObject, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(820, 660));
        var head = Panel(win.transform, Blue);
        Place(head.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(804, 70));
        var ht = Txt(head.transform, "STAJYER SÖZLEŞMESİ", 32, Color.white, TextAnchor.MiddleLeft, true);
        Stretch(ht.rectTransform, 24, 0, 24, 0);
        var days = Txt(head.transform, "", 28, Color.white, TextAnchor.MiddleRight, true);
        Stretch(days.rectTransform, 24, 0, 24, 0);

        var vp = Make("Viewport", win.transform);
        var vpr = Place(vp, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -92), new Vector2(760, 400));
        vp.AddComponent<RectMask2D>();
        var content = Make("Content", vp.transform);
        var cr = (RectTransform)content.transform;
        cr.anchorMin = new Vector2(0, 1); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(.5f, 1);
        int n = Maddeler.GetLength(0);
        float rowH = 84, gapBottom = 520;
        cr.sizeDelta = new Vector2(0, n * rowH + gapBottom);
        cr.anchoredPosition = Vector2.zero;
        for (int i = 0; i < n; i++)
        {
            var row = Panel(content.transform, i % 2 == 0 ? new Color(1, 1, 1) : new Color(.93f, .93f, .97f));
            Place(row.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -i * rowH - 4), new Vector2(740, rowH - 8));
            Icon(row.transform, Maddeler[i, 0], new Vector2(48, 0), new Vector2(56, 56), new Vector2(0, .5f));
            var num = Txt(row.transform, (i + 1).ToString(), 26, Blue, TextAnchor.MiddleCenter);
            Place(num.gameObject, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(104, 0), new Vector2(40, 40));
            var tx = Txt(row.transform, Maddeler[i, 1], 30, Ink, TextAnchor.MiddleLeft);
            Place(tx.gameObject, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(136, 0), new Vector2(590, 60));
        }
        var dots = Txt(content.transform, ".\n.\n.", 30, new Color(.6f, .6f, .7f), TextAnchor.UpperCenter);
        Place(dots.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -n * rowH - 30), new Vector2(200, 200));
        var m0 = Txt(content.transform, "Madde 0: Reddetme hakkın var.", 17, new Color(.55f, .55f, .62f), TextAnchor.UpperCenter);
        Place(m0.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -n * rowH - gapBottom + 150), new Vector2(600, 30));

        string infoText = "S / fare tekerleği: aşağı oku (takvim akar)";
        Color infoCol = new Color(.35f, .38f, .48f);
        var info = Txt(win.transform, infoText, 22, infoCol, TextAnchor.MiddleCenter);
        Place(info.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(780, 30));

        var acc = Panel(win.transform, Green);
        var accR = Place(acc.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-110, 28), new Vector2(420, 84));
        var at = Txt(acc.transform, "HEPSİNİ KABUL ET", 34, Color.white, TextAnchor.MiddleCenter, true); Stretch(at.rectTransform);
        var rej = Panel(bg.transform, new Color(.55f, .58f, .65f));
        var rejR = Place(rej.gameObject, new Vector2(.5f, .5f), new Vector2(.5f, .5f), RejPos[0], new Vector2(220, 64));
        var rt = Txt(rej.transform, RejText[0], 26, Color.white, TextAnchor.MiddleCenter, true); Stretch(rt.rectTransform);
        rej.gameObject.SetActive(false);

        yield return Fade(0, .35f);
        float maxScroll = cr.sizeDelta.y - vpr.sizeDelta.y;
        float pos = 0, maxRead = 0, autoT = 0, pulse = 0, warnT = 0;
        bool warned = false;
        int result = -1, lastRow = 0, flees = 0;
        while (result < 0)
        {
            float dt = Time.unscaledDeltaTime;
            float sp = 380 * dt;
            if (GameInput.KeyHeld(KeyCode.DownArrow) || GameInput.KeyHeld(KeyCode.S)) pos += sp;
            if (GameInput.KeyHeld(KeyCode.UpArrow) || GameInput.KeyHeld(KeyCode.W)) pos -= sp;
            pos -= GameInput.Scroll() * 60;
            pos = Mathf.Clamp(pos, 0, maxScroll);
            cr.anchoredPosition = new Vector2(0, pos);
            maxRead = Mathf.Max(maxRead, pos / maxScroll);
            int row = Mathf.FloorToInt(pos / rowH);
            if (row != lastRow) { lastRow = row; Sfx.Play("kagit", .25f, .2f); }
            int d = Mathf.Max(3, 14 - Mathf.FloorToInt(maxRead * 11));
            days.text = "Takvim: " + d + " gün";
            days.color = d <= 6 ? new Color(1f, .6f, .55f) : Color.white;
            if (d <= 8 && !warned) { warned = true; Toast("Takvim akıyor!", 3f); }
            if (maxRead > .97f && !rej.gameObject.activeSelf) { rej.gameObject.SetActive(true); Sfx.Play("atas", .5f); }

            // yesil buton: yalniz fareyle
            pulse += dt;
            bool hov = Over(accR);
            acc.color = hov ? new Color(.32f, .82f, .55f) : Green;
            acc.transform.localScale = Vector3.one * ((hov ? 1.07f : 1f) + .03f * Mathf.Sin(pulse * 6));
            if (hov && GameInput.MouseDown(0)) result = 1;
            if (GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.KeypadEnter))
            {
                warnT = 1.4f;
                Sfx.Play("hata", .4f);
                info.text = "Enter olmaz. İmza fareyle atılır.";
            }
            if (warnT > 0)
            {
                warnT -= dt;
                info.color = Mathf.Repeat(warnT, .3f) < .15f ? Red : infoCol;
                accR.anchoredPosition = new Vector2(-110 + Mathf.Sin(warnT * 50) * 8 * Mathf.Clamp01(warnT - .6f), 28);
                if (warnT <= 0) { info.text = infoText; info.color = infoCol; accR.anchoredPosition = new Vector2(-110, 28); }
            }

            // Reddet: 3 kez kacar, sonra tiklanir
            if (rej.gameObject.activeSelf)
            {
                if (flees < 3 && Over(rejR, 26))
                {
                    flees++;
                    rejR.anchoredPosition = RejPos[flees];
                    rt.text = RejText[flees];
                    Sfx.Play("kutu_kac", .5f, .1f);
                }
                else if (flees >= 3)
                {
                    bool rh = Over(rejR);
                    rej.transform.localScale = Vector3.one * (rh ? 1.05f : 1f);
                    if (rh && GameInput.MouseDown(0)) result = 0;
                }
            }
            if (Game.auto) { autoT += dt; pos += sp * .6f; if (autoT > .9f) { acc.color = new Color(.32f, .82f, .55f); result = 1; } }
            yield return null;
        }
        Sfx.Play(result == 1 ? "kontrol" : "dongu", .6f);
        Game.I.readContract = maxRead > .97f;
        Game.I.calendarLeft = Mathf.Max(3, 14 - Mathf.FloorToInt(maxRead * 11));
        yield return Fade(1, .35f);
        Destroy(bg.gameObject);
        done(result == 1);
    }
}
