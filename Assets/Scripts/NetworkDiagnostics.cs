using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Network diagnostic tool to help troubleshoot VR networking issues
/// </summary>
public class NetworkDiagnostics : MonoBehaviour
{
    [Header("Test Configuration")]
    [SerializeField] private ushort m_TestBroadcastPort = 8888;
    [SerializeField] private ushort m_TestServerPort = 7777;
    [SerializeField] private bool m_AutoRunOnStart = false;

    void Start()
    {
        if (m_AutoRunOnStart)
        {
            RunNetworkDiagnostics();
        }
    }

    [ContextMenu("Run Network Diagnostics")]
    public void RunNetworkDiagnostics()
    {
        Debug.Log("=== VR Network Diagnostics ===");
        
        CheckLocalNetworkConfiguration();
        CheckPortAvailability();
        CheckFirewallGuidance();
        TestBroadcastCapability();
        
        Debug.Log("=== Diagnostics Complete ===");
    }

    private void CheckLocalNetworkConfiguration()
    {
        Debug.Log("--- Network Configuration ---");
        
        try
        {
            string hostName = Dns.GetHostName();
            Debug.Log($"Host Name: {hostName}");
            
            IPHostEntry hostEntry = Dns.GetHostEntry(hostName);
            List<IPAddress> validIPs = new List<IPAddress>();
            
            foreach (IPAddress ip in hostEntry.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                {
                    validIPs.Add(ip);
                    Debug.Log($"Valid IP Address: {ip}");
                }
            }
            
            if (validIPs.Count == 0)
            {
                Debug.LogWarning("No valid network interfaces found!");
            }
            else if (validIPs.Count > 1)
            {
                Debug.LogWarning($"Multiple network interfaces found ({validIPs.Count}). This might cause connectivity issues.");
                Debug.LogWarning("Recommended: Disable unused network adapters or specify exact IP addresses.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to get network configuration: {e.Message}");
        }
    }

    private void CheckPortAvailability()
    {
        Debug.Log("--- Port Availability ---");
        
        // Check server port
        bool serverPortAvailable = IsPortAvailable(m_TestServerPort, ProtocolType.Tcp);
        Debug.Log($"Server Port {m_TestServerPort} (TCP): {(serverPortAvailable ? "AVAILABLE" : "IN USE")}");
        
        // Check broadcast port
        bool broadcastPortAvailable = IsPortAvailable(m_TestBroadcastPort, ProtocolType.Udp);
        Debug.Log($"Broadcast Port {m_TestBroadcastPort} (UDP): {(broadcastPortAvailable ? "AVAILABLE" : "IN USE")}");
        
        if (!serverPortAvailable || !broadcastPortAvailable)
        {
            Debug.LogWarning("Some ports are in use. Consider changing port numbers or stopping conflicting applications.");
        }
    }

    private void CheckFirewallGuidance()
    {
        Debug.Log("--- Windows Firewall Guidance ---");
        Debug.LogWarning("IMPORTANT: If connection fails, check Windows Firewall:");
        Debug.LogWarning($"1. Allow Unity.exe through Windows Firewall");
        Debug.LogWarning($"2. Allow inbound connections on port {m_TestServerPort} (TCP)");
        Debug.LogWarning($"3. Allow inbound connections on port {m_TestBroadcastPort} (UDP)");
        Debug.LogWarning("4. Temporarily disable Windows Firewall to test if it's the issue");
        Debug.LogWarning("5. For VR headsets: Ensure both PC and headset are on the same network");
    }

    private void TestBroadcastCapability()
    {
        Debug.Log("--- Broadcast Test ---");
        
        try
        {
            using (UdpClient testClient = new UdpClient())
            {
                testClient.EnableBroadcast = true;
                
                byte[] testData = Encoding.ASCII.GetBytes("VR_NETWORK_TEST");
                IPEndPoint broadcastEndpoint = new IPEndPoint(IPAddress.Broadcast, m_TestBroadcastPort);
                
                testClient.Send(testData, testData.Length, broadcastEndpoint);
                Debug.Log($"Successfully sent broadcast test on port {m_TestBroadcastPort}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Broadcast test failed: {e.Message}");
            Debug.LogError("This suggests either port conflicts or firewall blocking UDP broadcast");
        }
    }

    private bool IsPortAvailable(int port, ProtocolType protocol)
    {
        try
        {
            if (protocol == ProtocolType.Tcp)
            {
                TcpListener listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                listener.Stop();
                return true;
            }
            else if (protocol == ProtocolType.Udp)
            {
                UdpClient client = new UdpClient(port);
                client.Close();
                return true;
            }
        }
        catch
        {
            return false;
        }
        return false;
    }

    [ContextMenu("Show Recommended Network Settings")]
    public void ShowRecommendedSettings()
    {
        Debug.Log("=== RECOMMENDED NETWORK SETTINGS ===");
        Debug.Log("Broadcast Port: 8888 (UDP) - Lower port, less likely to be blocked");
        Debug.Log("Server Port: 7777 (TCP) - Common Unity networking port");
        Debug.Log("Alternative Server Ports: 7776, 7778, 8000, 8080");
        Debug.Log("Alternative Broadcast Ports: 8887, 8889, 9999");
        Debug.Log("");
        Debug.Log("=== TROUBLESHOOTING STEPS ===");
        Debug.Log("1. Run this diagnostic on both teacher and student machines");
        Debug.Log("2. Ensure both devices are on the same network");
        Debug.Log("3. Temporarily disable Windows Firewall for testing");
        Debug.Log("4. Try different port combinations if current ones fail");
        Debug.Log("5. For VR headsets, check if they support UDP broadcast");
        Debug.Log("6. Consider using manual IP entry instead of broadcast discovery");
    }

    [ContextMenu("Test Current Network Manager Ports")]
    public void TestCurrentNetworkManagerPorts()
    {
        NetworkHandJointManager manager = FindObjectOfType<NetworkHandJointManager>();
        if (manager != null)
        {
            // Use reflection to get private port values
            var serverPortField = typeof(NetworkHandJointManager).GetField("m_ServerPort", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var broadcastPortField = typeof(NetworkHandJointManager).GetField("m_BroadcastPort", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (serverPortField != null && broadcastPortField != null)
            {
                ushort serverPort = (ushort)serverPortField.GetValue(manager);
                ushort broadcastPort = (ushort)broadcastPortField.GetValue(manager);
                
                Debug.Log($"NetworkHandJointManager is using Server Port: {serverPort}, Broadcast Port: {broadcastPort}");
                
                bool serverAvailable = IsPortAvailable(serverPort, ProtocolType.Tcp);
                bool broadcastAvailable = IsPortAvailable(broadcastPort, ProtocolType.Udp);
                
                Debug.Log($"Server Port {serverPort} availability: {(serverAvailable ? "AVAILABLE" : "IN USE")}");
                Debug.Log($"Broadcast Port {broadcastPort} availability: {(broadcastAvailable ? "AVAILABLE" : "IN USE")}");
            }
        }
        else
        {
            Debug.LogWarning("NetworkHandJointManager not found in scene");
        }
    }
}
