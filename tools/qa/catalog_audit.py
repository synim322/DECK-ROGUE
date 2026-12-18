#!/usr/bin/env python3
"""Independent QA of the playable three-stem catalog, not a Unity or listening test.

Python 3 + NumPy + SciPy + FFmpeg. Run from any checkout with --root; compare to
previous sources with --baseline. The clipping bound covers any dry crossfader
and bar offset. Similarity and seam outliers are review candidates, not ratings.
"""
from __future__ import annotations

import argparse
import collections
from concurrent.futures import ThreadPoolExecutor
import hashlib
import itertools
import json
from pathlib import Path
import re
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import resample_poly

FS = 48_000
BEAT = FS // 2
BAR = BEAT * 4
N = BAR * 8
ROLES = ('low', 'perc', 'music')
CATALOG = re.compile(r'Record\(\s*"(track_[^"]+)"\s*,\s*"([^"]*)"\s*,\s*"([^"]*)"\s*,\s*\d+\s*,\s*"[^"]*"\s*,\s*"([^"]+)"')
RANGE_HZ = (25, 45, 70, 105, 140, 240, 450, 900, 1700, 3300, 6500, 12000, 24000)
LOOPS = 'DJ/Assets/_Game/Audio/Resources/TestLoops'
PRESERVED_PRESSINGS = {'neon_pulse', 'bass_reactor', 'warehouse_line', 'signal_carrier'}


def parse_catalog(root: Path):
    p = root / 'DJ/Assets/_Game/Core/Audio/TrackLibrary.cs'
    return CATALOG.findall(p.read_text(encoding='utf-8-sig'))


def read_wav(path: Path):
    with wave.open(str(path), 'rb') as w:
        fmt = (w.getframerate(), w.getnframes(), w.getsampwidth(), w.getnchannels())
        if fmt[:3] != (FS, N, 2) or fmt[3] not in (1, 2):
            raise ValueError(f'{path.name}: expected 16 sec/48kHz/16-bit PCM, got {fmt}')
        raw = w.readframes(N)
    arr = np.frombuffer(raw, '<i2').astype('float32').reshape(-1, fmt[3]) / 32768.
    return arr, hashlib.sha256(raw).hexdigest()


def rms(x):
    return float(np.sqrt(np.mean(np.square(x, dtype=np.float64))))


def db(value):
    return round(20 * np.log10(max(1.e-12, value)), 3)


def spectral(x):
    # Integration over all 16 seconds; trim metric is also measured on the real sum.
    halfbin = 3840
    z = x.astype('float32', copy=False).reshape(-1, halfbin, x.shape[-1])
    w = np.hanning(halfbin).astype('float32')[None, :, None]
    energy = np.mean(np.square(np.abs(np.fft.rfft(z * w, axis=1))), axis=(0, 2))
    freq = np.fft.rfftfreq(halfbin, 1 / FS)
    bands = np.array([np.sum(energy[(freq >= lo) & (freq < hi)]) for lo, hi in zip(RANGE_HZ, RANGE_HZ[1:])])
    return bands


def loudness(x):
    # Broadcast the mono stems into both channels, as in the actual game program.
    x = np.broadcast_to(x, (len(x), 2)).astype('<f4').tobytes()
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-threads', '1', '-f', 'f32le', '-ar', str(FS),
                        '-ac', '2', '-i', '-', '-af', 'ebur128=peak=true', '-f', 'null', '-'],
                       input=x, capture_output=True, check=True)
    txt = r.stderr.decode().split('Summary:')[-1]
    return (float(re.search(r'I:\s+(-?[.\d]+) LUFS', txt)[1]),
            float(re.search(r'Peak:\s+(-?[.\d]+) dBFS', txt)[1]))


def seam_check(x):
    # TickLoop can repeat any aligned 1/2/4-bar slice. Compare exactly the samples
    # it joins (not just offset 0). This does not model runtime scheduling drift.
    seams = []
    for bars in (1, 2, 4, 8):
        for start in range(0, 8, bars):
            before = (start + bars) * BAR - 1
            after = start * BAR
            jump = float(np.max(np.abs(x[before] - x[after])))
            if jump >= .010:
                seams.append((round(jump, 4), bars, start + 1))
    return sorted(seams, reverse=True)


def rhythm(x):
    # RMS and positive transient flux at sixteenth-note resolution; do not infer
    # tempo from a reference grid that every composer intentionally shares.
    blk = x.reshape(128, BEAT // 4, x.shape[-1])
    envelope = np.sqrt(np.mean(np.square(blk), axis=(1, 2))).astype('float32')
    attack = np.maximum(0., envelope - np.roll(envelope, 1))
    if np.max(attack) > 0:
        attack /= np.max(attack)
    mask = attack.reshape(8, 16) >= .35
    return envelope, mask


def role_signature(x):
    # Six kHz is plenty to expose gain-only copies; keep a high-frequency
    # signed-difference feature to avoid weak correlations solely from common sub.
    mono = x.mean(axis=1)
    down = resample_poly(mono, 1, 8).astype('float32')
    down -= down.mean()
    energy = np.linalg.norm(down)
    return down / max(1e-10, energy)


def track_measure(row, root, baseline):
    tid, title, genre, key = row
    errors, warnings, signatures, hashes, measured, layers = [], [], {}, {}, {}, []
    for role in ROLES:
        stem = f'{key}_{role}'
        wav = root / LOOPS / f'{stem}.wav'
        asset = Path(str(wav) + '.meta')
        x, digest = read_wav(wav)
        energy = rms(x)
        peak = float(np.max(np.abs(x)))
        meta = asset.read_text(encoding='utf-8-sig')
        force_mono = bool(re.search(r'^\s*forceToMono:\s*1\s*$', meta, re.M))
        normalize = bool(re.search(r'^\s*normalize:\s*1\s*$', meta, re.M))
        if (role != 'music' and x.shape[1] != 1) or (x.shape[1] == 2 and force_mono):
            errors.append(f'{stem}: incompatible channel count or forced downmix')
        if peak >= .999 or energy < .001:
            errors.append(f'{stem}: clipped or silent ({peak:.4f}, {energy:.4f})')
        if normalize and baseline:
            warnings.append(f'{stem}: Unity asset normalization enabled; PCM loudness not runtime guarantee')
        seam = seam_check(x)
        if any(value > .024 and bars == 8 for value, bars, start in seam):
            errors.append(f'{stem}: audible-risk jump across the main loop')
        if seam and seam[0][0] > .04:
            warnings.append(f'{stem}: potential short-loop click in {seam[0][1]} bar loop at bar {seam[0][2]} ({db(seam[0][0]):.1f} dBFS step)')
        f = spectral(x)
        sub = float(np.sum(f[:4]) / max(1e-14, np.sum(f)))
        if role == 'low' and sub < .45:
            warnings.append(f'{stem}: only {sub:.1%} of stem power is below 140 Hz')
        if role == 'perc' and sub > .35:
            warnings.append(f'{stem}: {sub:.1%} of PERC power below 140 Hz; inspect bass isolation')
        hashes[role] = digest
        signatures[role] = role_signature(x)
        measured[role] = {'channels': x.shape[1], 'rms_dbfs': db(energy), 'peak_dbfs': db(peak),
                          'sub_power_fraction': round(sub, 3), 'worst_aligned_seams': seam[:3],
                          'authored_layout_and_gain': not (force_mono or normalize)}
        if x.shape[1] == 2:
            measured[role]['side_rms_dbfs'] = db(rms((x[:, 0] - x[:, 1]) / 2.))
        if baseline:
            prev = baseline / LOOPS / wav.name
            if prev.is_file():
                previous_pcm, old_hash = read_wav(prev)
                measured[role]['different_from_previous_pcm'] = old_hash != digest
                if key in PRESERVED_PRESSINGS:
                    measured[role]['previous_arrangement_correlation'] = round(float(signatures[role] @ role_signature(previous_pcm)), 7)
        layers.append(x)
    mix = sum(layers)
    cut = layers[1] + layers[2]
    luf, true_peak = loudness(mix)
    peak = float(np.max(np.abs(mix)))
    pow_full, pow_cut = np.sum(spectral(mix)[:4]), np.sum(spectral(cut)[:4])
    delta = round(float(10 * np.log10(max(1.e-14, pow_full) / max(1.e-14, pow_cut))), 2)
    if delta < 6.:
        errors.append(f'{key}: LOW kill removes only {delta:.1f} dB of sub-140 Hz power')
    if true_peak >= -.1:
        errors.append(f'{key}: master has insufficient true-peak headroom ({true_peak:.1f} dBTP)')
    if peak >= .999:
        errors.append(f'{key}: clipped master')
    _, persig = rhythm(layers[1])
    bar_rms = [round(rms(mix[i:i + BAR]), 4) for i in range(0, N, BAR)]
    if max(bar_rms) / max(1.e-8, min(bar_rms)) < 1.08:
        warnings.append(f'{key}: little macro RMS dynamics; audition intro, break and return')
    signatures['mix'] = role_signature(mix)
    result = {'id': tid, 'name': title, 'genre': genre, 'lufs': luf, 'true_peak_dbtp': true_peak,
              'dry_sample_peak': round(peak, 6), 'raw_peak_bound': peak, 'sub_drop_db': delta,
              'bar_rms': bar_rms, 'perc_onset_grid': [''.join('x' if k else '.' for k in bar) for bar in persig],
              'stems': measured}
    return key, result, signatures, hashes, errors, warnings


def compare_content(tracks, by_role, hashes, errors, warnings):
    keys = list(tracks)
    identical = []
    for role in ROLES:
        g = collections.defaultdict(list)
        for k in keys:
            g[hashes[k][role]].append(k)
        for ids in g.values():
            if len(ids) > 1:
                identical.append({'role': role, 'records': ids})
                errors.append(f'Byte-identical PCM in {role} on {", ".join(ids)}')
    similarity = {}
    for role in (*ROLES, 'mix'):
        z = np.stack([by_role[k][role] for k in keys])
        # Alignment across integer beats: shared tempo permits this relatively
        # tight invariant, rather than calling every four-on-floor beat a clone.
        corr = np.zeros((len(keys), len(keys)), dtype='float32')
        for beat in (0, 1, 2, 3, 4, 8, 12, 16):
            d = z if beat == 0 else np.roll(z, beat * BEAT // 8, axis=1)
            c = np.abs(z @ d.T)
            np.maximum(corr, c, out=corr)
            np.maximum(corr, c.T, out=corr)
        pairs = sorted(((float(corr[i, j]), keys[i], keys[j]) for i in range(len(keys)) for j in range(i)), reverse=True)
        similarity[role] = [{'correlation': round(c, 4), 'records': [a, b]} for c, a, b in pairs[:12]]
        if role in ('music', 'mix'):
            for c, a, b in pairs:
                if c >= .97:
                    errors.append(f'{a} and {b}: {role} audible waveform near-duplicate ({c:.3f})')
        elif pairs and pairs[0][0] >= .95:
            warnings.append(f'{role}: audition repeated acoustic pattern {pairs[0][1]} / {pairs[0][2]} ({pairs[0][0]:.3f})')
    return identical, similarity


def crossfade_headroom(tracks, root, errors):
    # For equal-power gains a²+b²=1, Cauchy-Schwarz bounds the sum using only
    # each track's measured peak. This covers any bar phase and fader position.
    bounds = sorted(((float(np.hypot(a['raw_peak_bound'], b['raw_peak_bound'])), ka, kb)
                     for (ka, a), (kb, b) in itertools.combinations(tracks.items(), 2)), reverse=True)
    observed = []
    # Exact calculation on 12 riskiest pairs, at three offsets. When a bound is
    # >= full scale, enumerate all aligned loop offsets for that pair.
    pairs = [p for i, p in enumerate(bounds) if i < 12 or p[0] >= 1.]
    for bound, ka, kb in pairs:
        def program(key):
            mix = sum(read_wav(root / LOOPS / f'{key}_{role}.wav')[0] for role in ROLES)
            return np.broadcast_to(mix, (N, 2))
        a, b = program(ka), program(kb)
        p = 0.; actual_fader = 0.; actual_shift = 0
        for i in (range(8) if bound >= 1. else (0, 1, 4)):
            b2 = b if i == 0 else np.roll(b, i * BAR, axis=0)
            # Worst equal-power amplitude at *any* angle at a sample has closed
            # form, including opposite signs where a fader end is worst.
            mask = (a * b2) >= 0.
            worst = np.where(mask, np.hypot(a, b2), np.maximum(np.abs(a), np.abs(b2)))
            k = np.unravel_index(worst.argmax(), worst.shape)
            if float(worst[k]) > p:
                p, actual_shift = float(worst[k]), i
                actual_fader = float(np.arctan2(abs(b2[k]), abs(a[k])) * 2. / np.pi) if mask[k] else float(abs(a[k]) < abs(b2[k]))
        if p >= 1.:
            errors.append(f'Clipping dry equal-power blend: {ka} / {kb}, shift {actual_shift} bars, full-scale {p:.4f}')
        observed.append({'records': [ka, kb], 'dry_peak_bound': round(bound, 6), 'sample_peak': round(p, 6),
                         'fader_at_peak': round(actual_fader, 4), 'B_bar_offset_at_peak': actual_shift})
    return {'pairs_analytic': len(bounds), 'pairs_guaranteed_dry_headroom_any_offset': sum(int(p[0] < 1.) for p in bounds),
            'worst_dry_bound': round(bounds[0][0], 6), 'exact_sample_risk_pairs': observed}


def run(root, baseline, jobs, require_new):
    errors, warnings, tracks, signatures, hashes = [], [], {}, {}, {}
    cat = parse_catalog(root)
    if len(cat) != 60 or len({p[0] for p in cat}) != 60 or len({p[3] for p in cat}) != 60:
        errors.append(f'Expected 60 unique playable catalog keys; got {len(cat)} / {len({p[3] for p in cat})}')
    with ThreadPoolExecutor(max_workers=jobs) as pool:
        for k, item, sig, st, bad, warn in pool.map(lambda row: track_measure(row, root, baseline), cat):
            errors.extend(bad); warnings.extend(warn); tracks[k] = item; signatures[k] = sig; hashes[k] = st
    duplicates, correlations = compare_content(tracks, signatures, hashes, errors, warnings)
    overlap = crossfade_headroom(tracks, root, errors)
    luf = np.array([x['lufs'] for x in tracks.values()])
    median = float(np.median(luf)); spread = [float(np.min(luf)), round(median, 2), float(np.max(luf))]
    outliers = [k for k, tr in tracks.items() if abs(tr['lufs'] - median) > 3.]
    if outliers:
        errors.append('Master loudness differs by more than 3 LU from catalog median: ' + ', '.join(outliers))
    rel = {}
    if baseline:
        retained = [k for k, tr in tracks.items() if not any(t.get('different_from_previous_pcm') for t in tr['stems'].values())]
        all_changed = [k for k, tr in tracks.items() if all(t.get('different_from_previous_pcm') for t in tr['stems'].values())]
        partly = sorted(set(tracks) - set(all_changed) - set(retained))
        rel = {'fully_replaced': all_changed, 'unchanged': retained, 'partly_replaced': partly}
        anchors = {k: min(t.get('previous_arrangement_correlation', 0.) for t in tr['stems'].values())
                   for k, tr in tracks.items() if k in PRESERVED_PRESSINGS}
        rel['preserved_arrangements_min_correlation'] = anchors
        if require_new and (len(set(all_changed) - PRESERVED_PRESSINGS) != 56 or len(anchors) != 4 or min(anchors.values()) < .995):
            errors.append('Expected 56 fully replaced arrangements and four original arrangements preserved (minor seam correction allowed)')
        if require_new:
            for k, tr in tracks.items():
                if any(not t['authored_layout_and_gain'] for t in tr['stems'].values()):
                    errors.append(f'{k}: runtime import does not preserve generated per-stem level/layout')
    genre_groups = collections.defaultdict(list)
    for key, t in tracks.items():
        genre_groups[t['genre']].append(t)
    distinct_grids = len({tuple(t['perc_onset_grid']) for t in tracks.values()})
    return {'rhythm_diagnostics': {'distinct_perc_onset_grids': distinct_grids, 'genres': {k: len(v) for k,v in sorted(genre_groups.items())}},
            'records': len(cat), 'expected_stems': 3*len(cat),
            'master_lufs_min_median_max': spread, 'bass_kill_min_db': min(x['sub_drop_db'] for x in tracks.values()),
            'catalog_change': rel, 'duplicate_pcm': duplicates, 'pair_correlation_candidates': correlations,
            'headroom': overlap, 'errors': errors, 'warnings': warnings, 'tracks': tracks}


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--root', type=Path, default=Path(__file__).resolve().parents[2]); ap.add_argument('--baseline', type=Path)
    ap.add_argument('--json', type=Path); ap.add_argument('--jobs', type=int, default=4)
    ap.add_argument('--require-new', action='store_true', help='require all 56 old arrangements replaced and preserve the four previous arrangements (seam repair allowed)')
    args = ap.parse_args()
    if args.require_new and not args.baseline:
        ap.error('--require-new needs --baseline to prove actual replacement')
    try:
        result = run(args.root.resolve(), args.baseline.resolve() if args.baseline else None, args.jobs, args.require_new)
    except (OSError, ValueError, RuntimeError) as e:
        print(f'Catalog audit did not finish: {e}', file=sys.stderr); return 2
    if args.json:
        args.json.write_text(json.dumps(result, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    change = result['catalog_change']
    print(f"{result['records']} records, {result['expected_stems']} stems; LUFS {result['master_lufs_min_median_max']}, "
          f"smallest bass kill {result['bass_kill_min_db']} dB; "
          f"{result['headroom']['pairs_guaranteed_dry_headroom_any_offset']}/{result['headroom']['pairs_analytic']} dry pairs bounded below full scale")
    if change:
        print(f"{len(change['fully_replaced'])} with all 3 PCM stems changed, {len(change['unchanged'])} unchanged, {len(change['partly_replaced'])} partial")
    for line in result['errors']:
        print('ERROR:', line)
    print(f"INFO: {len(result['warnings'])} softer review findings (see JSON)")
    return 1 if result['errors'] else 0


if __name__ == '__main__':
    sys.exit(main())
