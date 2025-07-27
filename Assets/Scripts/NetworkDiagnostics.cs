using UnityEngine;
using Unity.Networking.Transport;
using VRHands.CoEmb;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Network diagnostics tool for debugging connection issues
    /// </summary>
    public class NetworkDiagnostics : MonoBehaviour
    {
        [Header("Auto-Detection")]
        [SerializeField] private bool m_AutoDetectComponents = true;
        
        [Header("Manual References")]
        [SerializeField] private ServerBehaviour m_ServerBehaviour;
        [SerializeField] private ClientBehaviour m_ClientBehaviour;
        
        [Header("Diagnostics Settings")]
        [SerializeField] private bool m_ContinuousDiagnostics = false;
        [SerializeField] private float m_DiagnosticsInterval = 3f;
        
        private float m_LastDiagnosticsTime;
        
        void Start()
        {
            if (m_AutoDetectComponents)
            {
                if (m_ServerBehaviour == null)
                    m_ServerBehaviour = FindAnyObjectByType<ServerBehaviour>();
                    
                if (m_ClientBehaviour == null)
                    m_ClientBehaviour = FindAnyObjectByType<ClientBehaviour>();
            }
        }
        
        void Update()
        {
            if (m_ContinuousDiagnostics && Time.time - m_LastDiagnosticsTime > m_DiagnosticsInterval)
            {
                RunNetworkDiagnostics();
                m_LastDiagnosticsTime = Time.time;
            }
        }
        
        [ContextMenu("Run Network Diagnostics")]
        public void RunNetworkDiagnostics()
        {
            Debug.Log("=== NETWORK DIAGNOSTICS ===");
            
            CheckNetworkComponents();
            CheckServerState();
            CheckClientState();
            CheckSystemResources();
            
            Debug.Log("=== NETWORK DIAGNOSTICS COMPLETE ===");
        }
        
        void CheckNetworkComponents()
        {
            Debug.Log("--- NETWORK COMPONENTS ---");
            
            if (m_ServerBehaviour == null)
                m_ServerBehaviour = FindAnyObjectByType<ServerBehaviour>();
                
            if (m_ClientBehaviour == null)
                m_ClientBehaviour = FindAnyObjectByType<ClientBehaviour>();
            
            Debug.Log($"ServerBehaviour: {(m_ServerBehaviour != null ? "✓ Active" : "✗ Not Found")}");
            Debug.Log($"ClientBehaviour: {(m_ClientBehaviour != null ? "✓ Active" : "✗ Not Found")}");
            
            if (m_ServerBehaviour != null && m_ClientBehaviour != null)
            {
                Debug.LogWarning("Both Server and Client are active! This should not happen.");
            }
            else if (m_ServerBehaviour == null && m_ClientBehaviour == null)
            {
                Debug.LogWarning("No network components found. Please select a role first.");
            }
        }
        
        void CheckServerState()
        {
            if (m_ServerBehaviour == null) return;
            
            Debug.Log("--- SERVER STATE ---");
            Debug.Log("Role: SERVER (Teacher)");
            
            // Use reflection to access private fields for diagnostics
            var driverField = typeof(ServerBehaviour).GetField("m_Driver", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var connectionsField = typeof(ServerBehaviour).GetField("m_Connections", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (driverField != null && connectionsField != null)
            {
                var driver = (NetworkDriver)driverField.GetValue(m_ServerBehaviour);
                var connections = (Unity.Collections.NativeArray<NetworkConnection>)connectionsField.GetValue(m_ServerBehaviour);
                
                Debug.Log($"Driver Created: {driver.IsCreated}");
                Debug.Log($"Driver Bound: {(driver.IsCreated ? driver.Bound.ToString() : "N/A")}");
                Debug.Log($"Driver Listening: {(driver.IsCreated ? driver.Listening.ToString() : "N/A")}");
                Debug.Log($"Connections Array Length: {(connections.IsCreated ? connections.Length.ToString() : "N/A")}");
                
                if (connections.IsCreated)
                {
                    int activeConnections = 0;
                    for (int i = 0; i < connections.Length; i++)
                    {
                        if (connections[i].IsCreated)
                        {
                            var state = driver.GetConnectionState(connections[i]);
                            Debug.Log($"  Connection {i}: {state}");
                            if (state == NetworkConnection.State.Connected)
                                activeConnections++;
                        }
                    }
                    Debug.Log($"Active Connected Clients: {activeConnections}");
                }
            }
            else
            {
                Debug.LogWarning("Could not access ServerBehaviour internal state via reflection");
            }
        }
        
        void CheckClientState()
        {
            if (m_ClientBehaviour == null) return;
            
            Debug.Log("--- CLIENT STATE ---");
            Debug.Log("Role: CLIENT (Student)");
            
            // Use reflection to access private fields for diagnostics
            var driverField = typeof(ClientBehaviour).GetField("m_Driver", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var connectionField = typeof(ClientBehaviour).GetField("m_Connection", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (driverField != null && connectionField != null)
            {
                var driver = (NetworkDriver)driverField.GetValue(m_ClientBehaviour);
                var connection = (NetworkConnection)connectionField.GetValue(m_ClientBehaviour);
                
                Debug.Log($"Driver Created: {driver.IsCreated}");
                Debug.Log($"Connection Created: {connection.IsCreated}");
                
                if (driver.IsCreated && connection.IsCreated)
                {
                    var state = driver.GetConnectionState(connection);
                    Debug.Log($"Connection State: {state}");
                    
                    // Provide specific guidance based on state
                    switch (state)
                    {
                        case NetworkConnection.State.Disconnected:
                            Debug.LogWarning("Connection is Disconnected - Client needs to reconnect");
                            break;
                        case NetworkConnection.State.Connecting:
                            Debug.LogWarning("Connection is Connecting - Wait for connection to complete");
                            break;
                        case NetworkConnection.State.Connected:
                            Debug.Log("✓ Connection is Connected - Data transmission should work");
                            break;
                        default:
                            Debug.LogWarning($"Unknown connection state: {state}");
                            break;
                    }
                }
                else
                {
                    Debug.LogWarning("Driver or Connection not properly created");
                }
            }
            else
            {
                Debug.LogWarning("Could not access ClientBehaviour internal state via reflection");
            }
        }
        
        void CheckSystemResources()
        {
            Debug.Log("--- SYSTEM RESOURCES ---");
            Debug.Log($"Application Platform: {Application.platform}");
            Debug.Log($"Internet Reachability: {Application.internetReachability}");
            Debug.Log($"Frame Rate: {(1.0f / Time.unscaledDeltaTime):F1} FPS");
            Debug.Log($"Time Scale: {Time.timeScale}");
            
            // Check if we're in a good networking environment
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                Debug.LogWarning("No network reachability detected - Check your network connection");
            }
        }
        
        [ContextMenu("Force Reconnection")]
        public void ForceReconnection()
        {
            Debug.Log("--- FORCING RECONNECTION ---");
            
            if (m_ClientBehaviour != null)
            {
                Debug.Log("Triggering client reconnection...");
                // Use reflection to call private ListenForBroadcast method
                var listenMethod = typeof(ClientBehaviour).GetMethod("ListenForBroadcast", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (listenMethod != null)
                {
                    listenMethod.Invoke(m_ClientBehaviour, null);
                }
                else
                {
                    Debug.LogWarning("Could not access ListenForBroadcast method");
                }
            }
            else
            {
                Debug.LogWarning("No ClientBehaviour found to reconnect");
            }
        }
        
        [ContextMenu("Test Network Connectivity")]
        public void TestNetworkConnectivity()
        {
            Debug.Log("--- NETWORK CONNECTIVITY TEST ---");
            
            // Basic network tests
            Debug.Log($"Can ping localhost: {System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()}");
            
            try
            {
                var hostName = System.Net.Dns.GetHostName();
                Debug.Log($"Host Name: {hostName}");
                
                var addresses = System.Net.Dns.GetHostAddresses(hostName);
                Debug.Log($"Found {addresses.Length} IP addresses:");
                foreach (var addr in addresses)
                {
                    if (addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) // IPv4
                    {
                        Debug.Log($"  IPv4: {addr}");
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Network connectivity test failed: {e.Message}");
            }
        }
    }
}
