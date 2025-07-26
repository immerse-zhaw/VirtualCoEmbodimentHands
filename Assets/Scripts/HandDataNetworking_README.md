# Hand Joint Data Networking Setup Guide

## Overview
This system allows real-time hand joint data transmission between teacher and student in VR. The teacher's hand movements are sent to students, and students can see a blend of their own hands with the teacher's guidance.

## Quick Setup Steps

### 1. Add Required Components to Your Scene

#### A. HandJointDataSync Component
- Add `HandJointDataSync` script to any GameObject in your scene
- Enable "Auto Find Hand Objects" for automatic detection
- Or manually assign hand objects if you prefer manual setup

#### B. RoleSelector Component  
- Add `RoleSelector` script to any GameObject in your scene
- Assign the `HandJointDataSync` component to the "Hand Data Sync" field
- Assign UI elements (buttons, text, sliders) as needed

#### C. HandDataNetworkSetup Component (Optional but Recommended)
- Add `HandDataNetworkSetup` script to validate and auto-configure the system
- Enable "Auto Find Components" for automatic setup

### 2. Hand Object Requirements

The system needs these hand objects in your scene:
- **Local Hands**: The user's tracked hands (usually from XR Hand Tracking)
- **Foreign Hands**: Represents the other person's hands (teacher for student, student for teacher)
- **Blended Hands**: Combination of local and foreign hands (for students)

Each hand object must have:
- `XRHandSkeletonDriver` component
- All joint transforms properly configured

### 3. UI Setup

#### Required UI Elements:
- **Teacher Button**: Starts teacher mode
- **Student Button**: Starts student mode  
- **Status Text**: Shows connection status
- **Server Address Text**: Shows server IP (teacher only)

#### Optional UI Elements:
- **Blend Factor Slider**: Controls blending between local and foreign hands
- **IP Input Field**: Manual IP entry for students
- **Connect Button**: Manual connection for students

### 4. How It Works

#### Teacher Mode:
1. Starts a server on the local network
2. Broadcasts IP address to students
3. Sends hand joint data to all connected students
4. Sees only their own local hands

#### Student Mode:
1. Listens for teacher's broadcast
2. Connects to teacher's server automatically
3. Receives teacher's hand joint data
4. Sees blended hands (mix of their own + teacher's guidance)
5. Can adjust blend factor with slider

### 5. Data Flow

```
Teacher's Hands → HandJointDataSync (Teacher) → ServerBehaviour → Network
                                                                      ↓
Student's Hands → HandJointDataSync (Student) ← ClientBehaviour ← Network
                        ↓
                 Blended Hands (Visible to Student)
```

### 6. Configuration Options

#### HandJointDataSync Settings:
- **Auto Find Hand Objects**: Automatically detect hand objects in scene
- **Enable Debug Logging**: Show detailed logs for troubleshooting
- **Hand Object Search Interval**: How often to search for hands (if auto-find enabled)

#### Network Settings (in RoleSelector):
- **Server Message**: Broadcast identifier (default: "SERVER_IP")
- **Broadcast Port**: UDP port for discovery (default: 8888)
- **Server Port**: TCP port for data transmission (default: 7777)

### 7. Troubleshooting

#### "Hand objects not found"
- Ensure hand tracking is enabled in XR settings
- Check that hand objects have `XRHandSkeletonDriver` components
- Enable debug logging to see search details

#### "Connection failed"  
- Check that both devices are on the same network
- Verify firewall settings allow the configured ports
- Try manual IP connection if auto-discovery fails

#### "No hand data received"
- Ensure both teacher and student have hand tracking active
- Check that HandJointDataSync is properly initialized
- Verify hand objects are properly assigned

### 8. Script Dependencies

The system uses these main scripts:
- `HandJointDataSync.cs`: Core hand data extraction and application
- `HandJointData.cs`: Data structures and serialization
- `ServerBehaviour.cs`: Teacher/server networking 
- `ClientBehaviour.cs`: Student/client networking
- `RoleSelector.cs`: UI for choosing teacher/student role
- `HandDataNetworkSetup.cs`: Auto-configuration helper

All scripts are in the `VRHands.CoEmb` namespace.

## That's It!

The system is designed to work automatically once the components are added to your scene. The HandJointDataSync component will find hand objects automatically, and the networking will establish connections without manual configuration in most cases.
