using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Component that handles joint-level blending between local and foreign hands.
    /// This works at the transform level after XRHandSkeletonDriver updates the transforms.
    /// </summary>
    public class HandJointBlender : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        [Tooltip("The local hand skeleton driver (user's actual hand)")]
        private XRHandSkeletonDriver m_LocalHandSkeletonDriver;

        [SerializeField]
        [Tooltip("The foreign hand skeleton driver (remote/static hand)")]
        private XRHandSkeletonDriver m_ForeignHandSkeletonDriver;

        [SerializeField]
        [Tooltip("The blended hand skeleton driver (averaged result)")]
        private XRHandSkeletonDriver m_BlendedHandSkeletonDriver;

        [Header("Blending Settings")]
        [SerializeField]
        [Tooltip("Blend factor between local (0) and foreign (1) hands")]
        [Range(0f, 1f)]
        private float m_BlendFactor = 0.5f;

        [SerializeField]
        [Tooltip("Whether to freeze the foreign hand at its initial position")]
        private bool m_FreezeForeignHand = false;

        [SerializeField]
        [Tooltip("Whether to enable joint-level blending")]
        private bool m_EnableJointBlending = true;

        [Header("Debug")]
        [SerializeField]
        [Tooltip("Enable debug visualization")]
        private bool m_EnableDebugVisualization = false;

        // Storage for foreign hand joint poses
        private Dictionary<XRHandJointID, Pose> m_ForeignHandInitialPoses = new Dictionary<XRHandJointID, Pose>();
        private bool m_ForeignHandInitialized = false;

        // Joint transform mappings
        private Dictionary<XRHandJointID, Transform> m_LocalJointTransforms = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_ForeignJointTransforms = new Dictionary<XRHandJointID, Transform>();
        private Dictionary<XRHandJointID, Transform> m_BlendedJointTransforms = new Dictionary<XRHandJointID, Transform>();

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

        void Start()
        {
            InitializeJointMappings();
        }

        void Update()
        {
            if (!m_EnableJointBlending)
                return;

            // Initialize foreign hand poses if not done yet
            if (!m_ForeignHandInitialized && m_ForeignHandSkeletonDriver != null)
            {
                InitializeForeignHandPoses();
            }

            // Perform joint blending
            if (m_ForeignHandInitialized)
            {
                BlendJointTransforms();
            }
        }

        /// <summary>
        /// Initialize joint transform mappings for all hands
        /// </summary>
        private void InitializeJointMappings()
        {
            InitializeSkeletonDriverMappings(m_LocalHandSkeletonDriver, m_LocalJointTransforms);
            InitializeSkeletonDriverMappings(m_ForeignHandSkeletonDriver, m_ForeignJointTransforms);
            InitializeSkeletonDriverMappings(m_BlendedHandSkeletonDriver, m_BlendedJointTransforms);
        }

        /// <summary>
        /// Initialize joint transform mappings for a specific skeleton driver
        /// </summary>
        private void InitializeSkeletonDriverMappings(XRHandSkeletonDriver skeletonDriver, Dictionary<XRHandJointID, Transform> jointTransforms)
        {
            if (skeletonDriver == null)
                return;

            jointTransforms.Clear();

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

            Debug.Log($"[HandJointBlender] Initialized {jointTransforms.Count} joint transforms for {skeletonDriver.name}");
        }

        /// <summary>
        /// Initialize foreign hand poses by capturing current positions
        /// </summary>
        private void InitializeForeignHandPoses()
        {
            if (m_ForeignJointTransforms.Count == 0)
                return;

            m_ForeignHandInitialPoses.Clear();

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
            Debug.Log($"[HandJointBlender] Initialized {m_ForeignHandInitialPoses.Count} foreign hand joint poses");
        }

        /// <summary>
        /// Blend joint transforms between local and foreign hands
        /// </summary>
        private void BlendJointTransforms()
        {
            // Freeze foreign hand if enabled
            if (m_FreezeForeignHand)
            {
                FreezeForeignHandTransforms();
            }

            // Blend transforms for the blended hand
            BlendTransformsForBlendedHand();
        }

        /// <summary>
        /// Freeze foreign hand transforms at their initial positions
        /// </summary>
        private void FreezeForeignHandTransforms()
        {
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

                // Get foreign hand initial pose
                Vector3 foreignPosition = Vector3.zero;
                Quaternion foreignRotation = Quaternion.identity;
                bool hasForeignPose = m_ForeignHandInitialPoses.TryGetValue(jointID, out Pose foreignPose);

                if (hasForeignPose)
                {
                    foreignPosition = foreignPose.position;
                    foreignRotation = foreignPose.rotation;
                }

                // Blend positions and rotations
                if (hasLocalTransform && hasForeignPose)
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
            }
        }

        /// <summary>
        /// Reset foreign hand initialization
        /// </summary>
        public void ResetForeignHandInitialization()
        {
            m_ForeignHandInitialized = false;
            m_ForeignHandInitialPoses.Clear();
            Debug.Log("[HandJointBlender] Reset foreign hand initialization");
        }

        /// <summary>
        /// Set blend factor with validation
        /// </summary>
        public void SetBlendFactor(float factor)
        {
            blendFactor = factor;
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
                   m_ForeignHandInitialPoses.ContainsKey(jointID);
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

        [ContextMenu("Reinitialize Joint Mappings")]
        private void ReinitializeJointMappingsEditor()
        {
            InitializeJointMappings();
        }

        [ContextMenu("Log Joint Status")]
        private void LogJointStatusEditor()
        {
            Debug.Log($"[HandJointBlender] Foreign initialized: {m_ForeignHandInitialized}, " +
                     $"Local joints: {m_LocalJointTransforms.Count}, " +
                     $"Foreign joints: {m_ForeignJointTransforms.Count}, " +
                     $"Blended joints: {m_BlendedJointTransforms.Count}");
        }
#endif
        #endregion
    }
}
