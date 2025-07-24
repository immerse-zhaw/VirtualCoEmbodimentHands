using UnityEngine;
using UnityEngine.XR.Hands;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Helper script to set up hand blending system components automatically
    /// </summary>
    public class HandBlenderSetup : MonoBehaviour
    {
        [Header("Hand Prefab References")]
        [SerializeField]
        [Tooltip("Local hand prefab (user's actual hand)")]
        private GameObject m_LocalHandPrefab;

        [SerializeField]
        [Tooltip("Foreign hand prefab (remote/static hand)")]
        private GameObject m_ForeignHandPrefab;

        [SerializeField]
        [Tooltip("Blended hand prefab (averaged result)")]
        private GameObject m_BlendedHandPrefab;

        [Header("Configuration")]
        [SerializeField]
        [Tooltip("The handedness to configure")]
        private UnityEngine.XR.Hands.Handedness m_Handedness = UnityEngine.XR.Hands.Handedness.Right;

        [SerializeField]
        [Tooltip("Initial blend factor")]
        [Range(0f, 1f)]
        private float m_InitialBlendFactor = 0.5f;

        [SerializeField]
        [Tooltip("Automatically setup on Start")]
        private bool m_AutoSetup = false;

        // Component references
        private HandBlender m_HandBlender;
        private RuntimeHandJointBlender m_RuntimeHandJointBlender;

        void Start()
        {
            if (m_AutoSetup)
            {
                Debug.Log("[HandBlenderSetup] Auto-setup is enabled, but this component requires prefab references. Use RuntimeHandBlenderSetup for automatic hand detection.");
                SetupHandBlending();
            }
        }

        /// <summary>
        /// Set up the hand blending system
        /// </summary>
        [ContextMenu("Setup Hand Blending")]
        public void SetupHandBlending()
        {
            // Validate prefab references
            if (m_LocalHandPrefab == null || m_ForeignHandPrefab == null || m_BlendedHandPrefab == null)
            {
                Debug.LogError("[HandBlenderSetup] Missing prefab references! Please assign all three hand prefabs.");
                return;
            }

            // Setup HandBlender component
            SetupHandBlender();

            // Setup RuntimeHandJointBlender component
            SetupRuntimeHandJointBlender();

            // Configure hand tracking events
            ConfigureHandTrackingEvents();

            Debug.Log("[HandBlenderSetup] Hand blending system setup complete!");
        }

        /// <summary>
        /// Setup the HandBlender component
        /// </summary>
        private void SetupHandBlender()
        {
            m_HandBlender = GetComponent<HandBlender>();
            if (m_HandBlender == null)
            {
                m_HandBlender = gameObject.AddComponent<HandBlender>();
            }

            // Configure HandBlender settings
            m_HandBlender.blendFactor = m_InitialBlendFactor;
            m_HandBlender.enableBlending = true;
        }

        /// <summary>
        /// Setup the RuntimeHandJointBlender component
        /// </summary>
        private void SetupRuntimeHandJointBlender()
        {
            m_RuntimeHandJointBlender = GetComponent<RuntimeHandJointBlender>();
            if (m_RuntimeHandJointBlender == null)
            {
                m_RuntimeHandJointBlender = gameObject.AddComponent<RuntimeHandJointBlender>();
            }

            // Find and assign skeleton drivers
            var localSkeletonDriver = m_LocalHandPrefab.GetComponent<XRHandSkeletonDriver>();
            var foreignSkeletonDriver = m_ForeignHandPrefab.GetComponent<XRHandSkeletonDriver>();
            var blendedSkeletonDriver = m_BlendedHandPrefab.GetComponent<XRHandSkeletonDriver>();

            if (localSkeletonDriver != null && foreignSkeletonDriver != null && blendedSkeletonDriver != null)
            {
                // Use reflection to set private fields since they might not have public setters
                SetPrivateField(m_RuntimeHandJointBlender, "m_LocalHandSkeletonDriver", localSkeletonDriver);
                SetPrivateField(m_RuntimeHandJointBlender, "m_ForeignHandSkeletonDriver", foreignSkeletonDriver);
                SetPrivateField(m_RuntimeHandJointBlender, "m_BlendedHandSkeletonDriver", blendedSkeletonDriver);

                // Configure settings
                m_RuntimeHandJointBlender.blendFactor = m_InitialBlendFactor;
                m_RuntimeHandJointBlender.enableJointBlending = true;
            }
            else
            {
                Debug.LogWarning("[HandBlenderSetup] Some hand prefabs are missing XRHandSkeletonDriver components!");
            }
        }

        /// <summary>
        /// Configure hand tracking events for the hand prefabs
        /// </summary>
        private void ConfigureHandTrackingEvents()
        {
            ConfigureHandTrackingEventsForPrefab(m_LocalHandPrefab, "Local");
            ConfigureHandTrackingEventsForPrefab(m_ForeignHandPrefab, "Foreign");
            ConfigureHandTrackingEventsForPrefab(m_BlendedHandPrefab, "Blended");
        }

        /// <summary>
        /// Configure hand tracking events for a specific prefab
        /// </summary>
        private void ConfigureHandTrackingEventsForPrefab(GameObject prefab, string handType)
        {
            var handTrackingEvents = prefab.GetComponent<XRHandTrackingEvents>();
            if (handTrackingEvents == null)
            {
                handTrackingEvents = prefab.AddComponent<XRHandTrackingEvents>();
            }

            // Configure settings
            handTrackingEvents.handedness = m_Handedness;
            handTrackingEvents.updateType = XRHandTrackingEvents.UpdateTypes.Dynamic;

            Debug.Log($"[HandBlenderSetup] Configured {handType} hand tracking events for {m_Handedness} hand");
        }

        /// <summary>
        /// Helper method to set private fields using reflection
        /// </summary>
        private void SetPrivateField(object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(obj, value);
            }
            else
            {
                Debug.LogWarning($"[HandBlenderSetup] Could not find field {fieldName} in {obj.GetType().Name}");
            }
        }

        /// <summary>
        /// Update blend factor for both blending components
        /// </summary>
        public void SetBlendFactor(float factor)
        {
            m_InitialBlendFactor = Mathf.Clamp01(factor);
            
            if (m_HandBlender != null)
                m_HandBlender.blendFactor = m_InitialBlendFactor;
            
            if (m_RuntimeHandJointBlender != null)
                m_RuntimeHandJointBlender.blendFactor = m_InitialBlendFactor;
        }

        /// <summary>
        /// Enable or disable blending
        /// </summary>
        public void SetBlendingEnabled(bool enabled)
        {
            if (m_HandBlender != null)
                m_HandBlender.enableBlending = enabled;
            
            if (m_RuntimeHandJointBlender != null)
                m_RuntimeHandJointBlender.enableJointBlending = enabled;
        }

        /// <summary>
        /// Reset foreign hand initialization
        /// </summary>
        public void ResetForeignHand()
        {
            if (m_HandBlender != null)
                m_HandBlender.ResetForeignHandInitialization();
            
            if (m_RuntimeHandJointBlender != null)
                m_RuntimeHandJointBlender.ResetForeignHandInitialization();
        }

        /// <summary>
        /// Get current blend factor
        /// </summary>
        public float GetBlendFactor()
        {
            if (m_HandBlender != null)
                return m_HandBlender.blendFactor;
            
            return m_InitialBlendFactor;
        }

        /// <summary>
        /// Check if blending is enabled
        /// </summary>
        public bool IsBlendingEnabled()
        {
            if (m_HandBlender != null)
                return m_HandBlender.enableBlending;
            
            return false;
        }

        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Validate Setup")]
        private void ValidateSetup()
        {
            bool isValid = true;
            
            if (m_LocalHandPrefab == null)
            {
                Debug.LogError("[HandBlenderSetup] Local hand prefab is not assigned!");
                isValid = false;
            }
            
            if (m_ForeignHandPrefab == null)
            {
                Debug.LogError("[HandBlenderSetup] Foreign hand prefab is not assigned!");
                isValid = false;
            }
            
            if (m_BlendedHandPrefab == null)
            {
                Debug.LogError("[HandBlenderSetup] Blended hand prefab is not assigned!");
                isValid = false;
            }
            
            if (isValid)
            {
                Debug.Log("[HandBlenderSetup] Setup validation passed!");
            }
        }

        [ContextMenu("Reset All")]
        private void ResetAll()
        {
            ResetForeignHand();
            Debug.Log("[HandBlenderSetup] Reset all hand blending components");
        }
#endif
        #endregion
    }
}
