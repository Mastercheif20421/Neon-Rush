using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LightningRowAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LightningPool boltPool;
    [SerializeField] private LightningPool warningPool;
    [SerializeField] private Transform arenaLeft;        // empty object on the floor, left edge
    [SerializeField] private Transform arenaRight;       // empty object on the floor, right edge
    [SerializeField] private Animator animator;          // optional, trigger "Attack"
    [SerializeField] private CameraFollow cameraFollow;  // optional shake
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private AudioClip strikeClip;

    [Header("Timing")]
    [SerializeField] private float firstAttackDelay = 3f;
    [SerializeField] private float attackInterval = 8f;
    [SerializeField] private float activationRange = 25f;
    [SerializeField] private float warningTime = 1.5f;
    [SerializeField] private float delayBetweenStrikes = 0.12f;

    [Header("Row")]
    [SerializeField] private int boltCount = 5;
    [SerializeField] private float zoneWidth = 2f;       // danger zone width (same as the hit width)
    [SerializeField] private float dangerHeight = 6f;    // how tall the danger zone is (warning = hit area)
    [SerializeField] private float boltHeight = 14f;     // how tall the bolt LOOKS
    [SerializeField] private float positionJitter = 1.5f;
    [SerializeField] private int damage = 1;

    [Header("Bolt look")]
    [SerializeField] private Vector2 widthRange = new Vector2(0.8f, 1.5f);
    [SerializeField] private Vector2 intensityRange = new Vector2(0.7f, 1.4f);
    [SerializeField] private float holdTime = 0.15f;
    [SerializeField] private float fadeTime = 0.35f;
    [SerializeField] private float shakeAmount = 0.15f;

    public bool IsAttacking { get; private set; }

    private Transform player;
    private readonly List<WarningColumn> activeWarnings = new List<WarningColumn>();

    void Start()
    {
        LightningCombat.Busy = false;

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        StartCoroutine(Loop());
    }

    bool PlayerInRange()
    {
        return player != null &&
               Mathf.Abs(player.position.x - transform.position.x) <= activationRange;
    }

    IEnumerator Loop()
    {
        yield return new WaitForSeconds(firstAttackDelay);

        while (true)
        {
            yield return new WaitUntil(PlayerInRange);
            yield return new WaitUntil(() => !LightningCombat.Busy);

            float start = Time.time;
            yield return Attack();

            float wait = attackInterval - (Time.time - start);
            if (wait > 0f) yield return new WaitForSeconds(wait);
        }
    }

    IEnumerator Attack()
    {
        IsAttacking = true;
        LightningCombat.Busy = true;

        if (animator != null) animator.SetTrigger("Attack");
        if (audioSource != null && warningClip != null) audioSource.PlayOneShot(warningClip);

        float groundY = arenaLeft.position.y;
        float left = arenaLeft.position.x;
        float right = arenaRight.position.x;

        float spacing = boltCount > 1 ? (right - left) / (boltCount - 1) : 0f;
        float shift = Random.Range(-positionJitter, positionJitter);

        List<float> xs = new List<float>();
        for (int i = 0; i < boltCount; i++)
        {
            float x = Mathf.Clamp(left + i * spacing + shift, left, right);
            xs.Add(x);

            WarningColumn w = warningPool.Get().GetComponent<WarningColumn>();
            w.Show(new Vector2(x, groundY), zoneWidth, dangerHeight);
            activeWarnings.Add(w);
        }

        // ---- warning: the player's time to react ----
        float t = 0f;
        while (t < warningTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / warningTime);
            foreach (WarningColumn w in activeWarnings) w.SetProgress(p);
            yield return null;
        }

        // ---- strikes, one after another ----
        for (int i = 0; i < boltCount; i++)
        {
            Vector2 ground = new Vector2(xs[i], groundY);

            LightningBolt bolt = boltPool.Get().GetComponent<LightningBolt>();
            bolt.Strike(ground,
                        boltHeight * Random.Range(0.85f, 1.2f),
                        Random.Range(widthRange.x, widthRange.y),
                        Random.Range(intensityRange.x, intensityRange.y),
                        holdTime, fadeTime, 1f);

            LightningCombat.Column(ground, zoneWidth, dangerHeight, damage);
            activeWarnings[i].Hide();

            if (audioSource != null && strikeClip != null) audioSource.PlayOneShot(strikeClip);
            if (cameraFollow != null) cameraFollow.Shake(0.15f, shakeAmount);

            yield return new WaitForSeconds(delayBetweenStrikes);
        }

        activeWarnings.Clear();
        IsAttacking = false;
        LightningCombat.Busy = false;
    }

    void OnDisable()
    {
        foreach (WarningColumn w in activeWarnings) if (w != null) w.Hide();
        activeWarnings.Clear();
        if (IsAttacking) LightningCombat.Busy = false;
        IsAttacking = false;
    }
}