"""Offline test of the actual installed Steam in-game UI asset (UnityPy + numpy). No game data is written."""
import itertools, pathlib, sys
import numpy as np
import UnityPy
scene = UnityPy.load(str(pathlib.Path(sys.argv[1]) / 'Sailwind_Data' / 'level24')).file
gos = {o.path_id: o.read() for o in scene.objects.values() if o.type.name == 'GameObject'}
ts = {o.path_id: o.read() for o in scene.objects.values() if o.type.name == 'Transform'}
name = lambda t: gos[t.m_GameObject.path_id].m_Name
panel = next(t for t in ts.values() if name(t) == '_panel mid' and name(ts[t.m_Father.path_id]) == 'settings UI')
items = {}
def vec(v): return np.array([v.x, v.y, v.z])
def walk(t, m, path):
    go = gos[t.m_GameObject.path_id]
    path += '/' + go.m_Name
    q = t.m_LocalRotation
    x,y,z,w = q.x,q.y,q.z,q.w
    r = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
                  [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
                  [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    trs = np.eye(4); trs[:3,:3] = r @ np.diag(vec(t.m_LocalScale)); trs[:3,3] = vec(t.m_LocalPosition)
    m = m @ trs
    for cp in go.m_Component:
        obj=scene.objects[cp.component.path_id]
        if obj.type.name == 'BoxCollider':
            c=obj.read(); center=vec(c.m_Center); half=vec(c.m_Size)/2
            bounds=[(m@np.append(center+np.array(ds)*half,1))[:2] for ds in itertools.product([-1,1],repeat=3)]
            items[path]=(np.min(bounds,0),np.max(bounds,0))
    for ch in t.m_Children: walk(ts[ch.path_id],m,path)
for ch in panel.m_Children: walk(ts[ch.path_id],np.eye(4),'')
original=items['/button quit/bg+trigger']
# The trigger is offset +.023 from its parent pivot. Apply the same two root transforms as MenuRow.cs.
import re
layout=(pathlib.Path(__file__).resolve().parents[1]/'src'/'MenuRow.cs').read_text()
height,quit_y,new_y=map(float,re.search(r'Height = ([\d.\-]+)f, QuitOffset = ([\d.\-]+)f, MenuOffset = ([\d.\-]+)f',layout).groups())
quit_root=next(ts[ch.path_id] for ch in panel.m_Children if name(ts[ch.path_id])=='button quit')
pivot=quit_root.m_LocalPosition.y
def shifted(bounds, offset):
    return tuple(np.array([v[0], pivot+(v[1]-pivot)*height+offset]) for v in bounds)
quit=shifted(original,quit_y); menu=shifted(original,new_y)
items['/button quit/bg+trigger']=quit; items['/added Main Menu']=menu
for path,(mn,mx) in [('/added Main Menu',menu),('/button quit/bg+trigger',quit)]:
    overlap=[p for p,(a,b) in items.items() if p!=path and np.all(np.minimum(mx,b)>np.maximum(mn,a))]
    assert not overlap,(path,overlap)
assert menu[0][1] > quit[1][1] and np.isclose(menu[0][0],quit[0][0])
print(f'PASS level24: Main Menu above Quit; both distinct from {len(items)-2} other native hit areas.')