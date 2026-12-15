# Unity 客厅

使用 Unity Hub 添加此目录，选择 Unity 2022.3.62f3c1。打开 Assets/Scenes/LivingRoom.unity。
在仓库根目录运行以下命令（已有服务时跳过）。

```powershell
.\.venv\Scripts\python.exe -m uvicorn backend.main:app
```

按 Play 后点击 Game 视图。点击球形灯泡或按空格开关灯，左键拖动环视，滚轮缩放，R 复位。
打开 ../frontend/controller.html 测试联动。离线时会自动重连。

Smart Room 对象的 Room Client 组件控制网络连接，Server 默认 http://localhost:8000。
场景对象可单独编辑。此版本面向桌面编辑器，不含 XR 插件。
