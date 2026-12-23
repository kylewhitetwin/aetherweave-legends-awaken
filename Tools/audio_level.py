import subprocess,numpy as np,pyloudnorm as pyln,sys,os,json
def load(f,ch=2):
    raw=subprocess.run(['ffmpeg','-v','error','-i',f,'-f','f32le','-ac',str(ch),'-ar','44100','-'],capture_output=True).stdout
    return np.frombuffer(raw,np.float32).reshape(-1,ch)
def maxM(x):
    m=pyln.Meter(44100,block_size=0.4); n=len(x); w=int(0.4*44100); hop=int(0.05*44100)
    if n<w: x=np.vstack([x,np.zeros((w-n,x.shape[1]),np.float32)]); n=w
    best=-99
    for i in range(0,n-w+1,hop):
        seg=x[i:i+w]
        if np.abs(seg).max()<1e-5: continue
        try: best=max(best,m.integrated_loudness(seg))
        except Exception: pass
    return best
def integ(x): return pyln.Meter(44100).integrated_loudness(x)
def probe(f):
    j=json.loads(subprocess.run(['ffprobe','-v','error','-show_streams','-of','json',f],capture_output=True,text=True).stdout)['streams'][0]
    return j
