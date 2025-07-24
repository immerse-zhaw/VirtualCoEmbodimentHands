using UnityEngine;
using TMPro;
using Unity.Collections;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Text;
using UnityEngine.UI;
using Unity.Networking.Transport;
using VRHands.CoEmb;

/// <summary>
/// Enhanced ClientBehaviour that supports both legacy DataSync and new HandJointDataSync
/// </summary>
public class EnhancedClientBehaviour : MonoBehaviour
{
    NetworkDriver m_Driver;
    NetworkConnection m_Connection;
    UdpClient m_UdpClient;

    [Header("Data Sync Components")]
    [SerializeField] private DataSync m_LegacyDataSync; // For backwards compatibility
    [SerializeField] private HandJointDataSync m_HandJointDataSync; // New hand joint sync

    [Header("Network Settings")]
    [SerializeField] private bool m_UseHandJointSync = true; // Toggle between old and new system

    TMP_Text m_StatusText;
    TMP_InputField m_IPMask;
    string m_ServerMessage;
    ushort m_BroadcastPort;
    ushort m_ServerPort;
    string m_ServerIP;

    bool m_ListeningForBroadcast = false;
    bool m_ConnectionAvailable = false;

    public void Initialize(TMP_Text text, string message, ushort broadcastPort, ushort serverPort, TMP_InputField ipMask, Button ConnectButton,
                          DataSync legacySync = null, HandJointDataSync handJointSync = null, bool useHandJointSync = true)
    {
        m_StatusText = text;
        m_LegacyDataSync = legacySync;
        m_HandJointDataSync = handJointSync;
        m_UseHandJointSync = useHandJointSync;
        m_ServerMessage = message;
        m_BroadcastPort = broadcastPort;
        m_ServerPort = serverPort;
        m_IPMask = ipMask;

        m_Driver = NetworkDriver.Create();

        m_IPMask.gameObject.SetActive(true);
        ConnectButton.onClick.AddListener(SetIP);

        // Set as student in the data sync components
        if (m_LegacyDataSync != null)
            m_LegacyDataSync.SetStudent();
        if (m_HandJointDataSync != null)
            m_HandJointDataSync.SetStudent();

        ListenForBroadcast();

        Debug.Log($"[EnhancedClientBehaviour] Initialized with {(m_UseHandJointSync ? "Hand Joint" : "Legacy")} sync mode");
    }

    void Update()
    {
        // Check if driver is properly created before using it
        if (!m_Driver.IsCreated)
            return;
            
        m_Driver.ScheduleUpdate().Complete();

        if (!m_Connection.IsCreated)
        {
            if (!m_ConnectionAvailable)
            {
                return;
            }
            Connect();
            m_ConnectionAvailable = false;
        }

        NetworkEvent.Type cmd;
        while ((cmd = m_Connection.PopEvent(m_Driver, out DataStreamReader stream)) != NetworkEvent.Type.Empty)
        {
            if (cmd == NetworkEvent.Type.Connect)
            {
                m_StatusText.text = "[Student] Connected to teacher.";
                m_UdpClient?.Close(); 
            }
            else if (cmd == NetworkEvent.Type.Data)
            {
                // Read incoming data using the configured sync method
                ReadDataFromTeacher(stream);
            }
            else if (cmd == NetworkEvent.Type.Disconnect)
            {
                m_StatusText.text = "[Student] Disconnected from teacher.";
                m_Connection = default;
                
                ListenForBroadcast();
                return;
            }
        }
    }

    /// <summary>
    /// Read data from teacher using the configured sync method
    /// </summary>
    private void ReadDataFromTeacher(DataStreamReader stream)
    {
        if (m_UseHandJointSync && m_HandJointDataSync != null && m_HandJointDataSync.IsSystemReady())
        {
            // Use new hand joint data reception
            m_HandJointDataSync.ReadHandData(stream);
        }
        else if (!m_UseHandJointSync && m_LegacyDataSync != null)
        {
            // Use legacy controller data reception
            m_LegacyDataSync.ReadData(stream);
        }
    }

    void OnDestroy()
    {
        if (m_Driver.IsCreated)
        {
            m_Driver.Dispose();
        }
        m_UdpClient?.Close();
    }

    void Connect()
    {
        var endpoint = NetworkEndpoint.Parse(m_ServerIP, m_ServerPort);
        if (!endpoint.IsValid)
        {
            m_StatusText.text = "[Student] Error: Invalid IP address.";
            return;
        }

        m_Connection = m_Driver.Connect(endpoint);

        m_StatusText.text = "[Student] Connecting to teacher at " + m_ServerIP + ":" + m_ServerPort;
    }

    void ListenForBroadcast()
    {
        if (m_ListeningForBroadcast)
        {
            return;
        }

        m_StatusText.text = "[Student] Waiting for teacher ...";
        m_UdpClient?.Close();
        
        try
        {
            m_UdpClient = new UdpClient(m_BroadcastPort);
            m_UdpClient.EnableBroadcast = true;
            
            Debug.Log($"[EnhancedClientBehaviour] Listening for broadcasts on port {m_BroadcastPort}");

            Task.Run(async () =>
            {
                try
                {
                    string message = string.Empty;
                    while (message != m_ServerMessage)
                    {
                        UdpReceiveResult result = await m_UdpClient.ReceiveAsync();
                        message = Encoding.ASCII.GetString(result.Buffer);
                        m_ServerIP = result.RemoteEndPoint.Address.ToString();
                        
                        Debug.Log($"[EnhancedClientBehaviour] Received broadcast: '{message}' from {m_ServerIP}");
                    }
                    m_ConnectionAvailable = true;
                    m_ListeningForBroadcast = false;
                    
                    Debug.Log($"[EnhancedClientBehaviour] Found teacher at {m_ServerIP}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[EnhancedClientBehaviour] Broadcast listening failed: {e.Message}");
                    m_ListeningForBroadcast = false;
                }
            });

            m_ListeningForBroadcast = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnhancedClientBehaviour] Failed to start broadcast listener: {e.Message}");
            m_StatusText.text = "[Student] Error: Cannot listen for broadcasts. Check firewall settings.";
        }
    }

    void SetIP()
    {
        m_ServerIP = m_IPMask.text;
        m_ConnectionAvailable = true;
    }

    /// <summary>
    /// Toggle between hand joint sync and legacy sync modes
    /// </summary>
    [ContextMenu("Toggle Sync Mode")]
    public void ToggleSyncMode()
    {
        m_UseHandJointSync = !m_UseHandJointSync;
        Debug.Log($"[EnhancedClientBehaviour] Switched to {(m_UseHandJointSync ? "Hand Joint" : "Legacy")} sync mode");
    }

    /// <summary>
    /// Get debug information about the client
    /// </summary>
    public string GetDebugInfo()
    {
        string syncInfo = m_UseHandJointSync ? 
            (m_HandJointDataSync != null ? m_HandJointDataSync.GetDebugInfo() : "HandJointDataSync not set") :
            "Using Legacy DataSync";
            
        return $"Connected: {m_Connection.IsCreated}, SyncMode: {(m_UseHandJointSync ? "HandJoint" : "Legacy")}, {syncInfo}";
    }

#if UNITY_EDITOR
    [ContextMenu("Log Client Status")]
    private void LogClientStatusEditor()
    {
        Debug.Log($"[EnhancedClientBehaviour] {GetDebugInfo()}");
    }
#endif
}
