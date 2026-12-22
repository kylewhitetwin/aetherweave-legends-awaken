"""Add tail and cape bone chains to Tezca's Tripo/Mixamo rig and rebind those parts.
usage: python3 addbones.py in.glb out.glb"""
import sys, numpy as np, pygltflib
from scipy.spatial.transform import Rotation as R
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra

src, dst = sys.argv[1], sys.argv[2]
ARMSHARE = float(sys.argv[3]) if len(sys.argv) > 3 else 0.85
FULLARM = len(sys.argv) > 4 and sys.argv[4] == 'full'
g = pygltflib.GLTF2().load(src)
blob = bytearray(g.binary_blob())

def acc(i):
    a = g.accessors[i]; bv = g.bufferViews[a.bufferView]
    dt = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32}[a.componentType]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a.type]
    off = (bv.byteOffset or 0) + (a.byteOffset or 0)
    return np.frombuffer(bytes(blob), dt, a.count * n, off).reshape(a.count, n).copy()

def add_acc(arr, ctype, typ, target=None):
    data = arr.tobytes()
    while len(blob) % 4: blob.append(0)
    off = len(blob); blob.extend(data)
    g.bufferViews.append(pygltflib.BufferView(buffer=0, byteOffset=off, byteLength=len(data), target=target))
    a = pygltflib.Accessor(bufferView=len(g.bufferViews) - 1, componentType=ctype, count=len(arr), type=typ)
    if typ == 'VEC3': a.min = arr.min(0).tolist(); a.max = arr.max(0).tolist()
    g.accessors.append(a)
    return len(g.accessors) - 1

def local(n):
    if n.matrix: return np.array(n.matrix).reshape(4, 4).T
    M = np.eye(4); M[:3, :3] = R.from_quat(n.rotation or [0, 0, 0, 1]).as_matrix() * np.array(n.scale or [1, 1, 1])
    M[:3, 3] = n.translation or [0, 0, 0]; return M

parent = {c: i for i, n in enumerate(g.nodes) for c in (n.children or [])}
def world(i):
    return world(parent[i]) @ local(g.nodes[i]) if i in parent else local(g.nodes[i])
node = {n.name: i for i, n in enumerate(g.nodes)}
sk = g.skins[0]
jidx = {g.nodes[j].name: k for k, j in enumerate(sk.joints)}
IB = acc(sk.inverseBindMatrices).reshape(-1, 4, 4).transpose(0, 2, 1).astype(np.float64)

new_ib = []
def add_bone(name, parent_name, pos):
    """bone with world rotation = identity at world position pos"""
    pi = node[parent_name]; PW = world(pi)
    Wm = np.eye(4); Wm[:3, 3] = pos
    L = np.linalg.inv(PW) @ Wm
    sc = np.linalg.norm(L[:3, :3], axis=0)
    n = pygltflib.Node(name=name, translation=L[:3, 3].tolist(),
                       rotation=R.from_matrix(L[:3, :3] / sc).as_quat().tolist(), scale=sc.tolist())
    g.nodes.append(n); ni = len(g.nodes) - 1
    g.nodes[pi].children = (g.nodes[pi].children or []) + [ni]
    parent[ni] = pi; node[name] = ni
    sk.joints.append(ni); jidx[name] = len(sk.joints) - 1
    new_ib.append(np.linalg.inv(Wm))
    return name

def prim(mesh_node):
    return g.meshes[g.nodes[node[mesh_node]].mesh].primitives[0]

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def chain_weights(s, names, base=None):
    """s in [0,1] along a chain of bones (names). Linear blend between bone centres;
    below the first centre, blend from `base` (if given)."""
    N = len(names); out = {}
    centres = (np.arange(N) + 0.5) / N
    f = np.interp(s, centres, np.arange(N))  # fractional bone index
    i0 = np.clip(np.floor(f).astype(int), 0, N - 1); i1 = np.clip(i0 + 1, 0, N - 1); t = f - np.floor(f)
    W = np.zeros((len(s), N)); r = np.arange(len(s))
    np.add.at(W, (r, i0), 1 - t); np.add.at(W, (r, i1), t)
    if base is not None:
        b = 1 - smooth(0, centres[0], s)
        W *= (1 - b)[:, None]
        out[base] = b
    for k, nm in enumerate(names): out[nm] = W[:, k]
    return out

SMOOTH = 3   # passes of neighbour averaging on the cape's new weights (owner, 21 Dec: a tidier hem)

def smooth_weights(p, W):
    """average each vertex's weights with its mesh neighbours (welded by position), a few passes"""
    v = acc(p.attributes.POSITION).astype(np.float64); f = acc(p.indices).reshape(-1, 3).astype(int)
    key = np.round(v / 1e-4).astype(np.int64); _, uid = np.unique(key, axis=0, return_inverse=True); uid = uid.ravel()
    e = np.r_[f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]; a, b = uid[e[:, 0]], uid[e[:, 1]]; nu = uid.max() + 1
    A = coo_matrix((np.ones(2 * len(a)), (np.r_[a, b], np.r_[b, a])), shape=(nu, nu)).tocsr()
    deg = np.asarray(A.sum(1)).ravel() + 1e-9
    Wu = np.zeros((nu, W.shape[1])); np.add.at(Wu, uid, W); cnt = np.bincount(uid, minlength=nu)[:, None]; Wu /= np.maximum(cnt, 1)
    for _ in range(SMOOTH): Wu = 0.5 * Wu + 0.5 * (A @ Wu) / deg[:, None]
    return Wu[uid]

def set_weights(p, region, newmap, c, smooth_it=False):
    """blend original weights (1-c) with new joint weights (c, dict name->array over region)"""
    v = acc(p.attributes.POSITION); J = acc(p.attributes.JOINTS_0).astype(int); Wt = acc(p.attributes.WEIGHTS_0).astype(np.float64)
    nj = len(sk.joints)
    full = np.zeros((len(v), nj)); r = np.arange(len(v))
    for k in range(4): np.add.at(full, (r, J[:, k]), Wt[:, k])
    blend = np.zeros((len(v), nj))
    for nm, w in newmap.items(): blend[region, jidx[nm]] += w
    cc = np.zeros(len(v)); cc[region] = c
    full = full * (1 - cc)[:, None] + blend * cc[:, None]
    if smooth_it: full = smooth_weights(p, full)
    top = np.argsort(-full, axis=1)[:, :4]
    tw = np.take_along_axis(full, top, 1); tw /= tw.sum(1, keepdims=True)
    order = np.argsort(top, axis=1)  # keep tidy ordering
    p.attributes.JOINTS_0 = add_acc(top.astype(np.uint8), 5121, 'VEC4', 34962)
    p.attributes.WEIGHTS_0 = add_acc(tw.astype(np.float32), 5126, 'VEC4', 34962)

# ---------------- tail ----------------
p = prim('Mesh_5'); v = acc(p.attributes.POSITION).astype(np.float64); f = acc(p.indices).reshape(-1, 3).astype(int)
# weld by position so UV seams don't split the graph
key = np.round(v / 1e-4).astype(np.int64); _, uid = np.unique(key, axis=0, return_inverse=True); uid = uid.ravel()
e = np.r_[f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]; a, b = uid[e[:, 0]], uid[e[:, 1]]
d = np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1); nu = uid.max() + 1
G = coo_matrix((np.r_[d, d] + 1e-9, (np.r_[a, b], np.r_[b, a])), shape=(nu, nu)).tocsr()
base_pt = np.array([0.0, 0.42, 0.05])
seeds = np.unique(uid[np.linalg.norm(v - base_pt, axis=1) < np.linalg.norm(v - base_pt, axis=1).min() + 0.012])
geo = dijkstra(G, indices=seeds, min_only=True)[uid]
assert np.isfinite(geo).all(), 'tail mesh not connected'
s = geo / geo.max()
NT = 7
tail = []
prev = 'mixamorig:Hips'
for k in range(NT + 1):
    q = k / NT
    band = np.abs(s - q) < 0.035
    if k == NT: band = s > 0.97
    if k == 0: band = s < 0.03
    pos = v[band].mean(0)
    nm = add_bone(f'tail_{k + 1:02d}' if k < NT else 'tail_end', prev, pos)
    tail.append(nm); prev = nm
p.attributes  # noqa
set_weights(p, np.arange(len(v)), chain_weights(s, tail[:NT], base='mixamorig:Hips'), np.ones(len(v)))
print('tail joints', [np.round(world(node[t])[:3, 3], 3).tolist() for t in tail])

# ---------------- cape ----------------
heights = [0.64, 0.52, 0.40, 0.28, 0.16]
cape_v = np.vstack([acc(prim(m).attributes.POSITION) for m in ('Mesh_2', 'Mesh_8')]).astype(np.float64)
chains = {}
for side, x in (('L', 0.16), ('M', 0.0), ('R', -0.16)):
    prev = 'mixamorig:Spine2'; names = []
    for k, y in enumerate(heights):
        near = cape_v[(np.abs(cape_v[:, 1] - y) < 0.03) & (np.abs(cape_v[:, 0] - x) < 0.05)]
        z = near[:, 2].min() + 0.025 if len(near) else -0.02
        nm = add_bone(f'cape_{side}_{k + 1:02d}' if k < len(heights) - 1 else f'cape_{side}_end', prev, np.array([x, y, z]))
        names.append(nm); prev = nm
    chains[side] = names
    print('cape', side, [np.round(world(node[t])[:3, 3], 3).tolist() for t in names])

for m in ('Mesh_2', 'Mesh_8'):
    p = prim(m); v = acc(p.attributes.POSITION).astype(np.float64)
    y, x = v[:, 1], v[:, 0]
    # vertical position along the cape chains
    sv = np.clip((heights[0] - y) / (heights[0] - heights[-1]), 0, 1)
    # horizontal share between the three chains
    hx = {sd: np.exp(-((x - cx) / 0.09) ** 2) for sd, cx in (('L', 0.16), ('M', 0.0), ('R', -0.16))}
    tot = sum(hx.values())
    newmap = {}
    for sd, names in chains.items():
        cw = chain_weights(sv, names[:-1])
        for nm, w in cw.items(): newmap[nm] = newmap.get(nm, 0) + w * hx[sd] / tot
    # top of the cape: hang from the upper back and shoulders instead of the arms
    side = np.where(x > 0, 'mixamorig:LeftShoulder', 'mixamorig:RightShoulder')
    sidearm = np.where(x > 0, 'mixamorig:LeftArm', 'mixamorig:RightArm')
    top = 1 - smooth(0.66, 0.56, y)  # 1 at the top, 0 below 0.56
    sh = smooth(0.03, 0.10, np.abs(x))
    # owner, 21 Dec: the cape must curl down over the shoulders when the arms drop, so across the top it rolls
    # from the upper back (middle) over the collarbone onto the upper arm (outer edge)
    armw = smooth(0.08, 0.20, np.abs(x)) * smooth(0.58, 0.68, y) * ARMSHARE
    for nm in list(newmap): newmap[nm] = newmap[nm] * (1 - top)
    newmap['mixamorig:Spine2'] = newmap.get('mixamorig:Spine2', 0) + top * (1 - sh)
    for nm in ('mixamorig:LeftShoulder', 'mixamorig:RightShoulder'):
        newmap[nm] = newmap.get(nm, 0) + top * sh * (1 - armw) * (side == nm)
    for nm in ('mixamorig:LeftArm', 'mixamorig:RightArm'):
        newmap[nm] = newmap.get(nm, 0) + top * sh * armw * (sidearm == nm)
    if FULLARM:
        # variant: the sides follow the upper arm all the way down the cape, not just across the top
        # upper third fully on the arm, then a smaller share all the way down so the lower sides hang in line instead of flaring
        vf = 0.3 + (1 - 0.3) * smooth(0.46, 0.58, y)
        full = smooth(0.08, 0.20, np.abs(x)) * vf * ARMSHARE * (1 - top)
        for nm in list(newmap): newmap[nm] = newmap[nm] * (1 - full)
        for nm in ('mixamorig:LeftArm', 'mixamorig:RightArm'):
            newmap[nm] = newmap.get(nm, 0) + full * (sidearm == nm)
    set_weights(p, np.arange(len(v)), newmap, np.ones(len(v)), smooth_it=True)

# ---------------- write ----------------
allib = np.concatenate([IB, np.array(new_ib)], 0).transpose(0, 2, 1).astype(np.float32).reshape(-1, 16)
sk.inverseBindMatrices = add_acc(allib, 5126, 'MAT4')
while len(blob) % 4: blob.append(0)
g.buffers[0].byteLength = len(blob)
g.set_binary_blob(bytes(blob))
g.save(dst)
print('joints', len(sk.joints))
