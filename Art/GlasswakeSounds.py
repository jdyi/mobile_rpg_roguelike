"""Bake Glasswake's original mono PCM effects from the repository root with Python + NumPy."""
import hashlib
from pathlib import Path
import wave
import numpy as np

RATE = 44100
OUT = Path("Assets/Resources/Glasswake/Sfx")
OUT.mkdir(exist_ok=True)


def meta(path, importer):
    file = Path(str(path) + ".meta")
    if not file.exists():
        guid = hashlib.md5(path.as_posix().encode()).hexdigest()
        file.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{importer}\n")


meta(OUT, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}")


class Cue:
    def __init__(self, name, duration):
        self.name = name
        self.rng = np.random.default_rng(int.from_bytes(name.encode(), "big"))
        self.t = np.arange(round(RATE * duration)) / RATE
        self.mix = np.zeros_like(self.t)

    def tone(self, hz, gain, decay, at=0, start=None, glide=.025, attack=.001):
        t = np.maximum(0, self.t - at)
        phase = hz*t + ((start or hz)-hz)*glide*(1-np.exp(-t/glide))
        self.mix += gain*np.sin(2*np.pi*phase)*(1-np.exp(-t/attack))*np.exp(-t/decay)

    def air(self, hz, width, gain, decay, at=0, attack=.002):
        # Band-limited transients with different grain for metal, leather and air.
        t = np.maximum(0, self.t - at)
        f = np.fft.rfftfreq(len(t), 1/RATE)
        band = np.exp(-.5*((f-hz)/width)**2)*np.minimum(1, f/140)
        y = np.fft.irfft(np.fft.rfft(self.rng.standard_normal(len(t)))*band, len(t))
        self.mix += gain*y/y.std()*(1-np.exp(-t/attack))*np.exp(-t/decay)

    def ring(self, hz, gain, decay, at=0):
        for ratio, amp, life in [(1, 1, 1), (2.01, .35, .7), (3.98, .18, .26), (5.42, .09, .14)]:
            self.tone(hz*ratio, gain*amp, decay*life, at, attack=.003)

    def hit(self, hz, gain=1, at=0):
        self.tone(hz, gain, .057, at, hz*2.45, .007)
        self.tone(hz*2, gain*.44, .038, at, hz*4.5, .006)
        self.air(1450, 880, .36*gain, .016, at)
        self.air(3700, 1400, .21*gain, .007, at)

    def save(self, room=.10):
        y = self.mix
        for lag, gain in [(19, .7), (31, .53), (46, .35), (71, .21)]:
            n = int(lag*RATE/1000)
            y[n:] += room*gain*y[:-n].copy()
        y = np.tanh(y*1.45/np.max(abs(y)))
        y *= np.clip((self.t[-1]-self.t)/.028, 0, 1)
        # Match the loudest 40ms of each cue, preserving transient headroom.
        w = RATE//25
        energy = np.cumsum(y*y)
        rms = np.sqrt(np.max(energy[w:]-energy[:-w])/w)
        y *= min(.74/np.max(abs(y)), .265/rms)
        assert np.isfinite(y).all() and y[0] == y[-1] == 0
        path = OUT/(self.name + ".wav")
        with wave.open(str(path), "wb") as stream:
            stream.setparams((1, 2, RATE, 0, "NONE", "PCM"))
            stream.writeframes(np.rint(32767*y).astype("<i2").tobytes())
        meta(path, """AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0""")


# Strikes share a low body. Change the blade, impact weight and texture independently.
for name, base, ring in [("cut", 134, 1160), ("slice", 151, 1470), ("cleave", 87, 616),
                         ("claw", 107, 0), ("maul", 94, 0), ("guard", 172, 587),
                         ("equip", 234, 880), ("crit", 119, 1760), ("break", 82, 988)]:
    c = Cue(name, .43)
    c.hit(base)
    if name in ("cut", "slice", "cleave", "claw", "maul", "break", "crit"):
        c.air(755, 680, .45, .037)
        c.air(3550, 1380, .34, .024, .003)
        c.air(264, 116, .30, .078, .011)
    if name in ("cut", "slice", "cleave"):
        for ratio in (1, 1.42, 2.16):
            c.tone(ring*ratio, .112, .074, .007, ring*ratio*1.24, .006)
        c.air(4380, 870, .18, .042, .009)
    if ring:
        c.ring(ring, .46 if name in ("guard", "crit", "equip") else .20, .092, .008)
        c.tone(ring*1.51, .16, .053, .011)
    if name in ("break", "crit", "equip"):
        for i in range(7):
            c.ring(c.rng.uniform(810, 2980), .19, .043, .018 + i*i*.003)
        c.hit(183, .57, .048)
    if name != "equip":
        c.air(500 if not ring else 2300, 430, .26, .053, .009)
    if not ring:
        for i in range(3):
            c.air(1800-i*320, 290, .32, .027, i*.021)
    c.save()

for name, hz in [("swing", 1100), ("miss", 1900), ("cast", 740), ("steal", 880)]:
    c = Cue(name, .26)
    for i in range(5):
        c.air(hz*(1.65-i*.18), hz*.65, .23, .024, i*.013, .012)
    c.air(480, 260, .26, .037, .024, .013)
    if name in ("cast", "steal"):
        c.tone(hz, .29, .091, start=hz*.42, glide=.04, attack=.023)
        c.ring(hz*1.5, .21, .05, .093)
    if name == "steal":
        c.hit(380, .55, .103)
        c.hit(580, .48, .174)
    c.save()

for name in ["fire", "ice", "bolt", "venom", "arcane", "volley", "dark"]:
    c = Cue(name, .56)
    c.hit(95 if name in ("fire", "dark") else 152)
    if name == "fire":
        c.air(390, 230, .84, .121, attack=.016)
        for t in c.rng.uniform(.012, .29, 26):
            c.air(2600, 1500, .17, .005, t)
    elif name == "ice":
        for i in range(11):
            c.ring(740*2**(c.rng.choice([0,3,7,12,14,19,24])/12), .28, .10, i*.013)
            c.air(4750, 920, .12, .019, i*.013)
    elif name == "bolt":
        for t in [0, .021, .065, .079, .147]:
            c.air(3150, 1980, .46, .016, t)
            c.tone(137, .59, .039, t, 1870, .008)
    elif name == "venom":
        for i, hz in enumerate([368, 618, 485, 813, 604]):
            c.tone(hz, .75, .041, i*.046, hz*.29, .018)
            c.air(810, 410, .18, .036, i*.046)
    elif name == "volley":
        for i in range(3):
            c.hit(205+i*40, .69, i*.056)
            c.tone(335, .29, .026, i*.056, 1480, .017)
    elif name == "dark":
        for hz in [82, 123, 164, 170]:
            c.tone(hz, .49, .137, start=hz*2.3, glide=.06)
        c.air(640, 280, .36, .121)
    else:
        c.tone(293, .53, .094, start=1570, glide=.046)
        c.ring(880, .52, .114, .03)
    c.save(.21)

# D pentatonic motifs. The long cadences are reserved for milestones.
for name, notes, step, decay in [
        ("tick", [12], .03, .021), ("chain", [0], .04, .047),
        ("ward", [0,7,14], .036, .094), ("heal", [7,12,16,19], .056, .124),
        ("potion", [4,12,16], .067, .113), ("refresh", [16,9,12], .042, .068),
        ("reward", [7,12,16], .081, .125), ("level", [7,12,16,19,24], .088, .172),
        ("rare", [12,19,26], .062, .153), ("learn", [9,14,19], .052, .143),
        ("join", [0,4,7,14,12], .08, .145), ("fusion", [0,7,12,16,19,26,24], .086, .19),
        ("unlock", [0,7,16,19,14,21,26], .113, .231),
        ("victory", [0,4,7,12,19,16,19,24], .105, .22), ("loss", [3,0,-5,-12], .18, .26)]:
    c = Cue(name, (len(notes)-1)*step + 4.6*decay)
    for i, note in enumerate(notes):
        hz = 293.665*2**(note/12)
        t = i*step
        c.ring(hz, .56 if i == len(notes)-1 else .43, decay, t)
        c.tone(hz/2, .31, decay*.71, t, hz*.58, .009)
        c.air(1840, 820, .063, .014, t)
        if name == "potion":
            c.tone(hz, .56, .048, t, hz*.36, .018)
    if decay >= .17:
        c.ring(146.83, .48, decay*1.35, t)
        c.ring(220, .31, decay, t)
    c.save(.19)

for name, chord in [("gate", [73,110,147,185]), ("haunt", [110,116,165,221])]:
    c = Cue(name, 1.65)
    c.hit(78, .92)
    c.air(460, 302, .32, .37, attack=.11)
    for hz in chord:
        c.tone(hz, .34, .49, start=hz*1.11, glide=.17, attack=.042)
        c.tone(hz*3, .10, .35, .14, hz*2.92, .26, .12)
    c.ring(chord[-1]*4, .16, .31, .36)
    c.save(.33)
