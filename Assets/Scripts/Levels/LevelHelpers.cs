using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Bolumlerin ortak yardimcilari: sirali sohbet, dolap, konusma balonu, sizinti esprisi, yuruyen merdiven.

public static partial class Levels
{
    // v8: NPC once butun sohbetlerini sirayla soyler, sonra hep ayni kisa cumleyi (bittigi belli olsun, bastan sarmaz).
    public static IEnumerator Seq(int[] st, int i, string[][] sets, params string[] idle)
    {
        if (st[i] < sets.Length) return UI.I.Talk(sets[st[i]++]);
        return UI.I.Talk(idle);
    }

    // v8: kilitli dosya dolabi. Atasla acilir (kilit mini oyunu); icinden belge (+ odul) cikar.
    // id verilirse odul bir kez alinir: gun yeniden kurulsa da dolap acik kalir (Game.dolapTaken).
    public static SpriteRenderer Dolap(Level L, float x, float y, string title, string body, string photo, Action reward = null, string stamp = null, string id = null)
    {
        var sr = L.Deco("dolap", x, y, 3);
        bool open = id != null && Game.I.dolapTaken.Contains(id);
        if (open) sr.sprite = Art.S("dolap_acik");
        Interact.Add(sr.gameObject, "Aç", () => DolapUse(sr, () => open, () => { open = true; if (id != null) Game.I.dolapTaken.Add(id); }, title, body, photo, reward, stamp), 1.9f);
        return sr;
    }

    // Atasli dolap odulleri (gorev 017): personel karti yerine ekstra joker.
    public static void GiveJoker(int n) { Game.I.joker += n; UI.I.Toast($"+{n} Mini Oyun Jokeri   (Muhasebe · İK · Takvim)", 2.8f, new Color(.62f, .48f, .12f)); }
    public static void GiveTermos(int n) { Game.I.termos += n; UI.I.Toast($"+{n} Kahve Termosu   (C: iç)", 2.8f, new Color(.62f, .36f, .18f)); }
    public static void GiveAmmo(int n) { int got = Game.I.AddAmmo(n); UI.I.Toast(got > 0 ? $"+{got} mazeret (dolaptan)" : "Dolapta mazeret vardı. Cebin dolu.", 2.5f, new Color(.30f, .40f, .55f)); }
    const string JokerDoc = "Torpil Kartı.\nZorlandığın mini oyunda ipucu ya da 1 hata affı.\n\nMuhasebe fişleri · İK bandı · Genel Müdür takvimi";
    const string TermosDoc = "Sıcak. Kimin olduğu belli değil.\n\nC ya da çantadan iç:\n15 sn hız ve yüksek zıplama.";

    static IEnumerator DolapUse(SpriteRenderer sr, Func<bool> isOpen, Action setOpen, string title, string body, string photo, Action reward, string stamp)
    {
        var g = Game.I;
        if (isOpen()) { yield return UI.I.Talk("Deniz|Boş. Ataş izi bile kalmadı."); yield break; }
        if (g.atasCep <= 0)
        {
            Sfx.Play("hata", .3f);
            yield return UI.I.Talk("Deniz|Kilitli. İnce bir şey lazım. Tel gibi.");
            yield break;
        }
        int r = 0;
        yield return UI.I.Lockpick(x => r = x);
        if (r != 1) yield break;
        setOpen();
        sr.sprite = Art.S("dolap_acik");
        Puff.Spawn((Vector2)sr.transform.position + Vector2.up, 6, sr.transform.parent, new Color(.85f, .85f, .9f));
        yield return UI.I.Doc(title, body, photo, stamp);
        reward?.Invoke();
        Debug.Log("OFIS dolap acildi: " + title);
    }

    // Dunyada kisa sure gorunen soz (balon yerine tek kelime): "Dolu.", "Yavas!"
    static void Say(GameObject owner, string s, float dur = 1.1f, float y = 1.35f)
    {
        var g = new GameObject("Soz");
        g.transform.SetParent(owner.transform, false);
        WorldLabel.Add(g, s, new Vector2(0, y), 20, Color.white);
        UnityEngine.Object.Destroy(g, dur);
    }

    // Insanca sizinti: esya titrer, eski sahibi goz ucuyla gorunur, tek satir fisildar. Oyunu durdurmaz.
    static void Leak(SpriteRenderer sr, string s)
    {
        if (sr) Game.I.StartCoroutine(LeakCo(sr, s));
    }

    static IEnumerator LeakCo(SpriteRenderer sr, string s)
    {
        yield return new WaitForSeconds(.35f);   // diyalog kapansin, goz esyaya donsun
        if (!sr) yield break;
        float top = sr.sprite ? sr.sprite.bounds.size.y : 1;
        Say(sr.gameObject, s, 1.4f, top + .35f);
        Debug.Log("OFIS sizinti: " + sr.name + " " + s);
        var gh = Art.Put("silu_parilti0", sr.transform.position, sr.sortingOrder + 1, sr.transform.parent);
        const float Wob = .3f, Flash = .28f;
        for (float t = 0; t < Wob && sr; t += Time.deltaTime)
        {
            sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 55) * 3 * (1 - t / Wob));
            if (gh) gh.color = new Color(1, 1, 1, .22f * Mathf.Clamp01(1 - t / Flash));
            yield return null;
        }
        if (Game.auto && sr) Game.I.Shot("sizinti_" + sr.name);
        if (sr) sr.transform.localRotation = Quaternion.identity;
        if (gh) UnityEngine.Object.Destroy(gh.gameObject);
    }

    static Escalator Escalator(Level L, Vector2 a, bool reverse, string msg)
    {
        var sr = L.Deco("merdiven", a.x, a.y - .1f, 3);
        var e = sr.gameObject.AddComponent<Escalator>();
        e.a = a; e.b = a + new Vector2(8, 7);
        e.reverseOnce = reverse; e.reverseMsg = msg;
        return e;
    }

    static IEnumerator KidemliChoc()
    {
        yield return UI.I.Talk("Deniz|Çikolata?",
            "Kıdemli|ÇİKOLATA! Üç yıldır kimse bana bir şey vermedi.",
            "Kıdemli|Al. Benim acil durum mazeretlerim. Sadık'ın haberi yok.");
        int got = Game.I.AddAmmo(2);
        UI.I.Toast(got > 0 ? $"+{got} mazeret (Kıdemli'den)" : "Cebin dolu. Kıdemli kırgın.", 2.5f, new Color(.30f, .40f, .55f));
    }

    static IEnumerator Rise(SpriteRenderer sr, float y)
    {
        Vector2 p0 = sr.transform.position;
        for (float t = 0; t < .18f; t += Time.deltaTime) { sr.transform.position = new Vector2(p0.x, Mathf.Lerp(p0.y, y, t / .18f)); yield return null; }
        sr.transform.position = new Vector2(p0.x, y);
    }
}
