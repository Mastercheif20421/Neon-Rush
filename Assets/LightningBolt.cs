using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LightningBolt : MonoBehaviour
{
    [SerializeField] private LineRenderer glow;      // thick blue/purple line
    [SerializeField] private LineRenderer core;      // thin white line
    [SerializeField] private ParticleSystem impact;  // flash + sparks + ground glow (with children)
    [SerializeField] private int branchCount = 2;
    [SerializeField] private float rerollInterval = 0.04f;

    private readonly List<LineRenderer> branches = new List<LineRenderer>();
    private float glowWidth, coreWidth;

    void Awake()
    {
        glowWidth = glow.widthMultiplier;
        coreWidth = core.widthMultiplier;
        glow.useWorldSpace = true;
        core.useWorldSpace = true;

        // branches are copies of the glow line, made once
        for (int i = 0; i < branchCount; i++)
        {
            LineRenderer b = Instantiate(glow, transform);
            b.useWorldSpace = true;
            b.enabled = false;
            branches.Add(b);
        }

        glow.enabled = false;
        core.enabled = false;
    }

    public void Strike(Vector3 ground, float height, float width, float intensity,
                       float holdTime, float fadeTime, float impactScale)
    {
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Play(ground, height, width, intensity, holdTime, fadeTime, impactScale));
    }

    IEnumerator Play(Vector3 ground, float height, float width, float intensity,
                     float holdTime, float fadeTime, float impactScale)
    {
        Vector3 top = ground + Vector3.up * height;

        if (impact != null)
        {
            impact.transform.position = ground;
            impact.transform.localScale = Vector3.one * impactScale;
            impact.Play(true);
        }

        glow.enabled = true;
        core.enabled = true;
        foreach (LineRenderer b in branches) b.enabled = true;

        float t = 0f;
        float nextRoll = 0f;
        float total = holdTime + fadeTime;

        while (t < total)
        {
            if (t >= nextRoll)
            {
                nextRoll = t + rerollInterval;
                Roll(top, ground, intensity);   // new random shape = flickering bolt
            }

            float k = t < holdTime ? 1f : 1f - (t - holdTime) / fadeTime;
            glow.widthMultiplier = glowWidth * width * k;
            core.widthMultiplier = coreWidth * width * k;
            foreach (LineRenderer b in branches) b.widthMultiplier = glowWidth * width * 0.5f * k;

            t += Time.deltaTime;
            yield return null;
        }

        glow.enabled = false;
        core.enabled = false;
        foreach (LineRenderer b in branches) b.enabled = false;

        // let the impact particles finish, then go back to the pool
        while (impact != null && impact.IsAlive(true)) yield return null;
        gameObject.SetActive(false);
    }

    void Roll(Vector3 top, Vector3 bottom, float intensity)
    {
        BuildPath(glow, top, bottom, Random.Range(9, 15), 0.35f * intensity);

        core.positionCount = glow.positionCount;
        for (int i = 0; i < glow.positionCount; i++) core.SetPosition(i, glow.GetPosition(i));

        foreach (LineRenderer b in branches)
        {
            int from = Random.Range(2, glow.positionCount - 3);
            Vector3 start = glow.GetPosition(from);
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 end = start + new Vector3(side * Random.Range(0.8f, 2.2f) * intensity,
                                              -Random.Range(1.5f, 3.5f), 0f);
            BuildPath(b, start, end, 4, 0.2f * intensity);
        }
    }

    void BuildPath(LineRenderer line, Vector3 from, Vector3 to, int segments, float jitter)
    {
        line.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, i / (float)segments);
            if (i != 0 && i != segments) p.x += Random.Range(-jitter, jitter);
            line.SetPosition(i, p);
        }
    }
}