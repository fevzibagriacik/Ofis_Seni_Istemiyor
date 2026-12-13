# Ofis Seni Istemiyor - muzik ve ses efektleri (ozgun, koddan sentezlenir).
# v3: chiptune/major-swing (Mario'ya benzeyen) yerine FM elektrik piyano, vibrafon, caz akorlari, minor modlar.
# Kullanim: py -3 sesler.py <Assets/Resources/Audio klasoru>
import os, sys, wave
import numpy as np

SR = 22050
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

NOTES = {'C': 0, 'C#': 1, 'Db': 1, 'D': 2, 'D#': 3, 'Eb': 3, 'E': 4, 'F': 5, 'F#': 6, 'Gb': 6, 'G': 7, 'G#': 8, 'Ab': 8, 'A': 9, 'A#': 10, 'Bb': 10, 'B': 11}
def hz(n):
    name, octv = n[:-1], int(n[-1])
    return 440.0 * 2 ** ((NOTES[name] + 12 * (octv + 1) - 69) / 12)

def t_(d): return np.arange(max(1, int(SR * d))) / SR
def noise(d): return rng.uniform(-1, 1, max(1, int(SR * d)))
def lowpass(x, k):
    # basit hareketli ortalama alcak geciren
    if k <= 1: return x
    c = np.cumsum(np.insert(x, 0, 0.0))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate([y, np.zeros(len(x) - len(y))])
def highpass(x): return np.concatenate([[0.0], np.diff(x)])
def fade(x, a=.003, r=.02):
    n = len(x); A = min(n, int(a * SR)); Rr = min(n, int(r * SR))
    x = x.copy()
    if A: x[:A] *= np.linspace(0, 1, A)
    if Rr: x[-Rr:] *= np.linspace(1, 0, Rr)
    return x
def save(name, x, vol=.8):
    x = np.clip(x / (np.max(np.abs(x)) + 1e-9) * vol, -1, 1)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())

# ---------------- enstrumanlar ----------------
def epiano(f, d, v=1.0):          # FM elektrik piyano (Rhodes benzeri)
    t = t_(d + .35)
    idx = 1.8 * np.exp(-t * 6) + .2
    car = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t))
    tine = .18 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t * 14)
    amp = np.exp(-t * 1.9) * np.minimum(1, t * 300)
    rel = np.where(t > d, np.exp(-(t - d) * 18), 1.0)
    return (car + tine) * amp * rel * v
def vibes(f, d, v=1.0):           # vibrafon: sinus + tremolo
    t = t_(d + .6)
    w = np.sin(2 * np.pi * f * t) + .25 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 8)
    amp = np.exp(-t * 1.6) * (1 + .25 * np.sin(2 * np.pi * 5.2 * t)) * np.minimum(1, t * 500)
    return w * amp * v
def bell(f, d, v=1.0):            # FM can (portal arpeji, baslik melodisi)
    t = t_(d + .4)
    idx = 2.5 * np.exp(-t * 9)
    w = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * 3.5 * t))
    return w * np.exp(-t * 4) * np.minimum(1, t * 600) * v
def pluck(f, d, v=1.0):           # kontrbas / pizzicato
    t = t_(d + .1)
    w = np.sin(2 * np.pi * f * t) + .35 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t * 10) + .1 * np.sin(2 * np.pi * f * 3 * t) * np.exp(-t * 20)
    amp = np.exp(-t * 3.2) * np.minimum(1, t * 800)
    return w * amp * v
def sub(f, d, v=1.0):             # sabit alt bas / drone
    t = t_(d)
    return fade(np.sin(2 * np.pi * f * t) + .2 * np.sin(2 * np.pi * f * 2 * t), .02, .06) * v
def saw(f, d, v=1.0, bright=6):   # yumusatilmis testere (synth brass)
    t = t_(d)
    w = sum(np.sin(2 * np.pi * f * k * t) / k for k in range(1, bright + 1))
    att = np.minimum(1, t * 25)
    return fade(w * att * v, .01, .08)
def pad(f, d, v=1.0):
    t = t_(d)
    w = sum(np.sin(2 * np.pi * f * k * t * (1 + .002 * k)) / (k * k) for k in range(1, 5))
    w = w + .5 * np.sin(2 * np.pi * f * 1.003 * t)
    return fade(w * np.minimum(1, t * 3) * v, .2, .4)
def reed(f, d, v=1.0):            # fagot benzeri (form valsi)
    t = t_(d)
    ph = (f * t) % 1
    w = lowpass(np.where(ph < .3, 1.0, -1.0), 6) + .3 * np.sin(2 * np.pi * f * t)
    vib = 1 + .15 * np.sin(2 * np.pi * 5 * t) * np.minimum(1, t * 3)
    return fade(w * vib * v, .02, .05)
def kick(v=1.0):
    t = t_(.22); f = 95 * np.exp(-t * 28) + 42
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 14) * v
def snare(v=1.0):                 # firca trampet (yumusak)
    n = lowpass(noise(.18), 3)
    return n * np.exp(-t_(.18) * 20) * v
def clap(v=1.0):
    x = np.zeros(int(SR * .12))
    for o in (0, .012, .024):
        s0 = int(o * SR); b = highpass(noise(.08)) * np.exp(-t_(.08) * 40)
        x[s0:s0 + len(b)] += b[:len(x) - s0]
    return x * v
def hat(v=1.0, open_=False):
    d = .2 if open_ else .035
    return highpass(highpass(noise(d))) * np.exp(-t_(d) * (12 if open_ else 110)) * v
def rim(v=1.0):
    t = t_(.05)
    return (np.sin(2 * np.pi * 1700 * t) + .5 * highpass(noise(.05))) * np.exp(-t * 90) * v
def shaker(v=1.0): return highpass(noise(.06)) * np.exp(-t_(.06) * 50) * v
def tick(v=1.0, hi=True):
    t = t_(.03); f = 2300 if hi else 1500
    return np.sin(2 * np.pi * f * t) * np.exp(-t * 300) * v
def typing(v=1.0):
    t = t_(.025); f = rng.uniform(2500, 4200)
    return (np.sin(2 * np.pi * f * t) * .4 + highpass(noise(.025))) * np.exp(-t * 260) * v

INST = dict(ep=epiano, vib=vibes, bell=bell, pl=pluck, sub=sub, saw=saw, pad=pad, reed=reed)
PERC = dict(k=kick, s=snare, c=clap, h=hat, H=lambda v=1: hat(v, True), rim=rim, sh=shaker,
            tk=lambda v=1: tick(v, True), to=lambda v=1: tick(v, False), ty=typing)

class Song:
    def __init__(self, bpm, beats):
        self.spb = 60.0 / bpm; self.beats = beats
        self.L = int(SR * self.spb * beats); self.mix = np.zeros(self.L + SR * 3)
    def add(self, beat, w, vol):
        s0 = int(SR * beat * self.spb); e = min(len(self.mix), s0 + len(w))
        if s0 < len(self.mix): self.mix[s0:e] += w[:e - s0] * vol
    def note(self, inst, beat, dur, n, vol=1.0):
        if n in ('.', None): return
        self.add(beat, INST[inst](hz(n), dur * self.spb), vol)
    def chord(self, inst, beat, dur, notes, vol=1.0):
        for i, n in enumerate(notes): self.note(inst, beat + i * .012, dur, n, vol / len(notes) * 1.6)
    def hit(self, p, beat, vol=1.0): self.add(beat, PERC[p](), vol)
    def seq(self, inst, start, text, vol=1.0):
        # "A4:1 .:0.5 C5:2" biciminde melodi
        b = start
        for tok in text.split():
            n, l = tok.split(':'); l = float(l)
            self.note(inst, b, l * .95, n, vol); b += l
        return b
    def loop(self):
        x = self.mix[:self.L].copy(); tail = self.mix[self.L:]
        x[:len(tail)] += tail[:len(x)]
        return x

def norm_save(name, x, vol=.55, reps=1):
    # muzikleri tepe degerine gore degil, ortalama ses gucune (RMS) gore esitle; yumusak sinirlayici
    y = np.tile(x, reps)
    y = y / (np.sqrt(np.mean(y ** 2)) + 1e-9) * .11
    y = np.tanh(y * 1.4) / 1.4
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(y, -1, 1) * 32767).astype(np.int16).tobytes())
def down(n): return n[:-1] + str(int(n[-1]) - 1)

# ============ LOBI (Gun 1 zemin kat): asansor cazi / bossa, F majör ii-V-I ============
s = Song(96, 64)
ch = [['F3', 'Bb3', 'D4', 'A4'], ['E3', 'Bb3', 'D4', 'A4'], ['E3', 'A3', 'C4', 'G4'], ['F3', 'C4', 'E4', 'A4'],
      ['F3', 'Bb3', 'D4', 'A4'], ['E3', 'Bb3', 'Db4', 'G4'], ['E3', 'A3', 'C4', 'F4'], ['D3', 'A3', 'C4', 'F4'],
      ['D3', 'A3', 'Bb3', 'F4'], ['C3', 'G3', 'A3', 'E4'], ['F3', 'Bb3', 'D4', 'G4'], ['E3', 'Bb3', 'D4', 'G4'],
      ['E3', 'A3', 'C4', 'F4'], ['F3', 'C4', 'E4', 'A4'], ['E3', 'Bb3', 'D4', 'G4'], ['E3', 'A3', 'C4', 'G4']]
roots = ['G2', 'C3', 'F2', 'D2', 'G2', 'C3', 'F2', 'F2', 'Bb2', 'A2', 'G2', 'C3', 'F2', 'D2', 'C3', 'F2']
fifth = ['D3', 'G2', 'C3', 'A2', 'D3', 'G2', 'C3', 'C3', 'F2', 'E2', 'D3', 'G2', 'C3', 'A2', 'G2', 'C3']
for b in range(16):
    o = b * 4
    for pos, d in ((0, 1.2), (1.5, .8), (3, .9)): s.chord('ep', o + pos, d, ch[b], .55)
    s.note('pl', o, 1.4, roots[b], .5); s.note('pl', o + 1.5, .5, fifth[b], .4)
    s.note('pl', o + 2, 1.4, roots[b], .45); s.note('pl', o + 3.5, .5, fifth[b], .35)
    for e in range(8): s.hit('sh', o + e * .5, .1 if e % 2 else .16)
    for c in ((0, 1.5, 3) if b % 2 == 0 else (1, 2)): s.hit('rim', o + c, .22)
    s.hit('k', o, .3); s.hit('k', o + 2, .22)
s.seq('vib', 0, "A4:2 G4:1 F4:1 E4:3 .:1 G4:1.5 A4:0.5 C5:2 A4:4 "
                "Bb4:2 A4:1 G4:1 F4:2 E4:1 D4:1 E4:3 .:1 .:4 "
                "D5:2 C5:1 Bb4:1 A4:3 .:1 Bb4:1.5 G4:0.5 E4:2 C5:1 Bb4:1 "
                "A4:2 G4:1 F4:1 G4:2 E4:2 F4:4 .:4", .5)
norm_save('muzik_lobi', s.loop(), .5)

# ============ OFIS (2-3. kat): kurumsal funk, D dorian ============
s = Song(108, 64)
fch = [['C4', 'F4', 'A4', 'E5'], ['C4', 'F4', 'A4', 'E5'], ['B3', 'E4', 'A4', 'F4'], ['B3', 'E4', 'A4', 'F4'],
       ['C4', 'F4', 'A4', 'E5'], ['C4', 'F4', 'A4', 'E5'], ['A3', 'D4', 'F4', 'Bb4'], ['G3', 'C#4', 'F4', 'C5']]
froots = ['D2', 'D2', 'G2', 'G2', 'D2', 'D2', 'Bb1', 'A1']
for rep in range(2):
    for b in range(8):
        o = (rep * 8 + b) * 4; r = froots[b]
        for pos in (.5, 1.75, 2.5, 3.75): s.chord('ep', o + pos, .3, fch[b], .5)
        f0 = hz(r)
        for pos, mult, d in ((0, 1, .4), (.75, 1, .2), (1.5, 1.189, .2), (2, 1.498, .4), (2.75, 1.782, .2), (3, 2, .2), (3.5, 1.782, .3)):
            s.add(o + pos, pluck(f0 * mult, d * s.spb), .5)
        s.hit('k', o, .55); s.hit('k', o + 2.5, .45); s.hit('c', o + 1, .3); s.hit('c', o + 3, .3)
        for e in range(16): s.hit('h', o + e * .25, .14 if e % 4 == 2 else .07)
        if b % 4 == 3: s.hit('H', o + 3.5, .12)
    s.seq('saw', rep * 32 + 8, "A4:0.5 C5:0.5 D5:1 .:0.5 F5:0.5 E5:0.5 D5:0.5 C5:1 A4:1 .:2", .16)
    s.seq('saw', rep * 32 + 24, "D5:0.5 C5:0.5 A4:0.5 G4:0.5 A4:1 .:1 F4:0.5 G4:0.5 A4:2 .:1", .16)
norm_save('muzik_ofis', s.loop(), .5)

# ============ PORTAL: dijital burokrasi, E minor arpej + daktilo ============
s = Song(116, 64)
pch = [['E3', 'B3', 'D4', 'F#4', 'G4'], ['C3', 'G3', 'B3', 'E4', 'G4'], ['A2', 'E3', 'G3', 'B3', 'C4'], ['B2', 'F#3', 'A3', 'D#4', 'E4']]
for rep in range(4):
    for b in range(4):
        o = (rep * 4 + b) * 4; c = pch[b]
        for e in range(16):
            n = c[[1, 2, 3, 4, 3, 2, 1, 2][e % 8]]
            s.note('bell', o + e * .25, .22, n, .28 if e % 4 == 0 else .2)
        s.note('sub', o, 1.4, down(c[0]), .5); s.note('sub', o + 2.5, .9, down(c[0]), .4)
        s.hit('k', o, .5); s.hit('k', o + 2.5, .4); s.hit('s', o + 2, .3)
        for e in range(8): s.hit('h', o + e * .5, .08)
        for e in range(16):
            if rng.random() < .35: s.hit('ty', o + e * .25 + rng.uniform(0, .05), .18)
    if rep % 2 == 1:
        s.seq('reed', rep * 16 + 12, "E4:0.5 F#4:0.5 G#4:0.5 A#4:0.5 C5:1 .:1", .14)
s.add(0, pad(hz('E3'), 16 * s.spb), .12); s.add(32, pad(hz('C3'), 16 * s.spb), .12)
norm_save('muzik_portal', s.loop(), .5)

# ============ PATRON KAPISI: gergin, C minor, saat tik-tak ============
s = Song(84, 32)
for b in range(8):
    o = b * 4
    s.add(o, sub(hz('C2'), 4 * s.spb), .35); s.add(o, sub(hz('G2'), 4 * s.spb), .15)
    for e in range(4): s.hit('tk' if e % 2 == 0 else 'to', o + e, .35)
    for pos, n in ((0, 'C4'), (.5, 'Eb4'), (1, 'G4'), (1.5, 'Ab4'), (2, 'G4'), (3, 'Eb4'), (3.5, 'D4')):
        if b % 2 == 0 or pos < 2: s.note('pl', o + pos, .25, n, .22)
    if b in (0, 4): s.add(o, saw(hz('C3'), 1.8 * s.spb, 1, 4) + saw(hz('G3'), 1.8 * s.spb, .7, 4), .14)
    if b in (3, 7): s.add(o + 2, saw(hz('B2'), 1.8 * s.spb, 1, 4) + saw(hz('F3'), 1.8 * s.spb, .7, 4), .14)
norm_save('muzik_patron', s.loop(), .5, 2)

# ============ TOPLANTI (mini oyun): uyutan muzak + florasan vizilti + saat ============
s = Song(66, 16)
for b in range(4):
    o = b * 4
    s.chord('ep', o, 3.6, ['E3', 'G3', 'B3', 'D4'] if b % 2 == 0 else ['C3', 'E3', 'G3', 'B3'], .35)
    for e in range(4): s.hit('tk' if e % 2 == 0 else 'to', o + e, .3)
x = s.loop()
tt = np.arange(len(x)) / SR
x = x + (np.sin(2 * np.pi * 120 * tt) * .5 + np.sin(2 * np.pi * 240 * tt) * .2) * .05
norm_save('muzik_toplanti', x, .45, 3)

# ============ FORM (mini oyun): burokrasi valsi 3/4 ============
s = Song(138, 48)
vroots = ['A2', 'E2', 'A2', 'E2', 'D2', 'A2', 'E2', 'A2', 'C3', 'G2', 'C3', 'G2', 'F2', 'C3', 'E2', 'E2']
vch = [['C4', 'E4'], ['B3', 'E4'], ['C4', 'E4'], ['B3', 'D4'], ['D4', 'F4'], ['C4', 'E4'], ['B3', 'D4'], ['A3', 'C4'],
       ['C4', 'E4'], ['B3', 'D4'], ['C4', 'E4'], ['B3', 'F4'], ['A3', 'C4'], ['G3', 'E4'], ['G#3', 'D4'], ['G#3', 'B3']]
for b in range(16):
    o = b * 3
    s.note('pl', o, .9, vroots[b], .6)
    s.chord('ep', o + 1, .5, vch[b], .4); s.chord('ep', o + 2, .5, vch[b], .35)
    s.hit('rim', o + 1, .08); s.hit('rim', o + 2, .08)
s.seq('reed', 0, "E4:1 A4:1 B4:1 C5:2 B4:1 A4:1 G#4:1 A4:1 B4:3 "
                 "D5:1 C5:1 B4:1 A4:2 E4:1 F4:1 E4:1 D4:1 E4:3 "
                 "G4:1 C5:1 D5:1 E5:2 D5:1 C5:1 B4:1 C5:1 D5:3 "
                 "F5:1 E5:1 D5:1 C5:2 A4:1 B4:1 G#4:1 B4:1 A4:3", .3)
norm_save('muzik_form', s.loop(), .5)

# ============ BASLIK: minor synth-pop ============
s = Song(100, 32)
tch = [['A3', 'C4', 'E4'], ['F3', 'A3', 'C4'], ['C4', 'E4', 'G4'], ['G3', 'B3', 'D4']]
troots = ['A1', 'F1', 'C2', 'G1']
for rep in range(2):
    for b in range(4):
        o = (rep * 4 + b) * 4
        for n in tch[b]: s.add(o, pad(hz(n), 4 * s.spb), .12)
        for e in range(8): s.add(o + e * .5, pluck(hz(troots[b]) * (2 if e % 2 else 1), .4 * s.spb), .4)
        s.hit('k', o, .5); s.hit('k', o + 2, .5); s.hit('c', o + 1, .25); s.hit('c', o + 3, .25)
        for e in range(8): s.hit('h', o + e * .5, .07)
s.seq('bell', 0, "E5:1 D5:0.5 C5:0.5 A4:2 C5:1 D5:1 E5:1.5 G5:0.5 E5:2 D5:1 C5:1 "
                 "B4:1 C5:0.5 D5:0.5 B4:2 G4:2 .:2 "
                 "E5:1 D5:0.5 C5:0.5 A4:2 C5:1 D5:1 E5:1.5 A5:0.5 G5:2 E5:1 D5:1 "
                 "C5:1 B4:1 G4:1 B4:1 A4:4", .45)
norm_save('muzik_baslik', s.loop(), .5)

# ============ ODA: gece lo-fi ============
s = Song(72, 32)
och = [['G3', 'C4', 'E4'], ['F3', 'A3', 'C4', 'E4'], ['F3', 'B3', 'D4'], ['E3', 'G3', 'B3', 'D4']]
oroots = ['A2', 'D2', 'G2', 'C2']
for rep in range(2):
    for b in range(4):
        o = (rep * 4 + b) * 4
        s.chord('ep', o + .05, 3.5, och[b], .45)
        s.note('pl', o, 2, oroots[b], .45); s.note('pl', o + 2.5, 1.2, oroots[b], .3)
        s.hit('k', o, .3); s.hit('k', o + 2.5, .22); s.hit('s', o + 1, .22); s.hit('s', o + 3, .22)
        for e in range(8): s.hit('h', o + e * .5 + (.04 if e % 2 else 0), .05)
s.seq('vib', 8, "E5:1.5 D5:0.5 C5:2 .:4 A4:1 C5:1 B4:2 .:4", .3)
x = s.loop()
crack = np.zeros(len(x)); idx = rng.integers(0, len(x), 400); crack[idx] = rng.uniform(-1, 1, 400)
x = x + lowpass(crack, 2) * .08 + lowpass(rng.uniform(-1, 1, len(x)), 30) * .03
norm_save('muzik_oda', x, .5)

# ---------------- kisa muzikler ----------------
def jingle(notes, inst='bell', bpm=150):
    s = Song(bpm, 8); s.seq(inst, 0, notes, .7); return s.mix[:int(SR * 3)]
save('jingle_imza', jingle("C5:0.5 E5:0.5 G5:0.5 C6:1.5 G5:0.5 C6:2"), .7)
save('jingle_gunsonu', jingle("G4:0.5 C5:0.5 E5:0.5 G5:1 E5:0.5 G5:0.5 C6:3", 'vib', 140), .7)
wah = np.concatenate([saw(hz(n) * (1 + .02 * np.sin(2 * np.pi * 6 * t_(l))), l, 1, 5) for n, l in (('G3', .32), ('F#3', .32), ('F3', .32), ('E3', 1.1))])
wah[-2000:] *= np.linspace(1, 0, 2000)
save('olum', wah, .5)

# ---------------- ses efektleri ----------------
def sweep(f0, f1, d, kind='sq', duty=.5, curve=1.0):
    t = t_(d); f = f0 + (f1 - f0) * (t / d) ** curve
    ph = np.cumsum(f / SR) % 1
    if kind == 'sq': return np.where(ph < duty, 1.0, -1.0)
    if kind == 'tri': return 4 * np.abs(ph - .5) - 1
    return np.sin(2 * np.pi * ph)
def E(x, a=.003, r=.04): return fade(x, a, r)
def cat(*xs): return np.concatenate(xs)
def tone(f, d, kind='sin'):
    t = t_(d); return np.sin(2 * np.pi * f * t) if kind == 'sin' else np.where((f * t) % 1 < .5, 1.0, -1.0)
def cut(x, d): return x[:int(SR * d)]
def decay(x, k): return x * np.exp(-np.arange(len(x)) / SR * k)

save('ziplama', E(sweep(260, 620, .11, 'sin')), .4)
save('cift_ziplama', E(sweep(420, 980, .12, 'sin') + .3 * sweep(840, 1960, .12, 'sin')), .4)
save('inis', noise(.06) * np.exp(-t_(.06) * 60) + np.sin(2 * np.pi * 90 * t_(.06)) * np.exp(-t_(.06) * 40), .4)
save('blip', E(tone(980, .025) * np.exp(-t_(.025) * 60), .001, .005), .22)
save('sec', E(decay(cat(tone(660, .04), tone(990, .06)), 12), .002, .02), .35)
save('bildirim', E(cat(cut(bell(1320, .08), .1), cut(bell(1760, .14), .25))), .5)
save('mesaj', E(decay(cat(tone(1500, .05), tone(2100, .07)), 14)), .45)
save('yay', E(sweep(180, 900, .35, 'tri', curve=.5) * (1 + .5 * np.sin(2 * np.pi * 25 * t_(.35)))), .55)
save('kagit', noise(.18) * np.exp(-t_(.18) * 14) * (0.5 + 0.5 * np.sin(2 * np.pi * 40 * t_(.18))), .35)
save('kahve', cat(E(sweep(200, 260, .1, 'tri')) * .5, noise(.25) * np.exp(-t_(.25) * 8) * .4, E(sweep(600, 900, .08, 'sin'))), .45)
save('vurulma', noise(.25) * np.exp(-t_(.25) * 12) + sweep(400, 80, .25, 'sin') * .6, .6)
save('kontrol', cat(*[cut(bell(hz(n), .07), .09) for n in ('C5', 'E5', 'G5', 'C6')]), .4)
save('kapi_acil', E(sweep(120, 700, .5, 'tri', curve=2)), .45)
save('asansor', cat(cut(vibes(1046, .25), .3), cut(vibes(784, .45), .6)), .5)
save('merdiven_ters', E(sweep(500, 140, .5, 'tri')), .5)
save('alarm', E(cat(tone(880, .08, 'sq'), tone(660, .08, 'sq'), tone(880, .08, 'sq')) * .5), .3)
save('atas', E(cat(cut(bell(1568, .05), .06), cut(bell(2093, .1), .2))), .35)
save('mazeret', E(sweep(900, 400, .12, 'sin')), .35)
save('sersem', E(sweep(300, 200, .4, 'tri') * (1 + .6 * np.sin(2 * np.pi * 12 * t_(.4)))), .45)
save('lamba', noise(.5) * np.exp(-t_(.5) * 7) + np.sin(2 * np.pi * 2600 * t_(.5)) * np.exp(-t_(.5) * 25) * .3, .55)
save('trambolin', E(sweep(150, 600, .25, 'tri', curve=.4)), .55)
save('parca', cat(*[cut(bell(hz(n), .06), .07) for n in ('E5', 'B5')]), .4)
save('kafein', cat(*[cut(bell(hz(n), .05), .06) for n in ('C5', 'G5', 'C6', 'G5', 'C6', 'E6')]), .4)
save('dongu', E(sweep(800, 200, .3, 'tri')), .45)
save('captcha', cat(tone(1200, .03, 'sq'), np.zeros(int(SR * .03)), tone(1500, .03, 'sq')), .3)
# v3 yeni efektler
save('zil', cut(bell(2637, .6), .9) + .4 * cut(bell(3951, .6), .9), .5)
save('su', cat(*[np.sin(2 * np.pi * f * t_(.07)) * np.exp(-t_(.07) * 30) for f in (320, 260, 380, 300)]), .5)
save('buyume', cat(*[E(sweep(f, f * 1.6, .09, 'tri')) * .6 + noise(.09) * .15 for f in (200, 260, 330, 420, 520, 650)]), .5)
save('fotokopi', E(cat(noise(.4) * .2 + sweep(120, 180, .4, 'tri') * .5, sweep(180, 120, .4, 'tri') * .5)), .45)
save('otomat', cat(kick(1) * .8, E(noise(.22)) * np.exp(-t_(.22) * 20) * .5), .55)
save('sallama', cat(*[noise(.05) * np.exp(-t_(.05) * 40) for _ in range(5)]), .45)
save('dusme', cat(kick(1), noise(.4) * np.exp(-t_(.4) * 6) * .7), .7)
save('sikisma', cat(noise(.1) * .6, E(tone(140, .25, 'sq')) * .4, noise(.1) * .6), .5)
save('kupa', cut(bell(2900, .3), .4), .4)
save('telefon', cat(*[E(tone(1100 if i % 2 else 1300, .04)) for i in range(14)], np.zeros(int(SR * .25))), .4)
save('sesli', E(np.sin(2 * np.pi * 180 * t_(.6) + 6 * np.sin(2 * np.pi * 7 * t_(.6)))), .45)
save('dua', cat(*[cut(bell(hz(n), .05), .07) for n in ('E6', 'G6', 'B6', 'E7')]), .35)
save('damga', cat(kick(1), noise(.08) * np.exp(-t_(.08) * 40) * .5), .7)
save('hata', E(tone(110, .22, 'sq') * .6 + tone(116, .22, 'sq') * .6), .4)
save('dogru', cat(cut(bell(hz('G5'), .06), .08), cut(bell(hz('D6'), .1), .3)), .45)
save('cizim', highpass(noise(.08)) * .5, .3)
save('esneme', E(sweep(520, 180, .9, 'sin') * (1 + .3 * np.sin(2 * np.pi * 6 * t_(.9)))), .45)
save('kopya', cat(noise(.15) * np.exp(-t_(.15) * 10), E(sweep(300, 900, .2, 'tri')) * .5), .45)
save('kutu_kac', E(sweep(700, 1300, .08, 'sin')), .3)
# v5: cay, kagit top, Sadik, mikrodalga
save('cay', cat(*[np.sin(2 * np.pi * f * t_(.08)) * np.exp(-t_(.08) * 22) for f in (210, 180, 240, 195)]), .5)
save('burusma', cat(*[highpass(noise(.035)) * np.exp(-t_(.035) * 40) * (.5 + .1 * k) for k in range(7)]), .45)
save('firlat', E(highpass(noise(.22)) * np.exp(-t_(.22) * 7)), .35)
save('cop', E(cut(bell(196, .25), .3) * .8 + noise(.3) * np.exp(-t_(.3) * 28) * .5), .55)
save('tekerlek', E(noise(.5) * (.35 + .65 * (np.sin(2 * np.pi * 26 * t_(.5)) > .6)) * np.exp(-t_(.5) * 2.5)), .3)
tt = t_(1.2)
save('mikrodalga', E((np.sin(2 * np.pi * 118 * tt) + .5 * np.sin(2 * np.pi * 236 * tt) + .25 * np.sin(2 * np.pi * 354 * tt)) * (1 + .15 * np.sin(2 * np.pi * 4 * tt)) + .08 * noise(1.2), .05, .1), .35)
save('ding', cut(bell(2093, .7), 1.0) + .5 * cut(bell(2637, .7), 1.0), .5)
save('patlama', E(noise(.4) * np.exp(-t_(.4) * 8) + sweep(260, 40, .4, 'sin') * np.exp(-t_(.4) * 5) * .8), .7)
print('ok', len(os.listdir(OUT)))
# ---------------- v7: Gun 2 / Gun 3 / son gun muzikleri ve efektleri ----------------
# ARSIV (Gun 2 bodrum): karanlik, D minor, 72 bpm. Alt drone + pizzicato ostinato + seyrek vibrafon + damla
s = Song(72, 32)
for b in range(8):
    o = b * 4
    s.note('sub', o, 4.2, ['D2', 'D2', 'Bb1', 'A1', 'D2', 'D2', 'G1', 'A1'][b], .55)
    for i, n in enumerate(['D3', 'A3', 'F3', 'A3'] if b % 4 != 3 else ['C#3', 'A3', 'E3', 'A3']): s.note('pl', o + i, .8, n, .35)
    s.hit('to', o + 3.5, .12)
    if b % 2 == 1: s.hit('rim', o + 2, .1)
s.seq('vib', 0, "F4:3 E4:1 D4:4 .:4 A4:2 G4:1 F4:1 E4:4 .:4 F4:2 G4:2 A4:3 .:1", .32)
for t0 in (1.75, 9.5, 14.25, 21.5, 27.75): s.add(t0, cut(bell(hz('A6'), .08), .12), .12)
norm_save('muzik_arsiv', s.loop(), .5)
# CEPHE (Gun 3 dis cephe): ruzgarli, havadar; A dorian, 100 bpm
s = Song(100, 64)
pch = [['A3', 'C4', 'E4', 'B4'], ['F3', 'A3', 'C4', 'E4'], ['C3', 'G3', 'B3', 'E4'], ['G3', 'B3', 'D4', 'F#4']]
for b in range(16):
    o = b * 4; c = pch[b % 4]
    s.chord('pad', o, 4.1, c, .5)
    s.note('pl', o, 1.5, down(c[0]), .45); s.note('pl', o + 2.5, 1, down(c[0]), .3)
    for e in range(8): s.hit('sh', o + e * .5, .12 if e % 2 else .07)
    s.hit('k', o, .25); s.hit('rim', o + 1.5, .12); s.hit('rim', o + 3, .1)
s.seq('bell', 0, "E5:2 D5:1 C5:1 B4:4 A4:2 B4:1 C5:1 D5:4 E5:2 G5:2 F#5:2 D5:2 E5:8 "
                 "C5:2 B4:1 A4:1 G4:4 A4:2 B4:2 C5:4 B4:2 A4:2 G4:2 F#4:2 A4:8", .33)
norm_save('muzik_cephe', s.loop(), .5)
# YONETIM KATI (Gun 3 ic): soguk zarafet, C minor, 88 bpm
s = Song(88, 32)
ych = [['C4', 'Eb4', 'G4', 'Bb4'], ['Ab3', 'C4', 'Eb4', 'G4'], ['F3', 'Ab3', 'C4', 'Eb4'], ['G3', 'B3', 'D4', 'F4']]
for b in range(8):
    o = b * 4; c = ych[b % 4]
    for pos in (0, 1.5, 2.5): s.chord('ep', o + pos, .9, c, .45)
    s.note('pl', o, 1, down(c[0]), .45); s.note('pl', o + 2, 1, down(c[2]), .35)
    s.hit('k', o, .3); s.hit('tk', o + 1, .1); s.hit('tk', o + 3, .1); s.hit('h', o + 2, .08)
s.seq('reed', 0, "G4:2 F4:1 Eb4:1 D4:4 Eb4:2 F4:1 G4:1 C4:4 Ab4:2 G4:1 F4:1 Eb4:4 D4:2 Eb4:1 F4:1 G4:4", .3)
norm_save('muzik_yonetim', s.loop(), .5)
# KAGIT DUNYASI (son gun): hizli burokrasi marsi, G minor, 126 bpm
s = Song(126, 32)
for b in range(8):
    o = b * 4; r = ['G2', 'D2', 'Eb2', 'D2', 'G2', 'C3', 'D3', 'D2'][b]
    for i in range(4): s.note('pl', o + i, .5, r, .45)
    s.hit('k', o, .4); s.hit('k', o + 2, .35); s.hit('s', o + 1, .25); s.hit('s', o + 3, .25)
    for e in range(8): s.hit('h', o + e * .5, .06)
    s.hit('ty', o + 3.5, .2)
s.seq('reed', 0, "D5:1 Bb4:0.5 G4:0.5 D4:1 G4:1 Bb4:1 A4:0.5 G4:0.5 F#4:2 G4:1 A4:1 Bb4:1 C5:1 D5:2 .:2 "
                 "Eb5:1 D5:0.5 C5:0.5 Bb4:1 A4:1 G4:1 A4:0.5 Bb4:0.5 A4:2 D5:1 C5:1 Bb4:1 A4:1 G4:3 .:1", .32)
norm_save('muzik_final', s.loop(), .5)
# SON: sicak, F major, 80 bpm
s = Song(80, 32)
sch = [['F3', 'A3', 'C4', 'E4'], ['D3', 'F3', 'A3', 'C4'], ['Bb2', 'D3', 'F3', 'A3'], ['C3', 'E3', 'G3', 'Bb3']]
for b in range(8):
    o = b * 4; c = sch[b % 4]
    s.chord('ep', o, 2, c, .5); s.chord('ep', o + 2, 2, c, .35)
    s.note('pl', o, 2, down(c[0]), .45); s.note('pl', o + 2, 2, down(c[2]), .3)
    s.hit('sh', o + 1, .06); s.hit('sh', o + 3, .06)
s.seq('vib', 0, "A4:2 C5:2 F5:4 E5:2 D5:1 C5:1 D5:4 C5:2 A4:2 F4:4 G4:2 A4:1 Bb4:1 G4:4", .38)
norm_save('muzik_son', s.loop(), .5)
# efektler
save('buhar', E(highpass(noise(.7)) * (0.6 + 0.4 * np.sin(2 * np.pi * 3 * t_(.7))) * np.exp(-t_(.7) * 1.5), .05, .2), .35)
save('kivilcim', cat(*[highpass(noise(.02)) * np.exp(-t_(.02) * 90) * (1 if k % 3 else .4) for k in range(9)]), .4)
save('sigorta', cat(kick(1) * .9, E(sweep(60, 120, .6, 'sin') * .6 + .1 * noise(.6) * np.exp(-t_(.6) * 6))), .6)
save('boru', E(decay(tone(420, .12, 'tri') + .5 * tone(1260, .12), 30) + highpass(noise(.12)) * np.exp(-t_(.12) * 60) * .3, .001, .02), .45)
save('ruzgar', E(lowpass(noise(1.2), 18) * np.sin(np.pi * t_(1.2) / 1.2) * 3.2, .1, .3), .5)
save('kol', E(highpass(noise(.02)) * .6 + tone(1800, .02, 'sq') * .2, .001, .005), .3)
save('cokme', cat(*[noise(.06) * np.exp(-t_(.06) * 30) * (1 - k * .08) + .4 * np.sin(2 * np.pi * (180 - k * 10) * t_(.06)) * np.exp(-t_(.06) * 30) for k in range(8)]), .55)
save('bant', E(highpass(noise(.25)) * (.3 + .7 * (np.sin(2 * np.pi * 40 * t_(.25)) > 0)) * .5), .35)
save('kelime', E(decay(cat(tone(880, .03), tone(1320, .05)), 18)), .35)
save('ezilme', cat(kick(1), noise(.2) * np.exp(-t_(.2) * 14) * .6), .7)
save('guvercin', cat(*[E(sweep(500, 380, .12, 'sin')) * .6 for _ in range(2)]), .35)
print('v7 ses ok', len(os.listdir(OUT)))
