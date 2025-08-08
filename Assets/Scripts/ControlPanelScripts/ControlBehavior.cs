using WebSocketSharp;
using WebSocketSharp.Server;
using UnityEngine;
using System;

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
                if (float.TryParse(value, out float val) && OnExposureReceived != null)
                {
                    OnExposureReceived.Invoke(val);
                }
                break;

            // Aggiungerai qui gli altri case:
            // case "light": ...
            // case "voice": ...
        }
    }
}
