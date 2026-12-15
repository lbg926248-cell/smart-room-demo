import pytest
from fastapi.testclient import TestClient

from backend.main import create_app


INITIAL = {"room_id": "living_room", "light_on": False, "brightness": 80, "ac_temp": 26}


@pytest.fixture
def client():
    with TestClient(create_app(enable_mqtt=False)) as session:
        yield session


def assert_update(client, changes, expected):
    response = client.post("/api/control", json=changes)
    assert response.status_code == 200
    assert response.json() == expected
    assert client.get("/api/state").json() == expected


def assert_rejected(client, changes):
    before = client.get("/api/state").json()
    response = client.post("/api/control", json=changes)
    assert response.status_code == 400
    assert isinstance(response.json()["detail"], str)
    assert response.json()["detail"]
    assert client.get("/api/state").json() == before
    return response.json()


def test_initial_state(client):
    response = client.get("/api/state")
    assert response.status_code == 200
    assert response.json() == INITIAL


def test_light_switch(client):
    assert_update(client, {"light_on": True}, {**INITIAL, "light_on": True})
    assert_update(client, {"light_on": False}, INITIAL)


@pytest.mark.parametrize("temp", [10, 15, 31, 35, 24.0, 24.5, "24", True, None])
def test_invalid_temperature_is_atomic(client, temp):
    assert_rejected(client, {"light_on": True, "ac_temp": temp})


@pytest.mark.parametrize("value", [-1, 101, 50.0, 50.5, "50", False, None])
def test_invalid_brightness_with_light_on(client, value):
    client.post("/api/control", json={"light_on": True}).raise_for_status()
    assert_rejected(client, {"brightness": value})


def test_brightness_requires_light(client):
    assert assert_rejected(client, {"brightness": 40}) == {"detail": "请先打开灯光"}
    assert_rejected(client, {"light_on": False, "brightness": 40, "ac_temp": 20})


def test_boundaries_and_partial_updates(client):
    assert_update(client, {"ac_temp": 16}, {**INITIAL, "ac_temp": 16})
    expected = {**INITIAL, "light_on": True, "brightness": 0, "ac_temp": 16}
    assert_update(client, {"light_on": True, "brightness": 0}, expected)
    assert_update(client, {"brightness": 100, "ac_temp": 30},
                  {**expected, "brightness": 100, "ac_temp": 30})


@pytest.mark.parametrize("payload", [{"light_on": 1}, {"room_id": 2}, {"temp": 20}, []])
def test_invalid_payload(client, payload):
    assert_rejected(client, payload)


def test_websocket_broadcast(client):
    with client.websocket_connect("/ws") as first:
        with client.websocket_connect("/ws") as second:
            assert_rejected(client, {"brightness": 50})
            expected = {**INITIAL, "light_on": True, "brightness": 50}
            assert_update(client, expected, expected)
            assert first.receive_json() == expected
            assert second.receive_json() == expected
        expected["ac_temp"] = 24
        assert_update(client, {"ac_temp": 24}, expected)
        assert first.receive_json() == expected


def test_cors_preflight(client):
    response = client.options("/api/control", headers={
        "Origin": "http://localhost:5173",
        "Access-Control-Request-Method": "POST",
        "Access-Control-Request-Headers": "content-type",
    })
    assert response.status_code == 200
    assert response.headers["access-control-allow-origin"] == "*"
