using UnityEngine;


using TMPro;
using Unity.Collections;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Text;
using UnityEngine.UI;
using Unity.Networking.Transport;

public class ClientBehaviour : MonoBehaviour
{
    NetworkDriver m_Driver;
    NetworkConnection m_Connection;
    UdpClient m_UdpClient;

    DataSync m_DataSync;
    TMP_Text m_StatusText;
    TMP_InputField m_IPMask;
    string m_ServerMessage;
    ushort m_BroadcastPort;
    ushort m_ServerPort;
    string m_ServerIP;

    bool m_ListeningForBroadcast = false;
    bool m_ConnectionAvailable = false;

    public void Initialize(TMP_Text text, DataSync sync, string message, ushort broadcastPort, ushort serverPort, TMP_InputField ipMask, Button ConnectButton)
    {
        m_StatusText = text;
        m_DataSync = sync;
        m_ServerMessage = message;
        m_BroadcastPort = broadcastPort;
        m_ServerPort = serverPort;
        m_IPMask = ipMask;

        m_Driver = NetworkDriver.Create();

        m_IPMask.gameObject.SetActive(true);
        ConnectButton.onClick.AddListener(SetIP);

        ListenForBroadcast();
    }

    void Update()
    {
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
                m_DataSync.ReadData(stream);
            }
            else if (cmd == NetworkEvent.Type.Disconnect)
            {
                m_StatusText.text = "[Student] Disconnected from teacher.";
                m_Connection = default;
                
                ListenForBroadcast();
                return;
            }
        }

        // Send student's hand data to teacher
        if (m_Connection.IsCreated)
        {
            m_DataSync.SendData(m_Driver, m_Connection);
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
        m_UdpClient = new UdpClient(m_BroadcastPort);
        m_UdpClient.EnableBroadcast = true;

        Task.Run(async () =>
        {
            string message = string.Empty;
            while (message != m_ServerMessage)
            {
                UdpReceiveResult result = await m_UdpClient.ReceiveAsync();
                message = Encoding.ASCII.GetString(result.Buffer);
                m_ServerIP = result.RemoteEndPoint.Address.ToString();
            }
            m_ConnectionAvailable = true;
            m_ListeningForBroadcast = false;
        });

        m_ListeningForBroadcast = true;
    }

    void SetIP()
    {
        m_ServerIP = m_IPMask.text;
        m_ConnectionAvailable = true;
    }
}