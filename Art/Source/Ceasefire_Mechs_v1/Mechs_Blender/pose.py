# 자세 시험: 관절을 돌려 무겁게 한 걸음 내딛는 자세를 만든다. render.py 안에서 실행된다.
import re; objs = {re.sub(r'^MK_(\w+?)_Heavy_01', r'MK2_\1', k): o for k, o in objs.items()}
P = {k: o.matrix_world.translation.copy() for k, o in objs.items()}; O = {k: o.matrix_world.copy() for k, o in objs.items()}; rad = math.radians
up = {'MK2_Core': 'MK2_Legs', 'MK2_Head': 'MK2_Core', 'MK2_Head_Neon': 'MK2_Head', 'MK2_Back': 'MK2_Core', 'MK2_Back_VentL': 'MK2_Back', 'MK2_Back_VentR': 'MK2_Back'}
for q in 'LR': up.update({f'MK2_Legs_Skirt{f}{q}': 'MK2_Legs' for f in 'FSB'}); up.update({f'MK2_Shoulder{q}': 'MK2_Core', f'MK2_Arm{q}': 'MK2_Core', f'MK2_Arm{q}_Elbow{q}': f'MK2_Arm{q}', f'MK2_Arm{q}_Wrist{q}': f'MK2_Arm{q}_Elbow{q}', f'MK2_Legs_Hip{q}': 'MK2_Legs', f'MK2_Legs_Knee{q}': f'MK2_Legs_Hip{q}', f'MK2_Legs_Ankle{q}': f'MK2_Legs_Knee{q}'})
drop, turn = .42, {}; X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)); R = lambda a, ax: Matrix.Rotation(rad(a), 4, ax)
for q, step in (('L', 1.05), ('R', -.75)):               # 두 마디 역기구학: 발을 step만큼 앞뒤로 옮기고 바닥에 붙인다
    H, K, A = (P[f'MK2_Legs_{n}{q}'] for n in ('Hip', 'Knee', 'Ankle')); a, b = math.hypot(K.y - H.y, K.z - H.z), math.hypot(A.y - K.y, A.z - K.z); t = Vector((A.y + step - H.y, A.z + drop - H.z)); L = min(t.length, a + b - .01); ang = lambda y, z: math.atan2(y, -z)
    th = ang(t.x, t.y) + math.acos((a * a + L * L - b * b) / (2 * a * L)); k = Vector((math.sin(th) * a, -math.cos(th) * a)); sh = ang(t.x - k.x, t.y - k.y); d0, d1 = th - ang(K.y - H.y, K.z - H.z), sh - ang(A.y - K.y, A.z - K.z)
    turn[f'MK2_Legs_Hip{q}'] = Matrix.Rotation(d0, 4, 'X'); turn[f'MK2_Legs_Knee{q}'] = Matrix.Rotation(d1 - d0, 4, 'X'); turn[f'MK2_Legs_Ankle{q}'] = Matrix.Rotation(-d1, 4, 'X'); turn[f'MK2_Legs_SkirtF{q}'] = Matrix.Rotation(max(0, d0 * .8), 4, 'X'); turn[f'MK2_Legs_SkirtS{q}'] = Matrix.Rotation(d0 * .75, 4, 'X'); turn[f'MK2_Legs_SkirtB{q}'] = Matrix.Rotation(min(0, d0 * .6 - .1), 4, 'X')
turn.update({'MK2_Core': R(12, 'Z') @ R(-7, 'X'), 'MK2_Head': R(-10, 'Z') @ R(5, 'X'), 'MK2_ShoulderR': R(16, 'X'), 'MK2_ShoulderL': R(6, 'Y'), 'MK2_ArmR': R(38, 'X'), 'MK2_ArmR_ElbowR': R(48, 'X'), 'MK2_ArmR_WristR': R(-6, 'X'), 'MK2_ArmL': R(-14, 'X') @ R(8, 'Y'), 'MK2_ArmL_ElbowL': R(26, 'X')})
def world(n):
    d = turn.get(n, Matrix.Identity(4)); m = Matrix.Translation(P[n]) @ d @ Matrix.Translation(-P[n]); return world(up[n]) @ m if n in up else Matrix.Translation((0, 0, -drop)) @ m
for n in ['MK2_Legs']: up.pop(n, None)
for n, o in objs.items(): o.matrix_world = world(n) @ O[n]
if os.environ.get('POSE_JSON'):                          # 3D 비교 화면에서 같은 자세를 쓰도록 게임 좌표 행렬로 적는다
    import json; C = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); T = {n: C.inverted() @ world(n) @ Matrix.Translation(P[n]) @ C for n in objs}; json.dump({n: [round(m[r][c], 6) for c in range(4) for r in range(4)] for n, m in T.items()}, open(os.environ['POSE_JSON'], 'w'))
bpy.context.view_layer.update(); print('POSE lowest', min((o.matrix_world @ Vector(c)).z for o in objs.values() for c in o.bound_box))
