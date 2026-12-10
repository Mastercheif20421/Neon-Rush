using UnityEngine;
using System.Collections;

public class LightningAura : MonoBehaviour
{
    [SerializeField] private ParticleSystem arcs;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private Vector2 arcInterval = new Vector2(0.25f, 1.2f);
    [SerializeField] private Vector2Int arcCount = new Vector2Int(1, 4);

    IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(arcInterval.x, arcInterval.y));

            if (arcs != null) arcs.Emit(Random.Range(arcCount.x, arcCount.y + 1));
            if (sparks != null && Random.value < 0.6f) sparks.Emit(Random.Range(2, 6));
        }
    }
}