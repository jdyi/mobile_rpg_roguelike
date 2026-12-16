"""Render Glasswake battle and field loops. Run from repo root with numpy and soundfile."""
from pathlib import Path
from functools import lru_cache
import hashlib
import numpy as np
import soundfile as sf

RATE = 32000
OUT = Path("Assets/Resources/Glasswake/Music")
OUT.mkdir(exist_ok=True)


def meta(path, settings):
    file = Path(str(path) + ".meta")
    if not file.exists():
        guid = hashlib.md5(path.as_posix().encode()).hexdigest()
        file.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{settings}\n")


meta(OUT, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}")


@lru_cache(maxsize=512)
def voice(kind, midi, length):
    t = np.arange(length) / RATE
    f = 440 * 2**((midi-69)/12)
    tau = 2*np.pi
    phase = tau*f*t
    rise, release = .004, .035
    if kind in ("kick", "snare", "hat", "crash", "tom"):
        rng = np.random.default_rng(midi + length)
        noise = rng.normal(size=length)
        top = np.diff(noise, prepend=0)/1.42
        rise, release = .0008, .01
        if kind in ("kick", "tom"):
            hz = 57 if kind == "kick" else f
            p = tau*(hz*t + 1.95*(1-np.exp(-t/.015)))
            y = (np.sin(p)+.33*np.sin(2*p)+.17*np.sin(3*p))*np.exp(-t/.085)
            y += noise*.18*np.exp(-t/.009)
        elif kind == "snare":
            y = .55*noise*np.exp(-t/.058)+np.sin(phase)*np.exp(-t/.045)
        else:
            y = top*np.exp(-t/(.23 if kind == "crash" else .028))
    elif kind == "flute":
        rise, release = .048, .115
        p = phase + .12*np.sin(5.2*tau*t)*np.minimum(t*3,1)
        y = np.sin(p)+.19*np.sin(2*p)+.065*np.sin(3*p)
        y *= .83+.17*np.exp(-t/.11)
    elif kind == "bass":
        y = np.tanh(1.45*np.sin(phase)+.5*np.sin(2*phase)+.23*np.sin(3*phase))
        y *= .71+.35*np.exp(-t/.068)
    elif kind in ("harp", "bell"):
        y = np.sin(phase + 1.3*np.sin(2*phase)*np.exp(-t/.046))
        y += .32*np.sin(2.005*phase)+.14*np.sin(4.01*phase)
        y *= np.exp(-t/(.14 if kind == "harp" else .45))
    elif kind in ("strings", "organ"):
        rise, release = .085, .14
        y = sum(np.sin(phase*n*k)/n**1.4 for n in (1, 2, 3, 4, 5, 6) for k in (.997, 1.003))*.44
        if kind == "organ":
            y += .45*np.sin(phase*1.5)+.34*np.sin(phase*.5)
    else:
        phase += .005*f*np.sin(tau*5*t)*np.minimum(t,.2)
        partials = {"reed": [1,.13,.25,.04,.08], "brass": [1,.58,.38,.25,.16,.1],
                    "pulse": [1,.33,-.17,-.24,-.1,.07], "choir": [1,.41,.11,.17,.09]}
        y = sum(a*np.sin(phase*n) for n,a in enumerate(partials[kind],1))
        if kind == "choir":
            rise = .055
            y += .47*np.sin(phase*1.005)
        y *= .76+.24*np.exp(-t/.085)
    return y*np.minimum(t/rise, 1)*np.minimum((t[-1]-t)/min(release,t[-1]*.4), 1)


# Each melody is a sequence of (sixteenth, scale degree, length). Degrees span octaves.
scores = [
    ("Road", 148, 16, 50, "pulse",
     [0,5,2,6,0,3,5,4, 5,6,0,2,3,5,1,4],
     [[(0,7,3),(3,9,1),(4,11,3),(8,12,2),(10,11,2),(12,9,3)],
      [(0,10,5),(6,9,2),(8,7,3),(12,5,2),(14,6,2)],
      [(0,9,3),(4,11,2),(6,14,5),(12,13,2),(14,11,2)],
      [(0,10,3),(3,9,3),(6,8,4),(12,4,2),(14,6,2)]]),
    ("Hollowhart", 112, 12, 52, "reed",
     [0,0,5,4,3,1,4,4, 5,6,2,0,3,5,4,4],
     [[(0,11,5),(6,12,2),(8,11,2),(10,9,2)],
      [(0,7,7),(8,6,2),(10,7,2)],
      [(0,9,3),(3,10,3),(6,12,4),(10,11,2)],
      [(0,8,6),(6,6,3),(9,4,2)]]),
    ("Gatekeeper", 136, 16, 48, "brass",
     [0,0,6,4,0,2,1,4, 3,0,5,6,3,1,4,4],
     [[(0,7,2),(3,7,1),(4,7,2),(6,11,3),(10,10,2),(12,9,3)],
      [(0,7,3),(4,4,2),(8,7,2),(11,7,1),(12,9,3)],
      [(0,10,5),(6,9,2),(8,10,3),(12,13,3)],
      [(0,11,3),(4,8,3),(8,6,4),(13,4,1),(14,6,1)]]),
    ("Midnight", 158, 16, 50, "choir",
     [0,5,1,4,0,6,3,4, 5,2,3,0,1,5,4,4],
     [[(0,14,7),(8,13,4),(12,11,4)],
      [(0,12,9),(10,9,3),(13,7,3)],
      [(0,8,4),(4,9,3),(8,10,5),(14,12,2)],
      [(0,11,6),(6,8,4),(10,6,6)]])
]


def render(name, bpm, bar, key, lead, roots, motifs):
    step = 60*RATE/(bpm*4)
    total = round(32*bar*step)
    mix = np.zeros((total,2))
    scale = [0,2,3,5,7,8,10]

    def note(kind, at, pitch, duration, gain, pan=0):
        start = round((b*bar + at)*step) % total
        y = voice(kind, pitch, round(duration*step))
        n = min(total-start, len(y))
        for ch, weight in enumerate([1-pan, 1+pan]):
            v = y*(gain*np.sqrt(weight))
            mix[start:start+n,ch] += v[:n]
            if n < len(v):
                mix[:len(v)-n,ch] += v[n:]

    for b in range(32):
        root = roots[b%16]
        bridge = 8 <= b < 16
        final = b >= 24
        cadence = b%8 == 7

        def degree(d):
            return key + 12*(d//7) + scale[d%7] + int(root == 4 and d%7 == 6)

        for i in (0,2,4):
            note("organ" if name == "Midnight" else "strings", 0, degree(root+i), bar+1, .102, (i-2)*.27)
        if name == "Midnight":
            note("organ", 0, degree(root-7), bar+1, .25)
            for k in (0,6,10):
                note("bell", k, degree(root+7), 8, .24, -.48)
        if name == "Gatekeeper":
            for k in (0,3,6,10,12):
                note("brass", k, degree(root), 1.5, .19, .33)
            for k in (6.5, 11.5, 13.5):
                note("snare", k, 54, .65, .16, -.25)
        if name == "Hollowhart":
            note("bell", 0, degree(root+14), 11, .22, .46)
            note("strings", 4, degree(root+4), 6, .26, -.34)
        for j in range(0,bar,4 if name in ("Gatekeeper","Midnight") else 2):
            d = root + [0,4,7,2,4,9,7,4][j//2]
            note("harp", j, degree(d+7), 4, .105 if j%4 else .14, .36*(-1)**(j//2))
        if name == "Hollowhart":
            bass, drums, snares = [0,4,6,10], [0,6], [6]
        elif name == "Gatekeeper":
            bass, drums, snares = [0,2,3,4,6,8,10,11,12,14], [0,3,6,8,11,14], [4,7,12,14,15]
        elif name == "Midnight":
            bass, drums, snares = [0,3,6,8,11,14], [0,3,6,10,14], [8]
        else:
            bass, drums, snares = [0,2,4,6,7,8,10,12,14], [0,6,8,10], [4,12]
        for j,k in enumerate(bass):
            d = root-7 + (4 if j%4 == 3 else 7 if j%4 == 1 else 0)
            note("bass", k, degree(d), ((bass+[bar])[j+1]-k)*.92, .29)
        if b not in (8,9,24):
            for k in drums:
                note("kick", k, 36, 3, .64)
            for k in snares:
                note("tom" if name=="Hollowhart" else "snare", k, 51, 2, .44 if k%4 == 0 or bar==12 else .21)
            for k in range(0,bar,2):
                note("hat", k, 50+k, 1, .108 if k%4 else .067, -.3)
        if cadence:
            for k in range(4):
                note("tom", bar-4+k, 50-3*k, 2, .23, .45-.3*k)
        if b%8 == 0:
            note("crash", 0, 62, 8, .12)
        motif = motifs[(b+2*int(bridge))%4]
        for j,(k,d,length) in enumerate(motif):
            if bridge:
                d = root+7+[0,2,4,2,0,4][j]
            elif b%8 >= 4 and j < 2:
                d += 2 if b%2 == 0 else -2
            if b%8 == 7 and j == len(motif)-1:
                d = 6
            note("bell" if bridge else lead, k, degree(d), length*.97, .245, -.08)
            if b >= 16 and (final or length >= 3):
                note("reed" if lead!="reed" else "strings", k, degree(d-2 if final else d-7), length, .125, .24)
            if length >= 4:
                note("bell", k+3, degree(d+7), 5, .065, -.5)
    finish(name, mix, step, .205)


def finish(name, mix, step, rms):
    total = len(mix)
    # Reflections and sustained notes wrap into bar one, including the first pass.
    for seconds, gain in [(.037,.10),(.081,.073),(step*3/RATE,.108)]:
        mix += gain*np.roll(mix[:,::-1], round(seconds*RATE), axis=0)
    mix = np.tanh(mix*1.18)
    mix *= rms/np.sqrt(np.mean(mix**2))
    path = OUT/(name+".ogg")
    with sf.SoundFile(path, "w", RATE, 2, subtype="VORBIS") as stream:
        for start in range(0, total, 4096):
            stream.write(mix[start:start+4096])
    meta(path, """AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 1
    sampleRateSetting: 0
    sampleRateOverride: 32000
    compressionFormat: 1
    quality: 0.8
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0""")
    print(name, round(total/RATE,2), "seconds")


# The melody moves in scale degrees. Each tuple gives the onset, degree and length.
fields = [
    ("CastleGreen", 104, 16, 55, [0,2,4,5,7,9,11],
     [0,4,5,3,0,1,3,4, 5,2,3,0,1,5,3,4],
     [[(0,7,5),(6,8,2),(8,9,5),(14,11,2)],
      [(0,8,8),(10,6,3),(14,4,2)],
      [(0,5,4),(4,7,3),(8,9,4),(12,12,4)],
      [(0,11,3),(4,10,7),(12,7,3)],
      [(0,9,4),(6,8,2),(8,7,7)],
      [(2,5,3),(6,7,2),(8,8,5)],
      [(0,10,4),(4,9,4),(8,7,5),(14,5,2)],
      [(0,6,7),(8,4,4)]]),
    ("Copperwood", 84, 12, 50, [0,2,3,5,7,9,10],
     [0,3,6,0,2,3,1,4, 3,6,2,5,0,3,6,4],
     [[(0,11,4),(4,9,2),(6,7,5)],
      [(0,5,5),(6,7,3),(10,8,2)],
      [(0,10,4),(4,8,2),(6,6,4)],
      [(0,7,8)],[(0,9,3),(3,11,3),(6,13,5)],
      [(0,12,4),(4,11,2),(6,10,4)],
      [(0,8,4),(4,7,2),(6,5,5)],
      [(0,4,7),(9,6,2)]]),
    ("Sunfall", 76, 16, 52, [0,2,3,5,7,8,10],
     [0,5,2,6,3,0,5,4, 5,6,0,2,3,5,1,4],
     [[(0,11,9),(10,12,3),(14,11,2)],
      [(0,9,11)],[(4,7,4),(8,9,3),(12,11,4)],
      [(0,8,9),(10,6,5)],[(0,5,6),(8,7,7)],
      [(0,4,9),(12,2,4)],[(0,5,4),(4,7,4),(8,9,7)],
      [(0,8,7),(8,6,6)]])
]


def field(name, bpm, bar, key, scale, roots, melody):
    step = 60*RATE/(bpm*4)
    total = round(32*bar*step)
    mix = np.zeros((total, 2))
    forest, dusk = name == "Copperwood", name == "Sunfall"
    for b in range(32):
        root = roots[b%16]
        bridge = 8 <= b < 16

        def play(kind, k, d, span, level, pan=0):
            pitch = key + 12*(d//7) + scale[d%7] + int(dusk and root == 4 and d%7 == 6)
            start = round((b*bar+k)*step)
            y = voice(kind, pitch, round(span*step))
            idx = (start + np.arange(len(y))) % total
            mix[idx] += y[:, None]*level*np.sqrt([1-pan, 1+pan])

        for i in range(3):
            play("strings", 0, root+2*i, bar+1, .073 if not dusk else .104, .48*(i-1))
        play("flute", 0, root-7, bar*.93, .18, -.06)
        for j, offset in enumerate([0,4,7,9,4,7] if forest else [0,4,7,9,11,9,7,4]):
            if dusk and j%2:
                continue
            play("harp", 2*j, root+offset, 5, .16 if j%3 == 0 else .112, .39*(-1)**j)
        if not dusk and not bridge:
            play("tom", 0, -5, 2, .109)
            play("tom", bar//2, -1, 2, .069)
            for k in range(2,bar,4 if not forest else 3):
                play("hat", k, 2, 1, .034, .35)
        for j, (k,d,span) in enumerate(melody[b%8]):
            if bridge:
                d = root + [4,7,9,7][j]
            lead = "harp" if bridge else "reed" if forest else "flute"
            play(lead, k, d, span, .19 if forest else .235, -.14)
            if b >= 16 and (b >= 24 or span > 4):
                play("flute", k, d-2 if b>=24 else d-7, span, .099, .39)
            if (dusk or span >= 5) and j == 0:
                play("bell", k+2, d+7, 7, .066, .52)
    finish(name, mix, step, .16)


if __name__ == "__main__":
    import sys
    if "--fields-only" not in sys.argv:
        for score in scores:
            render(*score)
    for theme in fields:
        field(*theme)
