"""GetOut UI click SFX synth. Pure Python (wave + math), 48 kHz / 16-bit / mono.
Tone: '계획된 소동' - flat vector + faint paper/tape texture. Short, soft, woody/papery
taps with a playful pitch gesture. No sci-fi beeps, no toy-like chimes."""
import math, random, struct, wave, os, sys

SR = 48000
OUT = sys.argv[1] if len(sys.argv) > 1 else "."

def env_exp(n, tau_ms, attack_ms=0.6):
    tau = tau_ms / 1000 * SR
    att = max(1, int(attack_ms / 1000 * SR))
    e = []
    for i in range(n):
        a = min(1.0, i / att)
        e.append(a * math.exp(-i / tau))
    return e

def sine_sweep(n, f0, f1, sweep_ms, shape=1.0):
    """Sine with exponential glide from f0 to f1 over sweep_ms."""
    out, ph = [], 0.0
    sw = sweep_ms / 1000 * SR
    for i in range(n):
        t = min(1.0, i / sw) ** shape
        f = f0 * (f1 / f0) ** t
        ph += 2 * math.pi * f / SR
        out.append(math.sin(ph))
    return out

def noise(n, seed=7):
    r = random.Random(seed)
    return [r.uniform(-1, 1) for _ in range(n)]

def lowpass(x, fc):
    a = math.exp(-2 * math.pi * fc / SR); y, p = [], 0.0
    for v in x:
        p = (1 - a) * v + a * p; y.append(p)
    return y

def highpass(x, fc):
    lp = lowpass(x, fc)
    return [v - l for v, l in zip(x, lp)]

def bandpass(x, fc, q):
    w0 = 2 * math.pi * fc / SR; al = math.sin(w0) / (2 * q)
    b0, b1, b2 = al, 0.0, -al
    a0, a1, a2 = 1 + al, -2 * math.cos(w0), 1 - al
    y = []; x1 = x2 = y1 = y2 = 0.0
    for v in x:
        o = (b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, o; y.append(o)
    return y

def mix(*layers):
    n = max(len(l) for l in layers)
    out = [0.0] * n
    for l in layers:
        for i, v in enumerate(l): out[i] += v
    return out

def gain(x, g): return [v * g for v in x]
def mul(x, e): return [v * w for v, w in zip(x, e)]
def soft(x, k=1.4): return [math.tanh(v * k) / math.tanh(k) for v in x]

def finish(x, peak_db=-3.0, tail_ms=4.0):
    m = max(abs(v) for v in x) or 1.0
    g = 10 ** (peak_db / 20) / m
    x = [v * g for v in x]
    tail = int(tail_ms / 1000 * SR)
    for i in range(tail):
        x[-1 - i] *= i / tail
    return x

def write(name, x):
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, v)) * 32767)) for v in x))
    print(f"{name:28s} {len(x)/SR*1000:5.0f} ms")

def ms(v): return int(v / 1000 * SR)

# --- A. Paper Tap: 기본 클릭 **채택**(2026-09-18, ui_click.wav). 종이 위를 손끝으로 톡 치는 느낌 ----------------------
def click_paper_tap():
    n = ms(75)
    body = mul(sine_sweep(n, 880, 520, 22), env_exp(n, 16))
    over = mul(sine_sweep(n, 1760, 1040, 22), env_exp(n, 7))
    tap  = mul(bandpass(noise(n, 3), 3200, 1.2), env_exp(n, 3.5, 0.2))
    x = mix(body, gain(over, 0.28), gain(tap, 0.55))
    return finish(soft(highpass(x, 120)))

# --- B. (미채택) Wood Tok: 더 둥글고 무게감 있는 클릭. 나무 블록을 두드리는 느낌 -----------------
def click_wood_tok():
    n = ms(85)
    body = mul(sine_sweep(n, 640, 390, 28), env_exp(n, 22))
    knock = mul(sine_sweep(n, 180, 140, 20), env_exp(n, 12))
    tap  = mul(bandpass(noise(n, 11), 2200, 1.0), env_exp(n, 3.0, 0.2))
    x = mix(body, gain(knock, 0.35), gain(over_partial(n), 0.18), gain(tap, 0.4))
    return finish(soft(highpass(lowpass(x, 6500), 90)))

def over_partial(n):
    return mul(sine_sweep(n, 1500, 980, 28), env_exp(n, 6))

# --- C. (미채택) Pop Up: 장난스러운 상승 제스처. Primary CTA / 확인용 후보 ----------------------
def click_pop_up():
    n = ms(95)
    body = mul(sine_sweep(n, 430, 760, 34, shape=0.8), env_exp(n, 26))
    over = mul(sine_sweep(n, 860, 1520, 34, shape=0.8), env_exp(n, 9))
    tap  = mul(bandpass(noise(n, 5), 2800, 1.2), env_exp(n, 3.0, 0.2))
    x = mix(body, gain(over, 0.22), gain(tap, 0.45))
    return finish(soft(highpass(x, 120)))

# --- Back / Cancel: A와 짝. 낮고 둔하게 내려가는 제스처 -------------------------------
def click_back():
    n = ms(80)
    body = mul(sine_sweep(n, 520, 330, 30), env_exp(n, 20))
    tap  = mul(bandpass(noise(n, 9), 1800, 1.0), env_exp(n, 3.0, 0.2))
    x = mix(body, gain(tap, 0.35))
    return finish(soft(highpass(lowpass(x, 3800), 100)), peak_db=-6.0)

# --- Hover: 아주 짧은 tick. 클릭보다 확실히 작게 -----------------------------------
def hover_tick():
    n = ms(28)
    body = mul(sine_sweep(n, 1500, 1200, 10), env_exp(n, 5))
    tap  = mul(bandpass(noise(n, 13), 4200, 1.5), env_exp(n, 2.0, 0.2))
    x = mix(body, gain(tap, 0.5))
    return finish(highpass(x, 300), peak_db=-14.0)

# --- Disabled: 눌리지 않는 버튼. 짧고 둔한 thud ---------------------------------------
def click_disabled():
    n = ms(70)
    body = mul(sine_sweep(n, 260, 200, 20), env_exp(n, 14))
    x = mix(body, gain(mul(bandpass(noise(n, 17), 900, 0.8), env_exp(n, 4, 0.3)), 0.4))
    return finish(soft(lowpass(x, 1800)), peak_db=-9.0)

os.makedirs(OUT, exist_ok=True)
write("ui_click", click_paper_tap())
write("ui_click_b_wood_tok",  click_wood_tok())
write("ui_click_c_pop_up",    click_pop_up())
write("ui_click_back",        click_back())
write("ui_hover_tick",        hover_tick())
write("ui_click_disabled",    click_disabled())
