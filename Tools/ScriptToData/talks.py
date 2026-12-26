"""정비고 이야기(Docs/이야기/대본/정비고_1장~4장.md)를 게임 데이터(Resources/Data/talks.json)로 옮긴다.
사용: python talks.py [-v]     카메라와 그림은 아래 표에서 고친다. 줄 번호는 -v로 본다."""
import json, re, sys, pathlib
import convert as C
# 제목: (id, 몇 번 뒤, 정비고 모습(미션/before|after), [(줄, 카메라나 그림, 자리 이름)], (열리는 것의 id))
PLAN = {
 '기계에 존댓말하는 이유': ('marta1', '01', '02/before', [(0, 'b2', 'CAMP 07 · 정비고 — 밤'), (8, 'cockpit'), (15, 'b2')], 'bull'),
 '주파수 색깔 끈': ('nina1', '01', '02/before', [(0, 'terminal', 'CAMP 07 · 통신실'), (3, 'still:t_strings'), (17, 'terminal')], 'strings'),
 '차를 세 번 우리는 버릇': ('dora1', '02', '03/before', [(0, 'still:t_stove', 'CAMP 07 · 정비고 구석의 난로'), (12, 'wide')], 't_stove'),
 '돌아온 편지 세 통': ('sea1', '03', '02/before', [(0, 'still:m01_gate', 'CAMP 07 · 정문 앞'), (4, 'still:t_returned'), (13, 'still:m01_gate')], 't_returned'),
 '노르 댐의 큰 팔': ('marta2', '04', '04/after', [(0, 'chest', 'CAMP 07 · 정비고 — 아침'), (7, 'wide'), (13, 'chest')], 'nor'),
 '규정집으로 배운 글자': ('sea2', '04', '02/before', [(0, 'b1', 'CAMP 07 · 정비고, 2번기의 발판')], 'clause'),
 '신참 11명의 초소': ('dora2', '04', '04/after', [(0, 'still:t_post', 'CAMP 07 · 북쪽 담의 빈 초소')], 't_post'),
 '한 해에 두 번 오는 편지': ('nina2', '04', '04/after', [(0, 'still:t_half', 'CAMP 07 · 통신실'), (6, 'terminal'), (10, 'still:t_half')], 't_half'),
 '숫자를 적는 까닭': ('yuri2', '05', '05/after', [(0, 'still:cell', 'CAMP 07 · 포로실 앞 — 새벽 2시 40분')], 'contour'),
 '종이의 비어 있는 줄': ('dora3', '07', '07/after', [(0, 'b1', 'CAMP 07 · 정비고, 다리 없는 B1 옆'), (18, 'still:t_blank', 'CAMP 07 · 지휘실')], 't_blank'),
 '4:11의 뜻': ('yuri3', '08', '08/after', [(0, 'back', 'CAMP 07 · 정비고')], 'minutes'),
 '청원서에 쓸 첫 문장': ('sea3', '09', '09/after', [(0, 'wide', 'CAMP 07 · 정비고 탁자 — 아침'), (6, 'b1'), (13, 'wide')], 'pens'),
 '도면의 한 줄을 못 본 척한 밤': ('marta3', '09', '09/after', [(0, 'chest', 'CAMP 07 · 정비고, 도면 서랍 앞'), (9, 'wide'), (17, 'chest')], 'pencil'),
 'P-6 사택의 술래잡기': ('nina3', '09', '09/after', [(0, 'terminal', 'CAMP 07 · 통신실'), (6, 'still:t_windows'), (17, 'terminal')], 't_windows'),
 '총을 떼면 몇 kg이 가벼워지나': ('marta4', '10', '10/after', [(0, 'still:tent', '숲속의 야전 트럭 — 저녁')], 'first'),
 '선배에게 부친 네 번째 편지': ('sea4', '11', '11/after', [(0, 'still:relay_night', '중계소 R-4 — 밤'), (7, 'still:t_fourth'), (12, 'still:relay_night')], 't_fourth'),
 '빌마에게 배운 착륙법': ('yuri4', '11', '11/after', [(0, 'still:relay', '중계소에서 내려가는 길')], 'plates'),
 '사미라 편에 보낸 쪽지': ('dora4', '11', '11/after', [(0, 'still:tent_day', 'P-6 남쪽 길가의 야전 트럭')], 'cup'),
 '어머니의 근무표': ('nina4', '11', '11/after', [(0, 'still:t_roster', '야전 트럭, 통신 단말 옆'), (10, 'still:tent')], 't_roster'),
}
KIND = {'도색': 'paint', '부대 마크': 'mark', '일러스트': 'art'}
def main():
    out = []; loud = '-v' in sys.argv
    for ch in '1234':
        name = f'정비고_{ch}장.md'; text = (C.DOCS / name).read_text(encoding='utf-8'); body = C.blocks(name)
        for head, sect in zip(re.findall(r'^## (.+)$', text, re.M), re.split(r'^## .+$', text, flags=re.M)[1:]):
            who, title = re.match(r'(\S+) 「(.+)」', head).groups(); tid, after, stage, cams, gift = PLAN[title]; row = dict(re.findall(r'^\| (\S[^|]*?) \| (.+?) \|$', sect, re.M))
            m = re.match(r'(.+?) 「(.+?)」(?:\. (.+))?$', row['열리는 것']); lines = C.build(body[head], False, [], head); cams[-1][0] < len(lines) or print('!!', title, len(lines))
            for at, cam, *where in [c for c in cams if c[0] < len(lines)]: lines[at]['cam'] = cam; where and lines[at].__setitem__('place', where[0])
            out.append({'id': tid, 'chapter': int(ch), 'who': C.PEOPLE[who][0], 'title': title, 'after': after, 'stage': stage, 'time': row['때'], 'gift': {'kind': KIND[m[1]], 'id': gift, 'name': m[2], **({'note': m[3]} if m[3] else {})}, 'lines': [C.order(l) for l in lines]})
            if loud: print('==', tid, title); [print('  ', i, l.get('who', '-'), l.get('cam', ''), l['text'][:46]) for i, l in enumerate(lines)]
    assert len(out) == len(PLAN)
    s = ',\n'.join('  {' + ', '.join(f'"{k}": {json.dumps(v, ensure_ascii=False)}' for k, v in t.items() if k != 'lines') + ', "lines": [\n' + ',\n'.join('   ' + json.dumps(l, ensure_ascii=False) for l in t['lines']) + '\n  ]}' for t in out)
    (C.DATA / 'talks.json').write_text('{\n "_주석": "정비고 이야기. Tools/ScriptToData/talks.py가 대본에서 만든다. after는 이 미션을 끝내면 들을 수 있다는 뜻이다",\n "talks": [\n' + s + '\n ]\n}\n', encoding='utf-8', newline='\n'); json.loads((C.DATA / 'talks.json').read_text(encoding='utf-8')); print(len(out), '편', sum(len(t['lines']) for t in out), '줄'); print('\n'.join(C.notes))
if __name__ == '__main__': sys.stdout.reconfigure(encoding='utf-8'); main()
