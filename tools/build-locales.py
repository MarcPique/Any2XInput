"""Rebuild the offline browser bundle after editing source/ui/locales/*.json."""
from pathlib import Path
import json

ui = Path(__file__).resolve().parents[1] / 'source' / 'ui'
catalogs = {p.stem: json.loads(p.read_text(encoding='utf-8')) for p in sorted((ui / 'locales').glob('*.json'))}
baseline = catalogs['es'].keys()
assert all(c.keys() == baseline and all(c.values()) for c in catalogs.values()), 'Incomplete language catalog'
(ui / 'locales.js').write_text('window.AnyLocales=' + json.dumps(catalogs, ensure_ascii=False, separators=(',', ':')) + ';\n', encoding='utf-8')
print(f'Bundled {len(catalogs)} languages')
