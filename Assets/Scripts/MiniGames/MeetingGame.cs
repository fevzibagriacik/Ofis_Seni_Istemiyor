using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Toplanti mini oyunu: basini salla, slaytlari ilerlet, uyuma.

public partial class UI
{
    // ---------- toplanti mini oyunu ----------
    // Space (W / yukari / tik) = basini salla. Her sallama slaytlari ilerletir ve goz kapaklarini acar.
    // Slayt sayaci sona gelince "SORULAR?" -> toplanti biter. Kapaklar tamamen kapanirsa uyudun.
    static readonly string[] Buzz = { "SİNERJİ", "Q3 HEDEFLERİ", "PARADİGMA KAYMASI", "ÇEVİK DÖNÜŞÜM", "KPI'LARIN KPI'I",
        "AKSİYON ALALIM", "BUNU OFFLINE KONUŞALIM", "DEĞER ÖNERİSİ", "KAZAN-KAZAN", "360 DERECE BAKIŞ" };
    const int MeetTotal = 30;

    public IEnumerator Meeting(string title, Action<bool> done)
    {
        string prevMusic = Sfx.Current;
        Sfx.Music("muzik_toplanti", .45f);
        var bg = Box(root, new Color(.05f, .06f, .10f, 1));
        Stretch(bg.rectTransform);
        bg.transform.SetAsLastSibling();
        var scr = Panel(bg.transform, new Color(.95f, .96f, .98f));
        Place(scr.gameObject, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(90, 40), new Vector2(780, 440));
        var sTitle = Txt(scr.transform, "", 46, Ink, TextAnchor.UpperCenter);
        Stretch(sTitle.rectTransform, 30, 0, 30, 34);
        var sNo = Txt(scr.transform, "", 20, new Color(.5f, .52f, .6f), TextAnchor.LowerRight);
        Stretch(sNo.rectTransform, 20, 14, 24, 0);
        var bars = new Image[5];
        Color[] bc = { Blue, Red, Green, Yellow, new Color(.55f, .4f, .75f) };
        for (int i = 0; i < 5; i++)
        {
            bars[i] = Box(scr.transform, bc[i]);
            Place(bars[i].gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-240 + i * 120, 56), new Vector2(70, 100));
        }
        // ilerleme cubugu: dolunca toplanti biter
        var pBack = Box(bg.transform, new Color(1, 1, 1, .14f));
        Place(pBack.gameObject, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(90, -206), new Vector2(780, 22));
        var pFill = Box(pBack.transform, Green);
        var pfr = pFill.rectTransform;
        pfr.anchorMin = Vector2.zero; pfr.anchorMax = new Vector2(0, 1); pfr.pivot = new Vector2(0, .5f); pfr.offsetMin = pfr.offsetMax = Vector2.zero;
        var pLbl = Txt(bg.transform, "Toplantının sonu →", 20, new Color(1, 1, 1, .7f), TextAnchor.MiddleRight, true);
        Place(pLbl.gameObject, new Vector2(.5f, .5f), new Vector2(1, .5f), new Vector2(-310, -206), new Vector2(300, 30));
        var host = Icon(bg.transform, "sunucu", new Vector2(-500, -90), new Vector2(156, 200), new Vector2(.5f, .5f));
        var head = Txt(bg.transform, title, 28, Yellow, TextAnchor.UpperCenter, true);
        Place(head.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(1200, 40));
        var timer = Txt(bg.transform, "", 24, new Color(1, 1, 1, .8f), TextAnchor.UpperRight, true);
        Place(timer.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -60), new Vector2(400, 34));
        var tip = Txt(bg.transform, "[Space] Başını salla: slaytlar hızlansın", 28, Color.white, TextAnchor.LowerCenter, true);
        Place(tip.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(1100, 40));
        var nod = Txt(bg.transform, "", 26, Yellow, TextAnchor.MiddleCenter, true);
        Place(nod.gameObject, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(90, -246), new Vector2(500, 34));
        var lidT = Box(bg.transform, Color.black);
        var lr1 = lidT.rectTransform; lr1.anchorMin = new Vector2(0, 1); lr1.anchorMax = new Vector2(1, 1); lr1.pivot = new Vector2(.5f, 1); lr1.anchoredPosition = Vector2.zero;
        var lidB = Box(bg.transform, Color.black);
        var lr2 = lidB.rectTransform; lr2.anchorMin = new Vector2(0, 0); lr2.anchorMax = new Vector2(1, 0); lr2.pivot = new Vector2(.5f, 0); lr2.anchoredPosition = Vector2.zero;
        var zzz = Txt(bg.transform, "", 64, Color.white, TextAnchor.MiddleCenter, true);
        Stretch(zzz.rectTransform);

        float c = .15f, t = 0, slideT = 1.2f, autoT = 0, yawnT = 1.5f, nodT = 0;
        int sn = 1, buzz = UnityEngine.Random.Range(0, Buzz.Length), nods = 0;
        bool lost = false, shot = false;
        string[] nodTxt = { "*başını sallar*", "\"Kesinlikle.\"", "*not alıyormuş gibi yapar*", "\"Çok değerli.\"", "*başını sallar*" };
        void Show()
        {
            sTitle.text = Buzz[buzz % Buzz.Length];
            sNo.text = $"Slayt {Mathf.Min(sn, MeetTotal)}/{MeetTotal}";
            foreach (var b in bars) b.rectTransform.sizeDelta = new Vector2(70, UnityEngine.Random.Range(30, 230));
            pfr.anchorMax = new Vector2(Mathf.Clamp01(sn / (float)MeetTotal), 1);
            timer.text = sn >= MeetTotal ? "" : $"Kalan: {MeetTotal - sn} slayt";
        }
        Show();
        Sfx.Play("esneme", .45f);
        yield return null;
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt; slideT -= dt;
            if (slideT <= 0) { slideT = 1.2f; sn++; buzz++; Show(); Sfx.Play("kagit", .2f, .2f); }
            c += dt * Mathf.Lerp(.26f, .34f, sn / (float)MeetTotal);
            bool press = GameInput.KeyDown(KeyCode.Space) || GameInput.KeyDown(KeyCode.W) || GameInput.KeyDown(KeyCode.UpArrow) || GameInput.MouseDown(0);
            if (Game.auto)
            {
                autoT += dt;
                press = autoT > .3f;
                if (press) autoT = 0;
                if (!shot && t > 1.2f) { shot = true; Game.I.Shot("toplanti"); }
            }
            if (press)
            {
                c = Mathf.Max(0, c - .2f);
                sn += 3; buzz++; slideT = 1.2f; nods++;
                Show();
                nodT = .45f; nod.text = nodTxt[nods % nodTxt.Length];
                StartCoroutine(Pop(nod.transform));
                Sfx.Play("kagit", .3f, .2f); Sfx.Play("blip", .25f, .2f);
            }
            nodT -= dt;
            if (nodT <= 0) nod.text = "";
            yawnT -= dt;
            if (c > .55f && yawnT <= 0) { yawnT = 2.2f; Sfx.Play("esneme", .4f); }
            float h = 362 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(c));
            lr1.sizeDelta = new Vector2(0, h); lr2.sizeDelta = new Vector2(0, h);
            host.rectTransform.anchoredPosition = new Vector2(-500, -90 + (Mathf.Repeat(t, .9f) < .45f ? 0 : 6));
            tip.color = new Color(1, 1, 1, c > .6f && Mathf.Repeat(t, .3f) < .15f ? .4f : 1f);
            if (sn >= MeetTotal) break;
            if (c >= 1f) { lost = true; break; }
            yield return null;
        }
        if (lost)
        {
            zzz.text = "Zzz...";
            Sfx.Play("esneme", .6f);
            yield return new WaitForSecondsRealtime(Game.auto ? .3f : .9f);
        }
        else
        {
            lr1.sizeDelta = lr2.sizeDelta = Vector2.zero;
            sTitle.text = "SORULAR?";
            foreach (var b in bars) b.gameObject.SetActive(false);
            nod.text = "(Kimse soru sormadı.)";
            tip.color = Color.white;
            tip.text = "Toplantıdan kaç: Space";
            Sfx.Play("kontrol", .6f);
            yield return WaitKey(.4f);
        }
        Destroy(bg.gameObject);
        Sfx.Music(prevMusic);
        Debug.Log($"OFIS toplanti {(lost ? "uyudu" : "uyanik")} sure={t:0.0}sn slayt={sn} sallama={nods}");
        done(!lost);
    }
}
