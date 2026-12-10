import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import rack  # noqa: E402

c.run(lambda: rack.build("rack_server_1he", 1), "rack_server_1he", "servers", size=(0.483, 0.0445, 0.64), budget=2500)
