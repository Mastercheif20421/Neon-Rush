using UnityEngine;

public static class LightningCombat
{
    public static bool Busy;   // true while any lightning attack is running

    public static void Column(Vector2 ground, float width, float height, int damage)
    {
        Vector2 center = new Vector2(ground.x, ground.y + height / 2f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(width, height), 0f);
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;

            Health health = hit.GetComponentInParent<Health>();
            if (health != null) health.TakeDamage(damage);
        }
    }
}