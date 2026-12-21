using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Toplanti Daveti NPC'si. Rubrik: 5 durumlu FSM + GridAStar2D yol bulma + NpcPerception2D (Raycast2D gorus).
// Ayarlar MeetingInviteConfig.asset (NpcBehaviorConfig ScriptableObject) dosyasindan gelir.

// Toplanti Daveti — NPC Tipi 1 (CSE 4213: 5-Durumlu FSM + Raycast2D LOS + A* Grid Pathfinding + ScriptableObject).
// Durumlar: Patrol -> Alert -> Chase (A* ile engel asar) -> Attack (toplanti) / Flee (mazeret yiyince kacar).
public enum InviteState { Patrol, Alert, Chase, Attack, Flee }

public class Davet : MonoBehaviour, IHit
{
    [Header("Yapilandirma (ScriptableObject)")]
    public NpcBehaviorConfig config;                     // MeetingInviteConfig.asset ayarlari
    public InviteState fsmState = InviteState.Patrol;    // aktif FSM durumu

    public Vector2 home, pA, pB;                         // ev konumu ve devriye uclari (pA <-> pB)
    public float sight = 7f, speed = 3.6f, life = -1;    // yedek menzil/hiz; life > 0 ise sureli guvenlik daveti
    public static float graceUntil;                      // toplanti bitince kisa sure kimse yakalamaz
    SpriteRenderer sr;                                   // zarf gorunumu
    WorldLabel bang, busy;                               // "!" uyari ve "Mesgulum / Baska zaman" yazilari
    NpcPerception2D perception;                          // mesafe + Raycast2D gorus bileseni
    float t, cool, stunT, alertT, loseSightT, pathT, busyT; // t: salinim, cool: saldiri bekleme, stunT: kacis, alertT: uyari, loseSightT: iz kaybetme, pathT: A* yenileme, busyT: mesaj suresi
    Vector2 lastSeen, fleeTarget;                        // oyuncunun son goruldugu yer ve mazeret kacis noktasi
    readonly List<Vector2> astarPath = new List<Vector2>(); // A* tarafindan bulunan ara noktalar
    int pathIdx;                                         // astarPath icindeki siradaki hedef indeksi
    string[] msgs;                                       // yakalayinca acilan toplanti basliklari

    public Vector2 HitPos => (Vector2)transform.position + Vector2.up * .4f;   // mazeret carpisma merkezi
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    // Yeni Toplanti Daveti olusturur; MeetingInviteConfig.asset ve NpcPerception2D bilesenini baglar.
    public static Davet Add(Transform parent, Vector2 home, Vector2 pA, Vector2 pB, string[] msgs)
    {
        var sr = Art.Put("davet0", home, 12, parent);
        int npcLayer = LayerMask.NameToLayer("NPC");
        if (npcLayer >= 0) sr.gameObject.layer = npcLayer;
        Anim.Add(sr, Art.Frames("davet", 2), 6);
        var d = sr.gameObject.AddComponent<Davet>();
        d.config = NpcBehaviorConfig.Load("MeetingInviteConfig", 2.0f, 3.6f, 7.0f, 0.58f);
        d.perception = sr.gameObject.AddComponent<NpcPerception2D>();
        d.home = home; d.pA = pA; d.pB = pB; d.sr = sr; d.msgs = msgs;
        d.sight = d.config.detectionRange; d.speed = d.config.chaseSpeed;
        d.bang = WorldLabel.Add(sr.gameObject, "!", new Vector2(0, 1f), 36, UI.Red);
        d.bang.visible = false;
        var bg = new GameObject("busy"); bg.transform.SetParent(sr.transform, false);
        d.busy = WorldLabel.Add(bg, "Meşgulüm...", new Vector2(0, 1.1f), 18, new Color(.8f, .85f, 1f));
        d.busy.visible = false;
        WorldLabel.Add(new GameObject("dl").AddComponentAndParent(sr.transform), "Toplantı Daveti", new Vector2(0, -.45f), 16, new Color(1, .75f, .75f));
        return d;
    }

    // FSM durumunu degistirir ve GameEvents ile disariya bildirir.
    void SetFsm(InviteState next)
    {
        if (fsmState == next) return;
        fsmState = next;
        GameEvents.RaiseNpcStateChanged("Toplantı Daveti", next.ToString());
    }

    // Mazeret (F) isabet edince oyuncudan uzağa kacis noktasi belirleyip Flee durumuna gecer.
    public bool Hit()
    {
        var p = Player.I;
        Vector2 pos = transform.position;
        Vector2 away = p ? (pos - p.rb.position).normalized : Vector2.right;
        if (away.sqrMagnitude < .01f) away = Vector2.up;
        fleeTarget = pos + away * 4.5f;
        Stun(config ? config.fleeDuration : 3.5f, "Meşgulüm...");
        Sfx.Play("sersem", .6f);
        UI.I.Toast("Mazeret işe yaradı: \"Başka toplantım var.\"", 2.5f, new Color(.25f, .45f, .3f));
        return true;
    }

    // Daveti verilen sure boyunca sersemletip (Flee) uzerinde mesaj gosterir.
    public void Stun(float s, string text)
    {
        stunT = s;
        SetFsm(InviteState.Flee);
        if (busy) busy.text.text = text;
        astarPath.Clear();
    }

    // GridAStar2D uzerinden 8-yonlu en kisa yolu yeniden hesaplar.
    void RecomputePath(Vector2 from, Vector2 to)
    {
        astarPath.Clear();
        pathIdx = 0;
        if (GridAStar2D.Current != null)
        {
            var found = GridAStar2D.Current.FindPath(from, to, true);
            if (found.Count > 0) { astarPath.AddRange(found); return; }
        }
        astarPath.Add(to);
    }

    // A* yolundaki siradaki ara noktayi (waypoint) dondurur.
    Vector2 NextWaypoint(Vector2 pos, Vector2 fallback)
    {
        float reach = config ? config.waypointReachDistance : 0.35f;
        while (pathIdx < astarPath.Count && Vector2.Distance(pos, astarPath[pathIdx]) < reach) pathIdx++;
        return pathIdx < astarPath.Count ? astarPath[pathIdx] : fallback;
    }

    // Her karede Raycast2D algilamasini ve 5 durumlu FSM akisini (Patrol/Alert/Chase/Attack/Flee + Leash) yurutur.
    void Update()
    {
        var p = Player.I;
        float dt = Time.deltaTime;
        t += dt; cool -= dt; pathT -= dt;
        Vector2 pos = transform.position;
        if (busyT > 0) { busyT -= dt; if (busyT <= 0 && fsmState != InviteState.Flee && stunT <= 0) busy.visible = false; }

        if (life > 0 && Game.I.locked == 0)
        {
            life -= dt;
            if (life <= 0) { Puff.Spawn(pos, 8, transform.parent, new Color(1f, .8f, .8f)); Destroy(gameObject); return; }
        }

        // --- DURUM 5: FLEE (mazeret yiyince ya da sersemleyince kacis) ---
        if (fsmState == InviteState.Flee || stunT > 0)
        {
            stunT -= dt;
            bang.visible = false; busy.visible = true;
            sr.color = new Color(.65f, .65f, .78f);
            if (stunT > 1.8f && fleeTarget != Vector2.zero && Game.I.locked == 0)
            {
                if (pathT <= 0) { pathT = 0.35f; RecomputePath(pos, fleeTarget); }
                Vector2 wp = NextWaypoint(pos, fleeTarget);
                float fleeSpd = config ? config.fleeSpeed : 3.2f;
                transform.position = Vector2.MoveTowards(pos, wp, fleeSpd * dt);
                sr.flipX = wp.x < pos.x;
            }
            else transform.position = pos + new Vector2(Mathf.Sin(t * 30) * .01f, 0);

            if (stunT <= 0)
            {
                busy.visible = false; sr.color = Color.white; cool = .5f; fleeTarget = Vector2.zero;
                SetFsm(InviteState.Patrol);
            }
            return;
        }

        if (fsmState == InviteState.Attack) return;

        // --- ALGILAMA: Menzil + Raycast2D Gorus Hatti (Oyuncu veya Fotokopi Kopyasi) ---
        bool canSee = false; Vector2 target = pos; Kopya tk = null;
        float baseRange = config ? config.detectionRange : sight;
        float range = (fsmState == InviteState.Chase || fsmState == InviteState.Alert)
            ? baseRange * (config ? config.chaseRangeMultiplier : 1.5f) : baseRange;
        if (cool <= 0 && Game.I.locked == 0 && Time.time >= graceUntil)
        {
            float best = 999;
            if (p && !p.dead)
            {
                Vector2 pt = p.rb.position + Vector2.up * .5f;
                if (perception.CanSee(pos, pt, range))
                {
                    float d = Vector2.Distance(pos, pt);
                    if (d < best) { best = d; target = pt; canSee = true; }
                }
            }
            foreach (var k in Kopya.all)
            {
                if (perception.CanSee(pos, k.Pos, range))
                {
                    float d = Vector2.Distance(pos, k.Pos) * .7f;
                    if (d < best) { best = d; target = k.Pos; tk = k; canSee = true; }
                }
            }
        }

        // --- DURUM 1: PATROL ---
        if (fsmState == InviteState.Patrol)
        {
            bang.visible = false;
            if (canSee)
            {
                lastSeen = target;
                alertT = config ? config.alertDuration : 0.25f;
                Sfx.Play("atas", .45f);
                SetFsm(InviteState.Alert);
                return;
            }
            Vector2 goal = Vector2.Lerp(pA, pB, (Mathf.Sin(t * .5f) + 1) / 2) + Vector2.up * Mathf.Sin(t * 2f) * .3f;
            float patrolSpd = config ? config.patrolSpeed : 2.0f;
            transform.position = Vector2.MoveTowards(pos, goal, patrolSpd * dt);
            sr.flipX = goal.x < pos.x;
            return;
        }

        // --- DURUM 2: ALERT ---
        if (fsmState == InviteState.Alert)
        {
            bang.visible = true;
            alertT -= dt;
            if (canSee) lastSeen = target;
            transform.position = pos + Vector2.up * Mathf.Sin(t * 24f) * .015f;
            sr.flipX = lastSeen.x < pos.x;
            if (alertT <= 0)
            {
                loseSightT = config ? config.loseSightTime : 2.0f;
                RecomputePath(pos, lastSeen);
                SetFsm(InviteState.Chase);
            }
            return;
        }

        // --- DURUM 3: CHASE (A* Grid Pathfinding ile engel etrafindan takip) ---
        if (fsmState == InviteState.Chase)
        {
            bang.visible = true;
            if (canSee)
            {
                lastSeen = target;
                loseSightT = config ? config.loseSightTime : 2.0f;
                float atkRange = config ? config.attackRange : 0.58f;
                if (Vector2.Distance(pos, target) < atkRange)
                {
                    // --- DURUM 4: ATTACK ---
                    cool = config ? config.attackCooldown : 2.5f;
                    bang.visible = false;
                    if (tk)
                    {
                        tk.Taken();
                        Stun(6f, "Kopyayla toplantıda...");
                        return;
                    }
                    SetFsm(InviteState.Attack);
                    Game.I.StartCoroutine(Game.I.Lock(Caught()));
                    return;
                }
            }
            else
            {
                loseSightT -= dt;
                if (loseSightT <= 0) { GiveUp("izi kaybetti"); return; }
            }

            // Bolge siniri (leash): evinden cok uzaklastiysa ve oyuncu daha da uzaktaysa birakir.
            float maxHome = config ? config.maxChaseDistanceFromHome : 11.5f;
            float myHome = Vector2.Distance(pos, home);
            if (myHome > maxHome && p && Vector2.Distance(p.rb.position, home) > myHome) { GiveUp("bolge siniri"); return; }

            if (pathT <= 0)
            {
                pathT = config ? config.pathRecomputeInterval : 0.25f;
                RecomputePath(pos, lastSeen + Vector2.up * .1f);
            }
            Vector2 wp = NextWaypoint(pos, lastSeen);
            float chaseSpd = config ? Mathf.Max(speed, config.chaseSpeed) : speed;
            transform.position = Vector2.MoveTowards(pos, wp, chaseSpd * dt);
            sr.flipX = wp.x < pos.x;
        }
    }

    // Takibi birak: kisa "Baska zaman..." yazisi, devriyeye don, hemen tekrar kilitlenmesin.
    void GiveUp(string why)
    {
        astarPath.Clear();
        bang.visible = false;
        if (busy) { busy.text.text = "Başka zaman..."; busy.visible = true; }
        busyT = 1.2f;
        cool = 1.8f;
        SetFsm(InviteState.Patrol);
        Debug.Log($"OFIS davet takibi birakti: {why} ev={Vector2.Distance(transform.position, home):0.0}");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < astarPath.Count; i++)
        {
            Gizmos.DrawWireSphere(astarPath[i], 0.14f);
            if (i > 0) Gizmos.DrawLine(astarPath[i - 1], astarPath[i]);
        }
    }

    // Yakalandin: toplanti mini oyunu. Uyanik kalirsan devam, uyursan ret.
    IEnumerator Caught()
    {
        Game.I.invites++;
        Sfx.Play("bildirim", .6f);
        bool won = false;
        yield return UI.I.Meeting(msgs[UnityEngine.Random.Range(0, msgs.Length)], r => won = r);
        if (this)
        {
            if (life > 0)
            {
                // resepsiyonun cagirdigi sureli "guvenlik": isini yapti, gider
                Puff.Spawn(transform.position, 8, transform.parent, new Color(1f, .8f, .8f));
                Destroy(gameObject);
            }
            else
            {
                transform.position = home;
                Stun(6f, "Not alıyor...");
            }
        }
        graceUntil = Time.time + 3.5f;   // toplantidan cikinca 3.5 sn kimse davet etmez
        if (won) UI.I.Toast("Toplantı bitti. Karar: yeni toplantı.", 3f, UI.Blue);
        else Game.I.Kill("Toplantıda uyudun. Kamera açıktı.", "Toplantıya davet edildin");
    }
}
