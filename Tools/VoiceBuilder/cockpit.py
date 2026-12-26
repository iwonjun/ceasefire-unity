"""합성한 말을 조종석 스피커 소리로 바꾼다: 앞뒤 침묵을 자르고, 좁은 대역만 남기고, 눌러서 또렷하게 한다.
사용: python cockpit.py <말 폴더> <Unity 소리 폴더>"""
import glob, os, sys, wave
import numpy as np
RATE = 44100
src, out = sys.argv[1:3]
for old in glob.glob(os.path.join(out, "vws_*.wav")):  # 표에서 뺀 말은 지운다
    if not os.path.exists(os.path.join(src, os.path.basename(old)[4:])):
        os.remove(old); os.path.exists(old + ".meta") and os.remove(old + ".meta")
for path in sorted(glob.glob(os.path.join(src, "*.wav"))):
    with wave.open(path) as w:
        assert (w.getframerate(), w.getnchannels(), w.getsampwidth()) == (RATE, 1, 2), path
        x = np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768
    n = RATE // 200; level = np.sqrt(np.convolve(x * x, np.ones(n) / n, "same")); loud = np.nonzero(level > level.max() * 0.03)[0]
    x = x[max(0, loud[0] - RATE // 100): loud[-1] + RATE // 25]
    # 문장 사이의 긴 쉼은 0.09초로 줄인다
    level = np.sqrt(np.convolve(x * x, np.ones(n) / n, "same")); quiet = level < level.max() * 0.03; keep = np.ones(len(x), bool); i = 0
    while i < len(x):
        j = i
        while j < len(x) and quiet[j]: j += 1
        if j - i > RATE * 0.09: keep[i + int(RATE * 0.09): j] = False
        i = max(j, i + 1)
    x = np.concatenate([x[keep], np.zeros(RATE // 16)])
    f = np.fft.rfftfreq(len(x), 1 / RATE); k = 1 / (1 + (330 / np.maximum(f, 1)) ** 4) / (1 + (f / 4600) ** 6) * (1 + 0.9 * np.exp(-((f - 2300) / 900) ** 2))
    x = np.fft.irfft(np.fft.rfft(x) * k, len(x)); x = np.tanh(x / np.abs(x).max() * 2.6)
    d = int(RATE * 0.011); y = x.copy(); y[d:] += x[:-d] * 0.22; y[2 * d:] -= x[:-2 * d] * 0.1  # 좁은 조종석의 울림
    m = RATE // 80; y[-m:] *= np.linspace(1, 0, m); on = np.abs(y) > np.abs(y).max() * 0.05; y = np.tanh(y * 0.3 / np.sqrt((y[on] ** 2).mean())) * 0.95  # 말마다 크기를 같게
    name = "vws_" + os.path.basename(path)
    with wave.open(os.path.join(out, name), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((y * 32767).astype("<i2").tobytes())
    print(f"{name} {len(y) / RATE:.2f}s")
