"""Builds the realistic oilman: sculpts him, bakes the detail to a lighter mesh and renders pictures.

blender --background --factory-startup --python Tools/Blender/realistic_man.py -- body,face,hands,chest,side,eye,back
Pictures and textures go to SAMPLE_OUT, or to oil_models in the temp folder.
"""
import os,sys,time
HERE=os.path.dirname(os.path.abspath(__file__)); import tempfile
OUT=os.environ.setdefault('SAMPLE_OUT',os.path.join(tempfile.gettempdir(),'oil_models')).replace('\\','/')
for d in ('tex','man'): os.makedirs(os.path.join(OUT,d),exist_ok=True)
src=open(os.path.join(HERE,'realistic_samples.py')).read().split('# ---------- stage')[0]; exec(src)
import openvdb
from mathutils.bvhtree import BVHTree
T0=time.time(); say=lambda *a: print('>>',round(time.time()-T0,1),*a,flush=True)
view=sys.argv[sys.argv.index('--')+1]
A=lambda *v: np.array(v,np.float32)
# ---------- solid sculpting: distance fields joined softly, on the half x>=0
class Field:
    def __init__(s,lo,hi,h):
        n=[int(round((hi[i]-lo[i])/h)) for i in range(3)]; s.lo,s.h,s.n=lo,h,n
        ax=[(lo[i]+(np.arange(n[i])+.5)*h).astype(np.float32) for i in range(3)]
        s.x,s.y,s.z=ax[0][:,None,None],ax[1][None,:,None],ax[2][None,None,:]; s.d=np.full(n,1.,np.float32)
    def ell(s,c,r):
        a,b,e=s.x-c[0],s.y-c[1],s.z-c[2]; k0=np.sqrt((a/r[0])**2+(b/r[1])**2+(e/r[2])**2); k1=np.sqrt((a/r[0]**2)**2+(b/r[1]**2)**2+(e/r[2]**2)**2)+1e-9; return k0*(k0-1)/k1
    def cap(s,a,b,ra,rb):
        a,b=A(*a),A(*b); d=b-a; px,py,pz=s.x-a[0],s.y-a[1],s.z-a[2]; t=np.clip((px*d[0]+py*d[1]+pz*d[2])/float(d@d),0,1); return np.sqrt((px-t*d[0])**2+(py-t*d[1])**2+(pz-t*d[2])**2)-(ra+(rb-ra)*t)
    def chain(s,P,k=.004):
        o=None
        for p,q in zip(P,P[1:]): e=s.cap(p[:3],q[:3],p[3],q[3]); o=e if o is None else smin(o,e,k)
        return o
    def add(s,e,k): s.d=smin(s.d,e,k)
    def cut(s,e,k): s.d=-smin(-s.d,e,k)
    def mesh(s,mirror=True):
        d=np.broadcast_to(s.d,s.n); lo=list(s.lo)
        if mirror: d=np.concatenate([d[::-1],d],0); lo[0]=-(s.lo[0]+s.n[0]*s.h)
        g=openvdb.FloatGrid(1.0); g.copyFromArray(np.ascontiguousarray(np.clip(d,-1,1),np.float32)); p,q=g.convertToQuads(isovalue=0); return (np.array(p)+.5)*s.h+np.array(lo),np.array(q)[:,::-1]
def smin(a,b,k):
    if k<=0: return np.minimum(a,b)
    h=np.maximum(k-np.abs(a-b),0)/k; return np.minimum(a,b)-h*h*k*.25
class Noise:
    def __init__(s,seed): s.g=np.random.default_rng(seed).uniform(-1,1,(32,32,32))
    def __call__(s,P):
        i=np.floor(P).astype(int); f=P-i; f=f*f*(3-2*f); o=0
        for a in (0,1):
            for b in (0,1):
                for c in (0,1): o=o+s.g[(i[:,0]+a)%32,(i[:,1]+b)%32,(i[:,2]+c)%32]*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
        return o
N1,N2,N3=Noise(1),Noise(2),Noise(3)
def normals(P,Q):
    n=np.cross(P[Q[:,2]]-P[Q[:,0]],P[Q[:,3]]-P[Q[:,1]]); o=np.zeros_like(P)
    for i in range(4): np.add.at(o,Q[:,i],n)
    return o/(np.linalg.norm(o,axis=1,keepdims=True)+1e-12)
def obj(name,P,Q,m=None,col=None,smooth=True):
    me=bpy.data.meshes.new(name); me.vertices.add(len(P)); me.vertices.foreach_set('co',P.astype(np.float32).ravel()); me.loops.add(Q.size); me.loops.foreach_set('vertex_index',Q.astype(np.int32).ravel()); me.polygons.add(len(Q)); me.polygons.foreach_set('loop_start',np.arange(0,Q.size,4,dtype=np.int32)); me.update(calc_edges=True); me.validate()
    if col is not None: a=me.color_attributes.new('Var','FLOAT_COLOR','POINT'); a.data.foreach_set('color',np.c_[col,np.ones(len(P))].astype(np.float32).ravel())
    me.shade_smooth(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.parent=ROOT
    if m: me.materials.append(m)
    return o
def reduce(o,tris):
    o.data.calc_loop_triangles(); md=o.modifiers.new('d','DECIMATE'); md.ratio=min(1,tris/len(o.data.loop_triangles)); 
    bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me; me.shade_smooth(); me.calc_loop_triangles(); COUNT[CUR]=COUNT.get(CUR,0)+len(me.loop_triangles); return o
def boxuv(o,s,axis=2):
    me=o.data; n=np.empty(len(me.polygons)*3); me.polygons.foreach_get('normal',n); n=np.abs(n.reshape(-1,3)); n[:,2]*=.4; d=n.argmax(1); co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    lv=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',lv); tot=np.empty(len(me.polygons),int); me.polygons.foreach_get('loop_total',tot); d=np.repeat(d,tot); p=co[lv]; uv=np.where((d==0)[:,None],p[:,[2,1]],np.where((d==1)[:,None],p[:,[2,0]],p[:,[1,0]]))*s
    l=me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]; l.data.foreach_set('uv',uv.astype(np.float32).ravel())
tolin=lambda c: np.where(np.asarray(c)<=.04045,np.asarray(c)/12.92,((np.asarray(c)+.055)/1.055)**2.4)
ss=lambda a,l,h:(lambda t:t*t*(3-2*t))(np.clip((a-l)/(h-l),0,1))
def poly(P2,pts,w):
    """Soft line through points in 2D: 1 on it, 0 beyond w."""
    o=np.full(len(P2),9.)
    for a,b in zip(pts,pts[1:]):
        a,b=np.array(a),np.array(b); d=b-a; t=np.clip(((P2-a)@d)/(d@d),0,1); o=np.minimum(o,np.linalg.norm(P2-a-t[:,None]*d,axis=1))
    return np.exp(-(o/w)**2)
# ---------- cloth without blotches: twill, and herringbone tweed
def cloths():
    fine=nz(150,150,.8); br=np.where((np.floor(V*20)%2)==0,1,-1); tw=np.sin(2*np.pi*(V*150+br*U*150)); tb=np.sin(2*np.pi*(V*170+U*170)); fl=sm(nz(120,120,.6),1.9,2.6)
    c=np.repeat((.66+.085*tw+.05*fine)[...,None],3,2)+fl[...,None]*np.array((.2,.15,.08)); T['tweed']=save('Tweed',c,.7*tw+.35*fine,.92+0*tw,.6)
    c=np.repeat((.70+.045*tb+.04*fine)[...,None],3,2); T['twill']=save('Twill',c,.6*tb+.3*fine,.86+0*tb,.5)
    c=np.repeat((.80+.02*wv+.02*fine)[...,None],3,2); T['linen']=save('Linen',c,.4*wv+.2*fine,.85+0*tb,.35)
    g=nz(70,70,1.0); cr=1-sm(np.abs(nz(26,26,1.0)),0,.16); c=np.repeat((.70+.05*g-.16*cr+.06*nz(6,6,1.3))[...,None],3,2); T['leather']=save('Leather',c,.4*g-.7*cr,.48+.12*cr+.05*g,.7)
# ---------- baking from the sculpt to the game mesh
def bake(hi,tris,name,size,rough,pores,stub=True):
    sc=bpy.context.scene; lo=hi.copy(); lo.data=hi.data.copy(); sc.collection.objects.link(lo); reduce(lo,tris); lo.name=name
    for o in bpy.context.selected_objects: o.select_set(False)
    bpy.context.view_layer.objects.active=lo; lo.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(70),island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
    m=bpy.data.materials.new('hi'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); out=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); L=nt.links.new; new=nt.nodes.new
    at=new('ShaderNodeVertexColor'); at.layer_name='Var'; geo=new('ShaderNodeTexCoord')
    def tex(sc_,det=2): n=new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=sc_; n.inputs['Detail'].default_value=det; L(geo.outputs['Object'],n.inputs['Vector']); return n.outputs[0]
    def mth(op,a,b_,c=None):
        n=new('ShaderNodeMath'); n.operation=op
        for i,v in enumerate((a,b_)): 
            if isinstance(v,(int,float)): n.inputs[i].default_value=v
            else: L(v,n.inputs[i])
        return n.outputs[0]
    fine=tex(900); mid=tex(260,3); st=new('ShaderNodeTexVoronoi'); st.inputs['Scale'].default_value=780; L(geo.outputs['Object'],st.inputs['Vector'])
    ma=new('ShaderNodeAttribute'); ma.attribute_name='Beard'; dots=mth('MULTIPLY',mth('LESS_THAN',st.outputs['Distance'],.30),ma.outputs['Fac'])
    fac=mth('SUBTRACT',mth('ADD',mth('MULTIPLY',mid,.34),.83),mth('MULTIPLY',dots,.42)); mx=new('ShaderNodeVectorMath'); mx.operation='SCALE'; L(at.outputs[0],mx.inputs[0]); L(fac,mx.inputs['Scale'])
    em=new('ShaderNodeEmission'); L(mx.outputs[0],em.inputs[0]); bp=new('ShaderNodeBump'); bp.inputs['Distance'].default_value=pores; bp.inputs['Strength'].default_value=1; L(mth('ADD',mth('MULTIPLY',fine,.6),mid),bp.inputs['Height']); L(bp.outputs[0],b.inputs['Normal'])
    hi.data.materials.clear(); hi.data.materials.append(m)
    lm=bpy.data.materials.new('MAT_'+name); lm.use_nodes=True; ln=lm.node_tree; lb=next(n for n in ln.nodes if n.type=='BSDF_PRINCIPLED'); ims={}
    for tag in ('BC','N'):
        im=bpy.data.images.new(f'T_{name}_{tag}',size,size); im.colorspace_settings.name='sRGB' if tag=='BC' else 'Non-Color'; n=ln.nodes.new('ShaderNodeTexImage'); n.image=im; ims[tag]=n
    lo.data.materials.clear(); lo.data.materials.append(lm); hi.select_set(True); sc.render.engine='CYCLES'; sc.cycles.samples=4; sc.cycles.device='CPU'; sc.render.bake.use_selected_to_active=True; sc.render.bake.cage_extrusion=.0020; sc.render.bake.max_ray_distance=.0045; sc.render.bake.margin=12
    ln.nodes.active=ims['N']; bpy.ops.object.bake(type='NORMAL'); L(em.outputs[0],out.inputs['Surface']); ln.nodes.active=ims['BC']; bpy.ops.object.bake(type='EMIT')
    for tag,n in ims.items(): n.image.filepath_raw=f'{OUT}/tex/T_{name}_{tag}.png'; n.image.file_format='PNG'; n.image.save()
    nm=ln.nodes.new('ShaderNodeNormalMap'); ln.links.new(ims['N'].outputs[0],nm.inputs['Color']); ln.links.new(nm.outputs[0],lb.inputs['Normal']); ln.links.new(ims['BC'].outputs[0],lb.inputs['Base Color']); lb.inputs['Roughness'].default_value=rough; lb.inputs['Subsurface Weight'].default_value=.12; lb.inputs['Subsurface Radius'].default_value=(.006,.0022,.0012); lb.inputs['Subsurface Scale'].default_value=1.; lb.inputs['Specular IOR Level'].default_value=.42
    bpy.data.objects.remove(hi); say(name,'baked'); return lo
EY=1.6655
def head():
    f=Field((0,-.135,-.215),(.094,.125,.130),.00105); E=lambda x,F,z,a,b,c: f.ell((x,-F,z),(a,b,c)); C=lambda p,q,a,b: f.cap((p[0],-p[1],p[2]),(q[0],-q[1],q[2]),a,b)
    f.d=E(0,-.010,.032,.0755,.096,.084); f.add(E(0,.034,.036,.060,.054,.046),.03)                                   # skull, forehead
    f.add(E(0,.030,-.040,.054,.050,.062),.03); f.add(E(0,.032,-.072,.041,.043,.040),.02)                            # face, lower face
    f.add(C((.0555,-.002,-.018),(.0505,.004,-.070),.0125,.0125),.018); f.add(C((.0505,.004,-.072),(.018,.068,-.103),.0115,.0125),.018)  # jaw
    f.add(C((.0625,.018,-.017),(.045,.057,-.026),.0085,.0125),.018)                                                # cheekbone
    f.add(E(.030,.060,-.050,.018,.018,.020),.016)                                                                  # cheek
    f.add(C((.007,.0785,.0125),(.030,.0755,.0175),.0085,.0085),.010); f.add(C((.030,.0755,.0175),(.050,.055,.011),.0085,.007),.010)     # brow
    f.cut(E(.0325,.0935,-.002,.0185,.0185,.0115),.012); f.cut(E(.0155,.0915,-.001,.0065,.012,.010),.008)             # socket, inner corner
    f.cut(E(.078,.050,.022,.012,.028,.026),.016)                                                                   # temple
    f.cut(E(.058,.058,-.058,.013,.022,.020),.020)                                                                   # hollow cheek
    f.add(E(0,.064,-.071,.029,.028,.022),.014)                                                                     # muzzle
    f.add(C((0,.0785,.006),(0,.0925,-.018),.0062,.0072),.009); f.add(C((0,.0925,-.018),(0,.1035,-.039),.0072,.0078),.006); f.add(E(0,.1030,-.0408,.0088,.0088,.0078),.006)
    f.add(E(.0118,.0935,-.0455,.0062,.0105,.0078),.006); f.add(C((0,.104,-.048),(0,.0915,-.0545),.0040,.0045),.005)   # wings, septum
    f.cut(E(.0066,.0975,-.0528,.0034,.0065,.0042),.002)                                                             # nostril
    f.cut(C((0,.0985,-.0565),(0,.0968,-.0645),.0020,.0026),.004)                                                    # groove under the nose
    f.add(C((.003,.0905,-.0688),(.022,.0785,-.0728),.0052,.0022),.005); f.add(C((0,.0885,-.0795),(.020,.0775,-.0750),.0062,.0022),.005)  # lips
    f.cut(C((0,.0975,-.0738),(.012,.0925,-.0733),.0011,.0011),.002); f.cut(C((.012,.0925,-.0733),(.0255,.0785,-.0752),.0011,.0016),.002)
    f.cut(E(0,.0945,-.0905,.017,.0065,.0042),.008); f.add(E(0,.0775,-.1035,.0195,.0165,.0130),.014); f.cut(E(0,.0965,-.106,.0030,.004,.007),.008)
    eye=(.0315,-.0692,0.); f.add(f.ell(eye,(.0141,)*3),.0045)
    dx=f.x-eye[0]; t=np.clip(1-(dx/.0136)**2,0,1); up=.0036*t**.60+dx*.04; dn=-.0043*t**.8+dx*.04                    # lids open in an almond
    al=np.maximum(np.maximum(f.z-up,dn-f.z),np.maximum(np.abs(dx)-.0134,f.y+.066)); f.cut(np.maximum(al,-.05),.0012)
    # ear: a leaning dish with a rolled rim
    c=lambda a,b,o:(.0735+o-.38*b*.5+.012*(b/.03 if b>0 else 0)*.3,-(-.004-a*.95-.16*b),-.008+b); P=[(-.009,-.006),(-.011,.012),(-.004,.027),(.009,.031),(.019,.022),(.0205,.006),(.015,-.012),(.006,-.025)]
    ear=f.ell((.0745,.012,-.006),(.0052,.0165,.0285)); ear=-smin(-ear,f.ell((.0815,.008,-.008),(.0062,.0085,.0125)),.004)
    rim=f.chain([(.0765+.0065*max(0,a+.006)/.025,.004+a+.002,-.007+b,.0030) for a,b in P],.002); ear=smin(ear,rim,.004); ear=smin(ear,f.chain([(.0800,.017,-.020,.0024),(.0815,.0165,-.002,.0026),(.080,.012,.010,.0022)],.002),.003); ear=smin(ear,f.ell((.0725,.0045,-.031),(.0042,.0068,.0080)),.005); ear=smin(ear,f.ell((.0755,-.0035,-.010),(.0038,.0038,.0058)),.003)
    f.add(ear,.007)
    f.add(f.cap((0,.022,-.05),(0,.034,-.23),.050,.053),.022); f.add(C((.054,-.024,-.050),(.012,.018,-.215),.0105,.0085),.012); f.add(E(0,.0205,-.146,.0085,.011,.012),.010)
    P,Q=f.mesh(); say('head sculpted',len(P)); n=normals(P,Q); x,F,z=P[:,0].copy(),-P[:,1],P[:,2]; x=x+.0012*N1(P*18); ax=np.abs(x); f2=np.c_[ax,z]; front=ss(F,.02,.05); d=np.zeros(len(P))
    fold=poly(f2,[(.0165,-.041),(.0225,-.052),(.0285,-.066),(.0295,-.076)],.0026)*front; bag=poly(f2,[(.0185,-.0085),(.027,-.0140),(.038,-.0135),(.044,-.008)],.0016)*front; lid=poly(f2,[(.0175,.0040),(.024,.0092),(.034,.0102),(.045,.0050)],.0012)*front
    crow=sum(poly(f2,[(.0485,.002*k),(.0600,.0065*k-.001)],.0010) for k in (-1,0,1))*ss(F,.01,.03)
    lines=sum(poly(np.c_[x,z],[(-.040,h-.002),(-.018,h+.0025),(0,h+.0005+.001*k),(.02,h+.003),(.041,h-.003)],.0012) for k,h in enumerate((.036,.0445,.0525)))*front; frown=poly(f2,[(.0050,.011),(.0062,.024)],.0012)*front
    neckl=sum(poly(f2,[(0,h),(.03,h+.006),(.05,h+.014)],.0014) for h in (-.133,-.158))*ss(F,-.03,.0)
    d-=.0019*fold+.0008*bag+.0009*lid+.0006*crow+.00065*lines+.0011*frown+.0008*neckl; d+=.0009*N1(P*55)+.0005*N2(P*130)+.00022*N3(P*330); side=.0016*np.sign(P[:,0])*ss(ax,.012,.03); d+=side*.35; P=P+n*d[:,None]; P[:,0]+=.0016*np.exp(-((z+.03)/.022)**2)*ss(F,.085,.1)
    col=np.tile(np.array((.655,.475,.375)),(len(P),1)); tint=lambda m,c,k: col.__iadd__((np.array(c)-col)*(np.clip(m,0,1)*k)[:,None])
    tint(ss(N1(P*22+3),-.2,.8),(.59,.43,.34),.45); tint(np.exp(-((ax-.043)/.017)**2-((z+.034)/.018)**2)*front,(.65,.41,.33),.40); tint(np.exp(-(ax/.015)**2-((z+.042)/.012)**2)*front,(.65,.41,.33),.45); tint(ss(ax,.071,.079)*(z<.03),(.68,.39,.31),.55); tint(ss(z,.02,.06)*front,(.63,.44,.33),.4)
    tint(np.exp(-((ax-.031)/.019)**2-((z-.001)/.0125)**2)*front,(.54,.37,.30),.35); tint(poly(f2,[(.0175,.0012),(.024,.0036),(.031,.0044),(.039,.0040),(.0460,.0016)],.0010)*front,(.15,.09,.07),.8); lipm=np.exp(-((np.abs(z+.0745)/(.0085*np.clip(1-(ax/.026)**2,.05,1)**.5))**4))*(ax<.026)*front; tint(lipm,(.56,.35,.30),.7); tint(poly(f2,[(0,-.0737),(.024,-.0750)],.0010)*front,(.22,.10,.09),.8)
    tint(fold+bag*.3+lid*.7+crow*.6+lines*.55+frown*.8+neckl*.5,(.43,.27,.21),.42); beard=np.clip(ss(-z,.042,.062)*ss(F,-.012,.012)*(1-ss(-z,.128,.150)),0,1)*(1-lipm); beard*=1-np.exp(-((ax-.036)/.012)**2-((z+.044)/.012)**2)*.8; tint(beard,(.43,.36,.32),.42)
    hl=np.maximum(-.004+.036*ss(z,.012,.050),np.where((z>-.020)&(z<.03),.020,-.9)); hair=np.clip(ss(hl-F+.006*N2(P*160),-.002,.007)*ss(z,-.060,-.045)+ss(z,.070,.078),0,1)*(1-ss(ax,.0745,.077)*(z<.03)*(z>-.045)*(F<.02)*(F>-.03)); tint(hair,(.20,.145,.11),.9); tint(np.exp(-((ax-.0066)/.0036)**2-((z+.0535)/.0035)**2)*(F>.085),(.16,.07,.06),.85)
    P[:,2]+=EY; o=obj('hi',P,Q,col=tolin(np.clip(col,0,1))); a=o.data.attributes.new('Beard','FLOAT','POINT'); a.data.foreach_set('value',beard.astype(np.float32)); tree=BVHTree.FromPolygons(P.tolist(),Q.tolist()); lo=bake(o,14000,'Oilman_Head',2048,.56,.00022); return tree
def eyes():
    for sd in (-1,1):
        bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=48,v_segments=40,radius=1); vc=bm.loops.layers.color.new('Var'); uv=bm.loops.layers.uv.new('UVMap'); rn=random.Random(2); st=[rn.uniform(.6,1.25) for _ in range(48)]
        cs={}
        for v in bm.verts:
            t=math.degrees(math.acos(max(-1,min(1,v.co.z)))); a=int((math.atan2(v.co.y,v.co.x)/(2*math.pi)%1)*48)%48; r=.0121*(1+.045*max(0,1-(t/31)**2)); q=v.co.copy()*r
            c=(.012,.010,.010) if t<11 else (tuple(k*st[a] for k in (.17,.105,.055)) if t<24 else ((.05,.035,.025) if t<29 else (.50,.455,.42))) 
            if t>40: k=min(1,(t-40)/35); c=(.50-.03*k,.455-.20*k,.42-.21*k)
            cs[v]=c; v.co=Vector((sd*.0315+q.x-sd*.0004,-.0692-q.z,EY+q.y+.0002))
        for f in bm.faces:
            f.smooth=True
            for l in f.loops: l[vc]=(*[(12.92*c if c<.0031308 else 1.055*c**(1/2.4)-.055) for c in cs[l.vert]],1)
        me=bpy.data.meshes.new('eye'); bm.to_mesh(me); bm.free(); m=bpy.data.materials.get('MAT_Eye')
        if not m:
            m=bpy.data.materials.new('MAT_Eye'); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); n=m.node_tree.nodes.new('ShaderNodeVertexColor'); n.layer_name='Var'; m.node_tree.links.new(n.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.08
        me.materials.append(m); o=bpy.data.objects.new('eye',me); bpy.context.scene.collection.objects.link(o); o.parent=ROOT; me.calc_loop_triangles(); COUNT[CUR]+=len(me.loop_triangles)
def ribbons(strands,m,w):
    bm=bmesh.new(); vc=bm.loops.layers.color.new('Var'); uv=bm.loops.layers.uv.new('UVMap')
    for pts,out,g in strands:
        prev=None
        for i,p in enumerate(pts):
            t=i/(len(pts)-1); d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); s=d.cross(out).normalized()*w*.5*(1-.85*t**1.6)*min(1,.35+3*t); cur=(bm.verts.new(p-s),bm.verts.new(p+s),t)
            if prev:
                f=bm.faces.new((prev[0],prev[1],cur[1],cur[0])); f.smooth=True
                for l,u in zip(f.loops,((prev[2],0),(prev[2],.02),(cur[2],.02),(cur[2],0))): l[uv].uv=(u[0]*.1+g,u[1]+g*7); l[vc]=(g,g,g*.97,1)
            prev=cur
    me=bpy.data.meshes.new('hair'); bm.to_mesh(me); bm.free(); me.materials.append(m); o=bpy.data.objects.new('hair',me); bpy.context.scene.collection.objects.link(o); o.parent=ROOT; me.calc_loop_triangles(); COUNT[CUR]+=len(me.loop_triangles)
def hair(tree):
    HA=mat('hair','5c4431',0,.95); rn=random.Random(5); fr=Vector((0,-1,0))
    def on(x,z,lift):
        h=tree.ray_cast(Vector((x,-1,EY+z)),Vector((0,1,0)))[0]; return Vector((x,(h.y if h else -.06)-lift,EY+z))
    S=[]
    for sd in (-1,1):
        for i in range(430):                                              # moustache, combed out and down
            u=rn.random()**.85; v=rn.random(); x=.0006+.024*u; z=-.0580-.0030*u-v*(.0085-.002*u); L=.0115+.006*rn.random()+.004*u; dirx=.42+.55*u; dz=-.95+.42*u; pts=[]; j=rn.uniform(-.15,.15)
            for k in range(5): t=k/4; q=L*t; pts.append(on(sd*(x+dirx*q),z+(dz+j)*q-.12*q*t,.0010+.0044*math.sin(math.pi*(.12+.70*t))*(1-.25*u)*(.55+.45*(1-v))))
            S.append((pts,fr,rn.uniform(.55,1.5)))
        for i in range(170):                                              # eyebrow
            u=rn.random(); x=.0095+.037*u; z=.0125+.0075*math.sin(min(1,u/.7)*math.pi/2)-.0085*max(0,u-.62)/.38+rn.uniform(-.0026,.0026)*(1-.6*u); L=.006+.003*rn.random(); a=(1.15-1.15*min(1,u*1.9)) - .28*(u>.6)
            S.append(([on(sd*(x+math.cos(a)*L*t),z+math.sin(a)*L*t,.0004+.0011*math.sin(math.pi*t*.8)) for t in (0,.33,.66,1)],fr,rn.uniform(.6,1.4)))
    ribbons(S,HA,.00105); S=[]
    for i in range(2300):                                                 # short back and sides
        az=rn.uniform(-.16,1.16)*math.pi; zz=rn.uniform(-.052,.060); d=Vector((math.cos(az),math.sin(az),0)); o=Vector((0,0,EY+zz)); h=tree.ray_cast(o+d*.3,-d)[0]
        if not h: continue
        F_=-h.y; s_=min(1,max(0,(zz-.012)/.038)); s_=s_*s_*(3-2*s_); lim=max(-.004+.036*s_,.018 if -.016<zz<.03 else -.9)
        if F_>lim or (zz<.031 and (abs(h.x)>.0752 or (-.013<-F_ and F_>-.034 and F_<.004))): continue
        g=Vector((-d.y,d.x,0))*(1 if d.x>0 else -1)*.55+Vector((0,0,-.8)); pts=[]
        for t in (0,.35,.7,1):
            p=h+g*.020*t; dd=Vector((p.x,p.y,0)).normalized(); hh=tree.ray_cast(Vector((0,0,p.z))+dd*.3,-dd)[0]; pts.append((hh if hh and (hh-p).length<.012 else p)+dd*(.0008+.0022*math.sin(math.pi*t*.75)))
        S.append((pts,d,rn.uniform(.5,1.35)))
    ribbons(S,HA,.0021)
def hand():
    f=Field((-.062,-.080,-.205),(.036,.050,.058),.00095); R=lambda *P: f.chain(P,.003)
    f.d=f.ell((0,.001,.03),(.0205,.0275,.09)); f.add(f.cap((-.001,-.004,-.012),(-.001,.001,-.06),.017,.0125),.02); ys=(-.0315,-.0105,.0105,.0295); kz=(-.0925,-.0965,-.0925,-.0845); ln=((.043,.025,.0215),(.048,.029,.022),(.044,.027,.0215),(.034,.0195,.0195)); r0=(.0100,.0102,.0096,.0084); bend=((14,20,14),(18,24,16),(22,28,18),(26,30,20)); nails=[]; knk=[]
    for i in range(4):
        f.add(f.cap((.002,ys[i]*.45,-.010),(.0035,ys[i],kz[i]),.0125,.0108),.014)
    f.add(f.ell((-.010,-.021,-.045),(.0125,.0155,.027)),.012); f.add(f.ell((-.009,.021,-.047),(.0105,.0125,.030)),.012)      # pads of the palm
    for i in range(4):
        p=np.array((.0035,ys[i],kz[i])); a=0; pts=[(*p,r0[i]*1.06)]; sp=(ys[i])*.10
        for k in range(3):
            a+=math.radians(bend[i][k]); d=np.array((-math.sin(a),-sp*.6,-math.cos(a))); q=p+d*ln[i][k]; rr=r0[i]*(.93,.83,.70)[k]; mid=(p+q)/2; pts+= [(*mid,rr*1.0),(*(q if k<2 else p+d*(ln[i][k]-rr)),rr*(1.05 if k<2 else .94))]; knk.append((p,r0[i])); 
            if k==2: nails.append((p+d*ln[i][k]*.60+np.array((math.cos(a),0,-math.sin(a)))*rr*.90,d,np.array((math.cos(a),0,-math.sin(a))),rr))
            p=q
        f.d=smin(f.d,R(*pts),.0035); kp=(.0095,ys[i],kz[i]-.001); f.add(f.ell(kp,(.0062,.0078,.0088)),.007); f.add(f.cap((.0125,ys[i]*.45,-.018),(.0135,ys[i]*.96,kz[i]+.006),.0018,.0020),.006)
    th=[(-.003,-.018,-.016,.0135),(-.013,-.041,-.050,.0128),(-.016,-.0475,-.060,.0112),(-.0175,-.0530,-.079,.0097),(-.0185,-.0545,-.087,.0101),(-.0205,-.0540,-.105,.0078)]; f.add(R(*th),.010); a=np.array((-.10,.03,-1.)); a/=np.linalg.norm(a); o=np.array((.55,-.83,-.08)); o/=np.linalg.norm(o); nails.append((np.array((-.0200,-.0541,-.1005))+o*.0078,a,o,.0092)); knk.append((np.array(th[4][:3]),.010))
    P,Q=f.mesh(False); n=normals(P,Q); d=.0005*N1(P*80)+.00025*N2(P*260); dors=ss(n[:,0],.2,.7); d+=dors*.0011*sum(poly(P[:,1:],l,.0016) for l in ([(-.004,.0),(-.014,-.030),(-.021,-.062)],[(.010,-.005),(.004,-.038),(.016,-.070)],[(.004,-.038),(-.012,-.058)]))
    col=np.tile(np.array((.635,.455,.355)),(len(P),1)); tint=lambda m,c,k: col.__iadd__((np.array(c)-col)*(np.clip(m,0,1)*k)[:,None]); tint(ss(N1(P*45),-.2,.8),(.56,.37,.28),.5); tint(ss(-n[:,0],.2,.8),(.70,.48,.39),.5)
    for p,r in knk:
        q=P-p; ds=np.linalg.norm(q,axis=1); m=np.exp(-(ds/(r*1.15))**2)*dors; tint(m,(.62,.35,.28),.6); wr=np.maximum(0,np.sin(q[:,2]*2*math.pi/.0030))**4*np.exp(-(q[:,2]/.0055)**2)*(ds<r*1.7)*ss(n[:,0],.1,.5); d-=.00040*wr; tint(wr,(.38,.22,.17),.45)
    for c,a,o,r in nails:
        s=np.cross(a,o); q=P-c; la,ls,lo=q@a,q@s,q@o; e=(np.abs(la)/(r*.86))**3+(np.abs(ls)/(r*.72))**3; m=(1-ss(e,.75,1.05))*(lo>-.6*r)*(n@o>.15); rim=np.exp(-((e-1.15)/.22)**2)*(lo>-.6*r)*(n@o>.1); d+=.0003*m-.0006*rim; tint(m,(.75,.55,.47),.75); tint(rim,(.30,.18,.14),.55); tint(m*ss(la,r*.60,r*.72),(.70,.64,.55),.8)
    P=P+n*d[:,None]; hi=obj('hi',P,Q,col=tolin(np.clip(col,0,1))); a=hi.data.attributes.new('Beard','FLOAT','POINT'); lo=bake(hi,4200,'Oilman_Hand',1024,.55,.00025)
    M=Matrix.Translation((.318,-.066,.868))@Euler((math.radians(6),math.radians(3),math.radians(-10))).to_matrix().to_4x4(); lo.matrix_local=M; l=lo.copy(); bpy.context.scene.collection.objects.link(l); l.matrix_local=Matrix.Scale(-1,4,(1,0,0))@M; COUNT[CUR]+=len(lo.data.loop_triangles)
# ---------- clothes
def body(f,keys,sq=2.3):
    K=np.array(sorted(keys)); g=lambda i: np.interp(f.z,K[:,0],K[:,i]).astype(np.float32); rx,ry,yc=g(1),g(2),g(3); rho=(np.abs(f.x/rx)**sq+np.abs((f.y-yc)/ry)**sq)**(1/sq); return (rho-1)*np.minimum(rx,ry)
def ridge(v): return (1-np.abs(v))**3
def fold(u,v,seed,k=1.0):
    q=np.c_[np.asarray(u)*k,np.asarray(v)*k,np.full(len(u),seed*3.7)]; return ridge(np.clip(1.9*N1(q)+.35*N2(q*2.1),-1,1))
def cloth(name,P,Q,d,m,tris,dust,uvs,seed=0,base=1.0,edge=None):
    n=normals(P,Q); P2=P+n*d[:,None]; g=base*(1+.10*N1(P*9+seed)+7*np.clip(d,-.012,.012)); k=np.clip(dust*(.65+.6*N2(P*14)),0,1)[:,None]; c=np.c_[g,g,g]*(1-k)+np.array((1.75,1.45,1.10))*base*k
    o=reduce(obj(name,P2,Q,m,np.clip(c,.2,2.2)),tris); boxuv(o,uvs); return o
def tree_of(o): return BVHTree.FromPolygons([v.co for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons])
ARM=[(.150,.004,1.405,.050),(.190,.004,1.368,.0660),(.222,.006,1.29,.0665),(.252,.014,1.19,.0610),(.275,.016,1.115,.0575),(.296,-.010,1.02,.0530),(.312,-.044,.93,.0485),(.318,-.056,.895,.0480),(.322,-.066,.84,.0480)]
def clothes():
    CO,CO2,TR,VE,SH=mat('tweed','6a5a49'),mat('tweed','5f5041'),mat('twill','3a3735'),mat('twill','45423f'),mat('linen','d8d0be'); LE=mat('leather','5a3823',0,.9); SO=mat('leather','1d1511')
    # trousers
    f=Field((0,-.19,.05),(.26,.22,1.02),.0027); f.d=body(f,[(.80,.160,.086,.0),(.845,.166,.098,.0),(.90,.166,.114,0),(.95,.162,.118,0),(1.02,.155,.118,0),(.05,.160,.08,0)]); f.d=np.maximum(f.d,.815-f.z); f.add(f.chain([(.086,.004,.88,.090),(.094,-.004,.72,.0875),(.101,-.012,.52,.0720),(.106,.004,.34,.0690),(.110,.008,.17,.0665),(.111,.002,.085,.0730)],.02),.060); f.d=np.maximum(f.d,.082-f.z)
    P,Q=f.mesh(); x,y,z=P.T; s=np.sign(x); a=np.arctan2(y,np.abs(x)-.103); d=.0030*N1(P*np.array((16,16,7)))+.0016*N2(P*34)
    d+=.0085*np.exp(-((z-.17)/.075)**2)*fold(np.sin(a)*.9+s,z*25+np.cos(a+s),6)-.002*np.exp(-((z-.165)/.07)**2); d+=.0065*np.exp(-((z-.50)/.10)**2)*fold(np.sin(a)*.9+s*2,z*18+1.2*np.cos(a),7)*(.35+.65*ss(y,-.04,.05)); d+=.005*ridge(np.clip((z-.80-.55*np.abs(np.abs(x)-.02))/.03,-1,1))*(y<0)*np.exp(-((z-.83)/.05)**2)
    d+=.0035*np.exp(-(np.abs(np.abs(x)-.104)/.005)**2)*(y<-.02)*(z<.78)                                          # pressed crease
    cloth('trousers',P,Q,d,TR,7000,ss(-z,-.36,-.07)*.55,3,1)
    # shirt and waistcoat
    prof=[(.90,.166,.128,.0),(1.0,.160,.130,.0),(1.15,.172,.136,-.004),(1.30,.186,.142,-.006),(1.38,.176,.130,-.002),(1.43,.128,.105,.006),(1.47,.074,.080,.016),(1.50,.060,.066,.020)]
    f=Field((0,-.19,.88),(.23,.19,1.50),.0027); f.d=body(f,[(k,a-.007,b-.007,c) for k,a,b,c in prof]); f.d=np.maximum(f.d,1.488-f.z); P,Q=f.mesh(); 
    f=Field((0,-.19,.88),(.23,.19,1.505),.0027); f.d=np.maximum(body(f,[(k,a-.008,b-.008,c) for k,a,b,c in prof]),np.maximum(f.z-1.480,.985-f.z)); P,Q=f.mesh(); shirt=cloth('shirt',P,Q,.0022*N1(P*np.array((22,22,9))),SH,2600,0*P[:,0],3,2)
    f=Field((0,-.19,.88),(.23,.19,1.50),.0025); b=body(f,prof); hem=.955-.026*np.exp(-((f.x-.036)/.030)**2)*(f.y<0); vee=np.maximum(np.maximum(f.x-(.003+.060*np.clip((f.z-1.215)/.20,0,1.4)),1.215-f.z),f.y); f.d=np.maximum(np.maximum(b,-(b+.0065)),hem-f.z); f.cut(vee,.003); f.cut(np.maximum(np.sqrt(f.x**2+(f.y-.02)**2)-.082,1.40-f.z),.004)
    P,Q=f.mesh(); x,y,z=P.T; d=.0018*N1(P*np.array((18,18,18)))+.0028*ridge(np.sin(z*70+6*np.abs(x)+.8*N2(P*12)))*np.exp(-((z-1.06)/.06)**2)*np.exp(-(x/.12)**2)*(y<0); d+=-.0022*np.exp(-((x+.012)/.0022)**2)*(y<0)*(z<1.23)
    for sx in (-1,1): d-=.003*np.exp(-((z-1.055-.10*(np.abs(x)-.09))/.0028)**2)*(np.abs(x-sx*.092)<.034)*(y<0)
    ves=cloth('waistcoat',P,Q,d,VE,6500,0*z,3,3); VT,ST=tree_of(ves),tree_of(shirt)
    front=lambda T,x,z,o,miss=-.06:(lambda h:(h.y if h else miss)-o)(T.ray_cast(Vector((x,-1,z)),Vector((0,1,0)))[0])
    BR=mat('metal','b08d50',.85,.7)
    for z in (1.185,1.125,1.065,1.005): 
        bm=bmesh.new(); bmesh.ops.create_cone(bm,segments=18,radius1=.0085,radius2=.0068,depth=.004,cap_ends=True); bmesh.ops.rotate(bm,verts=bm.verts,cent=(0,0,0),matrix=Matrix.Rotation(math.radians(90),3,'X')); bmesh.ops.translate(bm,verts=bm.verts,vec=(0,front(VT,0,z,.002),z)); finish(bm,mat('twill','2b2019',0,.55),bevel=.0008)
    ch=[(.0,1.125),(-.02,1.103),(-.045,1.090),(-.072,1.096),(-.096,1.118)]
    for i in range(34):
        u=i/33*4; k=min(3,int(u)); q=u-k; x=ch[k][0]*(1-q)+ch[k+1][0]*q; z=ch[k][1]*(1-q)+ch[k+1][1]*q; bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=6,v_segments=4,radius=1); 
        for v in bm.verts: v.co=Vector((v.co.x*.0024,v.co.y*(.0012 if i%2 else .002),v.co.z*.0017))+Vector((x,front(VT,x,z,.002),z))
        finish(bm,BR,smooth=180)
    # collar and tie
    def ring(rows,m,gap,thick,n=56,uvs=3,wob=0):
        bm=bmesh.new(); R=[]
        for i,(z,rx,ry,yc,g,dip) in enumerate(rows):
            r=[]
            for j in range(n+1): a=g+(2*math.pi-2*g)*j/n; w=1+wob*math.sin(a*3+i); fr=max(0,math.cos(a)); r.append(bm.verts.new((math.sin(a)*rx*w,yc-math.cos(a)*ry*w,z-dip*fr**2)))
            R.append(r)
        strip(bm,R,uvs,False); o=finish(bm,m,smooth=180); md=o.modifiers.new('s','SOLIDIFY'); md.thickness=thick; md.offset=0; md2=o.modifiers.new('b','BEVEL'); md2.width=thick*.35; md2.segments=2; COUNT[CUR]+=len(o.data.loop_triangles); return o
    ring([(1.468,.066,.070,.020,.05,.012),(1.500,.0615,.0655,.021,.05,.012),(1.527,.0595,.0630,.022,.06,.012),(1.532,.0610,.0645,.022,.08,.013),(1.528,.0635,.0670,.022,.10,.014),(1.505,.0680,.0725,.021,.20,.020),(1.484,.0725,.0775,.020,.34,.026)],SH,0,.0022)
    TI=mat('twill','6a2a22',0,.75); kn=[(0,-.041,1.517,.0095),(0,-.050,1.508,.0145),(0,-.0600,1.492,.0135),(0,-.066,1.476,.0090)]; tube([k[:3] for k in kn],[k[3] for k in kn],TI,16,flat=.62,uvscale=3)
    def panel(edge,z0,z1,trees,off,m,nzz,nx,thick,bulge=0,uvs=3):
        E_=[edge(z0+(z1-z0)*i/nzz) for i in range(nzz+1)]; Y=np.array([[min(front(t,a+(b-a)*j/nx,z0+(z1-z0)*i/nzz,0,-.03) for t in trees)-off for j in range(nx+1)] for i,(a,b) in enumerate(E_)])
        for _ in range(8): q=np.pad(Y,1,mode='edge'); Y=np.minimum(Y,(q[:-2,1:-1]+q[2:,1:-1]+q[1:-1,:-2]+q[1:-1,2:]+Y*2)/6+.0006)
        bm=bmesh.new(); R=[[bm.verts.new((a+(b-a)*j/nx,Y[i][j]-bulge*math.sin(math.pi*j/nx),z0+(z1-z0)*i/nzz)) for j in range(nx+1)] for i,(a,b) in enumerate(E_)]; strip(bm,R,uvs,False); o=finish(bm,m,smooth=180); md=o.modifiers.new('s','SOLIDIFY'); md.thickness=thick; md.offset=0; md=o.modifiers.new('b','BEVEL'); md.width=thick*.35; md.segments=2; COUNT[CUR]+=len(o.data.loop_triangles); return o
    panel(lambda z:(lambda w:(-w+.001,w+.001))(np.interp(z,[1.19,1.30,1.42,1.478],[.027,.024,.0155,.0085])),1.19,1.478,[ST],.0035,TI,26,8,.003,.0035)
    # overcoat, sleeves joined to the shoulders
    cp=[(.40,.262,.205,.022),(.50,.256,.202,.022),(.68,.240,.190,.020),(.86,.222,.176,.012),(1.02,.206,.164,.006),(1.15,.206,.160,.002),(1.29,.214,.162,-.002),(1.37,.206,.152,.0),(1.43,.158,.128,.008),(1.468,.106,.104,.016),(1.50,.080,.086,.022)]
    f=Field((0,-.25,.44),(.40,.26,1.51),.0027); t=.0075; Tn=body(f,cp,2.25); Sl=f.chain(ARM,.02); kk=np.maximum(.055*ss(f.z,1.15,1.28),.002); hh=np.maximum(kk-np.abs(Tn-Sl),0)/kk; B=np.minimum(Tn,Sl)-hh*hh*kk*.25; w=ss(f.z,1.20,1.27); sh=lambda q: np.maximum(q,-(q+t)); low=np.minimum(sh(Tn),np.maximum(sh(Sl),.886-f.z)); f.d=np.where(f.z>1.17,sh(B),low); f.d=np.maximum(f.d,.475-f.z)
    op=np.interp(f.z,[.47,.9,1.12,1.3,1.40,1.47],[.105,.088,.080,.082,.070,.050]).astype(np.float32); f.cut(np.maximum(f.x-op,f.y),.004); f.cut(np.maximum(np.sqrt(f.x**2+(f.y-.022)**2)-.076,1.44-f.z),.004)
    P,Q=f.mesh(); x,y,z=P.T; s=np.sign(x); ax=np.abs(x); A3=np.array(ARM); cx=np.interp(-z,-A3[:,2],A3[:,0]); cy=np.interp(-z,-A3[:,2],A3[:,1]); arm=np.clip(1-ss(np.hypot(ax-cx,y-cy),.066,.082),0,1)*(z<1.36)*ss(ax,.17,.20); a=np.arctan2(y-cy,ax-cx); tor=1-arm; th=np.arctan2(x,-y)
    d=.0032*N1(P*np.array((13,13,6))+4)+.0016*N2(P*30)
    d+=arm*(.0100*np.exp(-((z-1.115)/.075)**2)*fold(np.sin(a)*.9+s,z*24+.9*np.cos(a),1)*(.35+.65*ss(-y+cy,-.02,.03))+.0060*np.exp(-((z-.965)/.055)**2)*fold(np.sin(a+s)*.9+s*2,z*27+.8*np.cos(a),2)+.0060*np.exp(-((z-1.26)/.06)**2)*fold(np.sin(a)*.8+s,z*16+1.6*np.sin(a),3)-.0022)
    d+=tor*(.011*ss(-z,-1.02,-.50)*np.sin(th*6+1.1*N1(P*4)+.7)*ss(np.abs(th),.35,1.3)+.0065*np.exp(-((z-1.23)/.10)**2)*ss(ax,.09,.17)*fold(z*13+ax*15,ax*4-z*4+s,4)+.0040*np.exp(-((z-1.03)/.09)**2)*fold(th*1.5,z*17+ax*10,5))
    d-=.0030*np.exp(-((np.hypot((ax-.192)*1.5,(z-1.335))-.098)/.0030)**2)*(z>1.27)*(ax>.12)*(ax<.215)          # armhole seam
    d-=.0012*(np.exp(-((z-.505)/.0020)**2)*tor+np.exp(-((z-.922)/.0020)**2)*arm)
    coat=cloth('coat',P,Q,d,CO,15000,ss(-z,-.70,-.47)*.45*tor+.10*arm*np.exp(-((z-.90)/.02)**2),3,4); CT=tree_of(coat)
    for sd in (-1,1):
        zi,xi=[1.10,1.3,1.40,1.455],[.081,.083,.071,.055]; zo,xo=[1.10,1.29,1.368,1.380,1.388,1.44,1.455],[.086,.134,.158,.128,.140,.118,.100]
        panel(lambda z:(sd*np.interp(z,zi,xi),sd*np.interp(z,zo,xo)),1.10,1.455,[CT],.0065,CO2,44,8,.0045,.002)
        panel(lambda z:(sd*.118,sd*.205),.90,.952,[CT],.004,CO2,6,10,.0045,.001)
        for z in (1.045,.945,.845) if sd>0 else (): 
            bm=bmesh.new(); bmesh.ops.create_cone(bm,segments=20,radius1=.0135,radius2=.0115,depth=.0045,cap_ends=True); bmesh.ops.rotate(bm,verts=bm.verts,cent=(0,0,0),matrix=Matrix.Rotation(math.radians(90),3,'X')); bmesh.ops.translate(bm,verts=bm.verts,vec=(.108,front(CT,.108,z,.0025),z)); finish(bm,mat('twill','2b2019',0,.55),bevel=.001)
    ring([(1.452,.092,.094,.022,.50,.0),(1.490,.0830,.0860,.026,.56,.006),(1.520,.0800,.0830,.030,.62,.012),(1.527,.0840,.0870,.031,.66,.014),(1.520,.0900,.0930,.031,.66,.016),(1.485,.1080,.1050,.028,.60,.018),(1.455,.1260,.1180,.024,.62,.012)],CO2,0,.0045,64,3,.006)
    for sd in (-1,1): # cuffs
        tube([(sd*.3165,-.054,.915),(sd*.3185,-.060,.886),(sd*.3195,-.0625,.876)],[.0375,.0385,.0380],SH,24,flat=.92)
    # boots
    f=Field((0,-.24,-.004),(.19,.12,.20),.0019); c=.112; up=f.chain([(c,.040,.055,.034),(c,.012,.070,.041),(c-.001,-.040,.056,.0395),(c-.002,-.095,.042,.0375),(c-.004,-.150,.036,.0330),(c-.005,-.172,.034,.0290)],.02); up=smin(up,f.chain([(c,.014,.07,.046),(c,.010,.20,.052)],.02),.03); up=np.maximum(up,.022-f.z); so=np.maximum(f.chain([(c,.044,.02,.036),(c+.002,-.02,.02,.034),(c-.001,-.095,.02,.0425),(c-.005,-.172,.02,.0335)],.02),np.abs(f.z-.0165)-.0065); hl=np.maximum(np.maximum(f.chain([(c,.044,.012,.0345),(c,.012,.012,.0345)],.0),np.abs(f.z-.007)-.010),f.y*0-1); hl=np.maximum(hl,-.006-f.y+0)
    f.d=up; P,Q=f.mesh(); x,y,z=P.T; ax=np.abs(x)-c; d=.0010*N1(P*40)+.0028*np.exp(-((y+.078)/.022)**2)*ridge(np.sin(y*290+ax*30+N1(P*30)))*ss(z,.035,.06)-.0010*np.exp(-((y+.118-ax*ax*9)/.0014)**2)-.0012*np.exp(-((z-.030)/.0016)**2); cloth('boots',P,Q,d,LE,4200,ss(-z,-.075,-.02)*.45,5,5)
    for g in (so,hl): f.d=g; P,Q=f.mesh(); cloth('soles',P,Q,0*P[:,0],SO,1400,0*P[:,0]+.25,5,6)
    say('clothes')
def hat():
    s=src[src.index("    bz=1.722; rows=[]"):src.index("# ---------- stage") if "# ---------- stage" in src else None]; g=dict(globals()); s=s.replace('bz=1.722','bz=1.705'); g['FE']=mat('felt','57493c'); import textwrap; exec(textwrap.dedent(s),g)
def oilman_new():
    global COUNT; COUNT[CUR]=0; cloths(); say('textures'); t=head(); eyes(); hair(t); hand(); clothes(); hat(); say('hat')
# ---------- stage
sc=bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
CUR='oilman'; ROOT=bpy.data.objects.new('oilman',None); sc.collection.objects.link(ROOT); random.seed(3); oilman_new(); man=ROOT
ROOT=None; CUR='g'; bm=bmesh.new(); bmesh.ops.create_grid(bm,x_segments=1,y_segments=1,size=40); finish(bm,mat('rock','a58d66',gain=1.2),uvscale=.4)
stage=open(os.path.join(HERE,'realistic_samples.py')).read().split('# ---------- stage')[1]; stage=stage[stage.index('def cam('):stage.index("if only in('all','row')")]; exec(stage)
fill=bpy.data.objects.new('f',bpy.data.lights.new('f','AREA')); sc.collection.objects.link(fill); fill.location=(2.2,-1.6,2.0); fill.data.size=2; fill.data.energy=22; fill.data.color=(.85,.92,1); fill.rotation_euler=(Vector((0,0,1.4))-fill.location).to_track_quat('-Z','Y').to_euler()
man.rotation_euler=(0,0,math.radians(8)); bpy.context.view_layer.update()
V={'eye':((.30,-.55,1.67),(.012,-.07,1.655),150,700,520),'back':((-1.6,2.9,1.5),(0,0,.98),50,760,1000),'body':((.35,-3.4,1.25),(0,0,.96),50,760,1000),'face':((.42,-1.12,1.68),(0,-.02,1.625),85,800,800),'hands':((.95,-.95,1.0),(.27,-.05,.88),70,700,700),'chest':((-.45,-1.5,1.35),(0,0,1.22),60,760,800),'side':((1.25,-.35,1.70),(0,0,1.63),85,700,700)}
for k in view.split(','): l=V[k]; cam(l[0],l[1],l[2]); shoot('man/'+k,l[3],l[4])
bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/man/man.blend') if 'body' in view else None
say('done'); print('COUNTS',COUNT)
