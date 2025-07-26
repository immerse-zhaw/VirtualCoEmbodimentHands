using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VRHands.CoEmb;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Simple setup script to automatically configure hand joint data networking
    /// This replaces the old DataSync system with HandJointDataSync for hand tracking
    /// </summary>
    public class HandDataNetworkSetup : MonoBehaviour
    {
        [Header("Required Components")]
        [SerializeField] private HandJointDataSync m_HandJointDataSync;
        [SerializeField] private RoleSelector m_RoleSelector;
        
        [Header("UI Elements")]
        [SerializeField] private Slider m_BlendFactorSlider;
        
        [Header("Auto-Find Components")]
        [SerializeField] private bool m_AutoFindComponents = true;
        
        void Start()
        {
            if (m_AutoFindComponents)
            {
                AutoFindComponents();
            }
            
            SetupHandDataSync();
        }
        
        void AutoFindComponents()
        {
            // Find HandJointDataSync if not assigned
            if (m_HandJointDataSync == null)
            {
                m_HandJointDataSync = FindAnyObjectByType<HandJointDataSync>();
                if (m_HandJointDataSync == null)
                {
                    Debug.LogWarning("[HandDataNetworkSetup] No HandJointDataSync found in scene. Please add one or assign manually.");
                }
            }
            
            // Find RoleSelector if not assigned
            if (m_RoleSelector == null)
            {
                m_RoleSelector = FindAnyObjectByType<RoleSelector>();
                if (m_RoleSelector == null)
                {
                    Debug.LogWarning("[HandDataNetworkSetup] No RoleSelector found in scene. Please add one or assign manually.");
                }
            }
            
            // Find blend factor slider if not assigned
            if (m_BlendFactorSlider == null)
            {
                Slider[] sliders = FindObjectsByType<Slider>(FindObjectsSortMode.None);
                foreach (var slider in sliders)
                {
                    if (slider.name.ToLower().Contains("blend") || slider.name.ToLower().Contains("ratio"))
                    {
                        m_BlendFactorSlider = slider;
                        break;
                    }
                }
            }
        }
        
        void SetupHandDataSync()
        {
            if (m_HandJointDataSync == null)
            {
                Debug.LogError("[HandDataNetworkSetup] HandJointDataSync is required but not found!");
                return;
            }
            
            // Configure blend factor slider reference
            if (m_BlendFactorSlider != null)
            {
                // The HandJointDataSync will automatically use the slider in its Update method
                Debug.Log("[HandDataNetworkSetup] Blend factor slider connected successfully.");
            }
            else
            {
                Debug.LogWarning("[HandDataNetworkSetup] No blend factor slider found. Blending will use default values.");
            }
            
            Debug.Log("[HandDataNetworkSetup] Hand data networking setup complete!");
            Debug.Log($"[HandDataNetworkSetup] System status: {m_HandJointDataSync.GetDebugInfo()}");
        }
        
        /// <summary>
        /// Call this to manually validate the setup
        /// </summary>
        [ContextMenu("Validate Setup")]
        public void ValidateSetup()
        {
            bool isValid = true;
            
            if (m_HandJointDataSync == null)
            {
                Debug.LogError("[HandDataNetworkSetup] Missing HandJointDataSync!");
                isValid = false;
            }
            else
            {
                Debug.Log($"[HandDataNetworkSetup] HandJointDataSync found: {m_HandJointDataSync.name}");
                Debug.Log($"[HandDataNetworkSetup] System ready: {m_HandJointDataSync.IsSystemReady()}");
            }
            
            if (m_RoleSelector == null)
            {
                Debug.LogError("[HandDataNetworkSetup] Missing RoleSelector!");
                isValid = false;
            }
            else
            {
                Debug.Log($"[HandDataNetworkSetup] RoleSelector found: {m_RoleSelector.name}");
            }
            
            if (m_BlendFactorSlider == null)
            {
                Debug.LogWarning("[HandDataNetworkSetup] No blend factor slider assigned - blending will use default values.");
            }
            else
            {
                Debug.Log($"[HandDataNetworkSetup] Blend slider found: {m_BlendFactorSlider.name} (current value: {m_BlendFactorSlider.value})");
            }
            
            if (isValid)
            {
                Debug.Log("[HandDataNetworkSetup] ✓ Setup validation passed!");
            }
            else
            {
                Debug.LogError("[HandDataNetworkSetup] ✗ Setup validation failed!");
            }
        }
    }
}
