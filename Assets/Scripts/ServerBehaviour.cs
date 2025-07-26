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
        if (m_Driver.Bind(endpoint) != 0)
        {
            m_StatusText.text = "[Teacher] Error: Server failed to bind to port " + m_ServerPort;
            return;
        }
        m_Driver.Listen();
        string ip = Dns.GetHostAddresses(Dns.GetHostName()).First(ip => ip.AddressFamily == AddressFamily.InterNetwork).ToString();
        m_ServerAddressText.text = "Server: " + ip + ":" + m_ServerPort;

        BroadcastIP();
    }

    void Update()
    {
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
            m_StatusText.text = "[Teacher] Connected to " + m_Connections.Length + " student(s)."; 
        }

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
            }
            
            // Send hand data if system is ready
            if (m_HandDataSync.IsSystemReady())
            {
                m_HandDataSync.SendHandData(m_Driver, m_Connections[i]);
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
        m_StatusText.text = "[Teacher] Waiting for students ...";
        m_UdpClient = new UdpClient();
        m_UdpClient.EnableBroadcast = true;
        InvokeRepeating(nameof(SendBroadcast), 0f, 3f);
    }

    void SendBroadcast()
    {
        byte[] data = Encoding.ASCII.GetBytes(m_ServerMessage);
        m_UdpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, m_BroadcastPort));
    }
}