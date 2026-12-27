import pl.kadr.Timeline;
import java.io.*;

public class TimelineTest {
    public static void main(String[] args) throws Exception {
        for (String file : args) {
            try (var in=new DataInputStream(new FileInputStream(file))) {
                Timeline t=Timeline.read(in);
                if (t.frame(0)!=0 || t.frame(t.durationMs())!=0 || t.frame(t.durationMs()-1L)!=t.count()-1) throw new AssertionError(t);
                for (int i=0; i<t.count(); i++) {
                    int page=i/t.capacity();
                    int y=(i%t.capacity())/t.columns();
                    if (page>=t.pages() || y>=t.pageRows(page)) throw new AssertionError(t);
                }
                System.out.println(file+" "+t);
            }
        }
    }
}
