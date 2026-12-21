using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Mini oyunlarin ortak parcalari: pano (Mini), kutu/yazi/dugme kurucular, tus yardimcilari, canli gosterim (hayalet el, tus).
// Annem mesaj kutusu da burada.

public partial class UI
{
    public static bool autoFail;
    static readonly Vector2 Mid = new Vector2(.5f, .5f);

    // ---------- ortak parcalar ----------
    static Image Blk(Transform p, Color c, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        var i = Box(p, c);
        i.raycastTarget = false;
        Place(i.gameObject, Mid, pivot, pos, size);
        return i;
    }

    static Text Lbl(Transform p, string s, int size, Color c, Vector2 pos, Vector2 sz, TextAnchor a = TextAnchor.MiddleCenter, bool shadow = false)
    {
        var t = Txt(p, s, size, c, a, shadow);
        Place(t.gameObject, Mid, Mid, pos, sz);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    static Image Spr(Transform p, string sprite, Vector2 pos, Vector2 size) => Icon(p, sprite, pos, size, Mid);

    static Image Btn(Transform p, string s, Color c, Vector2 pos, Vector2 size, int fs = 26)
    {
        var b = Panel(p, c);
        Place(b.gameObject, Mid, Mid, pos, size);
        var t = Txt(b.transform, s, fs, Color.white, TextAnchor.MiddleCenter, true);
        Stretch(t.rectTransform, 6, 0, 6, 0);
        return b;
    }

    static bool HoldKey() => GameInput.KeyHeld(KeyCode.E) || GameInput.KeyHeld(KeyCode.Space) || GameInput.MouseHeld(0);
    static bool TapKey() => GameInput.KeyDown(KeyCode.E) || GameInput.KeyDown(KeyCode.Space);
    static bool QuitKey() => GameInput.KeyDown(KeyCode.Escape);

    // Karartma + lacivert pano + renkli baslik seridi + altta tek satir kontrol bilgisi.
    RectTransform Mini(string title, string help, Color head, Vector2 size, out GameObject bg)
    {
        var b = Box(root, new Color(.03f, .03f, .07f, .82f));
        Stretch(b.rectTransform);
        b.transform.SetAsLastSibling();
        bg = b.gameObject;
        var pan = Panel(b.transform, Navy);
        var pr = Place(pan.gameObject, Mid, Mid, new Vector2(0, 6), size);
        Backdrop(pan.transform, title, size);
        // ic cerceve derinligi + alt yardim seridi
        var foot = Box(pan.transform, new Color(.06f, .07f, .14f, .65f));
        foot.raycastTarget = false;
        Place(foot.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(size.x - 16, 36));
        var hb = Panel(pan.transform, head);
        Place(hb.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(size.x - 16, 56));
        var hi = Box(hb.transform, new Color(1, 1, 1, .22f));
        hi.raycastTarget = false;
        Place(hi.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -3), new Vector2(size.x - 30, 3));
        var ht = Txt(hb.transform, title, 30, Color.white, TextAnchor.MiddleCenter, true);
        Stretch(ht.rectTransform, 16, 0, 16, 0);
        var hl = Txt(pan.transform, help, 21, new Color(1, 1, 1, .86f), TextAnchor.MiddleCenter, true);
        Place(hl.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 11), new Vector2(size.x - 30, 30));
        StartCoroutine(Pop(pan.transform));
        Sfx.Play("bildirim", .4f);
        return pr;
    }

    // Etkilesim tusu basili kaldiysa birakilmasini bekle (mini oyuna tasinmasin).
    static IEnumerator Release()
    {
        float t = 0;
        while (!Game.auto && HoldKey() && t < 1.5f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return null;
    }

    // Okunmasi gereken son satir: tusa basilana kadar bekler.
    static IEnumerator WaitKey(float min)
    {
        if (Game.auto) { yield return new WaitForSecondsRealtime(.35f); yield break; }
        float t = 0;
        while (t < min) { t += Time.unscaledDeltaTime; yield return null; }
        while (!Adv()) yield return null;
        yield return null;
    }

    // ---------- Annem mesaj kutusu: aile balonunun sozleri sol altta, sabit ve okunur ----------
    GameObject momBox; Text momText; float momT;

    public void Mom(string s, float dur = 3.5f, bool pop = true)
    {
        if (!momBox)
        {
            var b = Panel(root, new Color(.34f, .13f, .25f, .95f));
            momBox = b.gameObject;
            momBox.transform.SetSiblingIndex(fade.transform.GetSiblingIndex());   // karartmanin altinda kalsin
            Place(momBox, Vector2.zero, Vector2.zero, new Vector2(22, 46), new Vector2(600, 108));
            var pf = Panel(b.transform, new Color(.24f, .27f, .40f));
            Place(pf.gameObject, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, 0), new Vector2(84, 84));
            var por = Make("P", pf.transform).AddComponent<Image>();
            por.sprite = Art.S("por_annem"); por.preserveAspect = true; por.raycastTarget = false;
            Stretch(por.rectTransform, 8, 8, 8, 8);
            var nm = Txt(b.transform, "Annem", 22, new Color(1f, .62f, .72f), TextAnchor.UpperLeft, true);
            Place(nm.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -10), new Vector2(300, 28));
            momText = Txt(b.transform, "", 25, Color.white, TextAnchor.UpperLeft);
            Stretch(momText.rectTransform, 110, 8, 18, 40);
            momText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        momText.text = s;
        momT = dur;
        if (!momBox.activeSelf || pop)
        {
            momBox.SetActive(true);
            if (pop) { StartCoroutine(Pop(momBox.transform)); Sfx.Play("mesaj", .35f, .1f); }
        }
    }

    public void MomHide() { if (momBox) momBox.SetActive(false); }

    void MomTick()
    {
        if (!momBox || !momBox.activeSelf) return;
        momT -= Time.unscaledDeltaTime;
        if (momT <= 0 || dlg.activeSelf || !Game.I.showStats) momBox.SetActive(false);
    }

    // ---------- v6 canli gosterim: oyun basinda ~2 sn hayalet el / tus ne yapilacagini oynar ----------
    // Paragraf yok. Oyuncu bir tusa ya da fareye basinca hemen kaybolur.
    static bool AnyInput() => GameInput.AnyDown() || GameInput.MouseDown(0);

    Image KeyCap(Transform p, string label, Vector2 pos, float sz = 56)
    {
        var k = Spr(p, "ui_tus", pos, new Vector2(sz, sz));
        var t = Txt(k.transform, label, (int)(sz * .52f), Ink, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 0, sz * .1f, 0, 0);
        return k;
    }

    IEnumerator KeyDemo(Transform p, Vector2 at, string[] keys, float dur = 2.4f)
    {
        var caps = new Image[keys.Length];
        for (int i = 0; i < keys.Length; i++) caps[i] = KeyCap(p, keys[i], at + new Vector2((i - (keys.Length - 1) / 2f) * 68, 0));
        float t = 0;
        while (t < dur && !(t > .15f && !Game.auto && AnyInput()))
        {
            t += Time.unscaledDeltaTime;
            int on = (int)(t / .4f) % keys.Length;
            for (int i = 0; i < caps.Length; i++)
                if (caps[i]) { caps[i].rectTransform.localScale = Vector3.one * (i == on ? .84f : 1f); caps[i].color = new Color(1, 1, 1, i == on ? 1f : .7f); }
            yield return null;
        }
        foreach (var c in caps) if (c) Destroy(c.gameObject);
    }

    static readonly Color WRed = new Color(.86f, .25f, .22f), WYel = new Color(.95f, .76f, .19f), WBlu = new Color(.27f, .48f, .88f), WGrn = new Color(.25f, .72f, .42f);

    static Image Bar(Transform p, Color c)
    {
        var i = Box(p, c); i.raycastTarget = false;
        Place(i.gameObject, Mid, Mid, Vector2.zero, new Vector2(10, 10));
        return i;
    }

    static void Line(Image im, Vector2 a, Vector2 b, float w)
    {
        var r = im.rectTransform; Vector2 d = b - a;
        r.anchoredPosition = (a + b) / 2; r.sizeDelta = new Vector2(d.magnitude + w * .5f, w);
        r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    static IEnumerator WaitR(float t) { yield return new WaitForSecondsRealtime(Game.auto ? Mathf.Min(t, .4f) : t); }

    // Hayalet el: a'dan b'ye basili gider, tekrar eder. Oyuncu bir sey yapinca kaybolur.
    IEnumerator HandDemo(Transform p, Vector2 a, Vector2 b, float dur = 2.6f, float period = 1.3f)
    {
        var hand = Spr(p, "ui_el", a, new Vector2(44, 56));
        hand.rectTransform.pivot = new Vector2(.12f, .95f);
        hand.raycastTarget = false;
        hand.transform.SetAsLastSibling();
        float t = 0;
        while (t < dur && hand && !(t > .15f && !Game.auto && AnyInput()))
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Repeat(t, period) / period;
            float m = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - .15f) / .6f));
            hand.rectTransform.anchoredPosition = Vector2.Lerp(a, b, m);
            hand.rectTransform.localScale = Vector3.one * (k > .1f && k < .8f ? .88f : 1f);
            yield return null;
        }
        if (hand) Destroy(hand.gameObject);
    }

    IEnumerator CircleDemo(Transform p, Vector2 c, float rad, float dur = 2.6f)
    {
        var hand = Spr(p, "ui_el", c, new Vector2(44, 56));
        hand.rectTransform.pivot = new Vector2(.12f, .95f);
        hand.raycastTarget = false;
        hand.transform.SetAsLastSibling();
        float t = 0;
        while (t < dur && hand && !(t > .15f && !Game.auto && AnyInput()))
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.PI / 2 - t * 4.2f;
            hand.rectTransform.anchoredPosition = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
            yield return null;
        }
        if (hand) Destroy(hand.gameObject);
    }
}
