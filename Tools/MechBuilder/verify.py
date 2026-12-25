"""Verify GLB constraints expected by Ceasefire GlbReader without touching Unity assets."""
from pathlib import Path
import json,struct,math
art=Path(__file__).resolve().parents[2]/'Art/Generated'
def load(path):
    b=path.read_bytes()
    magic,version,length,n,tag=struct.unpack_from('<4s4I',b)
    assert (magic,version,length,tag)==(b'glTF',2,len(b),0x4e4f534a)
    return json.loads(b[20:20+n]), b[28+n:]
def parts(g):
    return {n['name']:n['translation'] for n in g['nodes'] if 'Rifle' not in n['name']}
for model,h in [('RX-02',9.6),('B1',10.4),('R-21',9.2),('R-22',9)]:
    g,b=load(art/'Mechs'/(model+'.glb'))
    piv=parts(g)
    old=parts(load(art/('B1/B1_R08.glb' if model=='B1' else 'B2/B2_R04.glb'))[0])
    assert len(piv)==len(g['nodes']) and piv.keys()==old.keys()
    if model in ('B1','RX-02'): assert piv==old
    def read(i,fmt):
        a=g['accessors'][i]; v=g['bufferViews'][a['bufferView']]
        offset=v.get('byteOffset',0)+a.get('byteOffset',0)
        for k in range(a['count']):
            yield struct.unpack_from(fmt,b,offset+k*v.get('byteStride',struct.calcsize(fmt)))
    assert g['images'][0]['name']=='Palette'
    lo,hi,tris=100,-100,0
    for node in g['nodes']:
        pp=g['meshes'][node['mesh']]['primitives']
        assert len(pp)==1
        p=pp[0];a=p['attributes'];i=p['indices']
        assert g['accessors'][i]['componentType']==5123
        pos=list(read(a['POSITION'],'<3f'))
        uv=list(read(a['TEXCOORD_0'],'<2f'))
        ns=list(read(a['NORMAL'],'<3f'))
        assert len(ns)==len(uv)==len(pos)
        for v,n,t in zip(pos,ns,uv):
            assert all(map(math.isfinite,v)) and abs(math.hypot(*n)-1)<1e-5
            assert all(0<=x<=1 for x in t)
            y=v[1]+node['translation'][1]
            lo=min(lo,y);hi=max(hi,y)
        ix=[k for k, in read(i,'<H')]
        assert len(ix)%3==0 and max(ix)<len(pos)
        tris+=len(ix)//3
    assert abs(lo)<.001 and abs(hi-h)<.001
    print(model,len(piv),'parts',tris,'triangles',round(hi/2,2),'m OK')
