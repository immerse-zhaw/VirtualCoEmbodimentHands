using UnityEngine;
using UnityEngine.UI;
using Unity.Networking.Transport;
using UnityEngine.XR;

public class DataSync : MonoBehaviour
{
    // Replace InputActions with direct Transform references to XR controllers
    [SerializeField] Transform m_XRLeftController;  // Assign the actual left controller from XR Rig
    [SerializeField] Transform m_XRRightController; // Assign the actual right controller from XR Rig
    
    // Direct hand control transforms
    [SerializeField] Transform m_LeftHandTransform;    // The actual hand visuals that move
    [SerializeField] Transform m_RightHandTransform;   // The actual hand visuals that move
    [SerializeField] Transform m_ForeignLeftController;   // Shows remote user's controllers (teacher sees student, student sees teacher)
    [SerializeField] Transform m_ForeignRightController;  // Shows remote user's controllers
    [SerializeField] Slider m_RatioSlider;

    struct ControllerData
    {
        public float timestamp;
        public Vector3 leftPosition;
        public Quaternion leftRotation;
        public Vector3 rightPosition;
        public Quaternion rightRotation;
    }

    ControllerData m_LastControllerData;

    bool m_IsTeacher = false;

    // These store the current controller positions/rotations (like m_MousePosition in the mouse version)
    Vector3 m_LeftControllerPosition;
    Quaternion m_LeftControllerRotation;
    Vector3 m_RightControllerPosition;
    Quaternion m_RightControllerRotation;

    void OnEnable()
    {
        
    }

    void OnDisable()
    {
        
    }

    public void SetTeacher()
    {
        m_IsTeacher = true;
    }

    public void ReadData(Unity.Collections.DataStreamReader stream)
    {
        m_LastControllerData.timestamp = stream.ReadFloat();
        
        // Read left controller data
        m_LastControllerData.leftPosition.x = stream.ReadFloat();
        m_LastControllerData.leftPosition.y = stream.ReadFloat();
        m_LastControllerData.leftPosition.z = stream.ReadFloat();
        m_LastControllerData.leftRotation.x = stream.ReadFloat();
        m_LastControllerData.leftRotation.y = stream.ReadFloat();
        m_LastControllerData.leftRotation.z = stream.ReadFloat();
        m_LastControllerData.leftRotation.w = stream.ReadFloat();
        
        // Read right controller data
        m_LastControllerData.rightPosition.x = stream.ReadFloat();
        m_LastControllerData.rightPosition.y = stream.ReadFloat();
        m_LastControllerData.rightPosition.z = stream.ReadFloat();
        m_LastControllerData.rightRotation.x = stream.ReadFloat();
        m_LastControllerData.rightRotation.y = stream.ReadFloat();
        m_LastControllerData.rightRotation.z = stream.ReadFloat();
        m_LastControllerData.rightRotation.w = stream.ReadFloat();
    }

    public void SendData(NetworkDriver driver, NetworkConnection connection)
    {
        driver.BeginSend(connection, out var writer);
        writer.WriteFloat(Time.time);
        
        // Send current controller data (like sending mouse position)
        writer.WriteFloat(m_LeftControllerPosition.x);
        writer.WriteFloat(m_LeftControllerPosition.y);
        writer.WriteFloat(m_LeftControllerPosition.z);
        writer.WriteFloat(m_LeftControllerRotation.x);
        writer.WriteFloat(m_LeftControllerRotation.y);
        writer.WriteFloat(m_LeftControllerRotation.z);
        writer.WriteFloat(m_LeftControllerRotation.w);
        
        writer.WriteFloat(m_RightControllerPosition.x);
        writer.WriteFloat(m_RightControllerPosition.y);
        writer.WriteFloat(m_RightControllerPosition.z);
        writer.WriteFloat(m_RightControllerRotation.x);
        writer.WriteFloat(m_RightControllerRotation.y);
        writer.WriteFloat(m_RightControllerRotation.z);
        writer.WriteFloat(m_RightControllerRotation.w);
        
        driver.EndSend(writer);
    }

    void Update()
    {
        // Get current controller positions/rotations from XR Rig transforms
        if (m_XRLeftController != null)
        {
            m_LeftControllerPosition = m_XRLeftController.position;
            m_LeftControllerRotation = m_XRLeftController.rotation;
        }
        
        if (m_XRRightController != null)
        {
            m_RightControllerPosition = m_XRRightController.position;
            m_RightControllerRotation = m_XRRightController.rotation;
        }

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
        // Teacher sees their own natural movement
        if (m_LeftHandTransform != null)
        {
            m_LeftHandTransform.position = m_LeftControllerPosition;
            m_LeftHandTransform.rotation = m_LeftControllerRotation;
        }
        
        if (m_RightHandTransform != null)
        {
            m_RightHandTransform.position = m_RightControllerPosition;
            m_RightHandTransform.rotation = m_RightControllerRotation;
        }
        
        // Show student's hands as foreign controllers
        if (m_ForeignLeftController != null)
        {
            m_ForeignLeftController.gameObject.SetActive(true);
            m_ForeignLeftController.position = m_LastControllerData.leftPosition;
            m_ForeignLeftController.rotation = m_LastControllerData.leftRotation;
        }
        
        if (m_ForeignRightController != null)
        {
            m_ForeignRightController.gameObject.SetActive(true);
            m_ForeignRightController.position = m_LastControllerData.rightPosition;
            m_ForeignRightController.rotation = m_LastControllerData.rightRotation;
        }
    }

    void UpdateStudent()
    {
        // Validate quaternions - use identity if invalid
        Quaternion leftRot = m_LeftControllerRotation;
        Quaternion rightRot = m_RightControllerRotation;
        Quaternion foreignLeftRot = m_LastControllerData.leftRotation;
        Quaternion foreignRightRot = m_LastControllerData.rightRotation;

        if (leftRot.x == 0 && leftRot.y == 0 && leftRot.z == 0 && leftRot.w == 0)
            leftRot = Quaternion.identity;
        if (rightRot.x == 0 && rightRot.y == 0 && rightRot.z == 0 && rightRot.w == 0)
            rightRot = Quaternion.identity;
        if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
            foreignLeftRot = Quaternion.identity;
        if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
            foreignRightRot = Quaternion.identity;

        // Calculate averaged position between student's input and teacher's position
        float ratio = m_RatioSlider.value;
        
        Vector3 averagedLeftPos = Vector3.Lerp(m_LeftControllerPosition, m_LastControllerData.leftPosition, ratio);
        Quaternion averagedLeftRot = Quaternion.Lerp(leftRot, foreignLeftRot, ratio);
        Vector3 averagedRightPos = Vector3.Lerp(m_RightControllerPosition, m_LastControllerData.rightPosition, ratio);
        Quaternion averagedRightRot = Quaternion.Lerp(rightRot, foreignRightRot, ratio);

        // Student sees the averaged position as their "actual" hands
        if (m_LeftHandTransform != null)
        {
            m_LeftHandTransform.position = averagedLeftPos;
            m_LeftHandTransform.rotation = averagedLeftRot;
        }
        
        if (m_RightHandTransform != null)
        {
            m_RightHandTransform.position = averagedRightPos;
            m_RightHandTransform.rotation = averagedRightRot;
        }
        
        // Show teacher's hands as foreign controllers
        if (m_ForeignLeftController != null)
        {
            m_ForeignLeftController.gameObject.SetActive(true);
            m_ForeignLeftController.position = m_LastControllerData.leftPosition;
            m_ForeignLeftController.rotation = foreignLeftRot;
        }
        
        if (m_ForeignRightController != null)
        {
            m_ForeignRightController.gameObject.SetActive(true);
            m_ForeignRightController.position = m_LastControllerData.rightPosition;
            m_ForeignRightController.rotation = foreignRightRot;
        }
    }
}