using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Giris ekrani (kapak gorseli + menu) ve son karti.

public partial class UI
{
    // ---------- baslik ekrani ----------
    // Tam ekran kapak gorseli; ust-orta gokyuzu bos birakildi: baslik oraya, dugmeler altina.
    // W/S ya da yukari/asagi + Enter/Space, ya da fare. KONTROLLER yalniz klavye tuslarini gosterir.
    public IEnumerator Title(Action<int> onPick = null)   // 0 yeni oyun, 2-4 kaydedilen gunden devam
    {
        Sfx.Music("muzik_baslik");
        var p = Box(root, Color.black);
        Stretch(p.rectTransform);
        var cover = Make("Kapak", p.transform).AddComponent<Image>();
        cover.sprite = Art.S("title_cover"); cover.raycastTarget = false;
        var fit = cover.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
        var shade = Box(p.transform, new Color(.02f, .03f, .09f, .35f));   // basligin arkasi biraz koyu: okunurluk
        shade.raycastTarget = false;
        Place(shade.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -24), new Vector2(560, 220));
        // buyuk punto kutuya sigmazsa Unity metni hic cizmez: tasmaya izin ver
        var t1 = Txt(p.transform, "OFİS SENİ", 72, Yellow, TextAnchor.MiddleCenter);
        Shade(t1.gameObject, 6);
        t1.horizontalOverflow = HorizontalWrapMode.Overflow; t1.verticalOverflow = VerticalWrapMode.Overflow;
        Place(t1.gameObject, Mid, Mid, new Vector2(0, 278), new Vector2(560, 84));
        var t2 = Txt(p.transform, "İSTEMİYOR", 72, Yellow, TextAnchor.MiddleCenter);
        Shade(t2.gameObject, 6);
        t2.horizontalOverflow = HorizontalWrapMode.Overflow; t2.verticalOverflow = VerticalWrapMode.Overflow;
        Place(t2.gameObject, Mid, Mid, new Vector2(0, 204), new Vector2(560, 84));
        var sub = Txt(p.transform, "Bir stajyerin hayatta kalma rehberi", 24, new Color(1, 1, 1, .9f), TextAnchor.MiddleCenter, true);
        Place(sub.gameObject, Mid, Mid, new Vector2(0, 148), new Vector2(560, 34));

        int saved = PlayerPrefs.GetInt("ofis_gun", 0);
        var labels = new List<string> { "BAŞLA" };
        var picks = new List<int> { 0 };
        if (saved >= 2) { labels.Add(saved >= 4 ? "DEVAM: Son gün" : $"DEVAM: Gün {saved}"); picks.Add(saved); }
        labels.Add("KONTROLLER"); picks.Add(-1);
        labels.Add("ÇIKIŞ"); picks.Add(-2);
        var bts = new Image[labels.Count];
        float y0 = 96, step = 56;
        for (int i = 0; i < bts.Length; i++)
        {
            bts[i] = Panel(p.transform, Navy);
            Place(bts[i].gameObject, Mid, Mid, new Vector2(0, y0 - i * step), new Vector2(340, 48));
            Stretch(Txt(bts[i].transform, labels[i], 28, Color.white, TextAnchor.MiddleCenter, true).rectTransform);
        }
        yield return Fade(0, .3f);
        float tt = 0;
        int sel = 0, pick = 0;
        Vector2 lastM = GameInput.MousePos();
        void Paint()
        {
            for (int i = 0; i < bts.Length; i++)
            {
                bts[i].color = i == sel ? (picks[i] == 0 ? Green : picks[i] > 0 ? Blue : new Color(.30f, .36f, .62f)) : new Color(.10f, .11f, .22f, .92f);
                bts[i].GetComponentInChildren<Text>().color = i == sel ? Color.white : new Color(1, 1, 1, .75f);
            }
        }
        Paint();
        if (Game.auto)
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (Game.I) Game.I.Shot("baslik");
            ShowControls(true); yield return new WaitForSecondsRealtime(.4f);
            if (Game.I) Game.I.Shot("kontroller");
            ShowControls(false); yield return new WaitForSecondsRealtime(.2f);
        }
        else
            while (true)
            {
                tt += Time.unscaledDeltaTime;
                if (ControlsOpen) { ControlsTick(); yield return null; continue; }
                int prev = sel, act = -1;
                if (GameInput.KeyDown(KeyCode.W) || GameInput.KeyDown(KeyCode.UpArrow)) sel = (sel + bts.Length - 1) % bts.Length;
                if (GameInput.KeyDown(KeyCode.S) || GameInput.KeyDown(KeyCode.DownArrow)) sel = (sel + 1) % bts.Length;
                if (PointerMoved(ref lastM)) for (int i = 0; i < bts.Length; i++) if (Over(bts[i].rectTransform)) sel = i;
                if (GameInput.MouseDown(0)) for (int i = 0; i < bts.Length; i++) if (Over(bts[i].rectTransform)) { sel = i; act = i; }
                if (GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.KeypadEnter) || GameInput.KeyDown(KeyCode.Space) || GameInput.SubmitPressed()) act = sel;
                if (sel != prev) { Sfx.Play("blip", .25f); Paint(); }
                for (int i = 0; i < bts.Length; i++) bts[i].transform.localScale = Vector3.one * (i == sel ? 1 + .03f * Mathf.Sin(tt * 5) : 1);
                if (act >= 0)
                {
                    int what = picks[act];
                    if (what == -1) { Sfx.Play("sec", .45f); ShowControls(true); }
                    else if (what == -2) { Sfx.Play("sec", .45f); Debug.Log("OFIS cikis (baslik)"); Application.Quit(); }
                    else { pick = what; break; }
                }
                yield return null;
            }
        Sfx.Play("sec", .6f);
        yield return Fade(1, .35f);
        Destroy(p.gameObject);
        yield return null;
        onPick?.Invoke(pick);
    }

    // Son karti: baslik + ozet; Space basliga doner, R son gunu yeniden oynatir (diger sonlar icin).
    public IEnumerator EndCard(string title, string body, Color bg, Action<int> pick)
    {
        var g = Game.I;
        if (g) g.locked++;
        var rt = (RectTransform)card.transform;
        Vector2 size0 = rt.sizeDelta;
        try
        {
            rt.sizeDelta = new Vector2(880, 440);
            card.SetActive(true);
            card.transform.SetAsLastSibling();
            cBg.color = bg;
            cTitle.text = title; cBody.text = body; cHint.text = "";
            StartCoroutine(Pop(card.transform));
            Sfx.Play("jingle_gunsonu", .6f);
            yield return new WaitForSecondsRealtime(Game.auto ? .3f : 1.4f);
            cHint.text = "Space: Başlık        R: Son güne dön";
            int r = -1;
            if (Game.auto) { if (g) g.Shot("son_karti"); yield return new WaitForSecondsRealtime(.4f); r = 0; }
            else
            {
                yield return null;
                float k = 0;
                while (r < 0)
                {
                    if (GameInput.KeyDown(KeyCode.R)) r = 1;
                    else if (Adv()) r = 0;
                    k += Time.unscaledDeltaTime;
                    cHint.color = new Color(1, 1, 1, Mathf.Repeat(k, .9f) < .6f ? .9f : .35f);
                    yield return null;
                }
            }
            Sfx.Play("sec", .35f);
            card.SetActive(false);
            pick(r);
            yield return null;
        }
        finally { rt.sizeDelta = size0; if (g) g.locked = Mathf.Max(0, g.locked - 1); }
    }
}
