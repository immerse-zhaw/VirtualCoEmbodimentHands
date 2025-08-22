# Virtual Co-Embodiment (Hand Tracking)

Virtual Co-Embodiment (Hand Tracking) is a Unity project that enables a teacher and one or more students to connect and interact with shared hand models in real time using Oculus Quest hand tracking.

## Overview

Both teacher and student see their own hands animated locally. Their hand motion is transmitted over the network, allowing each participant to view:

- **Local Hands:** Your own tracked hands.
- **Foreign Hands:** The other participant’s hands.
- **Blended Hands:** An averaged co-embodied hand combining teacher and student input.

A slider controls the contribution of the student and teacher to the blended hands.

## Features

- Real-time hand tracking and animation with Oculus Quest.
- Low-latency networked hand synchronization.
- Visual differentiation of local, remote, and blended hands.
- Runtime controls for blending and hand visibility.
