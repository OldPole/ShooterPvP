# Dual Strike: Flag & Frag – 2-Player PvP Shooter

I built **Dual Strike** as a real-time duel in Unity 3D with **Netcode for GameObjects** and **Unity Relay**. You can win by eliminating your opponent or by collecting three of the five flags and surviving the next 60 seconds.

The third flag changes the match. Until then, firing briefly gives away your position. Once the countdown starts, your opponent can track you on the minimap for the rest of the round. You have to decide whether to take the lead early or let the other player pick up the third flag and give away their location.

## Run in Unity

1. Clone this repository or download and extract the ZIP from GitHub.
2. In Unity Hub, choose **Add project from disk** and select the folder containing **Assets**, **Packages** and **ProjectSettings**.
3. Open it with **Unity 6000.6.5f1**. The first import requires internet access to download Unity packages.
4. The main scene should open on the first import. If you see an empty scene, choose **Game → Open Main Scene** or open [Demo.unity](Assets/SyntyStudios/PolygonAdventure/Scenes/Demo.unity) in the Project window.
5. Press **Play** to open the menu. Select **Host** on one device and enter its code under **Join** on the other. The round starts when both players connect.

### Test two players on one computer

In the Hierarchy, select **RelayManager** and enable **Local Test** in the Inspector before entering Play Mode. Save the scene and build a Windows player from **File → Build Profiles**. Start the build and enter Play Mode in the editor. Select **Host** in one window and **Join** in the other, enter **LOCAL** and press **Confirm**.

Local mode uses the loopback interface and requires no cloud credentials. Turn **Local Test** off and save before building for online play. Online sessions require a Unity Cloud project with Authentication and Relay available to your account. For an independent deployment, link your own project in **Project Settings → Services**.

## How I built it

### Multiplayer sessions

One player hosts a session and shares a join code. [RelayManager](Assets/Scripts/RelayManager.cs) handles anonymous Unity Authentication, Relay allocations and transport setup. [NetworkUI](Assets/Scripts/NetworkUI.cs) moves both players from the lobby into the match when the second player connects.

I also added a local test mode so I can run two clients on the same computer without a Relay allocation.

### Shared match state

[ObjectSpawner](Assets/Scripts/ObjectSpawner.cs) shuffles five flags and five supply pickups across ten spawn points. The host spawns them as network objects. [FlagPickup](Assets/Scripts/FlagPickup.cs) handles collection on the server and removes each collected flag from both players’ worlds.

[MainGameManager](Assets/Scripts/MainGameManager.cs) keeps each player's flag count, the remaining time and the game-over state in network variables. Both win conditions use the same end-of-match method, which sends the result to each player by RPC.

### Movement, combat and visibility

- [CharacterMovement](Assets/Scripts/CharacterMovement.cs) handles camera-relative movement, cursor-facing rotation and animation state. [ClientNetworkTransform](Assets/Scripts/ClientNetworkTransform.cs) lets the owning client drive its character's transform.
- [Shooting](Assets/Scripts/Shooting.cs) checks hits locally and uses RPCs to share tracers, impact effects and sound. [MinimapRegistrar](Assets/Scripts/MinimapRegistrar.cs) reveals the shooter's position for two seconds.
- [MiniMap](Assets/Scripts/MiniMap.cs) converts world positions into map coordinates and decides when to display the opponent. [ZombieWalk](Assets/Scripts/ZombieWalk.cs) adds patrolling enemies that can interrupt a duel.

## Controls

| Input | Action |
| --- | --- |
| WASD | Move relative to the camera |
| Mouse | Aim |
| Left mouse button | Hold to fire |
| Right mouse button | Hold and move the mouse to rotate the camera |

## Project structure

The Unity 6 project includes the scene, scripts, prefabs, meshes, materials, animation clips and audio. Gameplay scripts live in [Assets/Scripts](Assets/Scripts). The scene runs at 30 network ticks per second. Package versions are recorded in [Packages/manifest.json](Packages/manifest.json).

This version was restored from my Windows build. Some meshes were separated from static batches, and the original editor lighting cache was incomplete. The scene uses the recovered lighting and reflection data.

I’d welcome feedback on how the minimap reveal and the countdown affect the balance between the two win conditions.
