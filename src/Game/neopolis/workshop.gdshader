shader_type spatial;
render_mode unshaded, cull_disabled;
varying float seed;
void vertex(){
    seed=dot(MODEL_MATRIX[3].xz,vec2(.55,.14));
}

float stroke(vec2 p,vec2 a,vec2 b,float radius,float aa){
    vec2 axis=b-a;
    vec2 q=p-a-axis*clamp(dot(p-a,axis)/dot(axis,axis),0.,1.);
    return 1.-smoothstep(radius,radius+aa,length(q));
}

float silhouette(vec2 p,float gait,float speed,float aa){
    p.y-=.036*abs(cos(gait))*speed;
    float head=1.-smoothstep(.124,.124+aa,length((p-vec2(.015,1.66))*vec2(1.04,.83)));
    float body=stroke(p,vec2(0.,.94),vec2(0.,1.4),.15,aa);
    for(int i=0;i<2;i++){
        float side=i==0 ? 1. : -1.;
        float swing=sin(gait)*side*speed;
        float lift=max(0.,cos(gait)*side)*speed;
        vec2 knee=vec2(.12*swing+.11*lift,.52+.07*lift);
        vec2 foot=vec2(.33*swing,.11+.12*lift);
        vec2 elbow=vec2(-.15*swing,1.15);
        body=max(body,stroke(p,vec2(0.,.91),knee,.099,aa));
        body=max(body,stroke(p,knee,foot,.074,aa));
        body=max(body,stroke(p,vec2(0.,1.39),elbow,.067,aa));
        body=max(body,stroke(p,elbow,vec2(.09-.3*swing,.89),.056,aa));
    }
    return max(head,body);
}

void fragment(){
    vec2 p=vec2((UV.x-.5)*7.68,(1.-UV.y)*2.86);
    float aa=clamp(fwidth(p.x)*.54,.008,.18);
    float light=.48+.37*pow(.5+.5*cos(p.x*2.7),2.);
    vec3 room=mix(COLOR.rgb,vec3(.87,.55,.31),.44)*light;
    float walk=TIME*.41+seed;
    float speed=abs(cos(walk));
    float x=2.93*sin(walk);
    float shade=0.;
    if(abs(p.x-x)<.59 && p.y<2.1)
        shade=silhouette(p-vec2(x,.13),x*5.1,speed,aa);
    if(abs(p.x+1.88)<.46 && p.y<2.1)
        shade=max(shade,silhouette(p-vec2(-1.88+.068*cos(walk),.1),walk,.13,aa));
    room=mix(room,vec3(.012,.023,.042),shade*.91);
    float pane=smoothstep(.02,.04,abs(fract(p.x*.66)-.5));
    room*=.24+.76*pane;
    ALBEDO=mix(room,vec3(.032,.068,.12),smoothstep(54.,118.,length(VERTEX)));
}
