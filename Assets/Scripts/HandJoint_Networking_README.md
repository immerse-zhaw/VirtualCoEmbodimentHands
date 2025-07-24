# Hand Joint Networking System

This enhanced networking system extends the original VR hand blending project to support full hand joint data transmission between teacher and student devices.

## Overview

The system provides two modes of operation:
1. **Legacy Mode**: Transmits only controller position/rotation data (original behavior)
2. **Hand Joint Mode**: Transmits detailed hand joint data for each finger and palm joint

## Key Components

### Core Scripts

#### 1. `HandJointData.cs`
- **Purpose**: Data structures for network transmission of hand joint information
- **Key Structures**:
  - `HandJointData`: Individual joint position/rotation/ID
  - `HandData`: Complete hand data with all joints
  - `HandNetworkPacket`: Network packet containing both hands
  - `HandDataSerializer`: Utilities for serializing/deserializing hand data

#### 2. `HandJointDataSync.cs`
- **Purpose**: Manages hand joint data extraction and network transmission
- **Features**:
  - Extracts joint data from local hands for transmission
  - Applies received joint data to foreign hands
  - Integrates with `RuntimeHandJointBlender` for seamless blending
  - Supports camera-relative coordinate transformation

#### 3. `EnhancedServerBehaviour.cs`
- **Purpose**: Enhanced server (teacher) that supports both sync modes
- **Features**:
  - Maintains backward compatibility with legacy `DataSync`
  - Supports new hand joint data transmission
  - Runtime switching between sync modes

#### 4. `EnhancedClientBehaviour.cs`
- **Purpose**: Enhanced client (student) that supports both sync modes
- **Features**:
  - Receives either legacy controller or hand joint data
  - Applies received data to appropriate components
  - Runtime switching between sync modes

#### 5. `NetworkHandJointManager.cs`
- **Purpose**: High-level manager for the entire networking system
- **Features**:
  - Unified setup for both teacher and student modes
  - UI management and configuration
  - Debug and monitoring capabilities

### Integration Scripts

#### Updated `RuntimeHandJointBlender.cs`
- Added methods for direct network data integration:
  - `SetForeignHandData()`: Apply received network data to foreign hands
  - `GetLocalHandJointData()`: Extract local hand data for transmission

## How It Works

### Teacher (Server) Side
1. **Data Extraction**: `HandJointDataSync` extracts joint positions/rotations from local hands
2. **Coordinate Transformation**: Converts world coordinates to camera-relative coordinates
3. **Serialization**: `HandDataSerializer` packs data into network-efficient format
4. **Transmission**: `EnhancedServerBehaviour` sends data to all connected students

### Student (Client) Side
1. **Reception**: `EnhancedClientBehaviour` receives network packets
2. **Deserialization**: `HandDataSerializer` unpacks hand joint data
3. **Coordinate Transformation**: Converts camera-relative coordinates back to world space
4. **Application**: `HandJointDataSync` applies data to foreign hand joints
5. **Blending**: `RuntimeHandJointBlender` blends local and foreign hands

## Setup Instructions

### 1. Basic Setup
1. Add `NetworkHandJointManager` to your scene
2. Assign all required components:
   - `EnhancedServerBehaviour` and `EnhancedClientBehaviour`
   - `HandJointDataSync` (for new mode)
   - `DataSync` (for legacy compatibility)
   - UI elements (buttons, text, sliders)

### 2. Hand Object Assignment
In `HandJointDataSync`, assign:
- **Local Hand Objects**: Your actual tracked hands
- **Foreign Hand Objects**: Hands that will show remote user's data
- **Blended Hand Objects**: Hands that show the blended result
- **Hand Joint Blenders**: `RuntimeHandJointBlender` components for each hand

### 3. Network Configuration
Configure in `NetworkHandJointManager`:
- **Server Message**: Unique identifier for your session
- **Broadcast Port**: Port for server discovery
- **Server Port**: Port for data transmission
- **Use Hand Joint Sync**: Enable/disable new hand joint mode

## Data Flow Architecture

```
TEACHER SIDE:
Local Hands → HandJointDataSync → EnhancedServerBehaviour → Network

STUDENT SIDE:
Network → EnhancedClientBehaviour → HandJointDataSync → Foreign Hands
                                                         ↓
Local Hands ←→ RuntimeHandJointBlender ←→ Foreign Hands → Blended Hands
```

## Key Features

### 1. Dual Mode Support
- **Legacy Mode**: Compatible with existing controller-only setups
- **Hand Joint Mode**: Full finger-level hand tracking transmission

### 2. Rotation-Only Blending
- Wrist position/rotation blended for overall hand placement
- Finger joints blend only rotations to preserve hand structure
- Prevents hand deformation when hands are in different orientations

### 3. Network Efficiency
- Optimized data structures for minimal bandwidth usage
- Camera-relative coordinates reduce data size
- Compression-friendly serialization format

### 4. Real-time Performance
- Efficient joint data extraction and application
- Minimal latency between data capture and display
- Smooth blending without frame drops

## Configuration Options

### HandJointDataSync Settings
- **Blend Factor Slider**: Controls local/foreign hand blending ratio
- **Enable Debug Logging**: Shows detailed networking information

### RuntimeHandJointBlender Settings
- **Use Rotation-Only Blending**: Prevents hand deformation (recommended)
- **Freeze Foreign Hand**: Locks foreign hand at initial pose
- **Blend Factor**: Local to foreign blending ratio

## Debug Features

### Context Menu Commands
- **Log System Status**: Shows initialization and joint counts
- **Test Data Extraction**: Verifies hand data capture
- **Toggle Sync Mode**: Switch between legacy and hand joint modes

### Runtime Monitoring
- Connection status display
- Data transmission indicators
- Joint mapping verification

## Troubleshooting

### Common Issues

1. **No Hand Data Transmission**
   - Verify `HandJointDataSync` components are assigned
   - Check that skeleton drivers are found and initialized
   - Ensure `Use Hand Joint Sync` is enabled

2. **Hand Deformation**
   - Enable `Use Rotation-Only Blending` in `RuntimeHandJointBlender`
   - Check coordinate transformation settings
   - Verify camera offset reference is correct

3. **Network Connection Issues**
   - Check firewall settings for specified ports
   - Verify IP addresses and network connectivity
   - Test with legacy mode first to isolate issues

### Debug Tools
- Use context menu commands for detailed status information
- Enable debug logging for network transmission details
- Monitor Unity console for initialization warnings

## Backward Compatibility

The system maintains full backward compatibility with the original controller-only system:
- Existing `DataSync` components continue to work
- Legacy mode provides identical functionality
- Gradual migration path available

## Performance Considerations

- **Bandwidth**: Hand joint mode uses ~10x more data than legacy mode
- **CPU**: Joint data processing adds minimal overhead
- **Memory**: Efficient data structures minimize allocation
- **Latency**: Optimized for real-time performance

## Future Enhancements

Possible extensions:
- Hand gesture recognition and transmission
- Compression algorithms for bandwidth optimization
- Multiple student support with different blend factors
- Recording and playback of hand motion data
