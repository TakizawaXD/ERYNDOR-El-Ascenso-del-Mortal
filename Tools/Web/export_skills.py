"""Exports each class's skill tree (SkillDB.cs) to web/assets/data/skills.json for the web page's skill explorer:
the five actives (with their depth: Mesos, Termos, Exos) and the names of the passives. Run after changing SkillDB.cs."""
import json, os, re
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
src = open(os.path.join(ROOT, 'Assets', 'Game', 'Scripts', 'RPG', 'SkillDB.cs'), encoding='utf-8').read()
A = re.compile(r'A\("(\w+)", "([^"]+)", (\w+), "([^"]+)", "([^"]+)"')
P = re.compile(r'P\("([^"]+)", M\(')
out = {}
blocks = re.split(r'\n\s*Klass\(', src)[1:]
for b in blocks:
    cls = re.match(r'"(\w+)"', b).group(1)
    acts = A.findall(b)
    pas = P.findall(b)
    depth = ['Mesos', 'Mesos', 'Mesos', 'Termos', 'Exos']
    out[cls] = {
        'actives': [{'name': n, 'kind': k, 'desc': d.capitalize(), 'use': u, 'band': depth[i]} for i, (_, n, k, d, u) in enumerate(acts[:5])],
        'passives': pas,
    }
path = os.path.join(ROOT, 'web', 'assets', 'data', 'skills.json')
json.dump(out, open(path, 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
print('ok', {k: (len(v['actives']), len(v['passives'])) for k, v in out.items()})
