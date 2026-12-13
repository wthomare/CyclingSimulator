shader_type spatial;
render_mode unshaded;
uniform vec3 flux=vec3(.03,1.3,2.);
uniform float energy;
varying vec2 spoke;
void vertex() {spoke=VERTEX.xz;}
void fragment(){
    float phase=atan(spoke.y,spoke.x)*.15915494;
    float band=fract(phase*3.+.16);
    float edge=abs(length(spoke)-.301);
    float core=1.-smoothstep(.001,.006,edge);
    float comet=smoothstep(.33,.96,band)*(1.-smoothstep(.96,.995,band));
    float mark=smoothstep(.95,.995,fract(phase*24.));
    ALBEDO=flux*(.23+core*.48+comet*.74+mark*.33)*(1.+energy*.55)+vec3(.52)*core*comet;
}
