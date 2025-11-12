using UnityEngine;
using UnityEngine.UI;

public class EmotionsController : MonoBehaviour
{
    public Slider calmSlider;
    public Slider fearSlider;
    public Slider angerSlider;

    [Range(0f, 1f)] public float lerpSpeed = 1f;

    private float _targetCalm;
    private float _targetFear;
    private float _targetAnger;

    void Awake()
    {
        _targetCalm  = calmSlider ? calmSlider.value  : 0f;
        _targetFear  = fearSlider ? fearSlider.value  : 0f;
        _targetAnger = angerSlider ? angerSlider.value : 0f;
    }

    void Update()
    {
        float k = Time.deltaTime * (lerpSpeed * 10f);
        if (lerpSpeed <= 0f) k = 1f;

        if (calmSlider)  calmSlider.value  = Mathf.Lerp(calmSlider.value,  _targetCalm,  k);
        if (fearSlider)  fearSlider.value  = Mathf.Lerp(fearSlider.value,  _targetFear,  k);
        if (angerSlider) angerSlider.value = Mathf.Lerp(angerSlider.value, _targetAnger, k);
    }

    public void SetCalmFromNetwork(float v01)
    {
        _targetCalm = Mathf.Clamp01(v01);
        if (lerpSpeed >= 1f && calmSlider) calmSlider.value = _targetCalm;
        Debug.Log($"[EmotionsController] CALM -> {_targetCalm:0.000}");
    }

    public void SetFearFromNetwork(float v01)
    {
        _targetFear = Mathf.Clamp01(v01);
        if (lerpSpeed >= 1f && fearSlider) fearSlider.value = _targetFear;
        Debug.Log($"[EmotionsController] FEAR -> {_targetFear:0.000}");
    }

    public void SetAngerFromNetwork(float v01)
    {
        _targetAnger = Mathf.Clamp01(v01);
        if (lerpSpeed >= 1f && angerSlider) angerSlider.value = _targetAnger;
        Debug.Log($"[EmotionsController] ANGER -> {_targetAnger:0.000}");
    }
}