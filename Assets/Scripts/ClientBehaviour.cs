using UnityEngine;
using TMPro;
using Unity.Collections;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Text;
using UnityEngine.UI;
using Unity.Networking.Transport;
using VRHands.CoEmb;

public class ClientBehaviour : MonoBehaviour
{
    NetworkDriver m_Driver;
    NetworkConnection m_Connection;
    UdpClient m_UdpClient;

    HandJointDataSync m_HandDataSync;
    TMP_Text m_StatusText;
    TMP_InputField m_IPMask;
    string m_ServerMessage;
    ushort m_BroadcastPort;
    ushort m_ServerPort;
    string m_ServerIP;

    bool m_ListeningForBroadcast = false;
    bool m_ConnectionAvailable = false;

    public void Initialize(TMP_Text text, HandJointDataSync handDataSync, string message, ushort broadcastPort, ushort serverPort, TMP_InputField ipMask, Button ConnectButton)
    {
        Debug.Log($"[ClientBehaviour] Initializing with BroadcastPort={broadcastPort}, ServerPort={serverPort}");
        
        m_StatusText = text;
        m_HandDataSync = handDataSync;
        m_ServerMessage = message;
        m_BroadcastPort = broadcastPort;
        m_ServerPort = serverPort;
        m_IPMask = ipMask;

        // Set as student mode
        m_HandDataSync.SetStudent();

        m_Driver = NetworkDriver.Create();

        m_IPMask.gameObject.SetActive(true);
        ConnectButton.onClick.AddListener(SetIP);

        ListenForBroadcast();
    }

    void Update()
    {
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
                Debug.Log("[ClientBehaviour] Successfully connected to server!");
                m_StatusText.text = "[Student] Connected to teacher.";
                m_UdpClient?.Close();
            }
            else if (cmd == NetworkEvent.Type.Data)
            {
                Debug.Log("[ClientBehaviour] Received hand data from teacher");
                m_HandDataSync.ReadHandData(stream);
            }
            else if (cmd == NetworkEvent.Type.Disconnect)
            {
                Debug.Log("[ClientBehaviour] Disconnected from server");
                m_StatusText.text = "[Student] Disconnected from teacher.";
                m_Connection = default;
                
                ListenForBroadcast();
                return;
            }
        }
        
        // Send student's hand data to teacher if connected and system is ready
        if (m_Connection.IsCreated && m_HandDataSync.IsSystemReady())
        {
            // Additional validation: check if connection is still valid
            var connectionState = m_Driver.GetConnectionState(m_Connection);
            if (connectionState == Unity.Networking.Transport.NetworkConnection.State.Connected)
            {
                m_HandDataSync.SendHandData(m_Driver, m_Connection);
            }
            else if (Time.frameCount % 120 == 0) // Log every 2 seconds
            {
                Debug.LogWarning($"[ClientBehaviour] Connection exists but in state: {connectionState}, skipping data send");
                
                // If connection is disconnected, try to reconnect
                if (connectionState == Unity.Networking.Transport.NetworkConnection.State.Disconnected)
                {
                    Debug.Log("[ClientBehaviour] Connection disconnected, attempting to reconnect...");
                    m_Connection = default;
                    ListenForBroadcast();
                }
            }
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
        Debug.Log($"[ClientBehaviour] Attempting to connect to {m_ServerIP}:{m_ServerPort}");
        
        var endpoint = NetworkEndpoint.Parse(m_ServerIP, m_ServerPort);
        if (!endpoint.IsValid)
        {
            Debug.LogError($"[ClientBehaviour] Invalid endpoint: {m_ServerIP}:{m_ServerPort}");
            m_StatusText.text = "[Student] Error: Invalid IP address.";
            return;
        }

        m_Connection = m_Driver.Connect(endpoint);
        Debug.Log($"[ClientBehaviour] Connection initiated to {endpoint}");

        m_StatusText.text = "[Student] Connecting to teacher at " + m_ServerIP + ":" + m_ServerPort;
    }

    void ListenForBroadcast()
    {
        if (m_ListeningForBroadcast)
        {
            return;
        }

        Debug.Log($"[ClientBehaviour] Starting to listen for broadcasts on port {m_BroadcastPort}");
        m_StatusText.text = "[Student] Waiting for teacher ...";
        m_UdpClient?.Close();
        
        try
        {
            m_UdpClient = new UdpClient(m_BroadcastPort);
            m_UdpClient.EnableBroadcast = true;
            
            // Set socket options to help with broadcast reception
            m_UdpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            
            Debug.Log($"[ClientBehaviour] UDP client created and listening on port {m_BroadcastPort}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ClientBehaviour] Failed to create UDP client: {e.Message}");
            m_StatusText.text = "[Student] Error: Cannot listen for broadcasts. Check firewall settings.";
            return;
        }

        Task.Run(async () =>
        {
            try
            {
                string message = string.Empty;
                while (message != m_ServerMessage && !string.IsNullOrEmpty(m_ServerMessage))
                {
                    Debug.Log("[ClientBehaviour] Waiting for broadcast message...");
                    UdpReceiveResult result = await m_UdpClient.ReceiveAsync();
                    message = Encoding.ASCII.GetString(result.Buffer);
                    m_ServerIP = result.RemoteEndPoint.Address.ToString();
                    
                    Debug.Log($"[ClientBehaviour] Received broadcast: '{message}' from {m_ServerIP}");
                    
                    if (message == m_ServerMessage)
                    {
                        Debug.Log($"[ClientBehaviour] Found teacher server at {m_ServerIP}");
                        break;
                    }
                }
                m_ConnectionAvailable = true;
                m_ListeningForBroadcast = false;
            }
            catch (System.ObjectDisposedException)
            {
                Debug.Log("[ClientBehaviour] UDP client was disposed - stopping broadcast listening");
                m_ListeningForBroadcast = false;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ClientBehaviour] Broadcast listening failed: {e.Message}");
                m_ListeningForBroadcast = false;
            }
        });

        m_ListeningForBroadcast = true;
    }

    void SetIP()
    {
        m_ServerIP = m_IPMask.text;
        m_ConnectionAvailable = true;
    }
}