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
    public string value;
}

public class ControlBehavior : WebSocketBehavior
{
    public Action<float> OnExposureReceived;
    public Action<float> OnRainReceived;
    public Action<bool>  OnLightningToggled;
    public Action<float> OnTurbulenceChanged;
    public Action<bool> OnRumblingToggled;
    public Action<bool>  OnMasksToggled;
    public Action<string> OnVoiceSelected;
    public Action<bool>  OnFlashToggled;

    // Nuovo: dispatcher verso il main thread
    public Action<Action> PostToMainThread;

    protected override void OnMessage(MessageEventArgs e)
    {
        Debug.Log("Messaggio ricevuto: " + e.Data);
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
                    // Rimanda l'invocazione al main thread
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
                    PostToMainThread(() => OnFlashToggled(true)); // ignora eventuali false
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

        // accetta "1"/"0" o numeri
        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
        {
            result = Mathf.Abs(f) > 0.0001f;
            return true;
        }

        // accetta anche “on/off”, “yes/no”
        var lower = s.Trim().ToLowerInvariant();
        if (lower == "on" || lower == "yes") { result = true; return true; }
        if (lower == "off" || lower == "no") { result = false; return true; }

        return false;
    }
}