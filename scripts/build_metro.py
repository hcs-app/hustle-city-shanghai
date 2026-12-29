"""把《上海天际线》map.js 里的真实地铁站转成 Assets/Resources/metro.txt（名字|东|北，米，和 shanghai.bytes 同一原点）。© OpenStreetMap contributors (ODbL)"""
import json, os
s = open(os.path.expanduser('~/wawa/mayor/public/map.js')).read(); d = json.loads(s[s.index('{'):s.rindex('}') + 1])
o = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'metro.txt')
rows = [f"{n}|{round(x * 1000 - 930)}|{round(-620 - z * 1000)}" for n, x, z in d['stations']]
open(o, 'w').write('\n'.join(rows)); print(len(rows)); [print(r) for r in rows if r.split('|')[0] in ('人民广场', '陆家嘴', '静安寺', '徐家汇', '五角场')]
