extends SceneTree

# Periodic data texture. One tile spans 128 mm. R stores pigment and freckles,
# G local blood colour, B surface relief. All channels are linear.
const N=1024
var rng=RandomNumberGenerator.new()

func field(period:int)->PackedFloat32Array:
    var lattice=PackedFloat32Array()
    lattice.resize(period*period)
    for k in lattice.size():
        lattice[k]=rng.randf_range(-1.,1.)
    var data=PackedFloat32Array()
    data.resize(N*N)
    for y in N:
        var v=float(y*period)/N
        var a=int(v)*period
        var b=(int(v+1)%period)*period
        var fy=smoothstep(0.,1.,v-floor(v))
        for x in N:
            var u=float(x*period)/N
            var l=int(u)
            var r=(l+1)%period
            var fx=smoothstep(0.,1.,u-floor(u))
            data[y*N+x]=lerpf(lerpf(lattice[a+l],lattice[a+r],fx),lerpf(lattice[b+l],lattice[b+r],fx),fy)
    return data

func _initialize():
    rng.seed=24517
    var broad=field(6)
    var mid=field(19)
    var grain=field(64)
    var fibre=field(250)
    var data=PackedFloat32Array()
    data.resize(N*N)
    var spot=PackedFloat32Array()
    spot.resize(N*N)
    for k in 43000:
        var x=rng.randi_range(0,N-1)
        var y=rng.randi_range(0,N-1)
        var mark=k<360
        var radius=rng.randf_range(1.7,7.) if mark else rng.randf_range(.65,2.1)
        var span=ceili(radius*1.4)
        var strength=rng.randf_range(.26,.86)
        for j in range(-span,span+1):
            for i in range(-span,span+1):
                var d=(i*i+j*j*.75)/(radius*radius)
                var n=((y+j+N)%N)*N+(x+i+N)%N
                if mark:
                    spot[n]+=strength*(1.-smoothstep(.01,1.4,d))
                else:
                    data[n]+=strength*(.21*exp(-5.*abs(d-.8))-exp(-3.*d))
    var image=Image.create_empty(N,N,false,Image.FORMAT_RGB8)
    for k in data.size():
        var pigment=.54+.15*broad[k]+.12*mid[k]+.10*grain[k]-.64*spot[k]
        var blood=.5+.24*mid[k]+.13*broad[k]+.11*grain[k]+.05*fibre[k]
        var relief=.52+.085*grain[k]+.14*fibre[k]+.58*data[k]+rng.randf_range(-.044,.044)
        image.set_pixel(k%N,k/N,Color(pigment,blood,relief).clamp())
    quit(image.save_png("res://rider/dermis.png"))
