
using UnityEngine;
using UnityEngine.SceneManagement;

public class Portal : MonoBehaviour
{
    public enum Mode { LoadScene, TeleportToPortal }

    [Header("Portal Settings")]
    [SerializeField] private Mode mode = Mode.LoadScene;
    [SerializeField] private string sceneToLoad = "Boss1";
    [SerializeField] private Portal targetPortal;
    [SerializeField] private Vector2 arrivalOffset = Vector2.zero;

    [Header("Activation Area")]
    [SerializeField] private Vector2 extraReach = new Vector2(0.5f, 1.5f);

    [Header("Activation")]
    [SerializeField] private bool requireKeyPress = false;
    [SerializeField] private KeyCode key = KeyCode.E;
    [SerializeField] private float cooldown = 1f;

    private static float lockUntil;

    private Collider2D portalCollider;
    private Collider2D playerCollider;
    private Transform player;

    private bool wasInside;

    void Awake()
    {
        portalCollider = GetComponent<Collider2D>();

        if (portalCollider == null)
        {
            Debug.LogError("Portal needs a Collider2D!", this);
        }
    }

    void Update()
    {
        if (portalCollider == null) return;

        Bounds area = ActivationArea();

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            area.center,
            area.size,
            0f
        );

        bool inside = false;

        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Player") &&
                !hit.transform.root.CompareTag("Player"))
                continue;

            playerCollider = hit;

            Rigidbody2D rb = hit.attachedRigidbody;

            player = rb != null ? rb.transform : hit.transform.root;

            inside = true;
            break;
        }

        // Player has left the portal
        if (!inside)
        {
            wasInside = false;
            player = null;
            playerCollider = null;
            return;
        }

        // Activate once when entering
        if (!wasInside && !requireKeyPress)
        {
            Use();
        }

        // Allow pressing E while inside
        if (requireKeyPress && Input.GetKeyDown(key))
        {
            Use();
        }

        wasInside = true;
    }

    Bounds ActivationArea()
    {
        Bounds b = portalCollider.bounds;

        b.Expand(new Vector3(
            extraReach.x * 2f,
            extraReach.y * 2f,
            0f
        ));

        return b;
    }

    void Use()
    {
        if (player == null) return;
        if (Time.time < lockUntil) return;

        if (mode == Mode.LoadScene)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                SceneManager.LoadScene(sceneToLoad);
            }
            else
            {
                Debug.LogWarning(
                    "Portal: scene '" + sceneToLoad +
                    "' is not in the Scene List."
                );
            }
        }
        else if (mode == Mode.TeleportToPortal)
        {
            if (targetPortal == null)
            {
                Debug.LogWarning("Portal has no target portal!", this);
                return;
            }

            lockUntil = Time.time + cooldown;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            player.position =
                (Vector2)targetPortal.transform.position + arrivalOffset;

            CameraFollow cam = FindFirstObjectByType<CameraFollow>();

            if (cam != null)
            {
                cam.SnapTo(player.position);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();

        if (col == null) return;

        Bounds b = col.bounds;

        b.Expand(new Vector3(
            extraReach.x * 2f,
            extraReach.y * 2f,
            0f
        ));

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(b.center, b.size);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
