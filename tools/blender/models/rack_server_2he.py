import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import rack  # noqa: E402

c.run(lambda: rack.build("rack_server_2he", 2), "rack_server_2he", "servers", size=(0.483, 0.089, 0.64), budget=3000)
