using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Buyutec mercegi (Q): dunyayi buyutur, demirbas etiketlerini yalniz mercek icinde okutur.

public partial class UI
{
    // =====================================================================================
    // ---------- buyutec mercegi (dunyada, Q) ----------
    // Dunya goruntusunu (320x180 RT) buyutur; Etiket yazilari yalniz mercegin icinde gorunur.
    bool lensOn;
    public static Vector2? lensAuto;    // test: mercegi bu dunya noktasina tut
    GameObject lensGo; RectTransform lensR, lensTags; RawImage lensRaw; Text lensHint;
    readonly Dictionary<Etiket, (RectTransform, Text)> lensTxt = new Dictionary<Etiket, (RectTransform, Text)>();
    const float LensD = 300, LensZ = 2.6f;

    void BuildLens()
    {
        lensGo = Make("Mercek", View.I.labels);
        lensR = Place(lensGo, Mid, Mid, Vector2.zero, new Vector2(LensD, LensD));
        var handle = Blk(lensGo.transform, new Color(.42f, .26f, .14f), new Vector2(LensD * .36f, -LensD * .36f), new Vector2(28, 120), new Vector2(.5f, 1));
        handle.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var ring = Make("Halka", lensGo.transform).AddComponent<Image>();
        ring.sprite = Art.S("ui_lens"); ring.color = new Color(.18f, .2f, .28f); ring.raycastTarget = false;
        Place(ring.gameObject, Mid, Mid, Vector2.zero, new Vector2(LensD + 18, LensD + 18));
        var glass = Make("Cam", lensGo.transform).AddComponent<Image>();
        glass.sprite = Art.S("ui_lens"); glass.color = Color.white; glass.raycastTarget = false;
        Place(glass.gameObject, Mid, Mid, Vector2.zero, new Vector2(LensD, LensD));
        glass.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        lensRaw = Make("Dunya", glass.transform).AddComponent<RawImage>();
        lensRaw.texture = View.I.rt; lensRaw.raycastTarget = false;
        Place(lensRaw.gameObject, Mid, Mid, Vector2.zero, new Vector2(LensD, LensD));
        lensTags = Place(Make("Etiketler", glass.transform), Mid, Mid, Vector2.zero, new Vector2(LensD, LensD));
        var tint = Box(glass.transform, new Color(.85f, .95f, 1f, .10f)); tint.raycastTarget = false; Stretch(tint.rectTransform);
        lensHint = Txt(lensGo.transform, "Q: kapat", 18, new Color(1, 1, 1, .75f), TextAnchor.UpperCenter, true);
        Place(lensHint.gameObject, Mid, new Vector2(.5f, 1), new Vector2(0, -LensD / 2 - 14), new Vector2(200, 26));
        lensGo.SetActive(false);
    }

    public void LensOff() { lensOn = false; if (lensGo) lensGo.SetActive(false); }

    void LensTick()
    {
        var g = Game.I;
        bool can = g != null && g.buyutec && g.showStats && g.level != null && g.locked == 0 && !paused && !invOpen
                   && Player.I && !Player.I.dead && !g.level.done;
        if (can && !Game.auto && GameInput.LensPressed()) { lensOn = !lensOn; Sfx.Play(lensOn ? "kagit" : "sec", .4f); }
        if (Game.auto) lensOn = lensAuto.HasValue;
        bool show = can && lensOn;
        if (!show) { if (lensGo && lensGo.activeSelf) lensGo.SetActive(false); return; }
        if (!lensGo) BuildLens();
        if (!lensGo.activeSelf) lensGo.SetActive(true);
        lensGo.transform.SetAsLastSibling();
        var lr = View.I.labels.rect;
        Vector2 m;
        if (Game.auto && lensAuto.HasValue) m = View.I.ToLabel(lensAuto.Value, out _);
        else RectTransformUtility.ScreenPointToLocalPointInRectangle(View.I.labels, GameInput.MousePos(), View.I.uiCam, out m);
        m = new Vector2(Mathf.Clamp(m.x, lr.xMin, lr.xMax), Mathf.Clamp(m.y, lr.yMin, lr.yMax));
        lensR.anchoredPosition = m;
        float uw = LensD / LensZ / lr.width, vh = LensD / LensZ / lr.height;
        lensRaw.uvRect = new Rect((m.x - lr.xMin) / lr.width - uw / 2, (m.y - lr.yMin) / lr.height - vh / 2, uw, vh);
        float dt = Time.deltaTime;
        for (int ei = 0; ei < Etiket.all.Count; ei++)
        {
            var e = Etiket.all[ei];
            if (!e || !e.isActiveAndEnabled) continue;
            Vector2 p = View.I.ToLabel(e.Point, out bool on);
            Vector2 loc = (p - m) * LensZ;
            bool vis = on && loc.magnitude < LensD / 2 + 60;
            if (!lensTxt.TryGetValue(e, out var tx))
            {
                var plate = Panel(lensTags, new Color(.92f, .94f, .98f));
                var pr = Place(plate.gameObject, Mid, new Vector2(.5f, 0), Vector2.zero, new Vector2(10, 10));
                var t = Txt(plate.transform, "", 17, Ink, TextAnchor.MiddleCenter);
                Stretch(t.rectTransform, 8, 4, 8, 4);
                tx = (pr, t); lensTxt[e] = tx;
            }
            tx.Item1.gameObject.SetActive(vis);
            if (!vis) continue;
            tx.Item2.text = e.Text;
            tx.Item2.color = e.read ? new Color(.45f, .2f, .1f) : Ink;
            tx.Item1.sizeDelta = new Vector2(Mathf.Min(320, tx.Item2.preferredWidth + 20), tx.Item2.preferredHeight + 12);
            tx.Item1.anchoredPosition = loc + new Vector2(0, 10);
            if (loc.magnitude < LensD * .3f)
            {
                e.seen += dt;
                if (!e.read && e.seen > .45f)
                {
                    e.read = true; g.clues.Add(e.id);
                    Sfx.Play("blip", .45f); Sfx.Play("cizim", .25f);
                    if (Game.IsCoreClue(e.id))
                    {
                        Toast($"Demirbaş Defteri güncellendi! ({g.CoreLedgerCount()}/8)", 2.6f, new Color(.42f, .26f, .52f));
                        if (g.CoreLedgerCount() >= 8) Levels.OnLedgerFull();   // sayim gecesinde masa hemen acilir
                    }
                    else if (Array.Exists(ExtraNotes, x => x.id == e.id)) Toast("Demirbaş Defteri: ek not eklendi.", 2.2f, new Color(.42f, .26f, .52f));
                    Debug.Log("OFIS etiket okundu: " + e.id + " | " + e.Text.Replace("\n", " / "));
                }
            }
        }
        // yok olan etiketlerin yazisi
        var dead = new List<Etiket>();
        foreach (var kv in lensTxt) if (!kv.Key) dead.Add(kv.Key);
        foreach (var k in dead) { if (lensTxt[k].Item1) Destroy(lensTxt[k].Item1.gameObject); lensTxt.Remove(k); }
    }
}
