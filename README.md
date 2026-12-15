# Dual Strike: Flag & Frag – 2-Player PvP Shooter

I built **Dual Strike** as a real-time duel in Unity 3D with **Netcode for GameObjects** and **Unity Relay**. You can win by eliminating your opponent or by collecting three of the five flags and surviving the next 60 seconds.

The third flag changes the match. Until then, firing briefly gives away your position. Once the countdown starts, your opponent can track you on the minimap for the rest of the round. You have to decide whether to take the lead early or let the other player pick up the third flag and give away their location.

## How I built it

### Multiplayer sessions

One player hosts a session and shares a join code. [RelayManager](Scripts/RelayManager.cs) handles anonymous Unity Authentication, Relay allocations and transport setup. [NetworkUI](Scripts/NetworkUI.cs) moves both players from the lobby into the match when the second player connects.

I also added a local test mode so I can run two clients on the same computer without a Relay allocation.

### Shared match state

[ObjectSpawner](Scripts/ObjectSpawner.cs) shuffles five flags and five supply pickups across ten spawn points. The host spawns them as network objects. [FlagPickup](Scripts/FlagPickup.cs) handles collection on the server and removes each collected flag from both players’ worlds.

[MainGameManager](Scripts/MainGameManager.cs) keeps each player's flag count, the remaining time and the game-over state in network variables. Both win conditions use the same end-of-match method, which sends the result to each player by RPC.

### Movement, combat and visibility

- [CharacterMovement](Scripts/CharacterMovement.cs) handles camera-relative movement, cursor-facing rotation and animation state. [ClientNetworkTransform](Scripts/ClientNetworkTransform.cs) lets the owning client drive its character's transform.
- [Shooting](Scripts/Shooting.cs) checks hits locally and uses RPCs to share tracers, impact effects and sound. [MinimapRegistrar](Scripts/MinimapRegistrar.cs) reveals the shooter's position for two seconds.
- [MiniMap](Scripts/MiniMap.cs) converts world positions into map coordinates and decides when to display the opponent. [ZombieWalk](Scripts/ZombieWalk.cs) adds patrolling enemies that can interrupt a duel.

## Controls

| Input | Action |
| --- | --- |
| WASD | Move relative to the camera |
| Mouse | Aim |
| Left mouse button | Hold to fire |
| Right mouse button | Hold and move the mouse to rotate the camera |

## Source code

This repository contains the gameplay scripts for the Unity 6 version. The project uses C#, Netcode for GameObjects, Unity Transport, Unity Multiplayer Services, Cinemachine and Unity UI. The scene runs at 30 network ticks per second.

The Unity scenes, prefabs, service configuration and third-party assets are excluded. Running the game requires the full Unity project.

I’d welcome feedback on how the minimap reveal and the countdown affect the balance between the two win conditions.
