package pl.kadr;

import java.io.*;
import java.util.*;
import java.nio.charset.StandardCharsets;
import net.minecraft.class_2960;
import net.minecraft.class_310;
import net.minecraft.class_3300;
import net.minecraft.class_3298;

/** Resolve only the requested window. All atlas pages must belong to its own pack. */
public final class Playback {
    private static class_2960 id(String namespace,String path) {return Objects.requireNonNull(class_2960.method_43902(namespace,path));}
    private static final class_2960 CHEST=id("minecraft","textures/gui/container/generic_54.png");
    private static final Map<class_2960,Slot> regular=new HashMap<>();
    private static final Slot[] boxes=new Slot[7];
    // Older sheets also store progress bars, buttons and other game sprites.
    // Draw just the panel through the client so those extra regions survive.
    private static final Set<String> layers;

    public record Window(String key,class_2960 texture,int width,int height,int u,int v,int tw,int th) {}
    public record Tile(class_2960 texture,int u,int v,int width,int height,boolean keep) {}
    private record Clip(Timeline timeline, class_2960[] sheets, long start,boolean keep) {}
    static {
        try(var layerFile=Playback.class.getResourceAsStream("/layers.txt");
            var stream=Playback.class.getResourceAsStream("/gui.txt");
            var lines=new BufferedReader(new InputStreamReader(stream,StandardCharsets.UTF_8))) {
            layers=Set.of(new String(layerFile.readAllBytes(),StandardCharsets.UTF_8).trim().split(","));
            for(String line;(line=lines.readLine())!=null;) {
                if(line.isBlank())continue;
                var p=line.split("\\|");
                var tex=id("minecraft","textures/gui/"+p[3]+".png");
                var slot=new Slot(new Window(p[0],tex,Integer.parseInt(p[4]),Integer.parseInt(p[5]),
                    p.length>8?Integer.parseInt(p[8]):0,p.length>9?Integer.parseInt(p[9]):0,
                    p.length>6?Integer.parseInt(p[6]):256,p.length>7?Integer.parseInt(p[7]):256));
                if(tex.equals(CHEST))boxes[Integer.parseInt(p[0].substring(6))]=slot;
                else regular.put(tex,slot);
            }
        } catch(IOException e){throw new ExceptionInInitializerError(e);}
    }

    private static boolean above(class_3300 resources,Object candidate,Object visible){
        if(candidate==visible || visible==null)return true;
        try(var packs=resources.method_29213()){
            boolean found=false;
            for(var it=packs.iterator();it.hasNext();){
                Object pack=it.next();
                if(pack==visible)found=true;
                if(pack==candidate)return found;
            }
        }
        return false;
    }
    private static class_2960 manifest(String key){
        return id("kadr",key.equals("inventory")?"inventory.bin":"gui/"+key+".bin");
    }
    private static Clip load(class_3300 resources,Object owner,String key,boolean routed) throws IOException {
        class_3298 meta=resources.method_14486(manifest(key)).orElse(null);
        if(meta==null || (routed?!above(resources,meta.method_45304(),owner):meta.method_45304()!=owner))return null;
        Timeline timeline;
        try(var data=new DataInputStream(meta.method_14482())) {
            timeline=Timeline.read(data);
        }
        String stem="textures/kadr/"+(key.equals("inventory")?"":key+"/");
        var ids=new class_2960[timeline.pages()];
        for(int i=0;i<ids.length;i++){
            ids[i]=id("kadr",stem+"page_"+i+".png");
            var file=resources.method_14486(ids[i]).orElse(null);
            if(file==null || file.method_45304()!=meta.method_45304())return null;
        }
        return new Clip(timeline,ids,System.nanoTime(),key.equals("inventory_keep"));
    }
    // Kadr 1.0 and 1.1 still use the original inventory manifest.
    private static Clip read(class_3300 resources,Object owner)throws IOException{
        Clip keep=load(resources,owner,"inventory_keep",true);
        return keep!=null?keep:load(resources,owner,"inventory",layers.contains("inventory"));
    }
    private static final class Slot {
        final Window window;
        Object owner,routeOwner,layerOwner;
        class_3300 manager;
        long nextCheck;
        Clip current;
        Slot(Window window){this.window=window;}
        Clip lookup(class_3300 resources,long now) {
            if(manager!=resources || nextCheck==0 || now-nextCheck>=0) {
                nextCheck=now+500_000_000L;
                try {
                    var base=resources.method_14486(window.texture()).orElse(null);
                    Object below=base==null?null:base.method_45304();
                    boolean inventory=window.key().equals("inventory"),chest=window.texture().equals(CHEST);
                    Object route=(inventory||chest)?resources.method_14486(manifest(inventory?"inventory_keep":window.key())).map(p->p.method_45304()).orElse(null):null;
                    boolean layer=layers.contains(window.key());
                    Object panel=layer?resources.method_14486(manifest(window.key())).map(p->p.method_45304()).orElse(null):null;
                    if(manager!=resources || below!=owner || route!=routeOwner || panel!=layerOwner) {
                        manager=resources;owner=below;routeOwner=route;layerOwner=panel;
                        current=inventory?read(resources,below):load(resources,below,window.key(),chest||layer);
                    }
                } catch(IOException | RuntimeException badPack) {current=null;manager=null;}
            }
            return current;
        }
    }

    /** The chest screen draws a top slice followed by a fixed 96-unit bottom slice. */
    public static final class Session {
        private Tile tail;
        private int tailX,tailY;
        public Tile select(class_3300 source,class_2960 texture,int x,int y,float u,float v,int width,int height,int tw,int th) {
            Tile bottom=tail;tail=null;
            Slot slot;
            boolean chest=CHEST.equals(texture);
            if(chest) {
                if(width!=176 || tw!=256 || th!=256 || u!=0)return null;
                if(v==126 && height==96 && x==tailX && y==tailY)return bottom;
                int rows=(height-17)/18;
                if(v!=0||rows<1||rows>6||height!=17+rows*18)return null;
                slot=boxes[rows];
            } else {
                slot=regular.get(texture);
                if(slot==null)return null;
                var window=slot.window;
                if(u!=window.u() || v!=window.v() || width!=window.width() || height!=window.height() ||
                   tw!=window.tw() || th!=window.th())return null;
            }
            long now=System.nanoTime();
            var clip=slot.lookup(source==null?class_310.method_1551().method_1478():source,now);
            if(clip==null)return null;
            var t=clip.timeline();
            int frame=t.frame(Math.max(0,now-clip.start())/1_000_000L);
            int page=frame/t.capacity(),local=frame%t.capacity(),h=slot.window.height();
            int left=(local%t.columns())*width,top=(local/t.columns())*h;
            var result=new Tile(clip.sheets()[page],left,top,t.columns()*width,t.pageRows(page)*h,clip.keep());
            if(chest) {
                tail=new Tile(result.texture(),left,top+height,result.width(),result.height(),false);
                tailX=x;tailY=y+height;
            }
            return result;
        }
    }
}
