using WebSocketSharp;
using WebSocketSharp.Server;
using UnityEngine;
using System;
using System.Globalization;

[Serializable]
public class ControlMessage
{
    public string type;
    public string action;
    public string param;
    public string value; // per i parametri semplici
}

[Serializable]
public class SliderValues
{
    // Chiavi in MAIUSCOLO come nel JSON: {"ANGER":..,"FEAR":..,"CALM":..}
    public float ANGER;
    public float FEAR;
    public float CALM;
}

[Serializable]
public class ControlMessageSliders
{
    public string type;
    public string action;
    public string param;
    public SliderValues value; // quando param == "sliders"
}

public class ControlBehavior : WebSocketBehavior
{
    public Action<float> OnExposureReceived;
    public Action<float> OnRainReceived;
    public Action<bool>  OnLightningToggled;
    public Action<float> OnTurbulenceChanged;
    public Action<bool>  OnRumblingToggled;
    public Action<bool>  OnMasksToggled;
    public Action<string> OnVoiceSelected;
    public Action<bool>  OnFlashToggled;

    // NEW: emozioni
    public Action<float> OnCalmChanged;
    public Action<float> OnFearChanged;
    public Action<float> OnAngerChanged;

    public Action<Action> PostToMainThread;

    protected override void OnMessage(MessageEventArgs e)
    {
        Debug.Log("Messaggio ricevuto: " + e.Data);

        // 1) Provo a deserializzare come messaggio con sliders (value = oggetto)
        try
        {
            var slidersMsg = JsonUtility.FromJson<ControlMessageSliders>(e.Data);
            if (slidersMsg != null && slidersMsg.param == "sliders" && slidersMsg.value != null)
            {
                float anger01 = Mathf.Clamp01(slidersMsg.value.ANGER / 100f);
                float fear01  = Mathf.Clamp01(slidersMsg.value.FEAR  / 100f);
                float calm01  = Mathf.Clamp01(slidersMsg.value.CALM  / 100f);

                Debug.Log($"[ControlBehavior] Parsed sliders ANGER={anger01:0.000} FEAR={fear01:0.000} CALM={calm01:0.000}");

                if (PostToMainThread != null)
                {
                    if (OnAngerChanged != null) PostToMainThread(() => {
                        Debug.Log("[ControlBehavior] Invoking OnAngerChanged");
                        OnAngerChanged(anger01);
                    });
                    if (OnFearChanged != null) PostToMainThread(() => {
                        Debug.Log("[ControlBehavior] Invoking OnFearChanged");
                        OnFearChanged(fear01);
                    });
                    if (OnCalmChanged != null) PostToMainThread(() => {
                        Debug.Log("[ControlBehavior] Invoking OnCalmChanged");
                        OnCalmChanged(calm01);
                    });
                }
                else
                {
                    Debug.LogWarning("PostToMainThread non impostato (sliders).");
                }

                return; // gestito
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Errore nel parsing sliders: " + ex);
        }

        // 2) Fallback: parametri semplici (string/bool/float)
        var msg = JsonUtility.FromJson<ControlMessage>(e.Data);
        if (msg == null || string.IsNullOrEmpty(msg.param)) return;
        HandleParameter(msg.param, msg.value);
    }

    private void HandleParameter(string param, string value)
    {
        switch (param)
        {
            case "exposure":
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val) && OnExposureReceived != null) {
                    if (PostToMainThread != null)
                        PostToMainThread(() => OnExposureReceived.Invoke(val));
                    else
                        Debug.LogWarning("PostToMainThread non impostato.");
                }
                break;

            case "rain":
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float rain))
                {
                    if (OnRainReceived != null && PostToMainThread != null)
                        PostToMainThread(() => OnRainReceived(rain));
                }
                break;

            case "flash":
                if (TryParseBoolFlexible(value, out bool flashOn)
                    && flashOn && OnFlashToggled != null && PostToMainThread != null)
                {
                    PostToMainThread(() => OnFlashToggled(true));
                }
                break;

            case "turbolence":
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float level)
                    && OnTurbulenceChanged != null && PostToMainThread != null)
                    PostToMainThread(() => OnTurbulenceChanged(level));
                break;

            case "rumbling":
                if (TryParseBoolFlexible(value, out bool rumbleOn)
                    && OnRumblingToggled != null && PostToMainThread != null)
                {
                    PostToMainThread(() => OnRumblingToggled(rumbleOn));
                }
                break;

            case "oxygenMasks":
                if (TryParseBoolFlexible(value, out bool masksOn)
                    && OnMasksToggled != null && PostToMainThread != null)
                {
                    PostToMainThread(() => OnMasksToggled(masksOn));
                }
                break;

            case "voices":
                if (OnVoiceSelected != null && PostToMainThread != null)
                {
                    string selected = (value ?? "").ToLowerInvariant();
                    PostToMainThread(() => OnVoiceSelected(selected));
                }
                break;
        }
    }

    private bool TryParseBoolFlexible(string s, out bool result)
    {
        if (bool.TryParse(s, out result)) return true;

        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
        {
            result = Mathf.Abs(f) > 0.0001f;
            return true;
        }

        var lower = s.Trim().ToLowerInvariant();
        if (lower == "on" || lower == "yes") { result = true; return true; }
        if (lower == "off" || lower == "no") { result = false; return true; }

        return false;
    }
}