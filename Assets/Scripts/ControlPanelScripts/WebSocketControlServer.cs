using UnityEngine;
using WebSocketSharp.Server;
using System.Threading;

public class WebSocketControlServer : MonoBehaviour
{
    private WebSocketServer wss;
    [SerializeField] private ExposureManager exposureManager;
    [SerializeField] private RainManager rainManager;
    [SerializeField] private LightningManager lightningManager;
    [SerializeField] private TurbulenceManager turbulenceManager;
    [SerializeField] private RumblingManager rumblingManager;
    [SerializeField] private MasksManager masksManager;
    [SerializeField] private VoiceManager voiceManager;
    [SerializeField] private FlashManager flashManager;
    [SerializeField] private EmotionsController emotionsController;

    private SynchronizationContext unityContext;

    void Start()
    {
        // Cattura il main thread context
        unityContext = SynchronizationContext.Current;

        //wss = new WebSocketServer(System.Net.IPAddress.Any, 8080);
        wss = new WebSocketServer(System.Net.IPAddress.Any, 8080);

        wss.AddWebSocketService<ControlBehavior>("/", behavior =>
        {
            // Passa un dispatcher verso il main thread
            behavior.PostToMainThread = action => unityContext.Post(_ => action(), null);

            behavior.OnExposureReceived = exposureManager != null
                ? (System.Action<float>)exposureManager.SetExposureFromNetwork
                : null;

            behavior.OnRainReceived = rainManager != null
                ? (System.Action<float>)rainManager.SetRainIntensityFromNetwork
                : null;

            behavior.OnLightningToggled = lightningManager != null
                ? (System.Action<bool>)lightningManager.SetLightningEnabledFromNetwork
                : null;

            behavior.OnTurbulenceChanged  = turbulenceManager != null
                ? (System.Action<float>)turbulenceManager.SetTurbulenceLevelFromNetwork  
                : null;

            behavior.OnRumblingToggled = rumblingManager != null
                ? (System.Action<bool>)rumblingManager.SetRumblingActive
                : null;

            behavior.OnMasksToggled = masksManager != null
                ? (System.Action<bool>)masksManager.SetMasksActiveFromNetwork         
                : null;

            behavior.OnVoiceSelected = voiceManager != null 
                ? (System.Action<string>)voiceManager.SetVoiceFromNetwork 
                : null;

            behavior.OnFlashToggled = flashManager != null
                ? (System.Action<bool>)flashManager.SetFlashEnabledFromNetwork
                : null;

            if (emotionsController != null)
            {
                behavior.OnCalmChanged  = emotionsController.SetCalmFromNetwork;
                behavior.OnFearChanged  = emotionsController.SetFearFromNetwork;
                behavior.OnAngerChanged = emotionsController.SetAngerFromNetwork;
                Debug.Log("[WebSocketControlServer] EmotionsController collegato");
            }
            else
            {
                Debug.LogWarning("[WebSocketControlServer] EmotionsController NON assegnato in Inspector");
            }
        });

        wss.Start();
        Debug.Log("WebSocket server avviato su ws://0.0.0.0:8080");
    }

    void OnApplicationQuit()
    {
        if (wss != null)
        {
            wss.Stop();
            Debug.Log("WebSocket server fermato.");
        }
    }
}