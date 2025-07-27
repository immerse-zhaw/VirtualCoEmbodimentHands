# VR Hand Tracking Debugging Guide

## Quick Diagnostics Steps

### 1. Add Diagnostics Component
1. In your main scene, add the `HandTrackingDiagnostics` script to any GameObject
2. It will auto-find your HandJointDataSync and RoleSelector components

### 2. Run Initial Diagnostics
1. In the Inspector for HandTrackingDiagnostics, click "Run Full Diagnostics"
2. Check the Console for the detailed report
3. Look for any NULL or missing components

### 3. Test Hand Data Flow
1. Start the scene and select a role (Teacher/Student)
2. Wait for the system to initialize (look for "System Ready: True" in diagnostics)
3. Click "Test Hand Data Flow" in the Inspector
4. Check console for extraction and application test results

## Common Issues and Solutions

### Issue: Foreign hands not moving
**Symptoms:** Network connection works, data is being sent/received, but hands don't move

**Debugging Steps:**
1. Run diagnostics and check if all hand objects are found
2. Verify Camera Offset is not null (check console for "Camera offset: NULL")
3. Test data extraction and application using the test methods
4. Check if foreign hand GameObjects are active in the hierarchy

**Common Fixes:**
- Ensure foreign hand GameObjects are active
- Verify XRHandSkeletonDriver components are on foreign hands
- Check that joint dictionaries are populated (use "Force Joint Refresh")

### Issue: Camera Offset Problems
**Symptoms:** NullReferenceException in coordinate transformations

**Solutions:**
1. Ensure you have a GameObject named with "Camera" and "Offset" in the scene
2. The system will fallback to Camera.main if no offset is found
3. Check diagnostics for camera references

### Issue: No Hand Objects Found
**Symptoms:** HandJointDataSync reports empty hand object lists

**Solutions:**
1. Make sure hand prefabs are instantiated in the scene
2. Check that they contain XRHandSkeletonDriver components
3. Verify naming contains "Left"/"Right" and "Local"/"Foreign"/"Blended"
4. Use "Refresh Hand Objects" in RoleSelector inspector

## Debug Console Output Guide

### Normal Operation
```
[HandJointDataSync] System initialized successfully - Ready for networking
[HandJointDataSync] Teacher sent hand data - Left: True, Right: True
[HandJointDataSync] Student received hand data - Left: True, Right: True
[HandJointDataSync] Successfully applied 26 joint transforms
```

### Connection Issues
```
[HandJointDataSync] Failed to begin send - connection may not be ready
[ServerBehaviour] No clients connected to send data to
[ClientBehaviour] Not connected to server
```

### Data Issues
```
[HandJointDataSync] Cannot send data - system not initialized
[HandJointDataSync] No joints found for handedness: Left
[HandJointDataSync] Camera offset is null, using Camera.main fallback
```

## Manual Testing Checklist

### Before Networking
- [ ] HandTrackingDiagnostics shows all components found
- [ ] Hand objects are active in hierarchy
- [ ] XRHandSkeletonDriver components present on all hands
- [ ] Camera offset reference is valid
- [ ] Test data extraction works without errors

### During Networking
- [ ] Connection established successfully
- [ ] Data sending/receiving logged in console
- [ ] No null reference exceptions
- [ ] Foreign hand objects remain active
- [ ] Joint transforms being applied (check applied joint count)

### Performance Checks
- [ ] Frame rate stable
- [ ] No excessive debug logging (only every 2 seconds)
- [ ] Memory usage reasonable
- [ ] Network packet size appropriate

## Advanced Debugging

### Enable Continuous Diagnostics
Set `m_ContinuousDiagnostics = true` in HandTrackingDiagnostics to get periodic reports.

### Network Packet Analysis
Check the console for packet details:
- Packet size and timestamp
- Left/Right hand data presence
- Joint count per hand
- Coordinate transformation values

### Unity Profiler
Use Unity's Profiler to check:
- NetworkDriver performance
- Hand tracking system overhead
- Memory allocations in hand data processing

## Troubleshooting Steps

### Step 1: Basic Setup
1. Verify all required components are in scene
2. Check hand prefab structure and naming
3. Ensure XR systems are properly configured

### Step 2: System Initialization
1. Run diagnostics after scene start
2. Check if HandJointDataSync initializes properly
3. Verify joint dictionaries are populated

### Step 3: Network Testing
1. Test with both devices on same network
2. Check firewall settings (ports 7777, 8888)
3. Verify role selection works properly

### Step 4: Data Flow Testing
1. Use test methods to verify extraction
2. Check application of test data
3. Monitor console for data transmission logs

### Step 5: Coordinate System
1. Verify camera offset transform
2. Check world space coordinate conversion
3. Test with different hand positions

## Contact Points for Issues

If you continue having issues:
1. Run full diagnostics and copy console output
2. Check Unity Console for any red error messages
3. Verify network connectivity between devices
4. Test hand tracking works without networking first
