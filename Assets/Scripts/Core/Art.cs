using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Sprite yukleme yardimcisi: tum cizimler Assets/Resources/Art altinda, adla yuklenir ve onbellekte tutulur.

// Sprite yukleme yardimcisi. Tum cizimler Assets/Resources/Art altinda.
public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    public static Font font, titleFont;

    public static Sprite S(string n)
    {
        if (!cache.TryGetValue(n, out var s))
        {
            s = Resources.Load<Sprite>("Art/" + n);
            if (s == null) Debug.LogWarning("Sprite yok: " + n);
            cache[n] = s;
        }
        return s;
    }

    public static Sprite[] Frames(string n, int k)
    {
        var a = new Sprite[k];
        for (int i = 0; i < k; i++) a[i] = S(n + i);
        return a;
    }

    public static SpriteRenderer Put(string n, Vector2 pos, int order, Transform parent)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(n);
        sr.sortingOrder = order;
        return sr;
    }
}
