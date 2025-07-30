using UnityEngine;
using Unity.Networking.Transport;
using UnityEngine.UI;
using UnityEngine.XR.Hands;
using System.Collections;
using System.Collections.Generic;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Enhanced DataSync that handles both controller and hand joint data transmission
    /// Integrates with RuntimeHandJointBlender to provide foreign hand data from network
    /// </summary>
    public class HandJointDataSync : MonoBehaviour
    {
        [Header("Hand Object Settings")]
        [SerializeField] private bool m_AutoFindHandObjects = true;
        
        [Header("Manual Hand Object Assignment (if Auto Find disabled)")]
        [SerializeField] private GameObject m_LocalLeftHandObject;
        [SerializeField] private GameObject m_LocalRightHandObject;
        [SerializeField] private GameObject m_ForeignLeftHandObject;
        [SerializeField] private GameObject m_ForeignRightHandObject;
        [SerializeField] private GameObject m_BlendedLeftHandObject;
        [SerializeField] private GameObject m_BlendedRightHandObject;

        [Header("Hand Joint Blenders")]
        [SerializeField] private RuntimeHandJointBlender m_LeftHandBlender;
        [SerializeField] private RuntimeHandJointBlender m_RightHandBlender;

        [Header("Camera Reference")]
        [SerializeField] private Transform m_CameraOffset; // Reference to Camera Offset from XR Rig

        [Header("UI Controls")]
        [SerializeField] private Slider m_BlendFactorSlider;

        [Header("Debug")]
        [SerializeField] private bool m_EnableDebugLogging = true;
        [SerializeField] private float m_HandObjectSearchInterval = 1f; // How often to search for hand objects

        // Hand skeleton drivers for data extraction
        private XRHandSkeletonDriver m_LocalLeftSkeletonDriver;
        private XRHandSkeletonDriver m_LocalRightSkeletonDriver;
        private XRHandSkeletonDriver m_ForeignLeftSkeletonDriver;
        private XRHandSkeletonDriver m_ForeignRightSkeletonDriver;

        // Joint transform mappings for data extraction
        private Dictionary<XRHandJointID, Transform> m_LocalLeftJoints = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_LocalRightJoints = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_ForeignLeftJoints = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_ForeignRightJoints = new Dictionary<XRHandJointID, Transform>();

        // Last received hand data
        private HandNetworkPacket m_LastReceivedPacket;
        private bool m_HasReceivedData = false;

        private bool m_IsTeacher = false;
        private bool m_SystemInitialized = false;
        
        // Hand object search system
        private Coroutine m_HandObjectSearchCoroutine;
        private RuntimeHandJointBlender m_HandJointBlender;
        private Transform m_CameraTransform;

        void Start()
        {
            // Initialize camera reference
            m_CameraTransform = Camera.main?.transform;
            if (m_CameraTransform == null)
            {
                Debug.LogError("[HandJointDataSync] Camera.main not found! Hand data will not be properly transformed.");
            }
            
            InitializeSystem();
        }

        public void SetTeacher()
        {
            m_IsTeacher = true;
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] Set as Teacher");
        }

        public void SetStudent()
        {
            m_IsTeacher = false;
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] Set as Student");
        }

        /// <summary>
        /// Initialize the hand data sync system
        /// </summary>
        private void InitializeSystem()
        {
            if (m_AutoFindHandObjects)
            {
                StartHandObjectSearch();
            }
            else
            {
                InitializeWithManualAssignments();
            }
        }
        
        void StartHandObjectSearch()
        {
            if (m_HandObjectSearchCoroutine != null)
            {
                StopCoroutine(m_HandObjectSearchCoroutine);
            }
            
            m_HandObjectSearchCoroutine = StartCoroutine(SearchForHandObjects());
        }
        
        System.Collections.IEnumerator SearchForHandObjects()
        {
            while (!m_SystemInitialized)
            {
                if (FindHandObjects())
                {
                    if (m_EnableDebugLogging)
                        Debug.Log("[HandJointDataSync] Hand objects found and system initialized!");
                    break;
                }
                
                if (m_EnableDebugLogging)
                    Debug.Log("[HandJointDataSync] Searching for hand objects...");
                    
                yield return new WaitForSeconds(m_HandObjectSearchInterval);
            }
        }
        
        bool FindHandObjects()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] Starting auto-find for hand objects...");
                
            // Look for RuntimeHandJointBlender in the scene
            RuntimeHandJointBlender[] blenders = FindObjectsByType<RuntimeHandJointBlender>(FindObjectsSortMode.None);
            
            if (m_EnableDebugLogging)
                Debug.Log($"[HandJointDataSync] Found {blenders.Length} RuntimeHandJointBlender components");
            
            bool foundAnyHand = false;
            
            foreach (var blender in blenders)
            {
                if (m_EnableDebugLogging)
                    Debug.Log($"[HandJointDataSync] Checking blender on GameObject: {blender.gameObject.name}");
                    
                // Try to get hand objects from this blender (each blender handles one hand)
                if (TryGetHandObjectsFromSingleBlender(blender))
                {
                    foundAnyHand = true;
                    if (m_EnableDebugLogging)
                        Debug.Log($"[HandJointDataSync] Successfully got hand objects from blender: {blender.gameObject.name}");
                }
            }
            
            if (foundAnyHand)
            {
                InitializeWithFoundObjects();
                return true;
            }
            
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] No valid hand objects found from blenders, trying name-based search...");
            
            // Fallback to name-based search if blenders don't have objects
            return TryFindHandObjectsByName();
        }
        
        bool TryGetHandObjectsFromSingleBlender(RuntimeHandJointBlender blender)
        {
            // RuntimeHandJointBlender works with one hand at a time
            // Check if it has hand objects set up and use them
            var handObjects = blender.GetCurrentHandObjects();
            
            if (handObjects.local != null && handObjects.foreign != null)
            {
                // Determine if this is left or right hand by checking the hand objects
                bool isLeftHand = IsLeftHand(handObjects.local);
                
                if (isLeftHand)
                {
                    m_LocalLeftHandObject = handObjects.local;
                    m_ForeignLeftHandObject = handObjects.foreign;
                    if (handObjects.blended != null)
                        m_BlendedLeftHandObject = handObjects.blended;
                    if (m_EnableDebugLogging)
                        Debug.Log("[HandJointDataSync] Found LEFT hand objects from blender");
                }
                else
                {
                    m_LocalRightHandObject = handObjects.local;
                    m_ForeignRightHandObject = handObjects.foreign;
                    if (handObjects.blended != null)
                        m_BlendedRightHandObject = handObjects.blended;
                    if (m_EnableDebugLogging)
                        Debug.Log("[HandJointDataSync] Found RIGHT hand objects from blender");
                }
                
                return true;
            }
            
            return false;
        }
        
        bool IsLeftHand(GameObject handObject)
        {
            // Check the name or XRHandTrackingEvents component to determine handedness
            if (handObject.name.ToLower().Contains("left"))
                return true;
            if (handObject.name.ToLower().Contains("right"))
                return false;
                
            // Check XRHandTrackingEvents component
            var trackingEvents = handObject.GetComponent<XRHandTrackingEvents>();
            if (trackingEvents != null)
            {
                return trackingEvents.handedness == UnityEngine.XR.Hands.Handedness.Left;
            }
            
            // Default to left if we can't determine
            return true;
        }
        
        bool TryFindHandObjectsByName()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] Starting name-based hand object search...");
                
            // Use similar naming patterns as RuntimeHandBlenderSetup
            var localLeft = FindGameObjectByNamePattern("LeftHand(Clone)");
            var localRight = FindGameObjectByNamePattern("RightHand(Clone)");
            var foreignLeft = FindGameObjectByNamePattern("ForeignLeftArm");
            var foreignRight = FindGameObjectByNamePattern("ForeignRightArm");
            
            if (m_EnableDebugLogging)
            {
                Debug.Log($"[HandJointDataSync] Name search results:");
                Debug.Log($"  Local Left: {(localLeft != null ? localLeft.name : "NOT FOUND")}");
                Debug.Log($"  Local Right: {(localRight != null ? localRight.name : "NOT FOUND")}");
                Debug.Log($"  Foreign Left: {(foreignLeft != null ? foreignLeft.name : "NOT FOUND")}");
                Debug.Log($"  Foreign Right: {(foreignRight != null ? foreignRight.name : "NOT FOUND")}");
            }
            
            bool foundAny = false;
            
            if (localLeft != null && foreignLeft != null)
            {
                m_LocalLeftHandObject = localLeft;
                m_ForeignLeftHandObject = foreignLeft;
                foundAny = true;
                if (m_EnableDebugLogging)
                    Debug.Log("[HandJointDataSync] Assigned LEFT hand objects from name search");
            }
            
            if (localRight != null && foreignRight != null)
            {
                m_LocalRightHandObject = localRight;
                m_ForeignRightHandObject = foreignRight;
                foundAny = true;
                if (m_EnableDebugLogging)
                    Debug.Log("[HandJointDataSync] Assigned RIGHT hand objects from name search");
            }
            
            if (foundAny && m_EnableDebugLogging)
            {
                Debug.Log("[HandJointDataSync] Found hand objects by name patterns");
            }
            
            return foundAny;
        }
        
        GameObject FindGameObjectByNamePattern(string namePattern)
        {
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.Contains(namePattern) || obj.name == namePattern)
                {
                    // Verify it has XRHandSkeletonDriver
                    if (obj.GetComponent<XRHandSkeletonDriver>() != null)
                    {
                        return obj;
                    }
                }
            }
            
            return null;
        }
        
        void InitializeWithFoundObjects()
        {
            if (m_EnableDebugLogging)
            {
                Debug.Log($"[HandJointDataSync] Initializing with found hand objects:");
                Debug.Log($"  Local Left: {(m_LocalLeftHandObject != null ? m_LocalLeftHandObject.name : "None")}");
                Debug.Log($"  Local Right: {(m_LocalRightHandObject != null ? m_LocalRightHandObject.name : "None")}");
                Debug.Log($"  Foreign Left: {(m_ForeignLeftHandObject != null ? m_ForeignLeftHandObject.name : "None")}");
                Debug.Log($"  Foreign Right: {(m_ForeignRightHandObject != null ? m_ForeignRightHandObject.name : "None")}");
            }
            
            InitializeWithManualAssignments();
        }
        
        void InitializeWithManualAssignments()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] Setting up joint mappings with current hand objects");
                
            // Find skeleton drivers
            if (m_LocalLeftHandObject != null)
                m_LocalLeftSkeletonDriver = m_LocalLeftHandObject.GetComponent<XRHandSkeletonDriver>();
            if (m_LocalRightHandObject != null)
                m_LocalRightSkeletonDriver = m_LocalRightHandObject.GetComponent<XRHandSkeletonDriver>();
            if (m_ForeignLeftHandObject != null)
                m_ForeignLeftSkeletonDriver = m_ForeignLeftHandObject.GetComponent<XRHandSkeletonDriver>();
            if (m_ForeignRightHandObject != null)
                m_ForeignRightSkeletonDriver = m_ForeignRightHandObject.GetComponent<XRHandSkeletonDriver>();

            // Initialize joint mappings (will be populated once skeleton drivers are ready)
            StartCoroutine(DelayedInitialization());
        }

        /// <summary>
        /// Wait for skeleton drivers to be ready, then initialize joint mappings
        /// </summary>
        private System.Collections.IEnumerator DelayedInitialization()
        {
            yield return new WaitForSeconds(1f); // Wait for skeleton drivers to initialize

            InitializeJointMappings(m_LocalLeftSkeletonDriver, m_LocalLeftJoints, "Local Left");
            InitializeJointMappings(m_LocalRightSkeletonDriver, m_LocalRightJoints, "Local Right");
            InitializeJointMappings(m_ForeignLeftSkeletonDriver, m_ForeignLeftJoints, "Foreign Left");
            InitializeJointMappings(m_ForeignRightSkeletonDriver, m_ForeignRightJoints, "Foreign Right");

            // Setup hand blenders if they exist
            if (m_LeftHandBlender != null)
            {
                m_LeftHandBlender.SetHandObjects(m_LocalLeftHandObject, m_ForeignLeftHandObject, m_BlendedLeftHandObject);
            }
            if (m_RightHandBlender != null)
            {
                m_RightHandBlender.SetHandObjects(m_LocalRightHandObject, m_ForeignRightHandObject, m_BlendedRightHandObject);
            }

            m_SystemInitialized = true;

            if (m_EnableDebugLogging)
                Debug.Log("[HandJointDataSync] System initialization complete");
        }

        /// <summary>
        /// Initialize joint transform mappings for a skeleton driver
        /// </summary>
        private void InitializeJointMappings(XRHandSkeletonDriver skeletonDriver, Dictionary<XRHandJointID, Transform> jointDict, string handName)
        {
            if (skeletonDriver == null)
            {
                if (m_EnableDebugLogging)
                    Debug.LogWarning($"[HandJointDataSync] {handName} skeleton driver not found");
                return;
            }

            jointDict.Clear();
            var jointReferences = skeletonDriver.jointTransformReferences;
            if (jointReferences != null)
            {
                foreach (var jointRef in jointReferences)
                {
                    if (jointRef.jointTransform != null)
                    {
                        jointDict[jointRef.xrHandJointID] = jointRef.jointTransform;
                    }
                }
            }

            if (m_EnableDebugLogging)
                Debug.Log($"[HandJointDataSync] Initialized {jointDict.Count} joints for {handName}");
        }

        /// <summary>
        /// Extract hand data from local hand joints
        /// </summary>
        private HandData ExtractHandData(Dictionary<XRHandJointID, Transform> jointDict, Handedness handedness)
        {
            if (jointDict.Count == 0)
                return new HandData(Time.time, handedness, false, Vector3.zero, Quaternion.identity);

            // Get wrist position and rotation
            Vector3 wristPosition = Vector3.zero;
            Quaternion wristRotation = Quaternion.identity;
            bool hasWrist = false;

            if (jointDict.TryGetValue(XRHandJointID.Wrist, out Transform wristTransform) && wristTransform != null)
            {
                // Convert to camera-relative coordinates
                wristPosition = m_CameraOffset.InverseTransformPoint(wristTransform.position);
                wristRotation = Quaternion.Inverse(m_CameraOffset.rotation) * wristTransform.rotation;
                hasWrist = true;
            }

            var handData = new HandData(Time.time, handedness, hasWrist, wristPosition, wristRotation);

            // Add all joint data (positions and rotations relative to camera)
            foreach (var kvp in jointDict)
            {
                var jointID = kvp.Key;
                var jointTransform = kvp.Value;

                if (jointTransform != null)
                {
                    Vector3 relativePos = m_CameraOffset.InverseTransformPoint(jointTransform.position);
                    Quaternion relativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * jointTransform.rotation;
                    handData.AddJoint(jointID, relativePos, relativeRot);
                }
            }

            return handData;
        }

        /// <summary>
        /// Apply received hand data to foreign hand joints
        /// </summary>
        private void ApplyHandData(HandData handData, Dictionary<XRHandJointID, Transform> jointDict)
        {
            if (!handData.isTracked || jointDict.Count == 0)
                return;

            // Apply wrist transform
            if (jointDict.TryGetValue(XRHandJointID.Wrist, out Transform wristTransform) && wristTransform != null)
            {
                Vector3 worldWristPos = m_CameraOffset.TransformPoint(handData.wristPosition);
                Quaternion worldWristRot = m_CameraOffset.rotation * handData.wristRotation;
                
                wristTransform.position = worldWristPos;
                wristTransform.rotation = worldWristRot;
            }

            // Apply all other joint transforms
            for (int i = 0; i < handData.joints.Length; i++)
            {
                var jointData = handData.joints[i];
                
                // Skip wrist since we already handled it
                if (jointData.jointID == XRHandJointID.Wrist)
                    continue;

                if (jointDict.TryGetValue(jointData.jointID, out Transform jointTransform) && jointTransform != null)
                {
                    Vector3 worldJointPos = m_CameraOffset.TransformPoint(jointData.position);
                    Quaternion worldJointRot = m_CameraOffset.rotation * jointData.rotation;
                    
                    jointTransform.position = worldJointPos;
                    jointTransform.rotation = worldJointRot;
                }
            }
        }

        /// <summary>
        /// Send hand data over network - sends separate packets for each hand to avoid size issues
        /// </summary>
        public void SendHandData(NetworkDriver driver, NetworkConnection connection)
        {
            if (!m_SystemInitialized)
            {
                if (m_EnableDebugLogging && Time.frameCount % 120 == 0) // Log every 2 seconds
                    Debug.LogWarning("[HandJointDataSync] Cannot send data - system not initialized");
                return;
            }

            bool leftSent = false;
            bool rightSent = false;

            // Send left hand data in separate packet
            if (m_LocalLeftJoints.Count > 0)
            {
                var leftHandData = ExtractHandData(m_LocalLeftJoints, Handedness.Left);
                var leftPacket = new HandNetworkPacket(Time.time);
                leftPacket.SetLeftHand(leftHandData);

                if (driver.BeginSend(connection, out var leftWriter) == 0)
                {
                    try
                    {
                        HandDataSerializer.WriteHandPacket(ref leftWriter, leftPacket);
                        var leftResult = driver.EndSend(leftWriter);
                        
                        if (leftResult != 0 && m_EnableDebugLogging)
                        {
                            Debug.LogWarning($"[HandJointDataSync] Failed to send left hand data, result: {leftResult}");
                        }
                        else
                        {
                            leftSent = true;
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[HandJointDataSync] Error writing left hand packet: {e.Message}");
                        try { driver.EndSend(leftWriter); } catch { }
                    }
                }
                else
                {
                    if (m_EnableDebugLogging && Time.frameCount % 120 == 0)
                    {
                        Debug.LogWarning("[HandJointDataSync] Failed to begin send for left hand - connection may not be ready");
                    }
                }
            }

            // Send right hand data in separate packet
            if (m_LocalRightJoints.Count > 0)
            {
                var rightHandData = ExtractHandData(m_LocalRightJoints, Handedness.Right);
                var rightPacket = new HandNetworkPacket(Time.time);
                rightPacket.SetRightHand(rightHandData);

                if (driver.BeginSend(connection, out var rightWriter) == 0)
                {
                    try
                    {
                        HandDataSerializer.WriteHandPacket(ref rightWriter, rightPacket);
                        var rightResult = driver.EndSend(rightWriter);
                        
                        if (rightResult != 0 && m_EnableDebugLogging)
                        {
                            Debug.LogWarning($"[HandJointDataSync] Failed to send right hand data, result: {rightResult}");
                        }
                        else
                        {
                            rightSent = true;
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[HandJointDataSync] Error writing right hand packet: {e.Message}");
                        try { driver.EndSend(rightWriter); } catch { }
                    }
                }
                else
                {
                    if (m_EnableDebugLogging && Time.frameCount % 120 == 0)
                    {
                        Debug.LogWarning("[HandJointDataSync] Failed to begin send for right hand - connection may not be ready");
                    }
                }
            }

            if (m_EnableDebugLogging && Time.frameCount % 120 == 0) // Log every 2 seconds
            {
                string role = m_IsTeacher ? "Teacher" : "Student";
                Debug.Log($"[HandJointDataSync] {role} sent hand data - Left: {leftSent}, Right: {rightSent}");
            }
        }

        /// <summary>
        /// Read hand data from network - handles separate packets for each hand
        /// </summary>
        public void ReadHandData(Unity.Collections.DataStreamReader stream)
        {
            if (!m_SystemInitialized)
            {
                if (m_EnableDebugLogging && Time.frameCount % 120 == 0) // Log every 2 seconds
                    Debug.LogWarning("[HandJointDataSync] Cannot read data - system not initialized");
                return;
            }

            try
            {
                var reader = stream;
                var receivedPacket = HandDataSerializer.ReadHandPacket(ref reader);
                
                // If this is the first packet or we don't have previous data, initialize
                if (!m_HasReceivedData)
                {
                    m_LastReceivedPacket = receivedPacket;
                    m_HasReceivedData = true;
                }
                else
                {
                    // Merge data from separate packets
                    if (receivedPacket.hasLeftHand)
                    {
                        m_LastReceivedPacket.SetLeftHand(receivedPacket.leftHand);
                    }
                    if (receivedPacket.hasRightHand)
                    {
                        m_LastReceivedPacket.SetRightHand(receivedPacket.rightHand);
                    }
                    // Update timestamp to most recent
                    m_LastReceivedPacket.timestamp = receivedPacket.timestamp;
                }

                if (m_EnableDebugLogging && Time.frameCount % 120 == 0) // Log every 2 seconds
                {
                    string role = m_IsTeacher ? "Teacher" : "Student";
                    string handInfo = receivedPacket.hasLeftHand && receivedPacket.hasRightHand ? "Both" :
                                     receivedPacket.hasLeftHand ? "Left" :
                                     receivedPacket.hasRightHand ? "Right" : "None";
                    Debug.Log($"[HandJointDataSync] {role} received {handInfo} hand data");
                }
            }
            catch (System.Exception e)
            {
                if (m_EnableDebugLogging)
                    Debug.LogError($"[HandJointDataSync] Error reading hand data: {e.Message}");
            }
        }

        void Update()
        {
            if (!m_SystemInitialized)
                return;

            // Update blend factor from slider
            if (m_BlendFactorSlider != null)
            {
                float blendFactor = m_BlendFactorSlider.value;
                if (m_LeftHandBlender != null)
                    m_LeftHandBlender.blendFactor = blendFactor;
                if (m_RightHandBlender != null)
                    m_RightHandBlender.blendFactor = blendFactor;
            }

            // Apply received data to foreign hands (for both teachers and students)
            if (m_HasReceivedData)
            {
                if (m_LastReceivedPacket.hasLeftHand)
                {
                    ApplyHandData(m_LastReceivedPacket.leftHand, m_ForeignLeftJoints);
                }

                if (m_LastReceivedPacket.hasRightHand)
                {
                    ApplyHandData(m_LastReceivedPacket.rightHand, m_ForeignRightJoints);
                }
            }
        }

        /// <summary>
        /// Check if system is ready for data transmission
        /// </summary>
        public bool IsSystemReady()
        {
            return m_SystemInitialized;
        }

        /// <summary>
        /// Get debug information about the system
        /// </summary>
        public string GetDebugInfo()
        {
            return $"Initialized: {m_SystemInitialized}, " +
                   $"IsTeacher: {m_IsTeacher}, " +
                   $"LocalLeft: {m_LocalLeftJoints.Count} joints, " +
                   $"LocalRight: {m_LocalRightJoints.Count} joints, " +
                   $"ForeignLeft: {m_ForeignLeftJoints.Count} joints, " +
                   $"ForeignRight: {m_ForeignRightJoints.Count} joints, " +
                   $"HasReceivedData: {m_HasReceivedData}";
        }

        /// <summary>
        /// Get hand object references for external components (like RoleSelector)
        /// </summary>
        public (GameObject local, GameObject foreign, GameObject blended) GetLeftHandObjects()
        {
            return (m_LocalLeftHandObject, m_ForeignLeftHandObject, m_BlendedLeftHandObject);
        }

        /// <summary>
        /// Get hand object references for external components (like RoleSelector)
        /// </summary>
        public (GameObject local, GameObject foreign, GameObject blended) GetRightHandObjects()
        {
            return (m_LocalRightHandObject, m_ForeignRightHandObject, m_BlendedRightHandObject);
        }

        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Log System Status")]
        private void LogSystemStatusEditor()
        {
            Debug.Log($"[HandJointDataSync] {GetDebugInfo()}");
        }

        [ContextMenu("Test Data Extraction")]
        private void TestDataExtractionEditor()
        {
            if (!m_SystemInitialized)
            {
                Debug.LogWarning("[HandJointDataSync] System not initialized");
                return;
            }

            var leftData = ExtractHandData(m_LocalLeftJoints, Handedness.Left);
            var rightData = ExtractHandData(m_LocalRightJoints, Handedness.Right);

            Debug.Log($"[HandJointDataSync] Left hand: {leftData.joints.Length} joints, tracked: {leftData.isTracked}");
            Debug.Log($"[HandJointDataSync] Right hand: {rightData.joints.Length} joints, tracked: {rightData.isTracked}");
        }
#endif
        #endregion
        
        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Test Auto-Find Hand Objects")]
        private void TestAutoFindHandObjects()
        {
            m_SystemInitialized = false;
            bool enabledLogging = m_EnableDebugLogging;
            m_EnableDebugLogging = true; // Force enable logging for this test
            
            Debug.Log("[HandJointDataSync] === TESTING AUTO-FIND ===");
            
            if (FindHandObjects())
            {
                Debug.Log("[HandJointDataSync] Auto-find SUCCESS!");
            }
            else
            {
                Debug.Log("[HandJointDataSync] Auto-find FAILED - trying fallback name search");
                if (TryFindHandObjectsByName())
                {
                    Debug.Log("[HandJointDataSync] Fallback name search SUCCESS!");
                    InitializeWithFoundObjects();
                }
                else
                {
                    Debug.Log("[HandJointDataSync] All search methods FAILED");
                }
            }
            
            m_EnableDebugLogging = enabledLogging; // Restore original setting
        }
        
        [ContextMenu("Debug Current State")]
        private void DebugCurrentState()
        {
            Debug.Log("[HandJointDataSync] === CURRENT STATE ===");
            Debug.Log($"  System Initialized: {m_SystemInitialized}");
            Debug.Log($"  Auto Find Enabled: {m_AutoFindHandObjects}");
            Debug.Log($"  Hand Joint Blender: {(m_HandJointBlender != null ? m_HandJointBlender.gameObject.name : "NULL")}");
            Debug.Log($"  Local Left: {(m_LocalLeftHandObject != null ? m_LocalLeftHandObject.name : "NULL")}");
            Debug.Log($"  Local Right: {(m_LocalRightHandObject != null ? m_LocalRightHandObject.name : "NULL")}");
            Debug.Log($"  Foreign Left: {(m_ForeignLeftHandObject != null ? m_ForeignLeftHandObject.name : "NULL")}");
            Debug.Log($"  Foreign Right: {(m_ForeignRightHandObject != null ? m_ForeignRightHandObject.name : "NULL")}");
            Debug.Log($"  Teacher Mode: {m_IsTeacher}");
        }
        
        [ContextMenu("List All Hand Objects in Scene")]
        private void ListAllHandObjects()
        {
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            List<string> handObjects = new List<string>();
            
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.ToLower().Contains("hand") || 
                    obj.name.ToLower().Contains("arm") ||
                    obj.name.ToLower().Contains("foreign") ||
                    obj.name.ToLower().Contains("blend") ||
                    obj.name.ToLower().Contains("local") ||
                    obj.name.ToLower().Contains("right") ||
                    obj.name.ToLower().Contains("left"))
                {
                    var skeletonDriver = obj.GetComponent<XRHandSkeletonDriver>();
                    string driverInfo = skeletonDriver != null ? " [HAS XRHandSkeletonDriver]" : "";
                    handObjects.Add($"'{obj.name}' (Parent: {(obj.transform.parent != null ? obj.transform.parent.name : "None")}){driverInfo}");
                }
            }
            
            Debug.Log($"[HandJointDataSync] Found {handObjects.Count} potential hand objects:");
            foreach (string handObj in handObjects)
            {
                Debug.Log($"  - {handObj}");
            }
        }
#endif
        #endregion
        
        void OnDestroy()
        {
            // Stop the hand object search coroutine if running
            if (m_HandObjectSearchCoroutine != null)
            {
                StopCoroutine(m_HandObjectSearchCoroutine);
                m_HandObjectSearchCoroutine = null;
            }
        }
    }
}
