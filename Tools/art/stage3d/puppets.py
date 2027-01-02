"""Draws the enemy puppets outside Unity, from the game's own code (EnemyPuppet.cs).  python3 Tools/art/stage3d/puppets.py <out dir> [id ...]
Writes poses.jpg (rest, wind-up, blow, hurt, guard) and frames for a film. Needs Tools/sim/build/rt.dll (score.sh or test.sh makes it)."""
import sys, os, subprocess, struct, glob
import numpy as np, moderngl
from PIL import Image, ImageDraw, ImageFont
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..')); O = sys.argv[1]; B = R + '/Tools/sim/build'; G = 21; W, H = 560, 560
os.makedirs(O + '/bin', exist_ok=True)
subprocess.check_call(['mcs', '-nowarn:0649,0414,0169', '-out:' + B + '/pup.exe', '-r:' + B + '/rt.dll', R + '/Tools/art/stage3d/Puppets.cs']); subprocess.check_call(['mono', B + '/pup.exe', O + '/bin'])
ctx = moderngl.create_standalone_context(backend='egl')
prog = ctx.program(vertex_shader='#version 330\nin vec2 p;in vec2 t;out vec2 u;uniform vec4 v;void main(){u=t;gl_Position=vec4(p*v.xy+v.zw,0,1);}', fragment_shader='#version 330\nin vec2 u;out vec4 o;uniform sampler2D x;uniform float f;void main(){vec4 c=texture(x,u);o=vec4(mix(c.rgb,vec3(.85,.16,.12)*c.a,f),c.a);}')
idx = np.array([[j*G+i, (j+1)*G+i, (j+1)*G+i+1, j*G+i, (j+1)*G+i+1, j*G+i+1] for j in range(G-1) for i in range(G-1)], 'i4').ravel()
uv = np.array([[i/20, j/20] for j in range(G) for i in range(G)], 'f4'); fbo = ctx.simple_framebuffer((W*2, H*2), 4); ctx.enable(moderngl.BLEND); ctx.blend_func = moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA
def load(id):
    d = open(O + '/bin/' + id + '.bin', 'rb').read(); n = 5 + G*G*8; return [(chr(d[k]), struct.unpack_from('f', d, k+1)[0], np.frombuffer(d, 'f4', G*G*2, k+5).reshape(-1, 2)) for k in range(0, len(d), n)]
def texture(id):
    im = Image.open(R + '/Assets/Aetherweave/Art/Enemies/' + id + '.png').convert('RGBA'); q = np.asarray(im, 'f4'); im = Image.fromarray(np.uint8(np.dstack([q[..., :3]*q[..., 3:]/255, q[..., 3:]]))); t = ctx.texture(im.size, 4, im.tobytes()); t.build_mipmaps(); t.filter = moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR; t.repeat_x = t.repeat_y = False; return t
def draw(t, fr):
    fbo.use(); fbo.clear(0, 0, 0, 0); t.use(); prog['v'] = (2/1500., 2/1500., 0, -2*(1150-750)/1500. * -1 - 0); prog['f'] = float(fr[1])
    v = ctx.buffer(np.hstack([fr[2], uv]).astype('f4').tobytes()); va = ctx.vertex_array(prog, [(v, '2f 2f', 'p', 't')], ctx.buffer(idx.tobytes())); va.render(); va.release(); v.release()
    return Image.frombytes('RGBa', (W*2, H*2), fbo.read(components=4)).resize((W, H), Image.LANCZOS)
ids = sys.argv[2:] or [os.path.basename(p)[:-4] for p in sorted(glob.glob(O + '/bin/*.bin'))]
if __name__ == '__main__':
    F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 15); P = (('rest', 5), ('wind-up', 21+5), ('blow', 21+10), ('hurt', 21+34+3), ('guard', 21+34+27+5)); s = 250
    S = Image.new('RGB', (len(P)*s*2, ((len(ids)+1)//2)*s), (118, 130, 120)); d = ImageDraw.Draw(S)
    for k, id in enumerate(ids):
        t = texture(id); fr = load(id)
        for c, (n, f) in enumerate(P):
            im = draw(t, fr[f]).resize((s, s), Image.LANCZOS); x, y = (k % 2)*len(P)*s + c*s, k//2*s; r, g, b, a = im.split(); a8 = np.asarray(a, 'f4')[..., None]/255; base = np.asarray(S.crop((x, y, x+s, y+s)), 'f4'); S.paste(Image.fromarray(np.uint8(np.clip(np.asarray(im, 'f4')[..., :3] + base*(1-a8), 0, 255))), (x, y)); d.text((x+4, y+4), (id + ' ' if c == 0 else '') + n, font=F, fill='white')
    S.save(O + '/poses.jpg', quality=88)
