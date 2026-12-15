# Smart Room Demo · 虚拟智能客厅

[![Smart Room CI Pipeline](https://github.com/lbg926248-cell/smart-room-demo/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/lbg926248-cell/smart-room-demo/actions/workflows/ci.yml)

在遥控器上调节亮度，观察 3D 客厅里的灯光渐变。点击房间里的灯泡，遥控器也会同步更新。网页遥控器、Three.js 房间与 Unity 桌面客户端共用 FastAPI 维护的房间状态，无需安装 Node.js 或数据库。

## 全栈 Docker Compose 一键启动

准备好完整项目目录，启动 Docker Desktop（Linux 容器模式）。无需在宿主机安装 Python、Node.js 或 MQTT 服务。首次构建需要联网下载镜像和 Python 依赖，3D 页面还需访问 Three.js CDN。请先停止占用 8000 端口的本地 Uvicorn 和重复运行的模拟器，确保 8080 与 1884 端口可用。

在包含 `docker-compose.yml` 的项目根目录运行：

```sh
docker-compose up -d --build
docker-compose ps
```

若终端只提供新版插件命令，可将 `docker-compose` 替换为 `docker compose`。确认以下四个服务均为 `Up` 后，在运行 Docker 的电脑上打开两个网页。

| 服务 | 访问入口或用途 |
| --- | --- |
| frontend | Nginx 提供 [遥控器](http://localhost:8080/controller.html) 和 [3D 客厅](http://localhost:8080/vr_room.html) |
| backend | [API 文档](http://localhost:8000/docs)、[房间状态](http://localhost:8000/api/state) 和 `ws://localhost:8000/ws` |
| simulator | 每 3 秒上报室温，无需宿主机端口 |
| mosquitto | 宿主机 `127.0.0.1:1884`，容器网络 `mosquitto:1883` |

等待几秒，确认两页显示相同的实时室温。用遥控器开灯，观察 3D 客厅变化。网页通过浏览器的 localhost 直接访问后端。8000 和 8080 映射到宿主机所有接口，服务没有登录鉴权，请在可信网络中演示。

查看日志、校验配置或停止整套服务：

```sh
docker-compose logs --tail=30 backend simulator
docker-compose config
docker-compose down
```

停止后房间内存状态会重置。修改 Python 代码或依赖后重新运行启动命令；前端目录以只读方式挂载，修改 HTML 后刷新即可。Unity 编辑器仍在宿主机运行，可直接连接容器后端。

## 本地 Python 开发（与全栈部署二选一）

以下命令适用于 Windows PowerShell。准备 Python 3.9（与 CI 一致）和支持 WebGL 的现代浏览器。3D 页面需要联网从 npmmirror 加载 Three.js 0.160.0、OrbitControls 和 VRButton。

### 首次安装

已有仓库时直接进入项目根目录，跳过前两行。已有可用的 `.venv` 时可跳过创建环境的命令。

```powershell
git clone https://github.com/lbg926248-cell/smart-room-demo.git
Set-Location smart-room-demo
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

### 启动 Docker Mosquitto 和模拟传感器

如需实时室温，先启动 Docker Desktop，在仓库根目录执行以下命令。只使用灯光和目标温度控制时可跳过此节。

```powershell
docker compose up -d mosquitto
docker compose ps
```

确认 `smart-room-mqtt` 显示 `Up`，端口为 `127.0.0.1:1884->1883/tcp`。如使用独立版 Compose，可将 `docker compose` 换为 `docker-compose`。Mosquitto 允许匿名连接，宿主机仅绑定回环地址，保留 1883 端口给原有 EMQX。后端和模拟器默认使用 `127.0.0.1:1884`。同一 Compose 网络内的客户端可设置 `MQTT_BROKER_HOST=mosquitto` 和 `MQTT_BROKER_PORT=1883`。

另开一个 PowerShell 窗口，在仓库根目录运行传感器，保持窗口开启，然后按下一节启动后端和网页。

```powershell
.\.venv\Scripts\python.exe simulator/virtual_sensor.py
```

模拟器每 3 秒向 `smartroom/living_room/telemetry` 发布一次模拟读数。网页遥控器和 3D 悬浮牌分别显示目标温度（`ac_temp`）与实时室温（`current_temp`，保留一位小数）。模拟读数独立于空调设定。首次收到数据前或连续 12 秒未收到数据时，遥控器显示“等待上报”，3D 牌显示 `--°C`。

按 Ctrl+C 停止传感器，使用 `docker compose stop mosquitto` 停止本项目的消息服务。

### 一次启动后端和两个页面

在仓库根目录整段执行。脚本会等待 API 就绪，再用默认浏览器打开遥控器和 3D 房间。请先确保 8000 端口空闲。

```powershell
$server = Start-Process -FilePath "$PWD\.venv\Scripts\python.exe" -ArgumentList '-m uvicorn backend.main:app --host 127.0.0.1 --port 8000' -WindowStyle Hidden -PassThru
$ready = $false
for ($i = 0; $i -lt 30; $i++) {
    Start-Sleep -Milliseconds 500
    if ($server.HasExited) { break }
    try {
        $null = Invoke-RestMethod http://127.0.0.1:8000/api/state -TimeoutSec 1
        $ready = $true
        break
    } catch { continue }
}
if (-not $ready) { throw '后端未就绪，请检查依赖和端口，或使用下方前台命令查看日志。' }
Start-Process .\frontend\controller.html
Start-Process .\frontend\vr_room.html
```

在同一 PowerShell 窗口执行 `$server | Stop-Process` 停止服务。若要查看日志和自动重载，可改用前台命令 `.\.venv\Scripts\python.exe -m uvicorn backend.main:app --reload`，再双击两个 HTML 文件。按 Ctrl+C 停止前台服务。

### 快速验收

1. 两个页面均显示“实时同步”。初始灯光关闭，亮度为 80%，空调设为 26°C。
2. 关灯时拖动亮度滑块，确认页面提示“请先打开灯光”，亮度恢复原值。
3. 开灯后调整亮度和温度，观察房间光照与温度牌。点击 3D 灯泡，确认遥控器同步关灯。
4. 拖拽旋转视角，滚轮缩放。沉浸模式需要支持 WebXR 的设备、浏览器及安全上下文。没有头显也可用普通 3D 视图。

两个网页固定连接本机 `localhost:8000`。手机或独立头显上的 localhost 指向设备自身，跨设备演示需另行配置可访问的服务地址和安全连接。

### 在 Unity 中打开客厅（可选）

1. 先启动上面的 FastAPI 服务。只使用 Unity 时，也可以在仓库根目录单独运行 `.\.venv\Scripts\python.exe -m uvicorn backend.main:app`。
2. 在 Unity Hub 中添加 [unity-client](unity-client/) 目录，使用 **Unity 2022.3.62f3c1** 打开。首次导入时 Unity 会自动生成本地缓存。
3. 双击 `Assets/Scenes/LivingRoom.unity`，按 **Play**，点击 **Game** 视图。左上角显示 **LIVE** 表示已连接。
4. 在网页遥控器中开灯、调亮度和温度，观察 Unity 中的灯光和温度牌。点击 Unity 灯泡或按空格，确认网页开关同步变化。左键拖动环视，滚轮缩放，按 R 复位。

若显示 **Reconnecting...**，检查 [后端状态](http://localhost:8000/api/state) 和场景中 **Smart Room → Room Client → Server** 的地址（默认 `http://localhost:8000`）。当前 Unity 客户端支持桌面交互，WebXR 入口位于 Three.js 网页。

## 系统架构

```mermaid
flowchart LR
    N["Nginx · 8080"] -->|提供网页| C
    N -->|提供网页| V
    C["Web 遥控器"] -->|GET /api/state| A["FastAPI"]
    V["Three.js 虚拟房间"] -->|GET /api/state| A
    U["Unity 桌面客厅"] -->|GET /api/state| A
    U -->|POST /api/control| A
    C -->|POST /api/control| A
    V -->|POST /api/control| A
    A <-->|读取与校验后更新| S[("进程内房间状态")]
    T["模拟传感器"] -->|每 3 秒发布 telemetry| M["Mosquitto · Docker"]
    M -->|订阅 telemetry| A
    A -->|发布 command| M
    A -->|控制状态或室温更新| W["WebSocket /ws"]
    W -->|JSON 广播| C
    W -->|JSON 广播| V
    W -->|JSON 广播| U
```

控制通过校验后，后端向 `smartroom/living_room/command` 发布控制状态。实时室温由后端订阅遥测主题后经 WebSocket 推送，无需浏览器直连 MQTT。

页面加载和 WebSocket 重连后均通过 HTTP 读取状态。写入成功时，发起方收到完整状态，所有在线客户端也会收到广播。校验失败时，服务端返回 HTTP 400，保留原状态且不广播。

| 接口 | 用途 |
| --- | --- |
| `GET /api/state` | 获取 `room_id`、`light_on`、`brightness`、`ac_temp` |
| `POST /api/control` | 提交部分或全部字段，例如 `{"light_on":true,"brightness":60}` |
| `ws://localhost:8000/ws` | 接收每次成功更新后的完整 JSON |

亮度为 0–100 的整数，温度为 16–30 的整数，均含边界。关灯时更改亮度需在同一请求中传入 `"light_on": true`。完整约定见 [SPEC.md](SPEC.md)，启动后可打开 [API 调试页面](http://localhost:8000/docs)。

状态保存在单个服务进程中，重启后重置。请使用单个 worker。当前配置允许跨域且没有鉴权，适用于本机演示。

## 目录结构

```text
smart-room-demo/
├── .github/workflows/ci.yml   GitHub Actions 回归测试
├── backend/main.py            接口、状态校验与 WebSocket 广播
├── frontend/
│   ├── controller.html        响应式遥控器
│   └── vr_room.html           3D 场景与 WebXR 入口
├── unity-client/              Unity 桌面客户端
│   ├── Assets/
│   │   ├── Scenes/            LivingRoom.unity 客厅场景
│   │   ├── Scripts/           RoomClient.cs 网络同步与交互
│   │   ├── Materials/         房间和家具材质
│   │   └── Editor/            场景生成与联调工具
│   ├── Packages/              包清单及版本锁定
│   └── ProjectSettings/       编辑器版本及工程配置
├── Dockerfile                 后端与模拟器共用的 Python 镜像定义
├── docker-compose.yml         四服务编排与端口映射
├── mosquitto/mosquitto.conf   本地测试用 Broker 配置
├── simulator/virtual_sensor.py 模拟室温传感器
├── tests/test_api.py          API 与 WebSocket 测试
├── .gitignore                 排除虚拟环境与测试缓存
├── requirements.txt           Python 依赖版本
├── SPEC.md                    接口与业务规约
└── README.md                  开发和运行说明
```

## 自动化测试与 CI

在项目根目录运行，无需预先启动服务。

```powershell
.\.venv\Scripts\python.exe -m pytest -v
```

pytest 通过 FastAPI TestClient 创建独立应用，覆盖初始状态、开关灯、温度与亮度边界、非法类型、关灯限制、失败时状态不变、多客户端广播及 CORS 预检。

推送到 `main` 或向 `main` 发起拉取请求时，[Smart Room CI Pipeline](https://github.com/lbg926248-cell/smart-room-demo/actions/workflows/ci.yml) 在 Ubuntu 24.04 上配置 Python 3.9，安装依赖并执行 `python -m pytest -v`。流水线仅验证后端行为。Unity 编译与播放模式、网页渲染及头显交互需单独验证。
