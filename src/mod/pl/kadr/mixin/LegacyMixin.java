package pl.kadr.mixin;

import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.Shadow;
import org.spongepowered.asm.mixin.Unique;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;
import net.minecraft.class_332;
import net.minecraft.class_2960;
import pl.kadr.Playback;

// The 256px convenience overload and the explicit texture-size overload
// both reach this method. Preserve the caller's depth and final quad size.
@Mixin(value=class_332.class,remap=false)
public abstract class LegacyMixin {
    @Unique private Playback.Session kadr$session;
    @Shadow(remap=false) abstract void method_25295(class_2960 texture,int x,int right,int y,int bottom,int z,
                                                    float u0,float u1,float v0,float v1);

    @Inject(method="method_25297(Lnet/minecraft/class_2960;IIIIIIIFFII)V",
        at=@At("HEAD"),cancellable=true,remap=false)
    private void kadr$background(class_2960 original,int x,int right,int y,int bottom,int z,
                                 int w,int h,float u,float v,int tw,int th,CallbackInfo ci) {
        if(kadr$session==null)kadr$session=new Playback.Session();
        var tile=kadr$session.select(null,original,x,y,u,v,w,h,tw,th);
        if(tile==null)return;
        float width=tile.width(),height=tile.height();
        method_25295(tile.texture(),x,right,y,bottom,z,tile.u()/width,(tile.u()+w)/width,
                     tile.v()/height,(tile.v()+h)/height);
        if(tile.keep()) {
            method_25295(original,x+94,x+174,y+3,y+59,z,94f/tw,174f/tw,3f/th,59f/th);
        }
        ci.cancel();
    }
}
