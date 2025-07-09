using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Collections;
using UnityEngine.UI;
using Unity.Networking.Transport;
using UnityEngine.XR;

public class DataSync : MonoBehaviour
{

    [SerializeField] Transform m_LeftControllerTransform;
    [SerializeField] Transform m_RightControllerTransform;
    [SerializeField] Transform m_ForeignLeftController;
    [SerializeField] Transform m_ForeignRightController;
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

    // Controller input actions
    private InputAction m_LeftControllerPosition;
    private InputAction m_LeftControllerRotation;
    private InputAction m_RightControllerPosition;
    private InputAction m_RightControllerRotation;

    void Awake()
    {
        // Initialize input actions for VR controllers
        m_LeftControllerPosition = new InputAction(binding: "<XRController>{LeftHand}/devicePosition");
        m_LeftControllerRotation = new InputAction(binding: "<XRController>{LeftHand}/deviceRotation");
        m_RightControllerPosition = new InputAction(binding: "<XRController>{RightHand}/devicePosition");
        m_RightControllerRotation = new InputAction(binding: "<XRController>{RightHand}/deviceRotation");
    }

    void OnEnable()
    {
        m_LeftControllerPosition.Enable();
        m_LeftControllerRotation.Enable();
        m_RightControllerPosition.Enable();
        m_RightControllerRotation.Enable();
    }

    void OnDisable()
    {
        m_LeftControllerPosition.Disable();
        m_LeftControllerRotation.Disable();
        m_RightControllerPosition.Disable();
        m_RightControllerRotation.Disable();
    }

    public void SetTeacher()
    {
        m_IsTeacher = true;
    }

    public void ReadData(DataStreamReader stream)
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
        
        // Get current controller positions and rotations
        Vector3 leftPos = m_LeftControllerPosition.ReadValue<Vector3>();
        Quaternion leftRot = m_LeftControllerRotation.ReadValue<Quaternion>();
        Vector3 rightPos = m_RightControllerPosition.ReadValue<Vector3>();
        Quaternion rightRot = m_RightControllerRotation.ReadValue<Quaternion>();
        
        // Send left controller data
        writer.WriteFloat(leftPos.x);
        writer.WriteFloat(leftPos.y);
        writer.WriteFloat(leftPos.z);
        writer.WriteFloat(leftRot.x);
        writer.WriteFloat(leftRot.y);
        writer.WriteFloat(leftRot.z);
        writer.WriteFloat(leftRot.w);
        
        // Send right controller data
        writer.WriteFloat(rightPos.x);
        writer.WriteFloat(rightPos.y);
        writer.WriteFloat(rightPos.z);
        writer.WriteFloat(rightRot.x);
        writer.WriteFloat(rightRot.y);
        writer.WriteFloat(rightRot.z);
        writer.WriteFloat(rightRot.w);
        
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
        // Update controller transforms with current VR controller data
        if (m_LeftControllerTransform != null)
        {
            m_LeftControllerTransform.position = m_LeftControllerPosition.ReadValue<Vector3>();
            m_LeftControllerTransform.rotation = m_LeftControllerRotation.ReadValue<Quaternion>();
        }
        
        if (m_RightControllerTransform != null)
        {
            m_RightControllerTransform.position = m_RightControllerPosition.ReadValue<Vector3>();
            m_RightControllerTransform.rotation = m_RightControllerRotation.ReadValue<Quaternion>();
        }
    }

    void UpdateStudent()
    {
        // Get current local controller data
        Vector3 localLeftPos = m_LeftControllerPosition.ReadValue<Vector3>();
        Quaternion localLeftRot = m_LeftControllerRotation.ReadValue<Quaternion>();
        Vector3 localRightPos = m_RightControllerPosition.ReadValue<Vector3>();
        Quaternion localRightRot = m_RightControllerRotation.ReadValue<Quaternion>();
        
        // Validate quaternions - use identity if invalid (just so we do not get errors when controllers are not connected)
        if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
            localLeftRot = Quaternion.identity;
        if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
            localRightRot = Quaternion.identity;
        if (m_LastControllerData.leftRotation.x == 0 && m_LastControllerData.leftRotation.y == 0 && 
            m_LastControllerData.leftRotation.z == 0 && m_LastControllerData.leftRotation.w == 0)
            m_LastControllerData.leftRotation = Quaternion.identity;
        if (m_LastControllerData.rightRotation.x == 0 && m_LastControllerData.rightRotation.y == 0 && 
            m_LastControllerData.rightRotation.z == 0 && m_LastControllerData.rightRotation.w == 0)
            m_LastControllerData.rightRotation = Quaternion.identity;
        
        // Interpolate between local and foreign controller data based on ratio slider
        float ratio = m_RatioSlider.value;
        
        // Update left controller
        if (m_LeftControllerTransform != null)
        {
            Vector3 newLeftPos = Vector3.Lerp(localLeftPos, m_LastControllerData.leftPosition, ratio);
            Quaternion newLeftRot = Quaternion.Lerp(localLeftRot, m_LastControllerData.leftRotation, ratio);
            m_LeftControllerTransform.position = newLeftPos;
            m_LeftControllerTransform.rotation = newLeftRot;
        }
        
        // Update right controller
        if (m_RightControllerTransform != null)
        {
            Vector3 newRightPos = Vector3.Lerp(localRightPos, m_LastControllerData.rightPosition, ratio);
            Quaternion newRightRot = Quaternion.Lerp(localRightRot, m_LastControllerData.rightRotation, ratio);
            m_RightControllerTransform.position = newRightPos;
            m_RightControllerTransform.rotation = newRightRot;
        }
        
        // Update foreign controller transforms to show remote user's controllers
        if (m_ForeignLeftController != null)
        {
            m_ForeignLeftController.position = m_LastControllerData.leftPosition;
            m_ForeignLeftController.rotation = m_LastControllerData.leftRotation;
        }
        
        if (m_ForeignRightController != null)
        {
            m_ForeignRightController.position = m_LastControllerData.rightPosition;
            m_ForeignRightController.rotation = m_LastControllerData.rightRotation;
        }
    }
}