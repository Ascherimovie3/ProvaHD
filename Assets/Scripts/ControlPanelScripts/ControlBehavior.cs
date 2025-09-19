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

// Mirroring dei vincoli della UI
public class ControlState
{
    public float Darkness { get; private set; } = 10.5f;
    public float Rain { get; private set; } = 0f;
    public float Turbolence { get; private set; } = 0f;

    public bool LightningOn { get; private set; } = false; // usato solo per clamp Rain
    public bool MasksOn { get; private set; } = false;
    public bool RumblingOn { get; private set; } = false;

    public string Voice { get; private set; } = "calm";

    public bool AllDisabled     => Darkness < 10.5f;
    public bool RainEnabled     => !AllDisabled && Darkness > 10.4f;
    public bool LightningEnabled=> RainEnabled && Rain > 9999f;
    public bool TurbEnabled     => RainEnabled && Rain > 9999f;
    public bool RumblingEnabled => RainEnabled && Rain > 9999f;

    public bool WorriedEnabled  => RainEnabled && Rain > 9999f;
    public bool MasksEnabled    => TurbEnabled && Turbolence > 0.0045f;
    public bool PanicEnabled    => TurbEnabled && Turbolence > 0.0045f;

    public bool ApplyExposure(float req, out float applied)
    {
        float minClamp = (Rain > 10000f) ? 10.5f : 9f;
        applied = Mathf.Clamp(req, minClamp, 12f);
        Darkness = applied;
        if (Darkness < 10.5f) Voice = "calm";
        return true;
    }

    public bool ApplyRain(float req, out float applied)
    {
        applied = Rain;
        if (!RainEnabled) return false;
        float minClamp = LightningOn ? 10000f : 0f;
        applied = Mathf.Clamp(req, minClamp, 20000f);
        Rain = applied;
        return true;
    }

    // Flash momentaneo: accetta solo ON se abilitato
    public bool ApplyFlash(bool on)
    {
        if (!LightningEnabled || !on) return false;
        LightningOn = true;
        return true;
    }
    public void AutoResetFlash() => LightningOn = false;

    public bool ApplyTurbolence(float req, out float applied)
    {
        applied = Turbolence;
        if (!TurbEnabled) return false;
        float minClamp = MasksOn ? 0.005f : 0f;
        applied = Mathf.Clamp(req, minClamp, 0.015f);
        Turbolence = applied;
        return true;
    }

    public bool ApplyRumbling(bool on)
    {
        if (!RumblingEnabled) return false;
        RumblingOn = on;
        return true;
    }

    public bool ApplyMasks(bool on)
    {
        if (!MasksEnabled) return false;
        MasksOn = on;
        return true;
    }

    public bool ApplyVoice(string req, out string applied)
    {
        req = (req ?? "").ToLowerInvariant();

        if (AllDisabled)
        {
            Voice = "calm";
            applied = Voice;
            return true;
        }

        if (req == "calm")
        {
            Voice = "calm"; applied = Voice; return true;
        }
        if (req == "worried" && WorriedEnabled)
        {
            Voice = "worried"; applied = Voice; return true;
        }
        if (req == "panic" && PanicEnabled)
        {
            Voice = "panic"; applied = Voice; return true;
        }

        applied = Voice; // richiesta non valida
        return false;
    }
}

public class ControlBehavior : WebSocketBehavior
{
    public Action<float>  OnExposureReceived;
    public Action<float>  OnRainReceived;
    public Action<bool>   OnLightningToggled;
    public Action<float>  OnTurbulenceChanged;
    public Action<bool>   OnRumblingToggled;
    public Action<bool>   OnMasksToggled;
    public Action<string> OnVoiceSelected;
    public Action<bool>   OnFlashToggled;

    // lo lasci come nel tuo esempio:
    public Action<Action> PostToMainThread;

    private readonly ControlState state = new ControlState();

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
                if (TryParseFloat(value, out var exposure))
                {
                    if (state.ApplyExposure(exposure, out var applied))
                    {
                        // callback exposure
                        if (PostToMainThread != null) PostToMainThread(() => OnExposureReceived?.Invoke(applied));
                        else OnExposureReceived?.Invoke(applied);

                        // eventuale forzatura voce calm
                        if (PostToMainThread != null) PostToMainThread(() => OnVoiceSelected?.Invoke(state.Voice));
                        else OnVoiceSelected?.Invoke(state.Voice);
                    }
                }
                break;

            case "rain":
                if (TryParseFloat(value, out var rainReq))
                {
                    if (state.ApplyRain(rainReq, out var applied))
                    {
                        if (PostToMainThread != null) PostToMainThread(() => OnRainReceived?.Invoke(applied));
                        else OnRainReceived?.Invoke(applied);
                    }
                }
                break;

            case "flash":
                if (TryParseBoolFlexible(value, out var flashOn) && flashOn)
                {
                    if (state.ApplyFlash(true))
                    {
                        if (PostToMainThread != null)
                        {
                            PostToMainThread(() => { OnLightningToggled?.Invoke(true); OnFlashToggled?.Invoke(true); });
                        }
                        else
                        {
                            OnLightningToggled?.Invoke(true);
                            OnFlashToggled?.Invoke(true);
                        }

                        // reset immediato dello stato usato per i clamp, come da tua UI (autoResetDelay è lato UI)
                        state.AutoResetFlash();
                    }
                }
                break;

            case "turbolence":
                if (TryParseFloat(value, out var turbReq))
                {
                    if (state.ApplyTurbolence(turbReq, out var applied))
                    {
                        if (PostToMainThread != null) PostToMainThread(() => OnTurbulenceChanged?.Invoke(applied));
                        else OnTurbulenceChanged?.Invoke(applied);
                    }
                }
                break;

            case "rumbling":
                if (TryParseBoolFlexible(value, out var rumbleOn))
                {
                    if (state.ApplyRumbling(rumbleOn))
                    {
                        if (PostToMainThread != null) PostToMainThread(() => OnRumblingToggled?.Invoke(rumbleOn));
                        else OnRumblingToggled?.Invoke(rumbleOn);
                    }
                }
                break;

            case "oxygenMasks":
                if (TryParseBoolFlexible(value, out var masksOn))
                {
                    if (state.ApplyMasks(masksOn))
                    {
                        if (PostToMainThread != null) PostToMainThread(() => OnMasksToggled?.Invoke(masksOn));
                        else OnMasksToggled?.Invoke(masksOn);
                    }
                }
                break;

            case "voices":
                {
                    if (state.ApplyVoice((value ?? "").ToLowerInvariant(), out var applied))
                    {
                        if (PostToMainThread != null) PostToMainThread(() => OnVoiceSelected?.Invoke(applied));
                        else OnVoiceSelected?.Invoke(applied);
                    }
                    else
                    {
                        // non valido → rinvia stato attuale per coerenza
                        if (PostToMainThread != null) PostToMainThread(() => OnVoiceSelected?.Invoke(state.Voice));
                        else OnVoiceSelected?.Invoke(state.Voice);
                    }
                }
                break;
        }
    }

    private bool TryParseFloat(string s, out float f)
        => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

    private bool TryParseBoolFlexible(string s, out bool result)
    {
        if (bool.TryParse(s, out result)) return true;
        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
        { result = Mathf.Abs(f) > 0.0001f; return true; }
        var lower = (s ?? "").Trim().ToLowerInvariant();
        if (lower == "on" || lower == "yes" || lower == "true") { result = true; return true; }
        if (lower == "off"|| lower == "no"  || lower == "false"){ result = false; return true; }
        return false;
    }
}