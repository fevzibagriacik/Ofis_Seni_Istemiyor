using UnityEngine;

// NPC algilama bileseni (CSE 4213 - Range + Physics2D.Raycast Line of Sight).
// Hem mesafeyi hem de duvar/zemin (Ground layer) arkasinda gorus hattinin acik olup olmadigini denetler.
public class NpcPerception2D : MonoBehaviour
{
    public LayerMask obstacleMask;           // gorus hattini kesecek katman maskesi (varsayilan: Ground)
    public Vector2 lastOrigin, lastTarget;   // son Raycast baslangic ve hedef noktasi (Gizmo cizimi icin)
    public bool lastHasSight;                // son kontrolun sonucu (true = engel yok, goruyor)
    public float lastRange;                  // son kontrol edilen algilama menzili

    // Varsayilan olarak yalnizca Ground katmanini engel kabul eden katman maskesini ayarlar.
    void Awake()
    {
        int g = LayerMask.NameToLayer("Ground");
        if (obstacleMask.value == 0)
            obstacleMask = g >= 0 ? (1 << g) : Physics2D.DefaultRaycastLayers;
    }

    // Mesafe + Physics2D.Raycast ile iki nokta arasinda gorus hatti (LOS) acik mi diye bakar.
    public bool CanSee(Vector2 origin, Vector2 target, float range)
    {
        lastOrigin = origin;
        lastTarget = target;
        lastRange = range;
        Vector2 delta = target - origin;
        float dist = delta.magnitude;
        if (dist > range) { lastHasSight = false; return false; }
        if (dist < 0.05f) { lastHasSight = true; return true; }

        RaycastHit2D hit = Physics2D.Raycast(origin, delta / dist, dist, obstacleMask);
        // Tek yonlu platformlar gorus hattini kesmesin; sadece kati duvar/zeminler kessin
        bool blocked = hit.collider != null && !hit.collider.isTrigger && hit.collider.GetComponent<PlatformEffector2D>() == null;
        lastHasSight = !blocked;
        return lastHasSight;
    }

    // Scene View'da algilama menzilini (sari cember) ve gorus isinini (yesil=acik, kirmizi=engelli) cizer.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(lastOrigin == Vector2.zero ? transform.position : (Vector3)lastOrigin, lastRange);
        if (lastRange > 0f)
        {
            Gizmos.color = lastHasSight ? Color.green : Color.red;
            Gizmos.DrawLine(lastOrigin, lastTarget);
        }
    }
}
