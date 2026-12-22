"""Membuat tekstur planet secara prosedural (tanpa mengunduh gambar)."""
import numpy as np, os, sys
from PIL import Image
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
W, H = 512, 256
lon = np.linspace(0, 2*np.pi, W, endpoint=False); lat = np.linspace(-np.pi/2, np.pi/2, H)
LON, LAT = np.meshgrid(lon, lat)
P = np.stack([np.cos(LAT)*np.cos(LON), np.sin(LAT), np.cos(LAT)*np.sin(LON)], -1)

def noise(p, seed):
    g = np.random.default_rng(seed).random((32, 32, 32))
    i = np.floor(p).astype(int); f = p - i; f = f*f*(3-2*f); r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1-f[..., 0])*(f[..., 1] if dy else 1-f[..., 1])*(f[..., 2] if dz else 1-f[..., 2])
                r = r + w*g[(i[..., 0]+dx) % 32, (i[..., 1]+dy) % 32, (i[..., 2]+dz) % 32]
    return r

def fbm(scale, seed, okt=5, p=P):
    s = sum(noise(p*scale*2**k + 40, seed+k)*0.5**k for k in range(okt)) / sum(0.5**k for k in range(okt))
    return (s-s.min())/(s.max()-s.min())

def ramp(t, warna):
    c = np.array(warna, float); x = np.clip(t, 0, 1)*(len(c)-1)
    return np.stack([np.interp(x, range(len(c)), c[:, k]) for k in range(3)], -1)

def simpan(n, img): Image.fromarray(np.clip(img, 0, 255).astype('uint8')[::-1]).save(f'{OUT}/{n}.png')

def pita(warna, seed, kali, acak=0.05):
    rng = np.random.default_rng(seed); w = fbm(3, seed)
    y = (np.sin(LAT)+1)/2 + (w-0.5)*acak
    n = kali*4; v = rng.random(n+2)
    return ramp(np.interp(y*n, range(n+2), v), warna)

def kawah(img, seed, jumlah):
    rng = np.random.default_rng(seed)
    for _ in range(jumlah):
        c = rng.normal(size=3); c /= np.linalg.norm(c); r = rng.uniform(.03, .13)
        d = np.arccos(np.clip(P@c, -1, 1))/r
        img = img*(1 - 0.25*(d < 0.85)[..., None] + 0.25*((d >= .85) & (d < 1.08))[..., None])
    return img

simpan('Matahari', ramp(fbm(5, 1), [(190,50,0),(255,120,0),(255,190,30),(255,245,150)]))
simpan('Merkurius', kawah(ramp(fbm(5, 2), [(95,88,82),(150,140,130),(190,180,168)]), 2, 90))
simpan('Venus', ramp(fbm(2.5, 3, p=P*[1,2.5,1]), [(190,130,60),(225,175,95),(250,225,165)]))
h = fbm(2, 11, 6); a = np.abs(LAT)/(np.pi/2); awan = fbm(3.5, 17, p=P*[1,2,1])
laut = ramp(h/0.52, [(5,25,80),(15,60,140),(40,120,185)]); darat = ramp((h-.52)/.35, [(55,125,50),(110,140,65),(165,135,85),(120,95,70)])
bumi = np.where((h > .52)[..., None], darat, laut); bumi = np.where((a+(h-.5)*.3 > .84)[..., None], [240,246,250], bumi)
al = (np.clip((awan-.55)*3.5, 0, .85))[..., None]; simpan('Bumi', bumi*(1-al)+255*al)
simpan('Bulan', kawah(ramp(fbm(3, 5), [(110,110,112),(165,165,165),(205,205,200)]), 5, 70))
m = ramp(fbm(3, 6), [(110,45,25),(180,80,40),(215,120,70)]); simpan('Mars', np.where((a > .88)[..., None], [240,235,230], m))
j = pita([(150,95,60),(205,160,115),(240,220,190),(190,125,80),(235,205,165)], 7, 5, .05)
dx = (LON-3.6)/.30; dy = (LAT+.38)/.14; e = dx**2+dy**2
b = np.clip(1.4-e, 0, 1)[..., None]; simpan('Jupiter', j*(1-b)+np.array([190,70,40])*b)
simpan('Saturnus', pita([(190,155,100),(225,195,140),(240,220,175)], 8, 4, .02))
simpan('Uranus', pita([(140,210,220),(165,228,232),(185,238,238)], 9, 2, .01))
simpan('Neptunus', pita([(35,65,180),(55,95,215),(80,130,235)], 10, 3, .06))
# cincin Saturnus: u = jari-jari (dalam -> luar), dengan celah Cassini
u = np.linspace(0, 1, 256); rng = np.random.default_rng(4)
br = np.interp(u*40, range(41), rng.uniform(.55, 1, 41)); al = np.interp(u, [0,.05,.6,.63,.68,.71,.95,1], [0,.7,.95,.08,.08,.85,.75,0])
c = np.stack([br*235, br*210, br*165, al*255], -1); Image.fromarray(np.repeat(c[None], 8, 0).astype('uint8'), 'RGBA').save(f'{OUT}/CincinSaturnus.png')
