using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VolumeSettings : MonoBehaviour
{
    private const string Key = "masterVolume";

    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text valueText;

    // runs before every scene loads, so the saved volume applies in the game levels too
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(Key, 1f);
    }

    void Awake()
    {
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.onValueChanged.AddListener(SetVolume);
    }

    void OnEnable()
    {
        float saved = PlayerPrefs.GetFloat(Key, 1f);
        slider.SetValueWithoutNotify(saved);
        Refresh(saved);
    }

    void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(Key, value);
        Refresh(value);
    }

    void Refresh(float value)
    {
        if (valueText != null) valueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}