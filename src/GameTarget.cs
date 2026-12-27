using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Kadr {
    internal sealed class GameTarget {
        public readonly string Game;
        public readonly int Format;
        readonly HashSet<string> layers;
        public static readonly GameTarget[] All=Read();
        public static GameTarget Default=>Find("1.21.10");
        public string ModName=>"Custom-GUI-Creator-1.3.0-Fabric-"+Game+".jar";
        public string Resource=>"fabric-"+Game+".jar";
        public override string ToString()=>"Java "+Game;
        GameTarget(string[] fields) {
            Game=fields[0];Format=int.Parse(fields[1]);
            layers=new HashSet<string>(fields.Length>4?fields[4].Split(','):Array.Empty<string>());
        }
        static GameTarget[] Read() {
            using(var f=new StreamReader(Pack.Resource("versions.txt"))) {
                var result=new List<GameTarget>();
                string row;
                while((row=f.ReadLine())!=null) if(row.Length>0) result.Add(new GameTarget(row.Split('|')));
                return result.ToArray();
            }
        }
        public static GameTarget Find(string game)=>All.SingleOrDefault(x=>x.Game==game)
            ?? throw new InvalidDataException("This project targets an unsupported Minecraft version.");
        public bool Supports(GuiLayout layout)=>Game!="1.20.1" || layout.Id!="crafter";
        public bool Routed(Settings s)=>s.Routed || layers.Contains(s.Gui.Id);
        public string Metadata(string title) {
            string format=Format>=69?"\"min_format\":["+Format+",0],\"max_format\":["+Format+",0]":"\"pack_format\":"+Format;
            return "{\"pack\":{\"description\":\"Custom GUI Creator 1.3 • "+Game+" • "+title+"\","+format+"}}";
        }
    }
}
