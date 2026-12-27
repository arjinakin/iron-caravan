# Iron Caravan

A 3D low-poly railway, trading and adventure game set in an alternate 1887. You drive the locomotive "Black Devotion" from the workshop to the market town: carry passengers and goods, repair a bridge, survive bandits and a storm, sort your wagons and sell your cargo.

Behind every mechanic there is a hand-written data structure or algorithm. The in-game text is Turkish.

**Engine:** Unity 6000.7.0f1, URP, C# · **Platform:** Windows PC (Steam Deck planned)

Made with the help of an AI assistant (code, models and sounds). Game idea, design decisions and testing directed by me.

## How to run

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` before cloning. Models, images and sounds are stored with it.
2. Open the project folder with Unity 6000.7.0f1.
3. Open `Assets/Scenes/AnaMenu.unity` and press Play.

To play without Unity, download the Windows version from [Releases](https://github.com/arjinakin/iron-caravan/releases).

## Controls

Everything is played with the mouse.

| Action | How |
|---|---|
| Drive | Drag the lever at the bottom right: up is forward, down is reverse, releasing it brakes |
| Passengers, goods, upgrades | Click the buttons |
| Lay track | Pick a piece, click a cell; click again to rotate |
| Arrange wagons | Hold and drag a wagon |
| Rewind time | Hold "Zamanı Geri Sar" on the lose screen |
| Pause menu | Button at the top right; Esc goes back |
| Music, sound and full screen | Settings, in the main menu or the pause menu |

## Sections and data structures

| Section (scene) | What the player does | Data structure or algorithm | Class |
|---|---|---|---|
| Workshop (`Atolye`) | Couples and upgrades wagons | Doubly linked list | `TrainChain` |
| Main menu (`AnaMenu`) and pause menu | Opens screens, goes back to the previous one | Stack | `UIScreenStack`, `ArrayStack<T>` |
| Tuzkaya Station (`Bolum1`) | Boards passengers, the governor goes first | Circular queue, min-heap | `PlatformQueue`, `RingQueue<T>`, `EventScheduler`, `MinHeap` |
| Station cargo | Loads goods, uses auto-load | Insertion sort, descending sort + greedy | `MarketBoard` |
| Route map | Picks a route | BFS, Dijkstra, heap-based partial sort | `RoutePlanner` |
| Canyon (`Kanyon`) | Lays track, undo and redo | Two stacks + Command | `TrackEditHistory` |
| Steppe (`Bozkir`) | Loses and recouples wagons, meets bandits | List split and concat, object pool | `TrainChain`, `ObjectPool<T>` |
| Storm (`Bozkir`) | Rewinds the last 10 seconds | Ring buffer | `TimeCompass`, `RingBuffer<T>` |
| Shunting yard (`Manevra`) | Turns the wagons and arranges them by weight | List reverse, merge sort on a linked list | `TrainChain` |
| Market (`Pazar`) | Sorts the price table and sells | Stable merge sort | `MarketBoard` |
| Journey end | Sees the leaderboard | Hybrid quick sort | `MarketBoard`, `Leaderboard` |

Big-O notes are in the comments above each collection and algorithm.

## Code structure

Dependencies only point downward.

| Assembly | Folder | Content |
|---|---|---|
| `IronCaravan.Runtime` | `Assets/Scripts` | MonoBehaviours: input, visuals, sound, scene flow |
| `IronCaravan.Simulation` | `Assets/Scripts/Simulation` | Game rules in pure C#, no Unity dependency |
| `IronCaravan.Collections` | `Assets/Scripts/Collections` | Stack, queue, ring buffer, heap and object pool in pure C# |

Wagons, goods, stations and raids are defined in ScriptableObjects under `Assets/Data`.

All wagons are prefab variants of `Assets/Prefabs/Wagons/Wagon_Base`: passenger, cargo, armored, turret and flat.

## Tests

Open **Window > General > Test Runner** and run both tabs.

- **EditMode:** collections, sorting, routing and game rules. `SceneLinkTests` fails if a button points to a class that no longer exists. `BannedApiTests` fails if gameplay code uses built-in `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort`, `OrderBy` or LINQ.
- **PlayMode:** every scene opens and runs without errors, rewinding puts the train back where it started, the turntable turns the wagons half a circle, and the main menu can be reached from every scene.

## Sounds

The train and whistle sounds are from [Pixabay](https://pixabay.com). The other sounds and the music were generated for this project.
