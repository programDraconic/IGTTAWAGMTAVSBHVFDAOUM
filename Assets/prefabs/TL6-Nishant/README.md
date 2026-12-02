# Player Core Shrimp Prefab

Author: Nishant Patel · TL6

## Description

This prefab is a reusable 2D shrimp for the stress-test scene. The shrimp moves around the arena and bounces when it hits walls or other objects. Multiple copies can be spawned to see how the game's performance changes as more objects are added.

## Components

- **PlayerCoreStressBody:** controls movement, collision response and the Might calculation.
- **Rigidbody2D:** handles physics movement. It uses a Dynamic body with zero gravity and frozen rotation.
- **CircleCollider2D:** gives the shrimp a solid collision boundary.
- **SpriteRenderer:** displays the shrimp image on the child object named Shrimp visual.

## Features

- Spawn copies from the saved TL6_PlayerCore prefab.
- Switch between PercentModifier and FlatModifier. With base Might 10, the results are 12 and 15.
- Show the number of spawned objects and current FPS.
- Run a stress test that adds objects until FPS reaches half its starting value or the object limit is reached.
- Clear the spawned objects and start again.

## Requirements

The team Unity project with the TL6 scripts, prefab and shrimp sprite. Verified with Unity 6.5, version 6000.5.10f1.

## Setup

Choose **TL6 > Open Player Core Stress Scene**, then press Play. One shrimp appears automatically. Use **Spawn 10**, **Spawn 100**, **Switch modifier** and **Clear all** to demonstrate it. Use **Start test** to begin the FPS stress test.

## Demo video

[![Watch the Unity stress test](Media/PlayerCoreStressTest.jpg)](Media/PlayerCoreStressTest.mp4)

[Watch the stress-test recording](Media/PlayerCoreStressTest.mp4). This 18-second Unity Editor clip shows shrimp spawning and FPS sampling while the test runs.
