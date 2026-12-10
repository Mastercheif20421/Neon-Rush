using UnityEngine;
using System.Collections.Generic;

public class LightningPool : MonoBehaviour
{
    [SerializeField] private GameObject prefab;
    [SerializeField] private int prewarm = 8;

    private readonly List<GameObject> items = new List<GameObject>();

    void Awake()
    {
        for (int i = 0; i < prewarm; i++) Create().SetActive(false);
    }

    GameObject Create()
    {
        GameObject o = Instantiate(prefab, transform);
        items.Add(o);
        return o;
    }

    public GameObject Get()
    {
        foreach (GameObject o in items)
        {
            if (!o.activeSelf)
            {
                o.SetActive(true);
                return o;
            }
        }
        return Create();
    }
}