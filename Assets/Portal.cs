using UnityEngine;

public class Portal : MonoBehaviour
{
    [SerializeField] private Transform target;                          // where the player goes
    [SerializeField] private Vector2 reach = new Vector2(0.5f, 1.5f);   // extra activation area around the portal

    private Collider2D portalCollider;
    private Transform player;
    private Collider2D playerCollider;

    void Start()
    {
        portalCollider = GetComponent<Collider2D>();

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCollider = p.GetComponent<Collider2D>();
        }
    }

    void Update()
    {
        if (target == null || player == null || playerCollider == null || portalCollider == null) return;

        Bounds area = portalCollider.bounds;
        area.Expand(new Vector3(reach.x * 2f, reach.y * 2f, 0f));

        if (area.Intersects(playerCollider.bounds))
        {
            Teleport();
        }
    }

    void Teleport()
    {
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = target.position;
        }
        player.position = target.position;

        CameraFollow cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null) cam.SnapTo(player.position);

        enabled = false;   // this portal has done its job, nothing goes back
    }

    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Bounds b = col.bounds;
        b.Expand(new Vector3(reach.x * 2f, reach.y * 2f, 0f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}