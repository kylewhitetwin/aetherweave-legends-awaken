"""The nature models (FBX) as plain numbers for Dump.cs, as Unity imports them. pip install assimp-py"""
import assimp_py as a,numpy as np,struct,glob,os
N=os.environ['AW']+'/Assets/Aetherweave/Resources/Models/Nature/';os.makedirs('models',exist_ok=True)
TEX={'Leaves':'Leaves','Flowers':'Flowers','Leaves_NormalTree':'Leaves_NormalTree_C','Bark_NormalTree':'Bark_NormalTree','ExoticOasisPalm':'LowPolyTextureMap','Green':'LowPolyTextureMap','Leaf_Pine':'Leaf_Pine_C','Leaves_TwistedTree':'Leaves_TwistedTree_C'}
st=lambda s:bytes([len(s)])+s.encode()
for f in glob.glob(N+'*.fbx'):
    s=a.import_file(f,a.Process_Triangulate|a.Process_PreTransformVertices|a.Process_GenNormals);o=struct.pack('i',len(s.meshes))
    for m in s.meshes:
        mn=s.materials[m.material_index].get('NAME','x');v=np.asarray(m.vertices,'f4').reshape(-1,3)*.01;n=np.asarray(m.normals,'f4').reshape(-1,3);t=np.asarray(m.texcoords[0],'f4') if m.texcoords else np.zeros((len(v),2),'f4');t=t.reshape(len(v),-1)[:,:2];i=np.asarray(m.indices,'i4').reshape(-1,3)[:,::-1]
        v=v*[-1,1,1];n=n*[-1,1,1]
        o+=st(mn)+st(TEX.get(mn,mn))+struct.pack('ii',len(v),i.size)+np.hstack([v,n,t]).astype('f4').tobytes()+i.astype('i4').tobytes()
    open('models/'+os.path.basename(f)[:-4]+'.bin','wb').write(o)
