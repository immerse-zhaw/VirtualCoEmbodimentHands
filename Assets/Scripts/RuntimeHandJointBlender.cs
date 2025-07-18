using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Runtime version of HandJointBlender that works with dynamically found hand objects
    /// This version automatically finds skeleton drivers and joint transforms at runtime
    /// </summary>
    public class RuntimeHandJointBlender : MonoBehaviour
    {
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
        /// Initialize the blending system
        /// </summary>
        private IEnumerator InitializeSystem()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandJointBlender] Starting system initialization...");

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

            // Capture initial poses
            foreach (var kvp in m_ForeignJointTransforms)
            {
                var jointID = kvp.Key;
                var transform = kvp.Value;

                if (transform != null)
                {
                    m_ForeignHandInitialPoses[jointID] = new Pose(transform.position, transform.rotation);
                }
            }

            m_ForeignHandInitialized = true;
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandJointBlender] Initialized {m_ForeignHandInitialPoses.Count} foreign hand joint poses");
        }

        void Update()
        {
            if (!m_SystemInitialized || !m_EnableJointBlending)
                return;

            // Perform joint blending
            if (m_ForeignHandInitialized)
            {
                BlendJointTransforms();
            }
        }

        /// <summary>
        /// Blend joint transforms between local and foreign hands
        /// </summary>
        private void BlendJointTransforms()
        {
            // Freeze foreign hand if enabled (this will lock it to initial position)
            if (m_FreezeForeignHand)
            {
                FreezeForeignHandTransforms();
            }

            // Blend transforms for the blended hand (using current foreign positions)
            BlendTransformsForBlendedHand();
        }

        /// <summary>
        /// Freeze foreign hand transforms at their initial positions
        /// </summary>
        private void FreezeForeignHandTransforms()
        {
            // Only freeze if we have initial poses captured
            if (m_ForeignHandInitialPoses.Count == 0)
                return;

            foreach (var kvp in m_ForeignHandInitialPoses)
            {
                var jointID = kvp.Key;
                var initialPose = kvp.Value;

                if (m_ForeignJointTransforms.TryGetValue(jointID, out Transform foreignTransform) && foreignTransform != null)
                {
                    foreignTransform.position = initialPose.position;
                    foreignTransform.rotation = initialPose.rotation;
                }
            }
        }

        /// <summary>
        /// Blend transforms for the blended hand
        /// </summary>
        private void BlendTransformsForBlendedHand()
        {
            foreach (var kvp in m_BlendedJointTransforms)
            {
                var jointID = kvp.Key;
                var blendedTransform = kvp.Value;

                if (blendedTransform == null)
                    continue;

                // Get local hand transform
                Vector3 localPosition = Vector3.zero;
                Quaternion localRotation = Quaternion.identity;
                bool hasLocalTransform = false;

                if (m_LocalJointTransforms.TryGetValue(jointID, out Transform localTransform) && localTransform != null)
                {
                    localPosition = localTransform.position;
                    localRotation = localTransform.rotation;
                    hasLocalTransform = true;
                }

                // Get foreign hand CURRENT transform (not initial pose)
                Vector3 foreignPosition = Vector3.zero;
                Quaternion foreignRotation = Quaternion.identity;
                bool hasForeignTransform = false;

                if (m_ForeignJointTransforms.TryGetValue(jointID, out Transform foreignTransform) && foreignTransform != null)
                {
                    foreignPosition = foreignTransform.position;
                    foreignRotation = foreignTransform.rotation;
                    hasForeignTransform = true;
                }

                // Blend positions and rotations using CURRENT foreign transform
                if (hasLocalTransform && hasForeignTransform)
                {
                    Vector3 blendedPosition = Vector3.Lerp(localPosition, foreignPosition, m_BlendFactor);
                    Quaternion blendedRotation = Quaternion.Lerp(localRotation, foreignRotation, m_BlendFactor);

                    blendedTransform.position = blendedPosition;
                    blendedTransform.rotation = blendedRotation;
                }
                else if (hasLocalTransform)
                {
                    // Fall back to local transform if foreign is not available
                    blendedTransform.position = localPosition;
                    blendedTransform.rotation = localRotation;
                }
                else if (hasForeignTransform)
                {
                    // Fall back to foreign transform if local is not available
                    blendedTransform.position = foreignPosition;
                    blendedTransform.rotation = foreignRotation;
                }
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
        }

        [ContextMenu("Test Blending")]
        private void TestBlendingEditor()
        {
            if (!m_SystemInitialized)
            {
                Debug.LogWarning("[RuntimeHandJointBlender] System not initialized, cannot test blending");
                return;
            }

            // Test with a specific joint (wrist)
            var wristID = XRHandJointID.Wrist;
            
            bool hasLocal = m_LocalJointTransforms.TryGetValue(wristID, out Transform localTransform);
            bool hasForeign = m_ForeignJointTransforms.TryGetValue(wristID, out Transform foreignTransform);
            bool hasBlended = m_BlendedJointTransforms.TryGetValue(wristID, out Transform blendedTransform);

            Debug.Log($"[RuntimeHandJointBlender] Wrist Joint Test:");
            Debug.Log($"  Local: {(hasLocal ? $"Position: {localTransform.position}" : "NOT FOUND")}");
            Debug.Log($"  Foreign: {(hasForeign ? $"Position: {foreignTransform.position}" : "NOT FOUND")}");
            Debug.Log($"  Blended: {(hasBlended ? $"Position: {blendedTransform.position}" : "NOT FOUND")}");
            
            if (hasLocal && hasForeign && hasBlended)
            {
                var expectedBlended = Vector3.Lerp(localTransform.position, foreignTransform.position, m_BlendFactor);
                Debug.Log($"  Expected Blended: {expectedBlended}");
                Debug.Log($"  Current Blended: {blendedTransform.position}");
                Debug.Log($"  Difference: {Vector3.Distance(expectedBlended, blendedTransform.position)}");
            }
        }
#endif
        #endregion
    }
}
