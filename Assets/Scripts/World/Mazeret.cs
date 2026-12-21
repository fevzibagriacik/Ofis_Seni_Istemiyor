using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// F ile atilan mazeret kagidi ve vurabildigi hedeflerin listesi (IHit).

// Mazeret fuzesinin vurabildigi seyler (Toplanti Daveti, aile balonu, kacan kutu, ucan zarf/kagit).
public interface IHit { Vector2 HitPos { get; } bool Hit(); }

public static class Hits { public static readonly List<IHit> all = new List<IHit>(); }

// F ile atilan mazeret kagidi.
public class Mazeret : MonoBehaviour
{
    Vector2 v; float life;
    public static void Spawn(Vector2 p, int dir, Transform parent)
    {
        var sr = Art.Put("mazeret", p, 15, parent);
        sr.flipX = dir < 0;
        var m = sr.gameObject.AddComponent<Mazeret>();
        m.v = new Vector2(dir * 11f, 2.2f);
    }
    void Update()
    {
        life += Time.deltaTime;
        v.y -= 8f * Time.deltaTime;
        transform.position += (Vector3)(v * Time.deltaTime);
        Vector2 p = transform.position;
        foreach (var h in Hits.all.ToArray())
        {
            if (h == null || Vector2.Distance(h.HitPos, p) > .85f) continue;
            if (h.Hit())
            {
                Puff.Spawn(p, 6, transform.parent, new Color(1f, .9f, .6f));
                Destroy(gameObject);
                return;
            }
        }
        if (life > 1.3f) Destroy(gameObject);
    }
}
