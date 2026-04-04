# FPS 联机项目 UI MVC 架构设计

## 设计目标

为 FPS 联机项目设计一套基于现有框架（[BasePanel](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/UI/BasePanel.cs#13-108)、[UIManager](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/UI/UIManager.cs#35-52)、[EventCenter](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/Event/EventCenter.cs#40-152)）的 **MVC 架构**，满足：
- 数据与视图彻底解耦
- 无痛接入 Mirror 网络同步（服务端权威）
- 可扩展：新增 UI 面板无需修改已有代码

---

## 核心架构总览

```mermaid
graph TB
    subgraph Server["🖥️ 服务器端"]
        GameLogic["游戏逻辑<br/>(伤害判定/弹药消耗等)"]
        SyncVar["SyncVar / ClientRpc"]
    end

    subgraph Client["🎮 客户端"]
        subgraph Controller["Controller 层"]
            NetCtrl["网络控制器<br/>(NetworkBehaviour)<br/>如 PlayerHealth"]
            LocalCtrl["本地控制器<br/>如 WeaponController"]
        end

        subgraph Model["Model 层"]
            PlayerModel["PlayerModel<br/>(HP, Armor, 玩家状态)"]
            WeaponModel["WeaponModel<br/>(弹药, 武器名, 开火模式)"]
            MatchModel["MatchModel<br/>(比分, 倒计时, 击杀信息)"]
        end

        subgraph EventBus["EventCenter (事件总线)"]
            Events["OnHpChanged<br/>OnAmmoChanged<br/>OnKillFeed<br/>OnMatchTimeChanged<br/>..."]
        end

        subgraph View["View 层 (BasePanel 子类)"]
            HUD["PlayerHUDPanel<br/>(血条/护甲/弹药)"]
            Crosshair["CrosshairPanel<br/>(准星)"]
            KillFeed["KillFeedPanel<br/>(击杀信息)"]
            Scoreboard["ScoreboardPanel<br/>(计分板)"]
            Settings["SettingsPanel<br/>(设置菜单)"]
            Pause["PausePanel<br/>(ESC菜单)"]
        end
    end

    GameLogic --> SyncVar
    SyncVar --> NetCtrl
    NetCtrl -->|"写入数据"| Model
    LocalCtrl -->|"写入数据"| Model
    Model -->|"EventTrigger"| EventBus
    EventBus -->|"AddEventListener"| View
    View -.->|"用户操作回调"| Controller
```

---

## 三层职责定义

### 1. Model 层 — 纯数据 + 广播变化

| 原则 | 说明 |
|------|------|
| **纯 C# 单例** | 继承 `BaseManager<T>`，不挂 GameObject |
| **不引用任何 View / Controller** | Model 不知道谁在用它 |
| **数据修改唯一入口** | 所有 Setter 内部通过 [EventCenter](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/Event/EventCenter.cs#40-152) 广播 |
| **只存本地玩家数据** | 远程玩家的 UI（如头顶血条）用独立的世界空间 View 处理 |

建议创建以下 Model：

| Model 类 | 管理的数据 | 广播的事件 |
|-----------|-----------|-----------|
| `PlayerModel` | HP, MaxHP, Armor, 存活状态 | `E_UIEvent.PlayerHpChanged`, `PlayerArmorChanged`, `PlayerDied` |
| `WeaponModel` | 当前弹药, 备弹, 武器名, 开火模式 | `E_UIEvent.AmmoChanged`, `WeaponSwitched` |
| `MatchModel` | 比赛剩余时间, 双方比分, 击杀记录列表 | `E_UIEvent.MatchTimeChanged`, `KillFeedAdded`, `ScoreChanged` |

> [!TIP]
> **事件名用枚举代替字符串**

建议定义 `E_UIEvent` 枚举，避免事件名拼写错误：
```
E_UIEvent.PlayerHpChanged
E_UIEvent.AmmoChanged
E_UIEvent.KillFeedAdded
...
```
但由于现有 [EventCenter](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/Event/EventCenter.cs#40-152) 使用 `string` 作为 key，可以用 `.ToString()` 转换，或者保持字符串常量类（`UIEventConst`）也行。

---

### 2. View 层 — 监听事件 + 刷新控件

| 原则 | 说明 |
|------|------|
| **继承 [BasePanel](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/UI/BasePanel.cs#13-108)** | 复用自动控件查找、`ShowMe/HideMe` 生命周期 |
| **ShowMe 中 AddEventListener** | 面板显示时订阅事件 |
| **HideMe 中 RemoveEventListener** | 面板隐藏时取消订阅，**防止内存泄漏** |
| **绝不写业务逻辑** | View 只做：接收数据 → 刷新控件 |
| **按钮点击等交互通过 EventCenter 通知 Controller** | View 不直接调用 Controller |

#### View 的生命周期模板

```
ShowMe() {
    订阅事件 (EventCenter.AddEventListener)
    主动从 Model 拉取当前数据做初始化显示
}

HideMe() {
    取消所有事件订阅 (EventCenter.RemoveEventListener)
}

OnXxxChanged(data) {
    刷新对应的UI控件
}
```

#### FPS 游戏常见 Panel 规划

| Panel | 所在层级 | 功能 | 监听的事件 |
|-------|---------|------|-----------|
| `PlayerHUDPanel` | Bot | 血条、护甲条、弹药数 | `HpChanged`, `ArmorChanged`, `AmmoChanged` |
| `CrosshairPanel` | Mid | 动态准星（射击时扩散） | `FireStateChanged`, `WeaponSwitched` |
| `KillFeedPanel` | Top | 右上角击杀信息流 | `KillFeedAdded` |
| `ScoreboardPanel` | Top | 按 Tab 显示的计分板 | `ScoreChanged`, `PlayerJoined/Left` |
| `PauseMenuPanel` | System | ESC 暂停菜单 | 无（按钮点击回调） |
| `SettingsPanel` | System | 灵敏度/音量等设置 | 无 |
| `DamageIndicatorPanel` | Mid | 受击方向提示 | `PlayerDamaged` |
| `InteractionPanel` | Mid | "按 F 拾取" 提示 | `InteractionAvailable` |

---

### 3. Controller 层 — 业务逻辑 + 写入 Model

| 原则 | 说明 |
|------|------|
| **网络相关逻辑用 `NetworkBehaviour`** | 服务端权威判定（伤害、弹药），通过 `SyncVar hook` 写入 Model |
| **纯本地逻辑用普通 MonoBehaviour** | 如准星扩散计算、暂停菜单开关 |
| **Controller 不引用 View** | 只通过 Model 的 Setter 间接触发 UI 刷新 |

---

## 网络同步与 UI 的衔接流程

### 核心流程：服务端权威 → SyncVar → Model → View

```mermaid
sequenceDiagram
    participant S as Server (权威)
    participant C as Client (本地)
    participant Ctrl as Controller<br/>(NetworkBehaviour)
    participant M as Model<br/>(PlayerModel)
    participant EC as EventCenter
    participant V as View<br/>(HUDPanel)

    S->>S: 射线命中 → TakeDamage(20)
    S->>C: SyncVar currentHp: 100→80
    C->>Ctrl: OnHpChanged(100, 80) hook触发
    Ctrl->>M: PlayerModel.SetHP(80)
    M->>EC: EventTrigger("HpChanged", 80)
    EC->>V: UpdateHpBar(80)
    V->>V: 刷新 Slider.value
```

### 为什么不让 SyncVar hook 直接刷新 UI？

> [!IMPORTANT]
> **SyncVar hook → Model → EventCenter → View** 看似多了一层，但关键好处是：
> 1. **一处数据变更，N 个 View 同时收到** — 血条、受击闪红、死亡面板都能监听同一事件
> 2. **Host 玩家也走同一条路径** — Host 没有 SyncVar hook（本地直接改数据），但 Model.SetHP 仍然会广播，View 不需要区分 Host/Client
> 3. **离线模式 / 单机测试时** — 只要有人调 `Model.SetHP()`，UI 就能正常工作，不依赖网络

---

## 目录结构建议

```
Assets/Scripts/
├── Framework/              # 已有框架（不动）
│   ├── UI/
│   │   ├── BasePanel.cs
│   │   └── UIManager.cs
│   ├── Event/
│   │   └── EventCenter.cs
│   └── Base/
│       └── BaseManager.cs
│
├── UI/                     # 所有 UI 相关代码
│   ├── Model/              # ← Model 层
│   │   ├── PlayerModel.cs
│   │   ├── WeaponModel.cs
│   │   └── MatchModel.cs
│   │
│   ├── View/               # ← View 层 (Panel 脚本)
│   │   ├── PlayerHUDPanel.cs
│   │   ├── CrosshairPanel.cs
│   │   ├── KillFeedPanel.cs
│   │   ├── ScoreboardPanel.cs
│   │   ├── PauseMenuPanel.cs
│   │   └── DamageIndicatorPanel.cs
│   │
│   └── UIEventConst.cs     # ← 事件名常量定义
│
├── Player/                 # Controller 层的一部分
│   ├── PlayerEntity.cs
│   └── PlayerHealth.cs     # ← 网络Controller (挂在玩家预制体)
│
├── Network/
│   └── NetworkPlayer.cs
│
└── Weapons/
    └── WeaponController.cs # ← 也是 Controller (弹药逻辑)
```

---

## 典型功能示例：完整数据流

### 示例 1：玩家受伤 → HUD 血条更新

```
1. Server: PlayerHealth.TakeDamage(20)
      ↓ SyncVar hook
2. Client: PlayerHealth.OnHpChanged(100, 80)
      ↓
3. PlayerModel.GetInstance().SetHP(80)
      ↓ 内部 EventTrigger
4. EventCenter → "HpChanged" → 80
      ↓
5. PlayerHUDPanel.UpdateHpBar(80)  → Slider.value = 0.8
6. DamageIndicatorPanel.Flash()    → 屏幕闪红
```

### 示例 2：射击 → 弹药数更新

```
1. Server: WeaponController.ExecuteFire()
      ↓ 扣除弹药 → SyncVar
2. Client: WeaponController.OnAmmoChanged(30, 29)
      ↓
3. WeaponModel.GetInstance().SetCurrentAmmo(29)
      ↓ EventTrigger
4. EventCenter → "AmmoChanged" → {current:29, max:30}
      ↓
5. PlayerHUDPanel.UpdateAmmo(29, 30) → Text = "29/30"
```

### 示例 3：击杀事件 → KillFeed

```
1. Server: 检测到玩家死亡 → RpcOnKill(killer, victim, weapon)
      ↓ ClientRpc
2. Client: MatchModel.GetInstance().AddKillFeed(killer, victim, weapon)
      ↓ EventTrigger
3. EventCenter → "KillFeedAdded" → KillFeedData
      ↓
4. KillFeedPanel.AddEntry(data) → 在右上角插入一行击杀信息
```

---

## 关键设计决策

### Q1: Model 是单例还是按玩家实例化？

**推荐：本地玩家用单例 Model，远程玩家不用 Model**

- `PlayerModel` 单例只存**本地玩家**的数据（HUD 只显示自己的血量弹药）
- 远程玩家的 UI（如头顶血条）直接用世界空间 Canvas + 独立的小脚本，从该玩家的 `SyncVar` 读取，不走 Model 层

### Q2: View 如何与 Controller 交互（如按钮点击）？

**推荐：View 通过 EventCenter 发"用户意图"事件，Controller 监听**

```
PauseMenuPanel 点击"继续游戏"
    ↓ EventTrigger("ResumeGame")
GameFlowController 监听 → 隐藏面板 + 恢复时间
```

这样 View 不需要持有任何 Controller 的引用。

### Q3: 何时 ShowPanel？

| 场景 | 触发点 |
|------|--------|
| 游戏开始 | `NetworkPlayer.OnStartLocalPlayer()` 中调用 `UIManager.ShowPanel<PlayerHUDPanel>(...)` |
| 按 Tab | `PlayerInputBuffer` 中监听 Tab → `UIManager.ShowPanel<ScoreboardPanel>(...)` |
| 按 ESC | 输入系统 → `UIManager.ShowPanel<PauseMenuPanel>(...)` |
| 玩家死亡 | `PlayerModel.OnDied` 事件 → 自动弹出死亡面板 |

### Q4: Host 和 Client 的 UI 路径是否一致？

**是的，完全一致。** 无论 Host 还是 Client：
- Controller 都是调用 `Model.SetXxx()` 来更新数据
- Host 的区别仅在于 SyncVar hook 不触发（因为数据在本地直接改），但 Controller 在服务端逻辑中同样会调用 `Model.SetXxx()`
- 所以 View 层完全不需要区分网络身份

---

## 架构优势总结

| 优势 | 说明 |
|------|------|
| 🔌 **即插即用** | 新增面板只需：继承 [BasePanel](file:///e:/UnityProject/FPS/Assets/Scripts/Framework/UI/BasePanel.cs#13-108) + 监听事件，零侵入 |
| 🌐 **网络透明** | View 层完全不知道数据来自网络还是本地 |
| 🧪 **便于测试** | 单机模式下直接调 `Model.SetHP()` 即可测试 UI |
| 🔄 **一事件多响应** | 一次 `HpChanged` 可以同时驱动血条、屏幕闪红、死亡判定 |
| 📐 **职责清晰** | 改 UI 不碰逻辑，改逻辑不碰 UI |
