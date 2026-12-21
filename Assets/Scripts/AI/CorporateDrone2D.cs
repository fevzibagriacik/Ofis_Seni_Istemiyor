using System.Collections.Generic;
using UnityEngine;

// Kurumsal "Acil Mail" drone'u (Gun 3 cephe). Rubrik: 5 durumlu FSM + GridAStar2D yol bulma + NpcPerception2D (Raycast2D gorus).
// Ayarlar Resources/Data/DroneNpcConfig.asset (NpcBehaviorConfig ScriptableObject) dosyasindan gelir.
// Durumlar: Patrol -> Alert (0.5 sn kirmizi tarama) -> Chase (A*) -> Attack (acil mail, geri iter) -> Retreat (eve doner).
// Ikinci temas kontrol noktasina gonderir. Mazeret (F): drone_sok, 5 sn kisa devre, sonra Retreat.
public enum DroneState { Patrol, Alert, Chase, Attack, Retreat }

public class CorporateDrone2D : MonoBehaviour, IHit
{
    [Header("Yapilandirma (ScriptableObject)")]
    public NpcBehaviorConfig config;               // DroneNpcConfig.asset ayarlari
    public DroneState fsmState = DroneState.Patrol; // aktif FSM durumu

    public Vector2 home, pA, pB;                   // ev konumu ve devriye uclari (pA <-> pB)
    public float leash = 10.5f;                    // evden bu kadar uzaklasinca kovalamayi birakir (bolge siniri)
    public static int contacts;                    // iki drone ortak temas sayaci: 2. temas = kontrol noktasi
    static float lastContact;                      // son temas zamani (20 sn temas olmazsa sayac sifirlanir)

    SpriteRenderer sr; Anim anim;                  // drone sprite'i ve pervane animasyonu
    NpcPerception2D eye; WorldLabel bang;          // Raycast2D gorus bileseni ve "!" uyari etiketi
    LineRenderer beam; Material beamMat;           // Alert/Chase sirasindaki kirmizi tarama isigi
    float t, stunT, alertT, loseT, pathT, atkT;    // t: salinim, stunT: kisa devre, alertT: uyari, loseT: iz kaybetme, pathT: A* yenileme, atkT: saldiri bekleme
    Vector2 lastSeen;                              // oyuncunun son goruldugu konum
    readonly List<Vector2> path = new List<Vector2>(); // A* tarafindan bulunan ara noktalar
    int pathIdx;                                   // path listesindeki siradaki hedef indeksi

    Vector2 Center => (Vector2)transform.position + new Vector2(0, .45f);      // drone'un orta noktasi (gorus/isik cikisi)
    public Vector2 HitPos => stunT > 0 ? new Vector2(-9999, -9999) : Center;   // sersemken mazeret hedefi olmaz
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    // Yeni drone olusturur; DroneNpcConfig, NpcPerception2D ve kirmizi tarama isigini baglar.
    public static CorporateDrone2D Add(Transform parent, Vector2 home, Vector2 pA, Vector2 pB)
    {
        var sr = Art.Put("drone0", home, 12, parent);
        sr.gameObject.name = "Drone";
        int npcLayer = LayerMask.NameToLayer("NPC");
        if (npcLayer >= 0) sr.gameObject.layer = npcLayer;
        var d = sr.gameObject.AddComponent<CorporateDrone2D>();
        d.sr = sr; d.home = home; d.pA = pA; d.pB = pB;
        d.anim = Anim.Add(sr, Art.Frames("drone", 2), 12);
        d.config = NpcBehaviorConfig.Load("DroneNpcConfig", 1.6f, 2.7f, 5.0f, 0.62f);
        d.leash = d.config.maxChaseDistanceFromHome;
        d.eye = sr.gameObject.AddComponent<NpcPerception2D>();
        d.bang = WorldLabel.Add(new GameObject("dr").AddComponentAndParent(sr.transform), "!", new Vector2(0, 1.05f), 34, UI.Red);
        d.bang.visible = false;
        WorldLabel.Add(new GameObject("dl").AddComponentAndParent(sr.transform), "Acil Mail", new Vector2(0, -.4f), 16, new Color(1f, .75f, .75f));
        // kirmizi tarama isigi (Alert/Chase)
        var bg = new GameObject("Isik"); bg.transform.SetParent(sr.transform, false);
        d.beam = bg.AddComponent<LineRenderer>();
        d.beamMat = new Material(Shader.Find("Sprites/Default"));
        d.beam.material = d.beamMat; d.beam.positionCount = 2; d.beam.useWorldSpace = true;
        d.beam.startWidth = .06f; d.beam.endWidth = .5f; d.beam.sortingOrder = 11;
        d.beam.startColor = new Color(1, .15f, .1f, .55f); d.beam.endColor = new Color(1, .15f, .1f, 0f);
        d.beam.enabled = false;
        return d;
    }

    // FSM durumunu degistirir ve olay sistemiyle (GameEvents) disariya bildirir.
    void SetFsm(DroneState next)
    {
        if (fsmState == next) return;
        fsmState = next;
        GameEvents.RaiseNpcStateChanged("Acil Mail Drone", next.ToString());
    }

    // Mazeret (F) isabet edince: drone 5 sn kisa devre yapar, sonra Retreat durumuna gecer.
    public bool Hit()
    {
        if (stunT > 0) return false;
        stunT = config ? config.fleeDuration : 5f;
        anim.enabled = false; sr.sprite = Art.S("drone_sok");
        bang.visible = false; beam.enabled = false;
        path.Clear();
        SetFsm(DroneState.Retreat);
        Sfx.Play("kivilcim", .6f);
        UI.I.Toast("Mazeret: \"Mail'i spam'e attım.\" Drone kısa devre!", 2.5f, new Color(.30f, .40f, .55f));
        Debug.Log("OFIS drone sersemledi");
        return true;
    }

    // GridAStar2D uzerinden hedefe giden en kisa yolu yeniden hesaplar.
    void Repath(Vector2 from, Vector2 to)
    {
        path.Clear(); pathIdx = 0;
        if (GridAStar2D.Current != null)
        {
            var found = GridAStar2D.Current.FindPath(from, to, true);
            if (found.Count > 0) { path.AddRange(found); return; }
        }
        path.Add(to);
    }

    // Hesaplanan A* yolundaki siradaki ara noktayi (waypoint) verir.
    Vector2 Next(Vector2 pos, Vector2 fallback)
    {
        float reach = config ? config.waypointReachDistance : .35f;
        while (pathIdx < path.Count && Vector2.Distance(pos, path[pathIdx]) < reach) pathIdx++;
        return pathIdx < path.Count ? path[pathIdx] : fallback;
    }

    // Drone'u hedef noktaya sabit hizla ucurur ve yonune gore sprite'i cevirir.
    void Fly(Vector2 goal, float speed, float dt)
    {
        // transform konumu ayak (alt orta pivot); hedef drone'un merkezi
        Vector2 pos = transform.position;
        Vector2 n = Vector2.MoveTowards(pos, goal - new Vector2(0, .45f), speed * dt);
        transform.position = n;
        if (Mathf.Abs(n.x - pos.x) > .001f) sr.flipX = n.x < pos.x;
    }

    // Her karede algilamayi (Raycast2D) ve 5 durumlu FSM gecislerini (Patrol/Alert/Chase/Attack/Retreat) yurutur.
    void Update()
    {
        var g = Game.I;
        if (g.locked > 0 || UI.PauseBlock) { beam.enabled = false; return; }
        float dt = Time.deltaTime;
        t += dt; pathT -= dt; atkT -= dt;
        if (contacts > 0 && Time.time - lastContact > 20f) contacts = 0;   // uzun sure temas yoksa sayac sifirlanir
        var p = Player.I;
        Vector2 me = Center;

        // sersem (mazeret): yerinde titrer, sonra eve doner
        if (stunT > 0)
        {
            stunT -= dt;
            transform.position += new Vector3(Mathf.Sin(t * 40) * .01f, -.15f * dt, 0);
            if (stunT <= 0) { anim.enabled = true; pathT = 0; }
            return;
        }

        bool see = false; Vector2 target = Vector2.zero;
        if (p && !p.dead && atkT <= 0 && Time.time >= Player.respawnGraceUntil)
        {
            target = p.rb.position + new Vector2(0, .55f);
            float range = config ? config.detectionRange : 5f;
            if (fsmState == DroneState.Chase || fsmState == DroneState.Alert) range *= config ? config.chaseRangeMultiplier : 1.4f;
            see = Vector2.Distance(target, home) < leash + 2 && eye.CanSee(me, target, range);
        }
        beam.enabled = fsmState == DroneState.Alert || (fsmState == DroneState.Chase && see);
        if (beam.enabled) { beam.SetPosition(0, me); beam.SetPosition(1, see ? target : lastSeen); }

        switch (fsmState)
        {
            case DroneState.Patrol:
            {
                bang.visible = false;
                if (see)
                {
                    lastSeen = target; alertT = config ? config.alertDuration : .5f;
                    Sfx.Play("bildirim", .4f);
                    SetFsm(DroneState.Alert);
                    break;
                }
                Vector2 goal = Vector2.Lerp(pA, pB, (Mathf.Sin(t * .45f) + 1) / 2) + Vector2.up * Mathf.Sin(t * 2.2f) * .25f;
                Fly(goal, config ? config.patrolSpeed : 1.6f, dt);
                break;
            }
            case DroneState.Alert:
                bang.visible = true;
                alertT -= dt;
                if (see) lastSeen = target;
                transform.position += new Vector3(0, Mathf.Sin(t * 26) * .012f, 0);
                if (alertT <= 0)
                {
                    loseT = config ? config.loseSightTime : 1.6f;
                    Repath(me, lastSeen);
                    SetFsm(DroneState.Chase);
                }
                break;
            case DroneState.Chase:
            {
                bang.visible = true;
                if (see)
                {
                    lastSeen = target;
                    loseT = config ? config.loseSightTime : 1.6f;
                    if (Vector2.Distance(me, target) < (config ? config.attackRange : .62f)) { SetFsm(DroneState.Attack); break; }
                }
                else if ((loseT -= dt) <= 0) { SetFsm(DroneState.Retreat); pathT = 0; break; }
                if (Vector2.Distance(me, home) > leash) { SetFsm(DroneState.Retreat); pathT = 0; Debug.Log("OFIS drone bolge siniri: eve donuyor"); break; }
                if (pathT <= 0) { pathT = config ? config.pathRecomputeInterval : .25f; Repath(me, lastSeen); }
                Fly(Next(me, lastSeen), config ? config.chaseSpeed : 2.7f, dt);
                break;
            }
            case DroneState.Attack:
                Attack(p);
                break;
            case DroneState.Retreat:
                bang.visible = false;
                if (pathT <= 0) { pathT = .4f; Repath(me, home + new Vector2(0, .45f)); }
                Fly(Next(me, home + new Vector2(0, .45f)), config ? config.fleeSpeed : 3.2f, dt);
                if (Vector2.Distance((Vector2)transform.position, home) < .35f) SetFsm(DroneState.Patrol);
                break;
        }
    }

    // acil mail: hafif geri it, ekran sarsilir. Ikinci temas: kontrol noktasi.
    void Attack(Player p)
    {
        atkT = config ? config.attackCooldown : 2.5f;
        bang.visible = false; beam.enabled = false;
        if (p && !p.dead)
        {
            contacts++; lastContact = Time.time;
            if (contacts >= 2)
            {
                contacts = 0;
                Debug.Log("OFIS drone ikinci temas: ret");
                Game.I.Kill("Acil mail drone'u ikinci kez yakaladı. Cephede mail okunmaz.", "Acil maile baktın");
            }
            else
            {
                float dir = Mathf.Sign(p.rb.position.x - transform.position.x); if (dir == 0) dir = 1;
                p.Knock(new Vector2(dir * 7f, 4.5f));
                Sfx.Play("bildirim", .7f); Sfx.Play("vurulma", .4f);
                View.I.Shake(.12f, .25f);
                UI.I.Toast("ACİL MAIL! Hemen bak!", 2.2f, UI.Red);
                Debug.Log("OFIS drone temas 1 (itti)");
            }
        }
        pathT = 0;
        SetFsm(DroneState.Retreat);
    }

    // Oyuncu yeniden dogunca: eve isinlan, devriyeye don, temas sayaci sifirlanir.
    public void ResetForRespawn()
    {
        stunT = 0; atkT = 0; pathT = 0; alertT = 0; loseT = 0;
        path.Clear();
        transform.position = home;
        if (anim) anim.enabled = true;
        bang.visible = false; beam.enabled = false;
        fsmState = DroneState.Patrol;
        GameEvents.RaiseNpcStateChanged("Acil Mail Drone", "Patrol");
    }

    void OnDestroy() { if (beamMat) Destroy(beamMat); }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        for (int i = 0; i < path.Count; i++)
        {
            Gizmos.DrawWireSphere(path[i], .12f);
            if (i > 0) Gizmos.DrawLine(path[i - 1], path[i]);
        }
    }
}
