# 虚拟智能家居控制室 - 系统接口与业务规约 (SPEC)

## 1. 核心设备状态模型 (JSON)
系统全局维护一个房间状态对象，所有前后端通信必须严格使用以下字段名与数据类型：
```json
{
  "room_id": "living_room",
  "light_on": false,
  "brightness": 80,
  "ac_temp": 26
}
```

## 2. 业务硬性校验规则 (Backend Validation)
后端接收到任何状态修改请求时，必须执行以下校验，违规必须拒绝修改并返回 HTTP 400 状态码及错误信息：

- **空调温度限制**：`ac_temp` 必须是整数，且范围严格限制在 16 到 30 之间（含边界）。
- **灯光亮度限制**：`brightness` 必须是整数，且范围严格限制在 0 到 100 之间（含边界）。
- **状态依赖规则**：当灯光处于关闭状态（`light_on` 为 `false`）且当前请求未同时将其设为 `true` 时，禁止单独调节 `brightness`（返回 400 错误：“请先打开灯光”）。

## 3. RESTful API 接口定义
- **获取当前状态**：`GET /api/state`
  - 成功返回：`200 OK` + 当前状态 JSON。
- **控制设备状态**：`POST /api/control`
  - 请求体：包含需要修改的部分或全部字段的 JSON（例如 `{"light_on": true}` 或 `{"ac_temp": 24}`）。
  - 成功返回：`200 OK` + 更新后的完整状态 JSON。
  - 失败返回：`400 Bad Request` + `{"detail": "具体错误原因"}`。

## 4. 实时通信协议 (WebSocket)
- **连接地址**：`ws://localhost:8000/ws`
- **推送机制**：每当 `/api/control` 成功更新了状态，后端必须立即通过 WebSocket 向所有已连接的 Web/VR 客户端广播最新的完整状态 JSON。
## 5. 物联网消息总线协议 (MQTT)
- **Broker 地址**：`127.0.0.1:1884`（Docker 容器内为 `mosquitto:1883`）
- **控制指令下行主题**：`smartroom/living_room/command`
  - 后端在 `/api/control` 校验通过后，必须将最新完整状态 JSON 发布到此主题，通知虚拟硬件执行动作。
- **传感器数据上报主题**：`smartroom/living_room/telemetry`
  - 模拟传感器脚本每隔 3 秒向此主题发布环境遥测数据，格式为：`{"current_temp": 25.4}`（浮点数，保留一位小数）。
  - 后端订阅此主题，收到遥测数据后更新内部状态字段 `current_temp`（初始默认值 `26.0`），并通过 WebSocket 广播给前端。