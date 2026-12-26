"""3D 비교 화면용으로 줄인다: 그림을 뺀 GLB + 2048 JPEG. python web.py <glb> <출력 이름>"""
import sys, json, struct, io
from PIL import Image
b = open(sys.argv[1], 'rb').read(); out = sys.argv[2]; n = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + n]); d = b[28 + n:]
m = next(m for m in g['materials'] if m['name'] == 'RX02'); src = lambda t: g['images'][g['textures'][t['index']]['source']]['bufferView']; p = m['pbrMetallicRoughness']
for name, t in (('color', p['baseColorTexture']), ('orm', p['metallicRoughnessTexture']), ('normal', m['normalTexture'])): v = g['bufferViews'][src(t)]; o = v.get('byteOffset', 0); Image.open(io.BytesIO(d[o:o + v['byteLength']])).convert('RGB').resize((2048, 2048), 3).save(f'{out}_{name}.jpg', quality=88, subsampling=0 if name == 'normal' else 2)
use = sorted({a['bufferView'] for a in g['accessors']}); blob = b''; V = []
for i in use: v = dict(g['bufferViews'][i]); o = v.get('byteOffset', 0); v['byteOffset'] = len(blob); c = d[o:o + v['byteLength']]; blob += c + b'\0' * (-len(c) % 4); V.append(v)
for a in g['accessors']: a['bufferView'] = use.index(a['bufferView'])
for k in ('images', 'textures', 'samplers', 'extensionsUsed', 'extensionsRequired'): g.pop(k, None)
g['materials'] = [{'name': x['name']} for x in g['materials']]; g['bufferViews'] = V; g['buffers'] = [{'byteLength': len(blob)}]; j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4)
open(out + '.glb', 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(blob)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(blob), b'BIN\0') + blob)
