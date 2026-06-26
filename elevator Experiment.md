# Elevator Experiment

## 背景

场景里有一个带 `BoxCollider` 的 Cube，挂了 `ElevatorSystem`，作为上下/左右移动平台。角色使用 Starter Assets 的 `ThirdPersonController`，底层是 `CharacterController`。

核心问题是：`CharacterController` 不会自动继承脚下平台的移动。电梯移动时，如果只移动电梯本身，角色会出现滑落、浮空、脚陷入平台、状态机误判空中、Game 视图抖动或模糊等问题。

## 最终有效方向

最终稳定下来的方向是：

1. 电梯先移动，并在同一帧产出 `DeltaPosition`。
2. 角色不作为电梯子物体。
3. 角色在一次 `_controller.Move(...)` 里合并平台位移和自身移动：

```csharp
Vector3 movingPlatformDelta = GetMovingPlatformDelta();
Vector3 characterMove = targetDirection.normalized * (_speed * Time.deltaTime) +
                        new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime;

_controller.Move(movingPlatformDelta + characterMove);
```

4. 电梯虽然带 Rigidbody，但不使用 `Rigidbody.MovePosition` 驱动当前方案，而是用 `transform.position + rb.position + Physics.SyncTransforms()` 保证 `CharacterController` 同一帧能看到正确的 collider 位置。
5. Cinemachine 关闭 Noise，并使用比较小的 damping，避免相机把微小接触修正放大成视觉抖动。

## ElevatorSystem 改动

### 执行顺序

给电梯加了：

```csharp
[DefaultExecutionOrder(-100)]
public class ElevatorSystem : MonoBehaviour
```

想法：让电梯在普通脚本之前更新。角色在 `Update()` 里移动时，可以读到电梯这一帧已经算好的 `DeltaPosition`。

### 保存和恢复状态

增加了 `SaveId` 和 `PlayerPrefs` 保存：

```csharp
[SerializeField] private string SaveId;

private string SaveKey
{
    get
    {
        string id = string.IsNullOrEmpty(SaveId) ? gameObject.name : SaveId;
        return $"ElevatorSystem.{gameObject.scene.name}.{id}.IsAtStartPos";
    }
}
```

启动时读取：

```csharp
IsAtStartPos = PlayerPrefs.GetInt(SaveKey, 1) == 1;
ResetPos();
```

移动完成后提交状态：

```csharp
private void CommitStatus(bool isAtStart)
{
    IsAtStartPos = isAtStart;
    PlayerPrefs.SetInt(SaveKey, IsAtStartPos ? 1 : 0);
    PlayerPrefs.Save();
}
```

想法：不要在移动开始时切换状态。只有移动真正到达目标点后，才提交“当前在起点/终点”。这样中途停止或打断时不会提前保存错误状态。

### 从 Coroutine 改为 Update 驱动

原先是 Coroutine + `Vector3.Lerp`，`yield return null` 的时机在 `Update` 和 `LateUpdate` 之间，容易造成角色晚一帧追平台。

现在改成 `Update()` 内推进移动：

```csharp
void Update()
{
    DeltaPosition = Vector3.zero;

    if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
    {
        MoveElevator();
    }

    UpdateElevatorMovement();
}
```

移动进度由字段维护：

```csharp
private bool isMoving;
private bool movingTargetIsAtStart;
private Vector3 moveFromPosition;
private Vector3 moveToPosition;
private float moveTimer;
private float moveDuration;
```

想法：移动时序更明确，电梯先更新，角色后读取。

### DeltaPosition 的计算

电梯每次设置位置时计算：

```csharp
DeltaPosition = position - previousPosition;
previousPosition = position;
```

角色只读这个 delta，不直接猜平台速度。

### Rigidbody 处理

你给电梯加了 Rigidbody 后，脚本会获取并设置：

```csharp
rb = GetComponent<Rigidbody>();
if (rb != null)
{
    rb.isKinematic = true;
    rb.interpolation = RigidbodyInterpolation.Interpolate;
}
```

曾测试 `rb.MovePosition(position)`，但角色又是 `CharacterController`，消费平台位移发生在 `Update()`，`MovePosition` 属于物理节奏，二者不同步后角色又开始抖。

最终有效写法是：

```csharp
transform.position = position;
if (rb != null)
{
    rb.position = position;
    Physics.SyncTransforms();
}
```

想法：保留 Rigidbody/Collider 物理状态，但让 `CharacterController` 在同一帧立刻看到电梯 collider 的新位置。

## ThirdPersonController 改动

### GroundedCheck 顺序

Starter Assets 原本顺序是：

```csharp
JumpAndGravity();
GroundedCheck();
Move();
```

实验后改为：

```csharp
GroundedCheck();
JumpAndGravity();
Move();
```

想法：`JumpAndGravity()` 和 Animator 的 Grounded/FreeFall 状态应该使用本帧最新的地面检测结果，尤其是站在电梯上时。

### 检测脚下是否是电梯

新增：

```csharp
private bool _isOnMovingPlatform;
private const float _movingPlatformProbeDistance = 0.4f;
```

在 `GroundedCheck()` 中记录：

```csharp
_isOnMovingPlatform = TryGetMovingPlatformBelow(out _);
```

普通 Grounded 检测后，如果普通地面没检测到，但脚下是电梯，则补为 grounded：

```csharp
if (!Grounded && _isOnMovingPlatform)
{
    Grounded = true;
}
```

想法：下降平台时，普通 `CheckSphere` 可能短暂丢失地面，导致状态机误判 FreeFall。电梯脚下命中可以补救这个状态。

### 合并平台移动

角色移动时读取电梯 delta：

```csharp
private Vector3 GetMovingPlatformDelta()
{
    if (!Grounded)
    {
        return Vector3.zero;
    }

    if (!TryGetMovingPlatformBelow(out global::ElevatorSystem elevator))
    {
        return Vector3.zero;
    }

    return elevator.DeltaPosition;
}
```

然后一次性 Move：

```csharp
_controller.Move(movingPlatformDelta + characterMove);
```

想法：不要先 Move 角色，再在 `LateUpdate()` 额外补平台位移。多次 `CharacterController.Move()` 会多次碰撞解析，容易在上升平台时放大脚底接触抖动。

### 当前保留的角色逻辑

最终没有保留这些实验逻辑：

- 没有把角色 parent 到电梯。
- 没有站在电梯上强行跳过普通 Grounded 检测。
- 没有站在电梯上禁用重力累加。
- 没有站在电梯上把 `_verticalVelocity` 强制设成 `0`。

## Camera / Cinemachine 改动

### Cinemachine Brain

`MainCamera.prefab` 中：

```yaml
m_UpdateMethod: 1
```

想法：从 SmartUpdate 改为 LateUpdate，让相机跟随时序更稳定。

### Cinemachine Noise

`PlayerFollowCamera.prefab` 中：

```yaml
m_AmplitudeGain: 0
m_FrequencyGain: 0
```

想法：原本虚拟相机带 Noise，电梯上升时视觉上会像角色/平台在抖或模糊。关闭后角色抖动明显改善。

### Damping

当前实验参数：

```yaml
Damping: {x: 0.05, y: 0.05, z: 0.05}
```

实验中曾把 damping 完全设为 0，角色变得非常直接，但会把角色与平台之间的微小接触修正全部暴露出来，看起来像电梯抖。小 damping 可以吸收轻微视觉误差。

## CharacterController 参数实验

曾检查到 `PlayerArmature` 的 `CharacterController`：

```yaml
m_Radius: 0.28
m_StepOffset: 0.25
```

`Skin Width` 曾从较小值开始尝试。较小的 skin width 容易让角色和移动平台接触太紧，出现脚陷或接触抖动。当前 prefab 中观察到：

```yaml
m_SkinWidth: 0.0001
```

这个值可能是后续手动实验结果。结论是：`Skin Width` 会影响接触稳定性，但本次最终消除抖动的关键不是它，而是相机时序/Noise、平台 delta 同帧同步、以及 Rigidbody 不走 `MovePosition` 的组合。

## 试过但没有最终保留的方案

### 角色作为电梯子物体

实验内容：

```csharp
transform.SetParent(platform, true);
```

同时跳起/离开时恢复 parent。

结果：不作为最终方案保留。

原因：

- 容易和 `CharacterController` 自己的 Move 逻辑互相叠加。
- 跳起、离开平台、相机目标、未来旋转平台都会变复杂。
- 可能导致双倍跟随或层级时序问题。

### 站在电梯上强制 Grounded 并跳过普通检测

实验内容：如果脚下是电梯，直接：

```csharp
Grounded = true;
return;
```

结果：没有解决抖动。

原因：问题不只是状态机 Grounded，而是相机和 `CharacterController` 与平台 collider 的同帧同步问题。

### 站在电梯上禁用重力累加

实验内容：

```csharp
if (!_isOnMovingPlatform && _verticalVelocity < _terminalVelocity)
{
    _verticalVelocity += Gravity * Time.deltaTime;
}
```

结果：更糟，上升全程抖动。

原因：破坏了角色控制器原有的贴地/重力节奏，没有解决平台和相机同步根因。

### Rigidbody.MovePosition

实验内容：电梯有 Rigidbody 后，用：

```csharp
rb.MovePosition(position);
```

结果：角色又开始抖动。

原因：`MovePosition` 更适合 `FixedUpdate()` 的物理节奏，但角色是 `CharacterController`，移动和消费平台 delta 在 `Update()`。两边节奏不一致。

### DOTween

讨论过但没有使用。

结论：

- DOTween 可以让代码更好管理，完成回调、暂停、反向更舒服。
- 但 `transform.DOMove` 本质仍然是每帧改位置，不能自动解决 `CharacterController` 不继承平台位移的问题。
- `Rigidbody.DOMove(...).SetUpdate(UpdateType.Fixed)` 更物理，但仍要处理 `CharacterController` 与 FixedUpdate/Update 的节奏差。

## 当前结论

本项目当前最稳定的思路是：

1. 电梯由脚本在 `Update()` 中先更新。
2. 电梯每帧明确产出 `DeltaPosition`。
3. 角色在同一帧一次性 `_controller.Move(platformDelta + characterMove)`。
4. 电梯带 kinematic Rigidbody，但位置同步用 `transform.position + rb.position + Physics.SyncTransforms()`，不使用 `MovePosition`。
5. Cinemachine 关闭 Noise，Brain 使用 LateUpdate，保留很小 damping。
6. 不使用 parent 方案。

这套方案的关键不是让物理系统自动带着角色走，而是主动把平台本帧位移喂给 `CharacterController`，并确保相机、collider、角色移动在同一帧里看到一致的位置。
