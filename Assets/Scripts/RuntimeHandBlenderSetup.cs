using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Runtime hand blender setup that works with dynamically instantiated hands
    /// This version automatically finds hands created by HandVisualizer at runtime
    /// </summary>
    public class RuntimeHandBlenderSetup : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField]
        [Tooltip("The handedness to configure")]
        private Handedness m_Handedness = Handedness.Right;

        [SerializeField]
        [Tooltip("Automatically setup when hands are detected")]
        private bool m_AutoSetup = true;

        [SerializeField]
        [Tooltip("Search interval for finding hands (seconds)")]
        private float m_SearchInterval = 1f;

        [Header("Runtime Blending Controls")]
        [SerializeField]
        [Tooltip("Blend factor (0 = local hand, 1 = foreign hand)")]
        [Range(0f, 1f)]
        private float m_BlendFactor = 0.5f;

        [SerializeField]
        [Tooltip("Enable/disable blending")]
        private bool m_EnableBlending = true;

        [SerializeField]
        [Tooltip("Freeze foreign hand at initial position (disable to allow manual posing)")]
        private bool m_FreezeForeignHand = false;

        [SerializeField]
        [Tooltip("Allow manual foreign hand posing via inspector")]
        private bool m_AllowManualForeignPosing = true;

        [Header("Hand Names")]
        [SerializeField]
        [Tooltip("Name pattern for local hands (runtime instantiated)")]
        private string m_LocalHandNamePattern = "RightHand(Clone)";

        [SerializeField]
        [Tooltip("Name pattern for foreign hands")]
        private string m_ForeignHandNamePattern = "ForeignRightArm";

        [SerializeField]
        [Tooltip("Name pattern for blended hands")]
        private string m_BlendedHandNamePattern = "BlendedRightArm";

        [Header("Debug")]
        [SerializeField]
        [Tooltip("Enable debug logging")]
        private bool m_EnableDebugLogging = true;

        // Component references
        private HandBlender m_HandBlender;
        private RuntimeHandJointBlender m_RuntimeHandJointBlender;

        // Hand GameObject references
        private GameObject m_LocalHandObject;
        private GameObject m_ForeignHandObject;
        private GameObject m_BlendedHandObject;

        // Search timing
        private float m_LastSearchTime = 0f;
        private bool m_SystemInitialized = false;
        
        // Runtime blend factor tracking
        private float m_PreviousBlendFactor = -1f;
        private bool m_PreviousEnableBlending = true;
        private bool m_PreviousFreezeForeignHand = false;
        private bool m_PreviousAllowManualForeignPosing = true;

        void Start()
        {
            // Update name patterns based on handedness
            UpdateHandNamePatterns();
            
            if (m_AutoSetup)
            {
                StartCoroutine(SearchAndSetupHands());
            }
        }

        void Update()
        {
            // Handle hand search if system not initialized
            if (!m_SystemInitialized && Time.time - m_LastSearchTime > m_SearchInterval)
            {
                m_LastSearchTime = Time.time;
                if (m_AutoSetup)
                {
                    StartCoroutine(SearchAndSetupHands());
                }
            }
            
            // Handle runtime blend factor changes
            if (m_SystemInitialized)
            {
                UpdateRuntimeBlendingControls();
            }
        }

        /// <summary>
        /// Update runtime blending controls when values change in inspector
        /// </summary>
        private void UpdateRuntimeBlendingControls()
        {
            // Check if blend factor changed
            if (Mathf.Abs(m_BlendFactor - m_PreviousBlendFactor) > 0.001f)
            {
                ApplyBlendFactor(m_BlendFactor);
                m_PreviousBlendFactor = m_BlendFactor;
            }
            
            // Check if enable blending changed
            if (m_EnableBlending != m_PreviousEnableBlending)
            {
                ApplyBlendingEnabled(m_EnableBlending);
                m_PreviousEnableBlending = m_EnableBlending;
            }
            
            // Check if freeze foreign hand changed
            if (m_FreezeForeignHand != m_PreviousFreezeForeignHand)
            {
                ApplyFreezeForeignHand(m_FreezeForeignHand);
                m_PreviousFreezeForeignHand = m_FreezeForeignHand;
            }
            
            // Check if allow manual foreign posing changed
            if (m_AllowManualForeignPosing != m_PreviousAllowManualForeignPosing)
            {
                ApplyAllowManualForeignPosing(m_AllowManualForeignPosing);
                m_PreviousAllowManualForeignPosing = m_AllowManualForeignPosing;
            }
        }

        /// <summary>
        /// Update hand name patterns based on handedness
        /// </summary>
        private void UpdateHandNamePatterns()
        {
            if (m_Handedness == Handedness.Left)
            {
                m_LocalHandNamePattern = "LeftHand(Clone)";
                m_ForeignHandNamePattern = "ForeignLeftHand";
                m_BlendedHandNamePattern = "BlendedLeftHand";
            }
            else
            {
                m_LocalHandNamePattern = "RightHand(Clone)";
                m_ForeignHandNamePattern = "ForeignRightHand";
                m_BlendedHandNamePattern = "BlendedRightHand";
            }
        }

        /// <summary>
        /// Search for and setup hands
        /// </summary>
        private System.Collections.IEnumerator SearchAndSetupHands()
        {
            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandBlenderSetup] Searching for hands...");

            // Find hands by name
            bool handsFound = FindHandObjects();

            if (handsFound)
            {
                yield return new WaitForSeconds(0.1f); // Small delay to ensure hands are fully initialized
                
                if (m_EnableDebugLogging)
                    Debug.Log("[RuntimeHandBlenderSetup] Found all required hands, setting up blending system...");

                SetupHandBlending();
                m_SystemInitialized = true;
            }
            else
            {
                if (m_EnableDebugLogging)
                    Debug.Log("[RuntimeHandBlenderSetup] Not all hands found yet, will retry...");
            }
        }

        /// <summary>
        /// Find hand objects by name patterns
        /// </summary>
        private bool FindHandObjects()
        {
            // Find local hand (runtime instantiated)
            m_LocalHandObject = FindGameObjectByName(m_LocalHandNamePattern);
            
            // Find foreign hand (prefab instance)
            m_ForeignHandObject = FindGameObjectByName(m_ForeignHandNamePattern);
            
            // Find blended hand (prefab instance)
            m_BlendedHandObject = FindGameObjectByName(m_BlendedHandNamePattern);

            bool allFound = m_LocalHandObject != null && m_ForeignHandObject != null && m_BlendedHandObject != null;

            if (m_EnableDebugLogging)
            {
                Debug.Log($"[RuntimeHandBlenderSetup] Hand search results:");
                Debug.Log($"  Local: {(m_LocalHandObject != null ? m_LocalHandObject.name : "NOT FOUND")}");
                Debug.Log($"  Foreign: {(m_ForeignHandObject != null ? m_ForeignHandObject.name : "NOT FOUND")}");
                Debug.Log($"  Blended: {(m_BlendedHandObject != null ? m_BlendedHandObject.name : "NOT FOUND")}");
            }

            return allFound;
        }

        /// <summary>
        /// Find GameObject by name (supports partial matching)
        /// </summary>
        private GameObject FindGameObjectByName(string namePattern)
        {
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            if (m_EnableDebugLogging)
            {
                Debug.Log($"[RuntimeHandBlenderSetup] Searching for pattern '{namePattern}' among {allObjects.Length} objects");
                
                // Log all objects that might be relevant
                List<string> candidateNames = new List<string>();
                foreach (GameObject obj in allObjects)
                {
                    if (obj.name.ToLower().Contains("hand") || obj.name.ToLower().Contains("arm"))
                    {
                        candidateNames.Add(obj.name);
                    }
                }
                
                if (candidateNames.Count > 0)
                {
                    Debug.Log($"[RuntimeHandBlenderSetup] Found hand/arm objects: {string.Join(", ", candidateNames)}");
                }
            }
            
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.Contains(namePattern) || obj.name == namePattern)
                {
                    if (m_EnableDebugLogging)
                        Debug.Log($"[RuntimeHandBlenderSetup] Found match: '{obj.name}' for pattern '{namePattern}'");
                    return obj;
                }
            }
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] No match found for pattern '{namePattern}'");
            
            return null;
        }

        /// <summary>
        /// Set up the hand blending system with found hands
        /// </summary>
        [ContextMenu("Setup Hand Blending")]
        public void SetupHandBlending()
        {
            if (m_LocalHandObject == null || m_ForeignHandObject == null || m_BlendedHandObject == null)
            {
                Debug.LogWarning("[RuntimeHandBlenderSetup] Cannot setup blending - missing hand objects!");
                return;
            }

            // Setup HandBlender component
            SetupHandBlender();

            // Setup RuntimeHandJointBlender component
            SetupRuntimeHandJointBlender();

            // Ensure hand tracking events are configured
            ConfigureHandTrackingEvents();

            if (m_EnableDebugLogging)
                Debug.Log("[RuntimeHandBlenderSetup] Hand blending system setup complete!");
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
            m_HandBlender.blendFactor = m_BlendFactor;
            m_HandBlender.enableBlending = m_EnableBlending;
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

            // Configure the runtime hand joint blender
            m_RuntimeHandJointBlender.SetHandObjects(m_LocalHandObject, m_ForeignHandObject, m_BlendedHandObject);
            m_RuntimeHandJointBlender.blendFactor = m_BlendFactor;
            m_RuntimeHandJointBlender.enableJointBlending = m_EnableBlending;
            
            // Configure foreign hand behavior
            SetForeignHandFreezingState(m_FreezeForeignHand);
            ApplyAllowManualForeignPosing(m_AllowManualForeignPosing);
        }

        /// <summary>
        /// Configure hand tracking events for all hands
        /// </summary>
        private void ConfigureHandTrackingEvents()
        {
            ConfigureHandTrackingEventsForObject(m_LocalHandObject, "Local");
            ConfigureHandTrackingEventsForObject(m_ForeignHandObject, "Foreign");
            ConfigureHandTrackingEventsForObject(m_BlendedHandObject, "Blended");
        }

        /// <summary>
        /// Configure hand tracking events for a specific hand object
        /// </summary>
        private void ConfigureHandTrackingEventsForObject(GameObject handObject, string handType)
        {
            if (handObject == null)
                return;

            var handTrackingEvents = handObject.GetComponent<XRHandTrackingEvents>();
            
            // IMPORTANT: Don't add XRHandTrackingEvents to local hand - it already has it from HandVisualizer
            if (handType == "Local")
            {
                if (handTrackingEvents == null)
                {
                    if (m_EnableDebugLogging)
                        Debug.LogWarning($"[RuntimeHandBlenderSetup] Local hand missing XRHandTrackingEvents - this should be added by HandVisualizer");
                }
                else
                {
                    // Just verify the configuration, don't modify
                    if (m_EnableDebugLogging)
                        Debug.Log($"[RuntimeHandBlenderSetup] Local hand XRHandTrackingEvents found: {handTrackingEvents.handedness}");
                }
                return;
            }
            
            // For Foreign and Blended hands, add/configure XRHandTrackingEvents
            if (handTrackingEvents == null)
            {
                handTrackingEvents = handObject.AddComponent<XRHandTrackingEvents>();
            }

            // Configure settings
            handTrackingEvents.handedness = m_Handedness;
            handTrackingEvents.updateType = XRHandTrackingEvents.UpdateTypes.Dynamic;

            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] Configured {handType} hand tracking events for {m_Handedness} hand");
        }

        /// <summary>
        /// Update blend factor for both blending components (internal method)
        /// </summary>
        private void ApplyBlendFactor(float factor)
        {
            if (m_HandBlender != null)
                m_HandBlender.blendFactor = factor;
            
            if (m_RuntimeHandJointBlender != null)
                m_RuntimeHandJointBlender.blendFactor = factor;
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] Blend factor updated to {factor:F2}");
        }

        /// <summary>
        /// Enable or disable blending (internal method)
        /// </summary>
        private void ApplyBlendingEnabled(bool enabled)
        {
            if (m_HandBlender != null)
                m_HandBlender.enableBlending = enabled;
            
            if (m_RuntimeHandJointBlender != null)
                m_RuntimeHandJointBlender.enableJointBlending = enabled;
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] Blending enabled: {enabled}");
        }

        /// <summary>
        /// Set foreign hand freezing state (internal method)
        /// </summary>
        private void ApplyFreezeForeignHand(bool freeze)
        {
            if (m_RuntimeHandJointBlender != null)
            {
                SetForeignHandFreezingState(freeze);
            }
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] Foreign hand freezing: {freeze}");
        }

        /// <summary>
        /// Set allow manual foreign posing (internal method)
        /// </summary>
        private void ApplyAllowManualForeignPosing(bool allow)
        {
            if (m_RuntimeHandJointBlender != null && m_ForeignHandObject != null)
            {
                // When allowing manual posing, disable XRHandSkeletonDriver to prevent automatic updates
                var skeletonDriver = m_ForeignHandObject.GetComponent<XRHandSkeletonDriver>();
                if (skeletonDriver != null)
                {
                    skeletonDriver.enabled = !allow;
                }
                
                // Also set freeze to false when allowing manual posing
                if (allow)
                {
                    SetForeignHandFreezingState(false);
                }
            }
            
            if (m_EnableDebugLogging)
                Debug.Log($"[RuntimeHandBlenderSetup] Allow manual foreign posing: {allow}");
        }

        /// <summary>
        /// Set foreign hand freezing state on the RuntimeHandJointBlender
        /// </summary>
        private void SetForeignHandFreezingState(bool freeze)
        {
            if (m_RuntimeHandJointBlender != null)
            {
                // Use reflection to set the private field
                var freezeField = typeof(RuntimeHandJointBlender).GetField("m_FreezeForeignHand", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (freezeField != null)
                {
                    freezeField.SetValue(m_RuntimeHandJointBlender, freeze);
                }
            }
        }

        /// <summary>
        /// Set allow manual foreign posing on the RuntimeHandJointBlender
        /// </summary>
        public void SetAllowManualForeignPosing(bool allow)
        {
            m_AllowManualForeignPosing = allow;
            ApplyAllowManualForeignPosing(m_AllowManualForeignPosing);
        }

        /// <summary>
        /// Update blend factor for both blending components (public method)
        /// </summary>
        public void SetBlendFactor(float factor)
        {
            m_BlendFactor = Mathf.Clamp01(factor);
            ApplyBlendFactor(m_BlendFactor);
        }

        /// <summary>
        /// Enable or disable blending (public method)
        /// </summary>
        public void SetBlendingEnabled(bool enabled)
        {
            m_EnableBlending = enabled;
            ApplyBlendingEnabled(m_EnableBlending);
        }

        /// <summary>
        /// Set foreign hand freezing state (public method)
        /// </summary>
        public void SetFreezeForeignHand(bool freeze)
        {
            m_FreezeForeignHand = freeze;
            ApplyFreezeForeignHand(m_FreezeForeignHand);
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
            return m_BlendFactor;
        }

        /// <summary>
        /// Check if blending is enabled
        /// </summary>
        public bool IsBlendingEnabled()
        {
            return m_EnableBlending;
        }

        /// <summary>
        /// Check if system is initialized
        /// </summary>
        public bool IsSystemInitialized()
        {
            return m_SystemInitialized;
        }

        /// <summary>
        /// Get hand object references
        /// </summary>
        public (GameObject local, GameObject foreign, GameObject blended) GetHandObjects()
        {
            return (m_LocalHandObject, m_ForeignHandObject, m_BlendedHandObject);
        }

        /// <summary>
        /// Force re-search for hands
        /// </summary>
        public void ForceResearch()
        {
            m_SystemInitialized = false;
            m_LastSearchTime = 0f;
        }

        #region Editor Utilities
#if UNITY_EDITOR
        [ContextMenu("Force Search Hands")]
        private void ForceSearchHands()
        {
            ForceResearch();
            StartCoroutine(SearchAndSetupHands());
        }

        [ContextMenu("List All Hand Objects")]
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
                    handObjects.Add($"'{obj.name}' (Parent: {(obj.transform.parent != null ? obj.transform.parent.name : "None")})");
                }
            }
            
            Debug.Log($"[RuntimeHandBlenderSetup] Found {handObjects.Count} potential hand objects:");
            foreach (string handObj in handObjects)
            {
                Debug.Log($"  - {handObj}");
            }
        }

        [ContextMenu("Reset System")]
        private void ResetSystem()
        {
            ResetForeignHand();
            ForceResearch();
        }

        [ContextMenu("Debug Blending System")]
        private void DebugBlendingSystem()
        {
            Debug.Log($"[RuntimeHandBlenderSetup] === BLENDING SYSTEM DEBUG ===");
            Debug.Log($"  System Initialized: {m_SystemInitialized}");
            Debug.Log($"  Local Hand: {(m_LocalHandObject != null ? m_LocalHandObject.name : "NULL")}");
            Debug.Log($"  Foreign Hand: {(m_ForeignHandObject != null ? m_ForeignHandObject.name : "NULL")}");
            Debug.Log($"  Blended Hand: {(m_BlendedHandObject != null ? m_BlendedHandObject.name : "NULL")}");
            Debug.Log($"  Blend Factor: {GetBlendFactor()}");
            Debug.Log($"  Blending Enabled: {IsBlendingEnabled()}");
            Debug.Log($"  Freeze Foreign Hand: {m_FreezeForeignHand}");
            Debug.Log($"  Allow Manual Foreign Posing: {m_AllowManualForeignPosing}");
            
            if (m_RuntimeHandJointBlender != null)
            {
                Debug.Log($"  RuntimeHandJointBlender: Active={m_RuntimeHandJointBlender.enabled}, BlendFactor={m_RuntimeHandJointBlender.blendFactor}");
                Debug.Log($"  Joint Blending Enabled: {m_RuntimeHandJointBlender.enableJointBlending}");
                
                // Check foreign hand freezing state via reflection
                var freezeField = typeof(RuntimeHandJointBlender).GetField("m_FreezeForeignHand", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (freezeField != null)
                {
                    bool actualFreezeState = (bool)freezeField.GetValue(m_RuntimeHandJointBlender);
                    Debug.Log($"  Actual Foreign Hand Freeze State: {actualFreezeState}");
                }
            }
            
            if (m_HandBlender != null)
            {
                Debug.Log($"  HandBlender: Active={m_HandBlender.enabled}, BlendFactor={m_HandBlender.blendFactor}");
                Debug.Log($"  Hand Blending Enabled: {m_HandBlender.enableBlending}");
            }
            
            // Check XRHandTrackingEvents and XRHandSkeletonDriver configurations
            if (m_LocalHandObject != null)
            {
                var localEvents = m_LocalHandObject.GetComponent<XRHandTrackingEvents>();
                var localDriver = m_LocalHandObject.GetComponent<XRHandSkeletonDriver>();
                Debug.Log($"  Local Hand - Events: {(localEvents != null ? localEvents.handedness.ToString() : "NULL")}, Driver: {(localDriver != null ? $"Present (enabled: {localDriver.enabled})" : "NULL")}");
            }
            
            if (m_ForeignHandObject != null)
            {
                var foreignEvents = m_ForeignHandObject.GetComponent<XRHandTrackingEvents>();
                var foreignDriver = m_ForeignHandObject.GetComponent<XRHandSkeletonDriver>();
                Debug.Log($"  Foreign Hand - Events: {(foreignEvents != null ? foreignEvents.handedness.ToString() : "NULL")}, Driver: {(foreignDriver != null ? $"Present (enabled: {foreignDriver.enabled})" : "NULL")}");
            }
            
            if (m_BlendedHandObject != null)
            {
                var blendedEvents = m_BlendedHandObject.GetComponent<XRHandTrackingEvents>();
                var blendedDriver = m_BlendedHandObject.GetComponent<XRHandSkeletonDriver>();
                Debug.Log($"  Blended Hand - Events: {(blendedEvents != null ? blendedEvents.handedness.ToString() : "NULL")}, Driver: {(blendedDriver != null ? $"Present (enabled: {blendedDriver.enabled})" : "NULL")}");
            }
        }

        [ContextMenu("Test Search Patterns")]
        private void TestSearchPatterns()
        {
            Debug.Log($"[RuntimeHandBlenderSetup] Testing search patterns:");
            Debug.Log($"  Local pattern: '{m_LocalHandNamePattern}'");
            Debug.Log($"  Foreign pattern: '{m_ForeignHandNamePattern}'");
            Debug.Log($"  Blended pattern: '{m_BlendedHandNamePattern}'");
            
            var localResult = FindGameObjectByName(m_LocalHandNamePattern);
            var foreignResult = FindGameObjectByName(m_ForeignHandNamePattern);
            var blendedResult = FindGameObjectByName(m_BlendedHandNamePattern);
            
            Debug.Log($"  Local result: {(localResult != null ? localResult.name : "NOT FOUND")}");
            Debug.Log($"  Foreign result: {(foreignResult != null ? foreignResult.name : "NOT FOUND")}");
            Debug.Log($"  Blended result: {(blendedResult != null ? blendedResult.name : "NOT FOUND")}");
        }
#endif
        #endregion
    }
}
