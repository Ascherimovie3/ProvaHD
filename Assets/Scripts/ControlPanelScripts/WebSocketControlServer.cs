using UnityEngine;
using WebSocketSharp.Server;

public class WebSocketControlServer : MonoBehaviour
{
    private WebSocketServer wss;
    [SerializeField] private ExposureManager exposureManager;

    void Start()
    {
        wss = new WebSocketServer(System.Net.IPAddress.Any, 8080);

        wss.AddWebSocketService<ControlBehavior>("/", behavior =>
        {
            behavior.OnExposureReceived = exposureManager.SetExposureFromNetwork;
        });


        wss.Start();
        Debug.Log("WebSocket server avviato su ws://localhost:8080");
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