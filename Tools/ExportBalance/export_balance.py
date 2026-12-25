"""Roblox 게임의 Config.luau에서 새 게임이 쓰는 수치만 읽어 balance.json으로 낸다. 원본은 읽기만 한다.
사용: python export_balance.py <Config.luau> <출력 balance.json>   (단위: 스터드, 초, 도)"""
import json, re, sys

def block(text, head):
    """head 다음에 오는 { ... }의 안쪽"""
    m = re.search(head + r"\s*=\s*\{", text)
    if not m:
        raise SystemExit("못 찾음: " + head)
    depth, i = 1, m.end()
    while depth:
        c = text[i]
        if text.startswith("--", i):
            i = text.index("\n", i); continue
        depth += (c == "{") - (c == "}")
        i += 1
    return text[m.end():i - 1]

def numbers(body):
    """맨 바깥 단계의 '이름 = 숫자'만 모은다"""
    flat, depth = [], 0
    for line in re.sub(r"--[^\n]*", "", body).split("\n"):
        out = ""
        for c in line:
            if c == "{": depth += 1
            elif c == "}": depth -= 1
            elif depth == 0: out += c
        flat.append(out)
    text = "\n".join(flat)
    data = {k: float(v) for k, v in re.findall(r"\b(\w+)\s*=\s*(-?\d+(?:\.\d+)?)\s*(?=[,\n]|$)", text)}
    data.update({k: v for k, v in re.findall(r"\b(Name|Slot)\s*=\s*\"([^\"]*)\"", text)})
    return data

src, out = sys.argv[1], sys.argv[2]
text = open(src, encoding="utf-8").read()
result = {k: numbers(block(text, r"\bConfig\." + k)) for k in ["Mech", "Dash", "EN", "Heat", "Vent", "B2Motion"]}
bodies = block(text, r"\bConfig\.Bodies")
result["B2"] = numbers(block(bodies, r"\bB2"))
result["B2"]["HeatMax"] = result["B2"].get("HeatMax", 125.0)
result["AimBot"] = {k: float(v) for k, v in re.findall(r"(\w+) = ([\d.]+)", re.search(r"Bot = \{ (.*?) \}", block(text, r"\bConfig\.Aim")).group(1))}
weapons = block(text, r"\bConfig\.Weapons")
result["Weapons"] = {k: numbers(block(weapons, r"\n\t" + k)) for k in ["BeamRifle", "BeamSaber", "BeamPod", "Coolant", "Shotgun", "Blade", "Missile", "Cannon", "Marksman"]}
json.dump(result, open(out, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
print({k: len(v) for k, v in result.items()})
