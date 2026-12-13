"""Fit one continuous, subdivided body to the bike. Dimensions in metres after fitting."""
from math import sin,cos,exp,sqrt
from pathlib import Path
from portrait import mean,subdivide


def smooth(k):
    k=max(0,min(1,k))
    return k*k*(3-2*k)


def mix(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))


def cage():
    pts,faces=[],[]
    for line in Path(__file__).with_name("athlete.obj").read_text().splitlines():
        c=line.split()
        if c[0]=="v": pts.append(tuple(map(float,c[1:])))
        if c[0]=="f": faces.append([(int(i)-1,int(i)-1) for i in c[1:]])
    points,_,quads=subdivide(pts,[(0,0)]*len(pts),faces)
    return points,[[i for i,t in q] for q in quads]


def upper_limb(x,y,z):
    # Local arm coordinates. Preserve forearm pronation while turning the bent
    # arm inward onto the hood. Length along the chain is also the sleeve UV.
    a,b,c=x-1.882,5.815-y,z-.214
    upper=(a*1.671+b*1.916-c*.022)/6.464
    out=.754*a-.657*b
    elbow=(.218,1.055,-.182)
    shoulder=(.180,1.306,-.239)
    arm=mix(shoulder,elbow,upper)
    arm=(arm[0]+out*.079,arm[1]+out*.012-c*.018,arm[2]-c*.080)
    a,b,c=x-3.553,3.899-y,z-.192
    fore=(a*1.329+b*1.265+c*1.876)/6.887
    out=.69*a-.724*b
    depth=.518*a+.494*b-.70*c
    wrist=(.201,.953,-.451)
    forearm=mix(elbow,wrist,fore)
    forearm=(forearm[0]+out*.092,forearm[1]-.087*depth,forearm[2]+.034*depth)
    # Tuck the cut end of the forearm inside the gauntlet.
    forearm=mix(forearm,mix(elbow,wrist,fore),.30*smooth((fore-.89)/.11))
    joint=smooth((upper+fore-.55)/.90)
    t=upper+(1+fore-upper)*joint
    return mix(arm,forearm,joint),t


def fit(point):
    px,y,z=point
    s=1 if px<0 else -1
    x=abs(px)
    # Lumbar flexion extends gradually into the thoracic arch. The waist turns
    # with the pelvis and both scapulae reach forwards independently of the neck.
    t=(y-1.15)/4.665
    depth=(z-.19)*.094
    lean=.52+.57*min(1,max(0,t))
    spread=smooth((x-1.0)/.91)
    torso=(x*(.098-.009*smooth(t)),
           1.014+t*(.413-.103*t)-depth*sin(lean),
           .145-t*(.240+.102*t)-depth*cos(lean)-.034*spread*smooth(t))
    collar=smooth((y-6.02)/.82)*smooth((1.36-x)/.73)
    torso=mix(torso,(x*.062,1.38+(y-6.82)*.038-(z-.32)*.015,-.241-(z-.32)*.049),collar)
    arm,t_arm=upper_limb(x,y,z)
    reach=smooth((x-1.36-.38*max(0,5.45-y))/.98) if x>1.3 and y>2 else 0
    if x>2.9: reach=1
    if reach<1: t_arm=t_arm*reach-(1-reach)
    upper=mix(torso,arm,reach)
    # Rotate the femur and tibia from the A-pose into the rig's bent bind pose.
    # The anterior hip crease is higher than the loaded underside of the seat.
    d=(1.152-y)/4.261
    k=(-3.109-y)/4.349
    dx=(x-1.098-.427*d)*.090
    dz=(z+.038-.345*d)*.101
    thigh=(.105+dx,1.005-.3336*d+.6*dz,.148-.2502*d-.8*dz)
    dx=(x-1.525-.439*k)*.094
    dz=(z-.307+.118*k)*.104
    shin=(.105+dx,.6714-.39615*k-.31225*dz,-.1022+.13021*k-.95*dz)
    # Sink the sock into the shoe last, closing the ankle under the padded rim.
    shin=mix(shin,(.105+dx*.74,.275-.225*(k-1),.028-.61*dz),smooth((k-.89)/.13))
    leg=mix(thigh,shin,smooth((k+.18)/.36))
    lower=smooth((1.75-y+.29*z)/1.82)
    # Keep the front of the waistband on the torso at maximum hip flexion.
    lower*=1-.36*smooth((z-.55)/.54)*smooth((y-.14)/.89)
    pos=mix(upper,leg,lower)
    # Preserve the continuous crotch and saddle contact across all pedal phases.
    X,Y,Z=pos
    if -.96<y<1.8:
        X*=1-smooth((y+.96)/.94)*(1-smooth(x/.18))
        contact=smooth((Z-.043)/.09)*(1-smooth((X-.042)/.063))
        Y+=max(0,.944-Y)*contact*smooth((y+.96)/.94)
    seat=1-smooth((1.15-y+.38*z)/1.95)*smooth(x/.61)
    knee=smooth((k+.135)/.27)
    foot=.47*smooth((k-.84)/.23)
    bone=0 if s<0 else 3
    if y>1.8:
        if t_arm>0:
            # Shoulder, elbow and cuff. Keep shared vertices of the sleeve
            # and torso identical, even when only one arm reaches out.
            joint=8 if s<0 else 11
            root=1-smooth(t_arm/.46)
            fore=smooth((t_arm-.77)/.46)
            cuff=smooth((t_arm-1.80)/.18)
            weights=((20 if s<0 else 21,18 if s<0 else 19,joint,joint+1),
                     (root,(1-root)*(1-fore),fore*(1-cuff),cuff))
        else:
            # Feather the clavicle into the sternum, leaving the collar and
            # lower ribs on the thorax. Arm roots meet this field at weight 1.
            shoulder=max(smooth((x-.65)/1.21)*smooth((y-3.85)/1.4),
                         smooth((t_arm+.54)/.54))
            lumbar=smooth((y-1.8)/1.28)
            ribs=smooth((y-2.85)/1.43)
            chest=smooth((y-4.1)/1.35)
            if y<3.85 and t_arm<=-.54:
                weights=((6,22,23,7),(1-lumbar,lumbar-ribs,ribs-chest,chest))
            else:
                blade=smooth((.31-z)/.64)*smooth((-t_arm)/.44)
                # The back of the shoulder slides over the ribs. The front
                # follows the collarbone all the way to the arm seam.
                weights=((22 if y<4.1 else 23,23 if y<4.1 else 7,
                          20 if s<0 else 21,26 if s<0 else 27),
                         ((1-shoulder)*(1-ribs if y<4.1 else 1-chest),
                          (1-shoulder)*(ribs if y<4.1 else chest),
                          shoulder*(1-blade),shoulder*blade))
    else:
        weights=((bone,bone+1,bone+2,6),(1-seat-knee,knee-foot,foot,seat))
    return (s*X,Y,Z),weights,(-px,y,z,t_arm)


def tailor(meshes,material):
    points,faces=cage()
    poses,weights,pattern=zip(*(fit(pt) for pt in points))
    # Relax compressed folds before partitioning. Normals at the waist and
    # raglan seams must agree even when the arms alone are shown in cockpit.
    adjacency=[set() for _ in points]
    for f in faces:
        for i,j in zip(f,f[1:]+f[:1]):
            adjacency[i].add(j)
            adjacency[j].add(i)
    for _ in range(5):
        relaxed=[]
        for i,(x,y,z,t) in enumerate(pattern):
            strength=.12
            if -1.6<y<5.7 and t<.24: strength=.52
            if -.9<y<1.8 or -.8<t<.42: strength=.74
            if .86<t<1.14: strength=.54
            relaxed.append(mix(poses[i],mean([poses[j] for j in adjacency[i]]),strength))
        poses=relaxed
    for i,(x,y,z,t) in enumerate(pattern):
        X,Y,Z=poses[i]
        # Bridge the shorts over the chamois. Tailor the rear pockets and let
        # fabric concertina where the waist bends on the drops.
        if t<0 and y>-.7:
            Z+=.012*exp(-(x/.37)**2-((y-.9)/.85)**2)*smooth(-z/.5)*smooth((y+.7)/.5)
            # Smooth front panel covers the bend at the groin.
            Z+=.012*exp(-(x/.56)**2-((y-.95)/.64)**2)*smooth(z)
            if y<1.6 and z>.35:
                w=smooth((z-.35)/.48)*smooth((1.6-y)/.6)*smooth((y+.62)/.6)*(1-smooth(abs(x)/.95))
                Y+=(.947+.026*y-Y)*w
                Z+=(.055-.014*y-Z)*w
            hem=y-1.94-.20*z
            pocket=smooth((1.19-abs(x))/.28)*smooth(-z/.37)*smooth((hem-.18)/.27)*smooth((1.18-hem-.14*abs(x))/.25)
            lift=.014*pocket*(.7+.3*cos(x*8.15))
            fold=.0038*sin(hem*19+abs(x)*3+3*z)*exp(-((hem-.65)/.71)**2)*smooth((abs(x)-.53)/.61)
            Y+=.58*lift-fold*z
            Z+=.78*lift-fold*z
            X+=fold*x*.76
        poses[i]=(X,Y,Z)
    normals=[[0.,0.,0.] for p in points]
    for f in faces:
        a,b,c,d=[poses[i] for i in f]
        u,v,w=[c[i]-a[i] for i in range(3)]
        l,m,n=[d[i]-b[i] for i in range(3)]
        for i in f:
            normals[i][0]+=v*n-w*m
            normals[i][1]+=w*l-u*n
            normals[i][2]+=u*m-v*l
    cache={}
    for f in faces:
        x,y,z,t=mean([pattern[i] for i in f])
        if t>2.015 or y< -7.52: continue
        part=2 if t>.35 else 1 if y<2.1 else 0
        vertices,indices=meshes[part].groups.setdefault(material,([],[]))
        for j in (0,1,2,0,2,3):
            i=f[j]
            if (part,i) not in cache:
                cache[part,i]=len(vertices)
                length=max(1e-10,sqrt(sum(v*v for v in normals[i])))
                normal=tuple(v/length for v in normals[i])
                vertices.append((poses[i],normal,pattern[i],weights[i]))
            indices.append(cache[part,i])
