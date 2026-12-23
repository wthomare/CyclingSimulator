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
    # Resolve the deltoid, patella and garment edges before splitting the sleeves.
    points,uv,quads=subdivide(pts,[(0,0)]*len(pts),faces)
    points,_,quads=subdivide(points,uv,quads)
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


def arm_relief(t,normal,side):
    """Signed surface offset in metres. t=1 at elbow, 2 at wrist."""
    if not .40<t<1.91: return 0.
    nx,ny,nz=normal
    norm=max(1e-10,sqrt(nx*nx+ny*ny+nz*nz))
    lateral=side*nx/norm
    # The flexor surface turns from anterior on the hanging arm to
    # superior on the forearm. Keep the elbow ridge on the opposite side.
    turn=smooth((t-.86)/.28)
    front=(-nz+turn*(.935*ny+.645*nz))/norm
    def lobe(center,width,out,face,power=3):
        return exp(-((t-center)/width)**2)*max(0.,out*lateral+face*front)**power
    # Biceps belly, distal tendon and horseshoe of the triceps.
    d=.0032*lobe(.65,.162,-.18,.98)+.0023*lobe(.835,.106,.08,1.)
    d+=.0036*lobe(.63,.17,.59,-.80)+.0028*lobe(.69,.16,-.58,-.81)
    d-=.0026*lobe(.86,.119,.16,-.98)
    # Olecranon, two epicondyles, lateral hollow and anterior crease.
    d+=.0064*lobe(.999,.063,0.,-1.,5)
    d+=.0033*lobe(.945,.055,.99,-.14,6)+.0041*lobe(.957,.055,-.99,-.14,6)
    d-=.0022*lobe(1.026,.061,.98,-.19,5)+.003*lobe(.997,.039,0.,1.)
    # Oblique brachioradialis, extensor group and ulnar border.
    d+=.0032*lobe(1.19,.233,.82,.57,5)+.003*lobe(1.275,.183,-.86,.51)
    d+=.0028*lobe(1.29,.19,.91,-.41,5)-.0019*lobe(1.37,.23,.99,.09,8)
    d-=.0023*lobe(1.44,.27,-.55,-.835,5)
    d+=.0017*lobe(1.69,.2,.39,.92,18)+.0015*lobe(1.73,.19,.91,-.41,18)
    d+=.0024*lobe(1.835,.042,-.96,-.28,7)
    # Plane the outer surfaces over the ulna and the distal humerus.
    # A broad cut with a narrower flat top breaks up the circular section.
    plane=smooth((abs(lateral)-.49)/.49)
    d-=.0043*plane*exp(-((t-.77)/.22)**2)
    d-=.0038*plane*exp(-((t-1.42)/.30)**2)
    d-=.0028*lobe(1.09,.075,.29,-.95)
    d-=.0035*lobe(.86,.12,-.1,.99)
    d-=.0028*lobe(1.47,.31,.08,-.99)
    d+=.0023*lobe(1.43,.31,-.34,-.94,15)
    return d*smooth((t-.40)/.16)*smooth((1.91-t)/.064)


def leg_relief(x,y,z):
    # The moving reference line follows the femur and then the shin.
    axis=1.525-(y+3.109)*(.100 if y>-3.109 else .101)
    out=abs(x)-axis
    def lobe(center,width,side,span):
        return exp(-((y-center)/width)**2-((out-side)/span)**2)
    front=smooth((z-.24)/.45)
    # Flatten the patellar face between its margins. Keep the insertion
    # below the kneecap narrower than the quadriceps tendon above it.
    d=front*(.0036*lobe(-3.10,.22,0,.39)-.0025*lobe(-3.1,.17,0,.18)
             -.0048*lobe(-2.78,.16,0,.44)-.0037*lobe(-3.37,.14,0,.41)
             +.0027*lobe(-3.49,.18,0,.13))
    # Vastus medialis sits lower than the lateral head. The tibial crest
    # and medial flat run on either side of the shin's long axis.
    d+=front*(.0038*lobe(-2.53,.39,-.31,.24)+.0023*lobe(-2.27,.48,.36,.19)
             +.0039*lobe(-4.22,.72,-.06,.105)-.0047*lobe(-4.16,.65,-.29,.19))
    d-=.0052*smooth((abs(out)-.18)/.21)*exp(-((y+3.13)/.37)**2)
    d-=.0039*smooth((abs(out)-.17)/.23)*exp(-((y+4.41)/.59)**2)
    d-=(1-front)*.0034*lobe(-3.13,.14,0,.34)
    return d*smooth((y+5.25)/.45)*smooth((-y-1.42)/.53)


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
    # Diffuse skinning contributions on the welded shoulder, before cutting
    # the shirt and sleeve. Avoid one triangle being driven by the scapula
    # while the next is rigidly attached to the rotating humerus.
    weights=list(weights)
    zone={i:smooth((abs(x)-.85)/.62)*smooth((y-3.85)/.75)*smooth((.85-t)/.38)
          for i,(x,y,z,t) in enumerate(pattern) if abs(x)>.85 and y>3.85 and t<.85}
    field=[{j:w for j,w in zip(js,ws) if w>0} for js,ws in weights]
    # Blend the deltoid over the cap in physical coordinates. The sleeve
    # pattern t is discontinuous in slope near the axillary fold.
    for i in zone:
        x,y,z=poses[i]
        lateral=abs(x)
        along=(lateral-.180)*.146-(y-1.306)*.965+(z+.239)*.219
        cap=smooth((lateral-.110)/.074)*smooth((.142-along)/.117)*smooth((.122-abs(z+.239))/.075)
        if cap<=0: continue
        bone=30 if x<0 else 31
        amount=cap*(.54+.34*smooth((along+.046)/.1))
        field[i]={k:v*(1-amount) for k,v in field[i].items()}
        field[i][bone]=amount
    for _ in range(96):
        updated=field.copy()
        for i,strength in zone.items():
            f={k:v*(1-.65*strength) for k,v in field[i].items()}
            for j in adjacency[i]:
                for k,v in field[j].items():
                    f[k]=f.get(k,0)+.65*strength*v/len(adjacency[i])
            updated[i]=f
        field=updated
    for i in zone:
        js=sorted(field[i],key=field[i].get,reverse=True)[:4]
        total=sum(field[i][k] for k in js)
        ws=[field[i][k]/total for k in js]
        weights[i]=(tuple(js+[0]*(4-len(js))),tuple(ws+[0.]*(4-len(ws))))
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
        # Broad sacral plane, sloping flanks and a tapered transition into
        # the hamstrings. Keep the centre of the saddle and waistband fixed.
        if -.82<y<1.78:
            mask=smooth((y+.82)/.62)*smooth((1.78-y)/.67)*smooth((Z-.121)/.106)
            side=smooth((abs(X)-.028)/.071)
            rear=mask*smooth((Y-.922)/.059)
            Z-=rear*(.010+.019*side)*smooth((Z-.16)/.108)
            X*=1-.083*mask*smooth((abs(X)-.061)/.071)
            # Load travels from the sacrum via the lateral hip to the
            # proximal femur. Never drive the opposite half of the shorts.
            blend=mask*side*.77
            if blend>0:
                js,ws=weights[i]
                weights[i]=((js[0],32 if X<0 else 33,js[2],js[3]),
                            (ws[0]*(1-blend),blend,0.,ws[3]*(1-blend)))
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
        if y>3.7:
            # Slope from the nuchal line to the acromion. Fill the central
            # notch between the scapulae without moving the collar opening.
            rear=smooth((.04-z)/.64)
            trap=rear*exp(-((y-5.56)/.80)**2)
            ridge=.022*exp(-(x/.47)**2)-.009*exp(-((abs(x)-.73)/.43)**2)
            Y+=trap*ridge
            Z+=trap*ridge*.40
            # Taper the cap down the humerus and soften the folded axilla.
            cap=exp(-((Y-1.292)/.088)**2-((Z+.233)/.105)**2)
            X*=1-.031*cap*smooth((abs(X)-.142)/.077)
            Y-=.007*cap*smooth((abs(X)-.10)/.070)
            Z+=.009*exp(-((abs(X)-.135)/.062)**2-((Y-1.31)/.074)**2)*rear
        poses[i]=(X,Y,Z)
    # Sculpt in the welded reference pose. A second normal pass below accounts
    # for the new contours. Leave the wrist, saddle and ankle contacts intact.
    def bell(d,w):
        return exp(-(d/w)**2)
    offsets=[]
    for i,(x,y,z,t) in enumerate(pattern):
        outer=abs(x)
        delta=0.
        if y>1.8:
            if t>-.32:
                # The sleeve follows the shoulder cap, then tightens around the arm.
                delta+=.0018*bell(t-.10,.24)*smooth((outer-1.42)/.55)
                delta+=.0012*bell(t-.43,.22)*smooth((z-.16)/.57)
                delta-=.0017*bell(t-.29,.069)
                delta+=.0013*bell(t-.584,.037)-.0011*bell(t-.65,.041)
                delta*=smooth((t+.32)/.24)
            else:
                rear=smooth((.15-z)/.64)
                blade=bell(outer-.81+.16*(y-5),.44)*bell(y-5.06,.64)
                groove=bell(x,.125)*bell(y-4.9,1.18)
                chest=bell(outer-.63,.46)*bell(y-5.03,.47)
                clavicle=bell(y-5.72+.12*outer,.118)*bell(outer-.96,.56)
                pec_fold=bell(y-5.01-.44*(outer-1),.16)*bell(outer-1.32,.42)
                delta+=smooth((-t-.32)/.31)*(rear*(.0028*blade-.0012*groove)
                         +(1-rear)*(.004*chest+.0032*clavicle+.004*pec_fold))
                delta+=.0014*bell(y-2.99+.18*outer-.2*z,.053)*rear*smooth((1.17-outer)/.1)
        elif -5.36<y<-.55:
            front=smooth((z+.14)/.58)
            delta+=leg_relief(x,y,z)
            delta+=.0012*bell(y+1.88+.086*z,.051)-.001*bell(y+2.03+.086*z,.054)
            delta+=(1-front)*(.0034*bell(y+4.08,.56)-.0018*bell(y+4.94,.27))
        offsets.append(delta)
    def normals_for(poses):
        normals=[[0.,0.,0.] for p in points]
        for face in faces:
            a,b,c,d=[poses[j] for j in face]
            u,v,w=[c[j]-a[j] for j in range(3)]
            l,m,n=[d[j]-b[j] for j in range(3)]
            for j in face:
                for k,component in enumerate((v*n-w*m,w*l-u*n,u*m-v*l)):
                    normals[j][k]+=component
        return normals
    for i,n in enumerate(normals_for(poses)):
        x,_,_,t=pattern[i]
        offsets[i]+=arm_relief(t,n,1 if x>0 else -1)
        scale=offsets[i]/max(1e-10,sqrt(sum(v*v for v in n)))
        poses[i]=tuple(a+scale*b for a,b in zip(poses[i],n))
    normals=normals_for(poses)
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
