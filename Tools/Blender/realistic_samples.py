import bpy, bmesh, math, sys, os, random
import numpy as np
from mathutils import Vector, Matrix, Euler, noise as mn
SCR=os.environ.get('SAMPLE_OUT') or os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(os.getcwd(),'Tools','Blender')); sys.dont_write_bytecode=True
import build_assets as old
only=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else 'all'
N=1024; rng=np.random.default_rng(7)
# ---------- textures: periodic noise shaped in frequency space, so every one tiles
fy,fx=np.meshgrid(np.fft.fftfreq(N)*N,np.fft.fftfreq(N)*N,indexing='ij')
def nz(sx,sy,p=1.0,lo=0):
    r=np.sqrt((fx/sx)**2+(fy/sy)**2); f=1/(1+r**2)**p
    if lo: f*=(np.sqrt(fx**2+fy**2)>lo)
    f[0,0]=0; a=np.fft.ifft2(np.fft.fft2(rng.standard_normal((N,N)))*f).real; a-=a.mean(); return a/a.std()
sm=lambda a,l,h: np.clip((a-l)/(h-l),0,1)**2*(3-2*np.clip((a-l)/(h-l),0,1))
V,U=np.mgrid[0:N,0:N]/N
def mix(a,b,t): return np.array(a)*(1-t[...,None])+np.array(b)*t[...,None]
def save(name,rgb,h,rough,strength):
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*strength; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*strength
    n=np.dstack([-gx,-gy,np.ones_like(h)]); n/=np.linalg.norm(n,axis=2,keepdims=True); n=n*.5+.5
    out={}
    for tag,a in (('BC',rgb),('N',n),('R',np.dstack([rough]*3))):
        im=bpy.data.images.new(f'T_{name}_{tag}',N,N); im.colorspace_settings.name='sRGB' if tag=='BC' else 'Non-Color'
        px=np.ones((N,N,4),np.float32); px[...,:3]=np.clip(a,0,1); im.pixels.foreach_set(px.ravel()); im.filepath_raw=f'{SCR}/tex/T_{name}_{tag}.png'; im.file_format='PNG'; im.save(); im.pack(); out[tag]=im
    return out
T={}
# u runs along the grain
warp=nz(2,5,1.5); ring=.5+.5*np.sin(2*np.pi*(V*14+warp*.45)); fib=nz(5,170,.9); crack=sm(nz(2.5,60,1.3),1.75,2.5); blot=nz(4,6,1.5)
t=np.clip(.45+.22*(ring-.5)+.17*fib+.12*blot,0,1); c=mix((.36,.30,.25),(.86,.80,.72),t)*(1-.75*crack[...,None])
T['wood']=save('Wood',c,.5*ring*.4+.22*fib-1.6*crack,.72+.12*fib*.4+.1*crack,1.5)
r=nz(5,5,1.1); r2=nz(40,40,.9); m=sm(r+.35*r2,.1,1.0); pit=sm(nz(60,60,1),1.2,2.4)
c=mix((.42,.42,.43),(.40,.21,.11),m)+(.05*r2)[...,None]*np.array((1,.8,.6))-.12*pit[...,None]
T['metal']=save('Metal',c,.25*r2*m-.8*pit+.3*m,.42+.4*m+.05*r2,1.0)
wv=np.sin(2*np.pi*U*128)*np.sin(2*np.pi*V*128); sl=nz(150,150,.8); wear=nz(4,4,1.5)
c=np.repeat((.72+.07*wv+.055*sl+.07*wear)[...,None],3,2)
T['cloth']=save('Cloth',c,.5*wv+.25*sl,.88+0*wv,.8)
f1=nz(4,4,1.3); f2=nz(18,18,1.1); f3=nz(90,90,.9); cr=np.abs(nz(5,5,1.4)); cr=1-sm(cr,0,.07)
c=mix((.38,.33,.28),(.80,.73,.63),np.clip(.5+.16*f1+.13*f2+.09*f3,0,1))*(1-.45*cr[...,None])
T['rock']=save('Rock',c,.8*f1+.7*f2+.3*f3-1.3*cr,.86+.04*f3,1.6)
p=nz(180,180,.7); bl=nz(7,7,1.3); c=np.ones((N,N,3))*np.array((.86,.80,.77)); c+=bl[...,None]*np.array((.014,-.006,-.006))+.014*p[...,None]
T['skin']=save('Skin',c,.4*p,.52+.04*bl,.35)
h=nz(4,220,.8); c=np.repeat((.62+.16*h)[...,None],3,2); T['hair']=save('Hair',c,h,.6+0*h,1.0)
g=nz(110,110,.9); c=np.repeat((.7+.05*g+.09*f1)[...,None],3,2); T['felt']=save('Felt',c,.5*g+.3*f1,.8+.05*g,.8)
def lin(h): return [((int(h[i:i+2],16)/255)/12.92 if int(h[i:i+2],16)/255<=.04045 else ((int(h[i:i+2],16)/255+.055)/1.055)**2.4) for i in (0,2,4)]
MAT={}
def mat(tex,col,metal=0,rs=1,gain=1.45):
    k=(tex,col,metal,rs)
    if k in MAT: return MAT[k]
    m=bpy.data.materials.new(f'MAT_{tex}_{col}'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); L=nt.links.new
    def img(t): n=nt.nodes.new('ShaderNodeTexImage'); n.image=T[tex][t]; return n
    mul=nt.nodes.new('ShaderNodeMix'); mul.data_type='RGBA'; mul.blend_type='MULTIPLY'; mul.inputs[0].default_value=1; tint=[min(1.6,x*gain) for x in lin(col)]
    mul.inputs[7].default_value=(*tint,1); L(img('BC').outputs[0],mul.inputs[6])
    at=nt.nodes.new('ShaderNodeVertexColor'); at.layer_name='Var'; m2=nt.nodes.new('ShaderNodeMix'); m2.data_type='RGBA'; m2.blend_type='MULTIPLY'; m2.inputs[0].default_value=1; L(mul.outputs[2],m2.inputs[6]); L(at.outputs[0],m2.inputs[7]); L(m2.outputs[2],b.inputs['Base Color'])
    nm=nt.nodes.new('ShaderNodeNormalMap'); L(img('N').outputs[0],nm.inputs['Color']); L(nm.outputs[0],b.inputs['Normal'])
    rr=nt.nodes.new('ShaderNodeMath'); rr.operation='MULTIPLY'; rr.inputs[1].default_value=rs; L(img('R').outputs[0],rr.inputs[0]); L(rr.outputs[0],b.inputs['Roughness']); b.inputs['Metallic'].default_value=metal
    if tex=='skin': b.inputs['Subsurface Weight'].default_value=.05; b.inputs['Subsurface Radius'].default_value=(.01,.004,.002)
    if tex=='cloth': b.inputs['Sheen Weight'].default_value=.15
    MAT[k]=m; return m
COUNT={}; CUR=None; ROOT=None
def finish(bm,m,uvscale=1,axis=None,smooth=40,var=.12,bevel=0,seed=None):
    """Bevels, unwraps by facing in real metres with the grain along the longest side, and shades."""
    if bevel: bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>.5],offset=bevel,segments=2,profile=.6,affect='EDGES')
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.normal_update()
    co=[v.co for v in bm.verts]; size=[max(c[i] for c in co)-min(c[i] for c in co) for i in range(3)]
    if axis is None: axis=max(range(3),key=lambda i:size[i])
    uv=bm.loops.layers.uv.verify(); vc=bm.loops.layers.color.new('Var'); rnd=random.Random(seed if seed is not None else random.random()); ou,ov=rnd.random(),rnd.random(); g=1+rnd.uniform(-var,var)
    pre=bm.faces.layers.int.get('pre')
    for f in bm.faces:
        n=[abs(x) for x in f.normal]; d=n.index(max(n)); ax=[i for i in range(3) if i!=d]
        if axis in ax: ax.remove(axis); ax=[axis,ax[0]]
        f.smooth=True
        for l in f.loops:
          if pre and f[pre]: l[uv].uv=(l[uv].uv[0]+ou,l[uv].uv[1]+ov); l[vc]=(g,g,g,1)
          else: l[uv].uv=(l.vert.co[ax[0]]*uvscale+ou,l.vert.co[ax[1]]*uvscale+ov); l[vc]=(g,g,g,1)
    me=bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free(); me.materials.append(m); o=bpy.data.objects.new('SM',me); bpy.context.scene.collection.objects.link(o); o.parent=ROOT
    if smooth<180: 
        me.set_sharp_from_angle(angle=math.radians(smooth))
    me.calc_loop_triangles(); COUNT[CUR]=COUNT.get(CUR,0)+len(me.loop_triangles); return o
def box(c,s,m,rot=(0,0,0),bevel=.008,**k):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); 
    for v in bm.verts: v.co=Vector((v.co.x*s[0],v.co.y*s[1],v.co.z*s[2]))
    o=finish(bm,m,bevel=min(bevel,min(s)*.3),**k); o.matrix_local=Matrix.Translation(c)@Euler([math.radians(a) for a in rot]).to_matrix().to_4x4(); return o
def strip(bm,rows,scale,wrap):
    uv=bm.loops.layers.uv.verify(); pre=bm.faces.layers.int.get('pre') or bm.faces.layers.int.new('pre'); w=len(rows[0]); hs=[0]
    for a,b in zip(rows,rows[1:]): hs.append(hs[-1]+sum((p.co-q.co).length for p,q in zip(a,b))/w)
    mid=rows[len(rows)//2]; girth=sum((mid[j].co-mid[(j+1)%w].co).length for j in range(w if wrap else w-1)); girth=max(1,round(girth*scale)) if wrap else girth*scale
    for i,(a,b) in enumerate(zip(rows,rows[1:])):
        for j in range(w if wrap else w-1):
            k=(j+1)%w; f=bm.faces.new((a[j],a[k],b[k],b[j])); f[pre]=1; m=w if wrap else w-1
            for l,(h,q) in zip(f.loops,((hs[i],j),(hs[i],j+1),(hs[i+1],j+1),(hs[i+1],j))): l[uv].uv=(h*scale,q/m*girth)
def loft(rings,m,n=28,arc=None,fold=None,caps=True,thick=0,smooth=60,uvscale=3,sq=2.0,**k):
    """rings: (centre, rx, ry). arc leaves a gap at the front. fold(ring t, angle) moves the skin in and out."""
    bm=bmesh.new(); rows=[]
    closed=arc is None
    for i,(c,rx,ry) in enumerate(rings):
        t=i/(len(rings)-1); gap=0 if closed else arc(t); row=[]
        for j in range(n if closed else n+1):
            a=2*math.pi*j/n if closed else gap+(2*math.pi-2*gap)*j/n
            a0=a-math.pi/2; ca,sa=math.cos(a0),math.sin(a0); e=2/sq; x=abs(ca)**e*(1 if ca>0 else -1); y=abs(sa)**e*(1 if sa>0 else -1)
            d=1+(fold(t,a) if fold else 0); row.append(bm.verts.new((c[0]+x*rx*d,c[1]+y*ry*d,c[2])))
        rows.append(row)
    strip(bm,rows,uvscale,closed)
    if caps and closed: bm.faces.new(rows[0]); bm.faces.new(rows[-1])
    o=finish(bm,m,uvscale=uvscale,axis=2,smooth=smooth,**k)
    if thick: md=o.modifiers.new('s','SOLIDIFY'); md.thickness=thick; md.offset=-1; COUNT[CUR]+=len(o.data.loop_triangles)
    return o
def tube(pts,rad,m,n=12,fold=None,flat=1,uvscale=3,**k):
    """A bent limb: rings set square to the path."""
    bm=bmesh.new(); rows=[]; P=[Vector(p) for p in pts]
    for i,p in enumerate(P):
        d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); s=d.cross(Vector((0,1,0))); s=Vector((1,0,0)) if s.length<.1 else s.normalized(); u=d.cross(s).normalized()
        rows.append([bm.verts.new(p+(s*math.cos(a)+u*math.sin(a)*flat)*rad[i]*(1+(fold(i/(len(P)-1),a) if fold else 0))) for a in [2*math.pi*j/n for j in range(n)]])
    strip(bm,rows,uvscale,True)
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); return finish(bm,m,uvscale=uvscale,axis=2,smooth=70,**k)
def spline(keys,k):
    """Smooth values between key rows."""
    A=np.array(keys,float); t=np.linspace(0,len(A)-1,k); out=[]
    for x in t:
        i=min(int(x),len(A)-2); f=x-i; p0,p1,p2,p3=A[max(i-1,0)],A[i],A[i+1],A[min(i+2,len(A)-1)]
        out.append(.5*((2*p1)+(-p0+p2)*f+(2*p0-5*p1+4*p2-p3)*f*f+(-p0+3*p1-3*p2+p3)*f**3))
    return out
def ball(c,r,m,seg=16,rot=(0,0,0),**k):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=seg,v_segments=max(6,seg*2//3),radius=1); R=Euler([math.radians(a) for a in rot]).to_matrix()
    for v in bm.verts: v.co=R@Vector((v.co.x*r[0],v.co.y*r[1],v.co.z*r[2]))+Vector(c)
    return finish(bm,m,smooth=180,uvscale=4,**k)
# ---------- models
def barrel():
    n=16
    for i in range(n):
        bm=bmesh.new(); rows=[]; a0,a1=2*math.pi*(i+.03)/n,2*math.pi*(i+.97)/n
        for z in (0,.12,.3,.46,.62,.8,.92):
            r=.27+.065*(1-((z-.46)/.46)**2); rows.append([bm.verts.new((math.cos(a)*q,math.sin(a)*q,z)) for q,a in ((r,a0),(r+.003,(a0+a1)/2),(r,a1),(r-.028,a1),(r-.028,a0))])
        for p,q in zip(rows,rows[1:]):
            for j in range(5): bm.faces.new((p[j],p[(j+1)%5],q[(j+1)%5],q[j]))
        bm.faces.new(rows[0]); bm.faces.new(rows[-1]); finish(bm,mat('wood','8a6844'),uvscale=1.1,axis=2,var=.22,seed=i)
    for z in (.07,.2,.33,.6,.73,.86):
        r=.27+.065*(1-((z-.46)/.46)**2)+.004; bm=bmesh.new(); bmesh.ops.create_cone(bm,segments=40,radius1=r,radius2=r,depth=.04,cap_ends=False); bmesh.ops.translate(bm,verts=bm.verts,vec=(0,0,z))
        o=finish(bm,mat('metal','6a625c',.6),uvscale=2,axis=0); md=o.modifiers.new('s','SOLIDIFY'); md.thickness=.005; md.offset=1
        for a in (.2,.32): ball((math.cos(a-1.6)*(r+.005),math.sin(a-1.6)*(r+.005),z),(.007,)*3,mat('metal','6a625c',.6),8)
    for i in range(6):
        y=-.2+.08*i; w=2*math.sqrt(max(.01,.245**2-y*y)); box((0,y,.875),(w,.076,.022),mat('wood','7a5a3a'),bevel=.004,seed=50+i,var=.2)
    ball((.09,.05,.885),(.03,.03,.012),mat('wood','4f3a28'),12); ball((.13,-.05,.888),(.055,.035,.002),mat('skin','0b0908',0,.35),12)
def rock():
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=5,radius=1); pl=[(Vector((random.Random(i*7+3).uniform(-1,1),random.Random(i*7+4).uniform(-1,1),random.Random(i*7+5).uniform(-.5,1))).normalized(),random.Random(i*7+6).uniform(.62,.9)) for i in range(17)]
    for v in bm.verts:
        d=v.co.normalized(); r=1
        for n,h in pl:
            q=d.dot(n)
            if q>.05: r=min(r,h/q)
        p=d*r; r+=.09*mn.fractal(p*2.2,1,2,4)+.03*mn.fractal(p*8,1,2,3)-.05*max(0,.1-abs(mn.noise(p*1.8+Vector((4,1,2)))))*8
        v.co=Vector((d.x*r*.95,d.y*r*.78,max(-.25,d.z*r*.68)+.42))
    o=finish(bm,mat('rock','a08a6c'),uvscale=.7,axis=0,smooth=180); md=o.modifiers.new('d','DECIMATE'); md.ratio=.09
    bpy.context.view_layer.update(); e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; e.calc_loop_triangles(); COUNT[CUR]=len(e.loop_triangles)
def shack():
    W=mat('wood','85684a'); D=mat('wood','5d4632'); rnd=random.Random(4)
    def wall(w,at,turn,skip=()):
        k=int(w/.2)
        for i in range(k):
            x=-w/2+(i+.5)*w/k; z0,z1=.03+rnd.uniform(0,.05),2.42+rnd.uniform(-.03,.02); spans=[(z0,z1)]
            for a,b,lo,hi in skip:
                if a<x<b: spans=[s for s in ((z0,lo),(hi,z1)) if s[1]-s[0]>.05]
            for lo,hi in spans:
                p=Matrix.Rotation(math.radians(turn),4,'Z')@Vector((x,at-rnd.uniform(0,.012),0)); box((p.x,p.y,(lo+hi)/2),(w/k-.012,.03,hi-lo),W,rot=(0,rnd.uniform(-.4,.4),turn),bevel=.004,var=.28,seed=rnd.random())
    box((0,0,1.2),(3.5,2.9,2.3),mat('wood','1a130d'),bevel=0)
    wall(3.6,-1.5,0,((-1.15,-.25,0,1.92),(.5,1.3,1.05,1.75))); wall(3.6,-1.5,180); wall(3,-1.8,90); wall(3,-1.8,-90)
    for x in (-1.8,1.8):
        for y in (-1.5,1.5): box((x,y,1.2),(.13,.13,2.44),D,seed=x+y)
    for i in range(5): box((-1.06+i*.18,-1.49,.96),(.172,.035,1.88),D,bevel=.005,seed=i,var=.25)
    for z in (.35,1.55): box((-.7,-1.52,z),(.86,.03,.13),D,seed=z)
    box((-.7,-1.535,.95),(.1,.02,1.25),D,rot=(0,33,0)); ball((-.33,-1.56,.95),(.03,.03,.03),mat('metal','4a4038',.7),10)
    for x in (-1.2,-.2): box((x,-1.53,.98),(.09,.05,1.98),D,seed=x)
    box((-.7,-1.53,1.98),(1.16,.05,.11),D)
    box((.9,-1.47,1.4),(.8,.02,.7),mat('skin','3c4a4c',0,.25),bevel=0)
    for x in (.48,.9,1.32): box((x,-1.525,1.4),(.07 if x!=.9 else .035,.05,.8),D,seed=x*3)
    for z in (1.02,1.4,1.78): box((.9,-1.53,z),(.95 if z<1.1 else .88,.07 if z<1.1 else .045,.075 if z!=1.4 else .035),D,seed=z*3)
    # corrugated iron, in overlapping sheets
    for s in range(5):
        bm=bmesh.new(); w=.88; x0=-2.1+s*.83; nx=44; rows=[]
        for iy in range(5):
            y=-1.95+iy*3.9/4; rows.append([bm.verts.new((x0+w*i/nx,y,2.62-.13*(y/1.95)*-1+.016*math.cos(i/nx*w/.076*2*math.pi)+.004*(s%2)+.012*mn.noise(Vector((x0+i*.05,y,s))))) for i in range(nx+1)])
        for p,q in zip(rows,rows[1:]):
            for i in range(nx): bm.faces.new((p[i],p[i+1],q[i+1],q[i]))
        o=finish(bm,mat('metal','9a7a66',.35),uvscale=.45,axis=1,smooth=180,var=.18,seed=s+.5)
        md=o.modifiers.new('s','SOLIDIFY'); md.thickness=.006
    for y in (-1.6,0,1.6): box((0,y,2.52+.0667*y),(4,.09,.1),D,seed=y)
    box((1.2,.9,2.95),(.2,.2,.02),D); tube([(1.2,.9,2.6),(1.2,.9,2.9),(1.2,.9,3.3)],[.075]*3,mat('metal','4a4038',.6)); loft([((1.2,.9,3.33),.14,.14),((1.2,.9,3.42),.01,.01)],mat('metal','4a4038',.6))
def oilman():
    CO,TR,SH,VE=mat('cloth','55473a'),mat('cloth','3a3631'),mat('cloth','cfc6b2'),mat('cloth','463c34'); SK,HA=mat('skin','b78d70'),mat('hair','241a13'); LE,FE=mat('felt','4a3020',0,.65),mat('felt','4d4136')
    wr=lambda s,a: (lambda t,q: a*(math.sin(q*3+s+t*9)+.6*math.sin(q*7-s*2+t*17)))
    # legs and boots
    for sd in (-1,1):
        k=spline([(sd*.095,0,.93,.1),(sd*.1,-.005,.75,.093),(sd*.105,-.015,.52,.076),(sd*.11,0,.32,.073),(sd*.113,.008,.17,.071),(sd*.114,.008,.09,.076)],16); tube([x[:3] for x in k],[x[3] for x in k],TR,16,lambda t,q:.022*math.sin(t*46+q*2)*(t>.35)+.02*math.sin(q*4))
        loft([((sd*.114,.0,.13),.054,.066),((sd*.114,-.004,.075),.05,.07)],LE)
        b=[(.075,.03,.02),(.06,.045,.075),(.0,.05,.105),(-.06,.05,.085),(-.12,.054,.06),(-.17,.05,.052),(-.205,.03,.04)]
        bm=bmesh.new(); rows=[]
        for y,w,h in spline(b,12): rows.append([bm.verts.new((sd*.114+w*math.cos(a),y,.022+h*max(0,math.sin(a)))) for a in [math.pi*j/10 for j in range(11)]])
        for p,q in zip(rows,rows[1:]):
            for j in range(10): bm.faces.new((p[j],p[j+1],q[j+1],q[j]))
        bm.faces.new(rows[0]); bm.faces.new(rows[-1]); finish(bm,LE,uvscale=4,smooth=50); 
        loft([((sd*.114,-.066,.012),.052,.138),((sd*.114,-.066,.026),.053,.139)],mat('felt','1c1410'),28,sq=2.5); loft([((sd*.114,.034,.0),.041,.036),((sd*.114,.034,.024),.043,.038)],mat('felt','1c1410'),20,sq=2.6)
    # shirt, waistcoat, coat
    from mathutils.bvhtree import BVHTree
    def skin_of(o): return BVHTree.FromPolygons([v.co for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons])
    def on(trees,x,z,off,miss=-.06):
        h=[q[0].y for q in (k.ray_cast(Vector((x,-1,z)),Vector((0,1,0))) for k in trees) if q[0] and q[0].y<.0]; return (min(h) if h else miss)-off
    def panel(edge,z0,z1,trees,off,m,nz_=22,nx=8,thick=.004):
        bm=bmesh.new(); rows=[]; E=[edge(z0+(z1-z0)*i/nz_) for i in range(nz_+1)]
        Y=np.array([[on(trees,a+(b-a)*j/nx,z0+(z1-z0)*i/nz_,off) for j in range(nx+1)] for i,(a,b) in enumerate(E)]); P=np.pad(Y,2,mode='edge'); Y=np.minimum(Y,sum(np.roll(np.roll(P,i,0),j,1) for i in range(-2,3) for j in range(-2,3))[2:-2,2:-2]/25) if off>.005 else Y
        if off>.005:
            for _ in range(5): P=np.pad(Y,1,mode='edge'); Y=(P[:-2,1:-1]+P[2:,1:-1]+P[1:-1,:-2]+P[1:-1,2:]+Y*2)/6
            Y-=.002
        for i,(a,b) in enumerate(E): rows.append([bm.verts.new((a+(b-a)*j/nx,Y[i][j],z0+(z1-z0)*i/nz_)) for j in range(nx+1)])
        strip(bm,rows,3,False); o=finish(bm,m,smooth=80); md=o.modifiers.new('s','SOLIDIFY'); md.thickness=thick; md.offset=0
    ves=loft([(tuple(x[:3]),x[3],x[4]) for x in spline([(0,.0,.88,.165,.125),(0,.0,1.0,.165,.13),(0,-.005,1.15,.175,.135),(0,-.008,1.3,.19,.142),(0,0,1.42,.17,.12),(0,.01,1.48,.08,.075)],14)],VE,28,fold=wr(1,.006),sq=2.3)
    V1=[skin_of(ves)]; half=lambda z:.004+.05*min(1,(z-1.25)/.17)
    panel(lambda z:(-half(z),half(z)),1.25,1.468,V1,.003,SH)
    panel(lambda z:((lambda w:(-w,w))(np.interp(z,[1.24,1.262,1.3,1.40,1.44,1.462],[.004,.021,.024,.014,.013,.019]))),1.252,1.462,V1,.009,mat('cloth','5a231c'),18,6,.008)
    loft([((0,.004,1.440),.098,.09),((0,.006,1.468),.080,.076),((0,.010,1.488),.056,.06)],SH,28); ball((0,-.066,1.463),(.017,.012,.014),mat('cloth','5a231c'),14)
    loft([((0,.012,1.45),.062,.066),((0,.008,1.49),.058,.063),((0,.010,1.522),.055,.060)],SH,24,arc=lambda t:.18+.15*t,thick=.006)
    for z in (1.2,1.13,1.06,.99): ball((.0,on(V1,0,z,.002),z),(.009,.005,.009),mat('metal','a58a50',.8,.6),10)
    for i in range(12): 
        a=i/11; ball((-.01-.1*a,on(V1,-.01-.1*a,1.12-.035*math.sin(a*math.pi),.003),1.12-.035*math.sin(a*math.pi)),(.006,.003,.004),mat('metal','c9a050',.9,.5),6)
    co=spline([(0,.012,1.49,.085,.085),(0,.008,1.468,.128,.105),(0,.002,1.43,.184,.13),(0,-.002,1.37,.212,.148),(0,-.004,1.29,.214,.158),(0,0,1.15,.205,.155),(0,.0,1.02,.205,.158),(0,.01,.86,.232,.178),(0,.02,.68,.255,.198),(0,.025,.5,.28,.215),(0,.025,.47,.281,.216)],34)
    coat=loft([(tuple(x[:3]),x[3],x[4]) for x in co],CO,56,arc=lambda t:.42-.05*t if t<.3 else .4+.1*(t-.3),fold=lambda t,q:max(0,t-.42)*.13*math.sin(q*9+1.3)*(.6+.4*math.sin(q*2))+.008*math.sin(q*5+t*24),thick=.011,sq=2.25,smooth=80)
    for sd in (-1,1): # lapels, collar, pockets
        C=[skin_of(coat),V1[0]]; zi=[1.12,1.3,1.4,1.462]; xi=[.078,.08,.068,.05]; zo=[1.12,1.3,1.375,1.388,1.396,1.45,1.462]; xo=[.084,.128,.15,.118,.132,.108,.094]
        panel(lambda z:(sd*np.interp(z,zi,xi),sd*np.interp(z,zo,xo)),1.12,1.462,C,.007,mat('cloth','5e4f41'),34,6,.006)
        box((sd*.185,-.125,.93),(.11,.016,.045),mat('cloth','5e4f41'),rot=(4,0,sd*40),bevel=.004)
    tube([(-.085,-.04,1.487),(-.088,.02,1.51),(-.05,.088,1.515),(0,.103,1.515),(.05,.088,1.515),(.088,.02,1.51),(.085,-.04,1.487)],[.012,.021,.026,.027,.026,.021,.012],mat('cloth','5e4f41'),10)
    # arms and hands
    for sd in (-1,1):
        k=spline([(sd*.155,.0,1.392,.044),(sd*.188,.0,1.358,.066),(sd*.226,.004,1.26,.066),(sd*.258,.014,1.13,.060),(sd*.283,-.012,1.0,.056),(sd*.285,-.045,.9,.053),(sd*.286,-.052,.875,.055)],20)
        tube([x[:3] for x in k],[x[3] for x in k],CO,18,lambda t,q:.035*math.exp(-((t-.5)/.12)**2)*math.sin(t*70+q)+.018*math.sin(t*38+q*2+sd)); 
        tube([(sd*.286,-.05,.885),(sd*.286,-.057,.858)],[.045,.044],SH,14)
        hx,hy,hz=sd*.286,-.064,.80
        ball((hx,hy,hz+.012),(.026,.043,.056),SK,16,rot=(8,0,0)); tube([(hx,-.055,.875),(hx,-.06,.84)],[.03,.032],SK,12)
        for i,(ln,y) in enumerate(((.07,-.036),(.08,-.013),(.076,.01),(.058,.031))):
            tube([(hx,hy+y,hz-.022),(hx-sd*.004,hy+y*1.05-.004,hz-.03-ln*.45),(hx-sd*.017,hy+y-.006,hz-.03-ln*.8),(hx-sd*.032,hy+y-.006,hz-.03-ln)],[.0125,.0115,.0105,.006],SK,8)
        tube([(hx-sd*.008,hy-.035,hz+.025),(hx-sd*.022,hy-.056,hz-.002),(hx-sd*.028,hy-.062,hz-.035),(hx-sd*.028,hy-.062,hz-.05)],[.015,.014,.012,.006],SK,8)
    # head: an egg pushed and pulled into a face
    loft([((0,.02,1.44),.056,.058),((0,.02,1.5),.048,.052),((0,.022,1.55),.046,.052),((0,.026,1.6),.045,.05)],SK,20)
    c0=Vector((0,0,1.655)); bm=bmesh.new(); nu,nv=72,54; rows=[]
    G=lambda x,z,cx,cz,sx,sz: math.exp(-((x-cx)/sx)**2-((z-cz)/sz)**2)
    for i in range(1,nv):
        ph=math.pi*i/nv; row=[]
        for j in range(nu):
            a=2*math.pi*j/nu; s=math.sin(ph); x=.076*s*math.cos(a); y=.098*s*math.sin(a)+.008; z=.122*math.cos(ph)
            jaw=min(1,max(0,(-z-.02)/.1)); x*=1-.22*jaw**1.3
            if y<0: y*=1-.10*jaw
            else: y*=1-.4*jaw; 
            if y<.01: # the face
                w=min(1,(.01-y)/.05); ax=abs(x); d=0
                d+=.0045*G(ax,z,.024,.029,.020,.009)+.004*G(ax,z,0,.03,.012,.012)        # brow
                d-=.0135*G(ax,z,.031,.011,.0145,.0105)                                   # sockets
                d+=.0065*G(ax,z,.047,-.014,.017,.014)-.0055*G(ax,z,.044,-.048,.017,.02)  # cheekbone, hollow
                br=max(0,min(1,(.026-z)/.056)); d+=(.006+.019*br)*math.exp(-(x/(.0062+.0035*br))**2)*(1/(1+math.exp((-.031-z)/.0018)))*(1/(1+math.exp((z-.03)/.004)))
                d+=.0085*G(ax,z,.0115,-.026,.0062,.0065)                                 # nostrils' wings
                d+=.0055*G(ax,z,0,-.05,.021,.0055)+.0055*G(ax,z,0,-.0605,.017,.005)-.0055*G(ax,z,0,-.0553,.024,.0019) # lips
                d-=.003*G(ax,z,.026,-.055,.004,.005)+.004*G(ax,z,0,-.072,.018,.005)
                d+=.0085*G(ax,z,0,-.092,.019,.014)                                       # chin
                d-=.002*math.exp(-((ax-.020-(-.03-z)*.55)/.0035)**2)*(1 if -.055<z<-.02 else 0) # lines by the mouth
                y-=d*w; 
            row.append(bm.verts.new((c0.x+x,c0.y+y,c0.z+z)))
        rows.append(row)
    for p,q in zip(rows,rows[1:]):
        for j in range(nu): bm.faces.new((p[j],p[(j+1)%nu],q[(j+1)%nu],q[j]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); finish(bm,SK,uvscale=4,smooth=180)
    for sd in (-1,1):
        e=Vector((sd*.031,-.0700,1.6655)); ball(e,(.0118,)*3,mat('skin','e4dccf',0,.3,1.2),18)
        ball(e+Vector((0,-.0088,-.0004)),(.0060,.0036,.0060),mat('skin','3b2a1c',0,.2),14); ball(e+Vector((0,-.0113,-.0004)),(.0024,.0015,.0024),mat('skin','050505',0,.15),10)
        for up,lo in ((1,18),(-1,21)):
            bm=bmesh.new(); rows=[]
            for i in range(7):
                row=[]
                for j in range(17):
                    a=math.radians(-84+168*j/16); e0=math.radians(lo)*max(0,math.cos(a))**.8; el=e0+(math.radians(85)-e0)*i/6; q=.0131+(.0007 if i==0 else 0); row.append(bm.verts.new((e.x+q*math.cos(el)*math.sin(a),e.y-q*math.cos(el)*math.cos(a),e.z+up*q*math.sin(el))))
                rows.append(row)
            strip(bm,rows,4,False); finish(bm,SK,smooth=180)
        tube([(sd*.012,-.0965,1.683),(sd*.022,-.0955,1.6865),(sd*.034,-.088,1.687),(sd*.047,-.073,1.6815)],[.003,.0043,.0038,.0015],HA,8,flat=.7)
        ball((sd*.0775,.012,1.65),(.007,.017,.03),SK,14,rot=(12,sd*8,-sd*18)); ball((sd*.083,.01,1.652),(.004,.009,.018),mat('skin','a07760'),10,rot=(12,sd*8,-sd*18))
        # moustache, in locks
        for i in range(5):
            f=i/4; tube([(sd*(.002+.007*f),-.1105+.002*f,1.6215-.001*i),(sd*(.014+.006*f),-.109+.004*f,1.6165-.002*i),(sd*(.025+.005*f),-.1015+.004*f,1.610-.0025*i),(sd*(.033+.003*f),-.0935+.004*f,1.603-.002*i)],[.0035,.0052,.0042,.0012],HA,8,seed=i)
        ball((sd*.0725,-.004,1.675),(.006,.018,.034),HA,12)
    # hair at the back and the hat
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=28,v_segments=18,radius=1)
    for v in bm.verts: v.co=Vector((v.co.x*.081,v.co.y*.096+.016,v.co.z*.115+1.668))
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.y<.012+max(0,1.7-v.co.z)*.25 and v.co.z<1.72 or v.co.z<1.585],context='VERTS'); finish(bm,HA,smooth=180,uvscale=5)
    bz=1.722; rows=[]; bm=bmesh.new()
    for i in range(8):
        r=i/7; row=[]
        for j in range(48):
            a=2*math.pi*j/48; rx,ry=.084+.098*r,.104+.098*r; row.append(bm.verts.new((math.cos(a)*rx,math.sin(a)*ry+.006,bz+r*r*(.036*math.cos(a)**2-.016*max(0,-math.sin(a))-.008*max(0,math.sin(a)))+.0025*math.sin(a*3+1)*r)))
        rows.append(row)
    for p,q in zip(rows,rows[1:]):
        for j in range(48): bm.faces.new((p[j],p[(j+1)%48],q[(j+1)%48],q[j]))
    o=finish(bm,FE,uvscale=3,smooth=180); md=o.modifiers.new('s','SOLIDIFY'); md.thickness=.005
    bm=bmesh.new(); rows=[]
    for i,(z,s) in enumerate(spline([(0,1.02),(.03,1.0),(.06,.965),(.085,.91),(.103,.8),(.108,.55),(.102,.25),(.1,.03)],20)):
        row=[]
        for j in range(48):
            a=2*math.pi*j/48; x,y=math.cos(a)*.084*s,math.sin(a)*.104*s+.006; dz=0
            if z>.05: k=min(1,(z-.05)/.045); dz-=.026*k*math.exp(-(x/.02)**2); pin=math.exp(-((y+.07)/.035)**2)*k; x*=1-.28*pin
            row.append(bm.verts.new((x,y,bz+z+dz)))
        rows.append(row)
    for p,q in zip(rows,rows[1:]):
        for j in range(48): bm.faces.new((p[j],p[(j+1)%48],q[(j+1)%48],q[j]))
    bm.faces.new(rows[-1]); finish(bm,FE,uvscale=3,smooth=180); loft([((0,.006,bz+.003),.0868,.1068),((0,.006,bz+.012),.0868,.1068),((0,.006,bz+.03),.0855,.1055)],mat('cloth','1f1a17'),48,caps=False)
# ---------- stage
sc=bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
old.MATERIALS.extend([old.make_material('P',bpy.data.images.load(os.path.join(old.ART,'T_Palette_BC.png')),.95)]*2)
def place(fn,x,y,s=1,turn=0):
    global ROOT,CUR
    CUR=fn.__name__; ROOT=bpy.data.objects.new(CUR,None); sc.collection.objects.link(ROOT); random.seed(3); fn(); ROOT.location=(x,y,0); ROOT.rotation_euler=(0,0,math.radians(turn)); ROOT.scale=(s,)*3
def place_old(name,x,y,turn=0):
    before=set(bpy.data.objects); old.make(name); made=[o for o in bpy.data.objects if o not in before]; r=next(o for o in made if o.parent is None)
    for o in made: o.name='old_'+o.name
    r.location=(x,y,r.location.z); r.rotation_euler=(0,0,math.radians(turn)); old.PIVOTS.clear()
bm=bmesh.new(); bmesh.ops.create_grid(bm,x_segments=1,y_segments=1,size=40); ROOT=None; CUR='g'; finish(bm,mat('rock','a58d66',gain=1.2),uvscale=.4)
def cam(loc,look,lens):
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); c.location=loc; c.rotation_euler=(Vector(look)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); c.data.lens=lens; sc.camera=c
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); sc.collection.objects.link(sun); sun.data.energy=3.6; sun.data.angle=.02; sun.data.color=(1,.9,.76); sun.rotation_euler=(math.radians(48),math.radians(8),math.radians(-38))
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.52,.50,.46,1); w.node_tree.nodes['Background'].inputs[1].default_value=.75
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=48; sc.eevee.use_raytracing=True; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=.25
def shoot(n,rx,ry): sc.render.resolution_x=rx; sc.render.resolution_y=ry; sc.render.filepath=f'{SCR}/{n}.png'; bpy.ops.render.render(write_still=True)
if only in('all','row'):
    place(shack,2.6,2.4,1,-14); place(oilman,.35,-.9,1,8); place(barrel,1.25,-.5,1,20); place(rock,4.6,-.9,.8,30)
    place_old('shack',-5.0,2.4,-14); place_old('oilman',-6.6,-.9,8); place_old('barrel',-5.7,-.5,20); place_old('rock',-2.6,-.7,30)
    cam((-1,-12.6,2.2),(-1,0,1.45),29); shoot('sample_row',1900,800)
if only=='man' or only=='all':
    for o in list(bpy.data.objects):
        if o.parent is None and o.name.split('.')[0] in('oilman',): bpy.data.objects.remove(o)
    place(oilman,40-20,0,1,12) if only=='all' else place(oilman,20,0,1,12)
    cam((20.15,-3.3,1.25),(20.0,0,.98),50); shoot('sample_man',760,1000); cam((20.62,-1.1,1.68),(20.0,-.02,1.62),70); shoot('sample_face',760,760)
if only in('all','props'):
    if only=='props': place(shack,2.6,2.4,1,-14); place(barrel,1.25,-.5,1,20); place(rock,5.1,-.7,.8,30)
    cam((2.2,-3.6,1.5),(2.3,1.0,1.0),32); shoot('sample_props',1100,760)
print('COUNTS',COUNT)
