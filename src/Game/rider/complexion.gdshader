shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
#include "res://rider/dermis.gdshaderinc"
uniform sampler2D portrait : source_color,filter_linear_mipmap;
uniform vec4 base_tone : source_color;
uniform vec2 moisture;
uniform mat4 skull;
uniform vec4 secondary;
uniform vec4 expression; // ventilation, lip gap, strain and flow
varying vec3 rest;
void vertex(){
    // Work in the skull bind frame so neither head turns nor road grade move the jaw mask.
    rest=(inverse(skull)*vec4(VERTEX,1.)).xyz;
    // Centre of the closed lips in the exported head, after the neck lift.
    float x=abs(rest.x);
    float mouth=1.4317-.002*smoothstep(.006,.025,x);
    float front=smoothstep(.327,.388,-rest.z);
    float lower=1.-smoothstep(mouth-.00065,mouth+.00052,rest.y);
    float corner=1.-smoothstep(.007,.032,x);
    float chin=1.-smoothstep(1.407,1.425,rest.y);
    float jaw=front*lower*mix(corner,1.,chin);
    float gap=.0076*expression.y;
    float cheek=front*exp(-pow(abs(x-.038)*56.,2.)-pow(abs(rest.y-1.461)*62.,2.));
    float nose=front*exp(-pow(abs(x-.012)*140.,2.)-pow(abs(rest.y-1.454)*130.,2.));
    float lip=front*corner*exp(-pow(abs(rest.y-mouth)*107.,2.));
    vec3 delta=vec3(sign(rest.x)*(.0016*nose*(expression.x+.38*expression.w)
                              +.0011*cheek*expression.z-.0012*lip*expression.y),
                    -gap*jaw+.0011*cheek*expression.z+.00085*lip*(1.-lower)*expression.y,
                    .22*gap*jaw+.0013*cheek*expression.z-.001*lip*expression.y);
    // Close the existing lid rims over the cornea, preserving the canthi.
    float eye_x=x-.031724;
    float eye_y=rest.y-1.49945;
    float lid=(1.-smoothstep(.006,.015,abs(eye_x)))*(1.-smoothstep(.004,.012,abs(eye_y)));
    lid*=smoothstep(.373,.379,-rest.z)*secondary.x;
    float upper=smoothstep(-.0014,.0014,eye_y);
    delta.y+=lid*mix(.00185,-.00555,upper);
    delta.z-=lid*.0016;
    float throat=exp(-pow(x*50.,2.)-pow((rest.y-1.364-.014*secondary.y)*73.,2.));
    throat*=smoothstep(.25,.306,-rest.z)*(1.-smoothstep(.345,.38,-rest.z));
    delta+=vec3(0.,.004,-.0034)*throat*secondary.y;
    delta.y+=.0012*cheek*secondary.w;
    VERTEX+=mat3(skull)*delta;
}

float hash(vec2 p){return fract(sin(dot(p,vec2(23.37,63.95)))*2534.21);}
void fragment(){
    vec3 skin=texture(portrait,UV).rgb*base_tone.rgb;
    vec3 grain=skin_sample(rest);
    float cheek=exp(-dot(pow(abs(vec2((abs(rest.x)-.048)/.034,(rest.y-1.467)/.026)),vec2(2.)),vec2(1.)));
    float front=smoothstep(.306,.365,-rest.z);
    float nose=front*(1.-smoothstep(.007,.023,abs(rest.x)))*(1.-smoothstep(.01,.033,abs(rest.y-1.48)));
    float flush=front*cheek*(.36+.56*moisture.x)+.26*nose;
    skin=complexion(skin*vec3(.96,.91,.89),grain,flush);
    float beard=smoothstep(.323,.384,-rest.z)*(1.-smoothstep(1.438,1.472,rest.y-.38*abs(rest.x)));
    float lip=(1.-smoothstep(.017,.029,abs(rest.x)))*(1.-smoothstep(.005,.013,abs(rest.y-1.4317)));
    float fleck=hash(floor(vec2(rest.x+.61*rest.z,rest.y)*820.));
    float beard_detail=1.-smoothstep(.00045,.0015,length(fwidth(rest)));
    float stubble=beard*(1.-lip)*(.17+.37*beard_detail*(smoothstep(.65,.94,fleck)-.2));
    skin=mix(skin,vec3(.039,.025,.02),stubble);
    skin*=mix(vec3(1.),vec3(1.05,.82,.84),lip);
    float hollow=1.-smoothstep(.381,.399,-rest.z);
    float oral=(1.-smoothstep(.017,.026,abs(rest.x)))*(1.-smoothstep(.007,.019,abs(rest.y-1.4317)));
    skin=mix(skin,vec3(.034,.006,.007),oral*hollow);
    float fold=abs(abs(rest.x)-.017-.42*(1.456-rest.y));
    skin*=1.-.19*expression.z*front*exp(-fold*480.)*exp(-abs(rest.y-1.445)*91.);
    float damp=max(moisture.x,.66*moisture.y);
    vec2 grid=UV*vec2(156.,111.);
    float detail=1.-smoothstep(.17,.95,length(fwidth(grid)));
    float id=hash(floor(grid));
    vec2 cell=fract(grid)-.5+vec2(id-.5,hash(floor(grid)+7.)-.5)*.49;
    cell.y*=.71;
    float bead=(1.-smoothstep(.065,.17,length(cell)))*step(.89-.21*damp,id)*detail*damp;
    float pores=grain.b-.5;
    NORMAL=relief_normal(VERTEX,NORMAL,pores*.000135+bead*.00011);
    ALBEDO=skin*vec3(1.+.085*moisture.x,.995-.046*moisture.x,.985-.034*moisture.x)*(1.+detail*pores*.067);
    float rim=1.-abs(dot(NORMAL,VIEW));
    EMISSION=skin*vec3(.11,.046,.023)*(.52+rim);
    ROUGHNESS=clamp(.59-.095*nose-.114*damp+.28*pores-.26*bead,.23,.76);
    SPECULAR=.31+.085*damp;
    CLEARCOAT=.02+.48*bead+.053*damp;
    CLEARCOAT_ROUGHNESS=.14;
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
    SSS_STRENGTH=.16;
#endif
}
