using UnityEngine;
using System.Net.Sockets;
using System.Net;
using System.Text;
using TMPro;

/// <summary>
/// Simple TCP connection tester for debugging VR networking issues
/// </summary>
public class SimpleConnectionTester : MonoBehaviour
{
    [Header("Test Settings")]
    [SerializeField] private string m_TestServerIP = "127.0.0.1";
    [SerializeField] private int m_TestServerPort = 7777;
    [SerializeField] private TMP_Text m_StatusText;

    [Header("Test Results")]
    [SerializeField] private bool m_LastTestResult = false;
    [SerializeField] private string m_LastTestMessage = "";

    [ContextMenu("Test TCP Connection")]
    public void TestTCPConnection()
    {
        TestTCPConnection(m_TestServerIP, m_TestServerPort);
    }

    public void TestTCPConnection(string serverIP, int serverPort)
    {
        Debug.Log($"[SimpleConnectionTester] Testing TCP connection to {serverIP}:{serverPort}");
        
        try
        {
            using (TcpClient client = new TcpClient())
            {
                client.ReceiveTimeout = 5000; // 5 second timeout
                client.SendTimeout = 5000;
                
                // Try to connect
                var result = client.BeginConnect(serverIP, serverPort, null, null);
                bool success = result.AsyncWaitHandle.WaitOne(5000); // 5 second timeout
                
                if (success && client.Connected)
                {
                    client.EndConnect(result);
                    m_LastTestResult = true;
                    m_LastTestMessage = $"SUCCESS: TCP connection to {serverIP}:{serverPort} established";
                    Debug.Log($"[SimpleConnectionTester] {m_LastTestMessage}");
                    
                    if (m_StatusText != null)
                        m_StatusText.text = $"[Test] TCP Connection: SUCCESS";
                }
                else
                {
                    m_LastTestResult = false;
                    m_LastTestMessage = $"FAILED: TCP connection to {serverIP}:{serverPort} timed out";
                    Debug.LogWarning($"[SimpleConnectionTester] {m_LastTestMessage}");
                    
                    if (m_StatusText != null)
                        m_StatusText.text = $"[Test] TCP Connection: TIMEOUT";
                }
            }
        }
        catch (System.Exception e)
        {
            m_LastTestResult = false;
            m_LastTestMessage = $"FAILED: TCP connection to {serverIP}:{serverPort} failed: {e.Message}";
            Debug.LogError($"[SimpleConnectionTester] {m_LastTestMessage}");
            
            if (m_StatusText != null)
                m_StatusText.text = $"[Test] TCP Connection: FAILED";
        }
    }

    [ContextMenu("Test UDP Broadcast")]
    public void TestUDPBroadcast()
    {
        TestUDPBroadcast(8888);
    }

    public void TestUDPBroadcast(int broadcastPort)
    {
        Debug.Log($"[SimpleConnectionTester] Testing UDP broadcast on port {broadcastPort}");
        
        try
        {
            using (UdpClient client = new UdpClient())
            {
                client.EnableBroadcast = true;
                
                byte[] data = Encoding.ASCII.GetBytes("TEST_BROADCAST");
                IPEndPoint broadcastEndpoint = new IPEndPoint(IPAddress.Broadcast, broadcastPort);
                
                int bytesSent = client.Send(data, data.Length, broadcastEndpoint);
                
                m_LastTestResult = true;
                m_LastTestMessage = $"SUCCESS: UDP broadcast sent on port {broadcastPort} ({bytesSent} bytes)";
                Debug.Log($"[SimpleConnectionTester] {m_LastTestMessage}");
                
                if (m_StatusText != null)
                    m_StatusText.text = $"[Test] UDP Broadcast: SUCCESS";
            }
        }
        catch (System.Exception e)
        {
            m_LastTestResult = false;
            m_LastTestMessage = $"FAILED: UDP broadcast on port {broadcastPort} failed: {e.Message}";
            Debug.LogError($"[SimpleConnectionTester] {m_LastTestMessage}");
            
            if (m_StatusText != null)
                m_StatusText.text = $"[Test] UDP Broadcast: FAILED";
        }
    }

    [ContextMenu("Run Full Network Test")]
    public void RunFullNetworkTest()
    {
        Debug.Log("=== Full Network Test Starting ===");
        
        // Test TCP connection
        TestTCPConnection(m_TestServerIP, m_TestServerPort);
        
        // Wait a moment
        System.Threading.Thread.Sleep(1000);
        
        // Test UDP broadcast
        TestUDPBroadcast(8888);
        
        Debug.Log("=== Full Network Test Complete ===");
        Debug.Log($"Results: TCP={m_LastTestResult}, Message='{m_LastTestMessage}'");
    }

    public void SetTestTarget(string serverIP, int serverPort)
    {
        m_TestServerIP = serverIP;
        m_TestServerPort = serverPort;
        Debug.Log($"[SimpleConnectionTester] Test target set to {serverIP}:{serverPort}");
    }

    public bool GetLastTestResult()
    {
        return m_LastTestResult;
    }

    public string GetLastTestMessage()
    {
        return m_LastTestMessage;
    }
}
