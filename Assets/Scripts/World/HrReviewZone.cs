using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Kariyer Portali: "IK Inceliyor: 15 Saniye Ayrilma!" mini hayatta kalma etabi.
// Oyuncu inceleme alanina girince 15 sn geri sayim baslar. Alandan disari itilirse sayim durur ve +3 sn ceza eklenir.
// Sayim surerken sag kapinin ustunden donusumlu yukseklikte ret zarflari ucar. Sure bitince kapi acilir.
public class HrReview : MonoBehaviour
{
    public const float Duration = 15f, Penalty = 3f, FlyerEvery = 3.4f, WarnTime = .45f, PenaltyCooldown = 1.5f;
    // Inceleme alani: x 55'ten iceri girince baslar / devam eder, x 54'un soluna dusunce "alan disi" sayilir.
    public float xOut = 54f, xIn = 55f, xMax = 70f, groundY = 4f;
    // Donusumlu zarf yukseklikleri: yuksek zarf yerde durana degmez (rafa cikani vurur), alcak zarf raftakine degmez.
    public float[] flyerY = { 5.4f, 4.4f };

    public static HrReview I;
    public float left = Duration;
    public bool started, done, outside;
    public int penalties, flyersSpawned;

    Gate gate; GameObject patrol; Aile aile; Transform root;
    float spawnT, lastPenalty = -99;
    int shownSec = -1, alt;
    readonly List<GameObject> spawned = new List<GameObject>();

    public static HrReview Add(Level L, Gate gate, GameObject patrol, Aile aile)
    {
        var g = new GameObject("IK_Inceleme");
        g.transform.SetParent(L.R, false);
        var r = g.AddComponent<HrReview>();
        r.gate = gate; r.patrol = patrol; r.aile = aile; r.root = L.R;
        if (aile) aile.when = () => r.started && !r.done;   // anne balonu yalniz inceleme surerken saldirir
        I = r;
        L.onRespawn += r.ResetReview;
        gate.Text($"İK İnceliyor: {(int)Duration} sn");   // hedef yazisi CV yuklenince Prolog'da ayarlanir
        return r;
    }

    void OnDestroy() { if (I == this) I = null; }

    // Zemin hizasinda ince, duz renkli serit (beyaz dokudan; renk dogrudan uygulanir).
    static Sprite white;
    public static SpriteRenderer Strip(Transform parent, float x0, float x1, float y, Color c)
    {
        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0, .5f), 4);
        var g = new GameObject("IK_Alan_Seridi");
        g.transform.SetParent(parent, false);
        g.transform.position = new Vector2(x0, y);
        g.transform.localScale = new Vector3(x1 - x0, .12f, 1);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = white; sr.color = c; sr.sortingOrder = 2;
        return sr;
    }

    bool Inside(Vector2 p) => p.x >= xIn && p.x <= xMax && p.y > groundY - 1.5f && p.y < groundY + 9f;

    void Update()
    {
        if (done) return;
        var p = Player.I;
        if (!p || p.dead || Game.I.locked > 0 || UI.PauseBlock) return;
        Vector2 pp = p.rb.position;
        if (!started)
        {
            if (!Inside(pp)) return;
            Begin();
        }
        if (!outside && pp.x < xOut)
        {
            outside = true;
            if (Time.time - lastPenalty >= PenaltyCooldown)
            {
                lastPenalty = Time.time;
                penalties++;
                left = Mathf.Min(Duration, left + Penalty);
                UI.I.Toast("Alandan çıktın! İK bağlantısı koptu (+3 sn)", 1.6f, UI.Red);
                Sfx.Play("hata", .5f);
                Debug.Log($"OFIS ik inceleme alan disi: ceza +3 sn, kalan={left:0.0}");
            }
        }
        else if (outside && Inside(pp)) outside = false;

        if (!outside)
        {
            left -= Time.deltaTime;
            spawnT -= Time.deltaTime;
            if (spawnT <= 0)
            {
                spawnT = FlyerEvery;
                StartCoroutine(Incoming(flyerY[alt++ % flyerY.Length]));
            }
        }
        ShowTexts(false);
        if (left <= 0) Finish();
    }

    void Begin()
    {
        started = true; outside = false; left = Duration; spawnT = FlyerEvery; alt = 0;
        UI.I.Toast("İK başvurunu inceliyor! 15 sn alandan ayrılma!", 3f, UI.Yellow);
        Sfx.Play("bildirim", .6f);
        if (aile) aile.Engage();
        Debug.Log("OFIS ik inceleme basladi");
    }

    void ShowTexts(bool force)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(left));
        if (!force && s == shownSec) return;
        shownSec = s;
        UI.I.Goal($"İK inceliyor: {s} sn (Alandan ayrılma!)");
        gate.Text($"İK İnceliyor: {s} sn");
    }

    // Sag kenarda kisa kirmizi "!" uyarisi, ardindan sola ucan ret zarfi.
    IEnumerator Incoming(float y)
    {
        var warn = new GameObject("IK_Uyari");
        warn.transform.SetParent(root, false);
        warn.transform.position = new Vector2(xMax - .9f, y + .1f);
        WorldLabel.Add(warn, "!", Vector2.zero, 34, UI.Red);
        spawned.Add(warn);
        Sfx.Play("blip", .5f);
        yield return new WaitForSeconds(WarnTime);
        if (warn) Destroy(warn);
        if (done || !started) yield break;
        var f = Flyer.Spawn(root, "zarf0", new Vector2(xMax - .5f, y), 4.2f, xOut - .5f,
            "Ret zarfı: \"Sizi havuzda tutacağız.\"", "Başvurunuz olumsuz sonuçlandı");
        f.name = "IK_Zarf";
        spawned.Add(f.gameObject);
        flyersSpawned++;
    }

    void ClearSpawned(bool puff)
    {
        foreach (var g in spawned)
            if (g)
            {
                if (puff && g.GetComponent<Flyer>()) Puff.Spawn(g.transform.position, 6, root, new Color(1f, .55f, .55f));
                Destroy(g);
            }
        spawned.Clear();
    }

    void Finish()
    {
        done = true; left = 0;
        StopAllCoroutines();
        ClearSpawned(true);
        if (patrol)
        {
            Puff.Spawn(patrol.transform.position, 8, root, new Color(1f, .55f, .55f));
            patrol.SetActive(false);
        }
        gate.Text("Ön eleme geçildi");
        Vector2 gp = gate.transform.position;
        gate.Open();
        Sfx.Play("kontrol", .6f);
        Puff.Spawn(gp + Vector2.up * 2f, 16, root, UI.Yellow);
        Puff.Spawn(gp + new Vector2(-1.5f, 1f), 12, root, new Color(.55f, .85f, 1f));
        UI.I.Toast("Ön eleme geçildi! Gönder tuşuna koş!", 3.2f, UI.Green);
        UI.I.Goal("Başvuruyu gönder.", true);
        if (aile) aile.Bye("Aferin! Şimdi yemek ye.");
        Debug.Log($"OFIS ik inceleme bitti: ceza={penalties} zarf={flyersSpawned}");
    }

    // Olum (murekkep, zarf) ya da menuden yeniden baslatma: L.onRespawn ile sayim 15 sn'ye doner, alana tekrar girince baslar.
    public void ResetReview()
    {
        if (done) return;
        bool was = started;
        StopAllCoroutines();
        ClearSpawned(false);
        started = false; outside = false; left = Duration;
        if (was) ShowTexts(true);   // alana hic girilmediyse (or. captcha'da olum) hedef yazisina dokunma
    }
}
