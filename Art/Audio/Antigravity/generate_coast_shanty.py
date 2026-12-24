#!/usr/bin/env python3
"""
Echo — Wave 9 Maritime Sea-Shanty Theme Synthesizer for Music_Coast.wav
(Pure Python Stdlib, 44.1 kHz 16-bit Stereo PCM, exact 0.00000 loop seam, < -2.0 dBFS)

Replaces the old grating brass/French horn WarFront/Saltcoast loop with a warm,
spirited 6/8 maritime sea-shanty in D Dorian (28.8 s exact loop, 16 bars of 6/8
at dotted-quarter = 100 BPM):
  - Rhythmic bowed cello & double-bass maritime pulse (ONE-two-three FOUR-five-six)
  - Warm multi-reed bellows concertina / accordion off-beat chordal swells
  - Singing coastal folk fiddle / violin lead weaving a buoyant sea-shanty melody
  - Sparkling Karplus-Strong plucked harbour harp / mandolin arpeggios
  - Gentle warm wooden deck bodhran thump + soft brush lilt
  - ZERO brass / trumpet buzz!
"""

from array import array
import math
import os
import random
import wave

SR = 44100
TWO_PI = 2.0 * math.pi

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT_PATH = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Music", "Music_Coast.wav")

_NOTE_SEMITONES = {
    "Cb": -1, "C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3,
    "Fb": 4, "E": 4, "E#": 5, "F": 5, "F#": 6, "Gb": 6, "G": 7,
    "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11, "B#": 12,
}


def note_hz(name: str) -> float:
    if len(name) >= 3 and name[1] in ("#", "b"):
        pitch, octave = name[:2], int(name[2:])
    else:
        pitch, octave = name[0], int(name[1:])
    midi = 12 * (octave + 1) + _NOTE_SEMITONES[pitch]
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def make_buf(n: int) -> array:
    return array("f", [0.0]) * n


class Biquad:
    __slots__ = ("b0", "b1", "b2", "a1", "a2", "z1", "z2")

    def __init__(self) -> None:
        self.b0 = 1.0
        self.b1 = self.b2 = self.a1 = self.a2 = self.z1 = self.z2 = 0.0

    def set_lowpass(self, freq: float, q: float = 0.707) -> None:
        freq = max(20.0, min(freq, SR * 0.46))
        w0 = TWO_PI * freq / SR
        cos_w = math.cos(w0)
        alpha = math.sin(w0) / (2.0 * q)
        a0 = 1.0 + alpha
        self.b0 = ((1.0 - cos_w) * 0.5) / a0
        self.b1 = (1.0 - cos_w) / a0
        self.b2 = ((1.0 - cos_w) * 0.5) / a0
        self.a1 = (-2.0 * cos_w) / a0
        self.a2 = (1.0 - alpha) / a0

    def set_bandpass(self, freq: float, q: float = 2.0) -> None:
        freq = max(20.0, min(freq, SR * 0.46))
        w0 = TWO_PI * freq / SR
        cos_w = math.cos(w0)
        alpha = math.sin(w0) / (2.0 * q)
        a0 = 1.0 + alpha
        self.b0 = alpha / a0
        self.b1 = 0.0
        self.b2 = -alpha / a0
        self.a1 = (-2.0 * cos_w) / a0
        self.a2 = (1.0 - alpha) / a0

    def process(self, x: float) -> float:
        y = self.b0 * x + self.z1
        self.z1 = self.b1 * x - self.a1 * y + self.z2
        self.z2 = self.b2 * x - self.a2 * y
        return y


def add_stereo_wrap(left: array, right: array, start_idx: int, mono: array, gain: float = 1.0, pan: float = 0.0) -> None:
    n = len(left)
    angle = (pan + 1.0) * 0.25 * math.pi
    gl = gain * math.cos(angle)
    gr = gain * math.sin(angle)
    m = len(mono)
    idx = start_idx % n
    for i in range(m):
        v = mono[i]
        left[idx] += v * gl
        right[idx] += v * gr
        idx += 1
        if idx == n:
            idx = 0


def synth_bowed_string(
    freq: float,
    dur: float,
    velocity: float,
    formants: tuple[tuple[float, float, float], ...],
    vibrato_hz: float = 5.3,
    vibrato_depth: float = 0.008,
    attack_s: float = 0.045,
    release_s: float = 0.14,
    bright: float = 1.0,
    portamento_from: float | None = None,
) -> array:
    n = max(1, int(round((dur + release_s) * SR)))
    out = make_buf(n)
    max_harm = min(18, int((SR * 0.42) / max(40.0, freq)))
    # Warm bowed-string harmonic weights (1/h^1.22 roll-off — rich & woody, zero harsh buzz)
    harm_amps = [((1.0 / (h ** 1.18)) * (0.9 + 0.15 * bright if h <= 5 else 0.72 * bright)) for h in range(1, max_harm + 1)]

    lp = Biquad()
    lp.set_lowpass(min(4600.0, max(1600.0, freq * (5.2 + 2.0 * bright))), 0.72)
    res_filters = []
    for f_hz, f_q, f_gain in formants:
        bq = Biquad()
        bq.set_bandpass(f_hz, f_q)
        res_filters.append((bq, f_gain))

    phase = 0.0
    rng = random.Random(int(freq * 100) + n)
    att_n = max(1, int(attack_s * SR))
    rel_start = max(att_n, int(dur * SR))
    rel_n = max(1, n - rel_start)
    porto_n = int(0.06 * SR) if portamento_from else 0

    for i in range(n):
        t = i / SR
        if i < att_n:
            u = i / att_n
            env = 0.5 - 0.5 * math.cos(math.pi * u)
        elif i < rel_start:
            env = 1.0 - 0.08 * ((i - att_n) / max(1, rel_start - att_n))
        else:
            u = (i - rel_start) / rel_n
            env = (0.5 + 0.5 * math.cos(math.pi * u)) * 0.92

        f_now = freq
        if porto_n > 0 and i < porto_n:
            p = i / porto_n
            f_now = portamento_from + (freq - portamento_from) * (p * p * (3.0 - 2.0 * p))

        vib_fade = min(1.0, max(0.0, (t - 0.10) / 0.22))
        f_inst = f_now * (1.0 + vibrato_depth * vib_fade * math.sin(TWO_PI * vibrato_hz * t))
        phase += TWO_PI * f_inst / SR
        if phase >= TWO_PI:
            phase -= TWO_PI

        s = 0.0
        for idx, amp in enumerate(harm_amps):
            s += amp * math.sin(phase * (idx + 1))
        # Subtle horsehair rosin warmth during attack
        if i < att_n * 2:
            s += (rng.random() * 2.0 - 1.0) * 0.035 * (1.0 - i / (att_n * 2))

        s = lp.process(s)
        body = s * 0.45
        for bq, fg in res_filters:
            body += bq.process(s) * fg
        out[i] = body * env * velocity * 0.28
    return out


def synth_concertina_chord(
    freqs: tuple[float, ...],
    dur: float,
    velocity: float = 0.55,
    attack_s: float = 0.035,
    release_s: float = 0.12,
) -> array:
    """
    Warm maritime concertina / accordion bellows chord:
    Each note blends two gently detuned (±3.5 cents musette) warm reed voices
    with soft odd/even wood-chest harmonics and gentle bellows swell, low-passed
    at 1850 Hz so it sounds woody, inviting, and completely non-harsh.
    """
    n = max(1, int(round((dur + release_s) * SR)))
    out = make_buf(n)
    att_n = max(1, int(attack_s * SR))
    rel_start = max(att_n, int(dur * SR))
    rel_n = max(1, n - rel_start)

    lp1 = Biquad()
    lp1.set_lowpass(1850.0, 0.72)
    chest = Biquad()
    chest.set_bandpass(480.0, 1.4)

    # Precompute phase increments for warm paired reeds (fundamental, 2nd, 3rd, 4th, 5th soft rolloff)
    voices = []
    detune_ratio = 2.0 ** (3.5 / 1200.0)
    for f in freqs:
        voices.append((TWO_PI * f / SR, 1.0))
        voices.append((TWO_PI * (f * detune_ratio) / SR, 0.72))
        voices.append((TWO_PI * (f / detune_ratio) / SR, 0.72))
    phases = [0.0] * len(voices)
    norm = 1.0 / max(1, len(freqs))

    for i in range(n):
        t = i / SR
        if i < att_n:
            u = i / att_n
            env = 0.5 - 0.5 * math.cos(math.pi * u)
        elif i < rel_start:
            # Gentle living bellows swell
            u = (i - att_n) / max(1, rel_start - att_n)
            env = 0.88 + 0.12 * math.sin(math.pi * u)
        else:
            u = (i - rel_start) / rel_n
            env = 0.88 * (0.5 + 0.5 * math.cos(math.pi * u))

        s = 0.0
        for v_idx, (inc, w) in enumerate(voices):
            p = phases[v_idx] + inc
            if p >= TWO_PI:
                p -= TWO_PI
            phases[v_idx] = p
            # Warm wooden free-reed spectrum (rich fundamental + 2nd + soft 3rd/4th)
            s += w * (
                1.00 * math.sin(p)
                + 0.46 * math.sin(2.0 * p)
                + 0.24 * math.sin(3.0 * p)
                + 0.10 * math.sin(4.0 * p)
                + 0.05 * math.sin(5.0 * p)
            )
        s = lp1.process(s * norm)
        s = s * 0.78 + chest.process(s) * 0.45
        out[i] = s * env * velocity * 0.24
    return out


def synth_harp_pluck(freq: float, dur: float = 1.6, velocity: float = 0.65, seed: int = 1) -> array:
    """Karplus-Strong warm plucked harbour harp / mandolin string."""
    n = max(1, int(round(dur * SR)))
    out = make_buf(n)
    delay = max(2, int(round(SR / max(55.0, freq))))
    rng = random.Random(seed + int(freq * 17))
    ring = [0.0] * delay
    # Softly filtered noise burst for warm nylon/gut string pluck
    prev = 0.0
    for i in range(delay):
        w = rng.random() * 2.0 - 1.0
        prev = 0.55 * prev + 0.45 * w
        ring[i] = prev
    mean = sum(ring) / delay
    for i in range(delay):
        ring[i] -= mean

    damp = 0.9955 if freq < 400.0 else 0.9935
    idx = 0
    for i in range(n):
        cur = ring[idx]
        nxt = ring[(idx + 1) % delay]
        ring[idx] = damp * 0.5 * (cur + nxt)
        idx = (idx + 1) % delay
        fade = 1.0 if i < n - int(0.06 * SR) else max(0.0, (n - i) / max(1, int(0.06 * SR)))
        out[i] = cur * velocity * 0.42 * fade
    return out


def synth_bodhran(accent: bool = True, seed: int = 1) -> array:
    """Warm wooden Irish/maritime frame-drum thump (bodhran) or light rim tap."""
    dur = 0.24 if accent else 0.11
    n = int(round(dur * SR))
    out = make_buf(n)
    rng = random.Random(seed)
    lp = Biquad()
    lp.set_lowpass(240.0 if accent else 720.0, 0.85)
    f0 = 92.0 if accent else 168.0
    f1 = 54.0 if accent else 118.0
    phase = 0.0
    for i in range(n):
        t = i / SR
        env = math.exp(-t * (14.0 if accent else 28.0))
        freq = f1 + (f0 - f1) * math.exp(-t * 36.0)
        phase += TWO_PI * freq / SR
        skin = math.sin(phase) * (0.9 if accent else 0.45)
        brush = (rng.random() * 2.0 - 1.0) * math.exp(-t * 48.0) * (0.28 if accent else 0.42)
        out[i] = lp.process(skin + brush) * env * (0.58 if accent else 0.24)
    return out


def apply_circular_reverb(
    left: array,
    right: array,
    wet: float = 0.28,
    decay: float = 0.72,
    damp_hz: float = 4200.0,
) -> tuple[array, array]:
    """Two-pass circular Schroeder reverb so the reverb tail wraps seamlessly around sample 0."""
    n = len(left)
    comb_delays_l = (1553, 1697, 1933, 2207)
    comb_delays_r = (1601, 1747, 1997, 2269)
    wet_l = make_buf(n)
    wet_r = make_buf(n)
    damp = math.exp(-TWO_PI * damp_hz / SR)

    for delays, src, dst in ((comb_delays_l, left, wet_l), (comb_delays_r, right, wet_r)):
        for d in delays:
            buf = [0.0] * d
            lp_s = 0.0
            idx = 0
            # Pass 1 warms the delay lines with the end of the loop; Pass 2 records seamless wet output
            for p in range(2):
                for i in range(n):
                    y = buf[idx]
                    lp_s = y * (1.0 - damp) + lp_s * damp
                    buf[idx] = src[i] + lp_s * decay
                    idx += 1
                    if idx == d:
                        idx = 0
                    if p == 1:
                        dst[i] += y * 0.25

    out_l = make_buf(n)
    out_r = make_buf(n)
    dry = 1.0 - wet * 0.35
    for i in range(n):
        # Gentle stereo cross-feed in wet tail for lush coastal harbour width
        out_l[i] = left[i] * dry + (wet_l[i] * 0.80 + wet_r[i] * 0.20) * wet
        out_r[i] = right[i] * dry + (wet_r[i] * 0.80 + wet_l[i] * 0.20) * wet
    return out_l, out_r


def write_stereo_loop(path: str, left: array, right: array, target_peak: float = 0.76) -> dict[str, float]:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(left)
    mean_l = sum(left) / n
    mean_r = sum(right) / n
    peak = 0.0
    for i in range(n):
        lv = math.tanh(left[i] - mean_l)
        rv = math.tanh(right[i] - mean_r)
        left[i] = lv
        right[i] = rv
        m = max(abs(lv), abs(rv))
        if m > peak:
            peak = m
    gain = (target_peak / peak) if peak > 1e-9 else 1.0

    # Absorb any tiny residual seam over 18 ms so sample[n-1] -> sample[0] is exact 0.00000
    seam = min(int(0.018 * SR), n // 16)
    dl = left[n - 1] - left[0]
    dr = right[n - 1] - right[0]
    for i in range(seam):
        fade = 0.5 + 0.5 * math.cos(math.pi * i / seam)
        left[i] += dl * fade
        right[i] += dr * fade
    left[0] = left[n - 1]
    right[0] = right[n - 1]

    pcm = array("h", [0]) * (n * 2)
    max_s = 0
    sum_sq = 0.0
    for i in range(n):
        lv = max(-0.88, min(0.88, left[i] * gain))
        rv = max(-0.88, min(0.88, right[i] * gain))
        il = int(round(lv * 32767.0))
        ir = int(round(rv * 32767.0))
        pcm[2 * i] = il
        pcm[2 * i + 1] = ir
        m = max(abs(il), abs(ir))
        if m > max_s:
            max_s = m
        sum_sq += (il / 32768.0) ** 2 + (ir / 32768.0) ** 2

    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())

    peak_db = 20.0 * math.log10(max(1e-9, max_s / 32768.0))
    rms_db = 10.0 * math.log10(max(1e-12, 0.5 * sum_sq / n))
    seam_delta = max(abs(pcm[0] - pcm[-2]), abs(pcm[1] - pcm[-1])) / 32768.0
    return {"duration_s": n / SR, "peak_db": peak_db, "rms_db": rms_db, "seam_delta": seam_delta}


def compose_maritime_shanty() -> dict[str, float]:
    """
    16 bars of 6/8 maritime sea-shanty in D Dorian.
    Each bar = 6 eighth-note steps; dotted-quarter = 100 BPM -> 1 eighth = 0.20 s -> 1 bar = 1.20 s -> 16 bars = 19.20 s.
    24 bars (A1 + A2 + B1 + A3) = 28.80 s exact stereo loop!
    """
    eighth = 0.20  # 100 BPM dotted-quarter, 300 eighth-notes/min -> buoyant sea-shanty lilt!
    bar_steps = 6
    bars = 24
    total_s = bars * bar_steps * eighth  # exact 28.80 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    cello_formants = ((180.0, 2.1, 1.00), (430.0, 2.4, 0.85), (880.0, 2.8, 0.48))
    fiddle_formants = ((285.0, 2.2, 0.82), (540.0, 2.6, 1.05), (1180.0, 2.9, 0.68), (2450.0, 3.0, 0.28))

    # 24-bar D Dorian sea-shanty progression (A: 0-7, A': 8-15, B harbour lift: 16-23)
    # Each bar: (bass1, bass4, chord_notes, harp_arp)
    chords = [
        # Section A (bars 0-7): Classic rollicking D Dorian sea-shanty
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "A4", "F4")),  # 0: Dm
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "F4", "D4", "A3", "F3")),  # 1: Dm
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "C4", "E4", "G4", "E4")),  # 2: C
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "E4", "C4", "G3", "E3")),  # 3: C
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "A4", "F4")),  # 4: Dm
        ("G2", "D3", ("G3", "B3", "D4"),  ("G3", "B3", "D4", "G4", "D4", "B3")),  # 5: G (bright Dorian IV!)
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "C4", "E4", "G4", "E4")),  # 6: C
        ("A1", "E2", ("A2", "D3", "E3"),  ("A2", "E3", "A3", "D4", "C4", "A3")),  # 7: Asus4->Am
        # Section A' (bars 8-15): Fuller maritime stride
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "A4", "F4")),  # 8: Dm
        ("F2", "C3", ("F3", "A3", "C4"),  ("F3", "C4", "F4", "A4", "F4", "C4")),  # 9: F
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "C4", "E4", "G4", "E4")),  # 10: C
        ("G2", "D3", ("G3", "B3", "D4"),  ("G3", "B3", "D4", "G4", "D4", "B3")),  # 11: G
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "A4", "F4")),  # 12: Dm
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "E4", "G4", "E4", "C4")),  # 13: C
        ("A1", "E2", ("A2", "C3", "E3"),  ("A2", "E3", "A3", "C4", "E4", "C4")),  # 14: Am
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "D4", "A3")),  # 15: Dm
        # Section B (bars 16-23): Open-sea chorus swell & return
        ("F2", "C3", ("F3", "A3", "C4"),  ("F3", "C4", "F4", "A4", "C5", "A4")),  # 16: F
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "C4", "E4", "G4", "E4")),  # 17: C
        ("G2", "D3", ("G3", "B3", "D4"),  ("G3", "D4", "G4", "B4", "G4", "D4")),  # 18: G (Dorian lift!)
        ("D2", "A2", ("D3", "F3", "A3"),  ("D3", "A3", "D4", "F4", "A4", "F4")),  # 19: Dm
        ("F2", "C3", ("F3", "A3", "C4"),  ("F3", "C4", "F4", "A4", "F4", "C4")),  # 20: F
        ("C2", "G2", ("C3", "E3", "G3"),  ("C3", "G3", "C4", "E4", "G4", "E4")),  # 21: C
        ("G2", "D3", ("G3", "B3", "D4"),  ("G3", "B3", "D4", "F4", "E4", "D4")),  # 22: G -> C/G
        ("A1", "E2", ("A2", "C3", "E3"),  ("A2", "E3", "A3", "C4", "E4", "A3")),  # 23: Am turnaround
    ]

    cello_cache: dict[tuple[str, float, float], array] = {}
    concertina_cache: dict[tuple[tuple[str, ...], float, float], array] = {}
    harp_cache: dict[str, array] = {}
    drum_strong = synth_bodhran(accent=True, seed=11)
    drum_soft = synth_bodhran(accent=False, seed=29)

    def get_cello(nm: str, dur_steps: float, vel: float) -> array:
        key = (nm, round(dur_steps, 2), round(vel, 2))
        if key not in cello_cache:
            cello_cache[key] = synth_bowed_string(
                note_hz(nm), dur=dur_steps * eighth, velocity=vel,
                formants=cello_formants, vibrato_hz=4.8, vibrato_depth=0.005,
                attack_s=0.025, release_s=0.09, bright=0.92,
            )
        return cello_cache[key]

    def get_concertina(notes: tuple[str, ...], dur_steps: float, vel: float) -> array:
        key = (notes, round(dur_steps, 2), round(vel, 2))
        if key not in concertina_cache:
            concertina_cache[key] = synth_concertina_chord(
                tuple(note_hz(x) for x in notes), dur=dur_steps * eighth, velocity=vel,
                attack_s=0.032, release_s=0.10,
            )
        return concertina_cache[key]

    # Layer 1-4: Rhythmic Cello pulse + Concertina off-beat swells + Harbour Harp + Bodhran
    for bar, (b1, b4, ch, arp) in enumerate(chords):
        bar_step = bar * bar_steps
        # Rhythmic bowed cello sea-shanty bounce (step 0 strong, step 2 pickup, step 3 sway, step 5 pickup)
        add_stereo_wrap(left, right, int((bar_step + 0) * eighth * SR), get_cello(b1, 2.2, 0.88), gain=0.95, pan=-0.22)
        add_stereo_wrap(left, right, int((bar_step + 2) * eighth * SR), get_cello(b4, 0.9, 0.62), gain=0.72, pan=-0.16)
        add_stereo_wrap(left, right, int((bar_step + 3) * eighth * SR), get_cello(b4, 2.1, 0.82), gain=0.88, pan=-0.22)
        add_stereo_wrap(left, right, int((bar_step + 5) * eighth * SR), get_cello(b1, 0.85, 0.58), gain=0.68, pan=-0.18)

        # Warm concertina / accordion bellows pulse on the 6/8 off-beats (steps 1-2 and 4-5)
        add_stereo_wrap(left, right, int((bar_step + 1) * eighth * SR), get_concertina(ch, 1.85, 0.64), gain=0.82, pan=-0.34)
        add_stereo_wrap(left, right, int((bar_step + 4) * eighth * SR), get_concertina(ch, 1.85, 0.58), gain=0.78, pan=-0.28)
        # On chorus bars (16-23), add warm sustained bellows pad on downbeat
        if bar >= 16:
            add_stereo_wrap(left, right, int((bar_step + 0) * eighth * SR), get_concertina(ch, 5.4, 0.36), gain=0.58, pan=0.28)

        # Plucked harbour harp / mandolin shimmering 6/8 arpeggio
        for s_idx, nm in enumerate(arp):
            if nm not in harp_cache:
                harp_cache[nm] = synth_harp_pluck(note_hz(nm), dur=1.55, velocity=0.68, seed=len(harp_cache) + 7)
            vel_sc = 0.86 if s_idx in (0, 3) else 0.62
            pan = 0.14 + 0.06 * s_idx
            add_stereo_wrap(left, right, int((bar_step + s_idx) * eighth * SR), harp_cache[nm], gain=0.62 * vel_sc, pan=pan)

        # Soft wooden deck bodhran lilt: ONE (strong) - three (soft) - FOUR (medium) - six (soft)
        add_stereo_wrap(left, right, int((bar_step + 0) * eighth * SR), drum_strong, gain=0.72, pan=-0.05)
        add_stereo_wrap(left, right, int((bar_step + 2) * eighth * SR), drum_soft, gain=0.45, pan=0.10)
        add_stereo_wrap(left, right, int((bar_step + 3) * eighth * SR), drum_strong, gain=0.58, pan=-0.05)
        add_stereo_wrap(left, right, int((bar_step + 5) * eighth * SR), drum_soft, gain=0.48, pan=0.12)

    # Layer 5: Spirited Singing Coastal Fiddle / Violin Sea-Shanty Melody (in 8th-note step coordinates)
    # Catchy, memorable maritime phrasing in D Dorian (weaving bright Dorian B natural & Echo cadence!)
    melody = [
        # Section A (bars 0-7, steps 0..47): Spirited maritime hook
        (0,  "A4", 2.0, 0.84), (2,  "A4", 1.0, 0.78), (3,  "B4", 1.0, 0.84), (4,  "A4", 1.0, 0.82), (5,  "G4", 1.0, 0.78),
        (6,  "F4", 2.0, 0.82), (8,  "D4", 1.0, 0.76), (9,  "A4", 2.6, 0.84),
        (12, "G4", 2.0, 0.82), (14, "G4", 1.0, 0.78), (15, "A4", 1.0, 0.82), (16, "G4", 1.0, 0.80), (17, "F4", 1.0, 0.76),
        (18, "E4", 2.0, 0.80), (20, "C4", 1.0, 0.76), (21, "G4", 2.6, 0.82),
        (24, "A4", 2.0, 0.86), (26, "C5", 1.0, 0.86), (27, "D5", 2.0, 0.90), (29, "C5", 1.0, 0.84),
        (30, "B4", 2.0, 0.86), (32, "A4", 1.0, 0.82), (33, "G4", 2.6, 0.84),
        (36, "E4", 1.0, 0.78), (37, "G4", 1.0, 0.82), (38, "A4", 1.0, 0.84), (39, "G4", 2.0, 0.84), (41, "F4", 1.0, 0.80),
        (42, "E4", 3.0, 0.82), (45, "D4", 2.4, 0.78),

        # Section A' (bars 8-15, steps 48..95): Rising maritime answer with spirited ornaments
        (48, "A4", 1.0, 0.84), (49, "B4", 1.0, 0.82), (50, "A4", 1.0, 0.82), (51, "D5", 2.0, 0.90), (53, "C5", 1.0, 0.84),
        (54, "A4", 2.0, 0.86), (56, "F4", 1.0, 0.80), (57, "C5", 2.5, 0.88),
        (60, "G4", 1.0, 0.82), (61, "A4", 1.0, 0.82), (62, "G4", 1.0, 0.80), (63, "C5", 2.0, 0.88), (65, "B4", 1.0, 0.84),
        (66, "G4", 2.0, 0.84), (68, "B4", 1.0, 0.84), (69, "D5", 2.6, 0.90),
        (72, "F5", 2.0, 0.92), (74, "E5", 1.0, 0.88), (75, "D5", 2.0, 0.90), (77, "C5", 1.0, 0.84),
        (78, "C5", 2.0, 0.86), (80, "A4", 1.0, 0.82), (81, "G4", 2.6, 0.84),
        (84, "A4", 2.0, 0.86), (86, "G4", 1.0, 0.82), (87, "F4", 1.0, 0.82), (88, "E4", 1.0, 0.80), (89, "C4", 1.0, 0.78),
        (90, "D4", 4.8, 0.86),

        # Section B (bars 16-23, steps 96..143): Soaring open-sea shanty chorus!
        (96,  "C5", 2.0, 0.90), (98,  "A4", 1.0, 0.84), (99,  "F4", 2.0, 0.84), (101, "A4", 1.0, 0.84),
        (102, "G4", 2.0, 0.86), (104, "E4", 1.0, 0.82), (105, "C4", 2.5, 0.82),
        (108, "B4", 2.0, 0.88), (110, "A4", 1.0, 0.86), (111, "G4", 2.0, 0.86), (113, "B4", 1.0, 0.86),
        (114, "A4", 3.0, 0.88), (117, "D5", 2.6, 0.90),
        (120, "F5", 2.0, 0.92), (122, "E5", 1.0, 0.88), (123, "D5", 1.0, 0.90), (124, "C5", 1.0, 0.86), (125, "A4", 1.0, 0.84),
        (126, "G4", 2.0, 0.86), (128, "A4", 1.0, 0.84), (129, "C5", 2.6, 0.88),
        (132, "B4", 2.0, 0.88), (134, "A4", 1.0, 0.84), (135, "G4", 2.0, 0.84), (137, "F4", 1.0, 0.82),
        (138, "E4", 2.5, 0.82), (141, "G4", 1.5, 0.82), (143, "A4", 0.9, 0.80),
    ]

    prev_hz = None
    for step, nm, dur_steps, vel in melody:
        hz = note_hz(nm)
        porto = prev_hz if (prev_hz is not None and abs(hz - prev_hz) / hz < 0.24) else None
        tone = synth_bowed_string(
            hz, dur=dur_steps * eighth, velocity=vel,
            formants=fiddle_formants, vibrato_hz=5.5, vibrato_depth=0.010,
            attack_s=0.042, release_s=0.13, bright=1.12, portamento_from=porto,
        )
        add_stereo_wrap(left, right, int(step * eighth * SR), tone, gain=0.90, pan=0.16)
        prev_hz = hz

    # Warm counter-voice harmony fiddle on chorus (bars 16-22, a third/sixth below)
    harmony = [
        (96, "A4", 2.0, 0.56), (99, "C4", 2.0, 0.52),
        (102, "E4", 2.0, 0.54), (105, "G4", 2.4, 0.52),
        (108, "G4", 2.0, 0.56), (111, "D4", 2.0, 0.54),
        (114, "F4", 3.0, 0.56), (117, "A4", 2.4, 0.58),
        (120, "C5", 2.0, 0.60), (123, "A4", 2.5, 0.58),
        (126, "E4", 2.0, 0.56), (129, "G4", 2.4, 0.56),
        (132, "G4", 2.0, 0.56), (135, "D4", 2.5, 0.54),
        (138, "C4", 3.0, 0.52),
    ]
    for step, nm, dur_steps, vel in harmony:
        tone = synth_bowed_string(
            note_hz(nm), dur=dur_steps * eighth, velocity=vel,
            formants=fiddle_formants, vibrato_hz=5.1, vibrato_depth=0.008,
            attack_s=0.06, release_s=0.16, bright=0.92,
        )
        add_stereo_wrap(left, right, int(step * eighth * SR), tone, gain=0.68, pan=-0.18)

    left, right = apply_circular_reverb(left, right, wet=0.28, decay=0.72, damp_hz=4200.0)
    return write_stereo_loop(OUT_PATH, left, right, target_peak=0.76)


if __name__ == "__main__":
    m = compose_maritime_shanty()
    print(f"[EchoAudio] Wrote {OUT_PATH}")
    print(
        f"  duration={m['duration_s']:.3f}s | peak={m['peak_db']:.2f} dBFS | "
        f"rms={m['rms_db']:.2f} dBFS | seam_delta={m['seam_delta']:.6f}"
    )
