using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Arayuz cekirdegi: canvas kurulumu, HUD (olay tabanli guncelleme), bildirimler, fare/gamepad imleci yardimcilari.

public partial class UI : MonoBehaviour
{
    public static UI I;
    public static readonly Color Navy = new Color(.10f, .11f, .22f, 1f);
    public static readonly Color Yellow = new Color(.95f, .76f, .19f);
    public static readonly Color Green = new Color(.23f, .70f, .45f);
    public static readonly Color Red = new Color(.80f, .22f, .22f);
    public static readonly Color Blue = new Color(.20f, .35f, .62f);
    public static readonly Color Paper = new Color(.98f, .95f, .86f);
    public static readonly Color Ink = new Color(.13f, .14f, .22f);

    Transform root;
    Text area, goal, stats, help, buff;
    Image[] items;
    GameObject dlg, dhint; Text dname, dbody; Image dpor;
    RectTransform toasts;
    readonly List<GameObject> toastList = new List<GameObject>();
    GameObject card; Text cTitle, cBody, cHint; Image cBg;
    Image fade;
    public float cps = 40f;

    // ---------- kurulum yardimcilari ----------
    public static GameObject Make(string n, Transform p)
    {
        var g = new GameObject(n, typeof(RectTransform));
        g.layer = 5;
        if (p) g.transform.SetParent(p, false);
        return g;
    }

    public static void Stretch(RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
    }

    public static RectTransform Place(GameObject g, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        return r;
    }

    public static Text AddText(GameObject g, string s, int size, Color c, TextAnchor a)
    {
        var t = g.AddComponent<Text>();
        t.font = Art.titleFont; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
        t.supportRichText = true; t.lineSpacing = 1.05f; t.raycastTarget = false;
        return t;
    }

    static Text Txt(Transform p, string s, int size, Color c, TextAnchor a, bool shadow = false)
    {
        var g = Make("T", p);
        var t = AddText(g, s, size, c, a);
        if (shadow) Shade(g);
        return t;
    }

    // Pixel gorunumlu golge (yumusak degil, 3 px kaydirilmis)
    public static void Shade(GameObject g, float d = 3)
    {
        var s = g.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, .9f); s.effectDistance = new Vector2(d, -d);
    }

    static Image Box(Transform p, Color c)
    {
        var g = Make("Box", p);
        var i = g.AddComponent<Image>(); i.color = c;
        return i;
    }

    // 9-slice pixel cerceve: 1 sprite pixel = 4 arayuz birimi (1280/320)
    public static Image Panel(Transform p, Color c)
    {
        var i = Box(p, c);
        i.sprite = Art.S("ui_box");
        i.type = Image.Type.Sliced;
        i.pixelsPerUnitMultiplier = 1.5625f;
        return i;
    }

    static Image Icon(Transform p, string sprite, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        var img = Make("I", p).AddComponent<Image>();
        img.sprite = Art.S(sprite); img.preserveAspect = true; img.raycastTarget = false;
        Place(img.gameObject, anchor, new Vector2(.5f, .5f), pos, size);
        return img;
    }

    public static bool Adv() =>
        GameInput.KeyDown(KeyCode.Space) || GameInput.KeyDown(KeyCode.E) ||
        GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.KeypadEnter) || GameInput.MouseDown(0);

    public static void Create()
    {
        var go = new GameObject("UI");
        I = go.AddComponent<UI>();
        I.Build();
    }

    void Build()
    {
        root = Make("UIRoot", View.I.canvas.transform).transform;
        Stretch((RectTransform)root);

        area = Txt(root, "", 30, Color.white, TextAnchor.UpperLeft, true);
        Place(area.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -12), new Vector2(700, 40));
        goal = Txt(root, "", 24, Yellow, TextAnchor.UpperLeft, true);
        Place(goal.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -50), new Vector2(900, 34));
        stats = Txt(root, "", 26, Color.white, TextAnchor.UpperRight, true);
        Place(stats.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -12), new Vector2(760, 40));
        buff = Txt(root, "", 26, new Color(1f, .62f, .3f), TextAnchor.UpperRight, true);
        Place(buff.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -50), new Vector2(500, 34));
        // canta: su / cikolata / form simgeleri (sag ust)
        var ig = Make("Canta", root);
        Place(ig, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -88), new Vector2(760, 52));
        string[] isp = { "su_bardak", "cikolata", "form_sayfa", "ziyaretci", "cay_bardak", "kupon", "sefer_tasi", "dosya_ikon", "randevu_kart",
                         "bardak", "buyutec", "yarim_dolma", "defter_sayfa", "defter" };
        items = new Image[isp.Length];
        for (int i = 0; i < isp.Length; i++)
        {
            var slot = Panel(ig.transform, new Color(.10f, .11f, .22f, .85f));
            Place(slot.gameObject, new Vector2(1, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(52, 52));
            Icon(slot.transform, isp[i], Vector2.zero, new Vector2(34, 34), new Vector2(.5f, .5f));
            items[i] = slot; slot.gameObject.SetActive(false);
        }
        // alt serit: yalniz kucuk bir ipucu (tum tuslar Esc > Kontroller'de)
        help = Txt(root, "Tab: Defter   Esc: Menü", 18, new Color(1, 1, 1, .7f), TextAnchor.LowerRight, true);
        Place(help.gameObject, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 10), new Vector2(400, 26));

        foreach (var t in new[] { area, goal, stats, buff, help }) TextPlate.Add(t, .78f);

        var tg = Make("Toasts", root);
        toasts = Place(tg, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -96), new Vector2(1000, 300));

        // diyalog kutusu: solda portre, sagda ad + metin
        var db = Panel(root, Navy);
        dlg = db.gameObject;
        var dr = (RectTransform)dlg.transform;
        dr.anchorMin = new Vector2(0, 0); dr.anchorMax = new Vector2(1, 0); dr.pivot = new Vector2(.5f, 0);
        dr.offsetMin = new Vector2(110, 22); dr.offsetMax = new Vector2(-110, 198);
        var pf = Panel(dlg.transform, new Color(.24f, .27f, .40f));
        Place(pf.gameObject, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(18, 0), new Vector2(136, 136));
        dpor = Make("Portre", pf.transform).AddComponent<Image>();
        dpor.preserveAspect = true; dpor.raycastTarget = false;
        Stretch(dpor.rectTransform, 12, 12, 12, 12);
        dname = Txt(dlg.transform, "", 28, Yellow, TextAnchor.UpperLeft, true);
        Place(dname.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(176, -16), new Vector2(700, 36));
        dbody = Txt(dlg.transform, "", 30, Color.white, TextAnchor.UpperLeft);
        Stretch(dbody.rectTransform, 176, 26, 40, 58);
        dbody.horizontalOverflow = HorizontalWrapMode.Wrap;
        var h = Txt(dlg.transform, "[E]", 22, Yellow, TextAnchor.LowerRight);
        Stretch(h.rectTransform, 26, 12, 24, 10);
        dhint = h.gameObject;
        dlg.SetActive(false);

        // orta kart (olum, gun basligi, ozet)
        cBg = Panel(root, Navy);
        card = cBg.gameObject;
        Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(760, 330));
        cTitle = Txt(card.transform, "", 46, Yellow, TextAnchor.UpperCenter, true);
        Stretch(cTitle.rectTransform, 30, 0, 30, 34); cTitle.rectTransform.offsetMin = new Vector2(30, 220);
        cBody = Txt(card.transform, "", 30, Color.white, TextAnchor.UpperCenter);
        Stretch(cBody.rectTransform, 44, 60, 44, 112);
        cHint = Txt(card.transform, "", 22, new Color(1, 1, 1, .85f), TextAnchor.LowerCenter);
        Stretch(cHint.rectTransform, 30, 20, 30, 0); cHint.rectTransform.offsetMax = new Vector2(-30, -270);
        card.SetActive(false);

        fade = Box(root, new Color(0, 0, 0, 0));
        Stretch(fade.rectTransform);
        fade.raycastTarget = false;

        // CSE 4213 - UI & HUD: HUD her karede degil, GameEvents uzerinden yalniz degisimde guncellenir.
        GameEvents.OnStatsChanged += RefreshStatsHud;
        GameEvents.OnInventoryChanged += RefreshInventoryHud;
        GameEvents.OnBuffChanged += RefreshBuffHud;
        GameEvents.OnGoalChanged += Goal;
    }

    void OnDestroy()
    {
        GameEvents.OnStatsChanged -= RefreshStatsHud;
        GameEvents.OnInventoryChanged -= RefreshInventoryHud;
        GameEvents.OnBuffChanged -= RefreshBuffHud;
        GameEvents.OnGoalChanged -= Goal;
    }

    int lastStatsSig = int.MinValue, lastInvMask = int.MinValue, lastBuffSec = int.MinValue;
    bool lastShowHelp, lastBuyutec;

    void RefreshStatsHud()
    {
        var g = Game.I;
        if (!g || !stats) return;
        stats.text = g.showStats ? $"İmza {g.signs}/3   Ret {g.deaths}   Ataş {g.atasCep}   Mazeret {g.ammo}/{Game.MaxAmmo}" : "";
    }

    void RefreshBuffHud(int sec)
    {
        var g = Game.I;
        if (!g || !buff) return;
        buff.text = g.showStats && sec > 0 ? (Player.I && Player.I.termosT > 0 ? $"TERMOS {sec}" : $"KAFEİN {sec}") : "";
    }

    void RefreshInventoryHud()
    {
        var g = Game.I;
        if (!g || items == null) return;
        bool[] has = { g.su, g.cikolata, g.form, g.kart, g.cay, g.kupon, g.level != null && g.level.name == "Gun1" && !g.muhFed, g.dosya, g.randevu,
                       g.bardak && !g.su, g.buyutec, g.dolmaYarim, g.defterSayfa, g.defter };
        int shown = 0;
        for (int i = 0; i < has.Length; i++)
        {
            bool on = g.showStats && has[i];
            if (items[i].gameObject.activeSelf != on) items[i].gameObject.SetActive(on);
            if (on) items[i].rectTransform.anchoredPosition = new Vector2(-26 - 58 * shown++, 0);
        }
    }

    float hintT;
    void Update()
    {
        GameInput.Tick();
        PadCursorTick();
        var g = Game.I;
        if (g == null) return;
        PauseTick();
        InvTick();
        LensTick();

        // Degisim algilayici: yalniz deger degistiginde GameEvents tetiklenir (kare basi string tahsisi yok).
        int statsSig = (g.showStats ? 1 : 0) | (g.signs << 2) | (g.deaths << 6) | (g.atasCep << 14) | (g.ammo << 22);
        if (statsSig != lastStatsSig) { lastStatsSig = statsSig; GameEvents.RaiseStatsChanged(); }

        var p = Player.I;
        int buffSec = g.showStats && p && p.kafeinT > 0 ? Mathf.CeilToInt(p.kafeinT) : 0;
        if (buffSec != lastBuffSec) { lastBuffSec = buffSec; GameEvents.RaiseBuffChanged(buffSec); }

        int invMask = (g.showStats ? 1 : 0) | ((g.su ? 1 : 0) << 1) | ((g.cikolata ? 1 : 0) << 2) | ((g.form ? 1 : 0) << 3)
                    | ((g.kart ? 1 : 0) << 4) | ((g.cay ? 1 : 0) << 5) | ((g.kupon ? 1 : 0) << 6)
                    | ((g.level != null && g.level.name == "Gun1" && !g.muhFed ? 1 : 0) << 7) | ((g.dosya ? 1 : 0) << 8)
                    | ((g.randevu ? 1 : 0) << 9) | ((g.bardak && !g.su ? 1 : 0) << 10) | ((g.buyutec ? 1 : 0) << 11)
                    | ((g.dolmaYarim ? 1 : 0) << 12) | ((g.defterSayfa ? 1 : 0) << 13) | ((g.defter ? 1 : 0) << 14);
        if (invMask != lastInvMask) { lastInvMask = invMask; GameEvents.RaiseInventoryChanged(); }

        bool showHelp = g.showStats && !dlg.activeSelf;
        if (showHelp != lastShowHelp || g.buyutec != lastBuyutec)
        {
            lastShowHelp = showHelp; lastBuyutec = g.buyutec;
            help.enabled = showHelp;
            if (showHelp) help.text = "Tab: Defter   Esc: Menü";
        }
        MomTick();
        hintT += Time.unscaledDeltaTime;
        if (dhint.activeSelf) dhint.GetComponent<Text>().color = new Color(Yellow.r, Yellow.g, Yellow.b, Mathf.Repeat(hintT, .8f) < .5f ? 1 : .25f);
    }

    public void Hud(string a, string gl) { area.text = a; Goal(gl); }
    public void Goal(string gl, bool pop = false)
    {
        goal.text = gl == "" ? "" : "> " + gl;
        if (pop && gl != "") { StartCoroutine(Pop(goal.transform)); Sfx.Play("blip", .3f); }   // v6: hedef degisti, goze carpsin
    }

    // ---------- bildirim ----------
    // Not: Destroy (gecikmeli) kullanilir; fizik tetikleyicisi icinden cagrilabilir.
    public void Toast(string s, float dur = 3.5f, Color? col = null)
    {
        foreach (var o in toastList)
            if (o && o.name == s) return;   // ayni bildirim zaten ekranda
        var b = Panel(toasts, col ?? Red);
        b.gameObject.name = s;
        var t = Txt(b.transform, s, 25, Color.white, TextAnchor.MiddleCenter, true);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        Stretch(t.rectTransform);
        float w = Mathf.Min(1100, t.preferredWidth + 56);
        Place(b.gameObject, new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(w, 52));
        toastList.Add(b.gameObject);
        while (toastList.Count > 3)
        {
            var old = toastList[0];
            toastList.RemoveAt(0);
            if (old) { old.SetActive(false); Destroy(old); }
        }
        LayoutToasts();
        StartCoroutine(Pop(b.transform));
        StartCoroutine(KillToast(b.gameObject, dur));
        Sfx.Play("bildirim", .45f);
    }

    void LayoutToasts()
    {
        toastList.RemoveAll(o => o == null);
        int n = toastList.Count;
        for (int i = 0; i < n; i++)
            ((RectTransform)toastList[i].transform).anchoredPosition = new Vector2(0, -(n - 1 - i) * 60);
    }

    IEnumerator Pop(Transform t)
    {
        for (float k = 0; k < .12f && t; k += Time.unscaledDeltaTime) { t.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, k / .12f); yield return null; }
        if (t) t.localScale = Vector3.one;
    }

    IEnumerator KillToast(GameObject g, float d)
    {
        yield return new WaitForSecondsRealtime(d);
        if (g) { toastList.Remove(g); Destroy(g); LayoutToasts(); }
    }

    // ---------- fare yardimcilari ----------
    public static bool Over(RectTransform r, float pad = 0)
    {
        if (!r || !r.gameObject.activeInHierarchy) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, GameInput.MousePos(), View.I.uiCam, out var v)) return false;
        var rc = r.rect;
        return v.x >= rc.xMin - pad && v.x <= rc.xMax + pad && v.y >= rc.yMin - pad && v.y <= rc.yMax + pad;
    }

    // Gamepad imleci: yalniz pencere acikken gorunur, hep en ustte durur.
    Image padCur;
    void PadCursorTick()
    {
        bool on = GameInput.PadPointer && Game.I && (Game.I.locked > 0 || paused || Game.I.level == null);
        if (!padCur)
        {
            if (!on) return;
            padCur = Icon(root, "ui_el", Vector2.zero, new Vector2(44, 56), Mid);
            padCur.rectTransform.pivot = new Vector2(.12f, .95f);   // parmak ucu
        }
        padCur.enabled = on;
        if (!on) return;
        padCur.transform.SetAsLastSibling();
        padCur.rectTransform.anchoredPosition = LocalMouse((RectTransform)root);
    }

    // Fare son bakistan beri oynadi mi? Duran imlec klavye secimini ezmesin diye.
    static bool PointerMoved(ref Vector2 last)
    {
        Vector2 m = GameInput.MousePos();
        bool moved = (m - last).sqrMagnitude > 1;
        last = m;
        return moved;
    }

    static Vector2 LocalMouse(RectTransform r)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(r, GameInput.MousePos(), View.I.uiCam, out var v);
        return v;
    }
}
