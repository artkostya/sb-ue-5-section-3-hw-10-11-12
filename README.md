# Section 3. Practical Assignments 10.5, 11.5, and 12.7

This project contains three finished assignments. All three run in the same map. The project is Unreal Engine 5.4. The `GameplayAbilities` plugin is enabled, and the `HomeWork` module depends on it.

Assignment 10.5 is guard shooting through the Gameplay Ability System. The player keeps a health attribute and a bar above the head. `GA_Shoot` fires the shot. `GE_Damage` changes health, `GCN_Shoot` plays the muzzle flash and the shot sound, and `GE_ShootCooldown` spaces the shots. The behavior tree draws the rifle, aims, and holsters it.

Assignment 11.5 puts the player and the guards on one character parent and one rifle. The player draws that rifle, spends a magazine, and reloads from spare rounds. At health `0` the character ragdolls. A guard is destroyed after `3` seconds. The player is destroyed by the game mode and spawned again at `PlayerStart`. Two spawners on the startup map keep a normal guard and a faster red guard.

Assignment 12.7 adds a linear quest chain on that map. `BP_QuestManager` starts at key `0`. Killing `3` bots starts a zone. Entering the zone starts the pickups. Collecting every trophy shows a completed banner. Dying while `Kill bots` is `Active` fails the chain, and the later quests do not start. The zone and the pickups do not listen to that death.

| Assignment | What it adds |
|---|---|
| 10.5 | Health attribute and bar, `GA_Shoot`, `GE_Damage`, `GCN_Shoot`, `GE_ShootCooldown`, guard behavior tree |
| 11.5 | Shared character parent, player rifle and magazine, death and respawn, red guard, bot spawners |
| 12.7 | Quest chain: kill `3` bots, reach a zone, pick up trophies, journal, fail banner |

## Setup

`Ability.Shoot`, `Cooldown.Shoot`, and `GameplayCue.Weapon.Shoot` are in `Config/DefaultGameplayTags.ini`.

`Config/DefaultEngine.ini` registers the cue folder:

```ini
[/Script/GameplayAbilities.AbilitySystemGlobals]
+GameplayCueNotifyPaths=/Game/HomeWork/GAS/Cues
```

The startup map is `Content/ThirdPerson/Maps/ThirdPersonMap`. `BP_ThirdPersonGameMode` in `Content/ThirdPerson/Blueprints/` uses `BP_ThirdPersonCharacter` as the default pawn.

`Character` is the engine parent. `BP_BaseCharacter` sits under it in `Content/HomeWork/Characters/`. `BP_BaseNpcCharacter` and `BP_BasePlayerCharacter` inherit the base. `BP_ThirdPersonCharacter` inherits the player. `BP_Guard` in `Content/HomeWork/AI/Guard/` inherits the NPC. `BP_GuardRed` inherits the guard.

GAS assets live under `Content/HomeWork/GAS/`:

- `Abilities/GA_Shoot`
- `Effects/GE_Damage`
- `Effects/GE_ShootCooldown`
- `Cues/GCN_Shoot`
- `Attributes/DT_PlayerAttributes`

`BPC_HealthComponent` is in `Content/HomeWork/Characters/Components/`. `WBP_HealthBar` is in `Content/HomeWork/UI/`. Quest widgets in that folder are `WBP_QuestPanel`, `WBP_QuestEntry`, `WBP_QuestCompleted`, and `WBP_QuestFailed`. The rifle is `Content/HomeWork/Weapons/SKM_Rifle`. Its skeleton `SKM_Rifle_Skeleton` has the socket `Muzzle`. `SK_Mannequin` has `HandGrip_R`. The flash is `Content/HomeWork/Effects/NS_MuzzleFlash`. The shot sound is `Content/HomeWork/Audio/MS_Shoot`.

`E_WeaponPose` is in `Content/HomeWork/Characters/`. Its values are `Holstered`, `Equipping`, `Ready`, and `Reloading`.

Quest assets live under `Content/HomeWork/Quests/`:

- `E_QuestState`
- `BP_Quest`
- `BP_QuestManager`
- `BP_QuestKillBots`
- `BP_QuestReach`
- `BP_QuestPickup`
- `BP_Pickup`
- `M_QuestZone`
- `M_QuestPickup`

Input actions live in `Content/ThirdPerson/Input/Actions/`. `Content/ThirdPerson/Input/IMC_Default` maps them:

| Action | Key |
|---|---|
| `IA_Move`, `IA_Look`, `IA_Jump` | existing move, look, and jump |
| `IA_Equip` | `1` |
| `IA_Fire` | left mouse button |
| `IA_Reload` | `R` |

## Characters

`BP_BaseCharacter` holds the shared setup.

Components:

- `AbilitySystem` lists `PlayerAttributeSet` and `DT_PlayerAttributes` in Default Starting Data. The component initializes owner and avatar itself.
- `BPC_HealthComponent` reads health and does not change it.
- `WC_HealthBar` uses `WBP_HealthBar`. It is attached above the capsule, relative location Z `110`.
- `AIPerceptionStimuliSource` registers the character for sight.
- `WeaponMesh` is a skeletal mesh, `SKM_Rifle`, attached to `CharacterMesh0` on `clavicle_r`. Collision profile is `NoCollision`. In the hand, `AttachWeapon` moves it to `HandGrip_R` with location and rotation `0, 0, 0`.

Ammo lives on the base. `MaxAmmo` of `-1` means a shot does not spend a round.

| Variable | Base, NPC, and guard | Player | Role |
|---|---|---|---|
| `Ammo` | `0` | `10` | Rounds in the magazine. |
| `MaxAmmo` | `-1` | `10` | Magazine size. `-1` skips spending and reloading. |
| `SpareAmmo` | `0` | `30` | Rounds outside the magazine. Reload spends them. |

`BP_BasePlayerCharacter` adds `WeaponPose` (`E_WeaponPose`, default `Holstered`) and `bIdleHandoff` (bool, default `false`). `CameraBoom` has arm length `400` and Use Pawn Control Rotation. `FollowCamera` uses the `SpringEndpoint` socket and pawn control rotation. `BeginPlay` calls the parent, then adds `IMC_Default`. The controller cast's failure pin stays unconnected.

`BP_ThirdPersonCharacter` keeps `SKM_Manny_Simple` and `ABP_Manny`. Tags on that class include `Player`. `ABP_Manny` plays `DefaultSlot` through a layered blend from `spine_01`, so a weapon montage leaves the legs on locomotion.

`BeginPlay` on the base runs in this order:

1. Parent `BeginPlay`.
2. `Get Player Attribute Set`, then `Bind Event to On Health Depleted` for `HandleHealthDepleted`.
3. Cast the health-bar widget to `WBP_HealthBar` and set its `OwnerActor` from the widget owner. `CastFailed` stays unconnected.
4. `Give Ability` for `GA_Shoot`. Level is `0`. Input ID is `-1`.

`Tick` calls the parent, then aims `WC_HealthBar` at the player camera.

`AttachWeapon` attaches `WeaponMesh` to a socket on the body mesh with `Snap to Target`, then writes the relative location and rotation. It returns `bResult` from the attach.

## Health

`UPlayerAttributeSet` is in `Source/HomeWork/`. It holds `Health` and `MaxHealth`, both `FGameplayAttributeData`. The name stays `PlayerAttributeSet`. Every character that inherits the base uses this set. `GE_Damage` is the effect that changes `Health`.

`PreAttributeBaseChange` and `PreAttributeChange` clamp `Health` to `0..MaxHealth` before the value is written. Both run only when that value is about to change.

`PostGameplayEffectExecute` runs after an effect. When the changed attribute is `Health` and the new value is `0`, the set broadcasts `OnHealthDepleted` once. `bOutOfHealth` then blocks a second broadcast while health stays at `0`.

`GetPlayerAttributeSet` returns the set from an actor's Ability System.

`DT_PlayerAttributes` is an `AttributeMetaData` table. The row names are `PlayerAttributeSet.Health` and `PlayerAttributeSet.MaxHealth`. Both rows use Base Value `100`.

`GetHealth` and `GetMaxHealth` on `BPC_HealthComponent` read the two attributes with `Get Float Attribute`.

`Get_HealthBar_Percent` on `WBP_HealthBar` reads `OwnerActor`. `Is Valid` is false, or the health component is missing: the function returns `0`. Otherwise `Map Range Clamped` maps health and max health onto `0..1`. The progress bar binds its percent to that function.

`HandleHealthDepleted` is a sequence:

1. `then_0` unregisters the character from `AISense_Sight`. That pin does not continue.
2. `then_1` calls `HandleDeathPresentation`, stores `Get Controller` in `CachedController`, and calls `OnDied`. `DeadCharaster` is self. `OwningController` is `CachedController`.
3. `then_2` waits `0.2` seconds, then hides `WC_HealthBar`.

`HandleDeathPresentation` on the base runs in this order:

1. `Stop Movement Immediately`, then `Disable Movement`.
2. `Set Ignore Move Input` with `bNewMoveInput` true. The controller pin is `Get Controller`.
3. `Set Collision Enabled` on the capsule, `New Type` `NoCollision`.
4. `Set Collision Profile Name` on the mesh, profile `Ragdoll`, then `Set All Bodies Simulate Physics` with simulate on.

`BP_ThirdPersonCharacter` overrides `HandleDeathPresentation`. It calls the parent, then sets `bDoCollisionTest` on `CameraBoom` to false.

## Guard

`BP_Guard` uses controller `AIC_Guard`, anim blueprint `ABP_Guard`, and body mesh `SKM_Manny`. `MaxWalkSpeed` is `150`. The rifle and `GA_Shoot` come from the base. `BeginPlay` calls the parent.

The rifle rests on `clavicle_r` during patrol. `BTTask_DrawWeapon` plays `AM_EquipRifle`. The notify `AN_EquipRifle` calls `AttachWeapon` and moves the mesh to `HandGrip_R` with a zero offset. If the player is lost while the draw montage is still playing, the task stops that montage. `BTTask_HolsterWeapon` stops `AM_RifleCombat` and attaches the rifle back to `clavicle_r`, using `HolsterLocation` and `HolsterRotation`.

`BB_Guard` stores `PlayerDetected`. `AIC_Guard` sets that key from sight and focuses the player while the key is set.

`BT_Guard` is a selector with two branches:

| Branch | Condition | Tasks |
|---|---|---|
| Combat | `PlayerDetected is Set` | `BTTask_DrawWeapon`, then a loop of `BTTask_Shoot` |
| Patrol | `PlayerDetected is Not Set` | `BTTask_HolsterWeapon`, `BTTask_FindRandomLocation`, `Move To`, `Wait` |

The sight decorators use Abort Mode `Both`, so a change of `PlayerDetected` leaves the current branch.

`BTTask_Shoot` takes the controlled pawn's Ability System and calls `Try Activate Ability By Class` for `GA_Shoot`. One successful activation finishes the task. If `Cooldown.Shoot` is already on the guard, the task waits with `Wait Gameplay Tag Remove` and tries again. `Receive Abort` cancels that wait when combat ends early. The `0.75` second gap is the duration of `GE_ShootCooldown`.

## Player rifle

`IA_Equip`, `IA_Fire`, and `IA_Reload` are on `BP_BasePlayerCharacter`. The rifle starts on the back, pose `Holstered`.

`1` (`IA_Equip`, `Triggered`):

1. The branch condition is true when `WeaponPose` is not `Holstered`.
2. That pin calls `HolsterRifle`.
3. The else pin sets `WeaponPose` to `Equipping` and plays `AM_EquipRifle`.
4. `On Blend Out` sets `bIdleHandoff`, sets `WeaponPose` to `Ready`, and plays the looping `AM_RifleIdle`. Playing the idle stops the equip montage, so this handoff arrives as `On Interrupted` and `On Completed` does not fire.
5. `On Interrupted` while the pose is already `Holstered` only clears `bIdleHandoff`.
6. `On Interrupted` during the handoff clears `bIdleHandoff` and does not holster. The else pin sets `Holstered` and attaches the rifle to the back.

`HolsterRifle` sets `WeaponPose` to `Holstered`, clears `bIdleHandoff`, and blends out the reload, fire, idle, and equip montages. Blend out time is `0.45` seconds. The caller then waits `0.45` seconds and calls `AttachWeapon` on `clavicle_r`. `AM_EquipRifle` and `AM_RifleIdle` use a blend of `0.35` seconds. `AM_RifleIdle` loops.

Left mouse (`IA_Fire`, `Triggered`) calls `CanFire`. `CanFire` is true when `WeaponPose` is `Ready` and `HasAmmo` is true. The true pin calls `Try Activate Ability By Class` for `GA_Shoot`. The false pin stays unconnected.

`R` (`IA_Reload`, `Triggered`) calls `CanReload`, then a branch. The condition is `WeaponPose` `Ready` and `CanReload`. The true pin sets `Reloading`, stops `AM_RifleCombat`, and plays `AM_ReloadRifle`. `On Completed` calls `ReloadAmmo` and sets `Ready`. `On Interrupted` sets `Ready` only while the pose is still `Reloading`. The else pin stays unconnected.

`Tick` calls the parent, then `ApplyAimFacing`, then `EnsureRifleIdle`.

`ApplyAimFacing` treats `Ready` and `Reloading` as aiming. Aiming turns `bOrientRotationToMovement` off and `bUseControllerRotationYaw` on. Any other pose does the opposite.

`EnsureRifleIdle` plays `AM_RifleIdle` when the pose is `Ready` and the combat, reload, and idle montages are all stopped. The false pin stays unconnected.

Ammo functions on the base:

1. `HasAmmo` is true when `MaxAmmo` is `-1` or `Ammo` is above `0`.
2. `SpendAmmo` returns immediately when `MaxAmmo` is `-1`. The true pin stays unconnected. Otherwise it subtracts `1` and clamps at `0`.
3. `CanReload` is true when `Ammo` is below `MaxAmmo` and `SpareAmmo` is above `0`. `MaxAmmo` of `-1` makes this false.
4. `ReloadAmmo` returns immediately when `MaxAmmo` is `-1`, the magazine has no free space, or `SpareAmmo` is `0`. Those true pins stay unconnected. Otherwise it moves the smaller of the free space and `SpareAmmo` into `Ammo` and subtracts that count from `SpareAmmo`.

## GA_Shoot

`GA_Shoot` is a `Gameplay Ability` in `Content/HomeWork/GAS/Abilities/`.

Class defaults:

- Instancing Policy is `Instanced Per Actor`.
- Net Execution Policy is `Local Only`.
- Ability Tags contain `Ability.Shoot`.
- `MuzzleSocket` is `Muzzle`.
- Cooldown Gameplay Effect Class is `GE_ShootCooldown`.

`ActivateAbility` runs in this order:

1. The avatar is cast to `BP_BaseCharacter`. `CastFailed` calls `End Ability`.
2. `HasAmmo` is read from that character. A false result calls `End Ability`, so an empty magazine does not commit `GE_ShootCooldown`.
3. `Commit Ability` applies `GE_ShootCooldown` on success. A failed commit calls `End Ability`.
4. `SpendAmmo` runs on the same character. `MaxAmmo` of `-1` leaves `Ammo` unchanged.
5. The avatar is cast to `BP_BaseCharacter` again and stored in `GuardAvatar`. `CastFailed` calls `End Ability`.
6. If `WeaponMesh` has the `Muzzle` socket, `TraceStart` is that socket and `TraceDirection` is the actor forward vector with Z cleared, then normalized. Otherwise `TraceStart` is the eye location and `TraceDirection` is the forward vector of the eye rotation.
7. `Line Trace By Channel` runs `5000` units on the Camera channel. `TraceChannel` is `TraceTypeQuery2`. The avatar is in `Actors to Ignore`.
8. `AM_RifleCombat` plays on the mesh. The section is `Fire`. If that montage is already playing, the graph jumps to `Fire` instead of restarting it.
9. `Execute Gameplay Cue With Params` sends `GameplayCue.Weapon.Shoot`. The flash and the sound play on a miss as well.
10. When the hit actor has an Ability System, the graph builds target data from the hit and applies `GE_Damage`. `Is Not Valid` skips the effect and still continues the shot.
11. `End Ability` closes the shot.

## Damage, cooldown, and cue

`GE_Damage` is an instant `Gameplay Effect`. It has one modifier: attribute `PlayerAttributeSet.Health`, operation `Add`, magnitude a Scalable Float of `-25`. The muzzle flash stays on the shot cue.

`GE_ShootCooldown` has a duration of `0.75` seconds and grants `Cooldown.Shoot`. `Commit Ability` on `GA_Shoot` applies it to the character who fired. While the tag is present, `Try Activate Ability By Class` fails.

`GCN_Shoot` is a `GameplayCueNotify_Static` with the tag `GameplayCue.Weapon.Shoot`. `On Execute` spawns `NS_MuzzleFlash` and plays `MS_Shoot` at the location and rotation passed in by `GA_Shoot`. Health changes only through `GE_Damage`.

## Death and respawn

`OnDied` on `BP_BaseCharacter` carries `DeadCharaster` and `OwningController`. `HandleHealthDepleted` is what calls it.

`BP_BaseNpcCharacter` binds `OnDied` to `DestroyAfterDeath` after the parent `BeginPlay`. That event unbinds `OnDied`, waits `3` seconds, and destroys the NPC.

`BP_ThirdPersonGameMode` overrides `OnRestartPlayer`:

1. Parent `OnRestartPlayer`.
2. `Set Ignore Move Input` on `NewPlayer`, with `bNewMoveInput` false.
3. `Get Controlled Pawn`, then cast to `BP_BaseCharacter`. `CastFailed` stays unconnected.
4. Bind that character's `OnDied` to `HandlePlayerDied`.

`HandlePlayerDied` runs in this order:

1. Unbind `OnDied` on `DeadCharaster`.
2. `Is Valid` on `OwningController`. `Is Not Valid` stays unconnected.
3. `UnPossess` that controller.
4. Cast it to `PlayerController`. `CastFailed` stays unconnected.
5. `Set View Target with Blend`. `New View Target` is `DeadCharaster`. `Blend Time` is `0`.
6. `Delay` of `3` seconds.
7. `Destroy Actor` on `DeadCharaster`.
8. `Restart Player` with `OwningController`.

`RestartPlayer` spawns the default pawn at the current `PlayerStart` and runs `OnRestartPlayer` again. The new pawn starts from the class defaults: health `100`, `Ammo` `10`, `MaxAmmo` `10`, `SpareAmmo` `30`.

## Red guard

`BP_GuardRed` is in `Content/HomeWork/AI/Guard/`. Its parent is `BP_Guard`. The construction script sets `MaxWalkSpeed` to `225` and assigns `MI_GuardRed_01` and `MI_GuardRed_02` on the body. Those instances set the `Tint` parameter to red. Walk, shooting, health, and `BT_Guard` stay on the parent.

## Bot spawner

`BP_BotSpawner` is in `Content/HomeWork/AI/`. `SpawnBox` is a box, extent `300`, `300`, `40`, collision `NoCollision`. `SpawnArrow` and `SpawnIcon` are attached to the box. All three are hidden in game.

| Variable | Default | Role |
|---|---|---|
| `SpawnDelay` | `5` | Seconds between spawn attempts. Instance editable. |
| `MaxBots` | `3` | Live bots this spawner may hold. Instance editable. |
| `BotClasses` | empty | Classes passed to spawn. Instance editable. |
| `SpawnedBots` | empty | Bots still counted as alive. |

`BeginPlay` starts a looping timer. The function is `TrySpawnBot`. The time is `SpawnDelay`. The first attempt waits that long.

`TrySpawnBot`:

1. `BotClasses` empty: the true pin stays unconnected.
2. `SpawnedBots` length is greater than or equal to `MaxBots`: the true pin stays unconnected.
3. Otherwise the point is `Random Point in Bounding Box` on `SpawnBox`. Rotation comes from `SpawnArrow`. `Spawn Actor from Class` uses a random `BotClasses` entry and `Adjust If Possible, But Always Spawn`.
4. `Is Valid` on the spawned actor. `Is Not Valid` stays unconnected.
5. Cast to `BP_BaseCharacter`. `CastFailed` stays unconnected.
6. Add that character to `SpawnedBots` and bind `OnDied` to `HandleBotDied`.

`HandleBotDied` unbinds `OnDied`, removes `DeadCharaster` from `SpawnedBots`, and calls `OnBotKilled`. The call's `then` pin stays unconnected. `OwningController` stays unconnected. The slot is free at death. The corpse remains until `DestroyAfterDeath`.

`ThirdPersonMap` has two of these actors. `Spawner_Guard` lists `BP_Guard`. `Spawner_GuardRed` lists `BP_GuardRed`. Each keeps the class defaults `SpawnDelay` `5` and `MaxBots` `3`. No guard is placed by hand.

## Quest manager

`BP_QuestManager` is an `Actor` in `Content/HomeWork/Quests/`. `ThirdPersonMap` labels it `QuestManager`. It sits at `(0, 0, 300)`.

| Variable | Default | Role |
|---|---|---|
| `Quests` | empty | Instance editable map. The key is an int. The value is a `BP_Quest`. |
| `CurrentQuestIndex` | `0` | Class only. The chain starts at this key. |
| `QuestMessage` | empty | Class only. The banner widget on screen. |

The `QuestManager` actor stores three quests:

| Key | Actor | Name |
|---|---|---|
| `0` | `Quest_KillBots` | `Kill bots` |
| `1` | `Quest_Reach` | `Reach the zone` |
| `2` | `Quest_Pickups` | `Pick up trophies` |

`Quest_KillBots` and `Quest_Pickups` sit at `(0, 0, 300)`. `Quest_Reach` sits at `PlayerStart` plus `(800, 0, 0)`.

`BeginPlay` runs in this order:

1. Parent `ReceiveBeginPlay`.
2. `StartCurrentQuest`.
3. `ShowQuestPanel`.

`StartCurrentQuest` runs in this order:

1. `Map_Find` on `Quests`. The key is `CurrentQuestIndex`.
2. The branch uses that return value. The else pin stays unconnected, so a missing key does not start a quest.
3. `IsValid` on the found quest. `Is Not Valid` stays unconnected.
4. `StartQuest` on that quest.
5. Bind `OnCompleted` to `HandleQuestCompleted`.
6. Bind `OnFailed` to `HandleQuestFailed`.
7. `Print String` prints `QuestName`. `bPrintToScreen` is true. `Duration` is `5.0`.

`ShowQuestPanel` runs in this order:

1. `Get Player Controller` with `PlayerIndex` `0`.
2. `IsValid`. `Is Not Valid` stays unconnected.
3. Create `WBP_QuestPanel` and `Add to Viewport`. `ZOrder` is `0`.

`HandleQuestCompleted` runs in this order:

1. `Map_Find` the quest at `CurrentQuestIndex`. `IsValid`. `Is Not Valid` stays unconnected.
2. Unbind `OnCompleted` on that quest.
3. Add `1` to `CurrentQuestIndex`.
4. `StartCurrentQuest`.
5. `Map_Find` the quest at the new index. `IsValid` on that value.
6. `Is Not Valid` calls `ShowQuestMessage` with `WBP_QuestCompleted`. `Is Valid` stays unconnected, so a quest that is still in the map does not show the completed banner.

`HandleQuestFailed` runs in this order:

1. `Map_Find` the quest at `CurrentQuestIndex`. `IsValid`. `Is Not Valid` stays unconnected.
2. Unbind `OnFailed`, then unbind `OnCompleted`.
3. `ShowQuestMessage` with `WBP_QuestFailed`.

`CurrentQuestIndex` stays on the failed quest. The next key does not start.

`ShowQuestMessage` runs in this order:

1. `Get Player Controller` with `PlayerIndex` `0`.
2. `IsValid`. `Is Not Valid` stays unconnected.
3. Create the widget from `WidgetClass` and `Add to Viewport`. `ZOrder` is `1`.
4. Store that widget in `QuestMessage`.
5. `Set Timer by Function Name`. `FunctionName` is `HideQuestMessage`. `Time` is `5.0`. `bLooping` is false.

`HideQuestMessage` uses a validated get of `QuestMessage`. The `then` pin calls `Remove from Parent`. The else pin stays unconnected.

## Quest

`BP_Quest` is an `Actor` in `Content/HomeWork/Quests/`. `E_QuestState` in the same folder has `Inactive`, `Active`, `Completed`, and `Failed`.

`QuestIcon` is a billboard. `bHiddenInGame` is true.

| Variable | Default | Role |
|---|---|---|
| `QuestName` | empty | Instance editable. Each child sets its own name. |
| `QuestIndex` | `0` | Instance editable. |
| `QuestState` | `Inactive` | Class only. |

`OnCompleted`, `OnFailed`, and `OnProgress` carry no parameters.

`StartQuest` sets `QuestState` to `Active`.

`CompleteQuest` runs in this order:

1. The branch is true when `QuestState` is `Active`.
2. The true pin sets `QuestState` to `Completed` and calls `OnCompleted`.
3. The else pin stays unconnected.

`FailQuest` runs in this order:

1. The branch is true when `QuestState` is `Active`.
2. The true pin sets `QuestState` to `Failed` and calls `OnFailed`.
3. The else pin stays unconnected. A quest that is already `Completed` does not fail.

`GetProgressText` returns empty text. `ReturnValue` stays unconnected.

## Kill bots

`BP_QuestKillBots` parents `BP_Quest`. This is the quest that can fail. Class defaults are `QuestName` `Kill bots`, `QuestIndex` `0`, `RequiredKills` `3`, and `Kills` `0`. `RequiredKills` is instance editable. `Kills` is class only.

`GetProgressText` joins `Kills`, ` / `, and `RequiredKills`. The parent call stays unconnected.

`StartQuest` runs in this order:

1. Parent `StartQuest`.
2. `Get All Actors of Class` for `BP_BotSpawner`.
3. `For Each Loop`. `Array Index` stays unconnected.
4. `Loop Body`: `IsValid` on the spawner. `Is Not Valid` stays unconnected. The valid pin binds `OnBotKilled` to `HandleBotKilled`.
5. `Completed`: `Get Player Pawn` with `PlayerIndex` `0`, then cast to `BP_BaseCharacter`. `CastFailed` stays unconnected. The success pin binds `OnDied` to `HandlePlayerDied`.

`OnBotKilled` has no parameters. A bot death from `Spawner_Guard` or `Spawner_GuardRed` counts.

`HandleBotKilled` runs in this order:

1. The branch is true when `QuestState` is `Active`. The else pin stays unconnected.
2. Add `1` to `Kills` and call `OnProgress`.
3. The next branch is true when `Kills` is greater than or equal to `RequiredKills`. The true pin calls `CompleteQuest`. The else pin stays unconnected.

`HandlePlayerDied` takes `DeadCharaster` and `OwningController`. Both pins stay unconnected. The then pin calls `FailQuest`.

Only this quest binds `OnDied`. A death while the quest is `Active` fails it and stops the chain. A death after `Completed` hits the else pin of `FailQuest`.

## Reach the zone

`BP_QuestReach` parents `BP_Quest`. Class defaults are `QuestName` `Reach the zone`, `QuestIndex` `1`, and `Reached` `0`. `Reached` is class only. The quest does not bind `OnDied`.

`ZoneMesh` is a static mesh, `/Engine/BasicShapes/Cube`, scale `(8, 8, 1)`, material `M_QuestZone`. That material is translucent green `(0, 1, 0)`, opacity `0.35`, and two sided. The collision profile is `OverlapAllDynamic`. `bGenerateOverlapEvents` starts false. `bHiddenInGame` starts true.

`GetProgressText` joins `Reached`, ` / `, and the literal `1`. The parent call stays unconnected.

`StartQuest` runs in this order:

1. Parent `StartQuest`.
2. `Set Hidden in Game` on `ZoneMesh`. `NewHidden` is false.
3. `Set Generate Overlap Events` on `ZoneMesh`. `bInGenerateOverlapEvents` is true.
4. Bind `OnComponentBeginOverlap` on `ZoneMesh` to `HandleZoneOverlap`.
5. `Get Player Pawn` with `PlayerIndex` `0`, then `IsValid`. `Is Not Valid` stays unconnected.
6. The valid pin checks `Is Overlapping Actor` with that pawn. The true pin calls `HandleZoneEntered`. The else pin stays unconnected.

`HandleZoneOverlap` reads `OtherActor`.

1. `IsValid` on `OtherActor`. `Is Not Valid` stays unconnected.
2. `Actor Has Tag`. `Tag` is `Player`. The else pin stays unconnected.
3. The true pin calls `HandleZoneEntered`.

`HandleZoneEntered` runs in this order:

1. The branch is true when `QuestState` is `Active`. The else pin stays unconnected.
2. Set `Reached` to `1` and call `OnProgress`.
3. `Set Generate Overlap Events` with `bInGenerateOverlapEvents` false, then `Set Hidden in Game` with `NewHidden` true.
4. `CompleteQuest`.

Death leaves `Reached` and `QuestState` on this actor. The new pawn still has the `Player` tag.

## Pickups

`BP_Pickup` is an `Actor` in `Content/HomeWork/Quests/`. `PickupMesh` is `/Engine/BasicShapes/Sphere`, scale `(0.5, 0.5, 0.5)`, material `M_QuestPickup`. That material is opaque yellow `(1, 0.85, 0.1)`. The collision profile is `OverlapAllDynamic`. `bGenerateOverlapEvents` starts false. `bHiddenInGame` starts true. `OnPickedUp` has no parameters.

`ThirdPersonMap` places `Pickup_01`, `Pickup_02`, and `Pickup_03`. Each Tags entry is `Trophy`. Offsets from `PlayerStart` are `(250, 250, 40)`, `(250, -250, 40)`, and `(450, 0, 40)`.

`BeginPlay` runs in this order:

1. Parent `ReceiveBeginPlay`.
2. `Set Hidden in Game` with `NewHidden` true.
3. `Set Generate Overlap Events` with `bInGenerateOverlapEvents` false.
4. Bind `OnComponentBeginOverlap` on `PickupMesh` to `HandlePickupOverlap`.

`HandlePickupOverlap` reads `OtherActor`.

1. `IsValid`. `Is Not Valid` stays unconnected.
2. `Actor Has Tag` with `Tag` `Player`. The else pin stays unconnected.
3. The true pin calls `Collect`.

`Activate` runs in this order:

1. `Get Player Pawn` with `PlayerIndex` `0`, then `IsValid`.
2. The valid pin checks `Is Overlapping Actor`. The true pin calls `Collect`.
3. The else pin and `Is Not Valid` show the mesh (`NewHidden` false) and turn overlap on (`bInGenerateOverlapEvents` true).

`Collect` calls `OnPickedUp`, then `Destroy Actor`.

`BP_QuestPickup` parents `BP_Quest`. The map actor is `Quest_Pickups`. The quest does not bind `OnDied` and does not call `FailQuest`.

| Variable | Default | Role |
|---|---|---|
| `ItemTag` | `Trophy` | Instance editable. The map actor keeps `Trophy`. |
| `Picked` | `0` | Class only. Stays on this actor across respawn. |
| `RequiredPicks` | `3` | Class only. `StartQuest` writes the number of actors with `ItemTag`. |

Class defaults are `QuestName` `Pick up trophies` and `QuestIndex` `2`.

`GetProgressText` joins `Picked`, ` / `, and `RequiredPicks`. The parent call stays unconnected.

`StartQuest` runs in this order:

1. Parent `StartQuest`.
2. `Get All Actors with Tag`. The tag is `ItemTag`.
3. `Length` is written to `RequiredPicks`.
4. `For Each Loop`. `Loop Body`: `IsValid`. `Is Not Valid` stays unconnected.
5. The valid pin casts to `BP_Pickup`. `CastFailed` stays unconnected.
6. Bind `OnPickedUp` to `HandlePickedUp`, then call `Activate`.
7. `Completed` calls `OnProgress`.

`HandlePickedUp` runs in this order:

1. The branch is true when `QuestState` is `Active`. The else pin stays unconnected.
2. Add `1` to `Picked` and call `OnProgress`.
3. The next branch is true when `Picked` is greater than or equal to `RequiredPicks`. The true pin calls `CompleteQuest`. The else pin stays unconnected.

A collected sphere is destroyed. Respawn does not bring it back, and `Picked` stays where it was. The level stays loaded.

## Quest journal

`WBP_QuestPanel` is a `User Widget` in `Content/HomeWork/UI/`. `Canvas` holds `QuestFrame`, a size box of width `320`, anchored to the top right at `(-20, 20)`. `QuestBorder` inside that frame holds `QuestBox`. `TitleText` reads `QUESTS` and uses an uppercase transform. `QuestList` is a scroll box.

`Construct` runs in this order:

1. `Get All Actors of Class` for `BP_QuestManager`.
2. `Get` on that array. `Index` is `0`.
3. `IsValid`. `Is Not Valid` stays unconnected.
4. `FillQuestList` with that manager.

`FillQuestList` runs in this order:

1. `Map_Keys` on `Quests`, then `For Each Loop`. `Completed` stays unconnected. The loop follows that key list.
2. `Loop Body`: `Map_Find`, then `IsValid`. `Is Not Valid` stays unconnected.
3. The valid pin creates `WBP_QuestEntry`. `Owning Player` is `Get Player Controller` with `PlayerIndex` `0`. `QuestIndex` is the map key. `QuestName` and `Quest` come from the found quest.
4. `Add Child` puts that entry in `QuestList`.

`WBP_QuestEntry` exposes `QuestIndex`, `QuestName`, and `Quest` on spawn. `Row` holds `IndexText`, `NameText`, and `ProgressText`.

`Construct` runs in this order:

1. `IndexText` is `QuestIndex` plus `1`.
2. `NameText` is `QuestName`.
3. Validated get of `Quest`. The else pin stays unconnected.
4. The `then` pin calls `GetProgressText` and writes it to `ProgressText`.
5. Bind `OnCompleted` to `HandleQuestCompleted`.
6. Bind `OnProgress` to `HandleQuestProgress`.
7. Bind `OnFailed` to `HandleQuestFailed`.

`HandleQuestCompleted` sets the `NameText` color. `InColorAndOpacity` is `(R=0, G=1, B=0, A=1)`.

`HandleQuestProgress` uses a validated get of `Quest`. The else pin stays unconnected. The `then` pin calls `GetProgressText` and writes `ProgressText`.

`HandleQuestFailed` sets the `NameText` color. `InColorAndOpacity` is `(R=1, G=0, B=0, A=1)`.

`WBP_QuestCompleted` and `WBP_QuestFailed` sit in the center. `MessageBorder` is `(420, 80)`. `MessageText` on the completed widget is `MISSION IS COMPLETED`. On the failed widget it is `MISSION IS FAILED`. Both use an uppercase transform. `Event Construct`, `Event Pre Construct`, and `Event Tick` leave `then` unconnected.

## Verification

1. Open `HW_10_11_12.uproject` in Unreal Engine 5.4 and press Play on `ThirdPersonMap`.
2. Walk, look, and jump. The rifle is on the player's back. The bar above the player starts full. `showdebug abilitysystem` shows `Health` `100` and `MaxHealth` `100`.
3. Press `1`. The rifle moves to the hand and the idle pose loops. Press `1` again. After `0.45` seconds the rifle is on the back.
4. Press `1`, then the left mouse button. Each shot spends one round from `Ammo` `10` and plays the muzzle flash and the shot sound. A miss still plays them. The 11th click does not fire and does not start `Cooldown.Shoot`.
5. Press `R` with spare rounds left. `AM_ReloadRifle` plays, fire does nothing until it finishes, and `ReloadAmmo` fills the magazine from `SpareAmmo` up to `10`. A reload with `SpareAmmo` at `0` does nothing.
6. Wait for the spawners. A guard and a red guard appear, up to `3` of each. The red guard's `MaxWalkSpeed` is `225`. The other guard's is `150`. Both show a full bar.
7. Walk into a guard's sight. The guard draws the rifle, aims, and fires. Each hit lowers the bar by `25`. The guard never spends `Ammo`. Between shots the debug view shows `Cooldown.Shoot` for about `0.75` seconds.
8. Leave the guard's sight. The rifle returns to the back and the guard patrols.
9. Stay in sight until health reaches `0`. The bar hides, movement stops, and the mesh becomes a ragdoll. After `3` seconds the pawn is destroyed and a new one appears at `PlayerStart` with health `100` and `Ammo` `10`. If `Kill bots` is still `Active`, `FailQuest` runs and the chain stops.
10. Drop a guard to health `0`. The spawner frees the slot at death and calls `OnBotKilled`. The corpse disappears after `3` seconds, and another bot of the same class can spawn on the `5` second timer while that spawner is under `3` live bots.
11. Press Play again. The journal shows `Kill bots` as `0 / 3`, `Reach the zone` as `0 / 1`, and `Pick up trophies` as `0 / 3`. The row numbers are `1`, `2`, and `3`. The screen prints `Kill bots` for `5` seconds. The zone and the spheres stay hidden.
12. Kill `3` bots. The kill row turns green and reads `3 / 3`. The green zone appears. The completed banner stays hidden. The screen prints `Reach the zone` for `5` seconds.
13. Press Play again and die before the third kill, while `Kill bots` is `Active`. The kill row turns red. The center banner reads `MISSION IS FAILED` and leaves after `5` seconds. The zone does not appear.
14. Press Play again, finish the `3` kills, and die without entering the zone. After respawn the zone is still there, the row still reads `0 / 1`, and that quest stays `Active`.
15. Walk into the zone. The row reads `1 / 1` and turns green. The zone hides. Three yellow spheres appear. The screen prints `Pick up trophies` for `5` seconds.
16. Take one sphere. The row reads `1 / 3`. Die. After respawn the row still reads `1 / 3`, that sphere is gone, and the other two remain.
17. Take the other two. The row reads `3 / 3` and turns green. The center banner reads `MISSION IS COMPLETED` and leaves after `5` seconds.
