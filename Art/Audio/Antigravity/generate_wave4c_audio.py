#!/usr/bin/env python3
"""
Echo — Wave 4c Track 2 Audio Synthesizer (Pure Python Stdlib, 44.1 kHz 16-bit WAV)

Generates 7 bespoke audio assets with strict < -1.5 dBFS peak ceiling, smooth
click-free edge fades on mono SFX, and exact 0.00000 sample-continuous stereo
loop seam on Music_Title.wav:

  1. Assets/Echo/Audio/Music/Music_Title.wav   (36.00 s, stereo seamless loop)
     Original Echo Title Theme — intimate Hollow Knight / Dark Souls Firelink
     nocturne in D minor (3/4, 60 BPM, 12 bars): plucked harp arpeggios, warm
     hammer-felt piano voicing the 5-note Echo motif (A -> Bb -> A -> F -> D),
     soft breathing ethereal choir pad, and distant pear-blossom night wind.
  2. Assets/Echo/Audio/UI/MenuFocus.wav        (0.09 s, mono)
     Gentle muted crystal-wood tick with soft attack (zero fast-scroll fatigue).
  3. Assets/Echo/Audio/UI/MenuConfirm.wav      (0.42 s, mono)
     Warm resonant golden bell-glass chime with soft fifth overtone.
  4. Assets/Echo/Audio/UI/MenuBack.wav         (0.24 s, mono)
     Soft descending muted cello-wood / stone drop tone.
  5. Assets/Echo/Audio/Combat/FlaskDrink.wav   (0.68 s, mono)
     Tactile ceramic/glass uncork + liquid shimmer + rising warm jade bloom.
  6. Assets/Echo/Audio/Combat/FlaskRefill.wav  (0.55 s, mono)
     Cascading crystalline chime + golden light swell.
  7. Assets/Echo/Audio/Combat/HealthMote.wav   (0.32 s, mono)
     Bright emerald-gold dewdrop sparkle chime.

Zero third-party dependencies: uses only Python stdlib.
"""

from array import array
import math
import os
import random
import time
import wave

SR = 44100
TWO_PI = 2.0 * math.pi

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
MUSIC_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Music")
UI_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "UI")
COMBAT_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Combat")

MAX_PEAK_DB = -1.5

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


def soft_clip(x: float, drive: float = 1.0) -> float:
    v = x * drive
    if v > 3.0:
        return 1.0
    if v < -3.0:
        return -1.0
    return math.tanh(v)


class Biquad:
    """Direct Form II Transposed biquad filter."""

    __slots__ = ("b0", "b1", "b2", "a1", "a2", "z1", "z2")

    def __init__(self) -> None:
        self.b0 = 1.0
        self.b1 = 0.0
        self.b2 = 0.0
        self.a1 = 0.0
        self.a2 = 0.0
        self.z1 = 0.0
        self.z2 = 0.0

    def set_bandpass(self, freq: float, q: float) -> None:
        freq = max(30.0, min(freq, SR * 0.46))
        w0 = TWO_PI * freq / SR
        cos_w = math.cos(w0)
        alpha = math.sin(w0) / (2.0 * max(0.2, q))
        a0 = 1.0 + alpha
        self.b0 = alpha / a0
        self.b1 = 0.0
        self.b2 = -alpha / a0
        self.a1 = (-2.0 * cos_w) / a0
        self.a2 = (1.0 - alpha) / a0

    def set_lowpass(self, freq: float, q: float = 0.707) -> None:
        freq = max(30.0, min(freq, SR * 0.46))
        w0 = TWO_PI * freq / SR
        cos_w = math.cos(w0)
        alpha = math.sin(w0) / (2.0 * max(0.2, q))
        a0 = 1.0 + alpha
        self.b0 = ((1.0 - cos_w) * 0.5) / a0
        self.b1 = (1.0 - cos_w) / a0
        self.b2 = self.b0
        self.a1 = (-2.0 * cos_w) / a0
        self.a2 = (1.0 - alpha) / a0

    def set_highpass(self, freq: float, q: float = 0.707) -> None:
        freq = max(20.0, min(freq, SR * 0.46))
        w0 = TWO_PI * freq / SR
        cos_w = math.cos(w0)
        alpha = math.sin(w0) / (2.0 * max(0.2, q))
        a0 = 1.0 + alpha
        self.b0 = ((1.0 + cos_w) * 0.5) / a0
        self.b1 = -(1.0 + cos_w) / a0
        self.b2 = self.b0
        self.a1 = (-2.0 * cos_w) / a0
        self.a2 = (1.0 - alpha) / a0

    def process(self, x: float) -> float:
        y = self.b0 * x + self.z1
        self.z1 = self.b1 * x - self.a1 * y + self.z2
        self.z2 = self.b2 * x - self.a2 * y
        return y


def measure_mono_metrics(pcm: array) -> dict[str, float]:
    n = len(pcm)
    scale = 1.0 / 32768.0
    peak = 0.0
    sum_sq = 0.0
    hp_x = hp_y = 0.0
    hp_a = 0.985
    k_sq = 0.0
    for s in pcm:
        v = s * scale
        av = abs(v)
        if av > peak:
            peak = av
        sum_sq += v * v
        y = hp_a * (hp_y + v - hp_x)
        hp_x = v
        hp_y = y
        k_sq += y * y
    peak_db = 20.0 * math.log10(max(1e-9, peak))
    rms_db = 10.0 * math.log10(max(1e-12, sum_sq / n))
    lufs = -0.691 + 10.0 * math.log10(max(1e-12, k_sq / n))
    edge_delta = max(abs(pcm[0]) * scale, abs(pcm[-1]) * scale)
    edge_db = 20.0 * math.log10(max(1e-9, edge_delta))
    return {
        "duration": n / SR,
        "peak_db": peak_db,
        "rms_db": rms_db,
        "lufs": lufs,
        "edge_delta": edge_delta,
        "edge_db": edge_db,
    }


def measure_stereo_loop_metrics(pcm: array) -> dict[str, float]:
    frames = len(pcm) // 2
    scale = 1.0 / 32768.0
    peak = 0.0
    sum_sq_l = 0.0
    sum_sq_r = 0.0
    hp_xl = hp_yl = hp_xr = hp_yr = 0.0
    hp_a = 0.985
    k_sq = 0.0
    for i in range(0, len(pcm), 2):
        vl = pcm[i] * scale
        vr = pcm[i + 1] * scale
        m = abs(vl) if abs(vl) >= abs(vr) else abs(vr)
        if m > peak:
            peak = m
        sum_sq_l += vl * vl
        sum_sq_r += vr * vr
        yl = hp_a * (hp_yl + vl - hp_xl)
        hp_xl = vl
        hp_yl = yl
        yr = hp_a * (hp_yr + vr - hp_xr)
        hp_xr = vr
        hp_yr = yr
        k_sq += yl * yl + yr * yr
    peak_db = 20.0 * math.log10(max(1e-9, peak))
    rms_db = 10.0 * math.log10(max(1e-12, 0.5 * (sum_sq_l + sum_sq_r) / frames))
    lufs = -0.691 + 10.0 * math.log10(max(1e-12, k_sq / frames))
    seam_l = abs(pcm[0] - pcm[-2]) * scale
    seam_r = abs(pcm[1] - pcm[-1]) * scale
    seam_delta = max(seam_l, seam_r)
    seam_db = 20.0 * math.log10(max(1e-9, seam_delta))
    return {
        "duration": frames / SR,
        "peak_db": peak_db,
        "rms_db": rms_db,
        "lufs": lufs,
        "seam_delta": seam_delta,
        "seam_db": seam_db,
    }


def write_wav_mono(
    path: str,
    samples: array,
    target_peak: float = 0.78,
    hp_hz: float = 0.0,
    fade_in_ms: float = 2.0,
    fade_out_ms: float = 10.0,
) -> dict[str, float]:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(samples)
    if hp_hz > 0.0:
        hp = Biquad()
        hp.set_highpass(hp_hz, 0.707)
        for i in range(n):
            samples[i] = hp.process(samples[i])

    mean = sum(samples) / n
    peak = 0.0
    for i in range(n):
        v = samples[i] - mean
        samples[i] = v
        av = abs(v)
        if av > peak:
            peak = av
    gain = (target_peak / peak) if peak > 1e-9 else 1.0

    ceiling = 10.0 ** (MAX_PEAK_DB / 20.0) - 0.005  # strictly below -1.5 dBFS
    fade_in = min(max(1, int(fade_in_ms * 0.001 * SR)), n // 6)
    fade_out = min(max(1, int(fade_out_ms * 0.001 * SR)), n // 3)
    pcm = array("h", [0]) * n
    for i in range(n):
        v = samples[i] * gain
        if i < fade_in:
            v *= 0.5 - 0.5 * math.cos(math.pi * i / fade_in)
        elif i >= n - fade_out:
            v *= 0.5 - 0.5 * math.cos(math.pi * (n - 1 - i) / fade_out)
        if v > ceiling:
            v = ceiling
        elif v < -ceiling:
            v = -ceiling
        pcm[i] = int(round(v * 32767.0))

    # Guarantee exact zero endpoints
    pcm[0] = 0
    pcm[-1] = 0

    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return measure_mono_metrics(pcm)


def write_wav_stereo_loop(path: str, left: array, right: array, target_peak: float = 0.78) -> dict[str, float]:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(left)
    assert len(right) == n and n > 0

    mean_l = sum(left) / n
    mean_r = sum(right) / n
    peak = 0.0
    for i in range(n):
        lv = soft_clip(left[i] - mean_l, 1.0)
        rv = soft_clip(right[i] - mean_r, 1.0)
        left[i] = lv
        right[i] = rv
        m = abs(lv) if abs(lv) >= abs(rv) else abs(rv)
        if m > peak:
            peak = m
    gain = (target_peak / peak) if peak > 1e-9 else 1.0

    # Smoothly absorb any tiny residual seam offset over 20 ms for seamless looping
    seam = min(int(0.020 * SR), n // 16)
    dl = left[n - 1] - left[0]
    dr = right[n - 1] - right[0]
    for i in range(seam):
        fade = 0.5 + 0.5 * math.cos(math.pi * i / seam)
        left[i] += dl * fade
        right[i] += dr * fade

    ceiling = 10.0 ** (MAX_PEAK_DB / 20.0) - 0.005
    pcm = array("h", [0]) * (n * 2)
    for i in range(n):
        lv = left[i] * gain
        rv = right[i] * gain
        if lv > ceiling:
            lv = ceiling
        elif lv < -ceiling:
            lv = -ceiling
        if rv > ceiling:
            rv = ceiling
        elif rv < -ceiling:
            rv = -ceiling
        pcm[2 * i] = int(round(lv * 32767.0))
        pcm[2 * i + 1] = int(round(rv * 32767.0))

    # Match final frame to frame 0 exactly (0 or 1 LSB float-rounding tolerance)
    pcm[0] = pcm[-2]
    pcm[1] = pcm[-1]

    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return measure_stereo_loop_metrics(pcm)


def apply_circular_reverb(
    left: array,
    right: array,
    wet: float = 0.42,
    decay: float = 0.83,
    damp_hz: float = 3600.0,
    predelay_ms: float = 24.0,
) -> tuple[array, array]:
    """Two-pass Schroeder/Moorer stereo reverb so loop tails wrap seamlessly."""
    n = len(left)
    comb_delays_l = [int(SR * d) for d in (0.0297, 0.0371, 0.0411, 0.0437)]
    comb_delays_r = [int(SR * d) for d in (0.0313, 0.0389, 0.0431, 0.0467)]
    ap_delays = [int(SR * d) for d in (0.0051, 0.0017)]

    gl0, gl1, gl2, gl3 = [decay ** (d / (0.040 * SR)) for d in comb_delays_l]
    gr0, gr1, gr2, gr3 = [decay ** (d / (0.040 * SR)) for d in comb_delays_r]

    cb_l0, cb_l1, cb_l2, cb_l3 = [array("f", [0.0]) * d for d in comb_delays_l]
    cb_r0, cb_r1, cb_r2, cb_r3 = [array("f", [0.0]) * d for d in comb_delays_r]
    dl0, dl1, dl2, dl3 = comb_delays_l
    dr0, dr1, dr2, dr3 = comb_delays_r

    ab_l0, ab_l1 = [array("f", [0.0]) * d for d in ap_delays]
    ab_r0, ab_r1 = [array("f", [0.0]) * d for d in ap_delays]
    ad0, ad1 = ap_delays

    lp_a = math.exp(-TWO_PI * damp_hz / SR)
    lp_b = 1.0 - lp_a
    pd = max(1, int(predelay_ms * 0.001 * SR))
    dry = 1.0 - wet * 0.34
    ap_g = 0.55

    out_l = make_buf(n)
    out_r = make_buf(n)

    il0 = il1 = il2 = il3 = 0
    ir0 = ir1 = ir2 = ir3 = 0
    ll0 = ll1 = ll2 = ll3 = 0.0
    lr0 = lr1 = lr2 = lr3 = 0.0
    ial0 = ial1 = iar0 = iar1 = 0

    for pass_idx in range(2):
        record = pass_idx == 1
        for i in range(n):
            p_idx = (i - pd) if i >= pd else (i - pd + n)
            in_l = left[p_idx] * 0.84 + right[p_idx] * 0.16
            in_r = right[p_idx] * 0.84 + left[p_idx] * 0.16

            y0 = cb_l0[il0]; ll0 = lp_b * y0 + lp_a * ll0; cb_l0[il0] = in_l + ll0 * gl0; il0 += 1
            if il0 == dl0: il0 = 0
            y1 = cb_l1[il1]; ll1 = lp_b * y1 + lp_a * ll1; cb_l1[il1] = in_l + ll1 * gl1; il1 += 1
            if il1 == dl1: il1 = 0
            y2 = cb_l2[il2]; ll2 = lp_b * y2 + lp_a * ll2; cb_l2[il2] = in_l + ll2 * gl2; il2 += 1
            if il2 == dl2: il2 = 0
            y3 = cb_l3[il3]; ll3 = lp_b * y3 + lp_a * ll3; cb_l3[il3] = in_l + ll3 * gl3; il3 += 1
            if il3 == dl3: il3 = 0
            wl = (y0 + y1 + y2 + y3) * 0.25

            z0 = cb_r0[ir0]; lr0 = lp_b * z0 + lp_a * lr0; cb_r0[ir0] = in_r + lr0 * gr0; ir0 += 1
            if ir0 == dr0: ir0 = 0
            z1 = cb_r1[ir1]; lr1 = lp_b * z1 + lp_a * lr1; cb_r1[ir1] = in_r + lr1 * gr1; ir1 += 1
            if ir1 == dr1: ir1 = 0
            z2 = cb_r2[ir2]; lr2 = lp_b * z2 + lp_a * lr2; cb_r2[ir2] = in_r + lr2 * gr2; ir2 += 1
            if ir2 == dr2: ir2 = 0
            z3 = cb_r3[ir3]; lr3 = lp_b * z3 + lp_a * lr3; cb_r3[ir3] = in_r + lr3 * gr3; ir3 += 1
            if ir3 == dr3: ir3 = 0
            wr = (z0 + z1 + z2 + z3) * 0.25

            b0 = ab_l0[ial0]; ab_l0[ial0] = wl + b0 * ap_g; wl = b0 - wl * ap_g; ial0 += 1
            if ial0 == ad0: ial0 = 0
            b1 = ab_l1[ial1]; ab_l1[ial1] = wl + b1 * ap_g; wl = b1 - wl * ap_g; ial1 += 1
            if ial1 == ad1: ial1 = 0

            b0 = ab_r0[iar0]; ab_r0[iar0] = wr + b0 * ap_g; wr = b0 - wr * ap_g; iar0 += 1
            if iar0 == ad0: iar0 = 0
            b1 = ab_r1[iar1]; ab_r1[iar1] = wr + b1 * ap_g; wr = b1 - wr * ap_g; iar1 += 1
            if iar1 == ad1: iar1 = 0

            if record:
                out_l[i] = left[i] * dry + (wl * 0.85 + wr * 0.15) * wet
                out_r[i] = right[i] * dry + (wr * 0.85 + wl * 0.15) * wet

    return out_l, out_r


def add_stereo_wrap(
    left: array,
    right: array,
    start_sample: int,
    mono_note: array,
    gain: float = 1.0,
    pan: float = 0.0,
) -> None:
    n = len(left)
    angle = (pan + 1.0) * 0.25 * math.pi
    gl = gain * math.cos(angle)
    gr = gain * math.sin(angle)
    idx = start_sample % n
    for s in mono_note:
        left[idx] += s * gl
        right[idx] += s * gr
        idx += 1
        if idx == n:
            idx = 0


def add_mono(dest: array, start_sample: int, src: array, gain: float = 1.0) -> None:
    n = len(dest)
    end = min(n, start_sample + len(src))
    for i in range(max(0, start_sample), end):
        dest[i] += src[i - start_sample] * gain


# ---------------------------------------------------------------------------
# Instrument voices for Music_Title.wav
# ---------------------------------------------------------------------------

def synth_felt_piano_note(freq: float, dur: float, velocity: float = 0.78) -> array:
    """Close-miked warm upright hammer-felt piano."""
    total_dur = dur + min(3.8, 1.8 + 290.0 / max(75.0, freq))
    n = int(total_dur * SR)
    buf = make_buf(n)

    max_h = min(7, max(3, int(6800.0 / max(50.0, freq))))
    inharm = 0.00016 * (freq / 261.63)
    detune = 1.00062
    h_info = []
    for k in range(1, max_h + 1):
        fk = freq * k * math.sqrt(1.0 + inharm * k * k)
        if fk > SR * 0.42:
            break
        # Darker, warmer felt hammer partial weighting
        amp = (1.0 / (k ** 1.62)) * ((0.58 + 0.42 * velocity) ** (k * 0.4))
        dec = (0.44 + 0.0014 * freq) * (1.0 + 0.62 * (k - 1))
        h_info.append((TWO_PI * fk / SR, TWO_PI * fk * detune / SR, amp, dec))

    rel_start = int(dur * SR)
    rng = random.Random(int(freq * 137))
    felt_lp = 0.0
    norm = 0.42 * velocity
    w_lp = Biquad()
    w_lp.set_lowpass(min(3800.0, 1200.0 + freq * 3.8), 0.707)

    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 210.0)  # silky intimate felt onset (~8 ms)
        rel = math.exp(-(i - rel_start) / (0.62 * SR)) if i > rel_start else 1.0
        env = atk * rel

        s = 0.0
        for w1, w2, amp, dec in h_info:
            e = math.exp(-t * dec)
            s += (math.sin(w1 * i) + 0.54 * math.sin(w2 * i + 0.85)) * (amp * e)

        # Gentle wool-felt hammer thump in first 28 ms
        if t < 0.030:
            felt_lp = 0.88 * felt_lp + 0.12 * rng.uniform(-1.0, 1.0)
            s += felt_lp * math.exp(-t * 145.0) * 0.28

        buf[i] = w_lp.process(s * env * norm)
    return buf


def synth_harp_pluck(freq: float, dur: float = 3.2, velocity: float = 0.68) -> array:
    """Delicate intimate Celtic/nylon harp pluck with warm hollow wooden body."""
    n = int(dur * SR)
    buf = make_buf(n)
    max_h = min(8, max(3, int(7500.0 / max(60.0, freq))))
    h_info = []
    for k in range(1, max_h + 1):
        pluck_shape = abs(math.sin(k * math.pi * 0.27))
        amp = pluck_shape / (k ** 1.48)
        dec = (0.78 + 0.0017 * freq) * (1.0 + 0.72 * (k - 1))
        h_info.append((TWO_PI * freq * k / SR, amp, dec))

    rng = random.Random(int(freq * 97))
    lp = Biquad()
    lp.set_lowpass(min(4600.0, 1500.0 + freq * 4.5), 0.707)
    norm = 0.34 * velocity

    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 360.0)
        s = 0.0
        for w, amp, dec in h_info:
            s += math.sin(w * i) * amp * math.exp(-t * dec)
        if t < 0.015:
            s += rng.uniform(-1.0, 1.0) * math.exp(-t * 320.0) * 0.08
        buf[i] = lp.process(s * atk * norm)
    return buf


def synth_ethereal_choir(
    freqs: tuple[float, ...],
    dur: float,
    velocity: float = 0.50,
    vowel_start: tuple[float, float] = (320.0, 720.0),
    vowel_end: tuple[float, float] = (520.0, 1080.0),
) -> array:
    """Soft, breathing, velvety Hollow Knight / Firelink ethereal choir pad."""
    total_dur = dur + 2.4
    n = int(total_dur * SR)
    buf = make_buf(n)
    f1 = Biquad()
    f2 = Biquad()
    lp = Biquad()
    lp.set_lowpass(2100.0, 0.707)

    atk_n = int(1.6 * SR)
    rel_start = int(dur * SR)
    rel_n = n - rel_start
    norm = 0.25 * velocity / max(1.0, math.sqrt(len(freqs)))
    rng = random.Random(int(freqs[0] * 313))
    breath_lp = 0.0

    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)
        if i < atk_n:
            x = i / atk_n
            env = x * x * (3.0 - 2.0 * x)
        elif i >= rel_start:
            x = (i - rel_start) / max(1, rel_n)
            env = (1.0 - x) ** 1.65
        else:
            env = 0.86 + 0.14 * math.sin(math.pi * u)

        if (i & 63) == 0:
            morph = 0.5 - 0.5 * math.cos(TWO_PI * u)
            f1.set_bandpass(vowel_start[0] + (vowel_end[0] - vowel_start[0]) * morph, 3.8)
            f2.set_bandpass(vowel_start[1] + (vowel_end[1] - vowel_start[1]) * morph, 4.6)

        raw = 0.0
        for idx, fr in enumerate(freqs):
            vib = 1.0 + 0.0028 * math.sin(TWO_PI * (0.28 + idx * 0.09) * t + idx)
            w = TWO_PI * fr * vib * t
            raw += (
                math.sin(w)
                + 0.48 * math.sin(w * 2.0)
                + 0.28 * math.sin(w * 3.0)
                + 0.16 * math.sin(w * 4.0)
                + 0.09 * math.sin(w * 5.0)
            )
            w2 = w * 1.0032
            raw += 0.42 * (math.sin(w2) + 0.38 * math.sin(w2 * 2.0) + 0.18 * math.sin(w2 * 3.0))

        # Faint airy vocal breath halo
        breath_lp = 0.90 * breath_lp + 0.10 * rng.uniform(-1.0, 1.0)
        voiced = f1.process(raw) * 1.35 + f2.process(raw) * 0.82 + raw * 0.08 + breath_lp * 0.24
        buf[i] = lp.process(voiced) * env * norm
    return buf


def synth_blossom_bell(freq: float, dur: float = 4.6, velocity: float = 0.35) -> array:
    """Whisper-soft distant pear-blossom chime harmonic floating in the night air."""
    n = int(dur * SR)
    buf = make_buf(n)
    ratios = ((1.0, 1.0, 0.72), (2.002, 0.36, 1.15), (3.005, 0.14, 1.85), (4.16, 0.06, 2.7))
    norm = 0.26 * velocity
    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 140.0)
        s = 0.0
        for r, amp, dec in ratios:
            if freq * r < SR * 0.44:
                s += math.sin(TWO_PI * freq * r * t) * amp * math.exp(-t * dec)
        buf[i] = s * atk * norm
    return buf


# ---------------------------------------------------------------------------
# 1. Music_Title.wav — Original Echo Title Theme (36.00 s seamless stereo)
# ---------------------------------------------------------------------------

def compose_title_theme() -> tuple[str, dict[str, float]]:
    """
    3/4 nocturnal elegy in D minor at 60 BPM (12 bars x 3.0 s = 36.00 s exact).
    Carries the 5-note Echo motif (A -> Bb -> A -> F -> D) on warm hammer-felt
    piano, cradled by delicate plucked harp arpeggios, breathing ethereal choir
    pad, distant blossom chimes, and seamless pear-blossom night wind.
    """
    beat = 1.0  # 60 BPM
    bar_s = 3.0  # 3/4 waltz / nocturne
    total_s = 12 * bar_s  # 36.00 s exact
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    # Layer 1: Seamless distant pear-blossom night wind (two-pass circular filter)
    rng = random.Random(4242)
    wind_raw_l = make_buf(n)
    wind_raw_r = make_buf(n)
    pink_l = pink_r = 0.0
    for i in range(n):
        pink_l = 0.965 * pink_l + 0.035 * rng.uniform(-1.0, 1.0)
        pink_r = 0.965 * pink_r + 0.035 * rng.uniform(-1.0, 1.0)
        wind_raw_l[i] = pink_l
        wind_raw_r[i] = pink_r

    bp_wl = Biquad()
    bp_wr = Biquad()
    for pass_idx in range(2):
        record = pass_idx == 1
        for i in range(n):
            t = i / SR
            if (i & 63) == 0:
                sway_l = 320.0 + 190.0 * (0.5 - 0.5 * math.cos(TWO_PI * (2.0 / total_s) * t))
                sway_r = 350.0 + 210.0 * (0.5 - 0.5 * math.cos(TWO_PI * (3.0 / total_s) * t + 1.2))
                bp_wl.set_bandpass(sway_l, 2.2)
                bp_wr.set_bandpass(sway_r, 2.2)
            wl = bp_wl.process(wind_raw_l[i])
            wr = bp_wr.process(wind_raw_r[i])
            if record:
                gust_l = 0.62 + 0.38 * math.sin(TWO_PI * (2.0 / total_s) * t - 0.4)
                gust_r = 0.62 + 0.38 * math.sin(TWO_PI * (2.0 / total_s) * t + 0.8)
                left[i] += wl * 0.22 * gust_l
                right[i] += wr * 0.22 * gust_r

    # Gentle integer-cycle warm sub-breath anchoring D1/A1 silently beneath harp
    d1_hz = round(note_hz("D1") * total_s) / total_s
    a1_hz = round(note_hz("A1") * total_s) / total_s
    for i in range(n):
        t = i / SR
        swell = 0.68 + 0.32 * math.sin(TWO_PI * (1.0 / total_s) * t - math.pi * 0.5)
        sub = 0.58 * math.sin(TWO_PI * d1_hz * t) + 0.42 * math.sin(TWO_PI * a1_hz * t + 0.5)
        left[i] += sub * 0.095 * swell
        right[i] += sub * 0.095 * swell

    # Layer 2: Delicate plucked harp arpeggios (12 bars, 6 eighth-notes per bar)
    harp_bars = [
        ("D3", "A3", "E4", "F4", "A4", "E4"),    # 0: Dm9
        ("C3", "G3", "D4", "F4", "A4", "F4"),    # 1: Dm9/C
        ("Bb2", "F3", "D4", "F4", "A4", "D4"),   # 2: Bbmaj7
        ("A2", "E3", "D4", "E4", "C#4", "E4"),   # 3: Asus4 -> A
        ("D3", "A3", "F4", "A4", "E5", "A4"),    # 4: Dm9
        ("G2", "D3", "Bb3", "F4", "A4", "D4"),   # 5: Gm9
        ("Bb2", "F3", "D4", "A4", "D5", "A4"),   # 6: Bbmaj7
        ("C3", "G3", "D4", "E4", "G4", "D4"),    # 7: Cadd9
        ("F2", "C3", "A3", "E4", "A4", "C4"),    # 8: Fmaj7
        ("G2", "D3", "F3", "Bb3", "D4", "F4"),   # 9: Gm7
        ("A2", "F3", "A3", "D4", "F4", "A4"),    # 10: Dm/A
        ("A2", "E3", "G3", "D4", "C#4", "Bb3"),  # 11: A7sus4 -> A7(b9) into bar 0 Dm9
    ]
    harp_cache: dict[tuple[str, float], array] = {}
    rubato_rng = random.Random(1019)
    for bar, notes in enumerate(harp_bars):
        base_bt = bar * 3.0
        for step, nm in enumerate(notes):
            # Subtle expressive human harp roll timing
            jitter_s = rubato_rng.uniform(-0.014, 0.014) if step > 0 else 0.0
            vel = 0.62 if step == 0 else (0.52 if step in (2, 4) else 0.44)
            # Lift harp gently during mid section (bars 4-9)
            if 4 <= bar <= 9:
                vel *= 1.08
            key = (nm, round(vel, 2))
            if key not in harp_cache:
                harp_cache[key] = synth_harp_pluck(note_hz(nm), dur=3.2, velocity=vel)
            hz = note_hz(nm)
            pan = max(-0.55, min(0.55, -0.35 + 0.14 * step + 0.08 * math.log2(hz / 261.63)))
            t0 = int((base_bt + step * 0.5) * beat * SR + jitter_s * SR)
            add_stereo_wrap(left, right, t0, harp_cache[key], gain=0.80, pan=pan)

    # Layer 3: Warm hammer-felt piano — deep sparse bass notes + 5-note Echo motif (A -> Bb -> A -> F -> D)
    piano_cache: dict[tuple[str, float, float], array] = {}

    def get_piano(nm: str, dur_b: float, vel: float) -> array:
        key = (nm, round(dur_b, 2), round(vel, 2))
        if key not in piano_cache:
            piano_cache[key] = synth_felt_piano_note(note_hz(nm), dur_b * beat, velocity=vel)
        return piano_cache[key]

    piano_bass = [
        (0.0,  "D2",  2.8, 0.64),
        (3.0,  "C2",  2.8, 0.58),
        (6.0,  "Bb1", 2.8, 0.60),
        (9.0,  "A1",  2.8, 0.56),
        (12.0, "D2",  2.8, 0.68),
        (15.0, "G1",  2.8, 0.62),
        (18.0, "Bb1", 2.8, 0.64),
        (21.0, "C2",  2.8, 0.62),
        (24.0, "F2",  2.8, 0.66),
        (27.0, "G2",  2.8, 0.62),
        (30.0, "A1",  2.8, 0.60),
        (33.0, "A1",  2.8, 0.54),
    ]
    for bt, nm, dur_b, vel in piano_bass:
        hz = note_hz(nm)
        pan = max(-0.42, min(0.42, math.log2(hz / 261.63) * 0.16))
        add_stereo_wrap(left, right, int(bt * beat * SR), get_piano(nm, dur_b, vel), gain=0.84, pan=pan)

    # Melancholic Echo motif (A -> Bb -> A -> F -> D) sung lovingly in close-miked felt piano
    piano_melody = [
        # Statement 1 (bars 0-3): intimate hushed opening statement
        (1.0,  "A4",  1.9, 0.78),
        (3.0,  "Bb4", 1.4, 0.74),
        (4.5,  "A4",  1.4, 0.72),
        (6.0,  "F4",  2.4, 0.75),
        (9.0,  "D4",  2.0, 0.70),
        (11.0, "E4",  0.9, 0.56),
        # Statement 2 (bars 4-7): yearning Firelink lift + Dorian horizon
        (12.0, "A4",  1.4, 0.84),
        (13.5, "Bb4", 1.4, 0.80),
        (15.0, "A4",  1.4, 0.79),
        (16.5, "F4",  1.4, 0.78),
        (18.0, "D4",  1.8, 0.78),
        (20.0, "E4",  0.9, 0.68),
        (21.0, "G4",  1.9, 0.82),
        (23.0, "E4",  0.9, 0.66),
        # Statement 3 (bars 8-11): luminous pear-blossom apex dissolving home into Echo motif
        (24.0, "A5",  1.9, 0.76),
        (26.0, "G5",  0.9, 0.66),
        (27.0, "F5",  1.4, 0.72),
        (28.5, "D5",  1.4, 0.68),
        (30.0, "A4",  0.95, 0.74),
        (31.0, "Bb4", 0.95, 0.70),
        (32.0, "A4",  0.95, 0.68),
        (33.0, "F4",  1.35, 0.68),
        (34.5, "E4",  1.25, 0.58),
    ]
    for bt, nm, dur_b, vel in piano_melody:
        hz = note_hz(nm)
        pan = max(-0.38, min(0.38, math.log2(hz / 261.63) * 0.18))
        add_stereo_wrap(left, right, int(bt * beat * SR), get_piano(nm, dur_b, vel), gain=1.08, pan=pan)
        # Whisper-soft lower octave shadow on Statement 2's emotional peak (bar 4-6)
        if 12.0 <= bt <= 18.0 and nm in ("A4", "Bb4", "F4"):
            lo_nm = nm[:-1] + "3"
            add_stereo_wrap(left, right, int(bt * beat * SR), get_piano(lo_nm, dur_b, vel * 0.50), gain=0.52, pan=-0.18)

    # Layer 4: Soft breathing ethereal choir pad (blooming across bars 2-11)
    choir_phrases = [
        (0.0,  6.0, ("D3", "A3", "E4"),      (310.0, 690.0), (420.0, 910.0), 0.34, -0.10),
        (6.0,  6.0, ("Bb2", "F3", "D4"),     (350.0, 760.0), (470.0, 990.0), 0.42,  0.12),
        (12.0, 6.0, ("D3", "A3", "F4"),      (360.0, 790.0), (540.0, 1120.0), 0.52, -0.14),
        (18.0, 6.0, ("Bb2", "G3", "D4", "E4"), (380.0, 820.0), (520.0, 1080.0), 0.56, 0.14),
        (24.0, 6.0, ("F3", "C4", "A4"),      (390.0, 850.0), (490.0, 1020.0), 0.50, -0.12),
        (30.0, 6.0, ("A2", "E3", "D4"),      (340.0, 740.0), (310.0, 680.0), 0.38,  0.08),
    ]
    for bt, dur_b, notes, vs, ve, vel, pan in choir_phrases:
        pad = synth_ethereal_choir(tuple(note_hz(x) for x in notes), dur=dur_b * beat, velocity=vel, vowel_start=vs, vowel_end=ve)
        add_stereo_wrap(left, right, int(bt * beat * SR), pad, gain=0.80, pan=pan)

    # Layer 5: Whisper-soft distant pear-blossom harmonic bells drifting in stereo
    blossoms = [
        (2.0,  "E5", 0.28,  0.48),
        (8.0,  "A5", 0.26, -0.46),
        (14.5, "D6", 0.22,  0.50),
        (22.5, "G5", 0.25, -0.44),
        (25.5, "C6", 0.24,  0.46),
        (35.0, "A5", 0.20, -0.36),
    ]
    for bt, nm, vel, pan in blossoms:
        ch = synth_blossom_bell(note_hz(nm), dur=4.8, velocity=vel)
        t0 = int(bt * beat * SR)
        add_stereo_wrap(left, right, t0, ch, gain=0.56, pan=pan)
        add_stereo_wrap(left, right, t0 + int(0.75 * SR), ch, gain=0.22, pan=-pan * 0.85)

    left, right = apply_circular_reverb(left, right, wet=0.45, decay=0.84, damp_hz=3550.0, predelay_ms=26.0)
    out = os.path.join(MUSIC_DIR, "Music_Title.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, metrics


# ---------------------------------------------------------------------------
# 2. UI SFX — Hollow Knight / Hades polish
# ---------------------------------------------------------------------------

def synth_menu_focus() -> tuple[str, dict[str, float]]:
    """0.09 s crisp, gentle muted crystal-wood tick (zero fatigue on fast scrolling)."""
    dur = 0.09
    n = int(round(dur * SR))
    buf = make_buf(n)
    rng = random.Random(501)
    wood_bp = Biquad()
    wood_bp.set_bandpass(720.0, 2.4)
    lp = Biquad()
    lp.set_lowpass(4600.0, 0.707)

    phase = 0.0
    for i in range(n):
        t = i / SR
        # Smooth 2.2 ms onset so rapid repeats feel silky rather than clicky
        atk = 1.0 - math.exp(-t * 520.0)
        # Warm muted boxwood knock body (gentle pitch drop 540 -> 390 Hz)
        f_wood = 390.0 + 150.0 * math.exp(-t * 85.0)
        phase += TWO_PI * f_wood / SR
        wood = math.sin(phase) * math.exp(-t * 72.0) * 0.56
        # Delicate muffled crystal tap overtone
        crystal = (
            math.sin(TWO_PI * 1640.0 * t) * math.exp(-t * 86.0) * 0.28
            + math.sin(TWO_PI * 2760.0 * t) * math.exp(-t * 118.0) * 0.14
        )
        # Soft fingertip/parchment brush transient
        brush = wood_bp.process(rng.uniform(-1.0, 1.0)) * math.exp(-t * 135.0) * 0.32
        buf[i] = lp.process((wood + crystal + brush) * atk)

    out = os.path.join(UI_DIR, "MenuFocus.wav")
    return out, write_wav_mono(out, buf, target_peak=0.62, hp_hz=90.0, fade_in_ms=2.2, fade_out_ms=14.0)


def synth_menu_confirm() -> tuple[str, dict[str, float]]:
    """0.42 s warm resonant golden bell-glass chime with soft fifth overtone."""
    dur = 0.42
    n = int(round(dur * SR))
    buf = make_buf(n)
    rng = random.Random(502)
    strike_bp = Biquad()
    strike_bp.set_bandpass(2550.0, 2.8)
    lp = Biquad()
    lp.set_lowpass(6200.0, 0.707)

    f_root = note_hz("D5")
    f_body = note_hz("D4")
    f_fifth = note_hz("A5")
    f_oct = note_hz("D6")
    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 480.0)
        # Warm golden core bell (paired micro-detuned beating for resonant shimmer)
        core = (
            (math.sin(TWO_PI * f_root * t) + 0.55 * math.sin(TWO_PI * (f_root + 1.1) * t + 0.4))
            * math.exp(-t * 6.8) * 0.42
        )
        # Soft supporting octave-lower warmth
        body = math.sin(TWO_PI * f_body * t) * math.exp(-t * 7.8) * 0.24
        # Soft luminous fifth blossom arriving 12 ms after strike
        fifth = 0.0
        if t >= 0.012:
            tf = t - 0.012
            fa = 1.0 - math.exp(-tf * 360.0)
            fifth = (
                math.sin(TWO_PI * f_fifth * tf) * 0.26 * math.exp(-tf * 8.2)
                + math.sin(TWO_PI * f_oct * tf) * 0.14 * math.exp(-tf * 11.5)
            ) * fa
        # Subtle glass chime shimmer partial
        shimmer = math.sin(TWO_PI * (f_root * 2.756) * t) * math.exp(-t * 16.5) * 0.08
        strike = strike_bp.process(rng.uniform(-1.0, 1.0)) * math.exp(-t * 160.0) * 0.28
        buf[i] = lp.process((core + body + fifth + shimmer + strike) * atk)

    out = os.path.join(UI_DIR, "MenuConfirm.wav")
    return out, write_wav_mono(out, buf, target_peak=0.78, hp_hz=85.0, fade_in_ms=2.0, fade_out_ms=28.0)


def synth_menu_back() -> tuple[str, dict[str, float]]:
    """0.24 s soft descending muted cello-wood / stone drop tone."""
    dur = 0.24
    n = int(round(dur * SR))
    buf = make_buf(n)
    rng = random.Random(503)
    f1 = Biquad()
    f1.set_bandpass(215.0, 2.2)
    f2 = Biquad()
    f2.set_bandpass(470.0, 2.4)
    stone_bp = Biquad()
    stone_bp.set_bandpass(860.0, 1.8)
    lp = Biquad()
    lp.set_lowpass(2400.0, 0.707)

    phase = 0.0
    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)
        atk = 1.0 - math.exp(-t * 320.0)
        # Soft descending fifth glide A3 -> D3
        f_cur = 146.83 + (220.0 - 146.83) * math.exp(-t * 11.5)
        phase += TWO_PI * f_cur / SR
        raw = math.sin(phase) + 0.45 * math.sin(phase * 2.0) + 0.22 * math.sin(phase * 3.0)
        cello = (f1.process(raw) * 0.95 + f2.process(raw) * 0.65 + raw * 0.32) * math.exp(-t * 11.0)
        # Muted slate/wood settle tap
        knock = math.sin(TWO_PI * (190.0 + 130.0 * math.exp(-t * 60.0)) * t) * math.exp(-t * 36.0) * 0.28
        brush = stone_bp.process(rng.uniform(-1.0, 1.0)) * math.exp(-t * 58.0) * 0.24
        # Gentle settle release
        tail = 1.0 - (u ** 4)
        buf[i] = lp.process((cello * 0.68 + knock + brush) * atk * tail)

    out = os.path.join(UI_DIR, "MenuBack.wav")
    return out, write_wav_mono(out, buf, target_peak=0.74, hp_hz=60.0, fade_in_ms=2.5, fade_out_ms=22.0)


# ---------------------------------------------------------------------------
# 3. Echo Flask & Healing SFX
# ---------------------------------------------------------------------------

def synth_flask_drink() -> tuple[str, dict[str, float]]:
    """0.68 s tactile ceramic/glass uncork + liquid shimmer + rising warm jade bloom."""
    dur = 0.68
    n = int(round(dur * SR))
    buf = make_buf(n)
    rng = random.Random(601)

    cork_bp = Biquad()
    cork_bp.set_bandpass(2150.0, 2.5)
    liq_bp = Biquad()
    liq_bp.set_bandpass(1350.0, 2.0)
    lp = Biquad()
    lp.set_lowpass(6800.0, 0.707)

    # Ceramic uncork pop (0.00-0.08 s): upward hollow cavity pop + cork rub
    pop_phase = 0.0
    for i in range(int(0.11 * SR)):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)
        # Brief subtle cork slide before pop release at 0.028 s
        rub = cork_bp.process(noise) * math.exp(-((t - 0.016) / 0.011) ** 2) * 0.42
        if t >= 0.024:
            tp = t - 0.024
            f_pop = 410.0 + 580.0 * (1.0 - math.exp(-tp * 52.0))
            pop_phase += TWO_PI * f_pop / SR
            pop = math.sin(pop_phase) * (1.0 - math.exp(-tp * 750.0)) * math.exp(-tp * 48.0) * 0.56
            glass_ping = math.sin(TWO_PI * 1980.0 * tp) * math.exp(-tp * 42.0) * 0.16
        else:
            pop = glass_ping = 0.0
        buf[i] += rub + pop + glass_ping

    # Liquid shimmer & soft resonant glug bubbles (0.08-0.36 s)
    bubbles = [
        (0.085, 390.0, 760.0, 0.042, 0.30),
        (0.135, 510.0, 940.0, 0.046, 0.28),
        (0.195, 450.0, 880.0, 0.050, 0.26),
        (0.255, 620.0, 1140.0, 0.045, 0.22),
        (0.310, 740.0, 1320.0, 0.040, 0.16),
    ]
    for onset, f0, f1, b_dur, amp in bubbles:
        start = int(onset * SR)
        m = int(b_dur * SR)
        ph = 0.0
        for k in range(m):
            if start + k >= n:
                break
            u = k / max(1, m - 1)
            f = f0 + (f1 - f0) * (u ** 0.72)
            ph += TWO_PI * f / SR
            env = math.sin(math.pi * u) ** 1.35
            buf[start + k] += math.sin(ph) * env * amp

    # Soft liquid pour whisper
    for i in range(int(0.07 * SR), int(0.40 * SR)):
        t = i / SR
        u = (t - 0.07) / 0.33
        env = math.sin(math.pi * u) ** 1.2
        if (i & 31) == 0:
            liq_bp.set_bandpass(950.0 + 1600.0 * u, 2.2)
        buf[i] += liq_bp.process(rng.uniform(-1.0, 1.0)) * env * 0.28

    # Rising warm jade harmonic bloom (0.18-0.68 s): D4 -> F#4 -> A4 -> E5 -> A5
    bloom_notes = [
        (0.18, "D4",  0.48, 0.30),
        (0.22, "F#4", 0.44, 0.24),
        (0.26, "A4",  0.40, 0.26),
        (0.32, "E5",  0.36, 0.20),
        (0.38, "A5",  0.30, 0.16),
    ]
    for onset, nm, b_dur, amp in bloom_notes:
        hz = note_hz(nm)
        start = int(onset * SR)
        m = int(b_dur * SR)
        for k in range(m):
            if start + k >= n:
                break
            tk = k / SR
            u = k / max(1, m - 1)
            env = math.sin(min(1.0, u / 0.38) * math.pi * 0.5) * ((1.0 - u) ** 1.45)
            tone = (
                math.sin(TWO_PI * hz * tk)
                + 0.36 * math.sin(TWO_PI * hz * 1.003 * tk + 0.5)
                + 0.18 * math.sin(TWO_PI * hz * 2.0 * tk)
            )
            buf[start + k] += tone * env * amp

    for i in range(n):
        buf[i] = soft_clip(lp.process(buf[i]), 1.08)

    out = os.path.join(COMBAT_DIR, "FlaskDrink.wav")
    return out, write_wav_mono(out, buf, target_peak=0.80, hp_hz=80.0, fade_in_ms=2.0, fade_out_ms=34.0)


def synth_flask_refill() -> tuple[str, dict[str, float]]:
    """0.55 s cascading crystalline chime + golden light swell."""
    dur = 0.55
    n = int(round(dur * SR))
    buf = make_buf(n)
    lp = Biquad()
    lp.set_lowpass(7400.0, 0.707)

    # Golden light swell pad (D4 + A4 + E5) opening smoothly
    pad_notes = (("D4", 0.28), ("A4", 0.24), ("F#4", 0.18), ("E5", 0.16))
    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)
        env = math.sin(min(1.0, u / 0.42) * math.pi * 0.5) * ((1.0 - u) ** 1.4)
        # Warm harmonic shimmer opening upward
        harm_open = 0.10 + 0.22 * math.sin(math.pi * min(1.0, u * 1.2))
        s = 0.0
        for nm, amp in pad_notes:
            hz = note_hz(nm)
            s += (math.sin(TWO_PI * hz * t) + harm_open * math.sin(TWO_PI * hz * 2.0 * t)) * amp
        buf[i] += s * env * 0.65

    # Ascending crystalline cascade (D5 -> F#5 -> A5 -> C#6 -> D6 -> E6)
    cascade = [
        (0.000, "D5",  0.34, 9.5),
        (0.044, "F#5", 0.31, 10.0),
        (0.088, "A5",  0.30, 10.5),
        (0.132, "C#6", 0.27, 11.2),
        (0.178, "D6",  0.29, 9.8),
        (0.228, "E6",  0.22, 11.8),
    ]
    for onset, nm, amp, dec in cascade:
        hz = note_hz(nm)
        start = int(onset * SR)
        for k in range(n - start):
            tk = k / SR
            atk = 1.0 - math.exp(-tk * 520.0)
            e = atk * math.exp(-tk * dec)
            chime = (
                math.sin(TWO_PI * hz * tk)
                + 0.32 * math.sin(TWO_PI * hz * 2.002 * tk)
                + 0.12 * math.sin(TWO_PI * hz * 3.01 * tk)
            )
            buf[start + k] += chime * e * amp

    for i in range(n):
        buf[i] = soft_clip(lp.process(buf[i]), 1.08)

    out = os.path.join(COMBAT_DIR, "FlaskRefill.wav")
    return out, write_wav_mono(out, buf, target_peak=0.80, hp_hz=90.0, fade_in_ms=2.0, fade_out_ms=30.0)


def synth_health_mote() -> tuple[str, dict[str, float]]:
    """0.32 s bright emerald-gold dewdrop sparkle chime."""
    dur = 0.32
    n = int(round(dur * SR))
    buf = make_buf(n)
    lp = Biquad()
    lp.set_lowpass(7800.0, 0.707)

    # Buoyant water-dewdrop plink (0.00-0.09 s): crisp upward A5 -> E6 glide
    ph = 0.0
    for i in range(int(0.11 * SR)):
        t = i / SR
        u = t / 0.11
        f = 880.0 + (1318.5 - 880.0) * (1.0 - math.exp(-t * 48.0))
        ph += TWO_PI * f / SR
        env = (1.0 - math.exp(-t * 600.0)) * math.exp(-t * 28.0) * (1.0 - u * 0.3)
        buf[i] += math.sin(ph) * env * 0.42

    # Bright emerald-gold dual sparkle chimes
    sparkles = [
        (0.015, "A5",  0.34, 12.0),
        (0.055, "C#6", 0.28, 13.5),
        (0.095, "E6",  0.30, 14.5),
    ]
    for onset, nm, amp, dec in sparkles:
        hz = note_hz(nm)
        start = int(onset * SR)
        for k in range(n - start):
            tk = k / SR
            atk = 1.0 - math.exp(-tk * 580.0)
            twinkle = 0.88 + 0.12 * math.sin(TWO_PI * 22.0 * tk)
            tone = (
                math.sin(TWO_PI * hz * tk)
                + 0.30 * math.sin(TWO_PI * hz * 2.0 * tk)
                + 0.10 * math.sin(TWO_PI * hz * 3.004 * tk)
            )
            buf[start + k] += tone * atk * math.exp(-tk * dec) * twinkle * amp

    for i in range(n):
        buf[i] = soft_clip(lp.process(buf[i]), 1.05)

    out = os.path.join(COMBAT_DIR, "HealthMote.wav")
    return out, write_wav_mono(out, buf, target_peak=0.76, hp_hz=140.0, fade_in_ms=1.8, fade_out_ms=24.0)


def main() -> None:
    t0 = time.perf_counter()
    print("[generate_wave4c_audio] Synthesizing 7 Wave 4c Track 2 WAVs (44.1 kHz, 16-bit)...")

    title_path, title_m = compose_title_theme()
    assert title_m["peak_db"] < MAX_PEAK_DB, f"Music_Title peak {title_m['peak_db']:.2f} >= {MAX_PEAK_DB}"
    assert title_m["seam_delta"] == 0.0, f"Music_Title seam_delta {title_m['seam_delta']:.6f} != 0.0"
    print(
        f"  [ok] {os.path.basename(title_path):16s} ({title_m['duration']:5.2f}s stereo)  "
        f"peak={title_m['peak_db']:6.2f} dBFS  rms={title_m['rms_db']:6.2f} dBFS  "
        f"lufs={title_m['lufs']:6.2f}  seam_delta={title_m['seam_delta']:.5f}"
    )

    mono_jobs = [
        synth_menu_focus,
        synth_menu_confirm,
        synth_menu_back,
        synth_flask_drink,
        synth_flask_refill,
        synth_health_mote,
    ]
    for fn in mono_jobs:
        path, m = fn()
        name = os.path.basename(path)
        assert m["peak_db"] < MAX_PEAK_DB, f"{name} peak {m['peak_db']:.2f} >= {MAX_PEAK_DB}"
        assert m["edge_delta"] == 0.0, f"{name} edge_delta {m['edge_delta']:.6f} != 0.0"
        print(
            f"  [ok] {name:16s} ({m['duration']:5.2f}s mono)    "
            f"peak={m['peak_db']:6.2f} dBFS  rms={m['rms_db']:6.2f} dBFS  "
            f"lufs={m['lufs']:6.2f}  edge_delta={m['edge_delta']:.5f}"
        )

    print(f"[generate_wave4c_audio] All 7 WAVs verified (< {MAX_PEAK_DB:.1f} dBFS, zero seams/edges). Done in {time.perf_counter() - t0:.2f}s.")


if __name__ == "__main__":
    main()
