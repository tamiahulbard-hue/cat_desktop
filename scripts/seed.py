"""Create only a fresh synthetic v3.0 database for the Windows smoke test."""
import json
from pathlib import Path
import sqlite3
import sys

directory = Path(sys.argv[1])
directory.mkdir()
db = sqlite3.connect(directory / "mili.db")
try:
    with db:
        db.execute("pragma user_version=9")
        for table, record in (
            ("preferences", {"Name":"豆豆", "Mute":True, "Note":"test-private-field",
                "Family":{"Active":100,"Species":{"100":1,"1":1},"Affinity":{"1-100":7},
                    "Others":{"1":{"Name":"一一","Pet":{"Bond":38}}}}}),
            ("pet_state", {"Mood":76, "Food":42, "Temper":3, "Home":{"Private":"test-private-field"}}),
        ):
            db.execute(f"create table {table}(id text primary key, data text not null)")
            db.execute(f"insert into {table} values('1', ?)", (json.dumps(record),))
finally:
    db.close()
