import java.util.Arrays;
import java.nio.file.*;
import net.fabricmc.api.EnvType;
import net.fabricmc.loader.impl.launch.knot.Knot;

public class KnotTest {
    public static void main(String[] args) throws Exception {
        try {
            var knot = new Knot(EnvType.CLIENT);
            var loader = knot.init(new String[]{"--gameDir", Path.of(".").toAbsolutePath().normalize().toString(), "--version",args[0]});
            var screen = Class.forName("net.minecraft.class_332",false,loader);
            var injection = Arrays.stream(screen.getDeclaredMethods()).filter(m -> m.getName().contains("kadr$background")).findFirst().orElseThrow();
            System.out.println("OK "+args[0]+" injected in GUI renderer: " + injection);
            Class.forName("pl.kadr.Playback",true,loader);
            System.out.println("OK loaded playback");
        } catch(Throwable error) {
            error.printStackTrace();
            System.exit(1);
        }
    }
}
