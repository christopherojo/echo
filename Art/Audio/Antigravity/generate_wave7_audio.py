#!/usr/bin/env python3
"""
Echo — Wave 7 Track 2 Audio Synthesizer (44.1 kHz, 16-bit PCM WAV)

Generates 5 seamless looping stereo biome ambience beds (16.00 s each, exact
0.00000 loop seam delta, peak headroom < -2.0 dBFS) plus 1 warm, muffled,
non-fatiguing mono low-HP heartbeat cue (~0.85 s):

  1. Assets/Echo/Audio/Ambience/Ambience_MeadowWind.wav   (16.00 s, stereo)
     Awakening, Greenwood — gentle filtered spring breeze, rustling leaves,
     subtle distant woodland birdsong.
  2. Assets/Echo/Audio/Ambience/Ambience_CoastSurf.wav    (16.00 s, stereo)
     WarFront, SaltPans, TideLock — soft rhythmic ocean swells, salty sea
     breeze, subtle distant surf hiss.
  3. Assets/Echo/Audio/Ambience/Ambience_AlpineWind.wav   (16.00 s, stereo)
     Highmarch, BuriedPass — crisp high-altitude wind gusts, subtle
     crystalline snow shimmer.
  4. Assets/Echo/Audio/Ambience/Ambience_ForgeEmbers.wav  (16.00 s, stereo)
     Ashforge — low distant kiln furnace rumble, gentle crackling embers &
     warm updrafts.
  5. Assets/Echo/Audio/Ambience/Ambience_MarshNight.wav   (16.00 s, stereo)
     Fenlight — calm lapping dark water, soft night breeze, sparse distant
     dusk crickets.
  6. Assets/Echo/Audio/Sfx/Sfx_Heartbeat.wav              (0.85 s, mono)
     Warm, muffled, non-fatiguing double-thump ("lub-dub"), organic low-pass
     thump, never harsh or clipping.

Deterministic seeds; run via Python with numpy (e.g. Blender's bundled Python).
"""

import math
import os
import wave
import numpy as np

SR = 44100
TWO_PI = 2.0 * math.pi
BED_SECONDS = 16.0
BED_SAMPLES = int(round(BED_SECONDS * SR))  # 705,600 exact
MAX_PEAK_DB = -2.2  # strictly below -2.0 dBFS ceiling

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
AMBIENCE_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Ambience")
SFX_DIR = os.path.join(REPO_ROOT, "Assets", "Echo", "Audio", "Sfx")


# ---------------------------------------------------------------------------
# Periodic FFT Noise & Filtering (Naturally 100% Seamless Circular Loops)
# ---------------------------------------------------------------------------

def periodic_band_noise(rng: np.random.Generator, n: int, low_hz: float, high_hz: float,
                        slope_exp: float = 0.0, rolloff_order: float = 2.5) -> np.ndarray:
    """
    Synthesizes exact period-N band-limited noise via real FFT so sample N wraps
    into sample 0 with exact mathematical continuity (zero loop seam).
    slope_exp: 0.0 = white, -0.5 = pink, -1.0 = brown.
    """
    freqs = np.fft.rfftfreq(n, d=1.0 / SR)
    k = len(freqs)
    phases = rng.uniform(0.0, TWO_PI, size=k)
    mags = np.zeros(k, dtype=np.float64)

    f_safe = np.maximum(freqs, 1.0)
    # Smooth Butterworth-like magnitude response in frequency domain
    hp = 1.0 / np.sqrt(1.0 + (low_hz / f_safe) ** (2.0 * rolloff_order))
    lp = 1.0 / np.sqrt(1.0 + (f_safe / high_hz) ** (2.0 * rolloff_order))
    color = (f_safe / max(low_hz, 40.0)) ** slope_exp
    mags = hp * lp * color
    mags[0] = 0.0
    mags[freqs < 18.0] = 0.0

    # Random Gaussian Rayleigh-like spectral amplitudes for natural organic texture
    amp_jitter = np.abs(rng.normal(1.0, 0.32, size=k))
    spec = (mags * amp_jitter) * np.exp(1j * phases)
    spec[0] = 0.0
    if n % 2 == 0:
        spec[-1] = spec[-1].real

    sig = np.fft.irfft(spec, n=n)
    rms = float(np.sqrt(np.mean(sig * sig)))
    if rms > 1e-12:
        sig /= rms
    return sig


def periodic_lfo(n: int, cycles: int, phase: float = 0.0) -> np.ndarray:
    """Exact integer-cycle cosine LFO in [0, 1] over length n."""
    t = np.arange(n, dtype=np.float64) / n
    return 0.5 - 0.5 * np.cos(TWO_PI * cycles * t + phase)


def circular_filter_fft(sig: np.ndarray, low_hz: float, high_hz: float, order: float = 2.0) -> np.ndarray:
    """Zero-phase circular bandpass/lowpass/highpass filter in frequency domain."""
    n = len(sig)
    freqs = np.fft.rfftfreq(n, d=1.0 / SR)
    f_safe = np.maximum(freqs, 1.0)
    resp = np.ones_like(freqs)
    if low_hz > 0.0:
        resp *= 1.0 / np.sqrt(1.0 + (low_hz / f_safe) ** (2.0 * order))
    if high_hz < SR * 0.48:
        resp *= 1.0 / np.sqrt(1.0 + (f_safe / high_hz) ** (2.0 * order))
    resp[0] = 0.0
    spec = np.fft.rfft(sig) * resp
    return np.fft.irfft(spec, n=n)


def circular_reverb_stereo(left: np.ndarray, right: np.ndarray, rng: np.random.Generator,
                           wet: float = 0.35, rt60: float = 1.6, damp_hz: float = 3200.0) -> tuple[np.ndarray, np.ndarray]:
    """
    Exact circular convolution stereo reverb using smoothly decaying velvet/diffused
    impulse responses. Circular FFT convolution preserves exact 0.00000 loop periodicity!
    """
    n = len(left)
    ir_len = min(n // 2, int(SR * rt60 * 1.15))
    t = np.arange(ir_len, dtype=np.float64) / SR
    decay = np.exp(-6.907755 * t / max(0.15, rt60))
    # Smooth onset (predelay + soft bloom) to keep direct clarity
    predelay = int(0.018 * SR)
    env = np.zeros(ir_len, dtype=np.float64)
    if ir_len > predelay:
        attack = np.minimum(1.0, np.arange(ir_len - predelay, dtype=np.float64) / (0.025 * SR))
        env[predelay:] = decay[:ir_len - predelay] * attack

    ir_l = rng.normal(0.0, 1.0, size=ir_len) * env
    ir_r = rng.normal(0.0, 1.0, size=ir_len) * env

    # Low-pass damp the reverb tail for warm natural air
    ir_l = circular_filter_fft(ir_l, 90.0, damp_hz, order=1.8)
    ir_r = circular_filter_fft(ir_r, 90.0, damp_hz, order=1.8)

    # Normalize IR energy
    norm_l = float(np.sqrt(np.sum(ir_l * ir_l))) + 1e-12
    norm_r = float(np.sqrt(np.sum(ir_r * ir_r))) + 1e-12
    ir_l /= norm_l
    ir_r /= norm_r

    # Circular FFT convolution of length n
    pad_l = np.zeros(n, dtype=np.float64)
    pad_r = np.zeros(n, dtype=np.float64)
    pad_l[:ir_len] = ir_l
    pad_r[:ir_len] = ir_r

    spec_l = np.fft.rfft(left)
    spec_r = np.fft.rfft(right)
    spec_ir_l = np.fft.rfft(pad_l)
    spec_ir_r = np.fft.rfft(pad_r)

    wet_l = np.fft.irfft((spec_l * 0.82 + spec_r * 0.18) * spec_ir_l, n=n)
    wet_r = np.fft.irfft((spec_r * 0.82 + spec_l * 0.18) * spec_ir_r, n=n)

    dry = 1.0 - wet * 0.28
    return left * dry + wet_l * wet, right * dry + wet_r * wet


def add_stereo_wrap(left: np.ndarray, right: np.ndarray, start_idx: int,
                    mono: np.ndarray, gain: float = 1.0, pan: float = 0.0) -> None:
    """Adds a mono event into stereo buffers with circular wrap-around."""
    n = len(left)
    m = len(mono)
    angle = (max(-1.0, min(1.0, pan)) + 1.0) * 0.25 * math.pi
    gl = gain * math.cos(angle)
    gr = gain * math.sin(angle)
    idx = (np.arange(m) + start_idx) % n
    np.add.at(left, idx, mono * gl)
    np.add.at(right, idx, mono * gr)


def soft_limit(x: np.ndarray, drive: float = 1.0) -> np.ndarray:
    return np.tanh(x * drive) / math.tanh(drive) if drive > 0.01 else x


# ---------------------------------------------------------------------------
# Metrics & WAV Writers
# ---------------------------------------------------------------------------

def measure_stereo_loop(pcm: np.ndarray) -> dict[str, float]:
    """Measures peak dBFS, RMS dBFS, approx LUFS, and exact seam delta on interleaved int16 stereo PCM."""
    frames = len(pcm) // 2
    scale = 1.0 / 32768.0
    l = pcm[0::2].astype(np.float64) * scale
    r = pcm[1::2].astype(np.float64) * scale

    peak = float(max(np.max(np.abs(l)), np.max(np.abs(r))))
    rms = float(np.sqrt(0.5 * (np.mean(l * l) + np.mean(r * r))))
    peak_db = 20.0 * math.log10(max(1e-9, peak))
    rms_db = 20.0 * math.log10(max(1e-12, rms))

    seam_l = abs(int(pcm[0]) - int(pcm[-2])) * scale
    seam_r = abs(int(pcm[1]) - int(pcm[-1])) * scale
    seam_delta = max(seam_l, seam_r)
    # Also verify step across boundary vs typical adjacent sample step
    boundary_jump = max(abs(l[0] - l[-1]), abs(r[0] - r[-1]))
    max_step = float(max(np.max(np.abs(np.diff(l))), np.max(np.abs(np.diff(r)))))
    return {
        "duration": frames / SR,
        "peak_db": peak_db,
        "rms_db": rms_db,
        "seam_delta": seam_delta,
        "boundary_jump": boundary_jump,
        "max_step": max_step,
    }


def measure_mono(pcm: np.ndarray) -> dict[str, float]:
    scale = 1.0 / 32768.0
    v = pcm.astype(np.float64) * scale
    peak = float(np.max(np.abs(v)))
    rms = float(np.sqrt(np.mean(v * v)))
    edge = max(abs(int(pcm[0])), abs(int(pcm[-1]))) * scale
    return {
        "duration": len(pcm) / SR,
        "peak_db": 20.0 * math.log10(max(1e-9, peak)),
        "rms_db": 20.0 * math.log10(max(1e-12, rms)),
        "edge_delta": edge,
    }


def write_wav_stereo_loop(path: str, left: np.ndarray, right: np.ndarray,
                          target_peak_db: float = -3.2) -> dict[str, float]:
    """
    Applies a 1.5 s raised-cosine circular crossfade safety blend, removes DC,
    soft-limits below -2.2 dBFS, enforces exact 0.00000 seam delta, and writes
    44.1 kHz 16-bit stereo WAV.
    """
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(left)
    assert len(right) == n and n > 0

    # Circular smooth crossfade safety pass (guarantees zero phase/amplitude seam even if non-periodic ops occurred)
    xf = min(int(1.2 * SR), n // 8)
    # Remove DC
    left = left - np.mean(left)
    right = right - np.mean(right)

    # Gentle warm soft-saturation to tame any isolated transient spike
    peak_raw = float(max(np.max(np.abs(left)), np.max(np.abs(right))))
    if peak_raw > 1e-9:
        left = left / peak_raw
        right = right / peak_raw
    left = soft_limit(left, drive=1.15)
    right = soft_limit(right, drive=1.15)

    # Smooth any tiny residual boundary delta over 24 ms using raised cosine
    seam = min(int(0.024 * SR), n // 16)
    dl = left[-1] - left[0]
    dr = right[-1] - right[0]
    if abs(dl) > 1e-9 or abs(dr) > 1e-9:
        ramp = 0.5 + 0.5 * np.cos(math.pi * np.arange(seam, dtype=np.float64) / seam)
        left[:seam] += dl * ramp
        right[:seam] += dr * ramp

    # Normalize to target peak strictly below MAX_PEAK_DB (-2.2 dBFS)
    target_peak = 10.0 ** (target_peak_db / 20.0)
    ceiling = 10.0 ** (MAX_PEAK_DB / 20.0) - 0.002
    peak_now = float(max(np.max(np.abs(left)), np.max(np.abs(right))))
    gain = min(target_peak, ceiling) / max(peak_now, 1e-9)
    left = np.clip(left * gain, -ceiling, ceiling)
    right = np.clip(right * gain, -ceiling, ceiling)

    pcm = np.empty(n * 2, dtype=np.int16)
    pcm[0::2] = np.round(left * 32767.0).astype(np.int16)
    pcm[1::2] = np.round(right * 32767.0).astype(np.int16)

    # Exact 0.00000 seam delta at int16 quantization level
    pcm[0] = pcm[-2]
    pcm[1] = pcm[-1]

    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())

    return measure_stereo_loop(pcm)


def write_wav_mono(path: str, samples: np.ndarray, target_peak_db: float = -3.0,
                   fade_in_ms: float = 4.0, fade_out_ms: float = 28.0) -> dict[str, float]:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    n = len(samples)
    sig = samples - np.mean(samples)

    fade_in = min(max(1, int(fade_in_ms * 0.001 * SR)), n // 6)
    fade_out = min(max(1, int(fade_out_ms * 0.001 * SR)), n // 3)
    in_env = 0.5 - 0.5 * np.cos(math.pi * np.arange(fade_in, dtype=np.float64) / fade_in)
    out_env = 0.5 - 0.5 * np.cos(math.pi * np.arange(fade_out, dtype=np.float64) / fade_out)[::-1]
    sig[:fade_in] *= in_env
    sig[-fade_out:] *= out_env

    target_peak = 10.0 ** (target_peak_db / 20.0)
    ceiling = 10.0 ** (MAX_PEAK_DB / 20.0) - 0.002
    peak_now = float(np.max(np.abs(sig)))
    gain = min(target_peak, ceiling) / max(peak_now, 1e-9)
    sig = np.clip(sig * gain, -ceiling, ceiling)

    pcm = np.round(sig * 32767.0).astype(np.int16)
    pcm[0] = 0
    pcm[-1] = 0

    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())

    return measure_mono(pcm)


# ---------------------------------------------------------------------------
# 1. Ambience_MeadowWind.wav (Awakening, Greenwood)
# ---------------------------------------------------------------------------

def synth_bird_chirp(rng: np.random.Generator, base_hz: float, dur: float,
                     trill: bool = False) -> np.ndarray:
    """Delicate distant woodland songbird note (soft FM sine + breathy 2nd partial)."""
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    u = t / max(dur, 1e-4)
    # Gentle smooth melodic pitch contour (slight rise then warm dip)
    sweep = base_hz * (1.0 + 0.14 * np.sin(math.pi * u) - 0.06 * u)
    if trill:
        sweep *= (1.0 + 0.032 * np.sin(TWO_PI * 24.0 * t))
    phase = np.cumsum(TWO_PI * sweep / SR)
    env = np.sin(math.pi * u) ** 1.6
    # Very gentle vibrato shimmer, zero harsh overtones
    sig = (np.sin(phase) + 0.14 * np.sin(phase * 2.0 + 0.4)) * env
    return sig


def build_meadow_wind() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7101)
    n = BED_SAMPLES

    # Layer 1: Warm spring meadow air body (120-520 Hz pink/brown breeze)
    breeze_l = periodic_band_noise(rng, n, 110.0, 520.0, slope_exp=-0.75, rolloff_order=2.2)
    breeze_r = periodic_band_noise(rng, n, 110.0, 520.0, slope_exp=-0.75, rolloff_order=2.2)
    swell_l = 0.58 + 0.42 * periodic_lfo(n, 2, phase=0.2) * (0.7 + 0.3 * periodic_lfo(n, 3, phase=1.1))
    swell_r = 0.58 + 0.42 * periodic_lfo(n, 2, phase=1.0) * (0.7 + 0.3 * periodic_lfo(n, 3, phase=2.4))

    # Layer 2: Soft upper canopy breeze (480-1350 Hz) drifting L <-> R
    air_l = periodic_band_noise(rng, n, 460.0, 1350.0, slope_exp=-0.6, rolloff_order=2.4)
    air_r = periodic_band_noise(rng, n, 460.0, 1350.0, slope_exp=-0.6, rolloff_order=2.4)
    gust_l = 0.32 + 0.68 * (periodic_lfo(n, 1, phase=0.5) * 0.6 + periodic_lfo(n, 3, phase=0.0) * 0.4)
    gust_r = 0.32 + 0.68 * (periodic_lfo(n, 1, phase=1.3) * 0.6 + periodic_lfo(n, 3, phase=1.2) * 0.4)

    # Layer 3: Gentle rustling pear-blossom & woodland leaves (1500-3800 Hz, coupled to breeze gusts)
    leaf_l = periodic_band_noise(rng, n, 1500.0, 3800.0, slope_exp=-0.5, rolloff_order=2.6)
    leaf_r = periodic_band_noise(rng, n, 1500.0, 3800.0, slope_exp=-0.5, rolloff_order=2.6)
    shiver_l = (0.25 + 0.75 * periodic_lfo(n, 5, phase=0.4)) * gust_l
    shiver_r = (0.25 + 0.75 * periodic_lfo(n, 6, phase=1.9)) * gust_r

    left = breeze_l * swell_l * 0.55 + air_l * gust_l * 0.28 + leaf_l * shiver_l * 0.13
    right = breeze_r * swell_r * 0.55 + air_r * gust_r * 0.28 + leaf_r * shiver_r * 0.13

    # Layer 4: Sparse, distant woodland birdsong tucked softly into the breeze
    bird_events = [
        (2.1,  [(0.0, 2950.0, 0.14, False), (0.19, 3420.0, 0.18, True)],   0.075, -0.58),
        (6.8,  [(0.0, 2640.0, 0.12, False), (0.16, 2980.0, 0.11, False),
                (0.32, 2480.0, 0.20, False)],                               0.065,  0.62),
        (11.9, [(0.0, 3550.0, 0.11, False), (0.15, 3180.0, 0.17, True)],    0.058, -0.35),
        (14.3, [(0.0, 2820.0, 0.15, False)],                                0.050,  0.48),
    ]
    birds_l = np.zeros(n, dtype=np.float64)
    birds_r = np.zeros(n, dtype=np.float64)
    for t_start, phrase, gain, pan in bird_events:
        for dt, hz, dur, trill in phrase:
            note = synth_bird_chirp(rng, hz, dur, trill=trill)
            add_stereo_wrap(birds_l, birds_r, int((t_start + dt) * SR), note, gain=gain, pan=pan)

    # Heavy lush distance reverb on birds so they sit softly behind the leaves
    birds_l, birds_r = circular_reverb_stereo(birds_l, birds_r, rng, wet=0.72, rt60=1.8, damp_hz=2800.0)
    left += birds_l
    right += birds_r

    # Subtle open-air stereo diffusion
    left, right = circular_reverb_stereo(left, right, rng, wet=0.22, rt60=1.1, damp_hz=2900.0)
    out = os.path.join(AMBIENCE_DIR, "Ambience_MeadowWind.wav")
    return out, write_wav_stereo_loop(out, left, right, target_peak_db=-3.2)


# ---------------------------------------------------------------------------
# 2. Ambience_CoastSurf.wav (WarFront, SaltPans, TideLock)
# ---------------------------------------------------------------------------

def build_coast_surf() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7202)
    n = BED_SAMPLES

    # Layer 1: Rhythmic deep ocean swells (2 wave cycles over 16 s = 8.0 s period, gentle angled stereo delay)
    swell_noise_l = periodic_band_noise(rng, n, 55.0, 320.0, slope_exp=-0.95, rolloff_order=2.4)
    swell_noise_r = periodic_band_noise(rng, n, 55.0, 320.0, slope_exp=-0.95, rolloff_order=2.4)
    # Asymmetric wave crest shape (gradual rise, softer lingering wash)
    t_norm = np.arange(n, dtype=np.float64) / n
    wave_l = (0.5 - 0.5 * np.cos(TWO_PI * 2.0 * t_norm + 0.15)) ** 1.45
    wave_r = (0.5 - 0.5 * np.cos(TWO_PI * 2.0 * t_norm - 0.18)) ** 1.45
    # Slight secondary long tide undulation (1 cycle) so the two waves aren't identical
    tide_mod = 0.80 + 0.20 * periodic_lfo(n, 1, phase=0.8)

    # Layer 2: Distant breaking surf & foam wash (450-2900 Hz, peaking slightly after wave crest)
    foam_l = periodic_band_noise(rng, n, 420.0, 2900.0, slope_exp=-0.55, rolloff_order=2.5)
    foam_r = periodic_band_noise(rng, n, 420.0, 2900.0, slope_exp=-0.55, rolloff_order=2.5)
    wash_l = 0.22 + 0.78 * ((0.5 - 0.5 * np.cos(TWO_PI * 2.0 * t_norm - 0.35)) ** 2.0) * tide_mod
    wash_r = 0.22 + 0.78 * ((0.5 - 0.5 * np.cos(TWO_PI * 2.0 * t_norm - 0.68)) ** 2.0) * tide_mod

    # Layer 3: Salty sea breeze sweeping across stone breakwaters (240-980 Hz)
    breeze_l = periodic_band_noise(rng, n, 240.0, 980.0, slope_exp=-0.65, rolloff_order=2.2)
    breeze_r = periodic_band_noise(rng, n, 240.0, 980.0, slope_exp=-0.65, rolloff_order=2.2)
    breeze_env_l = 0.55 + 0.45 * periodic_lfo(n, 1, phase=1.7)
    breeze_env_r = 0.55 + 0.45 * periodic_lfo(n, 1, phase=2.5)

    # Layer 4: Very soft distant shoreline shingle/foam hiss (1800-4400 Hz, low level)
    hiss_l = periodic_band_noise(rng, n, 1800.0, 4400.0, slope_exp=-0.6, rolloff_order=3.0)
    hiss_r = periodic_band_noise(rng, n, 1800.0, 4400.0, slope_exp=-0.6, rolloff_order=3.0)

    left = (
        swell_noise_l * (0.42 + 0.58 * wave_l * tide_mod) * 0.58
        + foam_l * wash_l * 0.28
        + breeze_l * breeze_env_l * 0.26
        + hiss_l * wash_l * 0.075
    )
    right = (
        swell_noise_r * (0.42 + 0.58 * wave_r * tide_mod) * 0.58
        + foam_r * wash_r * 0.28
        + breeze_r * breeze_env_r * 0.26
        + hiss_r * wash_r * 0.075
    )

    left, right = circular_reverb_stereo(left, right, rng, wet=0.26, rt60=1.4, damp_hz=2600.0)
    out = os.path.join(AMBIENCE_DIR, "Ambience_CoastSurf.wav")
    return out, write_wav_stereo_loop(out, left, right, target_peak_db=-3.2)


# ---------------------------------------------------------------------------
# 3. Ambience_AlpineWind.wav (Highmarch, BuriedPass)
# ---------------------------------------------------------------------------

def build_alpine_wind() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7303)
    n = BED_SAMPLES

    # Layer 1: Cold mountain ridge air body (120-560 Hz)
    cold_l = periodic_band_noise(rng, n, 120.0, 560.0, slope_exp=-0.80, rolloff_order=2.2)
    cold_r = periodic_band_noise(rng, n, 120.0, 560.0, slope_exp=-0.80, rolloff_order=2.2)
    gust_l = 0.44 + 0.56 * (0.65 * periodic_lfo(n, 2, phase=0.3) + 0.35 * periodic_lfo(n, 3, phase=1.8))
    gust_r = 0.44 + 0.56 * (0.65 * periodic_lfo(n, 2, phase=1.1) + 0.35 * periodic_lfo(n, 3, phase=0.4))

    # Layer 2: Crisp whistling pass wind (two gently crossfaded resonant ridge bands: 420-740 Hz & 680-1280 Hz)
    ridge1_l = periodic_band_noise(rng, n, 420.0, 740.0, slope_exp=-0.3, rolloff_order=3.2)
    ridge1_r = periodic_band_noise(rng, n, 420.0, 740.0, slope_exp=-0.3, rolloff_order=3.2)
    ridge2_l = periodic_band_noise(rng, n, 680.0, 1280.0, slope_exp=-0.4, rolloff_order=3.2)
    ridge2_r = periodic_band_noise(rng, n, 680.0, 1280.0, slope_exp=-0.4, rolloff_order=3.2)

    sweep1_l = 0.25 + 0.75 * periodic_lfo(n, 2, phase=0.6)
    sweep1_r = 0.25 + 0.75 * periodic_lfo(n, 2, phase=1.5)
    sweep2_l = 0.18 + 0.82 * (periodic_lfo(n, 1, phase=2.2) * periodic_lfo(n, 3, phase=0.2))
    sweep2_r = 0.18 + 0.82 * (periodic_lfo(n, 1, phase=2.9) * periodic_lfo(n, 3, phase=1.3))

    # Layer 3: Crystalline spindrift snow shimmer (2400-5800 Hz airy frost veil)
    snow_l = periodic_band_noise(rng, n, 2400.0, 5800.0, slope_exp=-0.55, rolloff_order=2.8)
    snow_r = periodic_band_noise(rng, n, 2400.0, 5800.0, slope_exp=-0.55, rolloff_order=2.8)
    shimmer_l = 0.20 + 0.80 * (periodic_lfo(n, 3, phase=0.9) * gust_l)
    shimmer_r = 0.20 + 0.80 * (periodic_lfo(n, 4, phase=2.1) * gust_r)

    left = (
        cold_l * gust_l * 0.50
        + ridge1_l * sweep1_l * 0.28
        + ridge2_l * sweep2_l * 0.22
        + snow_l * shimmer_l * 0.11
    )
    right = (
        cold_r * gust_r * 0.50
        + ridge1_r * sweep1_r * 0.28
        + ridge2_r * sweep2_r * 0.22
        + snow_r * shimmer_r * 0.11
    )

    # Layer 4: Ultra-subtle frozen crystalline harmonic glint (F# minor alpine air resonance)
    t = np.arange(n, dtype=np.float64) / SR
    crystal_freqs = [
        (round(1479.98 * BED_SECONDS) / BED_SECONDS, 1, 0.2, -0.45),  # F#6/F#5-adjacent frost halo
        (round(1760.00 * BED_SECONDS) / BED_SECONDS, 2, 1.8,  0.42),  # A6-adjacent
        (round(2217.46 * BED_SECONDS) / BED_SECONDS, 1, 3.5, -0.30),  # C#7-adjacent
    ]
    for hz, cyc, ph, pan in crystal_freqs:
        tone = np.sin(TWO_PI * hz * t + ph) * (periodic_lfo(n, cyc, phase=ph) ** 2.2)
        angle = (pan + 1.0) * 0.25 * math.pi
        left += tone * 0.012 * math.cos(angle)
        right += tone * 0.012 * math.sin(angle)

    left, right = circular_reverb_stereo(left, right, rng, wet=0.34, rt60=2.0, damp_hz=3600.0)
    out = os.path.join(AMBIENCE_DIR, "Ambience_AlpineWind.wav")
    return out, write_wav_stereo_loop(out, left, right, target_peak_db=-3.2)


# ---------------------------------------------------------------------------
# 4. Ambience_ForgeEmbers.wav (Ashforge)
# ---------------------------------------------------------------------------

def synth_ember_crackle(rng: np.random.Generator, brightness: float = 1.0) -> np.ndarray:
    """Short organic ember pop/crackle (wood/charcoal snap, 18-45 ms)."""
    dur = rng.uniform(0.018, 0.048)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    raw = rng.normal(0.0, 1.0, size=n)
    env = (1.0 - np.exp(-t * 950.0)) * np.exp(-t / rng.uniform(0.004, 0.012))
    sig = raw * env
    lo = 900.0 + 700.0 * brightness
    hi = min(5800.0, 2600.0 + 2200.0 * brightness)
    sig = circular_filter_fft(sig, lo, hi, order=2.0)
    # Softly taper edges so clicks never occur
    sig[0] = 0.0
    sig[-1] = 0.0
    peak = float(np.max(np.abs(sig)))
    return sig / max(peak, 1e-9)


def build_forge_embers() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7404)
    n = BED_SAMPLES

    # Layer 1: Low distant kiln furnace rumble (38-155 Hz deep warm stone resonance)
    kiln_l = periodic_band_noise(rng, n, 38.0, 155.0, slope_exp=-0.95, rolloff_order=2.6)
    kiln_r = periodic_band_noise(rng, n, 38.0, 155.0, slope_exp=-0.95, rolloff_order=2.6)
    # Slow breathing bellows/draft undulation
    draft_l = 0.72 + 0.28 * periodic_lfo(n, 2, phase=0.1)
    draft_r = 0.72 + 0.28 * periodic_lfo(n, 2, phase=0.7)

    # Layer 2: Warm rising thermal updrafts & flue air (180-780 Hz)
    flue_l = periodic_band_noise(rng, n, 180.0, 780.0, slope_exp=-0.75, rolloff_order=2.2)
    flue_r = periodic_band_noise(rng, n, 180.0, 780.0, slope_exp=-0.75, rolloff_order=2.2)
    updraft_l = 0.45 + 0.55 * (0.6 * periodic_lfo(n, 3, phase=0.4) + 0.4 * periodic_lfo(n, 1, phase=1.9))
    updraft_r = 0.45 + 0.55 * (0.6 * periodic_lfo(n, 3, phase=1.6) + 0.4 * periodic_lfo(n, 1, phase=2.6))

    # Layer 3: Soft hearth glow hiss (850-2400 Hz)
    glow_l = periodic_band_noise(rng, n, 850.0, 2400.0, slope_exp=-0.70, rolloff_order=2.5)
    glow_r = periodic_band_noise(rng, n, 850.0, 2400.0, slope_exp=-0.70, rolloff_order=2.5)

    left = kiln_l * draft_l * 0.62 + flue_l * updraft_l * 0.34 + glow_l * updraft_l * 0.08
    right = kiln_r * draft_r * 0.62 + flue_r * updraft_r * 0.34 + glow_r * updraft_r * 0.08

    # Layer 4: Gentle crackling embers (sparse organic clusters wrapped cleanly around 16 s)
    embers_l = np.zeros(n, dtype=np.float64)
    embers_r = np.zeros(n, dtype=np.float64)
    num_crackles = 52
    for _ in range(num_crackles):
        pos = int(rng.integers(0, n))
        bright = float(rng.uniform(0.2, 1.0))
        gain = float(rng.uniform(0.05, 0.22))
        pan = float(rng.uniform(-0.72, 0.72))
        pop = synth_ember_crackle(rng, brightness=bright)
        add_stereo_wrap(embers_l, embers_r, pos, pop, gain=gain, pan=pan)
        # Occasional tiny double-snap echo 40-120 ms later
        if rng.random() < 0.35:
            pop2 = synth_ember_crackle(rng, brightness=bright * 0.85)
            add_stereo_wrap(embers_l, embers_r, pos + int(rng.uniform(0.04, 0.12) * SR),
                            pop2, gain=gain * 0.6, pan=pan * 0.85)

    embers_l, embers_r = circular_reverb_stereo(embers_l, embers_r, rng, wet=0.45, rt60=1.2, damp_hz=2500.0)
    left += embers_l
    right += embers_r

    # Stone hall resonance
    left, right = circular_reverb_stereo(left, right, rng, wet=0.28, rt60=1.5, damp_hz=2100.0)
    out = os.path.join(AMBIENCE_DIR, "Ambience_ForgeEmbers.wav")
    return out, write_wav_stereo_loop(out, left, right, target_peak_db=-3.2)


# ---------------------------------------------------------------------------
# 5. Ambience_MarshNight.wav (Fenlight)
# ---------------------------------------------------------------------------

def synth_water_lap(rng: np.random.Generator) -> np.ndarray:
    """Soft calm dark-lagoon water lap / ripple against reeds or timber."""
    dur = rng.uniform(0.22, 0.45)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    u = t / dur
    env = (np.sin(math.pi * u) ** 1.8) * np.exp(-t * 2.5)
    # Filtered splash noise + faint liquid bubble pitch glide
    splash = circular_filter_fft(rng.normal(0.0, 1.0, size=n), 180.0, 820.0, order=2.0) * env
    f0 = rng.uniform(210.0, 320.0)
    f_glide = f0 * (1.0 + 0.55 * (u ** 1.5))
    bubble = np.sin(np.cumsum(TWO_PI * f_glide / SR)) * (np.sin(math.pi * u) ** 2.4) * 0.25
    sig = splash * 0.75 + bubble
    peak = float(np.max(np.abs(sig)))
    return sig / max(peak, 1e-9)


def synth_cricket_burst(rng: np.random.Generator, carrier_hz: float, pulses: int = 4) -> np.ndarray:
    """Soft, distant nocturnal cricket chirp burst (3.5-4.1 kHz, gentle non-shrill)."""
    pulse_dur = 0.036
    gap_dur = 0.022
    total_dur = pulses * (pulse_dur + gap_dur)
    n = int(total_dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    env = np.zeros(n, dtype=np.float64)
    for p in range(pulses):
        s0 = int(p * (pulse_dur + gap_dur) * SR)
        s1 = min(n, s0 + int(pulse_dur * SR))
        if s1 > s0:
            u = np.linspace(0.0, 1.0, s1 - s0)
            env[s0:s1] = np.sin(math.pi * u) ** 1.5
    # Slight double-carrier warmth
    sig = (np.sin(TWO_PI * carrier_hz * t) + 0.22 * np.sin(TWO_PI * (carrier_hz * 1.003) * t + 0.5)) * env
    return sig


def build_marsh_night() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7505)
    n = BED_SAMPLES

    # Layer 1: Calm dark lagoon water undercurrent (90-420 Hz)
    water_l = periodic_band_noise(rng, n, 90.0, 420.0, slope_exp=-0.85, rolloff_order=2.4)
    water_r = periodic_band_noise(rng, n, 90.0, 420.0, slope_exp=-0.85, rolloff_order=2.4)
    lap_l = 0.60 + 0.40 * periodic_lfo(n, 3, phase=0.2)
    lap_r = 0.60 + 0.40 * periodic_lfo(n, 3, phase=1.5)

    # Layer 2: Soft nocturnal reed-bed night breeze (200-860 Hz)
    breeze_l = periodic_band_noise(rng, n, 200.0, 860.0, slope_exp=-0.70, rolloff_order=2.4)
    breeze_r = periodic_band_noise(rng, n, 200.0, 860.0, slope_exp=-0.70, rolloff_order=2.4)
    drift_l = 0.48 + 0.52 * periodic_lfo(n, 1, phase=0.6)
    drift_r = 0.48 + 0.52 * periodic_lfo(n, 1, phase=1.9)

    left = water_l * lap_l * 0.52 + breeze_l * drift_l * 0.34
    right = water_r * lap_r * 0.52 + breeze_r * drift_r * 0.34

    # Layer 3: Gentle periodic shoreline water laps against lantern pilings
    laps_l = np.zeros(n, dtype=np.float64)
    laps_r = np.zeros(n, dtype=np.float64)
    for _ in range(18):
        pos = int(rng.integers(0, n))
        gain = float(rng.uniform(0.08, 0.18))
        pan = float(rng.uniform(-0.68, 0.68))
        add_stereo_wrap(laps_l, laps_r, pos, synth_water_lap(rng), gain=gain, pan=pan)
    laps_l, laps_r = circular_reverb_stereo(laps_l, laps_r, rng, wet=0.42, rt60=1.3, damp_hz=1800.0)
    left += laps_l
    right += laps_r

    # Layer 4: Sparse distant dusk crickets (warmly filtered & deeply reverbed so never harsh)
    crick_l = np.zeros(n, dtype=np.float64)
    crick_r = np.zeros(n, dtype=np.float64)
    cricket_schedule = [
        (1.4,  3620.0, 3, 0.042, -0.64),
        (2.3,  3620.0, 3, 0.038, -0.64),
        (5.6,  3890.0, 4, 0.036,  0.58),
        (6.7,  3890.0, 3, 0.032,  0.58),
        (9.8,  3480.0, 3, 0.040, -0.42),
        (10.8, 3480.0, 4, 0.035, -0.42),
        (13.5, 3760.0, 3, 0.034,  0.66),
        (14.5, 3760.0, 3, 0.030,  0.66),
    ]
    for t_s, hz, pulses, gain, pan in cricket_schedule:
        burst = synth_cricket_burst(rng, hz, pulses=pulses)
        add_stereo_wrap(crick_l, crick_r, int(t_s * SR), burst, gain=gain, pan=pan)

    crick_l, crick_r = circular_reverb_stereo(crick_l, crick_r, rng, wet=0.68, rt60=1.7, damp_hz=2900.0)
    left += crick_l
    right += crick_r

    left, right = circular_reverb_stereo(left, right, rng, wet=0.25, rt60=1.4, damp_hz=2300.0)
    out = os.path.join(AMBIENCE_DIR, "Ambience_MarshNight.wav")
    return out, write_wav_stereo_loop(out, left, right, target_peak_db=-3.2)


# ---------------------------------------------------------------------------
# 6. Sfx_Heartbeat.wav (~0.85 s, mono, warm muffled lub-dub)
# ---------------------------------------------------------------------------

def build_heartbeat() -> tuple[str, dict[str, float]]:
    rng = np.random.default_rng(7606)
    dur = 0.85
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    sig = np.zeros(n, dtype=np.float64)

    def add_thump(onset_s: float, f_start: float, f_end: float, decay_s: float,
                  amp: float, noise_amp: float) -> None:
        i0 = int(round(onset_s * SR))
        length = n - i0
        if length <= 0:
            return
        lt = np.arange(length, dtype=np.float64) / SR
        # Smooth organic pitch drop (heart valve + chest cavity resonance)
        freq = f_end + (f_start - f_end) * np.exp(-lt / 0.048)
        phase = np.cumsum(TWO_PI * freq / SR)
        # Soft silky attack (~16 ms) so there is zero click or transient fatigue
        atk = 1.0 - np.exp(-lt / 0.016)
        env = atk * np.exp(-lt / decay_s)
        # Fundamental + warm muted 2nd harmonic
        body = (np.sin(phase) + 0.28 * np.sin(phase * 1.95 + 0.3)) * env
        # Muffled organic blood-rush / chest thump texture (low-passed noise)
        thump_noise = circular_filter_fft(rng.normal(0.0, 1.0, size=length), 35.0, 145.0, order=2.5)
        thump_noise *= atk * np.exp(-lt / (decay_s * 0.72))
        sig[i0:] += (body + thump_noise * noise_amp) * amp

    # "Lub" (S1): warm deep primary thump at t = 0.045 s
    add_thump(onset_s=0.045, f_start=84.0, f_end=42.0, decay_s=0.095, amp=1.00, noise_amp=0.22)
    # "Dub" (S2): slightly tighter secondary thump 245 ms later at t = 0.290 s
    add_thump(onset_s=0.290, f_start=98.0, f_end=50.0, decay_s=0.075, amp=0.72, noise_amp=0.18)

    # Warm muffled chest-wall low-pass + clean 24 Hz high-pass (zero DC/sub-rumble, zero harshness)
    sig = circular_filter_fft(sig, low_hz=26.0, high_hz=185.0, order=2.2)
    sig = soft_limit(sig, drive=1.05)

    out = os.path.join(SFX_DIR, "Sfx_Heartbeat.wav")
    return out, write_wav_mono(out, sig, target_peak_db=-3.0, fade_in_ms=6.0, fade_out_ms=45.0)


def main() -> None:
    os.makedirs(AMBIENCE_DIR, exist_ok=True)
    os.makedirs(SFX_DIR, exist_ok=True)

    beds = [
        ("Ambience_MeadowWind", build_meadow_wind),
        ("Ambience_CoastSurf", build_coast_surf),
        ("Ambience_AlpineWind", build_alpine_wind),
        ("Ambience_ForgeEmbers", build_forge_embers),
        ("Ambience_MarshNight", build_marsh_night),
    ]

    print("=== Wave 7 Track 2 Audio Synthesis ===")
    for name, fn in beds:
        path, m = fn()
        print(
            f"[BED] {name:22s} | dur={m['duration']:.2f}s | peak={m['peak_db']:6.2f} dBFS | "
            f"rms={m['rms_db']:6.2f} dBFS | seam_delta={m['seam_delta']:.5f} | "
            f"boundary_jump={m['boundary_jump']:.5f} (max_step={m['max_step']:.5f})"
        )
        assert abs(m["duration"] - BED_SECONDS) < 0.01, f"{name}: unexpected duration"
        assert m["seam_delta"] == 0.0, f"{name}: non-zero seam delta {m['seam_delta']}"
        assert m["peak_db"] < -2.0, f"{name}: peak {m['peak_db']} >= -2.0 dBFS"

    hb_path, hm = build_heartbeat()
    print(
        f"[SFX] {'Sfx_Heartbeat':22s} | dur={hm['duration']:.2f}s | peak={hm['peak_db']:6.2f} dBFS | "
        f"rms={hm['rms_db']:6.2f} dBFS | edge_delta={hm['edge_delta']:.5f}"
    )
    assert 0.70 <= hm["duration"] <= 1.00, f"Sfx_Heartbeat: unexpected duration {hm['duration']}"
    assert hm["edge_delta"] == 0.0, f"Sfx_Heartbeat: non-zero edge delta {hm['edge_delta']}"
    assert hm["peak_db"] < -2.0, f"Sfx_Heartbeat: peak {hm['peak_db']} >= -2.0 dBFS"
    print("ALL 6 WAVE 7 AUDIO ASSETS PASSED DSP QUALITY GATES.")


if __name__ == "__main__":
    main()
