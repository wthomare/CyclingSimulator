"""Original short-tail road helmet. Coordinates here are in millimetres."""
from math import sin, cos, pi, exp


def build_helmet(mesh,interp,mat,pearl,liner,ice,carbon,rubber):
    # Longitudinal stations: Z, half beam, rim height and crown.
    # A cutaway at the ear transitions into a lower occipital support.
    stations=[
        (-438,  1,1510,1512),(-432, 35,1508,1543),(-414, 63,1504,1576),
        (-390, 81,1500,1599),(-360, 92,1496,1613),(-327, 97,1499,1619),
        (-296, 98,1502,1619),(-266, 95,1493,1614),(-239, 91,1479,1607),
        (-215, 86,1471,1596),(-194, 80,1474,1582),(-178, 73,1481,1567),
        (-168, 65,1488,1556)]
    enamel=mat("Aero / smoked titanium","333e50",.25,.48)
    amber=mat("Aero / ruby prism","ff4925",.24,.16,(.72,.035,.01))
    def ramp(x):
        x=min(1,max(0,x))
        return x*x*(3-2*x)
    def shell(x,t,depth=0):
        z,w,base,top=interp(stations,t)
        a=x*1.615
        s,c=sin(a),cos(a)
        # Chamfered centre ridge, two sculpted longitudinal shoulders.
        shoulder=exp(-((abs(x)-.54)/.111)**2)
        ridge=exp(-(x/.175)**2)
        flute=exp(-((abs(x)-.33)/.085)**2)
        flow=ramp((t-.09)/.34)
        y=base+(top-base)*c+(shoulder*2.7+ridge*1.5-flute*2.4)*flow
        # The tail lip projects beyond the inset exhaust face.
        z+=ramp((t-.62)/.38)*(7*shoulder-18*s*s-3*ridge)
        return ((w-depth)*s/1000,(y-depth*c)/1000,(z+depth*(1-2*t)*.55)/1000)

    def port(i,t):
        side=-1 if i<2 else 1
        outer=i in (0,3)
        a,b=(.158,.438) if outer else (.076,.332)
        c,d=(.555,.943) if outer else (.63,.972)
        def aperture(u):
            return max(0,sin(pi*u))**.61*(1.16-.32*u) if 0<u<1 else 0
        centre=(.631-.088*sin(pi*t)+.021*t if outer else .211+.063*sin(pi*t)-.066*t)
        span=(.067 if outer else .077)*aperture((t-a)/(b-a))
        span+=(.096 if outer else .086)*aperture((t-c)/(d-c))
        return side*centre,span

    # Loft separate bridges with rolled edges over a deeply inset charcoal liner.
    mesh.surface(42,54,lambda u,t:shell(2*u-1,t,8),liner,flip=True)
    for i in range(5):
        def panel(u,t):
            a,wa=port(i-1,t) if i else (-1,0)
            b,wb=port(i,t) if i<4 else (1,0)
            x=a+wa+(b-wb-a-wa)*u
            roll=ramp(wa/.027)*exp(-((x-a-wa)/.014)**2)+ramp(wb/.027)*exp(-((x-b+wb)/.014)**2)
            return shell(x,t,1.65*roll)
        mesh.surface(14,84,panel,pearl,flip=True)
    for i in range(4):
        for side in (-1,1):
            def wall(u,t):
                c,w=port(i,t)
                lip=ramp(w/.027)
                return shell(c+side*w*(1-.14*u),t,1.65*lip+(8-1.65*lip)*u)
            mesh.surface(3,84,wall,lambda u,v:enamel if u<.35 else liner,flip=side<0,
                         mask=lambda u,v:max(port(i,v+q/168)[1] for q in (-1,1))<.00001)
        # A flush longitudinal splitter divides each exhaust throat in two.
        def splitter(u,v):
            t=(.593+.309*v) if i in (0,3) else (.661+.284*v)
            c,w=port(i,t)
            return shell(c+(u-.5)*.021,t,7.85-4.9*sin(pi*v)*sin(pi*u))
        mesh.surface(6,23,splitter,enamel,flip=True)
    # Wrap the lower rim around the temples. The side blade covers the undercut.
    for side in (-1,1):
        def edge(u,t):
            p=shell(side,t,8*u)
            return p[0],p[1]-.004*sin(u*pi),p[2]
        mesh.surface(5,70,edge,rubber,flip=side<0)
        def blade(u,v):
            t=.124+.876*v
            gap=ramp(v/.18)*(.13+.082*sin(v*pi))
            x=1-gap*(1-u)
            return shell(side*x,t,-1.15)
        mesh.surface(6,56,blade,carbon,flip=side>0)
        def rail(u,v):
            t=.298+.65*v
            x=.86-.062*sin(pi*v)+u*.013*ramp(v*8)*ramp((1-v)*9)
            return shell(side*x,t,-1.8)
        mesh.surface(2,38,rail,ice,flip=side>0)
        # Hairline ridge on each side of the crown follows the separation
        # between the outer and inner air channels.
        def reveal(u,v):
            return shell(side*(.367+.052*cos(pi*2*v)+u*.012*sin(pi*v)),.129+.823*v,-.44)
        mesh.surface(2,48,reveal,enamel,flip=side>0)
        # Flush intakes below the longitudinal flutes and a fine edge reveal.
        for j in range(3):
            def slash(u,v):
                return shell(side*(.686+.044*v+.013*u),.516+.032*j+.049*v,-.65)
            mesh.surface(2,6,slash,enamel,flip=side>0)
    # Cut the exit square. A carbon diffuser sinks into the Kamm tail,
    # leaving a thin lip, an angular central keel and a pair of reflectors.
    def back(x,h):
        top=shell(x,1)
        bottom=(top[0]*.86,1.461+.021*x*x,-.212-.008*x*x)
        return tuple(lo+(hi-lo)*h for lo,hi in zip(bottom,top))
    def recess(x,h):
        a,b,z=back(x,h)
        return (a,b,z-.015*sin(pi*h)*(1-x*x))
    mesh.surface(52,12,lambda u,h:recess(2*u-1,h),liner)
    def spoiler(u,v):
        x=2*u-1
        a,b,z=back(x,1-v*(.135+.053*x*x))
        return a,b,z+.003*sin(v*pi)+.001*v
    mesh.surface(54,5,spoiler,pearl,flip=True)
    for j in range(-3,4):
        def fin(u,v):
            x=j*.231*(1-.25*v)+(u-.5)*(.09 if j else .128)
            a,b,z=back(x,.08+v*.799)
            return a,b,z+.001-(1-abs(sin(pi*u))**.5)*.013*sin(pi*v)
        mesh.surface(4,6,fin,enamel if j else pearl)
    for side in (-1,1):
        def optic(u,v):
            x=side*(.062+.61*u)
            a,b,z=back(x,.761+.042*v-.062*u)
            return a,b,z+.0023
        mesh.surface(20,3,optic,amber,flip=side<0)
        # Retention band drops away from the back to meet the cradle.
        def cradle(u,v):
            a=side*u*1.41
            return (.084*sin(a),1.447+.017*v+.037*u*u,-.300+.103*cos(a))
        mesh.surface(26,3,cradle,rubber,flip=side<0)
        def yoke(u,v):
            return (side*(.005+v*.033+.007*u),1.452+.014*v,-.200-.015*v)
        mesh.surface(3,6,yoke,enamel,flip=side<0)
    def dial(u,v):
        a=u*2*pi
        r=(.0116+.00055*cos(a*24))*(1-.15*v)
        return r*cos(a),1.45+r*sin(a),-.2+.010*v
    mesh.surface(72,3,dial,enamel)
    mesh.surface(40,2,lambda u,v:(.010*v*cos(u*2*pi),1.45+.010*v*sin(u*2*pi),-.1897),carbon,flip=True)
    mesh.surface(40,1,lambda u,v:((.007+.001*v)*cos(u*2*pi),1.45+(.007+.001*v)*sin(u*2*pi),-.1894),ice,flip=True)
