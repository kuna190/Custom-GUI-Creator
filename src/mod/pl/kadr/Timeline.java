package pl.kadr;

import java.io.*;

public record Timeline(int count, int durationMs, int columns, int rows) {
    public static Timeline read(DataInputStream data) throws IOException {
        if (data.readInt() != 0x4B445231) throw new IOException("Wrong header");
        int count = data.readUnsignedShort();
        int duration = data.readInt();
        int columns = data.readUnsignedByte(), rows = data.readUnsignedByte();
        if (count < 1 || count > 900 || duration < 20 || duration > 120000 ||
            columns < 1 || columns > 23 || rows < 1 || rows > 32 ||
            count > columns * rows * 48) throw new IOException("Invalid animation");
        return new Timeline(count, duration, columns, rows);
    }
    public int capacity() { return columns * rows; }
    public int pages() { return (count + capacity() - 1) / capacity(); }
    public int pageRows(int page) { return Math.min(rows, (count - capacity() * page + columns - 1) / columns); }
    public int frame(long ms) { return (int)((ms % durationMs) * count / durationMs); }
}
