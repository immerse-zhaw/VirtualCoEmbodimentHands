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
    [SerializeField] Vector3 m_BlendedLeftHandOffset = new Vector3(0.017656594514846803f, 1.3973441123962403f, -7.541669845581055f);
    [SerializeField] Vector3 m_BlendedRightHandOffset = new Vector3(0.10000000149011612f, 1.3963439464569092f, -7.619999885559082f);
    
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
        driver.BeginSend(connection, out var writer);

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

        // Send control values (only teacher sends ratio)
        writer.WriteFloat(m_IsTeacher ? m_RatioSlider.value : 0f);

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
        // Teacher sees their own BLENDED hands (blend of teacher + student with teacher-controlled ratio)
        float w = m_RatioSlider.value;
        
        // Debug: Show current weight/ratio
        Debug.Log($"[TEACHER] Ratio Weight: {w:F3} (1.0 = full teacher, 0.0 = full student)");

        // Use direct world positions since controllers are already in correct coordinate space
        Vector3 localLeftPos = m_LocalLeftController.position;
        Quaternion localLeftRot = m_LocalLeftController.rotation;
        Vector3 localRightPos = m_LocalRightController.position;
        Quaternion localRightRot = m_LocalRightController.rotation;

        Vector3 blendedLeftPos, blendedRightPos;
        Quaternion blendedLeftRot, blendedRightRot;

        if (w >= 0.99f) // Essentially full teacher - use local positions directly, no blending
        {
            blendedLeftPos = localLeftPos;
            blendedLeftRot = localLeftRot;
            blendedRightPos = localRightPos;
            blendedRightRot = localRightRot;
            
            Debug.Log("[TEACHER] Using direct local positions (no blending)");
        }
        else
        {
            // Only do coordinate transformations and blending if we actually need to blend
            Vector3 foreignLeftPos = m_CameraOffset.TransformPoint(m_LastReceivedData.leftHand.position);
            Quaternion foreignLeftRot = m_CameraOffset.rotation * m_LastReceivedData.leftHand.rotation;
            Vector3 foreignRightPos = m_CameraOffset.TransformPoint(m_LastReceivedData.rightHand.position);
            Quaternion foreignRightRot = m_CameraOffset.rotation * m_LastReceivedData.rightHand.rotation;

            // Ensure quaternions are valid (not zero)
            if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
                localLeftRot = Quaternion.identity;
            if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
                localRightRot = Quaternion.identity;
            if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
                foreignLeftRot = Quaternion.identity;
            if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
                foreignRightRot = Quaternion.identity;

            // Blend world positions and rotations
            blendedLeftPos = Vector3.Lerp(foreignLeftPos, localLeftPos, w);
            blendedLeftRot = Quaternion.Lerp(foreignLeftRot, localLeftRot, w);
            blendedRightPos = Vector3.Lerp(foreignRightPos, localRightPos, w);
            blendedRightRot = Quaternion.Lerp(foreignRightRot, localRightRot, w);

            // Apply blended hand offsets when blending
            float studentInfluence = 1.0f - w;
            blendedLeftPos += m_BlendedLeftHandOffset * studentInfluence;
            blendedRightPos += m_BlendedRightHandOffset * studentInfluence;

            // Apply blended rotation offsets when blending
            Quaternion blendedLeftRotOffset = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(m_BlendedLeftHandRotationOffset), studentInfluence);
            Quaternion blendedRightRotOffset = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(m_BlendedRightHandRotationOffset), studentInfluence);
            blendedLeftRot = blendedLeftRot * blendedLeftRotOffset;
            blendedRightRot = blendedRightRot * blendedRightRotOffset;
            
            Debug.Log($"[TEACHER] Blending with student data (w={w:F3})");
        }

        // Apply height adjustment (this is the only offset that should be applied when w=1.0)
        if (m_HeightAdjustmentSlider != null)
        {
            blendedLeftPos.y += m_HeightAdjustmentSlider.value;
            blendedRightPos.y += m_HeightAdjustmentSlider.value;
        }

        // Set blended controllers directly in world space
        m_OutputLeftController.position = blendedLeftPos;
        m_OutputLeftController.rotation = blendedLeftRot;
        m_OutputRightController.position = blendedRightPos;
        m_OutputRightController.rotation = blendedRightRot;
    }

    void UpdateStudent()
    {
        // Use the ratio value received from teacher
        float w = m_LastReceivedData.ratioValue;
        
        // Use direct world positions since controllers are already in correct coordinate space
        Vector3 localLeftPos = m_LocalLeftController.position;
        Quaternion localLeftRot = m_LocalLeftController.rotation;
        Vector3 localRightPos = m_LocalRightController.position;
        Quaternion localRightRot = m_LocalRightController.rotation;

        // Convert received relative positions back to world space using current camera position
        Vector3 foreignLeftPos = m_CameraOffset.TransformPoint(m_LastReceivedData.leftHand.position);
        Quaternion foreignLeftRot = m_CameraOffset.rotation * m_LastReceivedData.leftHand.rotation;
        Vector3 foreignRightPos = m_CameraOffset.TransformPoint(m_LastReceivedData.rightHand.position);
        Quaternion foreignRightRot = m_CameraOffset.rotation * m_LastReceivedData.rightHand.rotation;

        // Ensure quaternions are valid (not zero)
        if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
            localLeftRot = Quaternion.identity;
        if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
            localRightRot = Quaternion.identity;
        if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
            foreignLeftRot = Quaternion.identity;
        if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
            foreignRightRot = Quaternion.identity;

        // Blend world positions and rotations
        Vector3 blendedLeftPos = Vector3.Lerp(localLeftPos, foreignLeftPos, w);
        Quaternion blendedLeftRot = Quaternion.Lerp(localLeftRot, foreignLeftRot, w);
        Vector3 blendedRightPos = Vector3.Lerp(localRightPos, foreignRightPos, w);
        Quaternion blendedRightRot = Quaternion.Lerp(localRightRot, foreignRightRot, w);

        // Apply blended hand offsets proportional to teacher influence
        // When w=0 (full student), no offsets. When w=1 (full teacher), full offsets.
        blendedLeftPos += m_BlendedLeftHandOffset * w;
        blendedRightPos += m_BlendedRightHandOffset * w;

        // Apply height adjustment from student's local slider to blended positions
        if (m_HeightAdjustmentSlider != null)
        {
            blendedLeftPos.y += m_HeightAdjustmentSlider.value;
            blendedRightPos.y += m_HeightAdjustmentSlider.value;
        }

        // Apply blended rotation offsets proportional to teacher influence
        Quaternion blendedLeftRotOffset = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(m_BlendedLeftHandRotationOffset), w);
        Quaternion blendedRightRotOffset = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(m_BlendedRightHandRotationOffset), w);
        blendedLeftRot = blendedLeftRot * blendedLeftRotOffset;
        blendedRightRot = blendedRightRot * blendedRightRotOffset;

        // Set blended controllers directly in world space
        m_OutputLeftController.position = blendedLeftPos;
        m_OutputLeftController.rotation = blendedLeftRot;
        m_OutputRightController.position = blendedRightPos;
        m_OutputRightController.rotation = blendedRightRot;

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
            
            m_ForeignLeftController.position = foreignLeftPosWithOffset;
            m_ForeignLeftController.rotation = foreignLeftRotWithOffset;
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
            
            m_ForeignRightController.position = foreignRightPosWithOffset;
            m_ForeignRightController.rotation = foreignRightRotWithOffset;
        }
    }
}