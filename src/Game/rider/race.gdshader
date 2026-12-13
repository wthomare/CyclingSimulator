shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

// Both UV sets describe the undeformed body in decimetres and the position
// along the arm. The fabric pattern follows the skin through the entire turn.
uniform sampler2D number_plate : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 steel = vec3(.055,.107,.166);
const vec3 ink = vec3(.009,.016,.034);
uniform vec3 aqua = vec3(.013,.71,1.0);

float line(float d,float width) {
    float pixel = max(.001, fwidth(d)*.62);
    return 1.0-smoothstep(width-pixel,width+pixel,abs(d));
}

void fragment() {
    float x=abs(UV.x);
    float y=UV.y;
    float z=UV2.x;
    float arm=UV2.y;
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
        skin*=1.+.038*tendon+.024*sin(27.*z-5.*x);
        float contact=arm>.03 ? (arm-.65)*8. : min(-2.02-y,y+5.46)*4.;
        skin*=.64+.36*smoothstep(0.,1.,contact);
        dye=mix(dye,skin,exposed);
        rough=mix(rough,.52,exposed);
        knit=1.-exposed;
    }
    float thread=(y+.34*x-.36*z)*137.;
    float weave=sin(thread)*sin((x+z)*168.)*(1.-smoothstep(.6,3.,fwidth(thread)));
    ALBEDO=dye*(1.+.11*weave*knit);
    ROUGHNESS=rough;
    SPECULAR=.35;
    // Warm bounce under the cool key, kept low enough to preserve occlusion.
    EMISSION=aqua*glow*2.7 + exposed*dye*vec3(.14,.08,.04);
    RIM=.21*knit;
    RIM_TINT=.78;
}
