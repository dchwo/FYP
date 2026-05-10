using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

[System.Serializable]
public class Landmark { public float x, y, z; }

[System.Serializable]
public class HandData
{
    public Landmark[] landmarks;
    public bool pinching;
    public bool openPalm;
    public float palmX;
    public float palmY;
}

public class HandTrackingReceiver : MonoBehaviour
{
    UdpClient udpClient;
    Thread receiveThread;
    private string latestData = "";
    private readonly object dataLock = new object();

    public bool IsPinching { get; private set; }
    public bool IsOpenPalm { get; private set; }
    public float PalmX { get; private set; }
    public float PalmY { get; private set; }

    public ObjectInspector objectInspector;
    public float rotationSensitivity = 300f;

    private bool wasPinching = false;
    private bool wasOpenPalm = false;
    private float lastPalmX = float.MinValue;
    private float lastPalmY = float.MinValue;

    void Start()
    {
        udpClient = new UdpClient(5052);
        receiveThread = new Thread(ReceiveData);
        receiveThread.IsBackground = true;
        receiveThread.Start();
    }

    void ReceiveData()
    {
        IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, 0);
        while (true)
        {
            try
            {
                byte[] data = udpClient.Receive(ref endPoint);
                lock (dataLock)
                    latestData = Encoding.UTF8.GetString(data);
            }
            catch { }
        }
    }

    void Update()
    {
        string json;
        lock (dataLock) { json = latestData; }
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            HandData hand = JsonUtility.FromJson<HandData>(json);
            IsPinching = hand.pinching;
            IsOpenPalm = hand.openPalm;
            PalmX = hand.palmX;
            PalmY = hand.palmY;

            // No hand visible (sentinel -1). Reset and skip
            if (PalmX < 0f)
            {
                lastPalmX = float.MinValue;
                lastPalmY = float.MinValue;
                wasPinching = false;
                wasOpenPalm = false;
                return;
            }

            // Pinch to pick up / put down 
            if (IsPinching && !wasPinching)
            {
                if (!ObjectInspector.IsInspecting)
                    objectInspector.TryInspectFromHandTracking();
                else
                    objectInspector.StopInspect();
            }
            // Open palm + move hand to rotate object
            else if (IsOpenPalm && ObjectInspector.IsInspecting)
            {
                // First frame of open palm
                if (!wasOpenPalm || lastPalmX == float.MinValue)
                {
                    lastPalmX = PalmX;
                    lastPalmY = PalmY;
                }
                else
                {
                    float deltaX = PalmX - lastPalmX;
                    float deltaY = PalmY - lastPalmY;

                    // Ignore jitter (< 0.002) and glitch jumps (> 0.15)
                    bool validMove = (Mathf.Abs(deltaX) > 0.002f || Mathf.Abs(deltaY) > 0.002f)
                                  && (Mathf.Abs(deltaX) < 0.15f && Mathf.Abs(deltaY) < 0.15f);

                    if (validMove)
                        objectInspector.RotateFromHand(deltaX, deltaY, rotationSensitivity);

                    lastPalmX = PalmX;
                    lastPalmY = PalmY;
                }
            }
            else
            {
                // Neither pinching nor open palm. Reset position tracking
                lastPalmX = float.MinValue;
                lastPalmY = float.MinValue;
            }

            wasPinching = IsPinching;
            wasOpenPalm = IsOpenPalm;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[HTR] Error: {e.Message}");
        }
    }

    void OnDestroy()
    {
        receiveThread?.Abort();
        udpClient?.Close();
    }
}