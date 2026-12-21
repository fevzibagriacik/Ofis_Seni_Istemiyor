using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Koridor pusucusu NPC'si ("Bir dakikan var mi?"). Rubrik: FSM + Raycast2D gorus + CorridorNpcConfig.asset ayarlari.

// "Bir dakikan var mi?" — NPC Tipi 2 (CSE 4213: 5-Durumlu FSM + Raycast2D LOS + A* Grid Pathfinding + ScriptableObject).
// Durumlar: Dormant -> Patrol -> Investigate (son gorulen konuma A* ile gider) -> Chase -> Attack -> Retreat (mazeretle geri kacar).
public enum CorridorState { Dormant, Patrol, Investigate, Chase, Attack, Retreat }

public class Ambusher : MonoBehaviour, IHit
{
    [Header("Yapilandirma (ScriptableObject)")]
    public NpcBehaviorConfig config;                        // CorridorNpcConfig.asset ayarlari
    public CorridorState fsmState = CorridorState.Dormant;  // aktif FSM durumu

    public float minX, maxX, speed = 1.3f;  // yuruyebilecegi koridor sinirlari ve yedek hiz
    public int state;                       // 0: kapida gizli, 1: disarida (aktif FSM), 2: savusturuldu
    public Action onGone;                   // mazeretle gidince tetiklenen geri cagirim
    public Func<bool> when;                 // opsiyonel cikis kosulu (null ise hemen cikar)
    SpriteRenderer door, man;               // kapi ve pusucu karakter sprite'lari
    BoxCollider2D block;                    // oyuncunun ustunden atlayamadigi dikey engel
    WorldLabel lbl;                         // bas ustu konusma yazisi ("Bir dakikan var mi?")
    NpcPerception2D perception;             // mesafe + Raycast2D gorus bileseni
    float t, cool, y0, doorX, invT, pathT;  // t: adim sekmesi, cool: sohbet bekleme, y0/doorX: kapi konumu, invT: arama suresi, pathT: A* yenileme
    int face = 1, patrolDir = 1, pathIdx;   // bakis yonu, devriye yonu ve A* ara nokta indeksi
    Vector2 lastSeen;                       // oyuncunun son goruldugu konum (Investigate hedefi)
    readonly List<Vector2> astarPath = new List<Vector2>(); // 4-yonlu A* yol listesi
    static readonly string[] Small = {
        "Hafta sonu ne yaptın? Ben de. Şimdi detaylı anlatayım.",
        "Bu toplantı mail olabilirdi. Gel, onu konuşalım.",
        "Excel'de hücre birleştirmeyi biliyor musun? Ben de bilmiyorum. Birlikte bakalım.",
        "\"Tümünü yanıtla\"ya bastım. 400 kişi. Ne yapalım sence?",
        "Kısa bir şey soracağım. (45 dakika sürdü.)",
        "Takvimine attım. Kabul etmedin ama geldin, güzel.",
        "Sunumu yarın sabaha yetiştiririz değil mi? \"Biz\" derken sen.",
    };

    public Vector2 HitPos => state == 1 && man ? (Vector2)man.transform.position + Vector2.up * .6f : new Vector2(-9999, -9999);
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    // Koridor kapisi, pusucu karakteri, engelleme collider'i ve tetik bolgesini kurar.
    public static Ambusher Add(Level L, float doorX, float y, Rect trigger, float minX, float maxX)
    {
        var door = L.Deco("kapi", doorX, y, 1);
        door.color = new Color(.85f, .88f, .95f);
        var a = door.gameObject.AddComponent<Ambusher>();
        a.config = NpcBehaviorConfig.Load("CorridorNpcConfig", 1.1f, 1.5f, 6.5f, 0.85f);
        a.perception = door.gameObject.AddComponent<NpcPerception2D>();
        a.door = door; a.doorX = doorX; a.y0 = y; a.minX = minX; a.maxX = maxX;
        a.man = Art.Put("pm0", new Vector2(doorX, y), 8, L.R);
        int npcLayer = LayerMask.NameToLayer("NPC");
        if (npcLayer >= 0) a.man.gameObject.layer = npcLayer;
        a.man.enabled = false;
        Blink.Add(a.man, "pm").enabled = false;
        var bg = new GameObject("blok"); bg.transform.SetParent(a.man.transform, false);
        a.block = bg.AddComponent<BoxCollider2D>(); a.block.size = new Vector2(.7f, 6f); a.block.offset = new Vector2(0, 3f);   // ustunden atlanmaz
        a.block.enabled = false;
        a.lbl = WorldLabel.Add(a.man.gameObject, "Bir dakikan var mı?", new Vector2(0, 1.5f), 18, Color.white);
        a.lbl.visible = false;
        var z = Zone.Make(L.R, trigger, "Pusu");
        z.enter = p => { if (a.state == 0 && Game.I.locked == 0 && (a.when == null || a.when())) a.Pop(); };
        z.stay = z.enter;
        return a;
    }

    // FSM durumunu degistirir ve GameEvents uzerinden bildirir.
    void SetFsm(CorridorState next)
    {
        if (fsmState == next) return;
        fsmState = next;
        GameEvents.RaiseNpcStateChanged("Bir Dakikan Var Mı?", next.ToString());
    }

    // Oyuncu tetik bolgesine girince kapidan aniden firlar ve Chase durumuna gecer.
    void Pop()
    {
        state = 1;
        Sfx.Play("kapi_acil", .7f);
        View.I.Shake(.1f, .25f);
        door.transform.localScale = new Vector3(.25f, 1, 1);   // kapi yana acildi
        door.transform.position = new Vector2(doorX - .4f, y0);
        man.enabled = true; man.GetComponent<Blink>().enabled = true;
        var p = Player.I;
        face = p && p.rb.position.x < doorX ? -1 : 1;
        patrolDir = face;
        man.flipX = face < 0;
        man.transform.position = new Vector2(doorX + face * .5f, y0);
        block.enabled = true; lbl.visible = true;
        Puff.Spawn(new Vector2(doorX, y0 + 1), 6, transform.parent, Color.white);
        var w = new GameObject("Unlem"); w.transform.SetParent(man.transform, false);
        WorldLabel.Add(w, "!", new Vector2(0, 2.1f), 34, UI.Red);
        Destroy(w, .8f);
        lastSeen = p ? p.rb.position : new Vector2(doorX + face * 2f, y0);
        SetFsm(CorridorState.Chase);
        Debug.Log("OFIS pusu: bir dakikan var mi?");
    }

    // Mazeret (F) isabet edince pusucuyu Retreat durumuna alip kapiya geri gonderir.
    public bool Hit()
    {
        if (state != 1) return false;
        state = 2;
        SetFsm(CorridorState.Retreat);
        StartCoroutine(Leave());
        return true;
    }

    IEnumerator Leave()
    {
        lbl.text.text = "Toplantın mı var? Sonra!";
        Sfx.Play("sersem", .6f);
        UI.I.Toast("Mazeret işe yaradı: \"Toplantım var.\"", 2.5f, new Color(.25f, .45f, .3f));
        block.enabled = false;
        yield return new WaitForSeconds(.6f);
        Vector2 a = man.transform.position, b = new Vector2(doorX, y0);
        man.flipX = b.x < a.x;
        for (float k = 0; k < .5f; k += Time.deltaTime) { man.transform.position = Vector2.Lerp(a, b, k / .5f); yield return null; }
        man.enabled = false; lbl.visible = false;
        door.transform.localScale = Vector3.one; door.transform.position = new Vector2(doorX, y0);
        Sfx.Play("kapi_acil", .4f);
        onGone?.Invoke();
        Debug.Log("OFIS pusu savusturuldu");
    }

    // 4-yonlu A* yolunu kullanarak koridorda hedefe dogru yurur.
    float StepAlongAStar(Vector2 pos, Vector2 goal, float moveSpeed, float dt)
    {
        if (pathT <= 0)
        {
            pathT = config ? config.pathRecomputeInterval : 0.25f;
            astarPath.Clear(); pathIdx = 0;
            if (GridAStar2D.Current != null)
            {
                var found = GridAStar2D.Current.FindPath(pos + Vector2.up * .5f, new Vector2(Mathf.Clamp(goal.x, minX, maxX), y0 + .5f), false);
                if (found.Count > 0) astarPath.AddRange(found);
            }
            if (astarPath.Count == 0) astarPath.Add(new Vector2(Mathf.Clamp(goal.x, minX, maxX), y0 + .5f));
        }
        while (pathIdx < astarPath.Count && Mathf.Abs(astarPath[pathIdx].x - pos.x) < 0.25f) pathIdx++;
        float targetX = pathIdx < astarPath.Count ? astarPath[pathIdx].x : Mathf.Clamp(goal.x, minX, maxX);
        float dx = targetX - pos.x;
        if (Mathf.Abs(dx) > 0.08f)
        {
            pos.x = Mathf.Clamp(pos.x + Mathf.Sign(dx) * moveSpeed * dt, minX, maxX);
            man.flipX = dx < 0;
        }
        return pos.x;
    }

    // Raycast2D ile oyuncuyu gorup gormedigini denetler; Patrol, Investigate, Chase, Attack durumlarini yonetir.
    void Update()
    {
        if (state != 1 || Game.I.locked > 0 || UI.PauseBlock) return;
        float dt = Time.deltaTime;
        t += dt; cool -= dt; pathT -= dt;
        var p = Player.I;
        if (!p || p.dead) return;

        Vector2 pos = man.transform.position;
        Vector2 eye = pos + (config ? config.eyeOffset : new Vector2(0, 0.5f));
        Vector2 pEye = p.rb.position + Vector2.up * .5f;
        float range = config ? config.detectionRange : 6.5f;
        bool sameFloor = Mathf.Abs(p.rb.position.y - y0) < 2.5f;
        bool canSee = sameFloor && perception.CanSee(eye, pEye, range);

        if (canSee)
        {
            lastSeen = p.rb.position;
            if (fsmState != CorridorState.Chase && fsmState != CorridorState.Attack)
            {
                lbl.text.text = "Bir dakikan var mı?";
                SetFsm(CorridorState.Chase);
            }
        }
        else if (fsmState == CorridorState.Chase)
        {
            invT = config ? config.investigateDuration : 1.6f;
            lbl.text.text = "Nereye gitti? (?)";
            SetFsm(CorridorState.Investigate);
        }

        float dx = p.rb.position.x - pos.x;
        switch (fsmState)
        {
            case CorridorState.Patrol:
                float pSpd = config ? config.patrolSpeed : speed * .85f;
                pos.x += patrolDir * pSpd * dt;
                if (pos.x >= maxX - .2f) { pos.x = maxX - .2f; patrolDir = -1; }
                else if (pos.x <= minX + .2f) { pos.x = minX + .2f; patrolDir = 1; }
                man.flipX = patrolDir < 0;
                lbl.text.text = "Bir dakikan var mı?";
                break;

            case CorridorState.Investigate:
                float iSpd = config ? config.patrolSpeed : speed;
                pos.x = StepAlongAStar(pos, lastSeen, iSpd, dt);
                if (Mathf.Abs(pos.x - Mathf.Clamp(lastSeen.x, minX, maxX)) < .4f)
                {
                    invT -= dt;
                    if (invT <= 0) { lbl.text.text = "Bir dakikan var mı?"; SetFsm(CorridorState.Patrol); }
                }
                break;

            case CorridorState.Chase:
                float cSpd = config ? Mathf.Max(speed, config.chaseSpeed) : speed;
                if (Mathf.Abs(dx) > .75f)
                    pos.x = StepAlongAStar(pos, p.rb.position, cSpd, dt);
                if (cool <= 0 && Mathf.Abs(dx) < (config ? config.attackRange : .85f) && Mathf.Abs(p.rb.position.y - y0) < 1.6f)
                {
                    cool = config ? config.attackCooldown : 2.5f;
                    SetFsm(CorridorState.Attack);
                    Game.I.StartCoroutine(Game.I.Lock(SmallTalk(Mathf.Sign(dx))));
                }
                break;
        }
        man.transform.position = new Vector2(pos.x, y0 + (Mathf.Repeat(t, .5f) < .25f ? 0 : 1f / 16));
    }

    // Oyuncuyu yakalayinca rastgele ofis sohbeti acip geri iter (Attack eylemi).
    IEnumerator SmallTalk(float dir)
    {
        Sfx.Play("bildirim", .5f);
        yield return UI.I.Talk("Çalışan|" + Small[UnityEngine.Random.Range(0, Small.Length)]);
        var p = Player.I;
        if (p && !p.dead) p.Knock(new Vector2((dir == 0 ? 1 : dir) * 13f, 6f));
        UI.I.Toast("45 dakika gitti. Mazeretin olsaydı...", 2.5f, UI.Red);
        if (state == 1) SetFsm(CorridorState.Chase);
        Debug.Log("OFIS pusu sohbet (geri itildi)");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        for (int i = 0; i < astarPath.Count; i++)
        {
            Gizmos.DrawWireSphere(astarPath[i], 0.14f);
            if (i > 0) Gizmos.DrawLine(astarPath[i - 1], astarPath[i]);
        }
    }
}
