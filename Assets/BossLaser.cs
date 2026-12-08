using UnityEngine;
using System.Collections;

public class BossLaser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform firePoint;           
    [SerializeField] private GameObject beamObject;          
    [SerializeField] private LineRenderer beamLine;          
    [SerializeField] private GameObject[] fireOnlyObjects;   
    [SerializeField] private Transform endVfx;               
    [SerializeField] private SpriteRenderer bossSprite;     
    [SerializeField] private CameraFollow cameraFollow;      

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip chargeAndFireClip;

    [Header("Particles (red copies of the raygun ones)")]
    [SerializeField] private ParticleSystem chargeParticles;
    [SerializeField] private ParticleSystem sparksParticles;
    [SerializeField] private ParticleSystem muzzleParticles;

    [Header("Attack")]
    [SerializeField] private bool facingLeft = true;         
    [SerializeField] private float attackInterval = 6f;      
    [SerializeField] private float firstAttackDelay = 2f;
    [SerializeField] private float activationRange = 20f;    
    [SerializeField] private float chargeTime = 1.5f;        
    [SerializeField] private float holdTime = 0.5f;
    [SerializeField] private float fadeTime = 0.4f;
    [SerializeField] private float beamLength = 30f;
    [SerializeField] private float beamThickness = 0.6f;
    [SerializeField] private int damage = 1;

    [Header("Charge ramp")]
    [SerializeField] private float rampPower = 2.5f;
    [SerializeField] private float speedStart = 0.4f;
    [SerializeField] private float speedEnd = 3f;
    [SerializeField] private float rateStart = 10f;
    [SerializeField] private float rateEnd = 150f;
    [SerializeField] private float burstStart = 5f;
    [SerializeField] private float burstEnd = 120f;

    [Header("Warning line")]
    [SerializeField] private float warningWidthFactor = 0.1f;
    [SerializeField] private Color chargeTint = new Color(1f, 0.3f, 0.3f);

    [Header("Alive beam")]
    [SerializeField] private float flickerAmount = 0.2f;
    [SerializeField] private float flickerSpeed = 25f;
    [SerializeField] private float punchSize = 1.6f;
    [SerializeField] private float punchTime = 0.12f;

    private Transform player;
    private float originalWidth;
    private Color originalStartColor;
    private Color originalEndColor;
    private Color originalSpriteColor = Color.white;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        originalWidth = beamLine.widthMultiplier;
        originalStartColor = beamLine.startColor;
        originalEndColor = beamLine.endColor;
        if (bossSprite != null) originalSpriteColor = bossSprite.color;

        beamObject.SetActive(false);
        StartCoroutine(AttackLoop());
    }

    bool PlayerInRange()
    {
        return player != null &&
               Mathf.Abs(player.position.x - transform.position.x) <= activationRange;
    }

    IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(firstAttackDelay);

        while (true)
        {
            yield return new WaitUntil(PlayerInRange);

            float cycleStart = Time.time;
            yield return Attack();

            float wait = attackInterval - (Time.time - cycleStart);
            if (wait > 0f) yield return new WaitForSeconds(wait);
        }
    }

    IEnumerator Attack()
    {
        float side = facingLeft ? -1f : 1f;
        Vector2 dir = new Vector2(side, 0f);
        Vector2 origin = firePoint.position;
        Quaternion facing = Quaternion.Euler(0f, 0f, facingLeft ? 180f : 0f);

        // point the beam and the directional particles forward
        beamObject.transform.position = origin;
        beamObject.transform.rotation = facing;
        if (sparksParticles != null) sparksParticles.transform.rotation = facing;
        if (muzzleParticles != null) muzzleParticles.transform.rotation = facing;

        beamLine.useWorldSpace = false;
        beamLine.positionCount = 2;
        beamLine.SetPosition(0, Vector3.zero);
        beamLine.SetPosition(1, new Vector3(beamLength, 0f, 0f));
        if (endVfx != null) endVfx.localPosition = new Vector3(beamLength, 0f, 0f);

        // ---------- 1. CHARGE ----------
        if (audioSource != null && chargeAndFireClip != null)
            audioSource.PlayOneShot(chargeAndFireClip);

        beamObject.SetActive(true);
        foreach (GameObject o in fireOnlyObjects) if (o != null) o.SetActive(false);

        SetWidth(warningWidthFactor);
        beamLine.enabled = true;
        if (chargeParticles != null) chargeParticles.Play();

        float t = 0f;
        float blinkTimer = 0f;
        float sparkAccumulator = 0f;

        while (t < chargeTime)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / chargeTime);
            float ramp = Mathf.Pow(progress, rampPower);

            // thin red warning line blinks faster and faster
            float interval = Mathf.Lerp(0.3f, 0.05f, progress);
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= interval)
            {
                blinkTimer = 0f;
                beamLine.enabled = !beamLine.enabled;
            }

            if (chargeParticles != null)
            {
                var main = chargeParticles.main;
                main.simulationSpeed = Mathf.Lerp(speedStart, speedEnd, ramp);

                var emission = chargeParticles.emission;
                emission.rateOverTime = Mathf.Lerp(rateStart, rateEnd, ramp);
            }

            if (sparksParticles != null)
            {
                sparkAccumulator += Mathf.Lerp(burstStart, burstEnd, ramp) * Time.deltaTime;
                int count = Mathf.FloorToInt(sparkAccumulator);
                if (count > 0)
                {
                    sparksParticles.Emit(count);
                    sparkAccumulator -= count;
                }
            }

            if (bossSprite != null)
                bossSprite.color = Color.Lerp(originalSpriteColor, chargeTint, progress);

            yield return null;
        }

        // ---------- 2. FIRE ----------
        if (chargeParticles != null)
        {
            chargeParticles.Stop();
            var main = chargeParticles.main;
            main.simulationSpeed = 1f;
        }
        if (muzzleParticles != null) muzzleParticles.Play();
        if (cameraFollow != null) cameraFollow.Shake(0.3f, 0.25f);
        if (bossSprite != null) bossSprite.color = originalSpriteColor;

        foreach (GameObject o in fireOnlyObjects) if (o != null) o.SetActive(true);
        beamLine.enabled = true;

        float fireStart = Time.time;
        float endTime = fireStart + holdTime;
        while (Time.time < endTime)
        {
            // starts fat, settles, then flickers like energy
            float punch = Mathf.Lerp(punchSize, 1f, Mathf.Clamp01((Time.time - fireStart) / punchTime));
            float wobble = 1f + (Mathf.PerlinNoise(Time.time * flickerSpeed, 0f) - 0.5f) * 2f * flickerAmount;
            SetWidth(punch * wobble);

            DealDamage(origin, dir);
            yield return null;
        }

        // ---------- 3. FADE (harmless) ----------
        float f = 0f;
        while (f < fadeTime)
        {
            f += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(f / fadeTime);

            SetWidth(k);
            beamLine.startColor = new Color(originalStartColor.r, originalStartColor.g, originalStartColor.b, originalStartColor.a * k);
            beamLine.endColor = new Color(originalEndColor.r, originalEndColor.g, originalEndColor.b, originalEndColor.a * k);

            yield return null;
        }

        beamObject.SetActive(false);
        SetWidth(1f);
        beamLine.startColor = originalStartColor;
        beamLine.endColor = originalEndColor;
    }

    void SetWidth(float factor)
    {
        beamLine.widthMultiplier = originalWidth * factor;
    }

    void DealDamage(Vector2 origin, Vector2 dir)
    {
        Vector2 center = origin + dir * (beamLength / 2f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            center,
            new Vector2(beamLength, beamThickness),
            0f);

        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;

            Health health = hit.GetComponentInParent<Health>();
            if (health != null) health.TakeDamage(damage);
        }
    }

    void OnDestroy()
    {
        if (beamObject != null) beamObject.SetActive(false);
    }
}