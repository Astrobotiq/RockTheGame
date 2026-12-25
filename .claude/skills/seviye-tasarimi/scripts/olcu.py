"""Rock The Game hareket ölçüleri. Değerleri PlayerStats.asset'ten okur (repo kökünden çalıştır).

  python olcu.py tablo
  python olcu.py bosluk --hareket super --genislik 18 [--yukseklik 0]
  python olcu.py sallanma --ip 7 --dx 12 --dy -7 [--tutus 45] [--dash]
  python olcu.py sapan --aci 45 --tutus 6
  python olcu.py zincir --ip 8 --dx 13            (sıradaki node ne zaman menzile girer)
  python olcu.py cift --ara 13 --derinlik 7.4 --x -3.5 --vx 32 --vy 13

Birim: Unity birimi. Oyuncu 1x1, konumlar oyuncunun MERKEZİ. Basitleştirilmiş simülasyondur:
çarpışma, köşe düzeltme, coyote, tetherin sarması ve hareketli yüzey hızı yok.
"""
import argparse, math, re, sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")
ASSET = "Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset"
DT = 1 / 60


def load():
    for base in [Path.cwd(), *Path(__file__).resolve().parents]:
        if (base / ASSET).exists():
            text = (base / ASSET).read_text(encoding="utf-8")
            return {k: float(v) for k, v in re.findall(r"^  (\w+): (-?[\d.]+(?:e-?\d+)?)\s*$", text, re.M)}
    sys.exit(f"PlayerStats.asset bulunamadı: {ASSET}")


S = load()
G, RUN, JUMP, HOLD = S["CoreGravity"], S["MaxRun"], S["JumpSpeed"], S["JumpHoldTime"]


def toward(a, b, d):
    return b if abs(b - a) <= d else a + math.copysign(d, b - a)


def air(x, y, vx, vy, hold=0.0, held=True, stick=1, lock=0.0, until_apex=False):
    """Havadaki yol: [(x, y)], son hız."""
    path, start = [(x, y)], vy
    for _ in range(300):
        if lock > 0:
            lock -= DT
        else:
            over = stick and abs(vx) > RUN and math.copysign(1, vx) == stick
            vx = toward(vx, RUN * stick, (S["RunReduce"] if over else S["RunAccel"]) * S["AirMult"] * DT)
        half = held and abs(vy) < S["HalfGravThreshold"]
        vy = toward(vy, -S["MaxFall"], G * (0.5 if half else 1) * DT)
        if hold > 1e-6:
            vy, hold = max(vy, start), hold - DT
        x, y = x + vx * DT, y + vy * DT
        path.append((x, y))
        if until_apex and vy <= 0:
            break
    return path, vx, vy


def dash(path, dx, dy):
    """Yolun sonundan dash at, sonra düş."""
    n = math.hypot(dx, dy)
    dx, dy = dx / n, dy / n
    x, y = path[-1]
    speed, steps = S["DashDistance"] / S["DashDuration"], round(S["DashDuration"] / DT)
    for _ in range(steps):
        x, y = x + dx * speed * DT, y + dy * speed * DT
        path.append((x, y))
    v = S["EndDashSpeed"]
    return path + air(x, y, dx * v, dy * v * (S["EndDashUpMult"] if dy > 0 else 1), held=False)[0][1:]


def run_jump(**k):
    return air(0, 0, RUN + S["JumpHBoost"], JUMP, HOLD, **k)[0]


MOVES = {
    "zipla": lambda: run_jump(),
    "zipla-durarak": lambda: air(0, 0, 0, JUMP, HOLD)[0],
    "zipla-dash-ileri": lambda: dash(run_jump(until_apex=True), 1, 0),
    "zipla-dash-capraz": lambda: dash(run_jump(until_apex=True), 1, 1),
    "zipla-dash-yukari": lambda: dash(run_jump(until_apex=True), 0, 1),
    "super": lambda: air(3, 0, S["SuperJumpH"], JUMP, HOLD)[0],
    "hyper": lambda: air(1, 0, S["HyperSpeedX"], JUMP * S["HyperJumpYMultiplier"], HOLD)[0],
    "duvar-ziplamasi": lambda: air(0, 0, S["WallJumpHSpeed"], JUMP, HOLD, lock=S["WallJumpForceTime"])[0],
    "wallbounce": lambda: air(0, 3, S["SuperWallJumpH"], S["SuperWallJumpSpeed"], S["SuperWallJumpVarTime"])[0],
    "pad-dik": lambda: air(0, 0, 0, S["LaunchPadSpeed"], HOLD, stick=0)[0],
    "pad-45": lambda: air(0, 0, S["LaunchPadSpeed"] * .7071, S["LaunchPadSpeed"] * .7071, HOLD, lock=S["LaunchPadLockout"])[0],
}


def reach(path, level):
    """Yol, `level` yüksekliğinin üstündeyken vardığı en uzak x; hiç çıkmıyorsa None."""
    xs = [x for x, y in path if y >= level - 1e-6]
    return max(xs) if xs else None


def band(ratio):
    # Oranlar ev kuralı: bkz. references/olculer.md "Pay".
    for limit, name in ((.60, "KOLAY"), (.80, "ORTA"), (.90, "ZOR"), (1.0, "SINIRDA: geçilir ama kaçın")):
        if ratio <= limit:
            return name
    return "GEÇİLMEZ ama geçilir gibi görünür: kaçın" if ratio < 1.4 else "AÇIKÇA GEÇİLMEZ"


def window_band(ms):
    return "KOLAY" if ms >= 150 else "ORTA" if ms >= 90 else "ZOR" if ms >= 50 else "ÇOK DAR: kaçın"


def swing(rope, grab, release, v0=0.0):
    """Stick ileri basılı salınım. Node (0,0); açı dikeyden. (x, y, vx, vy, süre) ya da None."""
    th, v, t, h = -math.radians(grab), v0, 0.0, DT / 10
    cap = S["MaxSwingSpeed"]
    while t < 4:
        pushed = v + S["SwingForceMultiplier"] * h
        v = pushed if pushed < cap else max(v, cap)
        v -= G * math.sin(th) * h
        th += v * h / rope
        t += h
        if th >= math.radians(release):
            return rope * math.sin(th), -rope * math.cos(th), v * math.cos(th), v * math.sin(th), t
        if v < 0 and th <= -math.pi / 2:
            return None
    return None


def cmd_tablo(_):
    levels = (4, 0, -4)
    print(f"{'hareket':20s} {'tepe':>5s}  " + "  ".join(f"y{l:+d}: en uzak x" for l in levels))
    for name, make in MOVES.items():
        p = make()
        cells = [reach(p, l) for l in levels]
        print(f"{name:20s} {max(y for _, y in p):5.1f}  " + "  ".join(f"{'-' if c is None else f'{c:.1f}':>14s}" for c in cells))
    print(f"\ntırmanma: dolu dayanıklılıkla ~{(S['ClimbMaxStamina'] / S['ClimbUpCost']) * S['ClimbUpSpeed']:.0f} birim")
    print("boşluk genişliği = merkez mesafesi + 1 (oyuncu iki kenarda yarım taşar)")


def cmd_bosluk(a):
    if a.hareket not in MOVES:
        sys.exit("hareketler: " + ", ".join(MOVES))
    p = MOVES[a.hareket]()
    r = reach(p, a.yukseklik)
    if r is None:
        print(f"{a.hareket}: +{a.yukseklik} yüksekliğe çıkmıyor (tepe {max(y for _, y in p):.1f})")
        return
    ratio = a.genislik / (r + 1)
    print(f"{a.hareket}: en fazla {r + 1:.1f} birim boşluk; {a.genislik} = %{ratio * 100:.0f} → {band(ratio)}")
    print("aynı boşluk başka hareketle:")
    for name, make in MOVES.items():
        other = reach(make(), a.yukseklik)
        print(f"  {name:20s} " + ("çıkmıyor" if other is None else f"%{a.genislik / (other + 1) * 100:.0f}" + ("  GEÇER" if a.genislik <= other + 1 else "")))


def cmd_sallanma(a):
    ok = []
    for deg in range(0, 91):  # 90°'den sonra oyuncu geri döner; niyet edilen bırakış değil
        s = swing(a.ip, a.tutus, deg)
        if not s:
            continue
        x, y, vx, vy, t = s
        if a.dash:
            p = dash(air(x, y, vx, vy, held=False, until_apex=True)[0], 1, 1)
        else:
            p = air(x, y, vx, vy, held=False)[0]
        r = reach(p, a.dy)
        if r is not None and r >= a.dx:
            ok.append((deg, t))
    if not ok:
        print("hiçbir bırakış açısı hedefe varmıyor")
        return
    # En geniş kesintisiz açı aralığı
    runs, cur = [], [ok[0]]
    for prev, item in zip(ok, ok[1:]):
        if item[0] == prev[0] + 1:
            cur.append(item)
        else:
            runs.append(cur)
            cur = [item]
    best = max(runs + [cur], key=lambda r: r[-1][1] - r[0][1])
    ms = (best[-1][1] - best[0][1]) * 1000
    print(f"bırakış {best[0][0]}°–{best[-1][0]}° (dikeyden), tutunmadan {best[0][1]:.2f}–{best[-1][1]:.2f} sn sonra, pencere {ms:.0f} ms → {window_band(ms)}")


def cmd_sapan(a):
    r = math.radians(a.aci)
    c, s = math.cos(r), math.sin(r)
    end = S["SlingDashSpeed"] * S["SlingDashDuration"] - a.tutus - S["SlingshotAnticipationDuration"] * S["SlingshotAnticipationSpeed"]
    v = S["SlingEndSpeed"]
    p = air(end * c, end * s, v * c, v * s * (S["EndDashUpMult"] if s > 0 else 1), held=False)[0]
    k = p[round(S["SlingshotGrappleLockout"] / DT)]
    print(f"node'dan: fırlatış sonu ({end * c:.1f}, {end * s:.1f}); kanca açılınca ({k[0]:.1f}, {k[1]:.1f}); tepe {max(y for _, y in p):.1f}; node hizasına inince x={reach(p, 0):.1f}")
    print("kamera oyuncudan ~21 yana, ~12 yukarı gösterir: iniş bunun dışındaysa kamera bölgesi gerekir")


def cmd_cift(a):
    """Node'lar (∓ara/2, 0). İp boyları tutunma anındaki mesafedir; stick bırakılmış sayılır."""
    half = a.ara / 2
    x, y, vx, vy = a.x, -a.derinlik, a.vx, a.vy
    ropes = [(ax, math.hypot(ax - x, y)) for ax in (-half, half)]
    track = []
    for _ in range(round(6 / DT)):
        vy -= S["SwingGravity"] * DT
        for ax, rope in ropes:
            dx, dy = ax - x, -y
            d = math.hypot(dx, dy)
            if d > rope:
                pull = ((d - rope) * S["DualSpringStiffness"] - (vx * dx + vy * dy) / d * S["DualSpringDamping"]) * DT
                vx, vy = vx + dx / d * pull, vy + dy / d * pull
        x, y = x + vx * DT, y + vy * DT
        track.append((x, y))
    ex, ey = track[-1]
    settle = next((i * DT for i in range(len(track)) if all(math.dist(q, (ex, ey)) <= 1 for q in track[i:])), None)
    xs, ys = [q[0] for q in track], [q[1] for q in track]
    print(f"iki kolda: x {min(xs):.1f}..{max(xs):.1f}, y {min(ys):.1f}..{max(ys):.1f}; denge ({ex:.1f}, {ey:.1f}); 1 birim içinde durulma {settle:.2f} sn")
    print("orta nokta ile node hizası arasındaki yerler; oyuncu gövdesi her yana 0.5 ekler")
    if max(ys) > 0:
        print("UYARI: oyuncu node hizasının üstüne savruluyor")
    for name, ax in (("sol", -half), ("sağ", half)):
        rope = math.hypot(ax - ex, ey)
        print(f"dengeden sonra yalnız {name} kol: ip {rope:.1f}, tutuş açısı {math.degrees(math.atan2(abs(ax - ex), -ey)):.0f}°, en alt {-rope:.1f}")


def cmd_zincir(a):
    """Salınırken sıradaki node ne zaman menzile girer?"""
    inside = []
    for deg in range(-int(a.tutus) + 1, 91):
        s = swing(a.ip, a.tutus, deg)
        if s and math.hypot(a.dx - s[0], a.dy - s[1]) <= a.menzil:
            inside.append((deg, s))
    bottom = swing(a.ip, a.tutus, 0)
    if bottom:
        print(f"en alttan geçiş {bottom[4]:.2f} sn")
    if not inside:
        print(f"ip {a.ip} ile salınırken sıradaki node menzile girmiyor: önce bırakmak gerekir")
        return
    (d0, s0), (d1, s1) = inside[0], inside[-1]
    ms = (s1[4] - s0[4]) * 1000
    print(f"menzilde: {d0}°–{d1}°, {s0[4]:.2f}–{s1[4]:.2f} sn, pencere {ms:.0f} ms → {window_band(ms)}")
    for label, s in (("ilk an", s0), ("son an", s1)):
        print(f"  {label}: ikinci tutuşun ipi {math.hypot(a.dx - s[0], a.dy - s[1]):.1f}; iki node'un ortasına göre `cift --x {s[0] - a.dx / 2:.1f} --derinlik {-s[1]:.1f} --vx {s[2]:.0f} --vy {s[3]:.0f}`")


ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
sub = ap.add_subparsers(required=True)
sub.add_parser("tablo").set_defaults(f=cmd_tablo)
q = sub.add_parser("bosluk"); q.set_defaults(f=cmd_bosluk)
q.add_argument("--hareket", required=True); q.add_argument("--genislik", type=float, required=True); q.add_argument("--yukseklik", type=float, default=0)
q = sub.add_parser("sallanma"); q.set_defaults(f=cmd_sallanma)
q.add_argument("--ip", type=float, required=True); q.add_argument("--dx", type=float, required=True); q.add_argument("--dy", type=float, required=True)
q.add_argument("--tutus", type=float, default=45); q.add_argument("--dash", action="store_true")
q = sub.add_parser("sapan"); q.set_defaults(f=cmd_sapan)
q.add_argument("--aci", type=float, required=True); q.add_argument("--tutus", type=float, default=6)
q = sub.add_parser("cift"); q.set_defaults(f=cmd_cift)
q.add_argument("--ara", type=float, required=True); q.add_argument("--derinlik", type=float, required=True)
q.add_argument("--x", type=float, default=0); q.add_argument("--vx", type=float, default=0); q.add_argument("--vy", type=float, default=-8)
q = sub.add_parser("zincir"); q.set_defaults(f=cmd_zincir)
q.add_argument("--ip", type=float, required=True); q.add_argument("--dx", type=float, required=True); q.add_argument("--dy", type=float, default=0)
q.add_argument("--tutus", type=float, default=45); q.add_argument("--menzil", type=float, default=10)
if __name__ == "__main__":
    a = ap.parse_args()
    a.f(a)
