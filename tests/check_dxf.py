"""Independently inspect the generated ASCII DXF with ezdxf."""
import json
import sys
from pathlib import Path
import ezdxf
from ezdxf.math import area

root = Path(sys.argv[1])
expected = json.loads((root / "expected.json").read_text())
doc = ezdxf.readfile(root / "sample.dxf")
assert doc.units == 6, doc.units
entities = list(doc.modelspace().query("LWPOLYLINE"))
assert len(entities) == expected["count"] + 2
site = next(e for e in entities if e.dxf.layer == "SITE")
assert site.closed
points = list(site.get_points("xy"))
assert abs(area(points) - expected["siteArea"]) < 0.001
assert abs(points[0][0] - expected["originX"]) < 0.001
assert abs(points[0][1] - expected["originY"]) < 0.001
assert all(e.closed for e in entities)
assert len([e for e in entities if e.dxf.layer == "BUILDING"]) == expected["count"]
print("PASS independent DXF parser: units, layers, area, coordinates, closed polygons")

