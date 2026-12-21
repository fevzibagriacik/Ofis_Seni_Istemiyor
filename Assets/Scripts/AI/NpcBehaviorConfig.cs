using UnityEngine;

// NPC yapay zeka davranis parametreleri (CSE 4213 - ScriptableObject & Inspector Tunability).
// Inspector'dan canli duzenlenebilir; Resources/Data/*.asset olarak kaydedilir.
[CreateAssetMenu(fileName = "NpcBehaviorConfig", menuName = "Ofis/NPC Behavior Config")]
public class NpcBehaviorConfig : ScriptableObject
{
    [Header("Kimlik")]
    public string npcTypeName = "Ofis NPC";

    [Header("Hareket Hizlari")]
    public float patrolSpeed = 2.0f;           // devriye hizi (birim/sn)
    public float chaseSpeed = 2.5f;            // kovalamaca hizi (birim/sn)
    public float fleeSpeed = 3.2f;             // kacis / eve donus hizi (birim/sn)

    [Header("Algilama (Menzil + Raycast2D LOS)")]
    public float detectionRange = 5.5f;        // ilk fark etme menzili
    public float chaseRangeMultiplier = 1.5f;  // takipteyken menzil carpani
    public float attackRange = 0.60f;          // saldiri/yakalama mesafesi
    public Vector2 eyeOffset = new Vector2(0f, 0.5f);   // Raycast cikis yuksekligi (goz hizasi)

    [Header("Bolge Siniri (Leash)")]
    [Tooltip("Evden bu kadar uzaklasinca ve oyuncu daha da uzaktaysa takibi birakip devriyeye doner.")]
    public float maxChaseDistanceFromHome = 11.5f;

    [Header("FSM Zamanlayicilari")]
    public float alertDuration = 0.25f;        // "!" uyari bekleme suresi
    public float investigateDuration = 1.6f;   // son gorulen noktada arama suresi
    public float loseSightTime = 2.0f;         // gorusten cikinca vazgecme suresi
    public float fleeDuration = 3.5f;          // mazeret yiyince sersemlik/kacis suresi
    public float attackCooldown = 2.5f;        // iki saldiri arasi bekleme suresi

    [Header("A* Yol Bulma")]
    public float pathRecomputeInterval = 0.25f; // A* yolunun kac sn'de bir yenilenecegi
    public float waypointReachDistance = 0.35f; // ara noktaya ulasilmis sayilma mesafesi

    // Resources/Data/<assetName>.asset dosyasini yukler; yoksa verilen varsayilan degerlerle uretir.
    public static NpcBehaviorConfig Load(string assetName, float patrolSpd, float chaseSpd, float range, float atkRange)
    {
        var cfg = Resources.Load<NpcBehaviorConfig>("Data/" + assetName);
        if (cfg != null) return cfg;
        cfg = CreateInstance<NpcBehaviorConfig>();
        cfg.npcTypeName = assetName;
        cfg.patrolSpeed = patrolSpd;
        cfg.chaseSpeed = chaseSpd;
        cfg.detectionRange = range;
        cfg.attackRange = atkRange;
        return cfg;
    }
}
