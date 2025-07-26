using UnityEngine;
using TMPro;
using Unity.Collections;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Linq;
using Unity.Networking.Transport;
using VRHands.CoEmb;

/// <summary>
/// Enhanced ServerBehaviour that supports both legacy DataSync and new HandJointDataSync
/// </summary>
public class EnhancedServerBehaviour : MonoBehaviour
{
    NetworkDriver m_Driver;
    NativeList<NetworkConnection> m_Connections;
    UdpClient m_UdpClient;

    [Header("Data Sync Components")]
    [SerializeField] private DataSync m_LegacyDataSync; // For backwards compatibility
    [SerializeField] private HandJointDataSync m_HandJointDataSync; // New hand joint sync

    [Header("Network Settings")]
    [SerializeField] private bool m_UseHandJointSync = true; // Toggle between old and new system

    TMP_Text m_StatusText;
    TMP_Text m_ServerAddressText;
    string m_ServerMessage;
    ushort m_BroadcastPort;
    ushort m_ServerPort;

    public void Initialize(TMP_Text text, string message, ushort broadcastPort, ushort serverPort, TMP_Text serverAddressText, 
                          DataSync legacySync = null, HandJointDataSync handJointSync = null, bool useHandJointSync = true)
    {
        m_StatusText = text;
        m_LegacyDataSync = legacySync;
        m_HandJointDataSync = handJointSync;
        m_UseHandJointSync = useHandJointSync;
        m_ServerMessage = message;
        m_BroadcastPort = broadcastPort;
        m_ServerPort = serverPort;
        m_ServerAddressText = serverAddressText;

        m_Connections = new NativeList<NetworkConnection>(25, Allocator.Persistent);
   
        m_Driver = NetworkDriver.Create();
        var endpoint = NetworkEndpoint.AnyIpv4.WithPort(m_ServerPort);
        
        int bindResult = m_Driver.Bind(endpoint);
        if (bindResult != 0)
        {
            Debug.LogError($"[EnhancedServerBehaviour] Failed to bind to port {m_ServerPort}. Error code: {bindResult}");
            m_StatusText.text = $"[Teacher] Error: Port {m_ServerPort} is already in use or blocked. Try a different port.";
            
            // Try alternative ports
            for (ushort altPort = (ushort)(m_ServerPort + 1); altPort <= m_ServerPort + 10; altPort++)
            {
                var altEndpoint = NetworkEndpoint.AnyIpv4.WithPort(altPort);
                if (m_Driver.Bind(altEndpoint) == 0)
                {
                    m_ServerPort = altPort;
                    Debug.Log($"[EnhancedServerBehaviour] Successfully bound to alternative port {altPort}");
                    m_StatusText.text = $"[Teacher] Using alternative port {altPort}";
                    break;
                }
            }
            
            if (bindResult != 0)
            {
                m_StatusText.text = "[Teacher] Error: No available ports found. Check firewall settings.";
                return;
            }
        }
        
        if (m_Driver.Listen() != 0)
        {
            Debug.LogError("[EnhancedServerBehaviour] Failed to start listening");
            m_StatusText.text = "[Teacher] Error: Failed to start server listening";
            return;
        }
        
        string ip = Dns.GetHostAddresses(Dns.GetHostName()).First(ip => ip.AddressFamily == AddressFamily.InterNetwork).ToString();
        m_ServerAddressText.text = "Server: " + ip + ":" + m_ServerPort;

        // Set as teacher in the data sync components
        if (m_LegacyDataSync != null)
            m_LegacyDataSync.SetTeacher();
        if (m_HandJointDataSync != null)
            m_HandJointDataSync.SetTeacher();

        BroadcastIP();

        Debug.Log($"[EnhancedServerBehaviour] Initialized with {(m_UseHandJointSync ? "Hand Joint" : "Legacy")} sync mode");
    }

    void Update()
    {
        // Check if driver is properly created before using it
        if (!m_Driver.IsCreated)
            return;
            
        m_Driver.ScheduleUpdate().Complete();

        // Clean up disconnected connections
        for (int i = 0; i < m_Connections.Length; i++)
        {
            if (!m_Connections[i].IsCreated)
            {
                m_Connections.RemoveAtSwapBack(i);
                i--;
                m_StatusText.text = "[Teacher] Connected to " + m_Connections.Length + " student(s)."; 
            }
        }

        // Accept new connections
        NetworkConnection c;
        while ((c = m_Driver.Accept()) != default)
        {
            m_Connections.Add(c);
            m_StatusText.text = "[Teacher] Connected to " + m_Connections.Length + " student(s)."; 
        }

        // Process events and send data
        for (int i = 0; i < m_Connections.Length; i++)
        {
            NetworkEvent.Type command;
            while ((command = m_Driver.PopEventForConnection(m_Connections[i], out DataStreamReader stream)) != NetworkEvent.Type.Empty)
            {
                if (command == NetworkEvent.Type.Disconnect)
                {
                    m_Connections[i] = default;
                    break;
                }
                // Handle any incoming data from students if needed
                else if (command == NetworkEvent.Type.Data)
                {
                    // Could process student feedback data here if needed
                }
            }
            
            // Send data to this student
            SendDataToStudent(m_Connections[i]);
        }
    }

    /// <summary>
    /// Send data to a specific student using the configured sync method
    /// </summary>
    private void SendDataToStudent(NetworkConnection connection)
    {
        if (m_UseHandJointSync && m_HandJointDataSync != null && m_HandJointDataSync.IsSystemReady())
        {
            // Use new hand joint data transmission
            m_HandJointDataSync.SendHandData(m_Driver, connection);
        }
        else if (!m_UseHandJointSync && m_LegacyDataSync != null)
        {
            // Use legacy controller data transmission
            m_LegacyDataSync.SendData(m_Driver, connection);
        }
    }

    void OnDestroy()
    {
        if (m_Driver.IsCreated)
        {
            m_Driver.Dispose();
            m_Connections.Dispose();
        }
        m_UdpClient?.Close();
        CancelInvoke(nameof(SendBroadcast));
    }
    
    void BroadcastIP()
    {
        m_StatusText.text = "[Teacher] Waiting for students ...";
        
        try
        {
            m_UdpClient = new UdpClient();
            m_UdpClient.EnableBroadcast = true;
            InvokeRepeating(nameof(SendBroadcast), 0f, 3f);
            
            Debug.Log($"[EnhancedServerBehaviour] Broadcasting on port {m_BroadcastPort} every 3 seconds");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnhancedServerBehaviour] Failed to start broadcast: {e.Message}");
            m_StatusText.text = "[Teacher] Error: Failed to start broadcast. Check firewall settings.";
        }
    }

    void SendBroadcast()
    {
        try
        {
            byte[] data = Encoding.ASCII.GetBytes(m_ServerMessage);
            m_UdpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, m_BroadcastPort));
            
            Debug.Log($"[EnhancedServerBehaviour] Sent broadcast: '{m_ServerMessage}' on port {m_BroadcastPort}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnhancedServerBehaviour] Broadcast failed: {e.Message}");
        }
    }

    /// <summary>
    /// Toggle between hand joint sync and legacy sync modes
    /// </summary>
    [ContextMenu("Toggle Sync Mode")]
    public void ToggleSyncMode()
    {
        m_UseHandJointSync = !m_UseHandJointSync;
        Debug.Log($"[EnhancedServerBehaviour] Switched to {(m_UseHandJointSync ? "Hand Joint" : "Legacy")} sync mode");
    }

    /// <summary>
    /// Get debug information about the server
    /// </summary>
    public string GetDebugInfo()
    {
        string syncInfo = m_UseHandJointSync ? 
            (m_HandJointDataSync != null ? m_HandJointDataSync.GetDebugInfo() : "HandJointDataSync not set") :
            "Using Legacy DataSync";
            
        return $"Connections: {m_Connections.Length}, SyncMode: {(m_UseHandJointSync ? "HandJoint" : "Legacy")}, {syncInfo}";
    }

#if UNITY_EDITOR
    [ContextMenu("Log Server Status")]
    private void LogServerStatusEditor()
    {
        Debug.Log($"[EnhancedServerBehaviour] {GetDebugInfo()}");
    }
#endif
}
