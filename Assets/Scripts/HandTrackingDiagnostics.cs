using UnityEngine;
using VRHands.CoEmb;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Comprehensive diagnostics for VR Hand tracking data flow
    /// Use this to debug issues with hand movement transmission
    /// </summary>
    public class HandTrackingDiagnostics : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HandJointDataSync m_HandDataSync;
        [SerializeField] private RoleSelector m_RoleSelector;
        
        [Header("Diagnostics Settings")]
        [SerializeField] private bool m_ContinuousDiagnostics = false;
        [SerializeField] private float m_DiagnosticsInterval = 2f;
        
        private float m_LastDiagnosticsTime;
        
        void Start()
        {
            if (m_HandDataSync == null)
                m_HandDataSync = FindAnyObjectByType<HandJointDataSync>();
                
            if (m_RoleSelector == null)
                m_RoleSelector = FindAnyObjectByType<RoleSelector>();
        }
        
        void Update()
        {
            if (m_ContinuousDiagnostics && Time.time - m_LastDiagnosticsTime > m_DiagnosticsInterval)
            {
                RunFullDiagnostics();
                m_LastDiagnosticsTime = Time.time;
            }
        }
        
        [ContextMenu("Run Full Diagnostics")]
        public void RunFullDiagnostics()
        {
            Debug.Log("=== VR HAND TRACKING DIAGNOSTICS ===");
            
            CheckSystemComponents();
            CheckHandDataSync();
            CheckNetworkConnections();
            CheckHandObjects();
            CheckCameraReferences();
            
            Debug.Log("=== DIAGNOSTICS COMPLETE ===");
        }
        
        void CheckSystemComponents()
        {
            Debug.Log("--- SYSTEM COMPONENTS ---");
            Debug.Log($"HandJointDataSync: {(m_HandDataSync != null ? "✓ Found" : "✗ Missing")}");
            Debug.Log($"RoleSelector: {(m_RoleSelector != null ? "✓ Found" : "✗ Missing")}");
            
            var serverBehaviour = FindAnyObjectByType<ServerBehaviour>();
            var clientBehaviour = FindAnyObjectByType<ClientBehaviour>();
            Debug.Log($"ServerBehaviour: {(serverBehaviour != null ? "✓ Active" : "✗ Not Active")}");
            Debug.Log($"ClientBehaviour: {(clientBehaviour != null ? "✓ Active" : "✗ Not Active")}");
        }
        
        void CheckHandDataSync()
        {
            if (m_HandDataSync == null)
            {
                Debug.LogError("HandJointDataSync not found!");
                return;
            }
            
            Debug.Log("--- HAND DATA SYNC ---");
            Debug.Log($"System Ready: {m_HandDataSync.IsSystemReady()}");
            Debug.Log($"Debug Info: {m_HandDataSync.GetDebugInfo()}");
            
            var leftHands = m_HandDataSync.GetLeftHandObjects();
            var rightHands = m_HandDataSync.GetRightHandObjects();
            
            Debug.Log($"Left Hand Objects - Local: {(leftHands.local != null ? leftHands.local.name : "NULL")}, " +
                     $"Foreign: {(leftHands.foreign != null ? leftHands.foreign.name : "NULL")}, " +
                     $"Blended: {(leftHands.blended != null ? leftHands.blended.name : "NULL")}");
                     
            Debug.Log($"Right Hand Objects - Local: {(rightHands.local != null ? rightHands.local.name : "NULL")}, " +
                     $"Foreign: {(rightHands.foreign != null ? rightHands.foreign.name : "NULL")}, " +
                     $"Blended: {(rightHands.blended != null ? rightHands.blended.name : "NULL")}");
        }
        
        void CheckNetworkConnections()
        {
            Debug.Log("--- NETWORK STATUS ---");
            
            var serverBehaviour = FindAnyObjectByType<ServerBehaviour>();
            var clientBehaviour = FindAnyObjectByType<ClientBehaviour>();
            
            if (serverBehaviour != null)
            {
                Debug.Log("Running as SERVER (Teacher)");
                // Check if we have any connections
            }
            else if (clientBehaviour != null)
            {
                Debug.Log("Running as CLIENT (Student)");
                // Check connection status
            }
            else
            {
                Debug.Log("No active network components - role not selected yet");
            }
        }
        
        void CheckHandObjects()
        {
            Debug.Log("--- HAND OBJECTS IN SCENE ---");
            
            var handSkeletonDrivers = FindObjectsByType<UnityEngine.XR.Hands.XRHandSkeletonDriver>(FindObjectsSortMode.None);
            Debug.Log($"Found {handSkeletonDrivers.Length} XRHandSkeletonDriver components:");
            
            foreach (var driver in handSkeletonDrivers)
            {
                var handTrackingEvents = driver.GetComponent<UnityEngine.XR.Hands.XRHandTrackingEvents>();
                string handedness = handTrackingEvents != null ? handTrackingEvents.handedness.ToString() : "Unknown";
                bool isActive = driver.gameObject.activeInHierarchy;
                int jointCount = driver.jointTransformReferences?.Count ?? 0;
                
                Debug.Log($"  - {driver.gameObject.name}: {handedness} hand, Active: {isActive}, Joints: {jointCount}");
            }
            
            var runtimeBlenders = FindObjectsByType<RuntimeHandJointBlender>(FindObjectsSortMode.None);
            Debug.Log($"Found {runtimeBlenders.Length} RuntimeHandJointBlender components:");
            
            foreach (var blender in runtimeBlenders)
            {
                var handObjects = blender.GetCurrentHandObjects();
                Debug.Log($"  - {blender.gameObject.name}: Local={handObjects.local?.name}, Foreign={handObjects.foreign?.name}, Blended={handObjects.blended?.name}");
            }
        }
        
        void CheckCameraReferences()
        {
            Debug.Log("--- CAMERA REFERENCES ---");
            
            var mainCamera = Camera.main;
            Debug.Log($"Camera.main: {(mainCamera != null ? mainCamera.name : "NULL")}");
            
            // Look for XR Camera Offset
            var cameraOffsets = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var transform in cameraOffsets)
            {
                if (transform.name.ToLower().Contains("camera") && transform.name.ToLower().Contains("offset"))
                {
                    Debug.Log($"Found potential Camera Offset: {transform.name} at {transform.position}");
                }
            }
        }
        
        [ContextMenu("Test Hand Data Flow")]
        public void TestHandDataFlow()
        {
            if (m_HandDataSync == null)
            {
                Debug.LogError("HandJointDataSync not found!");
                return;
            }
            
            Debug.Log("--- TESTING HAND DATA FLOW ---");
            
            // Test data extraction - use private method via SendMessage
            Debug.Log("Testing data extraction...");
            m_HandDataSync.SendMessage("TestDataExtractionEditor", SendMessageOptions.DontRequireReceiver);
            
            // Test foreign hand application - use private method via SendMessage
            Debug.Log("Testing foreign hand application...");
            m_HandDataSync.SendMessage("TestForeignHandApplication", SendMessageOptions.DontRequireReceiver);
        }
        
        [ContextMenu("Force Hand Object Refresh")]
        public void ForceHandObjectRefresh()
        {
            if (m_RoleSelector != null)
            {
                m_RoleSelector.RefreshHandObjects();
            }
        }
    }
}
