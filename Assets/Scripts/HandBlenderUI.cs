using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VRHands.CoEmb
{
    /// <summary>
    /// UI controller for testing and controlling the hand blending system
    /// </summary>
    public class HandBlenderUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        [Tooltip("Slider to control blend factor")]
        private Slider m_BlendFactorSlider;

        [SerializeField]
        [Tooltip("Text to display current blend factor")]
        private TextMeshProUGUI m_BlendFactorText;

        [SerializeField]
        [Tooltip("Toggle to enable/disable blending")]
        private Toggle m_EnableBlendingToggle;

        [SerializeField]
        [Tooltip("Button to reset foreign hand")]
        private Button m_ResetForeignHandButton;

        [SerializeField]
        [Tooltip("Text to display status information")]
        private TextMeshProUGUI m_StatusText;

        [Header("Configuration")]
        [SerializeField]
        [Tooltip("Reference to the hand blender setup")]
        private HandBlenderSetup m_HandBlenderSetup;

        [SerializeField]
        [Tooltip("Update status text interval (seconds)")]
        private float m_StatusUpdateInterval = 0.5f;

        private float m_LastStatusUpdate = 0f;

        void Start()
        {
            InitializeUI();
        }

        void Update()
        {
            UpdateStatusText();
        }

        /// <summary>
        /// Initialize UI components and event listeners
        /// </summary>
        private void InitializeUI()
        {
            // Find HandBlenderSetup if not assigned
            if (m_HandBlenderSetup == null)
            {
                m_HandBlenderSetup = FindFirstObjectByType<HandBlenderSetup>();
            }

            // Setup slider
            if (m_BlendFactorSlider != null)
            {
                m_BlendFactorSlider.minValue = 0f;
                m_BlendFactorSlider.maxValue = 1f;
                m_BlendFactorSlider.value = m_HandBlenderSetup != null ? m_HandBlenderSetup.GetBlendFactor() : 0.5f;
                m_BlendFactorSlider.onValueChanged.AddListener(OnBlendFactorChanged);
            }

            // Setup toggle
            if (m_EnableBlendingToggle != null)
            {
                m_EnableBlendingToggle.isOn = m_HandBlenderSetup != null ? m_HandBlenderSetup.IsBlendingEnabled() : false;
                m_EnableBlendingToggle.onValueChanged.AddListener(OnBlendingToggleChanged);
            }

            // Setup reset button
            if (m_ResetForeignHandButton != null)
            {
                m_ResetForeignHandButton.onClick.AddListener(OnResetForeignHandClicked);
            }

            UpdateBlendFactorText();
        }

        /// <summary>
        /// Called when blend factor slider value changes
        /// </summary>
        private void OnBlendFactorChanged(float value)
        {
            if (m_HandBlenderSetup != null)
            {
                m_HandBlenderSetup.SetBlendFactor(value);
            }
            UpdateBlendFactorText();
        }

        /// <summary>
        /// Called when blending enable toggle changes
        /// </summary>
        private void OnBlendingToggleChanged(bool isEnabled)
        {
            if (m_HandBlenderSetup != null)
            {
                m_HandBlenderSetup.SetBlendingEnabled(isEnabled);
            }
        }

        /// <summary>
        /// Called when reset foreign hand button is clicked
        /// </summary>
        private void OnResetForeignHandClicked()
        {
            if (m_HandBlenderSetup != null)
            {
                m_HandBlenderSetup.ResetForeignHand();
            }
        }

        /// <summary>
        /// Update blend factor text display
        /// </summary>
        private void UpdateBlendFactorText()
        {
            if (m_BlendFactorText != null)
            {
                float currentFactor = m_HandBlenderSetup != null ? m_HandBlenderSetup.GetBlendFactor() : 0.5f;
                m_BlendFactorText.text = $"Blend Factor: {currentFactor:F2}";
            }
        }

        /// <summary>
        /// Update status text periodically
        /// </summary>
        private void UpdateStatusText()
        {
            if (m_StatusText == null || Time.time - m_LastStatusUpdate < m_StatusUpdateInterval)
                return;

            m_LastStatusUpdate = Time.time;

            if (m_HandBlenderSetup == null)
            {
                m_StatusText.text = "Status: No HandBlenderSetup found";
                return;
            }

            string status = "Status: ";
            if (m_HandBlenderSetup.IsBlendingEnabled())
            {
                status += "Blending Active";
            }
            else
            {
                status += "Blending Disabled";
            }

            // Add more status information if available
            var handBlender = m_HandBlenderSetup.GetComponent<HandBlender>();
            if (handBlender != null)
            {
                status += $"\nForeign Joints: {handBlender.GetForeignJointCount()}";
            }

            m_StatusText.text = status;
        }

        /// <summary>
        /// Set blend factor from external source
        /// </summary>
        public void SetBlendFactor(float factor)
        {
            if (m_BlendFactorSlider != null)
            {
                m_BlendFactorSlider.value = factor;
            }
        }

        /// <summary>
        /// Set blending enabled from external source
        /// </summary>
        public void SetBlendingEnabled(bool enabled)
        {
            if (m_EnableBlendingToggle != null)
            {
                m_EnableBlendingToggle.isOn = enabled;
            }
        }

        /// <summary>
        /// Get current blend factor from UI
        /// </summary>
        public float GetBlendFactor()
        {
            if (m_BlendFactorSlider != null)
                return m_BlendFactorSlider.value;
            return 0.5f;
        }

        /// <summary>
        /// Check if blending is enabled in UI
        /// </summary>
        public bool IsBlendingEnabled()
        {
            if (m_EnableBlendingToggle != null)
                return m_EnableBlendingToggle.isOn;
            return false;
        }

        #region Preset Buttons
        /// <summary>
        /// Set blend factor to 0 (fully local)
        /// </summary>
        public void SetBlendToLocal()
        {
            SetBlendFactor(0f);
        }

        /// <summary>
        /// Set blend factor to 0.5 (50/50 blend)
        /// </summary>
        public void SetBlendToMiddle()
        {
            SetBlendFactor(0.5f);
        }

        /// <summary>
        /// Set blend factor to 1 (fully foreign)
        /// </summary>
        public void SetBlendToForeign()
        {
            SetBlendFactor(1f);
        }
        #endregion

        void OnDestroy()
        {
            // Clean up event listeners
            if (m_BlendFactorSlider != null)
                m_BlendFactorSlider.onValueChanged.RemoveListener(OnBlendFactorChanged);
            
            if (m_EnableBlendingToggle != null)
                m_EnableBlendingToggle.onValueChanged.RemoveListener(OnBlendingToggleChanged);
            
            if (m_ResetForeignHandButton != null)
                m_ResetForeignHandButton.onClick.RemoveListener(OnResetForeignHandClicked);
        }
    }
}
