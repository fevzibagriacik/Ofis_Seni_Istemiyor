using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tur 3: mini oyun penceresinin arkasinda oyunun gectigi yer gorunur (lobi, mutfak, bodrum...).
// Cizimler: Tasarimlar/kaynak/sprites9.py (mbg_*), 1 sprite pikseli = 4 arayuz birimi.
public partial class UI
{
    static readonly Dictionary<string, string> MiniPlace = new Dictionary<string, string>
    {
        { "KÂĞIT TOP", "mbg_kagit" }, { "OTOMAT", "mbg_otomat" }, { "RESEPSİYON", "mbg_resepsiyon" },
        { "SOHBET · MUHASEBE", "mbg_sohbet" }, { "ÇAY", "mbg_cay" }, { "DOLMA · ILIK", "mbg_dolma" },
        { "SULAMA", "mbg_sulama" }, { "SİGORTA", "mbg_sigorta" }, { "KİLİT", "mbg_kilit" },
        { "KİŞİLİK ENVANTERİ", "mbg_envanter" }, { "DEMİRBAŞ DEFTERİ", "mbg_defter" },
    };

    // Baslik seridi ile alt yardim seridi arasini doldurur; pencerenin ilk cocugudur, her seyin arkasinda kalir.
    static void Backdrop(Transform panel, string title, Vector2 size)
    {
        if (!MiniPlace.TryGetValue(title, out var sprite)) return;
        var im = Box(panel, Color.white);
        im.sprite = Art.S(sprite);
        im.raycastTarget = false;
        Place(im.gameObject, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 46), new Vector2(size.x - 16, size.y - 112));
        im.transform.SetAsFirstSibling();
    }
}

// Yazinin arkasinda, yazi kadar genis koyu zemin: acik renkli sahnelerde de okunur.
[DefaultExecutionOrder(500)]   // etiket yerine oturduktan sonra calissin, kamera kayarken geride kalmasin
public class TextPlate : MonoBehaviour
{
    public Text text;
    public float padX = 10, padY = 4;
    Image im;

    public static void Add(Text t, float alpha = .86f)
    {
        var g = UI.Make("Zemin", t.transform.parent);
        g.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
        var p = g.AddComponent<TextPlate>();
        p.im = g.AddComponent<Image>();
        p.im.raycastTarget = false;
        p.im.color = new Color(UI.Navy.r, UI.Navy.g, UI.Navy.b, alpha);
        p.im.enabled = false;
        p.text = t;
        p.alpha = alpha;
    }

    float alpha;
    string measured; int measuredSize; Vector2 pref;   // son olculen yazi

    void LateUpdate()
    {
        if (!text) { Destroy(gameObject); return; }
        bool on = text.enabled && text.gameObject.activeInHierarchy && text.text.Length > 0;
        im.enabled = on;
        if (!on) return;
        var tr = text.rectTransform;
        var r = (RectTransform)transform;
        // yazi kutusunun hangi kosesine yaslaniyorsa zemin de oraya yaslanir
        Vector2 al = Text.GetTextAnchorPivot(text.alignment);
        r.anchorMin = tr.anchorMin; r.anchorMax = tr.anchorMax; r.pivot = al;
        Vector2 corner = tr.anchoredPosition + Vector2.Scale(tr.sizeDelta, al - tr.pivot);
        if (measured != text.text || measuredSize != text.fontSize)
        {
            measured = text.text; measuredSize = text.fontSize;
            pref = new Vector2(text.preferredWidth, text.preferredHeight);
        }
        r.sizeDelta = pref + new Vector2(padX * 2, padY * 2);
        r.anchoredPosition = corner + new Vector2((al.x * 2 - 1) * padX, (al.y * 2 - 1) * padY);
        var c = im.color; c.a = alpha * text.color.a; im.color = c;
    }
}
