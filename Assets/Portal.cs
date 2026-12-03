using UnityEngine;
using UnityEngine.SceneManagement;

public class Portal : MonoBehaviour
{
    public enum Mode { LoadScene, TeleportToPortal }

    [SerializeField] private Mode mode = Mode.LoadScene;
    [SerializeField] private string sceneToLoad = "Boss1";
    [SerializeField] private Portal targetPortal;
    [SerializeField] private Vector2 arrivalOffset = Vector2.zero;

    [Header("Activation")]
    [SerializeField] private bool requireKeyPress = false;
    [SerializeField] private KeyCode key = KeyCode.E;
    [SerializeField] private float cooldown = 1f;

    private static float lockUntil;
    private bool playerInside;
    private Transform player;

    void Update()
    {
        if (requireKeyPress && playerInside && Input.GetKeyDown(key)) Use();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        player = other.transform;
        playerInside = true;

        if (!requireKeyPress) Use();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }

    void Use()
    {
        if (Time.time < lockUntil) return;

        if (mode == Mode.LoadScene)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
                SceneManager.LoadScene(sceneToLoad);
            else
                Debug.LogWarning("Portal: scene '" + sceneToLoad + "' is not in the Scene List.");
        }
        else if (targetPortal != null)
        {
            lockUntil = Time.time + cooldown;   // stops the other portal sending you straight back

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            player.position = (Vector2)targetPortal.transform.position + arrivalOffset;

            CameraFollow cam = FindFirstObjectByType<CameraFollow>();
            if (cam != null) cam.SnapTo(player.position);
        }
    }
}