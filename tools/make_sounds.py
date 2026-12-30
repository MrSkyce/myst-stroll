#!/usr/bin/env python3
"""Makes every sound of the explorer from noise and sines: nothing is recorded, nor taken from the game.

    tools/venv/bin/python tools/make_sounds.py [folder]
"""
import sys, wave
from pathlib import Path
import numpy as np

RATE = 44100
OUT = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parent.parent / "MystExplorer/Assets/Resources/Sounds")
rng = np.random.default_rng(7)  # the same sounds each time


def noise(seconds, low, high, soft=.35):
    """Noise between two pitches. It is made of whole turns, so it loops without a seam."""
    n = int(seconds * RATE)
    f = np.fft.rfftfreq(n, 1 / RATE)
    f[0] = 1e-3
    shape = np.exp(-.5 * (np.clip(np.log(low / f), 0, None) / soft) ** 2 - .5 * (np.clip(np.log(f / high), 0, None) / soft) ** 2) / np.sqrt(f)
    s = np.fft.irfft(shape * np.exp(2j * np.pi * rng.random(len(f))), n)
    return s / s.std()


def drift(seconds, turns, low=0., high=1.):
    """A slow random movement between two values, looping too."""
    t = np.arange(int(seconds * RATE)) / RATE / seconds
    s = sum(rng.random() * np.sin(2 * np.pi * (k * t + rng.random())) for k in range(1, turns + 1))
    return low + (high - low) * (s - s.min()) / (s.max() - s.min())


def save(name, s, peak, fine=True):
    OUT.mkdir(parents=True, exist_ok=True)
    if not fine:  # half the samples are enough for what has nothing shrill in it
        s = np.fft.irfft(np.fft.rfft(s)[:len(s) // 4 + 1], len(s) // 2)
    s = s / np.abs(s).max() * peak
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE if fine else RATE // 2)
        w.writeframes((s * 32767).astype("<i2").tobytes())


def ends(s, attack=.002, release=.03):
    a, r = int(attack * RATE), int(release * RATE)
    s = s.copy(); s[:a] *= np.linspace(0, 1, a); s[-r:] *= np.linspace(1, 0, r)
    return s


def ring(seconds, pitches, decays, levels):
    t = np.arange(int(seconds * RATE)) / RATE
    return sum(l * np.sin(2 * np.pi * p * t + rng.random() * 6) * np.exp(-t / d) for p, d, l in zip(pitches, decays, levels))


def burst(seconds, low, high, decay, delay=0.):
    t = np.arange(int(seconds * RATE)) / RATE - delay
    return noise(seconds, low, high) * np.where(t < 0, 0, np.exp(-np.clip(t, 0, None) / decay)) * np.clip(t / .003, 0, 1)


def sea():
    length = 26.
    n = int(length * RATE); t = np.arange(n) / RATE
    s = .5 * noise(length, 50, 260) * drift(length, 5, .6, 1)
    for start, size, rise in ((0, 1, 2.6), (6.1, .7, 2.1), (11.4, .9, 3.), (17.2, .6, 2.), (21.5, .8, 2.4)):
        x = (t - start) % length  # each wave swells, breaks, then draws back over the pebbles
        swell = np.where(x < rise, (x / rise) ** 2, np.exp(-(x - rise) / 1.5))
        foam = np.where(x < rise, (x / rise) ** 6, np.exp(-(x - rise) / 2.3))
        s += size * (.9 * swell * noise(length, 120, 700) + .5 * foam * noise(length, 700, 5000))
    return s


def wind():
    length = 22.
    s = .5 * noise(length, 60, 220) * drift(length, 4, .5, 1)
    for centre in (260, 380, 540, 800):
        s += noise(length, centre * .92, centre * 1.08, .12) * drift(length, 6, 0, 1) ** 2 * (260 / centre) ** .5
    return s


def cave():
    length = 24.
    s = .35 * noise(length, 45, 150) * drift(length, 4, .6, 1)
    for _ in range(9):  # drops of water, and their echoes
        pitch, d = rng.uniform(900, 2100), .35
        t = np.arange(int(d * RATE)) / RATE
        drop = np.sin(2 * np.pi * pitch * (t + .9 * t ** 2)) * np.exp(-t / .035) * np.clip(t / .001, 0, 1)
        at, level = rng.random() * length, rng.uniform(.5, 1.4)
        for k in range(5):
            where = (int((at + k * .19) * RATE) + np.arange(len(drop))) % len(s)
            s[where] += drop * level * .42 ** k
    return s


# What answers under the foot: many short, unrelated resonances, so that no note stands out.
# lowest and highest pitch, how long they last (s), how much rustles, and up to which pitch,
# how long the heel presses (s): the shorter, the drier; and how much weaker the high pitches are
GROUNDS = {
    "wood": (85, 900, .026, .30, 2000, .015, .35),
    "stone": (90, 1500, .010, .22, 3400, .007, .25),
    "metal": (110, 1700, .040, .22, 2400, .015, .35),
    "earth": (50, 260, .016, .55, 2400, .015, .35),
    "tile": (260, 6000, .007, .12, 7000, .0007, -.1),
}


def contact(ground, seconds, press):
    """One part of the sole landing: a soft push, of `press` seconds, into the ground."""
    low, high, last, _, _, _, fall = GROUNDS[ground]
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    push = np.where(t < press, np.sin(np.pi * np.clip(t / press, 0, 1)) ** 2, 0) * (1 + .5 * noise(seconds, 60, 900))
    pitches = np.exp(rng.uniform(np.log(low), np.log(high), 40))
    answer = ring(seconds, pitches, last * rng.uniform(.5, 1.3, 40) * (low / pitches) ** .35, rng.uniform(.3, 1, 40) * (low / pitches) ** fall)
    s = np.fft.irfft(np.fft.rfft(push, 2 * n) * np.fft.rfft(answer, 2 * n), 2 * n)[:n]
    return s / np.abs(s).max()


def step(ground):
    """Heel, then the foot rolling, then the toes, lighter."""
    length = .42
    n = int(length * RATE)
    t = np.arange(n) / RATE
    _, _, _, rustle, top, heel, _ = GROUNDS[ground]
    toes = rng.uniform(.085, .125)
    s = contact(ground, length, rng.uniform(.8, 1.2) * heel)
    late = contact(ground, length, rng.uniform(1.2, 28 / 15) * heel) * rng.uniform(.3, .5)
    k = int(toes * RATE)
    s[k:] += late[:n - k]
    # The sole rubbing, in uneven grains, strongest while the foot rolls.
    grains = np.clip(noise(length, 15, 70 if ground == "earth" else 40), 0, None)
    s += rustle * noise(length, 250, top) * grains * np.exp(-.5 * ((t - toes * .7) / .055) ** 2)
    # A hint of the place around: the same, blurred and much weaker.
    tail = noise(length, 100, 1200) * np.exp(-t / .07) * np.clip(t / .01, 0, 1)
    blur = np.fft.irfft(np.fft.rfft(s, 2 * n) * np.fft.rfft(tail, 2 * n), 2 * n)[:n]
    s += {"earth": .02, "tile": .10}.get(ground, .07) * blur / np.abs(blur).max()
    return ends(s, .001 if ground == "tile" else .004, .12)


def creak():
    """Wood that sticks and slips: a train of small shocks, at an unsteady pace, in a resonant board."""
    length = 3.
    n = int(length * RATE)
    pace = drift(length, 7, 38, 95) * (1 + .04 * noise(length, 3, 20))
    pace *= round(pace.sum() / RATE) / (pace.sum() / RATE)
    turns = np.cumsum(pace) / RATE
    shocks = np.diff(np.floor(turns), prepend=0) * rng.uniform(.5, 1, n)
    board = ring(.12, [410, 690, 1130, 1720], [.012, .01, .007, .004], [1, .8, .45, .2])
    s = np.fft.irfft(np.fft.rfft(shocks) * np.fft.rfft(board, n), n) * drift(length, 5, .25, 1)
    return s / s.std() + .12 * noise(length, 200, 1200)


def grind():
    length = 4.
    grains = np.abs(noise(length, 9, 30)) ** 1.5
    return noise(length, 35, 140) + .35 * noise(length, 180, 900) * grains


def slide():
    length = 3.
    return noise(length, 250, 1500) * drift(length, 6, .6, 1) + .4 * noise(length, 60, 160)


def motor():
    length = 4.
    t = np.arange(int(length * RATE)) / RATE
    hum = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((55, 1), (110, .6), (165, .35), (220.25, .2), (330.5, .1)))
    return hum * (1 + .15 * np.sin(2 * np.pi * 6 * t)) + .3 * noise(length, 100, 600)


for name, make, peak in (("sea", sea, .8), ("wind", wind, .8), ("cave", cave, .8), ("creak", creak, .7), ("grind", grind, .8), ("slide", slide, .7), ("motor", motor, .7)):
    save(name, make(), peak, fine=False)
rng.bit_generator.advance(260280)  # what earlier steps drew: keeps the sounds below as they were
save("shut_wood", ends(ring(.6, [72, 128, 215, 390], [.09, .07, .04, .02], [1, .8, .4, .2]) + .25 * burst(.6, 200, 1800, .03)), .8)
save("shut_stone", ends(ring(1., [41, 63, 97], [.2, .15, .08], [1, .8, .4]) + .35 * burst(1., 60, 700, .09)), .85)
save("shut_metal", ends(ring(1., [118, 287, 502, 911, 1370], [.12, .22, .18, .1, .06], [1, .4, .3, .16, .1]) + .2 * burst(1., 300, 3000, .025)), .75)
click = np.zeros(int(.16 * RATE))
for at, level in ((0, 1), (.055, .6)):
    k = ring(.1, [1450, 2300, 420], [.006, .004, .012], [.6, .4, .8]) + .3 * burst(.1, 1500, 7000, .004)
    click[int(at * RATE):int(at * RATE) + len(k)] += level * k
save("click", ends(click), .6)
rng = np.random.default_rng(11)  # apart, so that changing the steps changes nothing else
for ground in GROUNDS:
    for i in range(8):
        save(f"step_{ground}{i}", step(ground), .4 if ground == "tile" else .5)  # what is bright sounds louder
print(*(f"{p.name} {p.stat().st_size // 1024} KB" for p in sorted(OUT.glob("*.wav"))), sep="\n")
