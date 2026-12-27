import net.minecraft.*;
import java.util.*;
import java.nio.file.*;
import java.io.*;
import java.lang.reflect.*;

public class ResourceTest {
    static final class_3264 ASSETS = Arrays.stream(class_3264.values()).filter(x->x.method_14413().equals("assets")).findFirst().orElseThrow();
    static final class_2960 INVENTORY = class_2960.method_60655("minecraft","textures/gui/container/inventory.png");
    static class_3262 load(String filename) {
        var info = new class_9224(filename,class_2561.method_43470(filename),class_5352.field_25347,Optional.empty());
        var factory = new class_3258.class_8615(Path.of(filename));
        var settings = new class_9225(false,class_3288.class_3289.values()[0],false);
        var profile = class_3288.method_45275(info,factory,ASSETS,settings);
        if(profile==null || !profile.method_14460().method_14437()) throw new AssertionError("Incompatible resource pack: "+filename);
        return profile.method_14458();
    }
    static void validate(boolean expected,String... files) throws Exception {
        try(var resources = new class_6861(ASSETS,Arrays.stream(files).map(ResourceTest::load).toList())){
            var owner = resources.method_14486(INVENTORY).orElseThrow().method_45304();
            Method read=Class.forName("pl.kadr.Playback").getDeclaredMethod("read",class_3300.class,Object.class);
            read.setAccessible(true);
            var outcome=read.invoke(null,resources,owner);
            if((outcome!=null)!=expected) throw new AssertionError("Animation mismatch "+Arrays.toString(files));
            System.out.println("OK "+Arrays.toString(files)+" "+outcome);
        }
    }
    static void checkWindows(String mode,String... files) throws Exception {
        try(var resources = new class_6861(ASSETS,Arrays.stream(files).map(ResourceTest::load).toList())){
            var lines=Files.readAllLines(Path.of("../src/gui.txt"));
            var session=new pl.kadr.Playback.Session();
            int seen=0;
            for(String line:lines) {
                if(line.isBlank())continue;
                String[] parts=line.split("\\|");
                String key=parts[0];
                int w=Integer.parseInt(parts[4]),h=Integer.parseInt(parts[5]);
                int tw=parts.length>6?Integer.parseInt(parts[6]):256,th=parts.length>7?Integer.parseInt(parts[7]):256;
                int u=parts.length>8?Integer.parseInt(parts[8]):0,v=parts.length>9?Integer.parseInt(parts[9]):0;
                var id=class_2960.method_60655("minecraft","textures/gui/"+parts[3]+".png");
                boolean chest=key.startsWith("chest_");
                boolean expected=switch(mode) {
                    case "every" -> true;
                    case "only" -> key.equals("chest_3");
                    case "multi" -> key.equals("chest_3") || key.equals("chest_6");
                    case "keep" -> key.equals("inventory");
                    default -> false;
                };
                var tile=session.select(resources,id,33,49,u,v,w,chest?h-96:h,tw,th);
                if((tile!=null)!=expected)throw new AssertionError(mode+" "+key+" "+tile+" "+Arrays.toString(files));
                if(tile!=null){
                    ++seen;
                    if(tile.keep()!=mode.equals("keep") || tile.width()%w!=0 || tile.height()%h!=0)
                        throw new AssertionError("Wrong size "+tile);
                    if(!resources.method_14486(tile.texture()).isPresent())throw new AssertionError("Wrong texture "+tile);
                }
                if(chest){
                    var tail=session.select(resources,id,33,49+h-96,0,126,w,96,tw,th);
                    if((tail!=null)!=expected || (tail!=null && (!tail.texture().equals(tile.texture()) || tail.v()!=tile.v()+h-96 || tile.u()!=tail.u())))
                        throw new AssertionError(mode+" wrong bottom "+key+" "+tail);
                    if(session.select(resources,id,33,49+h-96,0,126,w,96,tw,th)!=null)throw new AssertionError("Stale tail");
                }
            }
            System.out.println("OK windows "+mode+" "+seen+"/"+lines.size()+" "+Arrays.toString(files));
        }
    }
    public static void main(String[] args) throws Exception {
        class_155.method_36208();
        class_2966.method_12851();
        validate(false,"foto.zip");validate(true,"gif.zip");validate(true,"film.zip");validate(true,"Custom-GUI-Night.zip");
        validate(false,"gif.zip","foto.zip");validate(true,"foto.zip","film.zip");
        checkWindows("only","only-27.zip");
        checkWindows("only","Custom-GUI-Chest-27.zip");
        checkWindows("every","every.zip");
        checkWindows("multi","multi.zip");
        checkWindows("keep","keep.zip");
        checkWindows("keep","foto.zip","keep.zip");
        checkWindows("none","keep.zip","foto.zip");
    }
}
