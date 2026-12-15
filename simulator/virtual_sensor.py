"""Run from the repository root with python simulator/virtual_sensor.py."""
import json
import os
import random
import time

import paho.mqtt.client as mqtt


def main():
    client = mqtt.Client(mqtt.CallbackAPIVersion.VERSION2)
    client.connect_async(os.getenv("MQTT_BROKER_HOST", "127.0.0.1"),
                         int(os.getenv("MQTT_BROKER_PORT", "1884")))
    client.loop_start()
    try:
        while True:
            if not client.is_connected():
                time.sleep(0.25)
                continue
            payload = json.dumps({"current_temp": round(random.uniform(23, 29), 1)})
            result = client.publish("smartroom/living_room/telemetry", payload)
            if result.rc == mqtt.MQTT_ERR_SUCCESS:
                print(payload, flush=True)
            time.sleep(3)
    except KeyboardInterrupt:
        pass
    finally:
        client.disconnect()
        client.loop_stop()


if __name__ == "__main__":
    main()
