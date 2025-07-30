using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.UI;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Runtime version of HandJointBlender that works with dynamically found hand objects
    /// This version automatically finds skeleton drivers and joint transforms at runtime
    /// 
    /// BLENDING MODES:
    /// - Rotation-Only Blending (default): Blends wrist position/rotation for hand placement, 
    ///   then only rotations for finger joints. This preserves hand structure and prevents deformation.
    ///   Can cause hand deformation when hands are in different orientations.
    /// </summary>
    public class RuntimeHandJointBlender : MonoBehaviour
    {
        [Header("Height Adjustment")]
        [SerializeField]
        [Tooltip("Slider to control foreign hand height offset")]
        private Slider m_HeightAdjustmentSlider;

        [SerializeField]
        [Tooltip("Height adjustment range in meters")]
        private float m_HeightAdjustmentRange = 0.10f;

        [Header("Blending Settings")]
        [SerializeField]
        [Tooltip("Blend factor between local (0) and foreign (1) hands")]
        [Range(0f, 1f)]
        private float m_BlendFactor = 0.5f;

        [SerializeField]
        [Tooltip("Whether to freeze the foreign hand at its initial position")]
        private bool m_FreezeForeignHand = true;

        [SerializeField]
        [Tooltip("Whether to enable joint-level blending")]
        private bool m_EnableJointBlending = true;

        [SerializeField]
        [Tooltip("Use rotation-only blending to preserve hand structure (recommended). When false, uses position+rotation blending which can cause deformation.")]
        private bool m_UseRotationOnlyBlending = true;

        [SerializeField]
        [Tooltip("Delay before initializing foreign hand poses (seconds)")]
        private float m_InitializationDelay = 2f;

        [Header("Debug")]
        [SerializeField]
        [Tooltip("Enable debug visualization")]
        private bool m_EnableDebugVisualization = false;

        [SerializeField]
        [Tooltip("Enable debug logging")]
        private bool m_EnableDebugLogging = true;

        // Hand object references
        private GameObject m_LocalHandObject;
        private GameObject m_ForeignHandObject;
        private GameObject m_BlendedHandObject;

        // Skeleton drivers
        private XRHandSkeletonDriver m_LocalHandSkeletonDriver;
        private XRHandSkeletonDriver m_ForeignHandSkeletonDriver;
        private XRHandSkeletonDriver m_BlendedHandSkeletonDriver;

        // Storage for foreign hand joint poses
        private Dictionary<XRHandJointID, Pose> m_ForeignHandInitialPoses = new Dictionary<XRHandJointID, Pose>();
        private bool m_ForeignHandInitialized = false;

        // Joint transform mappings
        private Dictionary<XRHandJointID, Transform> m_LocalJointTransforms = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_ForeignJointTransforms = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_BlendedJointTransforms = new Dictionary<XRHandJointID, Transform>();

        // Storage for original foreign hand joint poses (before height adjustment)
        private Dictionary<XRHandJointID, Vector3> m_ForeignHandOriginalPositions = new Dictionary<XRHandJointID, Vector3>();

        // System state
        private bool m_SystemInitialized = false;
        private Coroutine m_InitializationCoroutine;

        /// <summary>
        /// Blend factor property
        /// </summary>
        public float blendFactor
        {
            get => m_BlendFactor;
            set => m_BlendFactor = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Whether joint blending is enabled
        /// </summary>
        public bool enableJointBlending
        {
            get => m_EnableJointBlending;
            set => m_EnableJointBlending = value;
        }

        /// <summary>
        /// Whether to use rotation-only blending to preserve hand structure
        /// </summary>
        public bool useRotationOnlyBlending
        {
            get => m_UseRotationOnlyBlending;
            set => m_UseRotationOnlyBlending = value;
        }

        /// <summary>
        /// Set hand objects and initialize the system
        /// </summary>
        public void SetHandObjects(GameObject localHand, GameObject foreignHand, GameObject blendedHand)
        {
            m_LocalHandObject = localHand;
            m_ForeignHandObject = foreignHand;
            m_BlendedHandObject = blendedHand;

            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandJointBlender] Hand objects set, initializing system...");

            // Stop any existing initialization coroutine
            if (m_InitializationCoroutine != null)
            {
                StopCoroutine(m_InitializationCoroutine);
            }

            // Start initialization process
            m_InitializationCoroutine = StartCoroutine(InitializeSystem());
        }
        
        /// <summary>
        /// Get current hand objects for external systems like HandJointDataSync
        /// </summary>
        public (GameObject local, GameObject foreign, GameObject blended) GetCurrentHandObjects()
        {
            return (m_LocalHandObject, m_ForeignHandObject, m_BlendedHandObject);
        }

        /// <summary>
        /// Initialize the blending system
        /// </summary>
        private IEnumerator InitializeSystem()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Starting system initialization...");

            // Initialize height adjustment slider
            if (m_HeightAdjustmentSlider != null)
            {
                m_HeightAdjustmentSlider.minValue = -m_HeightAdjustmentRange;
                m_HeightAdjustmentSlider.maxValue = m_HeightAdjustmentRange;
                m_HeightAdjustmentSlider.value = 0f;
                
                // Add listener to make height adjustment more responsive
                m_HeightAdjustmentSlider.onValueChanged.AddListener(OnHeightAdjustmentChanged);
            }

            // Wait for hand objects to be fully set up
            yield return new WaitForSeconds(0.5f);

            // Find skeleton drivers
            yield return StartCoroutine(FindSkeletonDrivers());

            // Initialize joint mappings
            yield return StartCoroutine(InitializeJointMappings());

            // Wait for the initialization delay
            yield return new WaitForSeconds(m_InitializationDelay);

            // Initialize foreign hand poses
            yield return StartCoroutine(InitializeForeignHandPoses());

            m_SystemInitialized = true;
            
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] System initialization complete!");
        }

        /// <summary>
        /// Find skeleton drivers in the hand objects
        /// </summary>
        private IEnumerator FindSkeletonDrivers()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Finding skeleton drivers...");

            // Find or add skeleton drivers
            if (m_LocalHandObject != null)
            {
                m_LocalHandSkeletonDriver = m_LocalHandObject.GetComponent<XRHandSkeletonDriver>();
                if (m_LocalHandSkeletonDriver == null)
                {
                    if (m_EnableDebugLogging)
                        Debug.LogWarning("[RuntimeHandJointBlender] Local hand skeleton driver not found!");
                }
            }

            if (m_ForeignHandObject != null)
            {
                m_ForeignHandSkeletonDriver = m_ForeignHandObject.GetComponent<XRHandSkeletonDriver>();
                if (m_ForeignHandSkeletonDriver == null)
                {
                    if (m_EnableDebugLogging)
                        Debug.LogWarning("[RuntimeHandJointBlender] Foreign hand skeleton driver not found!");
                }
            }

            if (m_BlendedHandObject != null)
            {
                m_BlendedHandSkeletonDriver = m_BlendedHandObject.GetComponent<XRHandSkeletonDriver>();
                if (m_BlendedHandSkeletonDriver == null)
                {
                    if (m_EnableDebugLogging)
                        Debug.LogWarning("[RuntimeHandJointBlender] Blended hand skeleton driver not found!");
                }
            }

            yield return null;
        }

        /// <summary>
        /// Initialize joint transform mappings
        /// </summary>
        private IEnumerator InitializeJointMappings()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Initializing joint mappings...");

            // Initialize mappings for each hand
            yield return StartCoroutine(InitializeSkeletonDriverMapping(m_LocalHandSkeletonDriver, m_LocalJointTransforms, "Local"));
            yield return StartCoroutine(InitializeSkeletonDriverMapping(m_ForeignHandSkeletonDriver, m_ForeignJointTransforms, "Foreign"));
            yield return StartCoroutine(InitializeSkeletonDriverMapping(m_BlendedHandSkeletonDriver, m_BlendedJointTransforms, "Blended"));

            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandJointBlender] Joint mappings initialized: Local={m_LocalJointTransforms.Count}, Foreign={m_ForeignJointTransforms.Count}, Blended={m_BlendedJointTransforms.Count}");
        }

        /// <summary>
        /// Initialize joint transform mappings for a specific skeleton driver
        /// </summary>
        private IEnumerator InitializeSkeletonDriverMapping(XRHandSkeletonDriver skeletonDriver, Dictionary<XRHandJointID, Transform> jointTransforms, string handType)
        {
            if (skeletonDriver == null)
            {
                if (m_EnableDebugLogging)
                    Debug.LogWarning($"[RuntimeHandJointBlender] {handType} skeleton driver is null, skipping mapping");
                yield break;
            }

            jointTransforms.Clear();

            // Wait for skeleton driver to be initialized
            int attempts = 0;
            while (skeletonDriver.jointTransformReferences == null && attempts < 10)
            {
                yield return new WaitForSeconds(0.1f);
                attempts++;
            }

            var jointReferences = skeletonDriver.jointTransformReferences;
            if (jointReferences != null)
            {
                foreach (var jointRef in jointReferences)
                {
                    if (jointRef.jointTransform != null)
                    {
                        jointTransforms[jointRef.xrHandJointID] = jointRef.jointTransform;
                    }
                }
            }
            else
            {
                if (m_EnableDebugLogging)
                    Debug.LogWarning($"[RuntimeHandJointBlender] {handType} skeleton driver has no joint references");
            }
        }

        /// <summary>
        /// Initialize foreign hand poses by capturing current positions
        /// </summary>
        private IEnumerator InitializeForeignHandPoses()
        {
            if (m_ForeignJointTransforms.Count == 0)
            {
                if (m_EnableDebugLogging)
                    Debug.LogWarning("[RuntimeHandJointBlender] No foreign joint transforms found, cannot initialize poses");
                yield break;
            }

            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Initializing foreign hand poses...");

            m_ForeignHandInitialPoses.Clear();
            m_ForeignHandOriginalPositions.Clear();

            // Capture initial poses and original positions for height adjustment
            foreach (var kvp in m_ForeignJointTransforms)
            {
                var jointID = kvp.Key;
                var transform = kvp.Value;

                if (transform != null)
                {
                    m_ForeignHandInitialPoses[jointID] = new Pose(transform.position, transform.rotation);
                    m_ForeignHandOriginalPositions[jointID] = transform.position;
                }
            }

            m_ForeignHandInitialized = true;
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandJointBlender] Initialized {m_ForeignHandInitialPoses.Count} foreign hand joint poses");
        }

        /// <summary>
        /// Called when height adjustment slider value changes
        /// </summary>
        private void OnHeightAdjustmentChanged(float value)
        {
            if (m_SystemInitialized && m_ForeignHandInitialized)
            {
                ApplyHeightAdjustment();
            }
        }

        /// <summary>
        /// Apply height adjustment to foreign hand transforms
        /// </summary>
        private void ApplyHeightAdjustment()
        {
            if (m_HeightAdjustmentSlider == null || m_ForeignJointTransforms.Count == 0 || m_ForeignHandOriginalPositions.Count == 0)
                return;

            float heightAdjustment = m_HeightAdjustmentSlider.value;

            foreach (var kvp in m_ForeignJointTransforms)
            {
                var jointID = kvp.Key;
                var transform = kvp.Value;

                if (transform != null && m_ForeignHandOriginalPositions.TryGetValue(jointID, out Vector3 originalPosition))
                {
                    // Apply height adjustment as a vertical offset
                    Vector3 adjustedPosition = originalPosition + new Vector3(0, heightAdjustment, 0);
                    transform.position = adjustedPosition;
                    
                    // Update the original position for this frame so subsequent calls work correctly
                    if (Mathf.Abs(heightAdjustment) < 0.001f) // Only update if slider is near zero
                    {
                        m_ForeignHandOriginalPositions[jointID] = originalPosition;
                    }
                }
            }
        }

        void Update()
        {
            if (!m_SystemInitialized || !m_EnableJointBlending)
                return;

            // Perform joint blending (height adjustment is now handled by slider callback)
            if (m_ForeignHandInitialized)
            {
                BlendJointTransforms();
            }
        }

        void OnDestroy()
        {
            // Clean up slider listener
            if (m_HeightAdjustmentSlider != null)
            {
                m_HeightAdjustmentSlider.onValueChanged.RemoveListener(OnHeightAdjustmentChanged);
            }
        }

        /// <summary>
        /// Blend joint transforms between local and foreign hands
        /// </summary>
        private void BlendJointTransforms()
        {
            // Remove freeze functionality - just blend transforms for the blended hand
            BlendTransformsForBlendedHand();
        }

        /// <summary>
        /// Blend transforms for the blended hand
        /// </summary>
        private void BlendTransformsForBlendedHand()
        {
            if (m_UseRotationOnlyBlending)
            {
                // New approach: Blend wrist position/rotation, then only rotations for other joints
                // This preserves hand structure and prevents deformation
                BlendWristTransform();
                BlendJointRotations();
            }
        }

        /// <summary>
        /// Blend the wrist transform which controls overall hand position and orientation
        /// Uses more stable blending to prevent hand jitter
        /// </summary>
        private void BlendWristTransform()
        {
            var wristID = XRHandJointID.Wrist;
            
            if (!m_BlendedJointTransforms.TryGetValue(wristID, out Transform blendedWrist) || blendedWrist == null)
                return;

            // Get local wrist transform
            Vector3 localPosition = Vector3.zero;
            Quaternion localRotation = Quaternion.identity;
            bool hasLocalWrist = false;

            if (m_LocalJointTransforms.TryGetValue(wristID, out Transform localWrist) && localWrist != null)
            {
                localPosition = localWrist.position;
                localRotation = localWrist.rotation;
                hasLocalWrist = true;
            }

            // Get foreign wrist CURRENT transform (not initial pose)
            Vector3 foreignPosition = Vector3.zero;
            Quaternion foreignRotation = Quaternion.identity;
            bool hasForeignWrist = false;

            if (m_ForeignJointTransforms.TryGetValue(wristID, out Transform foreignWrist) && foreignWrist != null)
            {
                foreignPosition = foreignWrist.position;
                foreignRotation = foreignWrist.rotation;
                hasForeignWrist = true;
            }

            // Blend wrist position and rotation (this controls overall hand placement)
            if (hasLocalWrist && hasForeignWrist)
            {
                // Use smooth interpolation for position and slerp for rotation
                Vector3 blendedPosition = Vector3.Lerp(localPosition, foreignPosition, m_BlendFactor);
                Quaternion blendedRotation = Quaternion.Slerp(localRotation, foreignRotation, m_BlendFactor);

                blendedWrist.position = blendedPosition;
                blendedWrist.rotation = blendedRotation;
            }
            else if (hasLocalWrist)
            {
                blendedWrist.position = localPosition;
                blendedWrist.rotation = localRotation;
            }
            else if (hasForeignWrist)
            {
                blendedWrist.position = foreignPosition;
                blendedWrist.rotation = foreignRotation;
            }
        }

        /// <summary>
        /// Blend rotations for all non-wrist joints to preserve hand structure
        /// Uses local rotations to prevent unnatural finger poses
        /// </summary>
        private void BlendJointRotations()
        {
            foreach (var kvp in m_BlendedJointTransforms)
            {
                var jointID = kvp.Key;
                var blendedTransform = kvp.Value;

                // Skip wrist - already handled separately
                if (jointID == XRHandJointID.Wrist || blendedTransform == null)
                    continue;

                // Get local joint rotations (relative to parent)
                Quaternion localRotation = Quaternion.identity;
                bool hasLocalTransform = false;

                if (m_LocalJointTransforms.TryGetValue(jointID, out Transform localTransform) && localTransform != null)
                {
                    // Use local rotation relative to parent for better finger pose preservation
                    localRotation = localTransform.localRotation;
                    hasLocalTransform = true;
                }

                // Get foreign joint local rotation (relative to parent)
                Quaternion foreignRotation = Quaternion.identity;
                bool hasForeignTransform = false;

                if (m_ForeignJointTransforms.TryGetValue(jointID, out Transform foreignTransform) && foreignTransform != null)
                {
                    // Use local rotation relative to parent for better finger pose preservation
                    foreignRotation = foreignTransform.localRotation;
                    hasForeignTransform = true;
                }

                // Blend LOCAL rotations to preserve natural finger poses
                if (hasLocalTransform && hasForeignTransform)
                {
                    // Use Slerp for smooth rotation blending
                    Quaternion blendedRotation = Quaternion.Slerp(localRotation, foreignRotation, m_BlendFactor);
                    blendedTransform.localRotation = blendedRotation;
                }
                else if (hasLocalTransform)
                {
                    blendedTransform.localRotation = localRotation;
                }
                else if (hasForeignTransform)
                {
                    blendedTransform.localRotation = foreignRotation;
                }
            }
        }


        /// <summary>
        /// Reset height adjustment to zero
        /// </summary>
        public void ResetHeightAdjustment()
        {
            if (m_HeightAdjustmentSlider != null)
            {
                m_HeightAdjustmentSlider.value = 0f;
            }
        }

        /// <summary>
        /// Reset foreign hand initialization
        /// </summary>
        public void ResetForeignHandInitialization()
        {
            m_ForeignHandInitialized = false;
            m_ForeignHandInitialPoses.Clear();
            
            if (m_SystemInitialized)
            {
                StartCoroutine(InitializeForeignHandPoses());
            }
            
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Reset foreign hand initialization");
        }

        /// <summary>
        /// Check if system is initialized
        /// </summary>
        public bool IsSystemInitialized()
        {
            return m_SystemInitialized;
        }

        /// <summary>
        /// Get the number of initialized foreign hand joints
        /// </summary>
        public int GetForeignJointCount()
        {
            return m_ForeignHandInitialPoses.Count;
        }

        /// <summary>
        /// Check if a specific joint is being blended
        /// </summary>
        public bool IsJointBlended(XRHandJointID jointID)
        {
            return m_BlendedJointTransforms.ContainsKey(jointID) && 
                   m_LocalJointTransforms.ContainsKey(jointID) && 
                   m_ForeignJointTransforms.ContainsKey(jointID);
        }

        /// <summary>
        /// Get joint mapping counts for debugging
        /// </summary>
        public (int local, int foreign, int blended) GetJointMappingCounts()
        {
            return (m_LocalJointTransforms.Count, m_ForeignJointTransforms.Count, m_BlendedJointTransforms.Count);
        }

        /// <summary>
        /// Set foreign hand data from network (for use with HandJointDataSync)
        /// </summary>
        public void SetForeignHandData(Dictionary<XRHandJointID, (Vector3 position, Quaternion rotation)> jointData)
        {
            if (!m_SystemInitialized || jointData == null)
                return;

            // Apply the received joint data to foreign hand transforms and store original positions
            foreach (var kvp in jointData)
            {
                var jointID = kvp.Key;
                var (position, rotation) = kvp.Value;

                if (m_ForeignJointTransforms.TryGetValue(jointID, out Transform foreignTransform) && foreignTransform != null)
                {
                    // Store original position BEFORE applying height adjustment
                    m_ForeignHandOriginalPositions[jointID] = position;
                    
                    // Set the transform data
                    foreignTransform.position = position;
                    foreignTransform.rotation = rotation;
                }
            }

            // Apply height adjustment after setting data
            ApplyHeightAdjustment();

            // Update initial poses if not yet initialized
            if (!m_ForeignHandInitialized)
            {
                m_ForeignHandInitialPoses.Clear();
                foreach (var kvp in jointData)
                {
                    var jointID = kvp.Key;
                    var (position, rotation) = kvp.Value;
                    m_ForeignHandInitialPoses[jointID] = new Pose(position, rotation);
                }
                m_ForeignHandInitialized = true;

                if (m_EnableDebugLogging)
                    Debug.Log($"[RuntimeHandJointBlender] Initialized foreign hand from network data with {m_ForeignHandInitialPoses.Count} joints");
            }
        }

        /// <summary>
        /// Get current local hand joint data (for network transmission)
        /// </summary>
        public Dictionary<XRHandJointID, (Vector3 position, Quaternion rotation)> GetLocalHandJointData()
        {
            var jointData = new Dictionary<XRHandJointID, (Vector3 position, Quaternion rotation)>();

            if (!m_SystemInitialized)
                return jointData;

            foreach (var kvp in m_LocalJointTransforms)
            {
                var jointID = kvp.Key;
                var transform = kvp.Value;

                if (transform != null)
                {
                    jointData[jointID] = (transform.position, transform.rotation);
                }
            }

            return jointData;
        }

        #region Debug Visualization
        void OnDrawGizmos()
        {
            if (!m_EnableDebugVisualization || !m_ForeignHandInitialized)
                return;

            // Draw foreign hand initial poses
            Gizmos.color = Color.red;
            foreach (var pose in m_ForeignHandInitialPoses.Values)
            {
                Gizmos.DrawWireSphere(pose.position, 0.01f);
            }

            // Draw local hand positions
            Gizmos.color = Color.green;
            foreach (var transform in m_LocalJointTransforms.Values)
            {
                if (transform != null)
                    Gizmos.DrawWireSphere(transform.position, 0.01f);
            }

            // Draw blended hand positions
            Gizmos.color = Color.blue;
            foreach (var transform in m_BlendedJointTransforms.Values)
            {
                if (transform != null)
                    Gizmos.DrawWireSphere(transform.position, 0.01f);
            }
        }
        #endregion

        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Reset Height Adjustment")]
        private void ResetHeightAdjustmentEditor()
        {
            ResetHeightAdjustment();
        }

        [ContextMenu("Reset Foreign Hand")]
        private void ResetForeignHandEditor()
        {
            ResetForeignHandInitialization();
        }

        [ContextMenu("Reinitialize System")]
        private void ReinitializeSystemEditor()
        {
            if (m_LocalHandObject != null && m_ForeignHandObject != null && m_BlendedHandObject != null)
            {
                SetHandObjects(m_LocalHandObject, m_ForeignHandObject, m_BlendedHandObject);
            }
        }

        [ContextMenu("Log System Status")]
        private void LogSystemStatusEditor()
        {
            var counts = GetJointMappingCounts();
            Debug.Log($"[RuntimeHandJointBlender] System Status:");
            Debug.Log($"  Initialized: {m_SystemInitialized}");
            Debug.Log($"  Foreign initialized: {m_ForeignHandInitialized}");
            Debug.Log($"  Local joints: {counts.local}");
            Debug.Log($"  Foreign joints: {counts.foreign}");
            Debug.Log($"  Blended joints: {counts.blended}");
            Debug.Log($"  Foreign poses: {GetForeignJointCount()}");
            Debug.Log($"  Freeze Foreign Hand: {m_FreezeForeignHand}");
            Debug.Log($"  Blend Factor: {m_BlendFactor}");
            Debug.Log($"  Use Rotation-Only Blending: {m_UseRotationOnlyBlending}");
        }

        [ContextMenu("Test Blending")]
        private void TestBlendingEditor()
        {
            if (!m_SystemInitialized)
            {
                Debug.LogWarning("[RuntimeHandJointBlender] System not initialized, cannot test blending");
                return;
            }

            Debug.Log($"[RuntimeHandJointBlender] Testing blending with {(m_UseRotationOnlyBlending ? "rotation-only" : "position+rotation")} mode");

            // Test with a specific joint (wrist)
            var wristID = XRHandJointID.Wrist;
            
            bool hasLocal = m_LocalJointTransforms.TryGetValue(wristID, out Transform localTransform);
            bool hasForeign = m_ForeignJointTransforms.TryGetValue(wristID, out Transform foreignTransform);
            bool hasBlended = m_BlendedJointTransforms.TryGetValue(wristID, out Transform blendedTransform);

            Debug.Log($"[RuntimeHandJointBlender] Wrist Joint Test:");
            Debug.Log($"  Local: {(hasLocal ? $"Position: {localTransform.position}, Rotation: {localTransform.rotation.eulerAngles}" : "NOT FOUND")}");
            Debug.Log($"  Foreign: {(hasForeign ? $"Position: {foreignTransform.position}, Rotation: {foreignTransform.rotation.eulerAngles}" : "NOT FOUND")}");
            Debug.Log($"  Blended: {(hasBlended ? $"Position: {blendedTransform.position}, Rotation: {blendedTransform.rotation.eulerAngles}" : "NOT FOUND")}");
            
            if (hasLocal && hasForeign && hasBlended)
            {
                var expectedBlendedPos = Vector3.Lerp(localTransform.position, foreignTransform.position, m_BlendFactor);
                var expectedBlendedRot = Quaternion.Lerp(localTransform.rotation, foreignTransform.rotation, m_BlendFactor);
                Debug.Log($"  Expected Blended Position: {expectedBlendedPos}");
                Debug.Log($"  Expected Blended Rotation: {expectedBlendedRot.eulerAngles}");
                Debug.Log($"  Position Difference: {Vector3.Distance(expectedBlendedPos, blendedTransform.position)}");
                Debug.Log($"  Rotation Difference: {Quaternion.Angle(expectedBlendedRot, blendedTransform.rotation)} degrees");
            }
        }

        [ContextMenu("Toggle Blending Mode")]
        private void ToggleBlendingModeEditor()
        {
            m_UseRotationOnlyBlending = !m_UseRotationOnlyBlending;
            Debug.Log($"[RuntimeHandJointBlender] Switched to {(m_UseRotationOnlyBlending ? "rotation-only" : "position+rotation")} blending mode");
        }
#endif
        #endregion
    }
}
