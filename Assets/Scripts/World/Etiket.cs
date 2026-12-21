using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Demirbas etiketi: nesne uzerinde minik nokta; yazisi yalniz buyutecin (Q) icinde okunur, okununca deftere islenir.

// Demirbas etiketi. Okununca (buyutecin ortasinda kisa sure) Game.clues'a eklenir.
public class Etiket : MonoBehaviour
{
    public static readonly List<Etiket> all = new List<Etiket>();
    public string id, text;
    public Func<string> textFn;
    public Vector2 off;
    public bool read;
    public float seen;
    public SpriteRenderer dot;
    public Vector2 Point => (Vector2)transform.position + off;
    public string Text => textFn != null ? textFn() : text;
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static Etiket Add(GameObject owner, string id, string text, Vector2 off, bool showDot = true)
    {
        var e = owner.AddComponent<Etiket>();
        e.id = id; e.text = text; e.off = off;
        if (Game.I && Game.I.clues.Contains(id)) e.read = true;
        if (showDot)
        {
            e.dot = Art.Put("etiket", Vector2.zero, 30, owner.transform);
            e.dot.transform.localPosition = new Vector3(off.x, off.y - 1.5f / 16f, 0);
        }
        return e;
    }
}
