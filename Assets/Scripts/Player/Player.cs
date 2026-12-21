using System.Collections;
using UnityEngine;

// Deniz: yurume, ziplama, tek yonlu platformdan inme, yuruyen merdiven, etkilesim, mazeret atma.
// Gorunum ayri bir alt nesnede ve 1/16 birim pixel izgarasina oturtulur (titreme olmasin).
public class Player : MonoBehaviour
{
    public static Player I;
    public static float autoH;   // otomatik test icin sanal yon tusu
    public static bool legacyPlatform;   // test: eski (titreyen) hareketli platform mantigi, olcum icin
    Vector2 platVel;             // son adimda uzerinde durulan hareketli platformun (asansor) hizi
    Transform platT;             // o platform: gorunum onun pixel konumuna gore hizalanir
    public Transform Vis => vis;
    public Rigidbody2D rb;
    public BoxCollider2D box;
    public SpriteRenderer sr;
    Transform vis;
    public bool dead, grounded;
    public float slipT, kafeinT, termosT;   // termos: kafein + biraz daha yuksek ziplama
    public Escalator riding;
    float rideT; int rideDir;
    float coyote, jbuf, animT, blinkT, h, throwCool, airMinVy, noAmmoT;
    float dustT;
    int airJumps, face = 1;
    public int Face => face;
    bool wasGrounded;
    Vector2 knock;
    float selfVx;
    Vector3 squash = Vector3.one;
    Collider2D groundCol;
    Sprite[] idle, run;
    Sprite jump, fall, hurt;
    readonly RaycastHit2D[] hits = new RaycastHit2D[6];
    ContactFilter2D filt;
    Interact near;

    [Header("Yapilandirma (ScriptableObject)")]
    public PlayerConfig config;
    Animator anim;
    bool customPose;

    float Spd => (kafeinT > 0 ? config.moveSpeed * config.caffeineSpeedMultiplier : config.moveSpeed) * (Game.I.koli ? config.koliSpeedMultiplier : 1f);
    float JumpNow => config.jumpVelocity * (Game.I.koli ? config.koliJumpMultiplier : 1f) * (termosT > 0 ? 1.12f : 1f);
    public float H => h;

    // Deniz karakterini olusturur ve sahneye yerlestirir.
    public static Player Spawn(Vector2 p, Transform parent)
    {
        var go = new GameObject("Deniz");
        go.transform.SetParent(parent, false);
        go.transform.position = p;
        return go.AddComponent<Player>();
    }

    // PlayerConfig, AnimatorController, Continuous Rigidbody2D ve sifir surtunmeli BoxCollider2D kurar.
    void Awake()
    {
        I = this;
        config = PlayerConfig.Load();
        GameInput.EnsureInit();
        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) gameObject.layer = pLayer;
        vis = new GameObject("gorunum").transform;
        vis.SetParent(transform, false);
        sr = vis.gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        // CSE 4213 - Visuals & Animation: AnimatorController ile Idle/Run/Jump/Fall/Hurt gecisleri
        var ctrl = Resources.Load<RuntimeAnimatorController>("Anim/Deniz");
        if (ctrl != null)
        {
            anim = vis.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
        }
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f; rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        box = gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(.46f, .9f); box.offset = new Vector2(0, .47f); box.edgeRadius = .02f;
        box.sharedMaterial = new PhysicsMaterial2D("kaygan") { friction = 0, bounciness = 0 };
        filt = new ContactFilter2D { useTriggers = false };
        filt.SetLayerMask(Physics2D.AllLayers);
        idle = Art.Frames("deniz_idle", 2); run = Art.Frames("deniz_run", 4);
        jump = Art.S("deniz_jump"); fall = Art.S("deniz_fall"); hurt = Art.S("deniz_hurt");
        sr.sprite = idle[0];
        Carry.Attach(this);
    }

    // Kilit: diyalog/mini oyun/kart acikken ya da bolum bittiyse (imza, gun sonu kartlari) karakter hareket etmez.
    bool Locked => dead || Game.I.locked > 0 || (Game.I.level != null && Game.I.level.done) || UI.PauseBlock;

    // Her karede girdi okur (hareket, jump buffer, mazeret, E etkilesimi) ve animasyonu gunceller.
    void Update()
    {
        if (Locked)
        {
            h = 0;
            if (near) { near.Highlight(false); near = null; }
            if (!dead) Animate();
            return;
        }
        h = GameInput.MoveX();
        if (Game.auto && autoH != 0) h = autoH;
        if (h != 0) face = h > 0 ? 1 : -1;
        if (GameInput.JumpPressed()) jbuf = config.jumpBufferTime;
        throwCool -= Time.deltaTime; noAmmoT -= Time.deltaTime;
        if (kafeinT > 0) kafeinT -= Time.deltaTime;
        if (termosT > 0) termosT -= Time.deltaTime;
        if (GameInput.ThrowPressed()) Throw();

        var n = Interact.Nearest(rb.position + Vector2.up * .5f);
        if (n != near) { if (near) near.Highlight(false); near = n; if (near) near.Highlight(true); }
        if (near && GameInput.InteractPressed()) { near.Highlight(false); var x = near; near = null; Sfx.Play("sec", .4f); x.Run(); }
        Animate();
    }

    // Mazeret kagidi (F) firlatir, cephaneyi azaltip GameEvents ile HUD'a bildirir.
    public void Throw()
    {
        if (throwCool > 0 || riding) return;
        if (Game.I.ammo <= 0)
        {
            if (noAmmoT <= 0) { noAmmoT = 2; UI.I.Toast("Mazeretin kalmadı.", 2f, new Color(.4f, .4f, .45f)); }
            return;
        }
        Game.I.ammo--;
        GameEvents.RaiseStatsChanged();
        throwCool = config.throwCooldown;
        Mazeret.Spawn(rb.position + new Vector2(face * .35f, .55f), face, transform.parent);
        Sfx.Play("mazeret", .6f, .1f);
        squash = new Vector3(1.1f, .92f, 1);
    }

    // Animator parametrelerini (Speed, Grounded, Vy, Hurt) gunceller; kosu tozunu uretir.
    void Animate()
    {
        animT += Time.deltaTime;
        if (customPose) return;
        if (h != 0 && !riding) sr.flipX = h < 0;
        if (grounded && !riding && Mathf.Abs(selfVx) > 5f)
        {
            dustT -= Time.deltaTime;
            if (dustT <= 0)
            {
                dustT = .26f;
                Puff.Spawn(rb.position - new Vector2(Mathf.Sign(selfVx) * .3f, 0), 1, transform.parent, new Color(1, 1, 1, .5f));
            }
        }
        if (anim != null)
        {
            if (!anim.enabled) anim.enabled = true;
            anim.SetFloat("Speed", riding ? 0f : Mathf.Abs(selfVx));
            anim.SetBool("Grounded", riding || grounded);
            anim.SetFloat("Vy", rb.linearVelocity.y);
            anim.SetBool("Hurt", dead);
        }
        else
        {
            if (riding) { sr.sprite = idle[0]; return; }
            if (!grounded) sr.sprite = rb.linearVelocity.y > 0 ? jump : fall;
            else if (Mathf.Abs(selfVx) > .6f) sr.sprite = run[(int)(animT * 12) % 4];
            else
            {
                blinkT += Time.deltaTime;
                if (blinkT > 3.2f) blinkT = 0;
                sr.sprite = blinkT > 3.05f ? idle[1] : idle[0];
            }
        }
        sr.color = kafeinT > 0 && Mathf.Repeat(animT, .3f) < .15f ? new Color(1f, .85f, .7f) : Color.white;
    }

    // Gorunumu pixel izgarasina oturt + ezilme/uzama
    void LateUpdate()
    {
        Vector3 p = transform.position;
        float sy = Mathf.Round(p.y * 16) / 16;
        if (!legacyPlatform && platT && grounded)
        {
            // hareketli platformda (asansor): platformun pixel konumuna gore hizala, aradaki 1 px titreme olmasin
            float py = platT.position.y;
            sy = Mathf.Round(py * 16) / 16 + Mathf.Round((p.y - py) * 16) / 16;
        }
        vis.position = new Vector3(Mathf.Round(p.x * 16) / 16, sy, p.z);
        squash = Vector3.Lerp(squash, Vector3.one, 1 - Mathf.Exp(-14 * Time.deltaTime));
        vis.localScale = new Vector3(Mathf.Round(squash.x * 16) / 16, Mathf.Round(squash.y * 16) / 16, 1);
    }

    // BoxCollider2D.Cast ile karakterin zeminde olup olmadigini (bagil hizla) kontrol eder.
    void CheckGround()
    {
        grounded = false; groundCol = null;
        // yukselen asansorde bagil hiz kullanilir: platformla birlikte cikarken de yerde sayilir (eskiden havada sayiliyordu)
        float rel = rb.linearVelocity.y - (legacyPlatform ? 0f : platVel.y);
        if (rel > .5f) return;
        int k = box.Cast(Vector2.down, filt, hits, .07f);
        for (int i = 0; i < k; i++)
        {
            if (hits[i].normal.y > .6f && hits[i].collider != box)
            {
                grounded = true; groundCol = hits[i].collider;
                return;
            }
        }
    }

    // Fizik adimi: coyote time, jump buffering, degisken ziplama kesimi, kafein cift ziplama ve hareketli platform uyumu.
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (dead) return;
        if (riding) { Ride(dt); return; }
        CheckGround();
        if (!grounded) airMinVy = Mathf.Min(airMinVy, rb.linearVelocity.y);
        if (grounded && !wasGrounded)
        {
            if (airMinVy < -7f) { squash = new Vector3(1.25f, .78f, 1); Sfx.Play("inis", .35f, .1f); Puff.Spawn(rb.position, 4, transform.parent); }
            Carry.I?.Landed(airMinVy);
            airMinVy = 0;
        }
        wasGrounded = grounded;
        if (grounded) airJumps = 1;
        coyote = grounded ? config.coyoteTime : coyote - dt;
        jbuf -= dt;
        slipT -= dt;

        Vector2 pv = Vector2.zero;
        Mover mp = null;
        if (grounded && groundCol)
        {
            mp = groundCol.GetComponentInParent<Mover>();
            if (mp) pv = mp.vel;
        }
        platVel = pv; platT = mp ? mp.transform : null;

        float target = h * Spd;
        float acc = grounded ? (slipT > 0 ? config.slipAcceleration : config.groundAcceleration) : config.airAcceleration;
        if (slipT > 0 && grounded && h == 0) acc = 1.2f;
        selfVx = Mathf.MoveTowards(selfVx, target, acc * dt);
        if (Locked) selfVx = Mathf.MoveTowards(selfVx, 0, 60 * dt);

        float vy = rb.linearVelocity.y;
        bool held = GameInput.JumpHeld() || (Game.auto && jbuf > -.3f);
        bool down = GameInput.DownHeld();
        bool jumped = false;
        if (!Locked && jbuf > 0 && grounded && down && groundCol && groundCol.GetComponent<PlatformEffector2D>())
        {
            StartCoroutine(DropThrough(groundCol));
            jbuf = 0;
        }
        else if (!Locked && jbuf > 0 && coyote > 0)
        {
            vy = JumpNow; jbuf = 0; coyote = 0; jumped = true;
            Jumped(false);
        }
        else if (!Locked && jbuf > 0 && kafeinT > 0 && airJumps > 0 && !grounded)
        {
            vy = config.jumpVelocity * .92f; jbuf = 0; airJumps = 0; jumped = true;
            Jumped(true);
        }
        if (vy > 0 && !held) vy += Physics2D.gravity.y * rb.gravityScale * config.jumpCutGravityMultiplier * dt;
        if (legacyPlatform) { if (grounded && pv.y < 0) vy = Mathf.Min(vy, pv.y); }
        else if (grounded && mp && !jumped) vy = pv.y;   // asansore yapis: birlikte in/cik (carpisma itmesi yok, titreme yok)
        if (knock.y != 0) { vy = knock.y; knock.y = 0; }
        vy = Mathf.Max(vy, -config.maxFallSpeed);
        knock.x = Mathf.MoveTowards(knock.x, 0, 26 * dt);
        float push = Locked ? 0f : Push.At(rb.position);   // v7: buhar jeti / ruzgar (Parts7.Push)
        rb.linearVelocity = new Vector2(selfVx + pv.x + knock.x + push, vy);
    }

    void Jumped(bool dbl)
    {
        Carry.I?.Jumped();
        squash = dbl ? new Vector3(.85f, 1.2f, 1) : new Vector3(.8f, 1.22f, 1);
        Sfx.Play(dbl ? "cift_ziplama" : "ziplama", .5f, .07f);
        Puff.Spawn(rb.position, dbl ? 5 : 3, transform.parent);
    }

    public void AutoJump() { jbuf = .14f; }

    // S+Space ile tek yonlu platformdan asagi inmek icin carpisma 0.35 sn kapatilir.
    IEnumerator DropThrough(Collider2D c)
    {
        Physics2D.IgnoreCollision(box, c, true);
        yield return new WaitForSeconds(.35f);
        if (c && box) Physics2D.IgnoreCollision(box, c, false);
    }

    public void Knock(Vector2 v) { knock = v; selfVx = 0; squash = new Vector3(.8f, 1.2f, 1); Carry.I?.Knocked(); }

    // ---------- yuruyen merdiven ----------
    public void StartRide(Escalator e)
    {
        riding = e; rideT = 0; rideDir = 1;
        rb.bodyType = RigidbodyType2D.Kinematic; rb.linearVelocity = Vector2.zero;
        selfVx = 0; sr.flipX = false;
    }

    public void Reverse() { rideDir = -1; }

    void Ride(float dt)
    {
        var e = riding;
        rideT += rideDir * dt * e.speed / Vector2.Distance(e.a, e.b);
        e.Progress(this, rideT, rideDir);
        bool jumpOff = GameInput.KeyHeld(KeyCode.Space) && rideT > .1f && Game.I.locked == 0;
        if (rideT >= 1 || rideT <= 0 || jumpOff)
        {
            Vector2 end = rideT >= 1 ? e.b + new Vector2(.4f, .05f) : rideT <= 0 ? e.a + new Vector2(-.6f, .05f) : Vector2.Lerp(e.a, e.b, rideT) + Vector2.up * .1f;
            EndRide();
            rb.position = end; transform.position = end;
            if (jumpOff) { rb.linearVelocity = new Vector2(0, config.jumpVelocity); Jumped(false); }
            return;
        }
        rb.MovePosition(Vector2.Lerp(e.a, e.b, rideT));
    }

    public void EndRide()
    {
        if (riding) riding.Done(this);
        riding = null;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
    }

    // ---------- olum / yeniden dogma ----------
    public IEnumerator DieAnim()
    {
        if (riding) EndRide();
        dead = true;
        customPose = false;
        kafeinT = 0; termosT = 0;
        if (anim) anim.SetBool("Hurt", true);
        sr.sprite = hurt; sr.color = Color.white;
        box.enabled = false;
        rb.linearVelocity = new Vector2(0, 9f);
        View.I.Shake(.25f, .3f);
        Sfx.Play("vurulma", .6f);
        yield return new WaitForSeconds(.35f);
        Sfx.Play("olum", .55f);
        yield return new WaitForSeconds(.55f);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    public static float respawnGraceUntil;   // yeniden dogunca kisa sure kamera ve drone kilitlenmez

    // Olumden sonra karakteri kontrol noktasina koyar, 2.2 sn koruma verir ve kamera/drone'lari sifirlar.
    public void Respawn(Vector2 p)
    {
        respawnGraceUntil = Time.time + 2.2f;
        foreach (var cam in FindObjectsByType<SecurityCamera2D>(FindObjectsSortMode.None)) cam.ResetForRespawn();
        foreach (var dr in FindObjectsByType<CorporateDrone2D>(FindObjectsSortMode.None)) dr.ResetForRespawn();
        CorporateDrone2D.contacts = 0;
        rb.bodyType = RigidbodyType2D.Dynamic;
        box.enabled = true;
        rb.position = p; transform.position = p;
        rb.linearVelocity = Vector2.zero; selfVx = 0; knock = Vector2.zero;
        dead = false; customPose = false;
        if (anim) { anim.enabled = true; anim.SetBool("Hurt", false); }
        sr.sprite = idle[0];
        View.I.Snap();
    }

    // Test ve ara sahneler icin: oyuncuyu bir noktaya yerlestir.
    public void Teleport(Vector2 p)
    {
        if (riding) EndRide();
        rb.position = p; transform.position = p; rb.linearVelocity = Vector2.zero; selfVx = 0; knock = Vector2.zero;
        platVel = Vector2.zero; platT = null;
        View.I.Snap();
    }

    public void SetPose(string spriteName) { customPose = true; if (anim) anim.enabled = false; sr.sprite = Art.S(spriteName); }
}
