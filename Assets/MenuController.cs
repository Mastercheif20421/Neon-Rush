using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class MenuController : MonoBehaviour
{
    [Header("Main menu (in the order they fall)")]
    [SerializeField] private RectTransform[] menuItems;
    [SerializeField] private LayoutGroup layoutToFreeze;

    [Header("Level select")]
    [SerializeField] private RectTransform levelPanel;
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private string[] levelScenes;

    [Header("Options")]
    [SerializeField] private RectTransform optionsPanel;

    [Header("Intro (falling in)")]
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField] private float delayBetween = 1.2f;
    [SerializeField] private float fallTime = 1.2f;

    [Header("Leaving (going up)")]
    [SerializeField] private float exitDelay = 0.15f;
    [SerializeField] private float exitTime = 0.6f;

    [Header("Level panel")]
    [SerializeField] private float panelTime = 0.9f;
    [SerializeField] private float extraHeight = 200f;

    [Header("Back")]
    [SerializeField] private GameObject backButton;
    [SerializeField] private float backTime = 0.5f;

    private RectTransform backRect;
    private Vector2 backFinal;
    private float backOffset;

    private Vector2[] menuFinal;
    private Vector2 levelFinal;
    private Vector2 optionsFinal;
    private RectTransform currentPanel;   // the panel that is open right now, or null
    private Vector2 currentFinal;
    private float drop;
    private bool busy;

    IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();
        if (layoutToFreeze != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutToFreeze.GetComponent<RectTransform>());
        }

        drop = ((RectTransform)transform).rect.height + extraHeight;

        menuFinal = new Vector2[menuItems.Length];
        for (int i = 0; i < menuItems.Length; i++)
        {
            menuFinal[i] = menuItems[i].anchoredPosition;
        }

        if (layoutToFreeze != null) layoutToFreeze.enabled = false;

        // hide both panels below the screen
        levelFinal = levelPanel.anchoredPosition;
        levelPanel.anchoredPosition = levelFinal + Vector2.down * drop;
        levelPanel.gameObject.SetActive(false);

        if (optionsPanel != null)
        {
            optionsFinal = optionsPanel.anchoredPosition;
            optionsPanel.anchoredPosition = optionsFinal + Vector2.down * drop;
            optionsPanel.gameObject.SetActive(false);
        }

        if (backButton != null)
        {
            backRect = backButton.GetComponent<RectTransform>();
            backFinal = backRect.anchoredPosition;
            backOffset = backFinal.x + backRect.rect.width + 50f;
            backRect.anchoredPosition = backFinal + Vector2.left * backOffset;
            backButton.SetActive(false);
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null) continue;

            int index = i;
            TMP_Text label = levelButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = (i + 1).ToString();
            levelButtons[i].onClick.AddListener(() => LoadLevel(index));
        }

        for (int i = 0; i < menuItems.Length; i++)
        {
            menuItems[i].anchoredPosition = menuFinal[i] + Vector2.up * drop;
        }

        busy = true;
        yield return new WaitForSeconds(startDelay);
        yield return MoveItems(false);
        busy = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && currentPanel != null)
        {
            ShowMenu();
        }
    }

    // ---- called by the buttons ----

    public void ShowLevels()
    {
        if (!busy) StartCoroutine(ToPanel(levelPanel, levelFinal));
    }

    public void ShowOptions()
    {
        if (!busy && optionsPanel != null) StartCoroutine(ToPanel(optionsPanel, optionsFinal));
    }

    public void ShowMenu()
    {
        if (!busy && currentPanel != null) StartCoroutine(ToMenu());
    }

    // ---- sequences ----

    IEnumerator ToPanel(RectTransform panel, Vector2 final)
    {
        busy = true;
        yield return MoveItems(true);
        StartCoroutine(MoveBack(true));
        yield return MovePanel(panel, final, true);
        currentPanel = panel;
        currentFinal = final;
        busy = false;
    }

    IEnumerator ToMenu()
    {
        busy = true;
        RectTransform panel = currentPanel;
        Vector2 final = currentFinal;
        currentPanel = null;

        StartCoroutine(MoveBack(false));
        yield return MovePanel(panel, final, false);
        yield return MoveItems(false);
        busy = false;
    }

    // ---- movement ----

    IEnumerator MoveItems(bool leaving)
    {
        float gap = leaving ? exitDelay : delayBetween;
        float time = leaving ? exitTime : fallTime;

        for (int i = 0; i < menuItems.Length; i++)
        {
            StartCoroutine(MoveOne(menuItems[i], menuFinal[i], leaving, i * gap, time));
        }

        yield return new WaitForSeconds((menuItems.Length - 1) * gap + time);
    }

    IEnumerator MoveOne(RectTransform item, Vector2 final, bool leaving, float delay, float time)
    {
        yield return new WaitForSeconds(delay);

        Vector2 above = final + Vector2.up * drop;
        Vector2 from = leaving ? final : above;
        Vector2 to = leaving ? above : final;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / time;
            float k = Mathf.Clamp01(t);
            float eased = leaving ? k * k * k : 1f - Mathf.Pow(1f - k, 3f);
            item.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
            yield return null;
        }

        item.anchoredPosition = to;
    }

    IEnumerator MovePanel(RectTransform panel, Vector2 final, bool showing)
    {
        Vector2 below = final + Vector2.down * drop;
        Vector2 from = showing ? below : final;
        Vector2 to = showing ? final : below;

        if (showing) panel.gameObject.SetActive(true);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / panelTime;
            float k = Mathf.Clamp01(t);
            float eased = showing ? 1f - Mathf.Pow(1f - k, 3f) : k * k * k;
            panel.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
            yield return null;
        }

        panel.anchoredPosition = to;
        if (!showing) panel.gameObject.SetActive(false);
    }

    IEnumerator MoveBack(bool showing)
    {
        if (backRect == null) yield break;

        Vector2 off = backFinal + Vector2.left * backOffset;
        Vector2 from = showing ? off : backFinal;
        Vector2 to = showing ? backFinal : off;

        if (showing) backButton.SetActive(true);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / backTime;
            float k = Mathf.Clamp01(t);
            float eased = showing ? 1f - Mathf.Pow(1f - k, 3f) : k * k * k;
            backRect.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
            yield return null;
        }

        backRect.anchoredPosition = to;
        if (!showing) backButton.SetActive(false);
    }

    void LoadLevel(int index)
    {
        if (index < levelScenes.Length && !string.IsNullOrEmpty(levelScenes[index]))
        {
            SceneManager.LoadScene(levelScenes[index]);
        }
        else
        {
            Debug.Log("Level " + (index + 1) + " has no scene yet.");
        }
    }
}