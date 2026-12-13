shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

// Both UV sets describe the undeformed body in decimetres and the position
// along the arm. The fabric pattern follows the skin through the entire turn.
uniform sampler2D number_plate : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 steel = vec3(.055,.107,.166);
const vec3 ink = vec3(.009,.016,.034);
uniform vec3 aqua = vec3(.013,.71,1.0);
uniform bool handlebar_view = false;
// x quadriceps, y gluteals, z hamstrings, w calf. Coordinates are
// anatomical, so the displacement survives both skinning and UV seams.
uniform vec4 left_leg;
uniform vec4 right_leg;
uniform vec4 trunk; // ribs, abdomen, left and right arm support

float belly(float d) {
    float v=max(0.0,1.0-d*d);
    return v*v;
}

void vertex() {
    float x=abs(UV.x);
    float y=UV.y;
    float z=UV2.x;
    float arm=UV2.y;
    bool right=UV.x>0.;
    vec4 load=right ? right_leg : left_leg;
    float bulge=0.;
    if (y<1.8) {
        float front=smoothstep(-.26,.52,z-.18);
        float outer=smoothstep(.03,.62,x-1.21+.10*y);
        float thigh=belly((y+.98)*.53);
        float quad=thigh*(.67*front+.48*outer)+.56*belly((y+2.18)*1.46)*front*(1.-outer);
        float glute=belly((y-.68)*1.05)*smoothstep(.20,1.02,x)*(1.-front);
        float ham=thigh*(1.-front)*(.87-.36*outer);
        float calf=belly((y+4.18+.16*outer)*.81)*(1.-front);
        bulge=dot(load,vec4(.006*quad,.005*glute,.005*ham,.0055*calf));
        bulge-=thigh*.0014*(front*load.z+(1.-front)*load.x);
        bulge-=.0015*load.w*front*belly((y+4.4)*.83);
    } else {
        float brace=right ? trunk.w : trunk.z;
        float ventral=smoothstep(-.73,.79,z);
        float side=smoothstep(.63,1.35,x);
        float ribs=belly((y-4.64)*.58)*(.32+.45*ventral+.36*side);
        float abdomen=belly((y-3.20)*.77)*ventral;
        float lat=belly((y-4.82)*.81)*side*(1.-ventral);
        bulge=(.0068*trunk.x*ribs+.007*trunk.y*abdomen+.004*brace*lat)
            *(1.-smoothstep(-.52,.04,arm));
        bulge+=brace*(.0038*belly((arm-.49)*2.1)+.0018*belly((arm-1.31)*3.1));
    }
    VERTEX+=NORMAL*bulge;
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
        dye*=1.0-.6*line(raglan,.025);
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
        glow+=line(raglan+.055,.017)*smoothstep(4.85,5.2,y);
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
                dye=texture(number_plate,number).rgb*.72;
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
        float pad=abs(x)-.54-.25*y;
        dye=mix(dye,vec3(.006,.009,.021),back*(1.-smoothstep(.0,.046,pad))*(1.-smoothstep(.81,1.38,y)));
        glow=.72*line(piping,.023)*smoothstep(.3,.5,side)*smoothstep(-1.68,-1.47,y)*(1.0-smoothstep(.64,1.37,y));
        rough=.68;
        if(cuff<.32) dye=ink;
        glow+=.36*line(cuff-.22,.026)+.13*line(cuff-.15,.012);
        exposed=1.0-smoothstep(-.008,.008,cuff);
        if(y< -5.46) {
            exposed=0.0;
            dye=y< -5.78 ? steel : ink;
            glow=line(y+5.61,.043)+.28*line(y+5.72,.016);
        }
    }
    if(exposed>0.0) {
        float knee=exp(-pow(abs(y+3.1)*1.98,2.0));
        float elbow=exp(-pow(abs(arm-1.0)*7.0,2.0));
        vec3 skin=vec3(.52,.208,.12)*vec3(1.,1.-.23*(knee+elbow),1.-.20*(elbow+knee));
        float tendon=sin(14.*x+7.*z+2.*y);
        float muscle=exp(-pow(abs(y+4.18)*1.48,2.0));
        float contour=x-.97+.27*z-.09*y;
        skin*=1.+.038*tendon+.024*sin(27.*z-5.*x);
        skin*=1.+muscle*(.13*cos(4.5*contour)-.15*exp(-abs(contour)*8.));
        float contact=arm>.03 ? (arm-.65)*8. : min(-2.02-y,y+5.46)*4.;
        skin*=.64+.36*smoothstep(0.,1.,contact);
        dye=mix(dye,skin,exposed);
        rough=mix(rough,.52,exposed);
        knit=1.-exposed;
    }
    float thread=(y+.34*x-.36*z)*137.;
    float weave=sin(thread)*sin((x+z)*168.)*(1.-smoothstep(.6,3.,fwidth(thread)));
    float glancing=pow(max(0.,1.-abs(dot(NORMAL,VIEW))),3.);
    float rib=sin(38.*(x-.26*y+.16*z))*(1.-smoothstep(.6,2.,fwidth(38.*x)));
    ALBEDO=dye*(1.+(.16*weave+.052*rib)*knit);
    rough-=knit*(.07*weave+.045*glancing);
    // Cloth facets catch light differently across the warp and the weft.
    vec3 warp=normalize(vec3(.68,.72,.14));
    NORMAL=normalize(NORMAL+knit*(warp*weave*.055+vec3(-.72,.68,0.)*rib*.028));
    ROUGHNESS=clamp(rough,.18,.95);
    SPECULAR=.36+.14*exposed;
    // Warm bounce under the cool key, kept low enough to preserve occlusion.
    EMISSION=aqua*(glow*2.7+.054*glancing*knit) + exposed*dye*vec3(.14,.08,.04);
    RIM=.21*knit;
    RIM_TINT=.78;
}
