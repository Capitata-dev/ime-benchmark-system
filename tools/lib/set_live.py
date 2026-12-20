"""Sets TEKITO settings in user.db for a measurement and prints the old values.

  set_live.py 0|1          live conversion (Japanese and Mix) off/on
  set_live.py --restore S  puts back what an earlier call printed
"""
import json, os, sqlite3, sys
db = sqlite3.connect(os.path.expandvars(r"%LOCALAPPDATA%\TEKITO\user.db"))
if sys.argv[1] == "--restore":
    want = json.loads(sys.argv[2])
else:
    live = int(sys.argv[1])
    want = {"japanese_live_conversion": live, "mix_live_conversion": live}
old = {}
for key, value in want.items():
    row = db.execute("select value from settings where key=?", (key,)).fetchone()
    if row is None: continue
    old[key] = row[0]
    db.execute("update settings set value=? where key=?", (value, key))
db.commit()
print(json.dumps(old, separators=(",", ":")))
