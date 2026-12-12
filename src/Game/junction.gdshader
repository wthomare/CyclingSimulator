shader_type spatial;
uniform vec2 towards = vec2(0.);
varying vec2 deck;
void vertex() { deck=(mat3(MODEL_MATRIX)*VERTEX).xz; }
void fragment() {
    float r=length(deck);
    float aa=clamp(fwidth(r),.025,.2);
    float bands=abs(fract(r/4.)-.5)*4.;
    float rings=1.-smoothstep(.02,.02+aa,bands);
    float ticks=abs(fract(atan(deck.y,deck.x)*15.27887)-.5);
    float rim=(1.-smoothstep(.06,.13,ticks))*smoothstep(14.,15.,r);
    float u=dot(deck,towards);
    float v=abs(dot(deck,vec2(-towards.y,towards.x)));
    float shaft=1.-smoothstep(.035,.035+aa,abs(v-2.85));
    float arrow=1.-smoothstep(.25,.25+aa,abs(fract((u+.72*v)/3.6)-.5)*3.6);
    float track=smoothstep(.6,2.5,u)*(1.-smoothstep(17.,19.,u));
    float cue=track*(shaft+arrow*(1.-smoothstep(1.45,1.58,v)));
    ALBEDO=vec3(.078,.08,.113)+vec3(.035,.078,.115)*(rings+rim);
    EMISSION=vec3(.21,.57,.62)*(rim*.46+rings*.10)+vec3(.66,.93,.12)*cue;
    ROUGHNESS=.84;
}
