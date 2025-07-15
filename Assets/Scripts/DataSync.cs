using UnityEngine;
using Unity.Networking.Transport;
using UnityEngine.UI;

public class DataSync : MonoBehaviour
{
    [Header("Local (Native) Controllers")]
    [SerializeField] Transform m_LocalLeftController;
    [SerializeField] Transform m_LocalRightController;

    [Header("Foreign (Received) Controller Visuals")]
    [SerializeField] Transform m_ForeignLeftController;
    [SerializeField] Transform m_ForeignRightController;

    [Header("Blended Output Controllers (what student sees)")]
    [SerializeField] Transform m_OutputLeftController;
    [SerializeField] Transform m_OutputRightController;

    [Header("Camera Reference")]
    [SerializeField] Transform m_CameraOffset; // Reference to Camera Offset from XR Rig

    [Header("Blended Hand Offsets")]
    [SerializeField] Vector3 m_BlendedLeftHandOffset = new Vector3(0.0f, 0.0f, 0.0f);
    [SerializeField] Vector3 m_BlendedRightHandOffset = new Vector3(0.0f, 0.0f, 0.0f);
    
    [Header("Blended Rotation Offsets")]
    [SerializeField] Vector3 m_BlendedLeftHandRotationOffset = Vector3.zero;
    [SerializeField] Vector3 m_BlendedRightHandRotationOffset = Vector3.zero;
    
    [Header("Foreign Hand Offsets")]
    [SerializeField] Vector3 m_ForeignLeftHandOffset = new Vector3(0.017656594514846803f, 1.3973441123962403f, -7.541669845581055f);
    [SerializeField] Vector3 m_ForeignRightHandOffset = new Vector3(0.10000000149011612f, 1.3963439464569092f, -7.619999885559082f);
    
    [Header("Foreign Rotation Offsets")]
    [SerializeField] Vector3 m_ForeignLeftHandRotationOffset = Vector3.zero;
    [SerializeField] Vector3 m_ForeignRightHandRotationOffset = Vector3.zero;

    [Header("UI Controls")]
    [SerializeField] Slider m_RatioSlider;
    [SerializeField] Slider m_HeightAdjustmentSlider;

    private bool m_IsTeacher = false;

    struct TimedTransform
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
    }

    struct NetworkData
    {
        public TimedTransform leftHand;
        public TimedTransform rightHand;
        public float ratioValue;  // Teacher-controlled ratio
    }

    private NetworkData m_LastReceivedData;
    private float m_LastSentRatio = 0f; // Track the last ratio we sent

    void Start()
    {
        // Initialize height adjustment slider if assigned
        if (m_HeightAdjustmentSlider != null)
        {
            m_HeightAdjustmentSlider.minValue = -0.2f;
            m_HeightAdjustmentSlider.maxValue = 0.2f;
            m_HeightAdjustmentSlider.value = 0f;
        }
    }

    public void SetTeacher()
    {
        m_IsTeacher = true;
    }

    public void SetStudent()
    {
        m_IsTeacher = false;
    }

    public void ReadData(Unity.Collections.DataStreamReader stream)
    {
        // Read left hand data
        m_LastReceivedData.leftHand.timestamp = stream.ReadFloat();
        m_LastReceivedData.leftHand.position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());
        m_LastReceivedData.leftHand.rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());

        // Read right hand data
        m_LastReceivedData.rightHand.timestamp = stream.ReadFloat();
        m_LastReceivedData.rightHand.position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());
        m_LastReceivedData.rightHand.rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());

        // Read teacher's control values
        m_LastReceivedData.ratioValue = stream.ReadFloat();
    }

    public void SendData(NetworkDriver driver, NetworkConnection connection)
    {
        // Check if the connection is valid before trying to send
        if (!connection.IsCreated)
        {
            return;
        }

        var result = driver.BeginSend(connection, out var writer);
        
        // Check if BeginSend was successful
        if (result != 0)
        {
            return;
        }

        // Verify that all required transforms are assigned
        if (m_LocalLeftController == null || m_LocalRightController == null || m_CameraOffset == null)
        {
            Debug.LogError("DataSync: Missing required Transform references!");
            return;
        }

        // Send controller positions relative to camera offset (head position)
        Vector3 leftRelativePos = m_CameraOffset.InverseTransformPoint(m_LocalLeftController.position);
        Quaternion leftRelativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalLeftController.rotation;
        Vector3 rightRelativePos = m_CameraOffset.InverseTransformPoint(m_LocalRightController.position);
        Quaternion rightRelativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalRightController.rotation;

        // LEFT controller
        writer.WriteFloat(Time.time);
        writer.WriteFloat(leftRelativePos.x);
        writer.WriteFloat(leftRelativePos.y);
        writer.WriteFloat(leftRelativePos.z);

        writer.WriteFloat(leftRelativeRot.x);
        writer.WriteFloat(leftRelativeRot.y);
        writer.WriteFloat(leftRelativeRot.z);
        writer.WriteFloat(leftRelativeRot.w);

        // RIGHT controller
        writer.WriteFloat(Time.time);
        writer.WriteFloat(rightRelativePos.x);
        writer.WriteFloat(rightRelativePos.y);
        writer.WriteFloat(rightRelativePos.z);

        writer.WriteFloat(rightRelativeRot.x);
        writer.WriteFloat(rightRelativeRot.y);
        writer.WriteFloat(rightRelativeRot.z);
        writer.WriteFloat(rightRelativeRot.w);

        // Send control values (both teacher and student send their ratio)
        writer.WriteFloat(m_RatioSlider.value);
        
        // Update last sent ratio for control detection
        m_LastSentRatio = m_RatioSlider.value;

        driver.EndSend(writer);
    }

    void Update()
    {
        if (m_IsTeacher)
        {
            UpdateTeacher();
        }
        else
        {
            UpdateStudent();
        }
    }

    void UpdateTeacher()
    {
        // Check if teacher is actively changing the slider (local control)
        bool isLocallyControlled = Mathf.Abs(m_RatioSlider.value - m_LastSentRatio) > 0.01f;
        
        float w;
        if (isLocallyControlled)
        {
            // Teacher is controlling - use local slider value
            w = m_RatioSlider.value;
        }
        else
        {
            // Use received value from student and update local slider
            w = m_LastReceivedData.ratioValue;
            if (m_RatioSlider != null && Mathf.Abs(m_RatioSlider.value - w) > 0.01f)
            {
                m_RatioSlider.value = w;
            }
        }

        // Get local controller positions relative to camera offset
        Vector3 localLeftPos = m_CameraOffset.InverseTransformPoint(m_LocalLeftController.position);
        Quaternion localLeftRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalLeftController.rotation;
        Vector3 localRightPos = m_CameraOffset.InverseTransformPoint(m_LocalRightController.position);
        Quaternion localRightRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalRightController.rotation;

        // Foreign data is already relative to camera offset from student
        Vector3 foreignLeftPos = m_LastReceivedData.leftHand.position;
        Quaternion foreignLeftRot = m_LastReceivedData.leftHand.rotation;
        Vector3 foreignRightPos = m_LastReceivedData.rightHand.position;
        Quaternion foreignRightRot = m_LastReceivedData.rightHand.rotation;

        // Ensure quaternions are valid (not zero)
        if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
            localLeftRot = Quaternion.identity;
        if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
            localRightRot = Quaternion.identity;
        if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
            foreignLeftRot = Quaternion.identity;
        if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
            foreignRightRot = Quaternion.identity;

        // Blend relative positions and rotations - TEACHER perspective
        // When w=1 (slider to teacher), use more LOCAL. When w=0 (slider to student), use more FOREIGN
        Vector3 blendedLeftPos = Vector3.Lerp(foreignLeftPos, localLeftPos, w);
        Quaternion blendedLeftRot = Quaternion.Lerp(foreignLeftRot, localLeftRot, w);
        Vector3 blendedRightPos = Vector3.Lerp(foreignRightPos, localRightPos, w);
        Quaternion blendedRightRot = Quaternion.Lerp(foreignRightRot, localRightRot, w);

        // Apply blended hand offsets for visual alignment (always applied for calibration)
        // These offsets help align the blended hands with your local hands visually
        blendedLeftPos += m_BlendedLeftHandOffset;
        blendedRightPos += m_BlendedRightHandOffset;

        

        // Apply height adjustment from teacher's local slider to blended positions
        if (m_HeightAdjustmentSlider != null)
        {
            blendedLeftPos.y += m_HeightAdjustmentSlider.value;
            blendedRightPos.y += m_HeightAdjustmentSlider.value;
        }

        // Apply blended rotation offsets for visual alignment (always applied for calibration)
        Quaternion blendedLeftRotOffset = Quaternion.Euler(m_BlendedLeftHandRotationOffset);
        Quaternion blendedRightRotOffset = Quaternion.Euler(m_BlendedRightHandRotationOffset);
        blendedLeftRot = blendedLeftRot * blendedLeftRotOffset;
        blendedRightRot = blendedRightRot * blendedRightRotOffset;

        // Convert blended relative positions back to world space relative to teacher's camera
        Vector3 blendedLeftWorldPos = m_CameraOffset.TransformPoint(blendedLeftPos);
        Quaternion blendedLeftWorldRot = m_CameraOffset.rotation * blendedLeftRot;
        Vector3 blendedRightWorldPos = m_CameraOffset.TransformPoint(blendedRightPos);
        Quaternion blendedRightWorldRot = m_CameraOffset.rotation * blendedRightRot;

        // Set blended controllers (what teacher sees)
        // When teacher has full weight (w=1.0), disable blended hands since they'd just show local hands
        bool showBlendedHands = w < 0.99f; // Small threshold to account for floating point precision
        
        if (m_OutputLeftController != null)
        {
            m_OutputLeftController.gameObject.SetActive(showBlendedHands);
            if (showBlendedHands)
            {
                m_OutputLeftController.position = blendedLeftWorldPos;
                m_OutputLeftController.rotation = blendedLeftWorldRot;
            }
        }
        
        if (m_OutputRightController != null)
        {
            m_OutputRightController.gameObject.SetActive(showBlendedHands);
            if (showBlendedHands)
            {
                m_OutputRightController.position = blendedRightWorldPos;
                m_OutputRightController.rotation = blendedRightWorldRot;
            }
        }

        // Set foreign controllers relative to teacher's camera (same as student logic)
        if (m_ForeignLeftController)
        {
            // Apply foreign offsets to foreign positions and rotations
            Vector3 foreignLeftPosWithOffset = foreignLeftPos + m_ForeignLeftHandOffset;
            
            // Apply height adjustment from teacher's local slider
            if (m_HeightAdjustmentSlider != null)
            {
                foreignLeftPosWithOffset.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignLeftRotWithOffset = foreignLeftRot * Quaternion.Euler(m_ForeignLeftHandRotationOffset);
            
            Vector3 foreignLeftWorldPos = m_CameraOffset.TransformPoint(foreignLeftPosWithOffset);
            Quaternion foreignLeftWorldRot = m_CameraOffset.rotation * foreignLeftRotWithOffset;
            m_ForeignLeftController.position = foreignLeftWorldPos;
            m_ForeignLeftController.rotation = foreignLeftWorldRot;
        }

        if (m_ForeignRightController)
        {
            // Apply foreign offsets to foreign positions and rotations
            Vector3 foreignRightPosWithOffset = foreignRightPos + m_ForeignRightHandOffset;
            
            // Apply height adjustment from teacher's local slider
            if (m_HeightAdjustmentSlider != null)
            {
                foreignRightPosWithOffset.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignRightRotWithOffset = foreignRightRot * Quaternion.Euler(m_ForeignRightHandRotationOffset);
            
            Vector3 foreignRightWorldPos = m_CameraOffset.TransformPoint(foreignRightPosWithOffset);
            Quaternion foreignRightWorldRot = m_CameraOffset.rotation * foreignRightRotWithOffset;
            m_ForeignRightController.position = foreignRightWorldPos;
            m_ForeignRightController.rotation = foreignRightWorldRot;
        }
    }

    void UpdateStudent()
    {
        // Check if student is actively changing the slider (local control)
        bool isLocallyControlled = Mathf.Abs(m_RatioSlider.value - m_LastSentRatio) > 0.01f;
        
        float w;
        if (isLocallyControlled)
        {
            // Student is controlling - use local slider value
            w = m_RatioSlider.value;
        }
        else
        {
            // Use received value from teacher and update local slider
            w = m_LastReceivedData.ratioValue;
            if (m_RatioSlider != null && Mathf.Abs(m_RatioSlider.value - w) > 0.01f)
            {
                m_RatioSlider.value = w;
            }
        }

        // Get local controller positions relative to camera offset
        Vector3 localLeftPos = m_CameraOffset.InverseTransformPoint(m_LocalLeftController.position);
        Quaternion localLeftRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalLeftController.rotation;
        Vector3 localRightPos = m_CameraOffset.InverseTransformPoint(m_LocalRightController.position);
        Quaternion localRightRot = Quaternion.Inverse(m_CameraOffset.rotation) * m_LocalRightController.rotation;

        // Foreign data is already relative to camera offset from teacher
        Vector3 foreignLeftPos = m_LastReceivedData.leftHand.position;
        Quaternion foreignLeftRot = m_LastReceivedData.leftHand.rotation;
        Vector3 foreignRightPos = m_LastReceivedData.rightHand.position;
        Quaternion foreignRightRot = m_LastReceivedData.rightHand.rotation;

        // Ensure quaternions are valid (not zero)
        if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
            localLeftRot = Quaternion.identity;
        if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
            localRightRot = Quaternion.identity;
        if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
            foreignLeftRot = Quaternion.identity;
        if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
            foreignRightRot = Quaternion.identity;

        // Blend relative positions and rotations
        Vector3 blendedLeftPos = Vector3.Lerp(localLeftPos, foreignLeftPos, w);
        Quaternion blendedLeftRot = Quaternion.Lerp(localLeftRot, foreignLeftRot, w);
        Vector3 blendedRightPos = Vector3.Lerp(localRightPos, foreignRightPos, w);
        Quaternion blendedRightRot = Quaternion.Lerp(localRightRot, foreignRightRot, w);

        // Apply blended hand offsets for visual alignment (always applied for calibration)
        // These offsets help align the blended hands with your local hands visually
        blendedLeftPos += m_BlendedLeftHandOffset;
        blendedRightPos += m_BlendedRightHandOffset;

        

        // Apply height adjustment from student's local slider to blended positions
        if (m_HeightAdjustmentSlider != null)
        {
            blendedLeftPos.y += m_HeightAdjustmentSlider.value;
            blendedRightPos.y += m_HeightAdjustmentSlider.value;
        }

        // Apply blended rotation offsets for visual alignment (always applied for calibration)
        Quaternion blendedLeftRotOffset = Quaternion.Euler(m_BlendedLeftHandRotationOffset);
        Quaternion blendedRightRotOffset = Quaternion.Euler(m_BlendedRightHandRotationOffset);
        blendedLeftRot = blendedLeftRot * blendedLeftRotOffset;
        blendedRightRot = blendedRightRot * blendedRightRotOffset;

        // Convert blended relative positions back to world space relative to student's camera
        Vector3 blendedLeftWorldPos = m_CameraOffset.TransformPoint(blendedLeftPos);
        Quaternion blendedLeftWorldRot = m_CameraOffset.rotation * blendedLeftRot;
        Vector3 blendedRightWorldPos = m_CameraOffset.TransformPoint(blendedRightPos);
        Quaternion blendedRightWorldRot = m_CameraOffset.rotation * blendedRightRot;

        // Set blended controllers in world space
        m_OutputLeftController.position = blendedLeftWorldPos;
        m_OutputLeftController.rotation = blendedLeftWorldRot;
        m_OutputRightController.position = blendedRightWorldPos;
        m_OutputRightController.rotation = blendedRightWorldRot;

        // Set foreign controllers relative to student's camera
        if (m_ForeignLeftController)
        {
            // Apply foreign offsets to foreign positions and rotations
            Vector3 foreignLeftPosWithOffset = foreignLeftPos + m_ForeignLeftHandOffset;
            
            // Apply height adjustment from student's local slider
            if (m_HeightAdjustmentSlider != null)
            {
                foreignLeftPosWithOffset.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignLeftRotWithOffset = foreignLeftRot * Quaternion.Euler(m_ForeignLeftHandRotationOffset);
            
            Vector3 foreignLeftWorldPos = m_CameraOffset.TransformPoint(foreignLeftPosWithOffset);
            Quaternion foreignLeftWorldRot = m_CameraOffset.rotation * foreignLeftRotWithOffset;
            m_ForeignLeftController.position = foreignLeftWorldPos;
            m_ForeignLeftController.rotation = foreignLeftWorldRot;
        }

        if (m_ForeignRightController)
        {
            // Apply foreign offsets to foreign positions and rotations
            Vector3 foreignRightPosWithOffset = foreignRightPos + m_ForeignRightHandOffset;
            
            // Apply height adjustment from student's local slider
            if (m_HeightAdjustmentSlider != null)
            {
                foreignRightPosWithOffset.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignRightRotWithOffset = foreignRightRot * Quaternion.Euler(m_ForeignRightHandRotationOffset);
            
            Vector3 foreignRightWorldPos = m_CameraOffset.TransformPoint(foreignRightPosWithOffset);
            Quaternion foreignRightWorldRot = m_CameraOffset.rotation * foreignRightRotWithOffset;
            m_ForeignRightController.position = foreignRightWorldPos;
            m_ForeignRightController.rotation = foreignRightWorldRot;
        }
    }
}