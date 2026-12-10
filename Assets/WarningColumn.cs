using UnityEngine;

public class WarningColumn : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private Color baseColor = new Color(1f, 0.15f, 0.1f, 0.35f);
    [SerializeField] private float maxBlinkSpeed = 18f;

    public void Show(Vector2 ground, float width, float height)
    {
        transform.position = new Vector3(ground.x, ground.y + height / 2f, 0f);
        transform.localScale = new Vector3(width, height, 1f);
        sprite.color = baseColor;
        gameObject.SetActive(true);
    }

    public void MoveTo(float x)
    {
        Vector3 p = transform.position;
        p.x = x;
        transform.position = p;
    }

    // p goes 0 -> 1 over the warning: it gets brighter and blinks faster
    public void SetProgress(float p)
    {
        float speed = Mathf.Lerp(4f, maxBlinkSpeed, p);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * speed);
        float alpha = Mathf.Lerp(0.2f, 0.7f, p) * Mathf.Lerp(0.6f, 1f, pulse);
        sprite.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}