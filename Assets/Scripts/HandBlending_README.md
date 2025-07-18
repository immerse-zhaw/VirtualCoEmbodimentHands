# VR Hand Blending System

This system provides a comprehensive solution for blending hand tracking data between local and foreign hands in Unity XR. The foreign hand remains static while the blended hand averages positions between the local and foreign hands at the joint level.

## Components Overview

### 1. HandBlender
- **Purpose**: Core hand processor that works at the XR subsystem level
- **Features**: 
  - Captures initial foreign hand poses
  - Applies root-level blending between local and foreign hands
  - Integrates with Unity's XR Hand Subsystem pipeline

### 2. HandJointBlender / RuntimeHandJointBlender
- **Purpose**: Transform-level joint blending after XRHandSkeletonDriver updates
- **Features**:
  - Joint-by-joint position and rotation blending
  - Freezes foreign hand at initial position
  - Works with XRHandSkeletonDriver transform hierarchy
  - **RuntimeHandJointBlender**: Automatically finds skeleton drivers at runtime

### 3. HandBlenderSetup / RuntimeHandBlenderSetup
- **Purpose**: Automated setup and configuration helper
- **Features**:
  - Automatically configures hand blending components
  - Manages references between hand prefabs
  - Provides easy-to-use interface for setup
  - **RuntimeHandBlenderSetup**: Automatically finds runtime-instantiated hands

### 4. HandBlenderUI
- **Purpose**: Runtime UI controls for testing and adjustment
- **Features**:
  - Slider for blend factor control
  - Toggle for enabling/disabling blending
  - Status display and reset functionality

## Setup Instructions

### For Runtime-Instantiated Hands (Recommended)
**Use this approach if your local hands are created at runtime by HandVisualizer (e.g., "RightHand(Clone)")**

1. Create an empty GameObject in your scene
2. Add the `RuntimeHandBlenderSetup` component to it
3. Configure the settings:
   - **Handedness**: Right or Left
   - **Blend Factor**: 0.5 for 50/50 blend
   - **Auto Setup**: Enable for automatic detection
4. Ensure you have your foreign and blended hand prefabs in the scene:
   - Foreign hand prefab (e.g., `ForeignRightArm`)
   - Blended hand prefab (e.g., `BlendedRightArm`)
5. The system will automatically:
   - Find the runtime-instantiated local hand
   - Locate your foreign and blended hand prefabs
   - Set up the complete blending system

### For Pre-Assigned Prefabs (Legacy)
**Use this approach if all your hands are prefabs assigned in the editor**

1. You need three hand prefabs:
   - **Local Hand**: Your actual tracked hand (e.g., `LocalRightArm.prefab`)
   - **Foreign Hand**: The remote/static hand (e.g., `ForeignRightArm.prefab`)
   - **Blended Hand**: The averaged result (e.g., `BlendedRightArm.prefab`)

2. Ensure each prefab has:
   - `XRHandTrackingEvents` component
   - `XRHandSkeletonDriver` component
   - Proper joint transform hierarchy

3. Scene Setup:
   - Create an empty GameObject in your scene
   - Add the `HandBlenderSetup` component to it
   - Assign your three hand prefabs to the setup component
   - Configure the handedness (Right/Left)
   - Set the initial blend factor (0.5 = 50/50 blend)

### Automatic Configuration
1. The system will automatically configure itself on Start if "Auto Setup" is enabled
2. Alternatively, use the context menu "Setup Hand Blending" in the editor
3. Or call `SetupHandBlending()` programmatically

### Step 4: Runtime Control (Optional)
1. Add UI elements for runtime control:
   - Slider for blend factor
   - Toggle for enable/disable
   - Button for resetting foreign hand
2. Add the `HandBlenderUI` component to manage these controls
3. Assign the UI references and HandBlenderSetup reference

## How It Works

### Foreign Hand Behavior
- The foreign hand captures its initial pose when first detected
- It remains frozen at this position throughout the session
- Can be reset to capture a new initial pose

### Local Hand Behavior
- Tracks the user's actual hand movements
- Provides real-time position and rotation data
- Serves as one end of the blending spectrum

### Blended Hand Behavior
- Averages positions between local and foreign hands
- Blend factor of 0.0 = fully local hand
- Blend factor of 0.5 = 50/50 average
- Blend factor of 1.0 = fully foreign hand
- Updates at both root and joint levels

### Processing Pipeline
1. **XR Hand Subsystem** provides raw tracking data
2. **HandBlender** processes at subsystem level (root poses)
3. **XRHandSkeletonDriver** updates transform hierarchy
4. **HandJointBlender** performs joint-level blending
5. **Rendered Result** displays the final blended hand

## Configuration Options

### HandBlender Settings
- `Handedness`: Which hand to process (Left/Right)
- `Blend Factor`: Interpolation factor (0-1)
- `Keep Foreign Hand Static`: Whether to freeze foreign hand
- `Enable Blending`: Master enable/disable switch

### HandJointBlender Settings
- `Blend Factor`: Joint-level interpolation factor
- `Freeze Foreign Hand`: Keep foreign hand at initial pose
- `Enable Joint Blending`: Enable joint-level processing
- `Debug Visualization`: Show gizmos for debugging

## API Reference

### Key Methods

#### HandBlenderSetup
```csharp
public void SetupHandBlending()           // Initialize the system
public void SetBlendFactor(float factor) // Set blend factor (0-1)
public void SetBlendingEnabled(bool enabled) // Enable/disable blending
public void ResetForeignHand()            // Reset foreign hand pose
```

#### HandBlender
```csharp
public float blendFactor { get; set; }    // Blend factor property
public bool enableBlending { get; set; }  // Enable/disable property
public void ResetForeignHandInitialization() // Reset foreign hand
public int GetForeignJointCount()         // Get number of foreign joints
```

#### HandJointBlender
```csharp
public float blendFactor { get; set; }    // Blend factor property
public bool enableJointBlending { get; set; } // Enable/disable property
public bool IsJointBlended(XRHandJointID jointID) // Check if joint is blended
```

## Troubleshooting

### Common Issues

1. **Foreign hand not freezing**
   - Check if `m_KeepForeignHandStatic` is enabled
   - Ensure foreign hand initialization completed
   - Verify joint transforms are properly mapped

2. **Blending not working**
   - Confirm all three hand prefabs are assigned
   - Check if XRHandSkeletonDriver components are present
   - Verify XR Hand Subsystem is running

3. **Incorrect joint mapping**
   - Use "Reinitialize Joint Mappings" context menu
   - Check console for mapping errors
   - Ensure joint transform references are correct

### Debug Features

1. **Enable Debug Logging**: Set `m_EnableDebugLogging` to true
2. **Visual Gizmos**: Enable `m_EnableDebugVisualization` in HandJointBlender
3. **Context Menu Commands**: Use editor context menus for testing
4. **Status Display**: Use HandBlenderUI for runtime status

## Performance Considerations

- The system processes hand data every frame
- Joint-level blending has O(n) complexity where n = number of joints
- Foreign hand pose storage is minimal (cached once)
- Consider disabling blending when not needed to save performance

## Extensions

### Custom Blending Algorithms
Extend `HandBlender` or `HandJointBlender` to implement:
- Non-linear blending curves
- Gesture-based blending
- Time-based blending animations
- Multiple foreign hand support

### Network Integration
The system is designed to work with:
- Mirror Networking
- Photon PUN
- Custom networking solutions
- Local multiplayer setups

## Requirements

- Unity 2022.3 or later
- XR Hands package (com.unity.xr.hands)
- XR Interaction Toolkit (recommended)
- A compatible XR platform (Meta Quest, etc.)

## License

This system is part of the VR_Hands_CoEmb project and follows the project's licensing terms.
