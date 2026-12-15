import asyncio

from fastapi import FastAPI, HTTPException, WebSocket, WebSocketDisconnect
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from pydantic import BaseModel, ConfigDict, Field


class RoomState(BaseModel):
    model_config = ConfigDict(strict=True, extra="forbid")

    room_id: str = "living_room"
    light_on: bool = False
    brightness: int = Field(default=80, ge=0, le=100)
    ac_temp: int = Field(default=26, ge=16, le=30)


def create_app() -> FastAPI:
    app = FastAPI()
    app.add_middleware(
        CORSMiddleware, allow_origins=["*"], allow_methods=["*"], allow_headers=["*"]
    )
    state = RoomState()
    clients: set[WebSocket] = set()
    update_lock = asyncio.Lock()

    @app.exception_handler(RequestValidationError)
    async def invalid_request(request, exc):
        error = exc.errors()[0]
        field = error["loc"][-1]
        detail = {
            "ac_temp": "ac_temp 必须是 16 到 30 之间的整数",
            "brightness": "brightness 必须是 0 到 100 之间的整数",
            "light_on": "light_on 必须是布尔值",
            "room_id": "room_id 必须是字符串",
        }.get(field, "请求体必须是有效的房间状态 JSON 对象")
        if error["type"] == "extra_forbidden":
            detail = f"未知字段：{field}"
        return JSONResponse(status_code=400, content={"detail": detail})

    @app.get("/api/state")
    async def get_state() -> RoomState:
        return state

    async def send_state(client: WebSocket, snapshot: dict):
        try:
            await asyncio.wait_for(client.send_json(snapshot), timeout=5)
        except (WebSocketDisconnect, OSError, RuntimeError, asyncio.TimeoutError):
            clients.discard(client)

    @app.post("/api/control")
    async def control(update: RoomState) -> RoomState:
        nonlocal state
        changes = update.model_dump(exclude_unset=True)
        # 同一时间只处理一次更新和广播，保证各客户端收到的顺序一致。
        async with update_lock:
            if "brightness" in changes and not state.light_on and not update.light_on:
                raise HTTPException(status_code=400, detail="请先打开灯光")
            state = state.model_copy(update=changes)
            snapshot = state.model_dump()
            await asyncio.gather(*(send_state(ws, snapshot) for ws in clients))
            return state

    @app.websocket("/ws")
    async def websocket_endpoint(ws: WebSocket):
        await ws.accept()
        clients.add(ws)
        try:
            while True:
                if (await ws.receive())["type"] == "websocket.disconnect":
                    break
        finally:
            clients.discard(ws)

    return app


app = create_app()
