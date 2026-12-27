import net.minecraft.*;

final class PackLoader {
    static class_3288 open(String filename,class_3264 assets) {
        var info = new class_9224(filename,class_2561.method_43470(filename),class_5352.field_25347,java.util.Optional.empty());
        var factory = new class_3258.class_8615(java.nio.file.Path.of(filename));
        var settings = new class_9225(false,class_3288.class_3289.values()[0],false);
        return class_3288.method_45275(info,factory,assets,settings);
    }
}
