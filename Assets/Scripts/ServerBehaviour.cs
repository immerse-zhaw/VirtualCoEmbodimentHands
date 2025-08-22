using UnityEngine;
using TMPro;
using Unity.Collections;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Linq;
using Unity.Networking.Transport;
using VRHands.CoEmb;

public class ServerBehaviour : MonoBehaviour
{
    NetworkDriver m_Driver;
    NativeList<NetworkConnection> m_Connections;
    UdpClient m_UdpClient;

    HandJointDataSync m_HandDataSync;
    TMP_Text m_StatusText;
    TMP_Text m_ServerAddressText;
    string m_ServerMessage;
    ushort m_BroadcastPort;
    ushort m_ServerPort;

    public void Initialize(TMP_Text text, HandJointDataSync handDataSync, string message, ushort broadcastPort, ushort serverPort, TMP_Text serverAddressText)
    {
        Debug.Log($"[ServerBehaviour] Initializing with BroadcastPort={broadcastPort}, ServerPort={serverPort}");
        
        m_StatusText = text;
        m_HandDataSync = handDataSync;
        m_ServerMessage = message;
        m_BroadcastPort = broadcastPort;
        m_ServerPort = serverPort;
        m_ServerAddressText = serverAddressText;

        // Set as teacher mode
        m_HandDataSync.SetTeacher();

        m_Connections = new NativeList<NetworkConnection>(25, Allocator.Persistent);
   
        m_Driver = NetworkDriver.Create();
        var endpoint = NetworkEndpoint.AnyIpv4.WithPort(m_ServerPort);
        
        Debug.Log($"[ServerBehaviour] Attempting to bind to port {m_ServerPort}");
        if (m_Driver.Bind(endpoint) != 0)
        {
            Debug.LogError($"[ServerBehaviour] Failed to bind to port {m_ServerPort}");
            m_StatusText.text = "[Teacher] Error: Server failed to bind to port " + m_ServerPort;
            return;
        }
        
        if (m_Driver.Listen() != 0)
        {
            Debug.LogError($"[ServerBehaviour] Failed to listen on port {m_ServerPort}");
            m_StatusText.text = "[Teacher] Error: Server failed to listen on port " + m_ServerPort;
            return;
        }
        
        Debug.Log($"[ServerBehaviour] Server successfully bound and listening on port {m_ServerPort}");
        
        string ip = Dns.GetHostAddresses(Dns.GetHostName()).First(ip => ip.AddressFamily == AddressFamily.InterNetwork).ToString();
        Debug.Log($"[ServerBehaviour] Server IP: {ip}:{m_ServerPort}");
        m_ServerAddressText.text = "Server: " + ip + ":" + m_ServerPort;

        BroadcastIP();
    }

    void Update()
    {

        if (!m_Driver.IsCreated)
            return;
        m_Driver.ScheduleUpdate().Complete();

        for (int i = 0; i < m_Connections.Length; i++)
        {
            if (!m_Connections[i].IsCreated)
            {
                m_Connections.RemoveAtSwapBack(i);
                i--;
                m_StatusText.text = "[Teacher] Connected to " + m_Connections.Length + " student(s)."; 
            }
        }

        NetworkConnection c;
        while ((c = m_Driver.Accept()) != default)
        {
            m_Connections.Add(c);
            Debug.Log($"[ServerBehaviour] New student connected! Total connections: {m_Connections.Length}");
            m_StatusText.text = "[Teacher] Connected to " + m_Connections.Length + " student(s)."; 
        }

        for (int i = 0; i < m_Connections.Length; i++)
        {
            NetworkEvent.Type command;
            while ((command = m_Driver.PopEventForConnection(m_Connections[i], out DataStreamReader stream)) != NetworkEvent.Type.Empty)
            {
                if (command == NetworkEvent.Type.Disconnect)
                {
                    Debug.Log($"[ServerBehaviour] Student disconnected. Remaining connections: {m_Connections.Length - 1}");
                    m_Connections[i] = default;
                    break;
                }
                else if (command == NetworkEvent.Type.Data)
                {
                    // Receive hand data from student and apply it to foreign hands
                    Debug.Log("[ServerBehaviour] Received hand data from student");
                    m_HandDataSync.ReadHandData(stream);
                }
            }
            
            // Send hand data if system is ready and connection is valid
            if (m_HandDataSync.IsSystemReady() && m_Connections[i].IsCreated)
            {
                // Additional validation: check connection state
                var connectionState = m_Driver.GetConnectionState(m_Connections[i]);
                if (connectionState == Unity.Networking.Transport.NetworkConnection.State.Connected)
                {
                    m_HandDataSync.SendHandData(m_Driver, m_Connections[i]);
                }
                else if (Time.frameCount % 120 == 0) // Log every 2 seconds
                {
                    Debug.LogWarning($"[ServerBehaviour] Connection {i} exists but in state: {connectionState}, skipping data send");
                    
                    // Clean up disconnected connections
                    if (connectionState == Unity.Networking.Transport.NetworkConnection.State.Disconnected)
                    {
                        Debug.Log($"[ServerBehaviour] Cleaning up disconnected connection {i}");
                        m_Connections[i] = default;
                    }
                }
            }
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
        Debug.Log("[ServerBehaviour] Starting broadcast...");
        m_StatusText.text = "[Teacher] Waiting for students ...";
        
        try
        {
            m_UdpClient = new UdpClient();
            m_UdpClient.EnableBroadcast = true;
            
            // Set socket options for better broadcast support
            m_UdpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            m_UdpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);
            
            Debug.Log($"[ServerBehaviour] UDP client created for broadcasting on port {m_BroadcastPort}");
            InvokeRepeating(nameof(SendBroadcast), 0f, 1f); // Send every second for better reliability
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ServerBehaviour] Failed to create broadcast client: {e.Message}");
            m_StatusText.text = "[Teacher] Error: Cannot broadcast. Check network settings.";
        }
    }

    void SendBroadcast()
    {
        try
        {
            byte[] data = Encoding.ASCII.GetBytes(m_ServerMessage);
            
            // Get local IP and calculate broadcast address
            string localIP = Dns.GetHostAddresses(Dns.GetHostName())
                .First(ip => ip.AddressFamily == AddressFamily.InterNetwork).ToString();
            
            // Send to multiple broadcast addresses for better coverage
            var broadcastAddresses = new[]
            {
                IPAddress.Broadcast, // 255.255.255.255
                IPAddress.Parse("192.168.97.255"), // Your subnet broadcast
                IPAddress.Parse("192.168.255.255"), // Common broadcast
                IPAddress.Parse("255.255.255.255")  // Explicit broadcast
            };
            
            foreach (var broadcastAddr in broadcastAddresses)
            {
                try
                {
                    m_UdpClient.Send(data, data.Length, new IPEndPoint(broadcastAddr, m_BroadcastPort));
                    Debug.Log($"[ServerBehaviour] Broadcast sent to {broadcastAddr}:{m_BroadcastPort} - Message: '{m_ServerMessage}'");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[ServerBehaviour] Failed to send broadcast to {broadcastAddr}: {e.Message}");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ServerBehaviour] Broadcast failed: {e.Message}");
        }
    }
}