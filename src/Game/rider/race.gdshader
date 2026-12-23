shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

// Both UV sets describe the undeformed body in decimetres and the position
// along the arm. The fabric pattern follows the skin through the entire turn.
#include "res://rider/dermis.gdshaderinc"
uniform sampler2D number_plate : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 steel = vec3(.055,.107,.166);
const vec3 ink = vec3(.009,.016,.034);
uniform vec3 aqua = vec3(.013,.71,1.0);
uniform bool handlebar_view = false;
uniform vec2 moisture; // perspiration, residual rain
// x quadriceps, y gluteals, z hamstrings, w calf. Coordinates are
// anatomical, so the displacement survives both skinning and UV seams.
uniform vec4 left_arm;
uniform vec4 right_arm;
uniform vec4 left_leg;
uniform vec4 right_leg;
uniform vec4 trunk; // ribs, abdomen, left and right arm support
uniform vec4 secondary;
uniform vec2 airflow; // wind amplitude and continuous phase

float belly(float d) {
    float v=max(0.0,1.0-d*d);
    return v*v;
}

// Displacement in metres in the limb's bind frame. Inner and outer
// compartments share volume while the tendons taper towards both cuffs.
float anatomy(float x,float y,float z,float arm,vec4 leg,vec4 grip){
    float outwards=.69*(x-3.553)-.724*(3.899-y);
    float depth=.518*(x-3.553)+.494*(3.899-y)-.70*(z-.192);
    float f=arm-1.;
    float span=smoothstep(.02,.16,f)*(1.-smoothstep(.72,.89,f));
    float radial=outwards+.32*depth+.17*f;
    float extensor=belly((radial-.32)*3.1)*belly((f-.32)*2.12);
    float flexor=belly((depth-.26)*3.6)*belly((f-.39)*2.22);
    float split=belly((radial-.105)*9.)*belly((f-.42)*2.4);
    float tendon=belly((radial-.19)*10.)*belly((f-.68)*4.);
    float forearm=span*((.0023+.0029*grip.w)*(extensor+.73*flexor-.57*split)
                    +.0013*tendon-.0008*belly((f-.64)*4.));
    float k=(-3.109-y)/4.349;
    float lateral=x-1.525-.439*k;
    float rear=.307-.118*k-z;
    float h=-y-3.109;
    float inside=belly((lateral+.21-.076*h)*3.45)*belly((h-1.19+.13*leg.w)*1.12);
    float outside=belly((lateral-.25+.053*h)*3.64)*belly((h-.98+.09*leg.w)*1.26);
    float cleft=belly((lateral+.035*h)*8.4)*belly((h-1.24)*1.37);
    float calf=smoothstep(.03,.38,rear)*(.0029+.0036*leg.w)*(inside+.78*outside-.37*cleft);
    calf+=.0017*belly((abs(lateral)-.31)*5.)*belly((h-1.65)*1.44);
    calf-=.0014*belly((abs(lateral)-.14)*9.)*belly((h-2.02)*2.32);
    return forearm+calf*smoothstep(.18,.44,h)*(1.-smoothstep(2.07,2.34,h));
}

// One fold profile drives both the silhouette and the surface normal.
float ridge(float p){
    return belly(p)-.46*belly(p-1.12)-.36*belly(p+1.18);
}
float tailoring(float x,float y,float z,float arm,vec4 leg,float brace){
    float wind=airflow.x*sin(airflow.y+4.*z+2.6*y);
    float pocket=(1.-smoothstep(-.4,.15,z))*smoothstep(.35,1.08,x);
    float side=smoothstep(.71,1.34,x);
    float cloth=1.-smoothstep(-.38,.05,arm);
    float waist=y-2.48-.2*z+.29*(x-.85)+.063*trunk.y+.055*leg.x;
    float lower=ridge(waist*9.)+.52*ridge((waist-.34+.13*x)*10.);
    float diagonal=y-3.49-.74*(x-1.15)-.23*z-.12*trunk.x+.18*brace;
    float stretch=ridge(7.7*diagonal)*side*(1.-.34*trunk.x);
    float pull=ridge(10.*(y-2.81-.35*x+.12*wind))*pocket;
    float sleeve=ridge(39.*(arm-.51+.049*z+.017*brace))*belly((arm-.49)*6.);
    float bib=ridge(10.*(y+1.81+.085*z+.072*leg.x))*smoothstep(.51,1.12,x);
    return cloth*(.0028*lower*side+.0023*stretch+.0017*pull)+.00125*sleeve+.00105*bib;
}

varying float profile;
varying float drape;
void vertex() {
    float x=abs(UV.x);
    float y=UV.y;
    float z=UV2.x;
    float arm=UV2.y;
    bool right=UV.x>0.;
    vec4 load=right ? right_leg : left_leg;
    profile=anatomy(x,y,z,arm,load,right ? right_arm : left_arm);
    drape=tailoring(x,y,z,arm,load,right ? trunk.w : trunk.z);
    float bulge=0.;
    if (y<1.8) {
        float front=smoothstep(-.26,.52,z-.18);
        float outer=smoothstep(.03,.62,x-1.21+.10*y);
        float thigh=belly((y+.98)*.53);
        float quad=thigh*(.67*front+.48*outer)+.56*belly((y+2.18)*1.46)*front*(1.-outer);
        float glute=belly((y-.68)*1.05)*smoothstep(.20,1.02,x)*(1.-front);
        float ham=thigh*(1.-front)*(.87-.36*outer);
        float calf=belly((y+4.18+.16*outer)*.81)*(1.-front);
        // Two calf heads load unequally. The narrow groove ends above the Achilles.
        float groove=belly((x-1.525+.1*(3.109+y))*6.)*belly((y+4.18)*1.48)*(1.-front);
        float medial=belly((y+4.01)*1.41)*(1.-outer)*(1.-front);
        float soleus=belly((y+4.68)*1.61)*outer;
        bulge=dot(load,vec4(.0046*quad,.0018*glute,.0037*ham,.0036*calf+.002*soleus));
        bulge+=(.0012+.0019*load.w)*(medial-.81*groove);
        bulge+=.0015*load.x*belly((y+2.03)*2.12)*front*(1.-outer);
        bulge-=thigh*.0014*(front*load.z+(1.-front)*load.x);
        bulge-=.0015*load.w*front*belly((y+4.4)*.83);
    } else {
        float brace=right ? trunk.w : trunk.z;
        float ventral=smoothstep(-.73,.79,z);
        float side=smoothstep(.63,1.35,x);
        float ribs=belly((y-4.64)*.58)*(.32+.45*ventral+.36*side);
        float abdomen=belly((y-3.20)*.77)*ventral;
        float lat=belly((y-4.82)*.81)*side*(1.-ventral);
        bulge=(.0094*trunk.x*ribs+.0086*trunk.y*abdomen+.004*brace*lat)
            *(1.-smoothstep(-.52,.04,arm));
        bulge+=brace*(.0018*belly((arm-.49)*2.1)+.0007*belly((arm-1.31)*3.1));
        vec4 tension=right ? right_arm : left_arm;
        // Isolate the flexor and extensor bellies, leaving the elbow tip
        // and the tendons near the glove free from radial inflation.
        float flexor=smoothstep(-.16,.52,z);
        float radial=smoothstep(-.12,.34,.69*(x-3.553)-.724*(3.899-y));
        float old_upper=.003*belly((arm-.53)*3.2)*mix(tension.z,tension.y,ventral);
        float biceps=.0028*tension.y*belly((arm-.645+.043*tension.y)*4.1)*flexor;
        float triceps=.0024*tension.z*belly((arm-.59)*3.65)*(1.-flexor);
        bulge+=.004*tension.x*belly((arm-.19)*4.)+mix(old_upper,biceps+triceps,smoothstep(.40,.56,arm))
              +.0017*tension.w*belly((arm-1.31)*3.4)*(.25+.75*radial);
        // Ripples travel from the chest toward the loose pocket and hem.
        // Hold the seams, neck, bare forearms and the number plate steady.
        // A small compression fold sits above the waist band.
        float gather=belly((y-2.41-.19*z)*2.48)*smoothstep(.64,1.14,x);
        bulge+=.0019*gather*sin(23.*y+4.9*x+2.7*z+.4*trunk.x);
        float pocket=belly((y-2.85)*.94)*(1.-ventral)*smoothstep(.15,.80,x);
        float sleeve=belly((arm-.40)*5.0);
        float wave=sin(airflow.y+4.*z+2.6*y+UV.x)*.71+sin(airflow.y*1.72+6.*z-5.*x)*.29;
        bulge+=airflow.x*wave*(.0032*pocket+.0017*sleeve);
    }
    // Soft tissue moves relative to the skeleton. Keep the glove, knee and shoe anchors fixed.
    float forearm=belly((arm-1.38)*2.65);
    float calf_mask=belly((y+4.18)*1.12);
    float thigh_mask=belly((y+.98)*.88);
    float impact=secondary.z*(.0032*forearm+.0038*calf_mask+.0044*thigh_mask);
    float ripple=sin(5.*y+4.*z)*secondary.w*(.0028*forearm+.0029*calf_mask+.0036*thigh_mask);
    VERTEX+=NORMAL*(bulge+profile+drape+impact+ripple);
}

float line(float d,float width) {
    float pixel = max(.001, fwidth(d)*.62);
    return 1.0-smoothstep(width-pixel,width+pixel,abs(d));
}

void fragment() {
    float x=abs(UV.x);
    float y=UV.y;
    float z=UV2.x;
    float arm=UV2.y;
    // The elbow is at 1.0 in the rest pose. Keep only the forearm in
    // the cockpit so the moving sleeve cannot cross the near plane.
    if (handlebar_view && arm < 1.08) discard;
    float back=1.0-smoothstep(-.4,.15,z);
    float knit=1.0;
    float glow=0.0;
    float rough=.78;
    vec3 dye=ink;
    float exposed=0.0;
    if (arm>.03) {
        float cuff=arm-.652;
        dye=mix(steel,ink,smoothstep(.04,.51,arm));
        float ribs=(z+arm*.2)*91.;
        dye*=1.+.14*cos(ribs)*(1.-smoothstep(.7,3.0,fwidth(ribs)));
        if(cuff>-.13) dye=vec3(.017,.07,.109);
        glow=line(cuff+.125,.014)+.27*line(cuff+.083,.005);
        exposed=smoothstep(-.004,.004,cuff);
        if(arm>1.91) {
            exposed=0.0;
            dye=ink;
        }
    } else if (y>1.63) {
        float hem=y-1.94-.20*z;
        float panel=y-4.77-.37*x+.19*z;
        dye=mix(steel*vec3(.35,.45,.57),steel,smoothstep(-.05,.05,panel));
        float raglan=x-1.21-.48*(6.1-y);
        dye=mix(dye,steel,smoothstep(-.02,.02,raglan));
        dye*=1.0-.30*line(raglan,.020);
        // Mesh inserts on the flanks, piped edge and oblique compression folds.
        float vent=abs(z-.31+.09*(y-2.))-(.22+.07*(y-2.));
        float underarm=smoothstep(.8,1.26,x)*(1.-smoothstep(4.65,5.25,y));
        dye=mix(dye,ink,underarm*(1.-smoothstep(-.02,.02,vent)));
        dye+=vec3(.044,.075,.09)*line(vent,.017)*underarm;
        // Tension creases radiate from the underarm to the rear pocket.
        float fold=hem*14.+x*4.1+2.*sin(z*3.+x*.7);
        float sidewall=smoothstep(.72,1.34,x)*(1.-smoothstep(.42,2.4,hem));
        dye*=1.+sidewall*(.22*cos(fold)+.09*sin(fold*2.));
        rough-=.12*sidewall*cos(fold);
        float crease=hem*19.+x*3.+3.*z;
        dye*=1.+.20*cos(crease)*smoothstep(.4,1.15,x)*(1.-smoothstep(.2,1.32,hem));
        if(hem<.2) dye=ink;
        glow=back*(.85*line(panel,.029)+.26*line(panel-.115,.012))*(1.0-smoothstep(1.33,1.5,x));
        glow+=.36*line(raglan+.055,.012)*smoothstep(5.12,5.69,y);
        glow+=.3*line(vent+.063,.014)*underarm*smoothstep(.2,.8,hem);
        if(z>.45) {
            dye=mix(dye,ink,line(x,.046));
            glow+=.22*line(x,.009);
        }
        float wing=(1.-smoothstep(1.15,1.45,x))*smoothstep(.19,.57,x);
        glow+=back*wing*(.62*line(panel-.48,.033)+.19*line(panel-.63,.014));
        // Reflective shoulder yoke with inset perforations and twin bonded seams.
        float shoulder=panel-.84+.25*x;
        float inset=wing*back*smoothstep(-.16,-.1,shoulder)*(1.-smoothstep(.11,.18,shoulder));
        vec2 mesh_uv=vec2(23.*x,19.*shoulder);
        float holes=(1.-smoothstep(.13,.32,length(fract(mesh_uv)-.5)))*
            (1.-smoothstep(.35,1.,fwidth(mesh_uv.x)));
        dye=mix(dye,steel*.68+vec3(.06,.08,.105),inset*(1.-holes));
        glow+=back*wing*(.82*line(shoulder+.15,.018)+.46*line(shoulder-.19,.011));
        rough-=inset*.27;
        if(back>.9) {
            float pocket=hem-1.105+.14*x;
            if(hem>.23 && pocket<.0 && x<1.17) {
                dye=steel*(.72+.28*cos(x*8.15));
                dye*=1.0-.59*line(x-.385,.018);
                dye+=vec3(.06)*line(pocket+.04,.031);
                glow+=.54*line(hem-.31,.018);
            }
            vec2 number=vec2(.5+UV.x/1.56,.5-(y-3.96)/1.08);
            if(max(abs(number.x-.5),abs(number.y-.5))<.5) {
                vec2 hem_uv=min(number,1.-number);
                float border=min(hem_uv.x,hem_uv.y);
                dye=texture(number_plate,number).rgb*.73;
                dye*=.75+.25*smoothstep(0.,.022,border);
                dye*=1.-.29*line(border-.022,.0035)*(.5+.5*cos((number.x+number.y)*275.));
                dye*=1.+.085*sin(17.*number.x+3.*number.y+.5*trunk.x);
                rough=.65;
            }
        }
        dye=mix(dye,ink,smoothstep(6.39,6.45,y-.58*x*x));
    } else {
        float cuff=y+2.03+.086*z;
        float side=x-(1.26-.105*y);
        float piping=.52-abs(z-.31+.09*y);
        dye=mix(ink,vec3(.032,.055,.093),smoothstep(.0,.04,piping)*smoothstep(.3,.5,side));
        float seam=abs(x-.77-.15*z+.16*y);
        dye*=1.-.63*line(seam,.027)*back;
        dye+=vec3(.03,.044,.058)*line(seam-.052,.012)*back;
        // Diagonal tension from the active leg across the seat panel.
        float drive=UV.x>0. ? right_leg.y : left_leg.y;
        float bias=y-.75+.33*x-.095*drive;
        float panel=back*belly((bias-.06)*.83)*smoothstep(.26,.64,x);
        dye*=1.-.30*panel+.11*panel*drive;
        dye*=1.-.18*panel*belly((bias-.015)*6.);
        dye+=vec3(.012,.024,.036)*back*line(bias-.26,.019)*smoothstep(.32,.54,x);
        float pad=abs(x)-.54-.25*y;
        dye=mix(dye,vec3(.006,.009,.021),back*(1.-smoothstep(.0,.046,pad))*(1.-smoothstep(.81,1.38,y)));
        glow=.72*line(piping,.023)*smoothstep(.3,.5,side)*smoothstep(-1.68,-1.47,y)*(1.0-smoothstep(.64,1.37,y));
        rough=.68+.12*panel;
        if(cuff<.32) dye=ink;
        glow+=.36*line(cuff-.22,.026)+.13*line(cuff-.15,.012);
        exposed=1.0-smoothstep(-.008,.008,cuff);
        if(y< -5.46) {
            exposed=0.0;
            dye=y< -5.78 ? steel : ink;
            glow=line(y+5.61,.043)+.28*line(y+5.72,.016);
        }
    }
    vec3 grain=skin_sample(vec3(UV,z)*.1);
    if(exposed>0.0) {
        float knee=exp(-pow(abs(y+3.1)*1.98,2.0));
        float elbow=exp(-pow(abs(arm-1.0)*7.0,2.0));
        float joint=max(elbow,knee);
        vec3 skin=complexion(vec3(.48,.183,.105),grain,.79*joint+.22*moisture.x);
        float hem_dist=arm>.03 ? (arm-.652)*2.9 : -2.02-y;
        skin*=mix(vec3(1.13,1.21,1.25),vec3(1.),smoothstep(.025,.17,hem_dist));
        // Diffuse colour beneath the surface follows the extensor side.
        float wrap=arm>.03 ? arm : -y*.46;
        float trace=z+.19*sin(4.2*wrap+x)+.055*sin(13.*wrap)+.08;
        float branch=trace+.44*(wrap-1.42)+.029*cos(19.*wrap);
        float vessel=exp(-abs(trace)*18.)*belly((wrap-1.6)*1.8);
        vessel+=.57*exp(-abs(branch)*25.)*belly((wrap-1.64)*4.5);
        skin*=mix(vec3(1.),vec3(.77,.94,1.02),vessel);
        float sweep=arm>.03 ? z+.14*(arm-1.2) : x-.93+.1*(y+4.);
        float belly_mask=belly((wrap-1.41)*2.12);
        skin*=1.+belly_mask*(.088*cos(6.7*sweep)-.10*exp(-9.*abs(sweep+.21)));
        skin*=1.-.048*joint*cos(sweep*23.+wrap*8.);
        float tendon=sin(14.*x+7.*z+2.*y);
        float muscle=exp(-pow(abs(y+4.18)*1.48,2.0));
        float contour=x-.97+.27*z-.09*y;
        skin*=1.+.014*tendon+.011*sin(27.*z-5.*x);
        skin*=1.+muscle*(.13*cos(4.5*contour)-.15*exp(-abs(contour)*8.));
        float contact=arm>.03 ? (arm-.65)*8. : min(-2.02-y,y+5.46)*4.;
        skin*=.64+.36*smoothstep(0.,1.,contact);
        dye=mix(dye,skin,exposed);
        if(arm>.65) {
            float outside=.69*(x-3.553)-.724*(3.899-y);
            float crease=arm-.989-.038*outside;
            float fold=belly(crease*42.)*smoothstep(.24,.56,z);
            float ridge=belly((outside-.18+.09*sin(arm*9.))*22.)*belly((arm-1.55)*3.);
            dye*=1.-.18*fold;
            dye*=mix(vec3(1.),vec3(.89,.99,.98),ridge*exposed);
        }
        rough=mix(rough,.61+.23*(grain.b-.5)+.043*joint,exposed);
        knit=1.-exposed;
    }
    vec2 surface=vec2(UV.x+.48*z,y+.33*z);
    float pores=fract(sin(dot(floor(surface*83.),vec2(72.16,31.23)))*2374.76)-.5;
    float fine=1.-smoothstep(.012,.049,length(fwidth(surface)));
    float sweat=moisture.x;
    float rain=moisture.y;
    float spine=exp(-x*1.6)*back*smoothstep(2.,3.,y)*(1.-smoothstep(5.1,6.,y));
    float wet=clamp(.78*rain+sweat*(.24+.74*spine),0.,1.);
    float crease=sin(21.*y+4.*x+3.*z+.44*trunk.x);
    float tension=back*belly((y-2.5)*1.52)*smoothstep(.48,1.,x);
    dye*=1.+knit*(.23*crease*tension-.23*wet);
    vec2 cell=surface*vec2(16.,13.);
    float drop=fract(sin(dot(floor(cell),vec2(34.15,71.23)))*4375.14);
    float beads=step(.73,drop)*(1.-smoothstep(.03,.17,length(fract(cell)-.5)))*fine*max(sweat,rain);
    dye*=mix(vec3(1.),vec3(1.05,.94,.9),exposed*sweat);
    dye*=1.+.085*pores*fine*knit;
    // Flatlock stitches and tension grooves around the rear pockets.
    float seamDist=abs(x-1.11+.18*(y-3.1)+.07*z);
    float torso=back*smoothstep(1.91,2.4,y)*(1.-smoothstep(4.7,5.25,y));
    float stitch=.53+.47*sin(86.*y);
    dye+=vec3(.05,.074,.096)*torso*line(seamDist-.05,.015)*stitch;
    dye*=1.-.44*torso*line(seamDist,.024);
    float textureScale=1.-smoothstep(.012,.065,length(fwidth(surface)));
    float vents=cos(55.*surface.x)*sin(77.*surface.y+1.4*sin(55.*surface.x));
    dye*=1.+knit*textureScale*.19*vents;
    // Staggered mesh loops on the sleeves and side panels, filtered at distance.
    vec2 loops=vec2(57.*surface.x,74.*surface.y);
    float resolved=1.-smoothstep(.19,.62,length(fwidth(loops)));
    loops.x+=.5*mod(floor(loops.y),2.);
    float crochet=(1.-smoothstep(.1,.32,length(fract(loops)-.5)))*resolved;
    dye*=1.-.34*crochet*knit;
    float thread=(y+.34*x-.36*z)*137.;
    float weave=sin(thread)*sin((x+z)*168.)*(1.-smoothstep(.6,3.,fwidth(thread)));
    float glancing=pow(max(0.,1.-abs(dot(NORMAL,VIEW))),3.);
    float rib=sin(38.*(x-.26*y+.16*z))*(1.-smoothstep(.6,2.,fwidth(38.*x)));
    ALBEDO=dye*(1.+(.16*weave+.052*rib)*knit);
    rough-=knit*(.07*weave+.045*glancing);
    // Cloth facets catch light differently across the warp and the weft.
    vec3 warp=normalize(vec3(.68,.72,.14));
    vec3 skin_n=relief_normal(VERTEX,NORMAL,(grain.b-.5)*.00020+beads*.00011+.76*profile);
    NORMAL=relief_normal(VERTEX,NORMAL,drape*.82);
    ALBEDO*=1.+knit*clamp(drape*60.,-.14,.12);
    NORMAL=mix(NORMAL,skin_n,exposed);
    NORMAL=normalize(NORMAL+knit*(warp*weave*.055+vec3(-.72,.68,0.)*rib*.028));
    rough-=wet*mix(.125,.11,knit)+.22*beads;
    ROUGHNESS=clamp(rough+.062*fine*pores,.16,.95);
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
    SSS_STRENGTH=exposed*.15;
#endif
    CLEARCOAT=.04*wet+.46*beads;
    CLEARCOAT_ROUGHNESS=.17;
    SPECULAR=.32+.043*exposed;
    // Warm bounce under the cool key, kept low enough to preserve occlusion.
    EMISSION=aqua*(glow*1.64+.054*glancing*knit) + exposed*dye*vec3(.14,.08,.04);
    RIM=.21*knit;
    RIM_TINT=.78;
}
