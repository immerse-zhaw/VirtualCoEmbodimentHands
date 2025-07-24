using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Processing;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Hand processor that creates a blended hand by averaging positions between local and foreign hands.
    /// The foreign hand remains static while the blended hand interpolates between local and foreign positions.
    /// </summary>
    public class HandBlender : MonoBehaviour, IXRHandProcessor
    {
        [Header("Hand Configuration")]
        [SerializeField]
        [Tooltip("The handedness to process (Right hand in this case)")]
#pragma warning disable CS0414 // Field assigned but never used - may be used when blending is re-enabled
        private Handedness m_Handedness = Handedness.Right;
#pragma warning restore CS0414

        [SerializeField]
        [Tooltip("Blend factor between local (0) and foreign (1) hands. 0.5 = 50/50 blend")]
        [Range(0f, 1f)]
        private float m_BlendFactor = 0.5f;

        [SerializeField]
        [Tooltip("Whether to keep the foreign hand static at its initial position")]
#pragma warning disable CS0414 // Field assigned but never used - may be used when blending is re-enabled
        private bool m_KeepForeignHandStatic = true;
#pragma warning restore CS0414

        [SerializeField]
        [Tooltip("Whether to enable the blending functionality")]
        private bool m_EnableBlending = true;

        [Header("Debug")]
        [SerializeField]
        [Tooltip("Enable debug logging")]
        private bool m_EnableDebugLogging = false;

        // Storage for foreign hand initial poses
        private Dictionary<XRHandJointID, Pose> m_ForeignHandInitialPoses = new Dictionary<XRHandJointID, Pose>();
        private bool m_ForeignHandInitialized = false;
        private Pose m_ForeignHandRootPose = Pose.identity;

        // XR Hand Subsystem reference
        private XRHandSubsystem m_Subsystem;
        private static readonly List<XRHandSubsystem> s_SubsystemsReuse = new List<XRHandSubsystem>();

        // Temporary storage for blended joint poses
        private Dictionary<XRHandJointID, Pose> m_BlendedJointPoses = new Dictionary<XRHandJointID, Pose>();

        /// <summary>
        /// Callback order for processing - should be early in the pipeline
        /// </summary>
        public int callbackOrder => 0;

        /// <summary>
        /// Blend factor between local and foreign hands
        /// </summary>
        public float blendFactor
        {
            get => m_BlendFactor;
            set => m_BlendFactor = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Whether blending is enabled
        /// </summary>
        public bool enableBlending
        {
            get => m_EnableBlending;
            set => m_EnableBlending = value;
        }

        void Start()
        {
            // Initialize the hand subsystem
            InitializeHandSubsystem();
        }

        void OnEnable()
        {
            InitializeHandSubsystem();
        }

        void OnDisable()
        {
            if (m_Subsystem != null)
            {
                m_Subsystem.UnregisterProcessor(this);
                m_Subsystem = null;
            }
        }

        void Update()
        {
            // Keep checking for hand subsystem if not initialized
            if (m_Subsystem == null || !m_Subsystem.running)
            {
                InitializeHandSubsystem();
            }
        }

        /// <summary>
        /// Initialize the hand subsystem and register this processor
        /// </summary>
        private void InitializeHandSubsystem()
        {
            if (m_Subsystem != null && m_Subsystem.running)
                return;

            SubsystemManager.GetSubsystems(s_SubsystemsReuse);
            
            for (int i = 0; i < s_SubsystemsReuse.Count; i++)
            {
                var handSubsystem = s_SubsystemsReuse[i];
                if (handSubsystem.running)
                {
                    if (m_Subsystem != null)
                        m_Subsystem.UnregisterProcessor(this);
                    
                    m_Subsystem = handSubsystem;
                    m_Subsystem.RegisterProcessor(this);
                    
                    if (m_EnableDebugLogging)
                        Debug.Log("[HandBlender] Registered with hand subsystem");
                    
                    break;
                }
            }
        }

        /// <summary>
        /// Process joints - called by the XR Hand Subsystem
        /// </summary>
        public void ProcessJoints(XRHandSubsystem subsystem, XRHandSubsystem.UpdateSuccessFlags successFlags, XRHandSubsystem.UpdateType updateType)
        {
            if (!m_EnableBlending)
                return;

            // IMPORTANT: This HandBlender should NOT interfere with the local hand tracking
            // It should only be used for subsystem-level blending, not transform-level blending
            // For transform-level blending, use RuntimeHandJointBlender instead
            
            if (m_EnableDebugLogging && Time.frameCount % 300 == 0) // Log every 5 seconds
            {
                Debug.LogWarning("[HandBlender] HandBlender is running but should not interfere with local hand tracking. Consider disabling this component and using RuntimeHandJointBlender only.");
            }
            
            // Disable the actual blending to prevent interference with local hand
            return;
            
            // Original blending code is commented out to prevent local hand interference
            /*
            // Only process the specified handedness
            XRHand targetHand = m_Handedness == Handedness.Left ? subsystem.leftHand : subsystem.rightHand;
            
            if (!targetHand.isTracked)
                return;

            // Initialize foreign hand poses if not done yet
            if (!m_ForeignHandInitialized)
            {
                InitializeForeignHandPoses(targetHand);
                return;
            }

            // Create blended hand data
            CreateBlendedHand(targetHand, subsystem);
            */
        }

        /// <summary>
        /// Initialize the foreign hand poses (capture initial positions)
        /// </summary>
        private void InitializeForeignHandPoses(XRHand hand)
        {
            m_ForeignHandInitialPoses.Clear();
            m_ForeignHandRootPose = hand.rootPose;

            // Store initial pose for each joint
            for (int i = 0; i < XRHandJointID.EndMarker.ToIndex(); i++)
            {
                var jointID = XRHandJointIDUtility.FromIndex(i);
                var joint = hand.GetJoint(jointID);
                
                if (joint.TryGetPose(out Pose jointPose))
                {
                    m_ForeignHandInitialPoses[jointID] = jointPose;
                }
            }

            m_ForeignHandInitialized = true;
            
            if (m_EnableDebugLogging)
                Debug.Log($"[HandBlender] Initialized foreign hand poses with {m_ForeignHandInitialPoses.Count} joints");
        }

        /// <summary>
        /// Create a blended hand by averaging local and foreign hand positions
        /// </summary>
        private void CreateBlendedHand(XRHand localHand, XRHandSubsystem subsystem)
        {
            // If we want to keep foreign hand static, we need to create separate hands
            // For now, we'll blend the target hand directly
            
            // Get current local hand pose
            var localRootPose = localHand.rootPose;
            
            // Calculate blended root pose
            var blendedRootPose = new Pose(
                Vector3.Lerp(localRootPose.position, m_ForeignHandRootPose.position, m_BlendFactor),
                Quaternion.Lerp(localRootPose.rotation, m_ForeignHandRootPose.rotation, m_BlendFactor)
            );

            // Apply blended root pose to the hand
            localHand.SetRootPose(blendedRootPose);

            // Blend individual joints
            BlendJointPoses(localHand);

            // Update the hand in the subsystem
            subsystem.SetCorrespondingHand(localHand);

            if (m_EnableDebugLogging && Time.frameCount % 60 == 0) // Log every 60 frames
            {
                Debug.Log($"[HandBlender] Blended hand with factor {m_BlendFactor}");
            }
        }

        /// <summary>
        /// Blend individual joint poses
        /// </summary>
        private void BlendJointPoses(XRHand localHand)
        {
            // Note: Currently XRHand doesn't provide a direct way to set individual joint poses
            // The blending is primarily happening at the root level
            // For more advanced joint-level blending, we would need to work with the transforms
            // after they're updated by the XRHandSkeletonDriver
            
            // This is a placeholder for future joint-level blending implementation
            // You would need to access the transform hierarchy and blend each joint's transform
        }

        /// <summary>
        /// Reset the foreign hand initialization (useful for recalibration)
        /// </summary>
        public void ResetForeignHandInitialization()
        {
            m_ForeignHandInitialized = false;
            m_ForeignHandInitialPoses.Clear();
            
            if (m_EnableDebugLogging)
                Debug.Log("[HandBlender] Reset foreign hand initialization");
        }

        /// <summary>
        /// Get the stored foreign hand pose for a specific joint
        /// </summary>
        public bool TryGetForeignJointPose(XRHandJointID jointID, out Pose pose)
        {
            return m_ForeignHandInitialPoses.TryGetValue(jointID, out pose);
        }

        /// <summary>
        /// Get the number of initialized foreign hand joints
        /// </summary>
        public int GetForeignJointCount()
        {
            return m_ForeignHandInitialPoses.Count;
        }

        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Reset Foreign Hand")]
        private void ResetForeignHandEditor()
        {
            ResetForeignHandInitialization();
        }

        [ContextMenu("Log Foreign Hand Status")]
        private void LogForeignHandStatus()
        {
            Debug.Log($"[HandBlender] Foreign hand initialized: {m_ForeignHandInitialized}, Joint count: {GetForeignJointCount()}");
        }
#endif
        #endregion
    }
}