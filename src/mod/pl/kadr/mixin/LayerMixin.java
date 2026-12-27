package pl.kadr.mixin;

import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.Unique;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;
import java.util.function.Function;
import net.minecraft.class_332;
import net.minecraft.class_2960;
import net.minecraft.class_1921;
import pl.kadr.Playback;

@Mixin(value=class_332.class,remap=false)
public abstract class LayerMixin {
    @Unique private Playback.Session kadr$session;

    @Inject(method="method_25290(Ljava/util/function/Function;Lnet/minecraft/class_2960;IIFFIIII)V",
        at=@At("HEAD"),cancellable=true,remap=false)
    private void kadr$background(Function<class_2960,class_1921> layer,class_2960 original,int x,int y,float u,float v,
                                 int w,int h,int tw,int th,CallbackInfo ci) {
        if(kadr$session==null)kadr$session=new Playback.Session();
        var tile=kadr$session.select(null,original,x,y,u,v,w,h,tw,th);
        if(tile==null)return;
        var gui=(class_332)(Object)this;
        gui.method_25302(layer,tile.texture(),x,y,tile.u(),tile.v(),w,h,w,h,tile.width(),tile.height());
        if(tile.keep())gui.method_25302(layer,original,x+94,y+3,94,3,80,56,80,56,tw,th);
        ci.cancel();
    }
}
