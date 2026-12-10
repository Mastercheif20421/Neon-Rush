using UnityEngine;
using System.Collections;

public class LightningUltimate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LightningPool boltPool;
    [SerializeField] private LightningPool warningPool;
    [SerializeField] private Transform arenaLeft;
    [SerializeField] private Transform arenaRight;
    [SerializeField] private SpriteRenderer bossSprite;
    [SerializeField] private ParticleSystem chargeParticles;   // gathers around the boss
    [SerializeField] private CanvasGroup flashOverlay;         // full-screen white UI Image
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private Animator animator;                // optional, trigger "Ultimate"
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip chargeClip;
    [SerializeField] private AudioClip strikeClip;

    [Header("Timing")]
    [SerializeField] private float firstUltDelay = 15f;
    [SerializeField] private float ultInterval = 25f;
    [SerializeField] private float activationRange = 25f;
    [SerializeField] private float windupTime = 3.5f;
    [SerializeField] private float trackingFraction = 0.4f;    // follows the player this much of the windup, then locks

    [Header("Danger zone")]
    [SerializeField] private float zoneWidth = 7f;
    [SerializeField] private float dangerHeight = 10f;
    [SerializeField] private float boltHeight = 24f;
    [SerializeField] private int damage = 2;

    [Header("Bolt look")]
    [SerializeField] private float boltWidth = 4f;
    [SerializeField] private float boltIntensity = 2f;
    [SerializeField] private float holdTime = 0.35f;
    [SerializeField] private float fadeTime = 0.9f;
    [SerializeField] private float impactScale = 3f;
    [SerializeField] private float shakeTime = 0.6f;
    [SerializeField] private float shakeAmount = 0.6f;

    [Header("Screen brightness")]
    [SerializeField] private float windupBrightness = 0.25f;
    [SerializeField] private float strikeFlashFade = 0.6f;

    [Header("Lingering electricity")]
    [SerializeField] private float lingerTime = 2.5f;
    [SerializeField] private float lingerInterval = 0.18f;
    [SerializeField] private float lingerHeight = 3f;

    public bool IsAttacking { get; private set; }

    private Transform player;
    private WarningColumn activeZone;

    void Start()
    {
        LightningCombat.Busy = false;

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        if (flashOverlay != null) flashOverlay.alpha = 0f;
        StartCoroutine(Loop());
    }

    bool PlayerInRange()
    {
        return player != null &&
               Mathf.Abs(player.position.x - transform.position.x) <= activationRange;
    }

    IEnumerator Loop()
    {
        yield return new WaitForSeconds(firstUltDelay);

        while (true)
        {
            yield return new WaitUntil(PlayerInRange);
            yield return new WaitUntil(() => !LightningCombat.Busy);

            float start = Time.time;
            yield return Ultimate();

            float wait = ultInterval - (Time.time - start);
            if (wait > 0f) yield return new WaitForSeconds(wait);
        }
    }

    IEnumerator Ultimate()
    {
        IsAttacking = true;
        LightningCombat.Busy = true;

        float groundY = arenaLeft.position.y;
        float minX = arenaLeft.position.x + zoneWidth / 2f;
        float maxX = arenaRight.position.x - zoneWidth / 2f;

        if (animator != null) animator.SetTrigger("Ultimate");
        if (audioSource != null && chargeClip != null) audioSource.PlayOneShot(chargeClip);
        if (chargeParticles != null) chargeParticles.Play();

        float targetX = Mathf.Clamp(player.position.x, minX, maxX);
        activeZone = warningPool.Get().GetComponent<WarningColumn>();
        activeZone.Show(new Vector2(targetX, groundY), zoneWidth, dangerHeight);

        Color original = bossSprite != null ? bossSprite.color : Color.white;
        Color charged = new Color(0.6f, 0.85f, 1f, original.a);

        // ---- windup ----
        float t = 0f;
        while (t < windupTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / windupTime);

            // follows the player at first, then locks so they have time to run out
            if (p < trackingFraction)
            {
                targetX = Mathf.Clamp(player.position.x, minX, maxX);
                activeZone.MoveTo(targetX);
            }
            activeZone.SetProgress(p);

            if (bossSprite != null) bossSprite.color = Color.Lerp(original, charged, p);
            if (flashOverlay != null) flashOverlay.alpha = windupBrightness * p;

            if (chargeParticles != null)
            {
                var emission = chargeParticles.emission;
                emission.rateOverTime = Mathf.Lerp(8f, 220f, p * p);
            }

            yield return null;
        }

        // ---- strike ----
        if (chargeParticles != null) chargeParticles.Stop();
        if (bossSprite != null) bossSprite.color = original;

        Vector2 ground = new Vector2(targetX, groundY);

        LightningBolt bolt = boltPool.Get().GetComponent<LightningBolt>();
        bolt.Strike(ground, boltHeight, boltWidth, boltIntensity, holdTime, fadeTime, impactScale);

        LightningCombat.Column(ground, zoneWidth, dangerHeight, damage);
        activeZone.Hide();
        activeZone = null;

        if (audioSource != null && strikeClip != null) audioSource.PlayOneShot(strikeClip);
        if (cameraFollow != null) cameraFollow.Shake(shakeTime, shakeAmount);
        if (flashOverlay != null) flashOverlay.alpha = 1f;

        // ---- lingering electricity (visual only) ----
        float l = 0f;
        float nextArc = 0f;
        while (l < lingerTime)
        {
            l += Time.deltaTime;

            if (flashOverlay != null)
                flashOverlay.alpha = Mathf.Max(0f, 1f - l / strikeFlashFade);

            if (l >= nextArc)
            {
                nextArc = l + lingerInterval;
                float x = ground.x + Random.Range(-zoneWidth / 2f, zoneWidth / 2f);

                LightningBolt arc = boltPool.Get().GetComponent<LightningBolt>();
                arc.Strike(new Vector2(x, groundY),
                           Random.Range(lingerHeight * 0.6f, lingerHeight),
                           Random.Range(0.3f, 0.6f),
                           Random.Range(0.6f, 1f),
                           0.05f, 0.15f, 0.4f);
            }

            yield return null;
        }

        IsAttacking = false;
        LightningCombat.Busy = false;
    }

    void OnDisable()
    {
        if (activeZone != null) activeZone.Hide();
        if (flashOverlay != null) flashOverlay.alpha = 0f;
        if (chargeParticles != null) chargeParticles.Stop();
        if (IsAttacking) LightningCombat.Busy = false;
        IsAttacking = false;
    }
}