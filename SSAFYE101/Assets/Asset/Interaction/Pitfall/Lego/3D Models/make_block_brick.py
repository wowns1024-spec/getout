"""블록 함정 브릭 메시 생성기 — LegoBricks3.fbx 의 브릭 메시 4개를 직접 만든 2x4 돌기 브릭으로 채운다.

외부에서 받은 모델을 들어내면서 파일 이름과 노드 이름(Cylinder.000~003, Plane)·배치·머티리얼 연결은
그대로 둔다. 모델 임포터가 노드 이름으로 파일 ID 를 만들기 때문에(fileIdsGeneration 2), 이름이
같아야 블록·바닥붕괴·주먹 함정 프리팹과 함정 미리보기 목록이 걸어 둔 참조가 끊기지 않는다.

돌기 윗면에는 글자를 새기지 않는다. 치수는 원래 파일의 로컬 범위(x ±5.12, y ±2.54, z -1~1.56)에
맞추고, 비율은 2x4 브릭의 일반 비율(돌기 지름 = 간격의 0.6배)로 잡았다.

실행: python make_block_brick.py   (같은 폴더의 LegoBricks3.fbx 를 제자리에서 고쳐 쓴다. 여러 번 돌려도 결과가 같다.)
"""
import math
import os
import struct
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
TARGET = os.path.join(HERE, "LegoBricks3.fbx")
BRICK_NODES = (b"Cylinder.000", b"Cylinder.001", b"Cylinder.002", b"Cylinder.003")

# ---------------------------------------------------------------- 브릭 메시

L, W = 5.1207, 2.5433           # 반길이(x), 반너비(y)
Z0, Z1, ZS = -1.0, 1.0, 1.5575   # 바닥, 윗면, 돌기 윗면
PITCH = L / 2                   # 돌기 간격 (4칸)
STUD_R = PITCH * 0.3
WALL = PITCH * 0.15
TOP = (Z1 - Z0) * 0.12
TUBE_RO, TUBE_RI = PITCH * 0.407, PITCH * 0.3
SEG = 24


def build_brick():
    """정점·다각형·다각형 정점별 법선. 다각형은 법선 쪽에서 볼 때 반시계."""
    verts, polys, normals = [], [], []

    def add(pts, ns):
        polys.append([len(verts) + i for i in range(len(pts))])
        verts.extend(pts)
        normals.append(ns)

    def flat(pts, n):
        a, b, c = pts[:3]
        u = [b[k] - a[k] for k in range(3)]
        v = [c[k] - a[k] for k in range(3)]
        g = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        if sum(g[k] * n[k] for k in range(3)) < 0:
            pts = pts[::-1]
        add(pts, [n] * len(pts))

    li, wi, zc = L - WALL, W - WALL, Z1 - TOP

    # 몸통 바깥 옆면·윗면
    flat([(-L, -W, Z0), (L, -W, Z0), (L, -W, Z1), (-L, -W, Z1)], (0, -1, 0))
    flat([(L, W, Z0), (-L, W, Z0), (-L, W, Z1), (L, W, Z1)], (0, 1, 0))
    flat([(L, -W, Z0), (L, W, Z0), (L, W, Z1), (L, -W, Z1)], (1, 0, 0))
    flat([(-L, W, Z0), (-L, -W, Z0), (-L, -W, Z1), (-L, W, Z1)], (-1, 0, 0))
    flat([(-L, -W, Z1), (L, -W, Z1), (L, W, Z1), (-L, W, Z1)], (0, 0, 1))
    # 속이 빈 아랫부분: 안쪽 벽 4장, 안쪽 천장, 바닥 테두리
    flat([(-li, -wi, zc), (-li, -wi, Z0), (li, -wi, Z0), (li, -wi, zc)], (0, 1, 0))
    flat([(li, wi, zc), (li, wi, Z0), (-li, wi, Z0), (-li, wi, zc)], (0, -1, 0))
    flat([(li, -wi, zc), (li, -wi, Z0), (li, wi, Z0), (li, wi, zc)], (-1, 0, 0))
    flat([(-li, wi, zc), (-li, wi, Z0), (-li, -wi, Z0), (-li, -wi, zc)], (1, 0, 0))
    flat([(-li, -wi, zc), (li, -wi, zc), (li, wi, zc), (-li, wi, zc)], (0, 0, -1))
    for quad in (
        [(-L, -W, Z0), (-li, -wi, Z0), (li, -wi, Z0), (L, -W, Z0)],
        [(L, -W, Z0), (li, -wi, Z0), (li, wi, Z0), (L, W, Z0)],
        [(L, W, Z0), (li, wi, Z0), (-li, wi, Z0), (-L, W, Z0)],
        [(-L, W, Z0), (-li, wi, Z0), (-li, -wi, Z0), (-L, -W, Z0)],
    ):
        flat(quad, (0, 0, -1))

    def at(cx, cy, r, i):
        t = 2 * math.pi * i / SEG
        return cx + r * math.cos(t), cy + r * math.sin(t), (math.cos(t), math.sin(t), 0.0)

    # 돌기 8개: 매끈한 옆면 + 평평한 뚜껑
    for sx in (-1.5, -0.5, 0.5, 1.5):
        for sy in (-0.5, 0.5):
            cx, cy = sx * PITCH, sy * W
            for i in range(SEG):
                x0, y0, n0 = at(cx, cy, STUD_R, i)
                x1, y1, n1 = at(cx, cy, STUD_R, i + 1)
                add([(x0, y0, Z1), (x1, y1, Z1), (x1, y1, ZS), (x0, y0, ZS)], [n0, n1, n1, n0])
                flat([(cx, cy, ZS), (x0, y0, ZS), (x1, y1, ZS)], (0, 0, 1))

    # 속 기둥 3개(속 빈 관): 바깥면, 안쪽면, 밑면 고리
    for tx in (-1, 0, 1):
        cx = tx * PITCH
        for i in range(SEG):
            x0, y0, n0 = at(cx, 0.0, TUBE_RO, i)
            x1, y1, n1 = at(cx, 0.0, TUBE_RO, i + 1)
            add([(x0, y0, Z0), (x1, y1, Z0), (x1, y1, zc), (x0, y0, zc)], [n0, n1, n1, n0])
            a0, b0, m0 = at(cx, 0.0, TUBE_RI, i)
            a1, b1, m1 = at(cx, 0.0, TUBE_RI, i + 1)
            m0 = (-m0[0], -m0[1], 0.0)
            m1 = (-m1[0], -m1[1], 0.0)
            add([(a1, b1, Z0), (a0, b0, Z0), (a0, b0, zc), (a1, b1, zc)], [m1, m0, m0, m1])
            flat([(x0, y0, Z0), (a0, b0, Z0), (a1, b1, Z0), (x1, y1, Z0)], (0, 0, -1))
    return verts, polys, normals

# ---------------------------------------------------------------- 바이너리 FBX 7.4 읽기·쓰기

SCALAR = {"Y": "<h", "C": "<?", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}
ARRAY = {"f": "f", "d": "d", "l": "q", "i": "i", "b": "?"}


class Node:
    def __init__(self, name, props, children):
        self.name, self.props, self.children = name, props, children

    def child(self, name):
        return next((c for c in self.children if c.name == name), None)


def _read_prop(data, pos):
    t = chr(data[pos])
    pos += 1
    if t in SCALAR:
        size = struct.calcsize(SCALAR[t])
        return (t, struct.unpack_from(SCALAR[t], data, pos)[0]), pos + size
    if t in ARRAY:
        n, enc, clen = struct.unpack_from("<III", data, pos)
        raw = data[pos + 12:pos + 12 + clen]
        if enc == 1:
            raw = zlib.decompress(raw)
        return (t, list(struct.unpack("<%d%s" % (n, ARRAY[t]), raw))), pos + 12 + clen
    n = struct.unpack_from("<I", data, pos)[0]
    return (t, bytes(data[pos + 4:pos + 4 + n])), pos + 4 + n


def _read_node(data, pos):
    end, nprops, _ = struct.unpack_from("<III", data, pos)
    nlen = data[pos + 12]
    pos += 13
    if end == 0:
        return None, pos + nlen
    name = data[pos:pos + nlen].decode()
    pos += nlen
    props = []
    for _ in range(nprops):
        p, pos = _read_prop(data, pos)
        props.append(p)
    children = []
    while pos < end and not (pos + 13 == end and data[pos:end] == b"\x00" * 13):
        c, pos = _read_node(data, pos)
        if c is None:
            break
        children.append(c)
    return Node(name, props, children), end


def read_fbx(path):
    data = open(path, "rb").read()
    assert data[:21] == b"Kaydara FBX Binary  \x00" and struct.unpack_from("<I", data, 23)[0] < 7500
    pos, nodes = 27, []
    while True:
        c, npos = _read_node(data, pos)
        if c is None:
            return data[:27], nodes, data[pos:]
        nodes.append(c)
        pos = npos


def _encode_prop(p):
    t, v = p
    if t in SCALAR:
        return t.encode() + struct.pack(SCALAR[t], v)
    if t in ARRAY:
        comp = zlib.compress(struct.pack("<%d%s" % (len(v), ARRAY[t]), *v))
        return t.encode() + struct.pack("<III", len(v), 1, len(comp)) + comp
    return t.encode() + struct.pack("<I", len(v)) + v


def _write_node(n, offset):
    name = n.name.encode()
    pbytes = b"".join(_encode_prop(p) for p in n.props)
    cur = offset + 13 + len(name) + len(pbytes)
    body = b""
    for c in n.children:
        cb = _write_node(c, cur)
        body += cb
        cur += len(cb)
    if n.children or not n.props:
        body += b"\x00" * 13
        cur += 13
    return struct.pack("<IIIB", cur, len(n.props), len(pbytes), len(name)) + name + pbytes + body


def write_fbx(path, header, nodes, footer):
    out = bytearray(header)
    for n in nodes:
        out += _write_node(n, len(out))
    open(path, "wb").write(bytes(out + footer))

# ---------------------------------------------------------------- 교체


def main():
    header, nodes, footer = read_fbx(TARGET)
    verts, polys, normals = build_brick()
    flat_verts = [c for v in verts for c in v]
    index = []
    for poly in polys:
        index.extend(poly[:-1])
        index.append(~poly[-1])     # FBX: 다각형 끝 정점은 비트 반전
    flat_normals = [c for ns in normals for n in ns for c in n]

    objects = next(n for n in nodes if n.name == "Objects")
    replaced = 0
    for geo in objects.children:
        if geo.name != "Geometry" or geo.props[1][1].split(b"\x00")[0] not in BRICK_NODES:
            continue
        geo.children = [c for c in geo.children if c.name != "Edges"]
        geo.child("Vertices").props = [("d", flat_verts)]
        geo.child("PolygonVertexIndex").props = [("i", index)]
        geo.child("LayerElementNormal").child("Normals").props = [("d", flat_normals)]
        replaced += 1
    assert replaced == len(BRICK_NODES), replaced

    creator = b"GetOut make_block_brick.py"
    for n in nodes:
        if n.name == "Creator":
            n.props = [("S", creator)]
        if n.name == "FBXHeaderExtension":
            n.child("Creator").props = [("S", creator)]
    write_fbx(TARGET, header, nodes, footer)
    print(f"{replaced} bricks, {len(verts)} verts / {len(polys)} polys each -> {TARGET}")


if __name__ == "__main__":
    main()
