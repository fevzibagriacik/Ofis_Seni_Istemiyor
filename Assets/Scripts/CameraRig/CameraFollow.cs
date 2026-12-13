using UnityEngine;
using UnityEngine.Tilemaps;

namespace OfisChibi.CameraRig
{
    // Smoothly follows the player and never shows the black area outside the level.
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("The level's outer walls; the camera stays inside their bounds.")]
        [SerializeField] Tilemap levelBounds;
        [Tooltip("Seconds the camera needs to catch up. Small = tight, large = floaty.")]
        [SerializeField] float smoothTime = 0.15f;
        [Tooltip("Extra room above the level's top wall so the HUD bar does not cover the top row.")]
        [SerializeField] float hudMarginTop = 1f;
        [Tooltip("Optional: adds a shake on top of the follow position.")]
        [SerializeField] CameraShake shake;

        Camera cam;
        Vector3 velocity;
        Bounds bounds;
        Vector3 followPosition; // smooth position without the shake

        void Awake()
        {
            cam = GetComponent<Camera>();
            levelBounds.CompressBounds();
            bounds = levelBounds.localBounds;
            bounds.max += new Vector3(0f, hudMarginTop, 0f);
        }

        // Start on the player, so the first frame does not slide in from the scene camera position.
        void Start()
        {
            if (target == null) return;
            Vector3 start = Clamp(target.position);
            followPosition = new Vector3(start.x, start.y, transform.position.z);
            transform.position = followPosition;
        }

        void LateUpdate() // after everything moved this frame
        {
            if (target == null) return;
            Vector3 goal = Clamp(target.position);
            goal.z = followPosition.z;
            followPosition = Vector3.SmoothDamp(followPosition, goal, ref velocity, smoothTime);
            transform.position = followPosition + (shake != null ? shake.Offset : Vector3.zero);
        }

        Vector3 Clamp(Vector3 p)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = bounds.size.x > 2f * halfW ? Mathf.Clamp(p.x, bounds.min.x + halfW, bounds.max.x - halfW) : bounds.center.x;
            p.y = bounds.size.y > 2f * halfH ? Mathf.Clamp(p.y, bounds.min.y + halfH, bounds.max.y - halfH) : bounds.center.y;
            return p;
        }
    }
}
