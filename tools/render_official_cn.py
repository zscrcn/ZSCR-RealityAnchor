# -*- coding: utf-8 -*-
"""用自然资源部标准地图服务（bzdt.ch.mnr.gov.cn）16 档官方 GeoJSON 生成
VRChat「现实锚点」面板用的三张贴图，完全对齐 RA_ProvinceHL.shader 的通道语义。

  RA_ChinaMap.png   视觉图：浅色省面 + 细灰省界 + 深色国界 + 地级市细界线，海面透明（露底板）
  RA_ChinaProv.png  R = 省号+1，G = 隔一道省界对面是哪个省+1
  RA_ChinaDist.png  R = dist*DistScale，G = 该省内部最大距离*DistScale

几何坐标 = Albers 等积圆锥（西安80），单位米。
输出 4096x2920（原来 2048x1460 的 2 倍；DistScale 同步从 8 改成 4，
保证 R/G 的数值范围、_Width 的物理线宽和 2048 版完全一致）。
地级市界线来自 DataV（经纬度）→ 同一套 Albers 正算 → 只画在官方省面内部，
且离官方省界 > 6px 的省内部才画（省界由官方线划负责，避免两套边界错位双线）。
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "MapData", "gj16")       # 官方 16 档 GeoJSON（需自行从标准地图服务下载）
CITYDIR = os.path.join(ROOT, "MapData", "datav")  # DataV 地级界线 JSON（可选；缺失则不画市界）
OUTDIR = os.path.join(ROOT, "Assets", "RealityAnchor", "Textures")
PREVDIR = os.path.join(ROOT, "MapData")

W, H = 4096, 2920
X0, X1 = -3313124.6, 2379475.0
Y0, Y1 = 1842449.4, 5900776.4

AX0, AX1 = 1830216.0, 2706671.0
AY0, AY1 = 1842449.0, 3054320.0

DIST_SCALE = 4.0

ORDER = ["北京", "天津", "河北", "山西", "内蒙古", "辽宁", "吉林", "黑龙江", "上海", "江苏", "浙江",
         "安徽", "福建", "江西", "山东", "河南", "湖北", "湖南", "广东", "广西", "海南", "重庆",
         "四川", "贵州", "云南", "西藏", "陕西", "甘肃", "青海", "宁夏", "新疆", "台湾", "香港", "澳门"]

PROV_FILL = [(247, 201, 222), (205, 239, 198), (251, 245, 196), (227, 210, 245),
             (201, 220, 239), (231, 247, 200), (251, 221, 184), (201, 239, 227),
             (250, 215, 215), (213, 242, 247)]

PROV_LINE = (72, 84, 100)
NAT_LINE = (33, 43, 54)
CITY_LINE = (126, 139, 156)
INSET_BG = (252, 253, 255)
INSET_LINE = (120, 133, 150)
RIVER = (150, 200, 232)
REEF = (30, 30, 30)


def norm(n):
    for suf in ("维吾尔自治区", "回族自治区", "壮族自治区", "特别行政区", "自治区", "省", "市"):
        if n.endswith(suf):
            n = n[: -len(suf)]
    return n


IDX = {norm(k): i for i, k in enumerate(ORDER)}


def load(name):
    p = os.path.join(SRC, name)
    if not os.path.exists(p):
        print("MISSING", name)
        return None
    return json.load(open(p, encoding="utf-8"))


def polys(g):
    if g["type"] == "Polygon":
        return [g["coordinates"]]
    if g["type"] == "MultiPolygon":
        return g["coordinates"]
    return []


def lines(g):
    if g["type"] == "LineString":
        return [g["coordinates"]]
    if g["type"] == "MultiLineString":
        return g["coordinates"]
    return []


# ---- Albers 等积圆锥（西安80 / International 1975）正算：经纬度 → 米 ----
_AE = 6378140.0
_AF = 0.00335281317789691
_AE2 = 2 * _AF - _AF * _AF
_AE1 = math.sqrt(_AE2)


def _m(phi):
    s = math.sin(phi)
    return math.cos(phi) / math.sqrt(1 - _AE2 * s * s)


def _q(phi):
    s = math.sin(phi)
    return (1 - _AE2) * (s / (1 - _AE2 * s * s) - (1 / (2 * _AE1)) * math.log((1 - _AE1 * s) / (1 + _AE1 * s)))


def _cached_consts():
    r = math.radians
    p1, p2 = r(25.0), r(47.0)
    n = (_m(p1) ** 2 - _m(p2) ** 2) / (_q(p2) - _q(p1))
    C = _m(p1) ** 2 + n * _q(p1)
    rho0 = _AE * math.sqrt(C - n * _q(0.0)) / n
    return n, C, rho0


_AN, _AC, _ARHO0 = _cached_consts()


def albers(lon, lat):
    r = math.radians
    rho = _AE * math.sqrt(_AC - _AN * _q(r(lat))) / _AN
    th = _AN * r(lon - 110.0)
    return rho * math.sin(th), _ARHO0 - rho * math.cos(th)


class View:
    def __init__(self, x0, x1, y0, y1, w, h):
        self.x0, self.x1, self.y0, self.y1, self.w, self.h = x0, x1, y0, y1, w, h
        self.dx, self.dy = x1 - x0, y1 - y0

    def px(self, x, y):
        return ((x - self.x0) / self.dx * self.w, (self.y1 - y) / self.dy * self.h)

    def ring(self, r):
        return [self.px(c[0], c[1]) for c in r]

    def line(self, ln):
        return [self.px(c[0], c[1]) for c in ln]

    def inside_inset(self, pts):
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        pad = 200000.0
        return (max(xs) >= AX0 - pad and min(xs) <= AX1 + pad and
                max(ys) >= AY0 - pad and min(ys) <= AY1 + pad)


def shift_fill(src, dy, dx, fill=0):
    out = np.roll(src, (dy, dx), (0, 1))
    if dy > 0:
        out[:dy, :] = fill
    if dy < 0:
        out[dy:, :] = fill
    if dx > 0:
        out[:, :dx] = fill
    if dx < 0:
        out[:, dx:] = fill
    return out


def build_city_mask(lab, dist):
    """地级市界线（细线）栅格掩码。返回 bool (H,W)。"""
    cid = np.zeros((H, W), np.uint16)
    off = 0
    ncity = 0
    for fn in (sorted(os.listdir(CITYDIR)) if os.path.isdir(CITYDIR) else []):
        if not fn.endswith("_full.json"):
            continue
        try:
            j = json.load(open(os.path.join(CITYDIR, fn), encoding="utf-8"))
        except Exception as e:
            print("city read fail", fn, e)
            continue
        feats = [f for f in j.get("features", []) if (f.get("properties") or {}).get("level") == "city"]
        if not feats:
            continue
        im = Image.new("L", (W, H), 0)
        dr = ImageDraw.Draw(im)
        for k, f in enumerate(feats):
            for poly in polys(f["geometry"]):
                ring = poly[0]
                pts = []
                for c in ring:
                    ax, ay = albers(c[0], c[1])
                    pts.append(V_px(ax, ay))
                if len(pts) >= 3:
                    dr.polygon(pts, fill=(k % 250) + 1)
        a = np.asarray(im, dtype=np.uint8)
        sel = a > 0
        cid[sel] = a[sel].astype(np.uint16) + off
        off += 251
        ncity += len(feats)
    print("city features", ncity)
    # 覆盖统计：官方省面（非直辖市区域）里 city 覆盖比例
    land = lab > 0
    print("city cover of land %.4f" % (float((cid > 0)[land].sum()) / max(1, int(land.sum()))))

    h = (cid[:, :-1] > 0) & (cid[:, 1:] > 0) & (cid[:, :-1] != cid[:, 1:])
    v = (cid[:-1, :] > 0) & (cid[1:, :] > 0) & (cid[:-1, :] != cid[1:, :])
    b = np.zeros((H, W), bool)
    b[:, :-1] |= h
    b[:-1, :] |= v
    # 只在官方省面内部、离官方省界 > 6px 的地方画
    b &= (lab > 0) & (dist > 6.0)
    mb = Image.fromarray((b * 255).astype(np.uint8), "L").filter(ImageFilter.MaxFilter(3))
    return np.asarray(mb) > 127


V_px = None


def main():
    global V_px
    prov = load("省级政区（分省设色）.json")
    V = View(X0, X1, Y0, Y1, W, H)
    V_px = V.px

    # ---------- 1) 省面栅格化 ----------
    lab = np.zeros((H, W), np.uint8)
    for f in prov["features"]:
        name = f["properties"].get("name") or ""
        i = IDX.get(norm(name), -1)
        if i < 0:
            print("UNMATCHED", name)
            continue
        m = Image.new("L", (W, H), 0)
        dm = ImageDraw.Draw(m)
        for poly in polys(f["geometry"]):
            if V.inside_inset(poly[0]):
                continue
            rs = [V.ring(r) for r in poly]
            if rs:
                dm.polygon(rs[0], fill=1)
        lab[np.array(m) > 0] = i + 1

    # ---------- 2) 补缝 + 3x3 中值平滑 ----------
    offs = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]
    for _ in range(8):
        changed = np.zeros((H, W), bool)
        cand = np.zeros((H, W), np.uint8)
        for dy, dx in offs:
            sh = shift_fill(lab, dy, dx)
            take = (lab == 0) & (sh > 0) & (~changed)
            cand[take] = sh[take]
            changed |= take
        lab[changed] = cand[changed]
        if not changed.any():
            break

    for _ in range(2):
        st = np.stack([shift_fill(lab, dy, dx) for dy, dx in offs] + [lab], 0).astype(np.int16)
        st = np.where(st == 0, 1000, st)
        med = np.median(st, 0).astype(np.int16)
        med = np.where(med >= 1000, 0, med).astype(np.uint8)
        lab = med

    # ---------- 3) 边界 + 倒角距离场 ----------
    rsh = shift_fill(lab, 0, -1, 255)
    dsh = shift_fill(lab, -1, 0, 255)
    boundary = (rsh != lab) | (dsh != lab)
    boundary &= ~((lab == 0) & (rsh == 0) & (dsh == 0))

    INF = 1e9
    dist = np.where(boundary, 0.0, INF)
    D2 = 1.41421356
    for y in range(H):
        row = dist[y]
        up = dist[y - 1] if y > 0 else None
        for x in range(W):
            v = row[x]
            if v == 0.0:
                continue
            if x > 0:
                t = row[x - 1] + 1.0
                if t < v:
                    v = t
            if up is not None:
                t = up[x] + 1.0
                if t < v:
                    v = t
                if x > 0:
                    t = up[x - 1] + D2
                    if t < v:
                        v = t
                if x < W - 1:
                    t = up[x + 1] + D2
                    if t < v:
                        v = t
            row[x] = v
    for y in range(H - 1, -1, -1):
        row = dist[y]
        dn = dist[y + 1] if y < H - 1 else None
        for x in range(W - 1, -1, -1):
            v = row[x]
            if v == 0.0:
                continue
            if x < W - 1:
                t = row[x + 1] + 1.0
                if t < v:
                    v = t
            if dn is not None:
                t = dn[x] + 1.0
                if t < v:
                    v = t
                if x < W - 1:
                    t = dn[x + 1] + D2
                    if t < v:
                        v = t
                if x > 0:
                    t = dn[x - 1] + D2
                    if t < v:
                        v = t
            row[x] = v

    max_in = np.zeros(256, np.float32)
    for i in range(1, 35):
        sel = (lab == i) & (dist < 1800)
        if sel.any():
            max_in[i] = dist[sel].max()

    # ---------- 4) 附图框（右下角） ----------
    iw, ih = 600, 830
    ix1 = W - 52
    iy1 = H - 52
    ix0 = ix1 - iw
    iy0 = iy1 - ih
    lab[iy0:iy1, ix0:ix1] = 0
    dist[iy0:iy1, ix0:ix1] = INF

    # ---------- 5) 对面省（G 通道） ----------
    other = np.zeros((H, W), np.uint8)
    todo = (dist <= 20.0) & (lab > 0)
    assigned = np.zeros((H, W), bool)
    for rr in range(1, 21):
        for dy in range(-rr, rr + 1):
            for dx in range(-rr, rr + 1):
                if max(abs(dy), abs(dx)) != rr:
                    continue
                sh = shift_fill(lab, -dy, -dx)
                take = todo & (~assigned) & (sh > 0) & (sh != lab)
                other[take] = sh[take]
                assigned |= take
        if not (todo & ~assigned).any():
            break
    print("other done at r=", rr)

    # ---------- 6) 邻接贪心配色 ----------
    adj = {i: set() for i in range(34)}
    for step in (1, 2, 3):
        for A, B in ((lab[:, step:], lab[:, :-step]), (lab[:-step, :], lab[step:, :])):
            m = (A > 0) & (B > 0) & (A != B)
            for u, v in zip(A[m].ravel().tolist(), B[m].ravel().tolist()):
                adj[u - 1].add(v - 1)
                adj[v - 1].add(u - 1)

    colors = {i: i % 10 for i in range(34)}
    for i in range(34):
        if i % 10 in {colors[j] for j in adj[i] if j < i}:
            used = {colors[j] for j in adj[i] if j < i}
            for c in range(len(PROV_FILL)):
                if c not in used:
                    colors[i] = c
                    break

    # ---------- 6.5) 地级市界线 ----------
    cityb = build_city_mask(lab, dist)
    print("city boundary px", int(cityb.sum()))

    # ---------- 7) 视觉图 ----------
    rgba = np.zeros((H, W, 4), np.uint8)
    for i in range(1, 35):
        sel = lab == i
        c = PROV_FILL[colors[i - 1]]
        rgba[sel, 0] = c[0]
        rgba[sel, 1] = c[1]
        rgba[sel, 2] = c[2]
        rgba[sel, 3] = 255

    rgba[cityb, 0] = CITY_LINE[0]
    rgba[cityb, 1] = CITY_LINE[1]
    rgba[cityb, 2] = CITY_LINE[2]
    rgba[cityb, 3] = 255

    img = Image.fromarray(rgba, "RGBA")
    d = ImageDraw.Draw(img)

    pb = load("省级界（连续）.json")
    if pb:
        for f in pb["features"]:
            for ln in lines(f["geometry"]):
                if V.inside_inset(ln):
                    continue
                pts = V.line(ln)
                if len(pts) > 1:
                    d.line(pts, fill=PROV_LINE + (255,), width=8)

    cl = load("海岸线（中国）.json")
    if cl:
        for f in cl["features"]:
            for ln in lines(f["geometry"]):
                if V.inside_inset(ln):
                    continue
                pts = V.line(ln)
                if len(pts) > 1:
                    d.line(pts, fill=NAT_LINE + (255,), width=6)

    bd = load("中国国界线（连续）.json")
    if bd:
        for f in bd["features"]:
            for ln in lines(f["geometry"]):
                if V.inside_inset(ln):
                    continue
                pts = V.line(ln)
                if len(pts) > 1:
                    d.line(pts, fill=NAT_LINE + (255,), width=8)

    rv = load("河流（中国）.json")
    if rv:
        overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        od = ImageDraw.Draw(overlay)
        for f in rv["features"]:
            for ln in lines(f["geometry"]):
                if V.inside_inset(ln):
                    continue
                pts = V.line(ln)
                if len(pts) > 1:
                    od.line(pts, fill=RIVER + (110,), width=4)
        img = Image.alpha_composite(img, overlay)
        d = ImageDraw.Draw(img)

    reef = load("岛礁（中国）.json")
    if reef:
        for f in reef["features"]:
            for ln in lines(f["geometry"]):
                if V.inside_inset(ln):
                    continue
                pts = V.line(ln)
                if len(pts) > 1:
                    d.line(pts, fill=REEF + (255,), width=4)

    ipts = load("岛点（中国）.json")
    if ipts:
        for f in ipts["features"]:
            g = f["geometry"]
            if g["type"] != "Point":
                continue
            x, y = g["coordinates"][0], g["coordinates"][1]
            if AX0 <= x <= AX1 and AY0 <= y <= AY1:
                continue
            if not (X0 <= x <= X1 and Y0 <= y <= Y1):
                continue
            p = V.px(x, y)
            d.ellipse([p[0] - 4, p[1] - 4, p[0] + 4, p[1] + 4], fill=REEF + (255,))

    # ---------- 8) 南海诸岛附图 ----------
    SV = View(AX0, AX1, AY0, AY1, iw, ih)
    sub = Image.new("RGBA", (iw, ih), INSET_BG + (255,))
    ds = ImageDraw.Draw(sub)
    for f in prov["features"]:
        name = f["properties"].get("name") or ""
        i = IDX.get(norm(name), -1)
        if i < 0:
            continue
        for poly in polys(f["geometry"]):
            rs = [SV.ring(r) for r in poly]
            if rs:
                ds.polygon(rs[0], fill=PROV_FILL[colors[i]] + (255,))
    if pb:
        for f in pb["features"]:
            for ln in lines(f["geometry"]):
                pts = SV.line(ln)
                if len(pts) > 1:
                    ds.line(pts, fill=PROV_LINE + (255,), width=2)
    if cl:
        for f in cl["features"]:
            for ln in lines(f["geometry"]):
                pts = SV.line(ln)
                if len(pts) > 1:
                    ds.line(pts, fill=NAT_LINE + (255,), width=2)
    if bd:
        for f in bd["features"]:
            for ln in lines(f["geometry"]):
                pts = SV.line(ln)
                if len(pts) > 1:
                    ds.line(pts, fill=NAT_LINE + (255,), width=4)
    if reef:
        for f in reef["features"]:
            for ln in lines(f["geometry"]):
                pts = SV.line(ln)
                if len(pts) > 1:
                    ds.line(pts, fill=REEF + (255,), width=2)
    if ipts:
        for f in ipts["features"]:
            g = f["geometry"]
            if g["type"] != "Point":
                continue
            x, y = g["coordinates"][0], g["coordinates"][1]
            if AX0 <= x <= AX1 and AY0 <= y <= AY1:
                p = SV.px(x, y)
                ds.ellipse([p[0] - 3, p[1] - 3, p[0] + 3, p[1] + 3], fill=REEF + (255,))
    ds.rectangle([0, 0, iw - 1, ih - 1], outline=INSET_LINE + (255,), width=4)
    img.paste(sub, (ix0, iy0), sub)

    img.save(os.path.join(OUTDIR, "RA_ChinaMap.png"))
    print("map ok")

    # ---------- 9) 编号图 / 距离场 ----------
    prov_px = np.dstack([lab, other, np.zeros_like(lab), np.full_like(lab, 255)])
    Image.fromarray(prov_px, "RGBA").save(os.path.join(OUTDIR, "RA_ChinaProv.png"))

    rr = np.clip(np.round(dist * DIST_SCALE), 0, 255).astype(np.uint8)
    gg = np.zeros((H, W), np.uint8)
    for i in range(1, 35):
        sel = lab == i
        if sel.any():
            gg[sel] = int(min(255, round(float(max_in[i]) * DIST_SCALE)))
    gg[lab == 0] = 255
    dist_px = np.dstack([rr, gg, np.zeros_like(rr), np.full_like(rr, 255)])
    Image.fromarray(dist_px, "RGBA").save(os.path.join(OUTDIR, "RA_ChinaDist.png"))
    print("prov/dist ok")

    prev = Image.new("RGB", (W, H), (18, 18, 20))
    prev.paste(img, (0, 0), img)
    prev.resize((1200, 856)).save(os.path.join(PREVDIR, "cn_official_prev.jpg"), quality=93)
    print("done")


if __name__ == "__main__":
    main()