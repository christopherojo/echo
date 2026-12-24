#!/usr/bin/env python3
"""
Echo — Supreme Audio & Music Synthesizer (Pure Python Stdlib, 44.1 kHz 16-bit WAV)

Generates:
  1. Upgraded metallic combat SFX (crisp steel-blade air shear + shimmering metallic
     blade-ring harmonics + weighty sub-thumps + luminous Sekiro-style parry clang)
     replacing dull swooshes in Assets/Echo/Audio/Combat/ and Assets/Echo/Audio/Saltcoast/.
  2. Seven original, musically structured, seamlessly looping stereo biome & boss music
     tracks (24–32 s each, zero-click circular reverb wrap) in Assets/Echo/Audio/Music/:
       - Music_Awakening.wav  (D minor / Dorian — Apocalyptic Abyss)
       - Music_Snow.wav       (F# minor — Highmarch & Buried Pass Somber Piano)
       - Music_Fire.wav       (D Phrygian — Ashforge Energetic Cello)
       - Music_Grass.wav      (G Dorian — Greenwood Lyrical Violin & Harp)
       - Music_Coast.wav      (E Dorian — War Front / Saltcoast Strings & French Horn)
       - Music_Dusk.wav       (C minor — Fenlight Nocturnal Lantern Celesta)
       - Music_Boss.wav       (C harmonic minor — Orchestral Boss Fight)

Zero third-party dependencies: uses only Python stdlib (math, wave, struct, random,
array, os, concurrent.futures).
"""

from array import array
from concurrent.futures import ProcessPoolExecutor
import math
import os
import random
import struct
import time
import wave

SR = 44100
TWO_PI = 2.0 * math.pi

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
COMBAT_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Combat")
SALTCOAST_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Saltcoast")
MUSIC_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Music")


# ---------------------------------------------------------------------------
# Musical pitch helpers
# ---------------------------------------------------------------------------

_NOTE_SEMITONES = {
    "Cb": -1, "C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3,
    "Fb": 4, "E": 4, "E#": 5, "F": 5, "F#": 6, "Gb": 6, "G": 7,
    "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11, "B#": 12,
}


def midi_to_hz(midi: float) -> float:
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def note_hz(name: str) -> float:
    """Parse note name like 'F#4', 'Bb2', 'D1' into frequency in Hz."""
    if len(name) >= 3 and name[1] in ("#", "b"):
        pitch, octave = name[:2], int(name[2:])
    else:
        pitch, octave = name[0], int(name[1:])
    midi = 12 * (octave + 1) + _NOTE_SEMITONES[pitch]
    return midi_to_hz(midi)


# ---------------------------------------------------------------------------
# Core DSP primitives (fast pure-Python on array('f'))
# ---------------------------------------------------------------------------

def make_buf(n: int) -> array:
    return array("f", [0.0]) * n


def soft_clip(x: float, drive: float = 1.0) -> float:
    v = x * drive
    if v > 3.0:
        return 1.0
    if v < -3.0:
        return -1.0
    return math.tanh(v)


def measure_mono_metrics(pcm: array) -> dict[str, float]:
    n = len(pcm)
    if n == 0:
        return {"peak_db": -120.0, "rms_db": -120.0, "lufs": -120.0, "edge_db": -120.0}
    scale = 1.0 / 32768.0
    peak = 0.0
    sum_sq = 0.0
    # Simple K-weighting shelf/highpass approximation (pre-filter ~100 Hz HP + mild presence)
    hp_prev_x = 0.0
    hp_prev_y = 0.0
    hp_a = 0.985
    k_sq = 0.0
    for s in pcm:
        v = s * scale
        av = abs(v)
        if av > peak:
            peak = av
        sum_sq += v * v
        y = hp_a * (hp_prev_y + v - hp_prev_x)
        hp_prev_x = v
        hp_prev_y = y
        k_sq += y * y
    peak_db = 20.0 * math.log10(max(1e-9, peak))
    rms_db = 10.0 * math.log10(max(1e-12, sum_sq / n))
    lufs = -0.691 + 10.0 * math.log10(max(1e-12, k_sq / n))
    edge = max(abs(pcm[0]) * scale, abs(pcm[-1]) * scale)
    edge_db = 20.0 * math.log10(max(1e-9, edge))
    return {"peak_db": peak_db, "rms_db": rms_db, "lufs": lufs, "edge_db": edge_db}


def measure_stereo_loop_metrics(pcm: array) -> dict[str, float]:
    frames = len(pcm) // 2
    if frames == 0:
        return {"peak_db": -120.0, "rms_db": -120.0, "lufs": -120.0, "seam_delta": 0.0, "seam_db": -120.0}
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
        yl = hp_a * (hp_yl + vl - hp_xl); hp_xl = vl; hp_yl = yl
        yr = hp_a * (hp_yr + vr - hp_xr); hp_xr = vr; hp_yr = yr
        k_sq += (yl * yl + yr * yr)
    peak_db = 20.0 * math.log10(max(1e-9, peak))
    rms_db = 10.0 * math.log10(max(1e-12, 0.5 * (sum_sq_l + sum_sq_r) / frames))
    # Stereo ITU-R BS.1770 sums both channel powers (L + R)
    lufs = -0.691 + 10.0 * math.log10(max(1e-12, k_sq / frames))
    seam_l = abs(pcm[0] - pcm[-2]) * scale
    seam_r = abs(pcm[1] - pcm[-1]) * scale
    seam_delta = max(seam_l, seam_r)
    seam_db = 20.0 * math.log10(max(1e-9, seam_delta))
    return {"peak_db": peak_db, "rms_db": rms_db, "lufs": lufs, "seam_delta": seam_delta, "seam_db": seam_db}


def write_wav_mono(path: str, samples: array, target_peak: float = 0.85, hp_hz: float = 0.0) -> dict[str, float]:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(samples)
    if n == 0:
        return {}
    # Optional sub-mud cleanup high-pass so two co-op players fighting stay crystal clear
    if hp_hz > 0.0:
        hp = Biquad()
        hp.set_highpass(hp_hz, 0.707)
        for i in range(n):
            samples[i] = hp.process(samples[i])
    # Remove DC offset
    mean = sum(samples) / n
    peak = 0.0
    for i in range(n):
        v = samples[i] - mean
        samples[i] = v
        av = abs(v)
        if av > peak:
            peak = av
    gain = (target_peak / peak) if peak > 1e-9 else 1.0

    # Smooth cosine edge fades (1.5 ms in, 8 ms out) -> guaranteed zero clicks
    fade_in = min(int(0.0015 * SR), n // 8)
    fade_out = min(int(0.008 * SR), n // 4)
    pcm = array("h", [0]) * n
    for i in range(n):
        v = samples[i] * gain
        if i < fade_in:
            v *= 0.5 - 0.5 * math.cos(math.pi * i / fade_in)
        elif i >= n - fade_out:
            v *= 0.5 - 0.5 * math.cos(math.pi * (n - 1 - i) / fade_out)
        if v > 0.89:
            v = 0.89
        elif v < -0.89:
            v = -0.89
        pcm[i] = int(round(v * 32767.0))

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

    # Remove DC and soft-saturate for lush analog headroom
    mean_l = sum(left) / n
    mean_r = sum(right) / n
    peak = 0.0
    for i in range(n):
        lv = soft_clip(left[i] - mean_l, 1.0)
        rv = soft_clip(right[i] - mean_r, 1.0)
        left[i] = lv
        right[i] = rv
        m = max(abs(lv), abs(rv))
        if m > peak:
            peak = m
    gain = (target_peak / peak) if peak > 1e-9 else 1.0

    # Smoothly absorb any tiny residual seam offset over 15 ms so [n-1 -> 0] is sample-continuous
    seam = min(int(0.015 * SR), n // 16)
    dl = left[n - 1] - left[0]
    dr = right[n - 1] - right[0]
    for i in range(seam):
        fade = 0.5 + 0.5 * math.cos(math.pi * i / seam)  # 1.0 at i=0, 0.0 at i=seam
        left[i] += dl * fade
        right[i] += dr * fade

    pcm = array("h", [0]) * (n * 2)
    for i in range(n):
        lv = left[i] * gain
        rv = right[i] * gain
        if lv > 0.89:
            lv = 0.89
        elif lv < -0.89:
            lv = -0.89
        if rv > 0.89:
            rv = 0.89
        elif rv < -0.89:
            rv = -0.89
        pcm[2 * i] = int(round(lv * 32767.0))
        pcm[2 * i + 1] = int(round(rv * 32767.0))

    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return measure_stereo_loop_metrics(pcm)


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

    def reset(self) -> None:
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


def apply_circular_reverb(
    left: array,
    right: array,
    wet: float = 0.34,
    decay: float = 0.78,
    damp_hz: float = 4200.0,
    predelay_ms: float = 18.0,
) -> tuple[array, array]:
    """
    Lush stereo Schroeder/Moorer reverb processed over 2 full loop cycles so the
    second cycle [n : 2n] carries seamless wrap-around reverb tails with ZERO seam!
    """
    n = len(left)
    comb_delays_l = [int(SR * d) for d in (0.0297, 0.0371, 0.0411, 0.0437)]
    comb_delays_r = [int(SR * d) for d in (0.0313, 0.0389, 0.0431, 0.0467)]
    ap_delays = [int(SR * d) for d in (0.0051, 0.0017)]

    # Feedback gains scaled per delay length for uniform RT60
    g_l = [decay ** (d / (0.040 * SR)) for d in comb_delays_l]
    g_r = [decay ** (d / (0.040 * SR)) for d in comb_delays_r]

    c_buf_l = [array("f", [0.0]) * d for d in comb_delays_l]
    c_buf_r = [array("f", [0.0]) * d for d in comb_delays_r]
    c_lp_l = [0.0] * 4
    c_lp_r = [0.0] * 4
    c_idx_l = [0] * 4
    c_idx_r = [0] * 4

    ap_buf_l = [array("f", [0.0]) * d for d in ap_delays]
    ap_buf_r = [array("f", [0.0]) * d for d in ap_delays]
    ap_idx_l = [0] * 2
    ap_idx_r = [0] * 2

    # One-pole lowpass damping coefficient inside comb feedback
    lp_a = math.exp(-TWO_PI * damp_hz / SR)
    lp_b = 1.0 - lp_a

    pd = max(1, int(predelay_ms * 0.001 * SR))
    out_l = make_buf(n)
    out_r = make_buf(n)

    dry = 1.0 - wet * 0.35
    ap_g = 0.55

    # Local bindings for inner-loop speed
    cb_l0, cb_l1, cb_l2, cb_l3 = c_buf_l
    cb_r0, cb_r1, cb_r2, cb_r3 = c_buf_r
    dl0, dl1, dl2, dl3 = comb_delays_l
    dr0, dr1, dr2, dr3 = comb_delays_r
    gl0, gl1, gl2, gl3 = g_l
    gr0, gr1, gr2, gr3 = g_r
    ab_l0, ab_l1 = ap_buf_l
    ab_r0, ab_r1 = ap_buf_r
    ad0, ad1 = ap_delays

    il0 = il1 = il2 = il3 = 0
    ir0 = ir1 = ir2 = ir3 = 0
    ll0 = ll1 = ll2 = ll3 = 0.0
    lr0 = lr1 = lr2 = lr3 = 0.0
    ial0 = ial1 = iar0 = iar1 = 0

    for pass_idx in range(2):
        record = pass_idx == 1
        for i in range(n):
            p_idx = (i - pd) % n
            in_l = left[p_idx] * 0.85 + right[p_idx] * 0.15
            in_r = right[p_idx] * 0.85 + left[p_idx] * 0.15

            # 4 parallel damped comb filters L
            y0 = cb_l0[il0]; ll0 = lp_b * y0 + lp_a * ll0; cb_l0[il0] = in_l + ll0 * gl0; il0 = (il0 + 1) if il0 + 1 < dl0 else 0
            y1 = cb_l1[il1]; ll1 = lp_b * y1 + lp_a * ll1; cb_l1[il1] = in_l + ll1 * gl1; il1 = (il1 + 1) if il1 + 1 < dl1 else 0
            y2 = cb_l2[il2]; ll2 = lp_b * y2 + lp_a * ll2; cb_l2[il2] = in_l + ll2 * gl2; il2 = (il2 + 1) if il2 + 1 < dl2 else 0
            y3 = cb_l3[il3]; ll3 = lp_b * y3 + lp_a * ll3; cb_l3[il3] = in_l + ll3 * gl3; il3 = (il3 + 1) if il3 + 1 < dl3 else 0
            wl = (y0 + y1 + y2 + y3) * 0.25

            # 4 parallel damped comb filters R
            z0 = cb_r0[ir0]; lr0 = lp_b * z0 + lp_a * lr0; cb_r0[ir0] = in_r + lr0 * gr0; ir0 = (ir0 + 1) if ir0 + 1 < dr0 else 0
            z1 = cb_r1[ir1]; lr1 = lp_b * z1 + lp_a * lr1; cb_r1[ir1] = in_r + lr1 * gr1; ir1 = (ir1 + 1) if ir1 + 1 < dr1 else 0
            z2 = cb_r2[ir2]; lr2 = lp_b * z2 + lp_a * lr2; cb_r2[ir2] = in_r + lr2 * gr2; ir2 = (ir2 + 1) if ir2 + 1 < dr2 else 0
            z3 = cb_r3[ir3]; lr3 = lp_b * z3 + lp_a * lr3; cb_r3[ir3] = in_r + lr3 * gr3; ir3 = (ir3 + 1) if ir3 + 1 < dr3 else 0
            wr = (z0 + z1 + z2 + z3) * 0.25

            # 2 series allpass diffusers L
            b0 = ab_l0[ial0]; ab_l0[ial0] = wl + b0 * ap_g; wl = b0 - wl * ap_g; ial0 = (ial0 + 1) if ial0 + 1 < ad0 else 0
            b1 = ab_l1[ial1]; ab_l1[ial1] = wl + b1 * ap_g; wl = b1 - wl * ap_g; ial1 = (ial1 + 1) if ial1 + 1 < ad1 else 0

            # 2 series allpass diffusers R
            b0 = ab_r0[iar0]; ab_r0[iar0] = wr + b0 * ap_g; wr = b0 - wr * ap_g; iar0 = (iar0 + 1) if iar0 + 1 < ad0 else 0
            b1 = ab_r1[iar1]; ab_r1[iar1] = wr + b1 * ap_g; wr = b1 - wr * ap_g; iar1 = (iar1 + 1) if iar1 + 1 < ad1 else 0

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
    """Mix a mono note into stereo loop buffers with circular wrap-around."""
    n = len(left)
    angle = (pan + 1.0) * 0.25 * math.pi
    gl = gain * math.cos(angle)
    gr = gain * math.sin(angle)
    m = len(mono_note)
    idx = start_sample % n
    for k in range(m):
        s = mono_note[k]
        left[idx] += s * gl
        right[idx] += s * gr
        idx += 1
        if idx == n:
            idx = 0


# ---------------------------------------------------------------------------
# PART 1: UPGRADED METALLIC COMBAT SFX
# ---------------------------------------------------------------------------

def synth_blade_swing(
    duration: float,
    seed: int,
    f_start: float,
    f_peak: float,
    f_end: float,
    peak_pos: float,
    ring_freqs: tuple[float, ...],
    ring_gain: float,
    sub_thump: tuple[float, float, float] | None = None,
    second_arc: bool = False,
    body_air_hz: float = 0.0,
) -> array:
    """
    Crisp steel-blade air shear (bright resonant swept band-pass hiss 1.8–6.5 kHz)
    + subtle shimmering metallic blade-ring harmonics + optional weighty sub-thump.
    """
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)

    bp1 = Biquad()
    bp2 = Biquad()
    hp = Biquad()
    hp.set_highpass(1150.0, 0.7)
    body_bp = Biquad()
    if body_air_hz > 0:
        body_bp.set_bandpass(body_air_hz, 1.8)

    phases = [rng.uniform(0.0, TWO_PI) for _ in ring_freqs]
    sub_phase = 0.0

    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)

        # Crisp asymmetrical swing envelope (fast whip attack, sleek air tail)
        if u < peak_pos:
            env = math.sin((u / peak_pos) * (math.pi * 0.5)) ** 1.4
            f_cut = f_start + (f_peak - f_start) * ((u / peak_pos) ** 0.75)
        else:
            tail = (u - peak_pos) / max(1e-4, 1.0 - peak_pos)
            env = math.exp(-tail * 3.6) * (1.0 - tail * 0.25)
            f_cut = f_peak + (f_end - f_peak) * (tail ** 0.8)

        if second_arc:
            # Double-arc whip crest for Finisher
            arc2 = math.exp(-((u - 0.58) / 0.14) ** 2) * 0.85
            env = max(env, arc2)
            f_cut += arc2 * 1400.0

        # Update resonant filter coefficients every 16 samples (imperceptibly smooth, 16x faster)
        if (i & 15) == 0:
            bp1.set_bandpass(f_cut, 3.6)
            bp2.set_bandpass(min(SR * 0.44, f_cut * 1.45), 4.2)

        noise = rng.uniform(-1.0, 1.0)
        # Bright steel air shear (high-passed crisp hiss + dual resonant swept peaks)
        bright_noise = hp.process(noise)
        shear = (bp1.process(bright_noise) * 1.65 + bp2.process(bright_noise) * 1.15) * env

        if body_air_hz > 0:
            shear += body_bp.process(noise) * env * 0.55

        # Subtle crisp wrist/hilt metallic flick at start
        flick = 0.0
        if t < 0.025:
            flick = math.sin(TWO_PI * 3650.0 * t) * math.exp(-t * 190.0) * 0.18

        # Shimmering metallic blade-ring harmonics (1.15 kHz, 1.89 kHz, 3.12 kHz ...)
        ring = 0.0
        ring_env = math.sin(min(1.0, u / max(0.08, peak_pos)) * math.pi * 0.5) * math.exp(-max(0.0, u - peak_pos * 0.65) * 5.2)
        pitch_bend = 1.0 + 0.045 * (f_cut / max(1.0, f_peak) - 0.75)
        for idx, rf in enumerate(ring_freqs):
            phases[idx] += TWO_PI * (rf * pitch_bend) / SR
            weight = 1.0 / (1.0 + idx * 0.45)
            # Slight shimmer modulation
            ring += math.sin(phases[idx]) * weight
        ring *= ring_env * ring_gain

        # Optional kinetic sub-thump on Heavy / Finisher / AirDrop
        sub = 0.0
        if sub_thump is not None:
            f0, f1, onset = sub_thump
            if u >= onset:
                tu = (t - onset * duration)
                f_sub = f1 + (f0 - f1) * math.exp(-tu * 22.0)
                sub_phase += TWO_PI * f_sub / SR
                sub_env = (1.0 - math.exp(-tu * 320.0)) * math.exp(-tu * 11.5)
                sub = math.sin(sub_phase) * sub_env * 0.52

        buf[i] = soft_clip(shear * 0.95 + ring + flick + sub, 1.15)

    return buf


def synth_windup(duration: float = 0.68, seed: int = 107) -> array:
    """Tension-building drawn steel edge scrape & rising harmonic shimmer."""
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)
    bp1 = Biquad()
    bp2 = Biquad()
    hp = Biquad()
    hp.set_highpass(1000.0, 0.7)

    ring_freqs = (1150.0, 1890.0, 3120.0, 4480.0)
    phases = [0.0] * len(ring_freqs)

    for i in range(n):
        u = i / max(1, n - 1)
        # Rising crescendo envelope with crisp peak right near the end
        env = (u ** 1.55) * (1.0 if u < 0.90 else max(0.0, (1.0 - u) / 0.10))
        f_cut = 1650.0 + 3600.0 * (u ** 1.35)
        if (i & 15) == 0:
            bp1.set_bandpass(f_cut, 5.5)
            bp2.set_bandpass(min(SR * 0.44, f_cut * 1.52), 6.0)
        noise = hp.process(rng.uniform(-1.0, 1.0))
        scrape = (bp1.process(noise) * 1.4 + bp2.process(noise) * 0.95) * env

        ring = 0.0
        bend = 0.92 + 0.16 * (u ** 1.4)
        for idx, rf in enumerate(ring_freqs):
            phases[idx] += TWO_PI * (rf * bend) / SR
            ring += math.sin(phases[idx]) * (0.34 / (1.0 + idx * 0.45))
        ring *= (u ** 1.8) * (1.0 if u < 0.92 else max(0.0, (1.0 - u) / 0.08))

        buf[i] = soft_clip(scrape * 0.85 + ring * 0.55, 1.1)
    return buf


def synth_airdrop(duration: float = 0.46, seed: int = 106) -> array:
    """Plunging blade air-whistle diving into a weighty steel-anchored impact."""
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)
    bp = Biquad()
    hp = Biquad()
    hp.set_highpass(1200.0, 0.7)

    ring_freqs = (1180.0, 1920.0, 3190.0)
    phases = [0.0] * 3
    sub_phase = 0.0

    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)

        # Downward air-dive shear (0..0.52) -> heavy drop burst (0.48..1.0)
        f_cut = 5400.0 - 3300.0 * (u ** 0.75)
        if (i & 15) == 0:
            bp.set_bandpass(f_cut, 3.8)
        noise = hp.process(rng.uniform(-1.0, 1.0))
        dive_env = math.sin(min(1.0, u / 0.45) * math.pi * 0.5) * math.exp(-max(0.0, u - 0.45) * 4.0)
        shear = bp.process(noise) * dive_env * 1.6

        ring = 0.0
        for idx, rf in enumerate(ring_freqs):
            phases[idx] += TWO_PI * (rf * (1.12 - 0.22 * u)) / SR
            ring += math.sin(phases[idx]) * (0.24 / (1.0 + idx * 0.45))
        ring *= dive_env * 0.55

        sub = 0.0
        if u >= 0.36:
            tu = t - 0.36 * duration
            f_sub = 38.0 + 95.0 * math.exp(-tu * 24.0)
            sub_phase += TWO_PI * f_sub / SR
            sub = math.sin(sub_phase) * (1.0 - math.exp(-tu * 360.0)) * math.exp(-tu * 11.0) * 0.65

        buf[i] = soft_clip(shear + ring + sub, 1.18)
    return buf


def synth_blade_hit(duration: float = 0.56, seed: int = 201) -> array:
    """
    Crisp metallic slash bite + bone/stone crunch + bright steel spark ring.
    Zero dull baseball-bat thud!
    """
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)

    spark_bp = Biquad()
    spark_bp.set_bandpass(4650.0, 2.2)
    crunch_bp = Biquad()
    crunch_bp.set_bandpass(1050.0, 1.6)
    slice_hp = Biquad()
    slice_hp.set_highpass(2600.0, 0.8)

    # Bright steel spark ring partials
    partials = (
        (1340.0, 0.26, 13.0),
        (2290.0, 0.24, 16.0),
        (3680.0, 0.22, 20.0),
        (5340.0, 0.16, 26.0),
    )
    sub_phase = 0.0

    for i in range(n):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)

        # 1. Razor-sharp slash bite transient (0–18 ms)
        bite_env = math.exp(-t * 145.0)
        bite = slice_hp.process(noise) * bite_env * 2.2

        # 2. Bone/stone tactile crunch (two crisp micro-cracks at 0 ms and 14 ms)
        crunch_env = math.exp(-t * 48.0) + 0.55 * math.exp(-max(0.0, t - 0.014) * 65.0) * (1.0 if t >= 0.014 else 0.0)
        crunch = crunch_bp.process(noise) * crunch_env * 1.15

        # 3. Tight visceral body impact punch (not boomy!)
        f_sub = 58.0 + 130.0 * math.exp(-t * 45.0)
        sub_phase += TWO_PI * f_sub / SR
        punch = math.sin(sub_phase) * math.exp(-t * 28.0) * 0.42

        # 4. Bright steel spark hiss & harmonic ring
        spark_noise = spark_bp.process(noise) * math.exp(-t * 24.0) * 0.95
        ring = 0.0
        for freq, amp, dec in partials:
            ring += math.sin(TWO_PI * freq * t) * amp * math.exp(-t * dec)

        buf[i] = soft_clip(bite + crunch + punch + spark_noise + ring, 1.25)
    return buf


def synth_parry(duration: float = 1.15, seed: int = 202) -> array:
    """
    Luminous, unforgettable Sekiro/bell-steel sword clang:
    crisp steel strike transient + shimmering inharmonic partials
    (980 / 1740 / 2820 / 4410 / 6120 Hz) with paired micro-detuned beating shimmer.
    """
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)

    click_hp = Biquad()
    click_hp.set_highpass(3200.0, 0.8)
    spark_bp = Biquad()
    spark_bp.set_bandpass(5100.0, 2.5)

    # Paired shimmering steel partials (freq, detune_hz, amp, decay_rate)
    modes = (
        (490.0,  0.9, 0.16, 4.2),   # warm bell-steel under-body
        (980.0,  1.7, 0.34, 3.0),   # luminous core steel ring
        (1740.0, 2.4, 0.32, 3.6),   # bright sword harmonic
        (2820.0, 3.3, 0.28, 4.4),   # Sekiro crystalline edge
        (4410.0, 4.6, 0.22, 5.8),   # blazing steel shimmer
        (6120.0, 6.1, 0.13, 8.2),   # air sparkle
    )

    for i in range(n):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)

        # Razor-sharp steel-on-steel impact transient click (0–12 ms)
        click = click_hp.process(noise) * math.exp(-t * 240.0) * 2.1
        spark = spark_bp.process(noise) * math.exp(-t * 42.0) * 0.75

        # Crisp micro-clang burst right at 0–4 ms
        ping = math.sin(TWO_PI * 3560.0 * t + 2.2 * math.exp(-t * 160.0)) * math.exp(-t * 85.0) * 0.55

        # Luminous singing inharmonic steel bell partials with natural beating shimmer
        ring = 0.0
        attack = 1.0 - math.exp(-t * 900.0)
        for freq, det, amp, dec in modes:
            e = attack * math.exp(-t * dec)
            ring += (math.sin(TWO_PI * freq * t) + 0.78 * math.sin(TWO_PI * (freq + det) * t + 0.6)) * (0.56 * amp * e)

        buf[i] = soft_clip(click + spark + ping + ring, 1.15)
    return buf


def synth_shield(duration: float = 0.72, seed: int = 203) -> array:
    """Resonant bronze/iron shield clang — authoritative metallic guard impact."""
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)

    bp = Biquad()
    bp.set_bandpass(1900.0, 2.0)

    modes = (
        (248.0, 1.1, 0.34, 7.5),
        (418.0, 1.8, 0.32, 6.2),
        (785.0, 2.7, 0.28, 6.8),
        (1340.0, 3.6, 0.24, 8.2),
        (2210.0, 4.9, 0.18, 10.5),
        (3490.0, 6.2, 0.12, 14.0),
    )

    for i in range(n):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)
        hit = bp.process(noise) * math.exp(-t * 95.0) * 1.4
        thud = math.sin(TWO_PI * (90.0 + 80.0 * math.exp(-t * 40.0)) * t) * math.exp(-t * 24.0) * 0.45

        ring = 0.0
        for freq, det, amp, dec in modes:
            e = math.exp(-t * dec)
            ring += (math.sin(TWO_PI * freq * t) + 0.65 * math.sin(TWO_PI * (freq + det) * t)) * (0.6 * amp * e)

        buf[i] = soft_clip(hit + thud + ring, 1.2)
    return buf


def synth_shield_crack(duration: float = 1.08, seed: int = 204) -> array:
    """Resonant bronze/iron clang shattering with fracturing crackle harmonics."""
    rng = random.Random(seed)
    n = int(duration * SR)
    buf = make_buf(n)

    bp_high = Biquad()
    bp_high.set_bandpass(3100.0, 2.2)
    bp_mid = Biquad()
    bp_mid.set_bandpass(1150.0, 1.8)

    # Staggered brittle fracture shards (onset_s, freq_hz, amp, decay)
    shards = [
        (0.000, 1420.0, 0.30, 14.0),
        (0.018, 2680.0, 0.28, 18.0),
        (0.042, 1980.0, 0.26, 15.0),
        (0.070, 3840.0, 0.25, 22.0),
        (0.105, 2310.0, 0.22, 17.0),
        (0.145, 4520.0, 0.20, 24.0),
        (0.195, 3190.0, 0.17, 19.0),
        (0.260, 4890.0, 0.13, 21.0),
        (0.340, 2740.0, 0.10, 16.0),
    ]
    # Heavy fractured bronze body modes
    body = (
        (215.0, 0.34, 4.8),
        (372.0, 0.30, 5.4),
        (690.0, 0.25, 6.2),
        (1190.0, 0.20, 7.6),
    )

    for i in range(n):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)

        # Initial heavy impact + brittle mid/high crackle cascade
        crackle_env = (
            math.exp(-t * 55.0)
            + 0.7 * (math.exp(-max(0.0, t - 0.035) * 45.0) if t >= 0.035 else 0.0)
            + 0.55 * (math.exp(-max(0.0, t - 0.095) * 38.0) if t >= 0.095 else 0.0)
            + 0.4 * (math.exp(-max(0.0, t - 0.175) * 28.0) if t >= 0.175 else 0.0)
        )
        crackle = bp_high.process(noise) * crackle_env * 1.15 + bp_mid.process(noise) * math.exp(-t * 18.0) * 0.85

        # Fracturing bronze ring (slight pitch drop as tension releases!)
        bend = 1.0 - 0.06 * min(1.0, t * 2.5)
        ring = 0.0
        for freq, amp, dec in body:
            ring += math.sin(TWO_PI * freq * bend * t) * amp * math.exp(-t * dec)

        # Shard ping impulses
        shard_sum = 0.0
        for onset, freq, amp, dec in shards:
            if t >= onset:
                dt = t - onset
                shard_sum += math.sin(TWO_PI * freq * dt) * amp * math.exp(-dt * dec)

        # Sub crunch
        sub = math.sin(TWO_PI * (78.0 + 70.0 * math.exp(-t * 25.0)) * t) * math.exp(-t * 16.0) * 0.42
        buf[i] = soft_clip(crackle + ring + shard_sum + sub, 1.2)
    return buf


def generate_combat_sfx() -> list[tuple[str, dict[str, float]]]:
    jobs = [
        # (path, buffer, target_peak (< -1 dB), sub_cleanup_hp_hz)
        # Combat swings (crisp steel-blade air shear + subtle metallic blade ring harmonics)
        (
            os.path.join(COMBAT_DIR, "Light1.wav"),
            synth_blade_swing(
                duration=0.25, seed=101,
                f_start=1850.0, f_peak=5850.0, f_end=2600.0, peak_pos=0.34,
                ring_freqs=(1150.0, 1890.0, 3120.0), ring_gain=0.22,
            ),
            0.80, 140.0,
        ),
        (
            os.path.join(COMBAT_DIR, "Light2.wav"),
            synth_blade_swing(
                duration=0.23, seed=102,
                f_start=2150.0, f_peak=6450.0, f_end=2950.0, peak_pos=0.30,
                ring_freqs=(1280.0, 2090.0, 3420.0), ring_gain=0.24,
            ),
            0.80, 140.0,
        ),
        (
            os.path.join(COMBAT_DIR, "Finisher.wav"),
            synth_blade_swing(
                duration=0.40, seed=103,
                f_start=1800.0, f_peak=6300.0, f_end=2350.0, peak_pos=0.28,
                ring_freqs=(1120.0, 1870.0, 3080.0, 4620.0), ring_gain=0.28,
                sub_thump=(115.0, 40.0, 0.24), second_arc=True,
            ),
            0.84, 38.0,
        ),
        (
            os.path.join(SALTCOAST_DIR, "Heavy.wav"),
            synth_blade_swing(
                duration=0.50, seed=104,
                f_start=1550.0, f_peak=5300.0, f_end=1900.0, peak_pos=0.34,
                ring_freqs=(960.0, 1620.0, 2740.0, 4120.0), ring_gain=0.30,
                sub_thump=(98.0, 34.0, 0.22), body_air_hz=720.0,
            ),
            0.84, 35.0,
        ),
        (
            os.path.join(COMBAT_DIR, "Lunge.wav"),
            synth_blade_swing(
                duration=0.34, seed=105,
                f_start=2200.0, f_peak=6500.0, f_end=3100.0, peak_pos=0.25,
                ring_freqs=(1340.0, 2210.0, 3620.0), ring_gain=0.26,
                sub_thump=(125.0, 52.0, 0.14),
            ),
            0.82, 48.0,
        ),
        (
            os.path.join(COMBAT_DIR, "AirDrop.wav"),
            synth_airdrop(duration=0.46, seed=106),
            0.84, 36.0,
        ),
        (
            os.path.join(SALTCOAST_DIR, "Windup.wav"),
            synth_windup(duration=0.68, seed=107),
            0.78, 160.0,
        ),
        (
            os.path.join(SALTCOAST_DIR, "Cut.wav"),
            synth_blade_swing(
                duration=0.27, seed=108,
                f_start=1950.0, f_peak=5950.0, f_end=2650.0, peak_pos=0.32,
                ring_freqs=(1210.0, 1980.0, 3260.0), ring_gain=0.23,
            ),
            0.78, 140.0,
        ),
        # Impacts & Parries (Parry = cleanest, most luminous metallic ring in the game!)
        (os.path.join(SALTCOAST_DIR, "BladeHit.wav"), synth_blade_hit(0.56, 201), 0.84, 42.0),
        (os.path.join(SALTCOAST_DIR, "Parry.wav"), synth_parry(1.15, 202), 0.86, 180.0),
        (os.path.join(SALTCOAST_DIR, "Shield.wav"), synth_shield(0.72, 203), 0.82, 55.0),
        (os.path.join(SALTCOAST_DIR, "ShieldCrack.wav"), synth_shield_crack(1.08, 204), 0.84, 42.0),
    ]
    results = []
    for path, buf, peak, hp_hz in jobs:
        metrics = write_wav_mono(path, buf, target_peak=peak, hp_hz=hp_hz)
        results.append((os.path.basename(path), metrics))
    return results


# ---------------------------------------------------------------------------
# PART 2: EXPRESSIVE INSTRUMENT SYNTHESIZERS FOR MUSIC
# ---------------------------------------------------------------------------

def synth_felt_piano_note(freq: float, dur: float, velocity: float = 0.8) -> array:
    """
    Expressive warm hammer-felt piano note:
    - Soft felt hammer thump transient
    - Slightly stretched harmonics (inharmonicity B) with natural upper-partial rolloff
    - Twin detuned unison strings for concert-grand richness
    """
    total_dur = dur + min(3.2, 1.4 + 260.0 / max(80.0, freq))
    n = int(total_dur * SR)
    buf = make_buf(n)

    # Number of harmonics scales inversely with pitch to stay warm & alias-free
    max_h = min(8, max(3, int(9000.0 / max(50.0, freq))))
    inharm = 0.00018 * (freq / 261.63)
    detune = 1.00055

    # Precompute per-harmonic amplitude & decay rate
    h_info = []
    for k in range(1, max_h + 1):
        fk = freq * k * math.sqrt(1.0 + inharm * k * k)
        if fk > SR * 0.42:
            break
        # Felt hammer softens higher partials smoothly
        amp = (1.0 / (k ** 1.38)) * (0.65 + 0.35 * velocity) ** (k * 0.35)
        dec = (0.52 + 0.0018 * freq) * (1.0 + 0.58 * (k - 1))
        h_info.append((TWO_PI * fk / SR, TWO_PI * fk * detune / SR, amp, dec))

    rel_start = int(dur * SR)
    rng = random.Random(int(freq * 100))
    felt_lp = 0.0
    norm = 0.42 * velocity

    for i in range(n):
        t = i / SR
        # Fast soft-felt hammer bloom (6 ms)
        atk = 1.0 - math.exp(-t * 320.0)
        rel = math.exp(-(i - rel_start) / (0.38 * SR)) if i > rel_start else 1.0
        env = atk * rel

        s = 0.0
        for w1, w2, amp, dec in h_info:
            e = math.exp(-t * dec)
            s += (math.sin(w1 * i) + 0.52 * math.sin(w2 * i + 0.9)) * (amp * e)

        # Subtle warm hammer felt thump on first 22 ms
        if t < 0.025:
            felt_lp = 0.84 * felt_lp + 0.16 * rng.uniform(-1.0, 1.0)
            s += felt_lp * math.exp(-t * 170.0) * 0.22

        buf[i] = s * env * norm
    return buf


def synth_bowed_string_note(
    freq: float,
    dur: float,
    velocity: float = 0.8,
    formants: tuple[tuple[float, float, float], ...] = ((180.0, 2.2, 1.0), (450.0, 2.6, 0.85), (950.0, 3.0, 0.55)),
    vibrato_hz: float = 5.2,
    vibrato_depth: float = 0.0085,
    attack_s: float = 0.045,
    release_s: float = 0.14,
    bright: float = 1.0,
    portamento_from: float | None = None,
) -> array:
    """
    Rich bowed string voice (cello, violin, or ensemble) using additive band-limited
    sawtooth + triple acoustic body formant resonators + expressive delayed vibrato
    + optional legato portamento glide.
    """
    total_dur = dur + release_s
    n = int(total_dur * SR)
    buf = make_buf(n)

    filters = []
    for f_hz, q, fg in formants:
        bq = Biquad()
        bq.set_bandpass(f_hz, q)
        filters.append((bq, fg))

    lp = Biquad()
    lp.set_lowpass(min(SR * 0.42, (2200.0 + 2600.0 * velocity) * bright), 0.75)

    max_h = min(14, max(4, int(11000.0 / max(45.0, freq))))
    harm_amps = [(k, (1.0 / k) * (0.94 ** (k - 1))) for k in range(1, max_h + 1)]

    phase = 0.0
    rel_start = int(dur * SR)
    atk_n = max(1, int(attack_s * SR))
    rel_n = max(1, int(release_s * SR))
    vib_delay = min(0.18, dur * 0.35)
    norm = 0.36 * velocity

    for i in range(n):
        t = i / SR
        if i < atk_n:
            u = i / atk_n
            env = u * u * (3.0 - 2.0 * u)
        elif i >= rel_start:
            u = min(1.0, (i - rel_start) / rel_n)
            env = (1.0 - u) ** 1.6
        else:
            # Natural bow swell sustain
            env = 0.90 + 0.10 * math.sin(math.pi * (t / max(0.05, dur)))

        # Portamento glide over first 85 ms if legato from previous pitch
        f_cur = freq
        if portamento_from is not None and t < 0.095:
            g = t / 0.095
            g = g * g * (3.0 - 2.0 * g)
            f_cur = portamento_from + (freq - portamento_from) * g

        # Delayed natural vibrato
        vib_amt = 0.0
        if vibrato_depth > 0.0 and t > vib_delay:
            vib_amt = min(1.0, (t - vib_delay) / 0.22) * vibrato_depth
        f_inst = f_cur * (1.0 + vib_amt * math.sin(TWO_PI * vibrato_hz * t))
        phase += TWO_PI * f_inst / SR

        raw = 0.0
        for k, a in harm_amps:
            raw += math.sin(phase * k) * a

        # Acoustic wooden body resonance + direct string warmth
        body = raw * 0.28
        for bq, fg in filters:
            body += bq.process(raw) * fg

        buf[i] = lp.process(body) * env * norm
    return buf


def synth_harp_pluck(freq: float, dur: float = 2.2, velocity: float = 0.75) -> array:
    """Warm plucked harp / lute note with crisp finger pluck & glowing harmonic decay."""
    n = int(dur * SR)
    buf = make_buf(n)
    max_h = min(9, max(3, int(9500.0 / max(60.0, freq))))
    h_info = []
    for k in range(1, max_h + 1):
        # Pluck near 1/5 string length emphasizes warm hollow harp tone
        pluck_shape = abs(math.sin(k * math.pi * 0.22))
        amp = (pluck_shape / (k ** 1.25))
        dec = (1.1 + 0.002 * freq) * (1.0 + 0.65 * (k - 1))
        h_info.append((TWO_PI * freq * k / SR, amp, dec))

    norm = 0.34 * velocity
    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 500.0)
        s = 0.0
        for w, amp, dec in h_info:
            s += math.sin(w * i) * amp * math.exp(-t * dec)
        buf[i] = s * atk * norm
    return buf


def synth_glass_chime(freq: float, dur: float = 3.6, velocity: float = 0.7, celesta: bool = False) -> array:
    """Crystal echo-glass chime (Awakening) or delicate lantern celesta (Fenlight)."""
    n = int(dur * SR)
    buf = make_buf(n)
    if celesta:
        ratios = ((1.0, 1.0, 1.35), (2.0, 0.34, 2.4), (3.0, 0.14, 3.8), (4.18, 0.10, 6.2), (6.02, 0.05, 9.5))
    else:
        ratios = ((1.0, 1.0, 0.85), (2.003, 0.42, 1.35), (2.756, 0.24, 1.95), (4.07, 0.14, 3.1), (5.42, 0.07, 4.6))

    norm = 0.32 * velocity
    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * (650.0 if celesta else 280.0))
        s = 0.0
        for r, amp, dec in ratios:
            if freq * r < SR * 0.45:
                s += math.sin(TWO_PI * freq * r * t) * amp * math.exp(-t * dec)
        buf[i] = s * atk * norm
    return buf


def synth_brass_note(freq: float, dur: float, velocity: float = 0.85, staccato: bool = False) -> array:
    """Warm noble French horn (legato) or bold orchestral brass fifth stab (staccato)."""
    rel_s = 0.22 if staccato else 0.55
    atk_s = 0.032 if staccato else 0.24
    total_dur = dur + rel_s
    n = int(total_dur * SR)
    buf = make_buf(n)

    lp = Biquad()
    max_h = min(12, max(4, int(9000.0 / max(50.0, freq))))
    amps = [(k, 1.0 / (k ** 0.92)) for k in range(1, max_h + 1)]
    rel_start = int(dur * SR)
    atk_n = max(1, int(atk_s * SR))
    rel_n = max(1, int(rel_s * SR))
    norm = (0.34 if staccato else 0.28) * velocity

    for i in range(n):
        t = i / SR
        if i < atk_n:
            u = i / atk_n
            env = u * u * (3.0 - 2.0 * u)
        elif i >= rel_start:
            u = min(1.0, (i - rel_start) / rel_n)
            env = (1.0 - u) ** 1.7
        else:
            env = 0.86 + 0.14 * math.exp(-t * 4.0) if staccato else 0.92 + 0.08 * math.sin(math.pi * t / max(0.05, dur))

        # Brass brightness opens with envelope (classic horn/trombone swell!)
        if (i & 31) == 0:
            cutoff = (420.0 + (2900.0 if staccato else 1450.0) * env * velocity)
            lp.set_lowpass(cutoff, 0.85)

        vib = 1.0 + (0.003 if not staccato else 0.0) * math.sin(TWO_PI * 4.6 * t)
        w = TWO_PI * freq * vib * t
        raw = 0.0
        for k, a in amps:
            raw += math.sin(w * k) * a
        # Twin ensemble brass voices slightly detuned
        w2 = TWO_PI * freq * 1.003 * vib * t
        raw += 0.45 * (math.sin(w2) + 0.5 * math.sin(w2 * 2.0) + 0.3 * math.sin(w2 * 3.0))

        buf[i] = lp.process(raw) * env * norm
    return buf


def synth_timpani(freq: float, velocity: float = 0.9, seed: int = 1) -> array:
    """Resonant orchestral timpani strike (pitched membrane sweep + felt mallet thwack)."""
    dur = 1.45
    n = int(dur * SR)
    buf = make_buf(n)
    rng = random.Random(seed)
    lp = Biquad()
    lp.set_lowpass(520.0, 0.9)
    phase = 0.0
    for i in range(n):
        t = i / SR
        # Membrane pitch settles slightly downward right after strike
        f_inst = freq * (1.0 + 0.22 * math.exp(-t * 32.0))
        phase += TWO_PI * f_inst / SR
        body = (
            math.sin(phase) * math.exp(-t * 2.9)
            + 0.42 * math.sin(phase * 1.505) * math.exp(-t * 5.2)
            + 0.18 * math.sin(phase * 1.98) * math.exp(-t * 8.5)
        )
        mallet = lp.process(rng.uniform(-1.0, 1.0)) * math.exp(-t * 65.0) * 0.9
        atk = 1.0 - math.exp(-t * 450.0)
        buf[i] = soft_clip((body * 0.72 + mallet) * atk * velocity, 1.15)
    return buf


def synth_anvil_click(freq: float = 2450.0, velocity: float = 0.5, seed: int = 1) -> array:
    """Crisp rhythmic forge-anvil metallic tick for Ashforge."""
    dur = 0.22
    n = int(dur * SR)
    buf = make_buf(n)
    rng = random.Random(seed)
    hp = Biquad()
    hp.set_highpass(2200.0, 0.9)
    for i in range(n):
        t = i / SR
        ping = (
            math.sin(TWO_PI * freq * t) * math.exp(-t * 24.0)
            + 0.55 * math.sin(TWO_PI * freq * 1.62 * t) * math.exp(-t * 34.0)
            + 0.30 * math.sin(TWO_PI * freq * 2.41 * t) * math.exp(-t * 46.0)
        )
        tick = hp.process(rng.uniform(-1.0, 1.0)) * math.exp(-t * 220.0) * 0.8
        buf[i] = (ping * 0.45 + tick * 0.4) * velocity
    return buf


def synth_choir_pad(
    freqs: tuple[float, ...],
    dur: float,
    velocity: float = 0.6,
    vowel_start: tuple[float, float] = (340.0, 780.0),
    vowel_end: tuple[float, float] = (580.0, 1180.0),
) -> array:
    """Haunting slow-evolving dark choir-like vocal formant pad."""
    total_dur = dur + 1.4
    n = int(total_dur * SR)
    buf = make_buf(n)
    f1 = Biquad()
    f2 = Biquad()

    atk_n = int(1.1 * SR)
    rel_start = int(dur * SR)
    rel_n = n - rel_start
    norm = 0.26 * velocity / max(1.0, math.sqrt(len(freqs)))

    for i in range(n):
        t = i / SR
        u = i / max(1, n - 1)
        if i < atk_n:
            x = i / atk_n
            env = x * x * (3.0 - 2.0 * x)
        elif i >= rel_start:
            x = (i - rel_start) / max(1, rel_n)
            env = (1.0 - x) ** 1.5
        else:
            env = 0.88 + 0.12 * math.sin(math.pi * u)

        if (i & 63) == 0:
            v1 = vowel_start[0] + (vowel_end[0] - vowel_start[0]) * (0.5 - 0.5 * math.cos(TWO_PI * u))
            v2 = vowel_start[1] + (vowel_end[1] - vowel_start[1]) * (0.5 - 0.5 * math.cos(TWO_PI * u))
            f1.set_bandpass(v1, 4.2)
            f2.set_bandpass(v2, 5.0)

        raw = 0.0
        for idx, fr in enumerate(freqs):
            w = TWO_PI * fr * (1.0 + 0.0025 * math.sin(TWO_PI * (0.35 + idx * 0.11) * t)) * t
            # Warm band-limited sawtooth-like voice
            raw += (
                math.sin(w)
                + 0.55 * math.sin(w * 2.0)
                + 0.35 * math.sin(w * 3.0)
                + 0.22 * math.sin(w * 4.0)
                + 0.14 * math.sin(w * 5.0)
                + 0.09 * math.sin(w * 6.0)
            )
            # Soft detuned twin voice
            w_det = w * 1.0035
            raw += 0.45 * (math.sin(w_det) + 0.45 * math.sin(w_det * 2.0) + 0.25 * math.sin(w_det * 3.0))

        voiced = f1.process(raw) * 1.35 + f2.process(raw) * 0.95 + raw * 0.07
        buf[i] = voiced * env * norm
    return buf


# ---------------------------------------------------------------------------
# PART 3: THE 7 ORIGINAL SEAMLESSLY LOOPING MUSIC COMPOSITIONS
# ---------------------------------------------------------------------------

def compose_awakening() -> tuple[str, float]:
    """
    1. Music_Awakening.wav — Apocalyptic Abyss (D minor / Dorian, 60 BPM, 8 bars = 32.0 s)
    Deep warm sub-drone (D1/A1), haunting slow-evolving choir-like vocal formant pad,
    sparse crystal echo-glass chimes echoing across a ruined plaza.
    """
    bpm = 60.0
    beat = 60.0 / bpm
    total_s = 32.0
    n = int(total_s * SR)
    left, right = make_buf(n), make_buf(n)

    # Layer 1: Continuous seamless deep abyssal sub-drone (D1=36.71, A1=55.0, D2=73.42 Hz)
    # Use integer cycles over total_s so drone phase matches at t=0 and t=total_s!
    d1_hz = round(note_hz("D1") * total_s) / total_s
    a1_hz = round(note_hz("A1") * total_s) / total_s
    d2_hz = round(note_hz("D2") * total_s) / total_s
    lfo_hz = 2.0 / total_s  # 2 breathing cycles over 32 s
    for i in range(n):
        t = i / SR
        breath = 0.78 + 0.22 * math.sin(TWO_PI * lfo_hz * t)
        breath_r = 0.78 + 0.22 * math.sin(TWO_PI * lfo_hz * t + 1.1)
        sub = (
            0.44 * math.sin(TWO_PI * d1_hz * t)
            + 0.30 * math.sin(TWO_PI * d2_hz * t)
            + 0.20 * math.sin(TWO_PI * a1_hz * t + 0.4)
            + 0.07 * math.sin(TWO_PI * (d2_hz * 3.0) * t) * breath
        )
        left[i] += sub * 0.38 * breath
        right[i] += sub * 0.38 * breath_r

    # Layer 2: Haunting slow-evolving apocalyptic choir formant pad (8 bars, 1 chord per bar)
    chords = [
        (("D3", "A3", "F4"),  (330.0, 760.0), (540.0, 1120.0), -0.15),
        (("D3", "Bb3", "F4"), (390.0, 840.0), (520.0, 1080.0),  0.15),
        (("D3", "G3", "Bb3", "E4"), (320.0, 740.0), (490.0, 1020.0), -0.10),
        (("C#3", "A3", "E4"), (410.0, 920.0), (340.0, 780.0),   0.12),
        (("D3", "A3", "F4"),  (340.0, 780.0), (590.0, 1210.0), -0.18),
        (("C3", "G3", "E4"),  (380.0, 860.0), (520.0, 1060.0),  0.18),
        (("Bb2", "F3", "D4"), (310.0, 710.0), (460.0, 980.0),  -0.12),
        (("A2", "E3", "A3", "C#4"), (360.0, 820.0), (310.0, 720.0), 0.08),
    ]
    for bar, (notes, vs, ve, pan) in enumerate(chords):
        pad = synth_choir_pad(tuple(note_hz(x) for x in notes), dur=4.0 * beat, velocity=0.62, vowel_start=vs, vowel_end=ve)
        add_stereo_wrap(left, right, int(bar * 4.0 * beat * SR), pad, gain=0.92, pan=pan)

    # Layer 3: Sparse crystal echo-glass chimes weaving the Echo motif (5 -> b6 -> 5 -> b3 -> 1: A -> Bb -> A -> F -> D)
    chimes = [
        # Echo motif statement 1 across ruined plaza (A5 -> Bb5 -> A5 -> F5 -> D5)
        (1.0,  "A5",  0.60, -0.45),
        (3.0,  "Bb5", 0.56,  0.42),
        (5.0,  "A5",  0.54, -0.35),
        (7.5,  "F5",  0.58,  0.46),
        (10.0, "D5",  0.62, -0.32),
        # Suspended abyssal reflection
        (13.5, "E5",  0.48,  0.48),
        (15.5, "C#5", 0.50, -0.40),
        # Echo motif statement 2 in lower haunting octave (A4 -> Bb4 -> A4 -> F4 -> D4 -> A4)
        (18.0, "A4",  0.58, -0.48),
        (20.0, "Bb4", 0.54,  0.44),
        (22.0, "A4",  0.54, -0.36),
        (24.5, "F4",  0.58,  0.45),
        (27.0, "D4",  0.60, -0.30),
        (29.5, "A5",  0.46,  0.38),
    ]
    for bt, nm, vel, pan in chimes:
        ch = synth_glass_chime(note_hz(nm), dur=4.2, velocity=vel, celesta=False)
        t0 = int(bt * beat * SR)
        add_stereo_wrap(left, right, t0, ch, gain=0.72, pan=pan)
        # Ping-pong ruined-plaza echo repeats
        add_stereo_wrap(left, right, t0 + int(0.62 * SR), ch, gain=0.30, pan=-pan * 0.9)
        add_stereo_wrap(left, right, t0 + int(1.24 * SR), ch, gain=0.14, pan=pan * 0.7)

    left, right = apply_circular_reverb(left, right, wet=0.46, decay=0.84, damp_hz=3600.0, predelay_ms=26.0)
    out = os.path.join(MUSIC_DIR, "Music_Awakening.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_snow() -> tuple[str, float]:
    """
    2. Music_Snow.wav — Highmarch & Buried Pass — Somber Piano (F# minor, 64 BPM, 8 bars = 30.0 s)
    Expressive hammer-felt piano playing sparse, melancholic, hauntingly beautiful
    descending arpeggios & singing right-hand melody with lush cold cathedral reverb.
    """
    bpm = 64.0
    beat = 60.0 / bpm  # 0.9375 s
    total_s = 8 * 4 * beat  # exact 30.0 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    # Left-hand melancholic broken arpeggios (8 bars in F# minor: F#m9 -> Dmaj7 -> Bm7 -> C#m7 -> F#m -> E/G# -> Dmaj7 -> C#7sus4/C#7)
    lh_bars = [
        [("F#2", 0.0, 3.8, 0.72), ("C#3", 0.5, 3.2, 0.58), ("A3", 1.0, 2.7, 0.54), ("G#3", 2.0, 1.8, 0.48), ("C#3", 3.0, 1.0, 0.45)],
        [("D2",  0.0, 3.8, 0.70), ("A2",  0.5, 3.2, 0.56), ("F#3", 1.0, 2.7, 0.52), ("C#3", 2.0, 1.8, 0.46), ("A2",  3.0, 1.0, 0.44)],
        [("B1",  0.0, 3.8, 0.68), ("F#2", 0.5, 3.2, 0.56), ("D3",  1.0, 2.7, 0.54), ("A3",  2.0, 1.8, 0.48), ("F#3", 3.0, 1.0, 0.45)],
        [("C#2", 0.0, 3.8, 0.70), ("G#2", 0.5, 3.2, 0.56), ("E3",  1.0, 2.7, 0.52), ("B3",  2.0, 1.8, 0.46), ("G#3", 3.0, 1.0, 0.44)],
        [("F#2", 0.0, 3.8, 0.74), ("C#3", 0.5, 3.2, 0.58), ("A3",  1.0, 2.7, 0.54), ("F#3", 2.0, 1.8, 0.50), ("C#3", 3.0, 1.0, 0.46)],
        [("G#2", 0.0, 3.8, 0.68), ("E3",  0.5, 3.2, 0.56), ("B3",  1.0, 2.7, 0.52), ("G#3", 2.0, 1.8, 0.48), ("E3",  3.0, 1.0, 0.44)],
        [("D2",  0.0, 3.8, 0.72), ("A2",  0.5, 3.2, 0.58), ("F#3", 1.0, 2.7, 0.54), ("A3",  2.0, 1.8, 0.50), ("D3",  3.0, 1.0, 0.46)],
        [("C#2", 0.0, 3.8, 0.72), ("G#2", 0.5, 3.2, 0.56), ("F#3", 1.0, 1.4, 0.52), ("E#3", 2.5, 1.5, 0.50), ("G#2", 3.25, 0.75, 0.42)],
    ]
    piano_cache: dict[tuple[str, float, float], array] = {}

    def get_piano(nm: str, dur_b: float, vel: float) -> array:
        key = (nm, round(dur_b, 2), round(vel, 2))
        if key not in piano_cache:
            piano_cache[key] = synth_felt_piano_note(note_hz(nm), dur_b * beat, velocity=vel)
        return piano_cache[key]

    for bar, notes in enumerate(lh_bars):
        for nm, off, dur_b, vel in notes:
            hz = note_hz(nm)
            # Subtle concert-grand stereo image (bass slightly left, treble slightly right)
            pan = max(-0.45, min(0.45, (math.log2(hz / 261.63)) * 0.22))
            tone = get_piano(nm, dur_b, vel)
            add_stereo_wrap(left, right, int((bar * 4.0 + off) * beat * SR), tone, gain=0.90, pan=pan)

    # Right-hand sparse, deeply melancholic melody opening & answering with the Echo motif
    # (5 -> b6 -> 5 -> b3 -> 1 in F# minor: C#5 -> D5 -> C#5 -> A4 -> F#4)
    rh_melody = [
        # Phrase 1 (bars 0–3): Echo motif in somber felt piano (C#5 -> D5 -> C#5 -> A4 -> F#4)
        (0.0,  "C#5", 1.5, 0.80),
        (1.5,  "D5",  1.0, 0.76),
        (2.5,  "C#5", 1.0, 0.74),
        (3.5,  "A4",  1.5, 0.74),
        (5.0,  "F#4", 2.5, 0.72),
        (8.0,  "B4",  1.5, 0.68),
        (9.5,  "A4",  1.0, 0.66),
        (10.5, "F#4", 1.5, 0.68),
        (12.0, "G#4", 2.8, 0.70),
        (15.0, "F#4", 1.0, 0.60),
        # Phrase 2 (bars 4–7): yearning lift to E5, weeping Echo motif return home
        (16.0, "C#5", 1.5, 0.82),
        (17.5, "E5",  1.5, 0.84),
        (19.0, "D5",  1.0, 0.76),
        (20.0, "C#5", 2.0, 0.78),
        (22.0, "B4",  1.0, 0.68),
        (23.0, "C#5", 1.0, 0.72),
        (24.0, "D5",  1.5, 0.78),
        (25.5, "C#5", 1.0, 0.74),
        (26.5, "A4",  1.5, 0.72),
        (28.0, "F#4", 2.0, 0.74),
        (30.0, "G#4", 1.0, 0.66),
        (31.0, "E#4", 1.0, 0.62),
    ]
    for bt, nm, dur_b, vel in rh_melody:
        hz = note_hz(nm)
        pan = max(-0.45, min(0.45, (math.log2(hz / 261.63)) * 0.22))
        tone = get_piano(nm, dur_b, vel)
        add_stereo_wrap(left, right, int(bt * beat * SR), tone, gain=1.02, pan=pan)

    # Subtle cold winter cathedral shimmer pad far behind the piano
    for bar, notes in (
        (0, ("F#3", "C#4")),
        (2, ("B2", "F#3")),
        (4, ("F#3", "A3")),
        (6, ("D3", "G#3")),
    ):
        pad = synth_choir_pad(tuple(note_hz(x) for x in notes), dur=8.0 * beat, velocity=0.22,
                              vowel_start=(320.0, 740.0), vowel_end=(420.0, 920.0))
        add_stereo_wrap(left, right, int(bar * 4.0 * beat * SR), pad, gain=0.45, pan=0.0)

    left, right = apply_circular_reverb(left, right, wet=0.44, decay=0.83, damp_hz=3900.0, predelay_ms=22.0)
    out = os.path.join(MUSIC_DIR, "Music_Snow.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_fire() -> tuple[str, float]:
    """
    3. Music_Fire.wav — Ashforge — Energetic Cello (D Phrygian, 128 BPM, 16 bars = 30.0 s)
    Driving rhythmic 16th/8th bowed-cello ostinato (cello body formants 180/450/950 Hz + vibrato),
    fiery solo cello counter-melody, and crisp rhythmic forge-anvil clicks.
    """
    bpm = 128.0
    beat = 60.0 / bpm  # 0.46875 s
    total_s = 16 * 4 * beat  # exact 30.0 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    cello_formants = ((180.0, 2.2, 1.05), (450.0, 2.5, 0.90), (950.0, 2.9, 0.62))

    # Driving 16-bar Phrygian progression (roots per bar)
    bar_patterns = [
        # Section A (bars 0–7): fiery D Phrygian engine
        ("D2", "D2", "A2", "D2", "Eb2", "D2", "F2", "D2"),
        ("D2", "D2", "A2", "D2", "G2",  "F2", "Eb2", "D2"),
        ("Eb2", "Eb2", "Bb2", "Eb2", "F2", "Eb2", "G2", "Eb2"),
        ("A1", "A1", "E2", "A1", "Bb1", "A1", "C#2", "E2"),
        ("D2", "D2", "A2", "D2", "Eb2", "D2", "F2", "A2"),
        ("G2", "G2", "D3", "G2", "Ab2", "G2", "F2", "D2"),
        ("Bb1", "Bb1", "F2", "Bb1", "C2", "Bb1", "D2", "F2"),
        ("A1", "A1", "E2", "A1", "G2",  "F2", "E2", "C#2"),
        # Section B (bars 8–15): rising forge intensity
        ("D2", "A2", "D2", "F2", "Eb2", "Bb2", "D2", "A2"),
        ("D2", "A2", "F2", "D2", "G2",  "F2", "Eb2", "D2"),
        ("C2", "G2", "C2", "Eb2", "F2", "Eb2", "D2", "C2"),
        ("Bb1", "F2", "Bb1", "D2", "Eb2", "D2", "C2", "Bb1"),
        ("G2", "D3", "G2", "Bb2", "A2", "G2", "F2", "Eb2"),
        ("F2", "C3", "F2", "A2", "G2",  "F2", "Eb2", "D2"),
        ("Eb2", "Bb2", "Eb2", "G2", "F2", "Eb2", "D2", "C2"),
        ("A1", "E2", "A2", "E2", "Bb2", "A2", "G2", "E2"),
    ]

    # Cache ostinato short cello strokes so generation is blazing fast!
    stroke_cache: dict[tuple[str, float, float], array] = {}

    def get_ostinato_stroke(nm: str, dur_s: float, vel: float) -> array:
        key = (nm, round(dur_s, 3), round(vel, 2))
        if key not in stroke_cache:
            stroke_cache[key] = synth_bowed_string_note(
                note_hz(nm), dur=dur_s, velocity=vel,
                formants=cello_formants, vibrato_hz=5.0, vibrato_depth=0.004,
                attack_s=0.016, release_s=0.065, bright=1.18,
            )
        return stroke_cache[key]

    for bar, pat in enumerate(bar_patterns):
        bar_bt = bar * 4.0
        for step, nm in enumerate(pat):
            vel = 0.88 if step in (0, 4) else (0.76 if step in (2, 6) else 0.66)
            bt = bar_bt + step * 0.5
            # Double-time 16th-note spur on beat 4 of even bars and beat 2 of odd bars!
            if (step == 6 and bar % 2 == 0) or (step == 3 and bar % 2 == 1):
                s1 = get_ostinato_stroke(nm, 0.21 * beat, vel * 0.92)
                s2 = get_ostinato_stroke(nm, 0.21 * beat, vel * 0.82)
                add_stereo_wrap(left, right, int(bt * beat * SR), s1, gain=0.92, pan=-0.22)
                add_stereo_wrap(left, right, int((bt + 0.25) * beat * SR), s2, gain=0.86, pan=-0.16)
            else:
                st = get_ostinato_stroke(nm, 0.42 * beat, vel)
                add_stereo_wrap(left, right, int(bt * beat * SR), st, gain=0.92, pan=-0.20)

        # Crisp rhythmic forge-anvil clicks & metallic accents
        for off, freq_a, vel_a, pan_a in (
            (1.0, 2640.0, 0.42,  0.38),
            (2.5, 3180.0, 0.30, -0.35),
            (3.0, 2420.0, 0.46,  0.34),
            (3.75, 3420.0, 0.26, -0.30),
        ):
            ck = synth_anvil_click(freq_a, vel_a, seed=bar * 10 + int(off * 4))
            add_stereo_wrap(left, right, int((bar_bt + off) * beat * SR), ck, gain=0.68, pan=pan_a)

        # Deep forge bellows pulse on beat 1 & 3
        t1 = synth_timpani(note_hz("D2" if bar % 4 != 3 else "A1"), velocity=0.52, seed=bar + 50)
        add_stereo_wrap(left, right, int(bar_bt * beat * SR), t1, gain=0.58, pan=0.0)

    # Layer 2: Fiery singing solo cello melody weaving the Echo motif (A -> Bb -> A -> F -> D)
    lead_notes = [
        # Phrase 1 (bars 2–7): Echo motif in energetic solo cello (A3 -> Bb3 -> A3 -> F3 -> D3)
        (8.0,  "A3",  1.5, 0.88), (9.5,  "Bb3", 0.5, 0.84), (10.0, "A3",  1.0, 0.86), (11.0, "F3",  1.0, 0.84),
        (12.0, "D3",  1.5, 0.86), (13.5, "Eb3", 0.5, 0.82), (14.0, "E3",  2.0, 0.86),
        (16.0, "A3",  1.5, 0.88), (17.5, "Bb3", 0.5, 0.84), (18.0, "A3",  1.0, 0.88), (19.0, "F3",  1.0, 0.84),
        (20.0, "G3",  1.5, 0.86), (21.5, "F3",  0.5, 0.82), (22.0, "Eb3", 1.0, 0.82), (23.0, "D3",  1.0, 0.80),
        (24.0, "Bb3", 1.5, 0.88), (25.5, "A3",  0.5, 0.84), (26.0, "F3",  2.0, 0.84),
        (28.0, "E3",  2.5, 0.88), (30.5, "C#3", 1.5, 0.82),
        # Phrase 2 (bars 8–15): passionate high-register cello climax echoing the motif!
        (32.0, "D4",  1.5, 0.92), (33.5, "Eb4", 0.5, 0.88), (34.0, "F4",  1.5, 0.94), (35.5, "Eb4", 0.5, 0.88),
        (36.0, "D4",  2.0, 0.90), (38.0, "C4",  1.0, 0.86), (39.0, "Bb3", 1.0, 0.84),
        (40.0, "A3",  1.5, 0.90), (41.5, "Bb3", 0.5, 0.88), (42.0, "A3",  1.0, 0.90), (43.0, "F3",  1.0, 0.86),
        (44.0, "D4",  2.0, 0.92), (46.0, "C4",  1.0, 0.86), (47.0, "Bb3", 1.0, 0.86),
        (48.0, "A4",  1.5, 0.94), (49.5, "Bb4", 0.5, 0.90), (50.0, "A4",  1.0, 0.92), (51.0, "F4",  1.0, 0.90),
        (52.0, "D4",  2.0, 0.92), (54.0, "C4",  1.0, 0.86), (55.0, "Bb3", 1.0, 0.86),
        (56.0, "A3",  1.5, 0.90), (57.5, "Bb3", 0.5, 0.86), (58.0, "A3",  1.0, 0.88), (59.0, "F3",  1.0, 0.86),
        (60.0, "E3",  2.0, 0.90), (62.0, "A3",  1.5, 0.92),
    ]
    prev_hz = None
    for bt, nm, dur_b, vel in lead_notes:
        hz = note_hz(nm)
        tone = synth_bowed_string_note(
            hz, dur=dur_b * beat, velocity=vel,
            formants=cello_formants, vibrato_hz=5.4, vibrato_depth=0.011,
            attack_s=0.04, release_s=0.14, bright=1.25,
            portamento_from=prev_hz if (prev_hz and abs(hz - prev_hz) / hz < 0.25) else None,
        )
        add_stereo_wrap(left, right, int(bt * beat * SR), tone, gain=0.95, pan=0.18)
        prev_hz = hz

    left, right = apply_circular_reverb(left, right, wet=0.28, decay=0.72, damp_hz=4600.0, predelay_ms=15.0)
    out = os.path.join(MUSIC_DIR, "Music_Fire.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_grass() -> tuple[str, float]:
    """
    4. Music_Grass.wav — Greenwood — Violin (G Dorian / folk mode, 100 BPM 3/4, 16 bars = 28.8 s)
    Lyrical singing solo violin melody (warm bowed harmonics + 5.5 Hz vibrato + portamento swells)
    supported by warm gentle plucked harp/lute accompaniment.
    """
    bpm = 100.0
    beat = 60.0 / bpm  # 0.60 s
    total_s = 16 * 3 * beat  # exact 28.8 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    violin_formants = ((285.0, 2.3, 0.85), (530.0, 2.7, 1.05), (1180.0, 3.0, 0.72), (2650.0, 3.2, 0.35))
    cello_warm = ((180.0, 2.0, 0.9), (440.0, 2.4, 0.7))

    # 16-bar G Dorian pastoral folk waltz harp/lute accompaniment (3 beats per bar)
    harp_bars = [
        ("G2", "D3", "G3", "Bb3", "D4", "Bb3"),  # Gm
        ("F2", "C3", "F3", "A3",  "C4", "A3"),   # F
        ("E2", "C3", "G3", "C4",  "E4", "C4"),   # C/E (Dorian bright 6th!)
        ("G2", "D3", "G3", "Bb3", "D4", "G3"),   # Gm
        ("Bb2", "F3", "Bb3", "D4", "F4", "D4"),  # Bb
        ("F2", "C3", "F3", "A3",  "C4", "A3"),   # F
        ("D2", "A2", "D3", "F3",  "A3", "F3"),   # Dm
        ("G2", "D3", "G3", "Bb3", "D4", "Bb3"),  # Gm
        ("C3", "G3", "C4", "E4",  "G4", "E4"),   # C (Dorian lift)
        ("Bb2", "F3", "Bb3", "D4", "F4", "D4"),  # Bb
        ("A2", "E3", "A3", "C4",  "E4", "C4"),   # Am
        ("D2", "A2", "D3", "G3",  "A3", "F#3"),  # Dsus4 -> D
        ("G2", "D3", "G3", "Bb3", "D4", "Bb3"),  # Gm
        ("F2", "C3", "F3", "A3",  "C4", "A3"),   # F
        ("C3", "G3", "C4", "E4",  "C4", "G3"),   # C
        ("G2", "D3", "G3", "Bb3", "D4", "G3"),   # Gm
    ]
    harp_cache: dict[str, array] = {}
    for bar, arp in enumerate(harp_bars):
        for idx, nm in enumerate(arp):
            if nm not in harp_cache:
                harp_cache[nm] = synth_harp_pluck(note_hz(nm), dur=2.4, velocity=0.72)
            vel_scale = 0.92 if idx == 0 else (0.76 if idx % 2 == 0 else 0.65)
            pan = -0.32 + 0.10 * idx
            add_stereo_wrap(left, right, int((bar * 3.0 + idx * 0.5) * beat * SR), harp_cache[nm], gain=0.78 * vel_scale, pan=pan)

    # Warm gentle low string drone swells every 4 bars
    for bar, root in ((0, "G2"), (4, "Bb2"), (8, "C3"), (12, "G2")):
        sw = synth_bowed_string_note(
            note_hz(root), dur=11.5 * beat, velocity=0.42,
            formants=cello_warm, vibrato_hz=4.5, vibrato_depth=0.004,
            attack_s=0.9, release_s=0.9, bright=0.65,
        )
        add_stereo_wrap(left, right, int(bar * 3.0 * beat * SR), sw, gain=0.52, pan=-0.12)

    # Singing solo violin folk melody in G Dorian weaving the Echo motif (D5 -> E5 -> D5 -> Bb4 -> G4)
    violin_melody = [
        # Phrase 1 (bars 0–7): lyrical Echo motif in G Dorian solo violin (D5 -> E5 -> D5 -> Bb4 -> G4)
        (0.0,  "D5",  1.5, 0.86), (1.5,  "E5",  1.5, 0.84),
        (3.0,  "D5",  1.5, 0.82), (4.5,  "Bb4", 1.5, 0.80),
        (6.0,  "G4",  2.0, 0.82), (8.0,  "C5",  1.0, 0.80),
        (9.0,  "D5",  2.5, 0.84),
        (12.0, "F5",  2.0, 0.88), (14.0, "D5",  1.0, 0.82),
        (15.0, "C5",  1.5, 0.82), (16.5, "Bb4", 0.5, 0.76), (17.0, "A4",  1.0, 0.80),
        (18.0, "A4",  1.5, 0.78), (19.5, "G4",  0.5, 0.74), (20.0, "F4",  1.0, 0.76),
        (21.0, "G4",  2.6, 0.82),
        # Phrase 2 (bars 8–15): joyful soaring Dorian arch returning to Echo motif
        (24.0, "E5",  1.5, 0.88), (25.5, "F5",  0.5, 0.84), (26.0, "G5",  1.0, 0.90),
        (27.0, "F5",  1.5, 0.88), (28.5, "E5",  0.5, 0.82), (29.0, "D5",  1.0, 0.84),
        (30.0, "C5",  2.0, 0.86), (32.0, "E5",  1.0, 0.84),
        (33.0, "D5",  2.5, 0.86),
        (36.0, "D5",  1.5, 0.86), (37.5, "E5",  1.5, 0.84),
        (39.0, "D5",  1.5, 0.84), (40.5, "Bb4", 1.5, 0.82),
        (42.0, "G4",  2.0, 0.82), (44.0, "A4",  1.0, 0.80),
        (45.0, "Bb4", 1.5, 0.80), (46.5, "A4",  1.2, 0.76),
    ]
    prev_hz = None
    for bt, nm, dur_b, vel in violin_melody:
        hz = note_hz(nm)
        tone = synth_bowed_string_note(
            hz, dur=dur_b * beat, velocity=vel,
            formants=violin_formants, vibrato_hz=5.5, vibrato_depth=0.0115,
            attack_s=0.065, release_s=0.18, bright=1.18,
            portamento_from=prev_hz if (prev_hz and abs(hz - prev_hz) / hz < 0.28) else None,
        )
        add_stereo_wrap(left, right, int(bt * beat * SR), tone, gain=0.92, pan=0.14)
        prev_hz = hz

    left, right = apply_circular_reverb(left, right, wet=0.35, decay=0.77, damp_hz=4500.0, predelay_ms=18.0)
    out = os.path.join(MUSIC_DIR, "Music_Grass.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_coast() -> tuple[str, float]:
    """
    5. Music_Coast.wav — War Front / Saltcoast / Salt Pans — Coastal Strings & Horn
    (E Dorian, 75 BPM, 8 bars = 25.6 s)
    Windswept open-fifth strings, plucked salt-harbour harp arpeggios,
    and distant warm French horn call.
    """
    bpm = 75.0
    beat = 60.0 / bpm  # 0.80 s
    total_s = 8 * 4 * beat  # exact 25.6 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    string_formants = ((200.0, 2.0, 0.95), (480.0, 2.3, 0.85), (1050.0, 2.6, 0.50))

    # Layer 1: Windswept open-fifth coastal strings (8 bars in E Dorian)
    fifths = [
        ("E2", "B2", "E3"),
        ("D2", "A2", "D3"),
        ("C#2", "A2", "E3"),
        ("B1", "F#2", "B2"),
        ("E2", "B2", "G3"),
        ("G2", "D3", "G3"),
        ("A2", "E3", "A3"),
        ("B1", "F#2", "D3"),
    ]
    for bar, chord in enumerate(fifths):
        for idx, nm in enumerate(chord):
            pan = (-0.32, 0.0, 0.32)[idx]
            st = synth_bowed_string_note(
                note_hz(nm), dur=3.9 * beat, velocity=0.58 if idx < 2 else 0.48,
                formants=string_formants, vibrato_hz=4.8, vibrato_depth=0.006,
                attack_s=0.45, release_s=0.55, bright=0.85,
            )
            add_stereo_wrap(left, right, int(bar * 4.0 * beat * SR), st, gain=0.72, pan=pan)

    # Layer 2: Salt-harbour cascading harp arpeggios in E Dorian
    harp_bars = [
        ("E3", "B3", "F#4", "G4", "B4", "G4", "F#4", "B3"),
        ("D3", "A3", "E4", "F#4", "A4", "F#4", "E4", "A3"),
        ("C#3", "A3", "E4", "A4", "C#5", "A4", "E4", "A3"),
        ("B2", "F#3", "B3", "D4", "F#4", "D4", "B3", "F#3"),
        ("E3", "B3", "E4", "G4", "B4", "G4", "E4", "B3"),
        ("G3", "D4", "G4", "A4", "B4", "A4", "G4", "D4"),
        ("A3", "E4", "A4", "C#5", "E5", "C#5", "A4", "E4"),
        ("B2", "F#3", "D4", "F#4", "B4", "F#4", "D4", "F#3"),
    ]
    harp_cache: dict[str, array] = {}
    for bar, arp in enumerate(harp_bars):
        for step, nm in enumerate(arp):
            if nm not in harp_cache:
                harp_cache[nm] = synth_harp_pluck(note_hz(nm), dur=2.2, velocity=0.66)
            pan = -0.45 + 0.12 * step
            add_stereo_wrap(left, right, int((bar * 4.0 + step * 0.5) * beat * SR), harp_cache[nm], gain=0.64, pan=pan)

    # Layer 3: Distant noble warm French horn weaving the Echo motif (B -> C# -> B -> G -> E)
    horn_call = [
        # First call (bars 1–3): Echo motif on noble coastal French horn (B3 -> C#4 -> B3 -> G3 -> E3)
        (4.0,  "B3",  1.5, 0.84),
        (5.5,  "C#4", 1.5, 0.86),
        (7.0,  "B3",  1.5, 0.84),
        (8.5,  "G3",  1.5, 0.80),
        (10.0, "E3",  3.0, 0.78),
        # Second answering call (bars 5–7): lifted horn Echo motif (B4 -> C#5 -> B4 -> G4 -> E4)
        (20.0, "B4",  1.5, 0.84),
        (21.5, "C#5", 1.5, 0.88),
        (23.0, "B4",  1.5, 0.86),
        (24.5, "G4",  1.5, 0.84),
        (26.0, "F#4", 1.5, 0.80),
        (27.5, "E4",  3.2, 0.80),
    ]
    for bt, nm, dur_b, vel in horn_call:
        hr = synth_brass_note(note_hz(nm), dur=dur_b * beat, velocity=vel, staccato=False)
        add_stereo_wrap(left, right, int(bt * beat * SR), hr, gain=0.88, pan=0.22)

    left, right = apply_circular_reverb(left, right, wet=0.40, decay=0.80, damp_hz=4100.0, predelay_ms=22.0)
    out = os.path.join(MUSIC_DIR, "Music_Coast.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_dusk() -> tuple[str, float]:
    """
    6. Music_Dusk.wav — Fenlight — Nocturnal Lantern Celesta (C minor, 72 BPM, 8 bars = 26.67 s)
    Delicate glassy celesta / lantern chimes over soft muted low cello swells.
    """
    bpm = 72.0
    beat = 60.0 / bpm  # 0.833333 s
    total_s = 8 * 4 * beat  # 26.6667 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    muted_cello = ((165.0, 1.9, 0.95), (390.0, 2.2, 0.65))

    # Layer 1: Soft muted low cello swells (Cm9 -> Abmaj7 -> Fm9 -> G7sus4 -> Cm -> Eb/Bb -> Abmaj7 -> G7)
    cello_swells = [
        (0, ("C2", "G2")),
        (1, ("Ab1", "Eb2")),
        (2, ("F1", "C2")),
        (3, ("G1", "D2")),
        (4, ("C2", "G2")),
        (5, ("Bb1", "Eb2")),
        (6, ("Ab1", "Eb2")),
        (7, ("G1", "D2")),
    ]
    for bar, pair in cello_swells:
        for idx, nm in enumerate(pair):
            sw = synth_bowed_string_note(
                note_hz(nm), dur=3.85 * beat, velocity=0.52 if idx == 0 else 0.38,
                formants=muted_cello, vibrato_hz=4.4, vibrato_depth=0.005,
                attack_s=0.55, release_s=0.65, bright=0.58,
            )
            add_stereo_wrap(left, right, int(bar * 4.0 * beat * SR), sw, gain=0.82, pan=-0.18 if idx == 0 else 0.18)

    # Layer 2: Delicate shimmering celesta / lantern chimes weaving the Echo motif (G5 -> Ab5 -> G5 -> Eb5 -> C5)
    celesta_notes = [
        # Bar 0 (Cm9) — Echo motif opens delicately on lantern celesta (G5 -> Ab5 -> G5 -> Eb5 -> C5)
        (0.0, "G5",  0.74, -0.30), (1.0, "Ab5", 0.70,  0.26), (2.0, "G5",  0.68, -0.18), (3.0, "Eb5", 0.66,  0.28),
        # Bar 1 (Abmaj7)
        (4.0, "C5",  0.72, -0.26), (4.5, "Eb5", 0.56,  0.22), (5.0, "G5",  0.66, -0.18), (6.0, "F5",  0.64,  0.30), (7.0, "Eb5", 0.56, -0.22),
        # Bar 2 (Fm9)
        (8.0, "F5",  0.72, -0.28), (8.5, "C5",  0.56,  0.20), (9.0, "G5",  0.68, -0.18), (10.0, "Ab5", 0.70,  0.34), (11.0, "G5", 0.58, -0.24),
        # Bar 3 (G7sus4 -> G)
        (12.0, "D5", 0.68,  0.25), (12.5, "G5", 0.58, -0.25), (13.0, "C5", 0.62,  0.15), (14.0, "B4",  0.66, -0.30), (15.0, "D5", 0.54,  0.22),
        # Bar 4 (Cm) — Echo motif returns shimmering an octave bright
        (16.0, "G5", 0.74, -0.32), (17.0, "Ab5", 0.72, 0.28), (18.0, "G5", 0.70, -0.20), (19.0, "Eb5", 0.68,  0.30),
        # Bar 5 (Eb/Bb)
        (20.0, "C5", 0.72, -0.24), (20.5, "G5",  0.58, 0.24), (21.0, "Bb5", 0.66, -0.16), (22.0, "F5", 0.66,  0.30), (23.0, "G5", 0.58, -0.26),
        # Bar 6 (Abmaj7)
        (24.0, "Ab5", 0.72, -0.30), (24.5, "Eb5", 0.56, 0.22), (25.0, "G5", 0.66, -0.14), (26.0, "F5", 0.68,  0.28), (27.0, "Eb5", 0.56, -0.24),
        # Bar 7 (G7 -> gentle turn back to Cm)
        (28.0, "D5", 0.70,  0.26), (28.5, "B4",  0.56, -0.24), (29.0, "F5", 0.64,  0.20), (30.0, "Eb5", 0.64, -0.28), (31.0, "D5", 0.60,  0.22),
    ]
    cel_cache: dict[tuple[str, float], array] = {}
    for bt, nm, vel, pan in celesta_notes:
        key = (nm, round(vel, 2))
        if key not in cel_cache:
            cel_cache[key] = synth_glass_chime(note_hz(nm), dur=3.1, velocity=vel, celesta=True)
        t0 = int(bt * beat * SR)
        add_stereo_wrap(left, right, t0, cel_cache[key], gain=0.88, pan=pan)
        # Soft glowing lantern-reflection stereo echo
        add_stereo_wrap(left, right, t0 + int(0.5 * beat * SR), cel_cache[key], gain=0.20, pan=-pan * 0.85)

    left, right = apply_circular_reverb(left, right, wet=0.45, decay=0.82, damp_hz=4400.0, predelay_ms=20.0)
    out = os.path.join(MUSIC_DIR, "Music_Dusk.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def compose_boss() -> tuple[str, float]:
    """
    7. Music_Boss.wav — Orchestral Boss Fight (C harmonic minor, 132 BPM, 16 bars = 29.09 s)
    Urgent orchestral low-string ostinato (cellos + basses), bold brass fifth stabs,
    resonant timpani pulse, and soaring high-string counterpoint!
    """
    bpm = 132.0
    beat = 60.0 / bpm  # 0.454545 s
    total_s = 16 * 4 * beat  # 29.0909 s
    n = int(round(total_s * SR))
    left, right = make_buf(n), make_buf(n)

    low_str_formants = ((165.0, 2.2, 1.05), (420.0, 2.5, 0.85), (900.0, 2.8, 0.55))
    hi_str_formants = ((280.0, 2.3, 0.85), (540.0, 2.6, 1.05), (1220.0, 3.0, 0.78), (2700.0, 3.2, 0.40))

    # 16-bar epic C harmonic minor progression (root, fifth, brass_stab_pattern)
    bars = [
        ("C2",  "G2",  (0.0, 2.5)),
        ("C2",  "G2",  (0.0, 3.0)),
        ("Ab1", "Eb2", (0.0, 2.5)),
        ("G1",  "D2",  (0.0, 1.5, 3.0)),
        ("C2",  "G2",  (0.0, 2.5)),
        ("Bb1", "F2",  (0.0, 2.5)),
        ("Ab1", "Eb2", (0.0, 2.0)),
        ("G1",  "D2",  (0.0, 1.5, 3.0)),
        ("F1",  "C2",  (0.0, 2.5)),
        ("G1",  "D2",  (0.0, 2.5)),
        ("Ab1", "Eb2", (0.0, 2.0, 3.5)),
        ("D2",  "Ab2", (0.0, 2.0)),
        ("G1",  "D2",  (0.0, 1.5, 3.0)),
        ("G1",  "D2",  (0.0, 1.0, 2.0, 3.0)),
        ("C2",  "G2",  (0.0, 2.5)),
        ("G1",  "D2",  (0.0, 1.5, 2.5, 3.5)),
    ]

    # Cache spiccato low strings & brass stabs & timpani for crisp fast rendering
    spic_cache: dict[tuple[str, float], array] = {}
    brass_cache: dict[tuple[str, float], array] = {}
    timp_cache: dict[str, array] = {}

    def get_spic(nm: str, vel: float) -> array:
        key = (nm, round(vel, 2))
        if key not in spic_cache:
            spic_cache[key] = synth_bowed_string_note(
                note_hz(nm), dur=0.38 * beat, velocity=vel,
                formants=low_str_formants, vibrato_hz=0.0, vibrato_depth=0.0,
                attack_s=0.014, release_s=0.06, bright=1.22,
            )
        return spic_cache[key]

    def get_brass(nm: str, dur_b: float) -> array:
        key = (nm, round(dur_b, 2))
        if key not in brass_cache:
            brass_cache[key] = synth_brass_note(note_hz(nm), dur=dur_b * beat, velocity=0.92, staccato=True)
        return brass_cache[key]

    # Layer 1: Urgent orchestral low-string ostinato (8th-note driving pulse + harmonic minor color)
    ost_offsets = [0, 0, 1, 0, 2, 1, 0, 1]  # 0=root, 1=fifth, 2=upper color
    for bar, (root, fifth, stabs) in enumerate(bars):
        bar_bt = bar * 4.0
        color = "Ab2" if root in ("C2", "F1") else ("B2" if root == "G1" else fifth)
        triplet = (root, fifth, color)

        for step in range(8):
            nm = triplet[ost_offsets[step]]
            vel = 0.90 if step in (0, 3, 6) else 0.72
            st = get_spic(nm, vel)
            add_stereo_wrap(left, right, int((bar_bt + step * 0.5) * beat * SR), st, gain=0.86, pan=-0.26)
            # Double bass octave reinforcement on accented hits
            if step in (0, 4):
                add_stereo_wrap(left, right, int((bar_bt + step * 0.5) * beat * SR), get_spic(root, 0.85), gain=0.58, pan=-0.08)

        # Layer 2: Bold orchestral brass fifth stabs (root + fifth an octave up)
        root_hi = root[:-1] + str(int(root[-1]) + 1)
        fifth_hi = fifth[:-1] + str(int(fifth[-1]) + 1)
        for off in stabs:
            b1 = get_brass(root_hi, 0.55)
            b2 = get_brass(fifth_hi, 0.55)
            t0 = int((bar_bt + off) * beat * SR)
            add_stereo_wrap(left, right, t0, b1, gain=0.72, pan=0.28)
            add_stereo_wrap(left, right, t0, b2, gain=0.66, pan=0.38)

        # Layer 3: Resonant orchestral timpani pulse (driving war cadence)
        timp_root = root if root.endswith("2") else (root[:-1] + "2")
        if timp_root not in timp_cache:
            timp_cache[timp_root] = synth_timpani(note_hz(timp_root), velocity=0.92, seed=bar + 300)
        for off, tg in ((0.0, 0.84), (1.5, 0.58), (2.5, 0.68), (3.5, 0.52)):
            add_stereo_wrap(left, right, int((bar_bt + off) * beat * SR), timp_cache[timp_root], gain=tg, pan=-0.05)

    # Layer 4: Soaring dramatic high-string violin counterpoint weaving the heroic Echo motif
    # (G -> Ab -> G -> Eb -> C in C harmonic minor!)
    high_strings = [
        # First heroic statement (bars 0–7): unmistakable Echo motif (G4 -> Ab4 -> G4 -> Eb4 -> C4)
        (0.0,  "G4",  1.5, 0.88), (1.5,  "Ab4", 0.5, 0.86), (2.0,  "G4",  1.0, 0.88), (3.0,  "Eb4", 1.0, 0.86),
        (4.0,  "C4",  2.0, 0.90), (6.0,  "D4",  1.0, 0.84), (7.0,  "Eb4", 1.0, 0.86),
        (8.0,  "Ab4", 2.0, 0.90), (10.0, "G4",  1.0, 0.86), (11.0, "F4",  1.0, 0.84),
        (12.0, "G4",  2.5, 0.90), (14.5, "B4",  1.5, 0.88),
        (16.0, "C5",  1.5, 0.92), (17.5, "D5",  0.5, 0.88), (18.0, "Eb5", 2.0, 0.94),
        (20.0, "D5",  1.5, 0.90), (21.5, "C5",  0.5, 0.86), (22.0, "Bb4", 2.0, 0.88),
        (24.0, "C5",  2.0, 0.92), (26.0, "Ab4", 2.0, 0.88),
        (28.0, "G4",  2.5, 0.92), (30.5, "F4",  0.5, 0.84), (31.0, "G4",  1.0, 0.88),
        # Second soaring climax (bars 8–15): Echo motif blazing in upper strings (G5 -> Ab5 -> G5 -> Eb5 -> C5)!
        (32.0, "Ab4", 1.5, 0.92), (33.5, "C5",  0.5, 0.90), (34.0, "F5",  2.0, 0.96),
        (36.0, "Eb5", 1.5, 0.92), (37.5, "D5",  0.5, 0.88), (38.0, "C5",  1.0, 0.90), (39.0, "B4",  1.0, 0.88),
        (40.0, "C5",  1.5, 0.92), (41.5, "Eb5", 0.5, 0.90), (42.0, "Ab5", 2.0, 0.98),
        (44.0, "G5",  1.5, 0.94), (45.5, "F5",  0.5, 0.90), (46.0, "D5",  2.0, 0.92),
        (48.0, "G5",  1.5, 0.98), (49.5, "Ab5", 0.5, 0.94), (50.0, "G5",  1.0, 0.96), (51.0, "Eb5", 1.0, 0.94),
        (52.0, "D5",  1.5, 0.94), (53.5, "C5",  0.5, 0.90), (54.0, "B4",  2.0, 0.94),
        (56.0, "C5",  2.0, 0.94), (58.0, "Eb5", 1.0, 0.92), (59.0, "G5",  1.0, 0.95),
        (60.0, "F5",  1.5, 0.94), (61.5, "D5",  1.0, 0.90), (62.5, "B4",  1.4, 0.92),
    ]
    prev_hz = None
    for bt, nm, dur_b, vel in high_strings:
        hz = note_hz(nm)
        hi = synth_bowed_string_note(
            hz, dur=dur_b * beat, velocity=vel,
            formants=hi_str_formants, vibrato_hz=5.8, vibrato_depth=0.011,
            attack_s=0.045, release_s=0.14, bright=1.22,
            portamento_from=prev_hz if (prev_hz and abs(hz - prev_hz) / hz < 0.28) else None,
        )
        add_stereo_wrap(left, right, int(bt * beat * SR), hi, gain=0.86, pan=0.14)
        # Octaved second violin / viola richness on the climactic bars (8–15)
        if bt >= 32.0:
            lo = synth_bowed_string_note(
                hz * 0.5, dur=dur_b * beat, velocity=vel * 0.72,
                formants=low_str_formants, vibrato_hz=5.4, vibrato_depth=0.008,
                attack_s=0.05, release_s=0.14, bright=1.0,
            )
            add_stereo_wrap(left, right, int(bt * beat * SR), lo, gain=0.46, pan=-0.16)
        prev_hz = hz

    left, right = apply_circular_reverb(left, right, wet=0.31, decay=0.76, damp_hz=4500.0, predelay_ms=17.0)
    out = os.path.join(MUSIC_DIR, "Music_Boss.wav")
    metrics = write_wav_stereo_loop(out, left, right, target_peak=0.78)
    return out, total_s, metrics


def _run_job(name: str) -> tuple[str, list[str]]:
    t0 = time.perf_counter()
    if name == "sfx":
        items = generate_combat_sfx()
        lines = [f"[ok] sfx ({len(items)} WAVs in {time.perf_counter() - t0:.2f}s):"]
        for fname, m in items:
            assert m["peak_db"] < -1.0, f"{fname} peak {m['peak_db']:.2f} dBFS exceeds -1.0 dB ceiling!"
            lines.append(
                f"     {fname:16s}  peak={m['peak_db']:6.2f} dBFS  rms={m['rms_db']:6.2f} dBFS  "
                f"lufs={m['lufs']:6.2f}  edge={m['edge_db']:6.1f} dBFS"
            )
        return name, lines
    fn = {
        "awakening": compose_awakening,
        "snow": compose_snow,
        "fire": compose_fire,
        "grass": compose_grass,
        "coast": compose_coast,
        "dusk": compose_dusk,
        "boss": compose_boss,
    }[name]
    path, dur, m = fn()
    assert m["peak_db"] < -1.0, f"{path} peak {m['peak_db']:.2f} dBFS exceeds -1.0 dB ceiling!"
    line = (
        f"[ok] {os.path.basename(path):20s} ({dur:5.2f}s stereo, {time.perf_counter() - t0:5.1f}s)  "
        f"peak={m['peak_db']:6.2f} dBFS  rms={m['rms_db']:6.2f} dBFS  lufs={m['lufs']:6.2f}  "
        f"seam_delta={m['seam_delta']:.5f} ({m['seam_db']:6.1f} dBFS)"
    )
    return name, [line]


def main() -> None:
    t_all = time.perf_counter()
    os.makedirs(MUSIC_DIR, exist_ok=True)
    jobs = ["sfx", "awakening", "snow", "fire", "grass", "coast", "dusk", "boss"]
    workers = min(len(jobs), os.cpu_count() or 4)
    print(f"[generate_supreme_audio] Synthesizing combat SFX + 7 stereo music tracks (Echo 5-note motif) on {workers} workers...")
    with ProcessPoolExecutor(max_workers=workers) as pool:
        for _, lines in pool.map(_run_job, jobs):
            for line in lines:
                print(" ", line)
    print(f"[generate_supreme_audio] All peak ceilings verified < -1.0 dBFS. Done in {time.perf_counter() - t_all:.2f}s.")


if __name__ == "__main__":
    main()
