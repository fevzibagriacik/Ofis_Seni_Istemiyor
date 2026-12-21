using UnityEngine;

// Oyuncu hareket ve game-feel parametreleri (ScriptableObject).
// Inspector'dan canli ayarlanabilir; Resources/Data/PlayerConfig.asset olarak saklanir.
[CreateAssetMenu(fileName = "PlayerConfig", menuName = "Ofis/Player Config")]
public class PlayerConfig : ScriptableObject
{
    [Header("Hareket")]
    public float moveSpeed = 6.0f;
    public float jumpVelocity = 11.5f;
    public float groundAcceleration = 70f;
    public float airAcceleration = 38f;
    public float slipAcceleration = 4f;

    [Header("Game Feel")]
    public float coyoteTime = 0.10f;
    public float jumpBufferTime = 0.14f;
    public float jumpCutGravityMultiplier = 1.3f;
    public float maxFallSpeed = 17f;

    [Header("Durum Carpanlari")]
    public float caffeineSpeedMultiplier = 1.35f;
    public float koliSpeedMultiplier = 0.62f;
    public float koliJumpMultiplier = 0.72f;
    public float throwCooldown = 0.35f;

    static PlayerConfig cached;
    public static PlayerConfig Load()
    {
        if (cached == null) cached = Resources.Load<PlayerConfig>("Data/PlayerConfig");
        if (cached == null) cached = CreateInstance<PlayerConfig>();
        return cached;
    }
}
