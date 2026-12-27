shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://neopolis/district.gdshaderinc"
uniform vec2 climate=vec2(0.,1.);
uniform sampler2D offices : repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 local;
varying vec3 face;
varying vec3 pos;
varying vec3 seed;
void vertex(){
    local=VERTEX;
    face=NORMAL;
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    seed=COLOR.rgb;
}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<waterline && pos.y<waterline) discard;
    float d=length(VERTEX);
    float tag=round(UV.x*8.);
    float x=abs(face.x)>.65 ? local.z : local.x;
    vec2 uv=vec2(x/83.,pos.y/78.)+seed.xy;
    vec3 pane=texture(offices,uv).rgb;
    // Whole wings share a lighting schedule. Spandrels between floors
    // and isolated service floors read even when the blinds are subpixel.
    vec2 cell=uv*vec2(64.,32.);
    vec2 wing=floor(cell/vec2(5.,3.));
    float group=fract(52.9829*fract(dot(wing+seed.xy,vec2(.06711056,.00583715))));
    float occupied=smoothstep(.35,.76,group);
    vec2 footprint=fwidth(cell);
    float detail=1.-smoothstep(.4,1.3,max(footprint.x,footprint.y));
    vec2 bay_uv=fract(cell);
    float floorGap=smoothstep(.01,.12,bay_uv.y)*(1.-smoothstep(.82,.94,bay_uv.y));
    float pilaster=smoothstep(.0,.08,min(bay_uv.x,1.-bay_uv.x));
    // The second layer shifts behind the mullions with the viewing angle.
    vec3 ray=normalize(CAMERA_POSITION_WORLD-pos);
    float along=abs(face.x)>.65 ? ray.z : ray.x;
    vec3 interior=texture(offices,uv+vec2(along,ray.y)*.019+seed.yz).rgb;
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    vec3 ice=mix(vec3(.045,.47,1.),vec3(.29,.92,1.),seed.g);
    vec3 warm=vec3(1.,.34,.105);
    vec3 fog=vec3(.069,.145,.266);
    vec3 shell=vec3(.005,.012,.026)*(.42+.75*seed.r);
    vec3 col=shell;
    // Large-scale cladding survives after individual offices disappear into a pixel.
    float spacing=13.+floor(seed.r*4.)*4.;
    float deck=pos.y/spacing+seed.b;
    float belt=abs(fract(deck)-.5);
    float deckAA=clamp(fwidth(deck),.002,.32);
    float service=1.-smoothstep(.044,.044+deckAA,belt);
    float sill=1.-smoothstep(.006,.006+deckAA,abs(belt-.057));
    float facade=local.x*.83+local.z*.57;
    float mullion=facade/(3.8+seed.g*4.)+seed.r;
    float columnAA=clamp(fwidth(mullion),.004,.33);
    float column=abs(fract(mullion)-.5);
    float beam=1.-smoothstep(.035,.035+columnAA,column);
    float stripe=1.-smoothstep(.006,.006+columnAA,abs(column-.053));
    float louvre=.5+.5*sin(25.*pos.y);
    float distant=smoothstep(64.,245.,d);
    float bay_light=fract(52.9829*fract(dot(floor(vec2(mullion,deck)),vec2(.06711056,.00583715))));
    float radius=length(local.xz);
    float segment=atan(local.z,local.x+.00001)*3.183099;
    float spoke=abs(fract(segment)-.5);
    float spokeWidth=clamp(fwidth(segment),.015,.29);
    if(tag<.5 && abs(face.y)<.5){
        float rib=abs(fract(x*.125)-.5);
        vec3 tint=mix(ice,warm,step(.88,pane.g+seed.b*.22));
        tint=mix(tint,vec3(1.,.80,.53),step(.93,group));
        col+=tint*pane.r*(.32+seed.r*1.8)*(.08+1.6*occupied);
        float vertical=abs(fract(uv.x*64.)-.5);
        float floor_line=abs(fract(uv.y*32.)-.5);
        float mask=1.-smoothstep(.39,.48,max(vertical,floor_line));
        col+=tint*mask*interior.r*.33*occupied;
        col*=mix(.85,.21+.79*floorGap*pilaster,detail);
        // Recessed ceiling lights and oblique reflections from the opposite bank.
        float ceiling=exp(-34.*abs(bay_uv.y-.76))*pilaster*detail;
        col+=tint*ceiling*occupied*.45;
        vec3 refl=reflect(-ray,normalize(mat3(INV_VIEW_MATRIX)*NORMAL));
        float highlight=pow(.5+.5*cos(refl.x*19.+refl.z*8.+seed.y*6.),12.);
        col+=ice*(.014+.14*highlight)*(.12+rim+climate.x*.26)*pane.b;
        col*=.59+.47*mask;
        col+=ice*.22*exp(-49.*abs(floor_line-.44))*pane.r;
        col+=pane.b*vec3(.013,.045,.099)*(.22+rim);
        col*=.55+.45*smoothstep(.01,.048,rib);
        col+=ice*.42*exp(-135.*rib)*seed.b;
        float bronze=smoothstep(.69,.90,seed.b);
        vec3 metal=mix(ice,vec3(.86,.47,.29),bronze);
        // Glass catches a broad cool strip of sky between the dark reflected towers.
        float reflected=sin(refl.x*11.+refl.z*7.+seed.g*14.);
        float breaks=smoothstep(.15,.43,reflected+.086*sin(17.*refl.z));
        float facet=fract(7.7*seed.g+floor(mullion)*.618);
        col+=metal*(.009+.064*breaks)*(.34+facet)*(.45+climate.x+.47*rim);
        // Lit floors are grouped into suites. Blinds are only resolved close to the glass.
        float blind=smoothstep(.6,.81,bay_light)*detail;
        col*=1.-blind*(.21+.19*cos(bay_uv.y*31.416));
        col*=mix(.76,1.31,bay_light);
        col*=1.-beam*(.57-.19*distant);
        col+=metal*stripe*(.065+.09*facet);
        col=mix(col,shell+metal*(.017+.032*detail*louvre),.81*service);
        col+=mix(metal,warm,step(.91,bay_light))*sill*(.062+.33*step(.69,seed.g));
        col+=metal*.28*service*step(.76,bay_light)*pilaster*detail;
    }else if(tag>1.5){
        col=tag>3.5 ? vec3(3.,.03,.01)*(.6+.4*sin(TIME*3.+seed.x*22.)) :
            (tag>2.5 && seed.r>.56 ? warm : ice)*1.95;
    }else{
        float underside=smoothstep(.18,.7,abs(face.y));
        float slat=.5+.5*cos(6.28*(facade*.89+local.y*.31));
        float joints=1.-smoothstep(.04,.04+columnAA,abs(fract(mullion*2.)-.5));
        col+=ice*(.026+.085*rim+.042*slat*detail);
        col*=1.-.62*joints;
        col+=ice*(.081*stripe+.095*sill);
        // Panel seams follow the radii of the observation decks.
        float shaft=1.-smoothstep(.032,.032+spokeWidth,spoke);
        float trim=1.-smoothstep(.011,.011+spokeWidth,abs(spoke-.073));
        float crown=.5+.5*cos(radius*5.2);
        float lamp=smoothstep(.88,.96,crown)*step(.54,fract(floor(segment)*.381+seed.b));
        vec3 lining=ice*(.035+.053*crown+.063*rim)*(1.-.78*shaft);
        lining+=mix(ice,warm,step(.63,seed.r))*(trim*.16+shaft*lamp*.71);
        col=mix(col,lining,underside);
        col+=vec3(.043,.061,.079)*climate.x;
    }
    // The canal mist stays at water level even from high rooftop roads.
    float altitude=pos.y-(regional ? CAMERA_POSITION_WORLD.y : min(CAMERA_POSITION_WORLD.y,4.));
    float low=exp(-abs(altitude+14.)*.054);
    float haze=1.-exp(-(.00094+.00068*climate.y)*d-.057*max(0.,-altitude));
    vec2 grid=vec2(floor(x*.39),floor(pos.y*.33));
    float room=fract(52.9829*fract(dot(grid,vec2(.06711056,.00583715))));
    float pin=float(tag<.5 && abs(face.y)<.5)*step(.73,room)*step(.28,fract(x*.39))*step(.58,fract(pos.y*.33));
    col+=mix(ice,vec3(1.,.79,.61),step(.88,room))*.23*pin*occupied*detail;
    float fin=abs(fract(x*.055+.2*seed.g)-.5);
    float line=smoothstep(.04,.32,seed.r)*exp(-fin*68.);
    col+=ice*line*(.41+1.53*step(.81,seed.r))*(1.-.54*service);
    col+=ice*.064*pow(abs(sin(x*.137+seed.g*4.)),12.)*seed.b;
    fog+=vec3(.091,.165,.22)*low;
    col*=.49+.66*seed.r;
    col+=mix(vec3(.22,.74,1.),vec3(.94,.91,.72),step(.79,group))*pin*detail*step(.74,group)*.58;
    col+=vec3(.07,.11,.17)*climate.x*(.47+rim);
    // Reflected strips of light run down adjacent office bays.
    float bay=abs(fract(x*.039+seed.g)-.5);
    col+=ice*.34*exp(-bay*16.)*smoothstep(.37,.95,seed.b);
    fog*=mix(vec3(.48,.62,.75),vec3(1.4,1.57,1.72),climate.x);
    fog+=vec3(.055,.078,.13)*smoothstep(80.,290.,d);
    fog+=vec3(.072,.13,.22)*low*climate.y;
    // Let the bases disappear into the canal while preserving crisp crowns.
    col*=.82+.18*smoothstep(-5.,31.,altitude);
    vec3 tint=district_tint(pos.x);
    float warmth=smoothstep(1.32,1.84,tint.r);
    col+=warmth*vec3(.68,.16,.035)*dot(col,vec3(.2,.48,.32));
    ALBEDO=mix(col,fog,haze*.94)*tint;
}
