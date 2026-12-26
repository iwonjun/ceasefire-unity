"""convert.py가 읽는 계획: 인물의 이름, 정비고 카메라, 함께 쓰는 무전, 미션마다 제목을 어느 장면에 넣을지."""
PEOPLE = {  # 대본의 이름: (id, 화면 이름, 긴 이름 · 소속, 색). 이미 people.json에 있으면 id만
    '카야': ('kaya',), '유리': ('yuri',), '도라': ('dora',), '세아': ('sea',), '마르타': ('marta',), '니나': ('nina',), '사미라': ('samira',), '파수 조종사': ('pilot',),
    '빌마': ('vilma', '빌마', '빌마 라단 · 볼렌 추격중대장', '#C9BFAE'), '켈러': ('keller', '켈러', '아델 켈러 · 방위정보국 중령', '#A7B4C4'), '기록병': ('clerk', '기록병', '기록병 · 에르덴 기록 보관소', '#B4B9A6'),
    '05소대장': ('lead05', '05소대장', '05소대장 · 이웃 소대', '#B7C79A'), '룬드': ('lund', '룬드', '룬드 중위 · 고개 수비대', '#A9C0B0'), '볼렌 소각대': ('burn', '볼렌 소각대', '소각대 · 볼렌 병기총국', '#D98C7A'), '추격중대원': ('hunter', '추격중대원', '추격중대원 · 볼렌 회랑군', '#BDB3A5'),
    '기록': ('log', '기록', '봉인 상자의 기록 · 협정 11년 10월 9일', '#8FC7BE'), '하르벤 대표': ('envoyH', '하르벤 대표', '협상 대표 · 하르벤', '#A7B4C4'), '볼렌 대표': ('envoyV', '볼렌 대표', '협상 대표 · 볼렌', '#BDB3A5'), '주민': ('dweller', '주민', '주민 · C-7 거주구', '#D9C27E'), '터빈 기술자': ('tech',), '니나의 어머니': ('mother', '니나의 어머니', '터빈 기술자 · 발전소 P-6', '#C2C6D6'), '변호인': ('lawyer', '변호인', '변호인 · 에르덴 재판정', '#B4B9A6'), '선배': ('senior', '선배', '선배 · 2번기의 옛 조종사', '#AEBFD8'), '조사관': ('examiner', '조사관', '조사관 · 정전감시단', '#B4B9A6'),
    '도른': ('dorn', '도른', '헬가 도른 · 볼렌 회랑군 사령관', '#C7A9A0'), '볼렌 기술자': ('tech', '볼렌 기술자', '터빈 기술자 · 발전소 P-6', '#C2C6D6'), '운전사': ('driver', '운전사', '운전사 · 복구공사', '#D9C27E'), '볼렌 병사': ('soldier', '볼렌 병사', '볼렌 병사 · 회랑의 전선', '#BDB3A5'), '확인반 조종사': ('inspector', '확인반 조종사', '확인반 조종사 · 방위정보국', '#8F9FB5'), '볼렌 전선': ('front', '볼렌 전선', '볼렌 전선 · 회랑군', '#BDB3A5'), '볼렌 조종사': ('volen', '볼렌 조종사', '볼렌 조종사 · R-21', '#D9A59B'),
}
HANGAR = {None: 'wide', 'nina': 'terminal', 'marta': 'chest', 'sea': 'b1', 'dora': 'wide', 'yuri': 'back'}  # 카야가 대꾸할 때는 카메라를 옮기지 않는다
COMMON = {
    'early': {'legLost': ('마르타', '(굳음) 다리가 나갔어! 못 걸으시니까 그 자리에서 버텨. 세아, 엄호!'), 'armLost': ('마르타', '팔이 떨어졌다! 남은 손으로 버텨!'), 'lowHP': ('도라', '(굳음) 카야, 무리하지 마라. 벽 뒤로 빠져.'), 'focus': ('세아', '확인. 그 기체의 다리부터 칩니다.'), 'focusWait': ('세아', '장전 중입니다. 기다리십시오.'), 'empty': ('마르타', '빈 통 두드리지 말고 갈아 드려!'), 'kneel': ('카야', '앉혔다! 다음!')},
    'alone': {'legLost': ('마르타', '(굳음) 다리가 나갔어! 그 자리에서 버텨. 도와줄 사람이 없으니까 네가 버텨야 돼!'), 'armLost': ('유리', '한쪽 팔을 잃었습니다. 남은 무장을 쓰십시오.'), 'lowHP': ('니나', '(굳음) 카야, 뒤로 빠져요. 많이 맞았어요.'), 'hot': ('유리', '{heat}%.'), 'kneel': ('카야', '앉혔어요. 사람은 괜찮아요.')},
    'none': {},
    'late': {'legLost': ('마르타', '(굳음) 다리가 나갔어! 그 자리에서 버텨! 거기서 쏴도 된다!'), 'armLost': ('유리', '한쪽 팔을 잃었습니다. 괜찮습니다. 아직 한쪽이 있습니다.'), 'lowHP': ('유리', '(굳음) 카야, 기둥 뒤로 빠지십시오. 숫자가 좋지 않습니다.'), 'focus': ('세아', '확인. 다리부터 칩니다, 카야.'), 'focusWait': ('세아', '장전 중입니다. 6초면 됩니다.'), 'hot': ('유리', '{heat}%. 한 발 더 되고, 두 발은 안 됩니다.'), 'kneel': ('카야', '앉혔다! 하나, 숨 쉰다!')},
}
MISSIONS = {
    '09': dict(file='09_냉각탑.md', common='alone', title='냉각탑', place='P-6 · 가운데 냉각탑', time='협정 12년 3월 20일 새벽', go='새벽 다섯 시\n발전소 P-6', back='같은 날 아침\nCAMP 07',
        scenes={'briefing': [('에르덴', 'still:erden', '에르덴 · 육군병원 — 3월 18일'), ('브리핑', 'wide', 'CAMP 07 · 정비고 — 3월 19일 밤')], 'sortie': [('출격', 'still:river', '발전소 P-6 앞 — 새벽'),],
            'inside': [('inside[1:]', {None: 'arena', 'vilma': 'rival', 'kaya': 'kaya', 'dora': 'truck', 'yuri': 'truck'}, 'rival')],
            'voice': [('voice', {None: 'blade', 'vilma': 'rival', 'yuri': 'truck', 'kaya': 'kaya'}, 'blade')],
            'after': [('열린 상자', 'wide'), ('계량기 앞', 'still:office', 'P-6 관리동 · 정전감시단 — 낮'), ('켈러', 'still:bureau', '에르덴 · 방위정보국 — 밤')]},
        split={'half': [('half', 0, 2), ('halt', 2, None)]}, radio={'shy': [{'who': 'yuri', 'mood': 'hard', 'text': '… 쏘지 마십시오. 부탁입니다.'}]}),
    '10': dict(file='10_명령불복.md', common='alone', title='명령 불복', place='CAMP 07 · 연병장에서 고개 아래까지', time='협정 12년 3월 22일 새벽 · 비', go='새벽 네 시\nCAMP 07', back='이틀 뒤\n고개 아래의 숲',
        scenes={'briefing': [('에르덴', 'still:bureau_day', '에르덴 · 방위정보국 — 3월 21일 낮'), ('브리핑', 'wide', 'CAMP 07 · 정비고 — 그날 밤')],
            'sortie': [('출격', 'still:m10_shutter', 'CAMP 07 · 셔터 앞 — 새벽', [(5, 'still:m10_gate', 'CAMP 07 · 정문')])],
            'after': [('도라의 목록', 'still:command', 'CAMP 07 · 지휘실 — 같은 새벽'), ('야전 트럭', 'still:tent_day', '고개 아래의 숲 — 3월 23일', [(6, 'still:tent', '고개 아래의 숲 — 밤')])]},
        split={'kneel': [('down05', 0, None)]}, replace=[('이쪽을 겨눠요! 왼쪽!', '이쪽을 겨눠요! {side}!')]),
    '11': dict(file='11_송출.md', common='late', title='송출', place='능선 중계소 R-4', time='협정 12년 3월 24일 · 눈', go='오후 세 시\n능선 중계소 R-4', back='그날 저녁\n중계소 R-4',
        scenes={'briefing': [('문 앞', 'still:m11_door', '능선 중계소 R-4 — 3월 24일')], 'sortie': [('브리핑', 'still:relay', '중계소 안')], 'stand': [('t5', {None: 'north', 'vilma': 'rival', 'hunter': 'rear', 'kaya': 'kaya', 'yuri': 'van', 'nina': 'van'}, 'north')], 'after': [('답신', 'still:relay_night', '중계소 안 — 저녁')]},
        split={'failMech': [('failMech', 0, 1)]}, radio={'failMech': [{'who': 'yuri', 'mood': 'shock', 'text': '카야! 대답하십시오!'}], 'failMech2': [{'who': 'sea', 'mood': 'shock', 'text': '카야! 대답하십시오. 카야!'}]}),
    '12': dict(file='12_정전.md', common='late', title='정전', place='발전소 P-6 · 남쪽 마당', time='협정 12년 3월 25일 밤 · 눈', go='밤 아홉 시\n발전소 P-6', back='같은 밤\n발전소 P-6',
        scenes={'briefing': [('제어실', 'still:p6_day', '발전소 P-6 — 3월 25일 낮', [(2, 'still:control', '제어실')]), ('브리핑', 'still:tent_day', '강가의 야전 트럭')], 'sortie': [('출격', 'still:tent', '강가의 야전 트럭 — 밤')],
            'order': [('끄는 순서', 'still:control', '발전소 P-6 · 제어실', [(12, 'still:lever_0'), (14, 'still:p6_night'), (17, 'still:lever_0'), (24, 'still:p6_off'), (25, 'still:front', '회랑의 전선'), (28, 'still:control_dark', '제어실')])], 'after': [('모든 주파수', 'still:control_dark', '제어실 — 23시 41분', [(4, 'still:road'), (6, 'still:control_dark'), (15, 'still:road'), (18, 'still:bureau_off', '에르덴 · 방위정보국'), (19, 'still:control_dark')]), ('정지하라', 'still:m12_yard', '변전 마당'), ('다섯 시', 'still:p6_dawn', '발전소 P-6 — 3월 26일 새벽')]},
        split={'hot': [('heat96', 0, None)], 'armFall': [('armFall', 0, 9), ('armDone', 9, None)]}, insert={'order': [(23, {'do': 'dark', 'cam': 'yard', 'place': '발전소 P-6 · 남쪽 마당'}), (22, {'do': 'pull'}), (18, {'do': 'wait'})]}, replace=[('23시 40분. 플레이어가 스위치를 내린다.', '23시 40분.'), ('화면. 7번 미션과 같은 조종석의 각도, 같은 크기의 손잡이.', '10월의 밤과 같은 크기의 손잡이.'), ('7번에서 켜지던 순서의 반대다.', '10월에 켜지던 순서의 반대다.')]),
    '13': dict(file='13_결말_가로등.md', common='none', title='가로등', place='C-7 · 불 꺼진 골목', time='협정 12년 4월 3일 밤', go='4월 3일 밤\nC-7', back='4월 9일 아침\n발전소 P-6',
        scenes={'briefing': [('4월 2일', 'still:treaty', '발전소 P-6 — 4월 2일')], 'sortie': [('떼어 내기', 'b1', 'CAMP 07 · 정비고')], 'street': [('4월 3일 밤, C-7[0:15]', {}, 'alley', [(1, 'names'), (3, 'stop'), (7, 'box'), (10, 'kaya'), (13, 'box'), (15, 'back'), (16, 'box')])],
            'after': [('에필로그', 'still:control', '발전소 P-6 — 4월 9일 아침'), ('그 뒤[1:]', {}, 'b1', [(0, 'b1', 'CAMP 07 · 정비고'), (2, 'still:court', '재판정'), (6, 'still:shore', '남쪽 바닷가'), (10, 'still:thaw', '눈 녹은 길목'), (12, 'still:office', '정전감시단'), (14, 'still:cell', '조사실'), (19, 'still:office', '정전감시단'), (21, 'still:studio', '방송실'), (24, 'still:lookout', '발전소 P-6'), (28, 'still:m13_door', 'C-7'), (30, 'still:m13_street')])]},
        split={'4월 3일 밤, C-7': [('next', 19, 21), ('hum', 23, 25)]}),
}
