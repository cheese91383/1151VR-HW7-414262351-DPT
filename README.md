# 1151VR-HW7-414262351-DPT

- YouTube : <你的YouTube連結>
- GitHub : <https://github.com/cheese91383/1151VR-HW7-414262351-DPT>

![screenshot1](readme/image/screenshot1.png)
![screenshot2](readme/image/screenshot2.png)
![screenshot3](readme/image/screenshot3.png)
![screenshot4](readme/image/screenshot4.png)

## 成品功能

- 3D 專案，主角是 KayKit Adventurers 的 Barbarian 3D 角色（CC0 免費素材），站在草地上。
- 掉落物有三種：金幣 $1000、銀幣 $100、銅幣 $10，都是 3D 模型，硬幣兩面有金額的數字浮雕，掉落時會旋轉。
- 硬幣從畫面上方往下掉，X 位置在畫面左到右之間隨機；掉出畫面（掉進地面）就自動 Destroy。
- 角色接住硬幣時觸發事件：角色跳一下、播放音效、冒出「+1000」飄字，並通知導演加錢。
- 金幣、銀幣、銅幣各做成 Prefab，各自有一個產生器（Factory），每隔一定時間在隨機位置產生，Interval、Speed、Rate 都可以在 Inspector 調整。
- UI 左上顯示所持金錢 Money，右上顯示倒數時間 Timer（60 秒，剩 10 秒變紅色）。
- 導演負責更新 UI、接收角色通知更新金錢，時間到停止遊戲（停止產生、清除硬幣、角色不能移動），顯示結算畫面：總金額、每種硬幣接到幾枚、最高紀錄，可以按 RESTART 重玩。

## 操作方式

| 操作 | 功能 |
|---|---|
| A / D 或 ← / → | 角色左右移動 |
| 按住滑鼠左鍵 | 角色往滑鼠的位置跑 |
| START 按鈕、空白鍵、Enter | 開始遊戲 / 重新開始 |

## 製作流程

### 1. 遊戲設計

| 步驟 | 內容 |
|---|---|
| ① 列出物件 | 地面、3D 角色、金幣、銀幣、銅幣、Money UI、Timer UI |
| ② 控制器腳本 | 角色控制器（PlayerController）、硬幣控制器（CoinController，三種硬幣共用） |
| ③ 產生器腳本 | 硬幣工廠（CoinFactory，金銀銅各一個） |
| ④ 導演腳本 | GameDirector：管理金錢與時間、更新 UI、時間到停止遊戲 |
| ⑤ 編寫順序 | 硬幣掉落 → 角色移動 → 碰撞偵測 → Prefab 與產生器 → UI 與導演 |

### 2. 建立專案與場景

- Unity 6（6000.x）建立 3D 專案（Universal 3D），場景存成 `Assets/Scenes/GameScene`，Game 視窗 1920×1080。
- 地面：Plane，Scale (3, 1, 2)，草綠色材質。
- 相機：Position (0, 2.6, -7)，Rotation (8, 0, 0)，從正面稍微往下看。
- 3D 角色與硬幣：角色是 KayKit 的 `Barbarian.fbx`（有骨架、T-pose、沒有動畫檔），縮小成 0.7 倍；硬幣是自己用 Blender（Python bpy）製作的 low poly 模型 `GoldCoin.fbx`、`SilverCoin.fbx`、`CopperCoin.fbx`，兩面有金額浮雕。

![models](readme/image/models.png)

### 3. 角色與碰撞設定

- `Player`（空物件，Tag = Player）底下放 Barbarian 模型（Scale 0.7）。
- Player：Capsule Collider（Center 0, 0.8, 0、Radius 0.4、Height 1.6）、Rigidbody（不使用重力、Is Kinematic）。
- 硬幣：Sphere Collider（Is Trigger、Radius 0.45）、Rigidbody（不使用重力、Is Kinematic）、CoinController（Value 1000 / 100 / 10），拖進 `Assets/Prefabs` 做成 Prefab。

### 4. 腳本

放在 `Assets/Scripts`：

| 腳本 | 掛在 | 功能 |
|---|---|---|
| `CoinController.cs` | GoldCoin、SilverCoin、CopperCoin Prefab | 往下掉並旋轉、掉出畫面自動 Destroy、被角色接住時觸發事件通知角色 |
| `CoinFactory.cs` | GoldFactory、SilverFactory、CopperFactory | 每隔 Interval 秒、以 Rate 機率在畫面上方隨機 X 產生硬幣，Speed 為掉落速度 |
| `PlayerController.cs` | Player | 鍵盤/滑鼠左右移動、限制在畫面內、程式走路動畫、接到硬幣播放音效並通知導演 |
| `GameDirector.cs` | GameDirector | 更新 Money/Timer UI、AddMoney 接收角色通知、60 秒倒數、時間到停止遊戲、開始與結算畫面 |
| `ScreenArea.cs` | （不用掛） | 從相機射出射線算出畫面左右邊界、上緣、是否已經掉出畫面 |
| `GameInput.cs` | （不用掛） | 同時支援舊版 Input Manager 與新版 Input System |

| 功能 | 做法 |
|---|---|
| 從上方往下掉 | `transform.Translate(0, -fallSpeed * Time.deltaTime, 0, Space.World)`，乘上 deltaTime 讓不同電腦速度一樣；用 Space.World，硬幣自轉不會影響掉落方向。 |
| 畫面由左至右隨機掉落 | `Camera.ViewportPointToRay` 從畫面左緣 (0, 0.5) 和右緣 (1, 0.5) 射出射線，和角色所在的 Z = 0 平面求交點，得到畫面左右邊界，再用 `Random.Range(minX, maxX)` 隨機取 X；Y 用畫面上緣 (x, 1) 的交點再往上一點，硬幣會從畫面外掉進來。換解析度或移動相機都會自動跟著變。 |
| 掉出畫面自動 Destroy | 每幀用 `WorldToViewportPoint` 檢查，viewport 的 y 小於 0（畫面下方）或掉進地面（y < -0.5）就 `Destroy(gameObject)`。 |
| 碰撞偵測 | 硬幣的 Collider 勾 Is Trigger 並加上 Rigidbody，角色進入時硬幣的 `OnTriggerEnter` 被呼叫，用 `CompareTag("Player")` 確認是角色。 |
| 被角色接住觸發事件 | 硬幣呼叫角色的 `CatchCoin(this)`，角色播放音效、跳一下，再呼叫導演的 `AddMoney(value)`，導演加錢後更新 UI（角色 → 導演 → UI 的通知流程）。硬幣最後 Destroy 自己，並用 `caught` 旗標避免同一枚被算兩次。 |
| Prefab | 三種硬幣共用同一支 CoinController，只有模型和 Value 不同，各自存成 Prefab。 |
| Factory | `timer += Time.deltaTime`，超過 Interval 就 `timer -= interval`，再用 `Random.value > rate` 決定這次要不要產生，最後 `Instantiate(prefab, 位置, 旋轉)`，並把 Speed（加減一點隨機）設給硬幣的 fallSpeed。三個工廠的計時器起點隨機，不會同時掉。 |
| 參數可調整 | Interval、Speed、Rate 都是 public 欄位，可以在 Inspector 直接改；也有 `SetParameter()` 讓其他腳本一次修改。 |
| 角色不跑出畫面 | 用同樣的方式算出畫面左右邊界，`Mathf.Clamp` 限制角色的 X。 |
| 走路動畫 | Barbarian 沒有動畫檔，用程式找出骨架的 upperarm / upperleg，先把 T-pose 平舉的手臂用 `Quaternion.FromToRotation` 放下來，再以 `Mathf.Sin` 繞角色的左右軸前後擺動；身體轉向移動方向，接到硬幣時用正弦曲線跳一下。 |
| 倒數與停止遊戲 | 導演每幀 `time -= Time.deltaTime`，小於 0 時狀態改成 End，`IsPlaying` 變成 false：工廠停止產生、角色不能移動，並清掉場上的硬幣。 |
| 開始與結算畫面、飄字 | 用 `OnGUI` 畫，以 1920×1080 為基準縮放，不需要 EventSystem；最高紀錄用 `PlayerPrefs` 存。 |

### 5. 產生器參數

| 硬幣 | 金額 | Interval | Speed | Rate | 設計 |
|---|---|---|---|---|---|
| 金幣 | $1000 | 3 秒 | 5 | 0.6 | 最值錢，最少、最快，看到就要衝過去 |
| 銀幣 | $100 | 1.5 秒 | 4 | 0.8 | 中間 |
| 銅幣 | $10 | 0.7 秒 | 3 | 1.0 | 最多、最慢，隨手就能接 |

### 6. UI

- Canvas：Scale With Screen Size，Reference Resolution 1920×1080。
- `Money`（左上）：顯示 `Money: $1,230`。
- `Timer`（右上）：顯示 `Time: 60`，剩 10 秒變紅色。
- 開始畫面、結算畫面、+1000 飄字由 GameDirector 的 OnGUI 畫出。

## 上傳 GitHub

- GitHub 建立 public repository `1151VR-HW7-414262351-DPT`，.gitignore 選 Unity。
- 上傳專案的 `Assets`、`Packages`、`ProjectSettings` 資料夾和 README.md、readme 資料夾（截圖）。
- Settings > Collaborators 加入 cchu.fju@gmail.com。
- 用 Xbox Game Bar（Win + Alt + R）錄製遊玩畫面，上傳到 YouTube。
