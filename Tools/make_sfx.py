"""Synthesizes every sound effect and the ambient loop used by Energi Bersih Quest.

All audio is generated from code (no samples), so the assets are original work.
Run: uv run --with numpy python Tools/make_sfx.py
Output: Assets/Audio/*.wav (44.1 kHz, 16-bit mono)
"""
import pathlib
import wave

import numpy as np

SR = 44100
OUT = pathlib.Path(__file__).resolve().parent.parent / "Assets" / "Audio"
rng = np.random.default_rng(7)


def t(dur):
    return np.arange(int(SR * dur)) / SR


def note(freq, dur, wave_type="sine", attack=0.005, decay=None):
    x = t(dur)
    if wave_type == "sine":
        s = np.sin(2 * np.pi * freq * x)
    elif wave_type == "tri":
        s = 2 / np.pi * np.arcsin(np.sin(2 * np.pi * freq * x))
    elif wave_type == "square":
        s = np.tanh(4 * np.sin(2 * np.pi * freq * x)) * 0.6
    elif wave_type == "bell":  # sine + inharmonic partials
        s = np.sin(2 * np.pi * freq * x) + 0.4 * np.sin(2 * np.pi * freq * 2.76 * x) * np.exp(-x * 18)
    env = np.minimum(1, x / attack) * np.exp(-x * (decay if decay else 6 / dur))
    return s * env


def mix_at(base, clip, start):
    i = int(start * SR)
    end = min(len(base), i + len(clip))
    base[i:end] += clip[: end - i]
    return base


def lowpass(sig, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i, v in enumerate(sig):
        y = (1 - a) * v + a * y
        out[i] = y
    return out


def noise(dur):
    return rng.uniform(-1, 1, int(SR * dur))


def save(name, sig, peak=0.85):
    sig = sig / (np.max(np.abs(sig)) + 1e-9) * peak
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((sig * 32767).astype(np.int16).tobytes())
    print("wrote", name)


def hz(semitones_from_a4):
    return 440 * 2 ** (semitones_from_a4 / 12)


C5, E5, G5, C6, E6, G6 = (hz(n) for n in (3, 7, 10, 15, 19, 22))

# Energy orb: sparkly rising arpeggio.
s = np.zeros(int(SR * 0.55))
for i, f in enumerate((C6, E6, G6, C6 * 2)):
    mix_at(s, note(f, 0.35, "bell", decay=10), i * 0.06)
save("sfx_orb_pickup", s, 0.7)

# Collector claim: two-step coin blip.
s = np.zeros(int(SR * 0.25))
mix_at(s, note(hz(14), 0.08, "square", decay=25), 0)
mix_at(s, note(hz(19), 0.18, "square", decay=14), 0.06)
save("sfx_collect", lowpass(s, 6000), 0.55)

# Purchase / build: rising major chord plus an airy whoosh.
s = np.zeros(int(SR * 1.1))
for i, f in enumerate((C5, E5, G5, C6)):
    mix_at(s, note(f, 0.9 - i * 0.1, "tri", decay=4), i * 0.07)
w = lowpass(noise(0.6), 1800) * np.sin(np.linspace(0, np.pi, int(SR * 0.6))) * 0.6
mix_at(s, w, 0)
save("sfx_purchase", s, 0.75)

# Not enough EcoCoin: two soft descending tones.
s = np.zeros(int(SR * 0.4))
mix_at(s, note(hz(-2), 0.16, "tri", decay=12), 0)
mix_at(s, note(hz(-7), 0.22, "tri", decay=10), 0.13)
save("sfx_deny", s, 0.6)

# Coal plant shutdown: power-down sweep with rumble.
d = 1.6
x = t(d)
freq = 140 * np.exp(-x * 1.6) + 30
phase = 2 * np.pi * np.cumsum(freq) / SR
saw = 2 * (phase / (2 * np.pi) % 1) - 1
s = lowpass(saw, 900) * np.exp(-x * 1.2) + lowpass(noise(d), 300) * np.exp(-x * 2) * 0.8
save("sfx_shutdown", s, 0.8)

# Victory fanfare.
s = np.zeros(int(SR * 2.6))
seq = [(C5, 0.0, 0.25), (E5, 0.18, 0.25), (G5, 0.36, 0.25), (C6, 0.54, 1.6)]
for f, start, dur in seq:
    mix_at(s, note(f, dur, "tri", decay=2.2 / dur), start)
    mix_at(s, note(f * 2, dur, "bell", decay=4 / dur) * 0.25, start)
for f in (E5, G5):
    mix_at(s, note(f, 1.6, "sine", attack=0.08, decay=1.4) * 0.5, 0.54)
save("sfx_victory", s, 0.8)

# UI click.
save("ui_click", note(hz(24), 0.05, "sine", decay=60) + lowpass(noise(0.05), 4000) * np.exp(-t(0.05) * 90) * 0.3, 0.5)

# Footsteps on grass: four filtered noise variations.
for i in range(4):
    d = 0.14
    x = t(d)
    s = lowpass(noise(d), 1200 + i * 250) * np.exp(-x * 38) + lowpass(noise(d), 300) * np.exp(-x * 60) * 0.8
    save(f"sfx_step_{i + 1}", s, 0.5)

# Ambient island loop: waves, breeze and occasional bird chirps; seamless 24 s loop.
d = 24.0
x = t(d)
waves = lowpass(noise(d), 500) * (0.55 + 0.45 * np.sin(2 * np.pi * x / 6.0) ** 2)
breeze = lowpass(noise(d), 1500) * (0.25 + 0.15 * np.sin(2 * np.pi * x / 8.0))
amb = waves + breeze * 0.6
for _ in range(9):
    start = rng.uniform(0.5, d - 1.5)
    base = rng.uniform(2600, 3800)
    for k in range(rng.integers(2, 4)):
        cd = 0.09
        cx = t(cd)
        f = base + 900 * np.sin(np.pi * cx / cd)
        chirp = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * cx / cd) ** 2
        mix_at(amb, chirp * 0.12, start + k * 0.13)
# Crossfade tail into head so the loop point is inaudible.
fade = int(SR * 1.5)
ramp = np.linspace(0, 1, fade)
amb[:fade] = amb[:fade] * ramp + amb[-fade:] * (1 - ramp)
amb = amb[:-fade]
save("amb_island_loop", amb, 0.6)


# Background music: relaxed island groove, 96 BPM, 16 bars, loops exactly.
def mallet(freq, dur):
    """Kalimba/marimba-like pluck: fundamental + soft octave, fast decay."""
    x = t(dur)
    s = np.sin(2 * np.pi * freq * x) + 0.35 * np.sin(2 * np.pi * freq * 4 * x) * np.exp(-x * 30)
    return s * np.minimum(1, x / 0.004) * np.exp(-x * 5.5)


def pad(freqs, dur):
    x = t(dur)
    s = sum(np.sin(2 * np.pi * f * x) + 0.5 * np.sin(2 * np.pi * f * 1.003 * x) for f in freqs)
    env = np.minimum(1, x / 0.6) * np.minimum(1, (dur - x) / 0.6)
    return s * env


BPM = 96
beat = 60 / BPM
bar = 4 * beat
bars = 16
music = np.zeros(int(SR * bar * bars))
# I - vi - IV - V in C major, with the melody on the C major pentatonic scale.
chords = [(0, 4, 7), (-3, 0, 4), (-7, -3, 0), (-5, -1, 2)]
penta = [0, 2, 4, 7, 9, 12, 14, 16]
C4 = hz(-9)
melody_rng = np.random.default_rng(42)
phrase = [int(melody_rng.integers(0, len(penta))) for _ in range(16)]
for b in range(bars):
    root = chords[b % 4]
    start = b * bar
    mix_at(music, pad([C4 * 2 ** (n / 12) for n in root], bar) * 0.10, start)
    # Bass on beats 1 and 3.
    for k in (0, 2):
        mix_at(music, note(C4 / 2 * 2 ** (root[0] / 12), beat * 1.5, "sine", attack=0.01, decay=3) * 0.45, start + k * beat)
    # Offbeat shaker (soft noise).
    for k in range(4):
        sh = lowpass(noise(0.05), 7000) * np.exp(-t(0.05) * 80) * 0.06
        mix_at(music, sh, start + k * beat + beat / 2)
    # Melody: 8th notes with rests, repeating 4-bar phrase with variation on bars 8-15.
    for k in range(8):
        idx = phrase[(b % 4) * 4 + k // 2]
        if (k + b) % 3 == 2:
            continue
        if b >= 8 and k % 4 == 3:
            idx = min(idx + 2, len(penta) - 1)
        f = C4 * 2 * 2 ** (penta[idx] / 12)
        mix_at(music, mallet(f, beat * 1.2) * 0.32, start + k * beat / 2)
save("music_island_loop", music, 0.7)
