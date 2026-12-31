# Capture the Flag

A 3D multiplayer capture the flag shooter made in Unity. Two teams, red and blue, fight across two maps. Take the enemy flag back to your base to score. The first team to 10 points moves everyone on to the second map.

**My main work on this project was the networking and the bullet recognition (hit detection).**

[Watch the demo video](https://ctl2.uwindsor.ca/vidlinks/3DAC6A56B67625DE.html)

## Screenshots

| | |
|---|---|
| ![Start menu with options to host or join a game](Screenshots/menu.jpg) | ![Level 1, the walled arena](Screenshots/level-1-arena.jpg) |
| Start menu | Level 1: the arena |
| ![The blue team's flag at its base](Screenshots/blue-flag.jpg) | ![Level 2, islands on water around a tower](Screenshots/level-2-islands.jpg) |
| The blue flag at its base | Level 2: the islands |

## My contributions

### Networking

The game uses [Mirror](https://mirror-networking.gitbook.io/docs/), with one player hosting and the others joining by address.

- **Connections:** the host runs the server and plays at the same time. Traffic goes over Mirror's KCP transport on port 7777.
- **Player movement:** each player controls only their own character. `NetworkTransform` sends its position to everyone else 20 times a second.
- **Local and remote players:** input, camera and HUD run only for the local player. Other players are moved to a separate `RemotePlayer` layer.
- **Player registry:** `GameManager` stores every player under their network ID, so the server can find exactly who was hit.
- **Teams:** players are split between red and blue automatically, based on their network ID.
- **Changing maps:** when a team reaches 10 points, the server moves everyone to the next level.

### Bullet recognition

Most weapons use raycasts, so shots land instantly. Each hit then goes through the server:

1. The shooter's game casts a ray from the centre of their camera.
2. If the ray hits an object tagged `Player`, a hit marker appears and the client sends a `[Command]` with the target's ID and the weapon's damage.
3. The server looks up the target in `GameManager`.
4. The server sends a `[ClientRpc]`, so the target loses the same amount of health on every screen.

| Weapon | How it hits | Rays per shot | Damage per ray | Range |
|---|---|---|---|---|
| Power Blaster | Raycast | 1 | 10 | 200 |
| Shotgun | Raycast | 10 | 10 | 20 |
| Railgun | Raycast | 10 | 5 | 300 |
| Rocket Launcher | Physics projectile | – | – | – |

The rocket launcher fires a networked physics object that is destroyed when it hits something.

### Main scripts

| Script | What it does |
|---|---|
| `PlayerShoot.cs` | Firing, raycasts, hit markers, reloading and sending hits to the server |
| `Player.cs` | Health, damage, death, respawning and team setup |
| `GameManager.cs` | Player registry and team assignment |
| `playerMovement/PlayerController.cs` | Local player movement, and separating local from remote players |
| `Guns/DestroyBullet.cs` | Removing projectiles on impact |

These are in `CaptureTheFlagGame-main/Project-21-master/Project-21/Assets/Scripts`.

## Other features

- Four classes: Assault, Tank, Sniper and Spy, with different amounts of health
- Weapon, health and ammo pickups that respawn
- Two maps: a walled arena, and islands on water with moving elevators

## Running the game

You need **Unity 2020.3.18f1**. Mirror 53.0.0 is already included.

1. Clone this repository.
2. In Unity Hub, open `CaptureTheFlagGame-main/Project-21-master/Project-21`.
3. Open `Assets/Scenes/Level1` and press **Play**.
4. Start as the host.

To add a second player, build the game and run it as well. Join using `localhost` on the same computer, or the host's IP address on the same network.

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look |
| Left click | Fire |
| Space | Jump |
| Left Shift | Sprint |
| Z | Change class |

## Known limitations

- Rockets don't deal damage yet, and other players only see the ones the host fires.
- Hits are detected on the shooter's computer and the server trusts them, so there is no cheat protection.

## Built with

- Unity 2020.3 and C#
- [Mirror Networking](https://github.com/MirrorNetworking/Mirror)
