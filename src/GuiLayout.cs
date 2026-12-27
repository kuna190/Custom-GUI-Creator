using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;

namespace Kadr {
    // Shared with the Fabric client. Coordinates are Minecraft GUI units.
    internal sealed class GuiLayout {
        public readonly string Id,Title,Group,Texture;
        public readonly int Width,Height,CanvasW,CanvasH,U,V,ChestRows;
        public readonly List<Rectangle> Slots=new List<Rectangle>();
        public readonly List<Rectangle> Panes=new List<Rectangle>();
        public readonly List<Rectangle> Labels=new List<Rectangle>();
        public static readonly GuiLayout[] All=Read();
        public static GuiLayout Inventory=>All[0];
        static GuiLayout[] Read() {
            using(var f=new StreamReader(Pack.Resource("gui.txt"))) {
                var result=new List<GuiLayout>();string line;
                while((line=f.ReadLine())!=null) if(line.Length!=0) result.Add(new GuiLayout(line.Split('|')));
                return result.ToArray();
            }
        }
        public string Hint {
            get {
                if(ChestRows==3) return "Chests, barrels and other 9 × 3 menus share this layout.";
                if(ChestRows!=0) return "Applies to all containers that use the 9 × "+ChestRows+" layout.";
                if(Id=="dispenser") return "Dispensers and droppers share this 3 × 3 layout.";
                if(Id=="inventory") return "Keep the original 2 × 2 area or edit the crafting table separately.";
                if(Id=="advancements") return "Only the frame changes. Minecraft draws the advancement tree.";
                if(Id=="crafting_table") return "The 3 × 3 crafting table has its own background.";
                return "Drag to reposition   •   Scroll to zoom   •   Double-click to center";
            }
        }
        GuiLayout(string[] p) {
            Id=p[0];Title=p[1];Group=p[2]; Texture="assets/minecraft/textures/gui/"+p[3]+".png";
            Width=int.Parse(p[4]);Height=int.Parse(p[5]);
            CanvasW=p.Length>6?int.Parse(p[6]):256;CanvasH=p.Length>7?int.Parse(p[7]):256;
            U=p.Length>8?int.Parse(p[8]):0; V=p.Length>9?int.Parse(p[9]):0;
            ChestRows=Id.StartsWith("chest_")?int.Parse(Id.Substring(6)):0;
            if(Id=="inventory")return;
            void Slot(int x,int y,int size=18) { Slots.Add(new Rectangle(x-1,y-1,size,size)); }
            void Grid(int x,int y,int w,int h) { for(int a=0;a<w;a++) for(int b=0;b<h;b++) Slot(x+a*18,y+b*18); }
            void Bag(int x,int y) {Grid(x,y,9,3);Grid(x,y+58,9,1);}
            void Surface(int x,int y,int w,int h) {Panes.Add(new Rectangle(x,y,w,h));}
            void Label(int x,int y,int w,int h=11) {Labels.Add(new Rectangle(x,y,w,h));}
            if(ChestRows>0 || Id=="shulker_box") {
                int rows=ChestRows>0?ChestRows:3;
                Grid(8,18,9,rows);Bag(8,(ChestRows>0?31:30)+18*rows);
                Label(6,5,164);Label(6,17+18*rows,73);return;
            }
            switch(Id){
                case "hopper": Grid(44,20,5,1);Bag(8,51);Label(6,5,100);Label(6,38,73);return;
                case "beacon": Bag(36,137);Slot(136,110);Surface(7,8,140,96);Surface(151,8,72,96);return;
                case "villager": Bag(108,84); Slot(136,37);Slot(162,37);Slot(220,37);
                    Surface(4,17,95,144);Label(6,5,92);Label(106,5,163);Label(106,71,73);return;
                case "creative_items":case "creative_search":
                    Grid(9,18,9,5);Grid(9,112,9,1);Surface(174,17,14,90);Label(6,4,162);return;
                case "creative_inventory":
                    Bag(9,54);Grid(54,6,1,1);Slot(54,33);Slot(108,6);Slot(108,33);Slot(35,20);Slot(173,112);Surface(72,5,34,46);return;
                case "recipe_book":Label(9,11,101,16);return;
                case "book":Label(25,11,142,163);return;
                case "advancements":Label(6,4,110);return;
                case "demo_background":Label(5,5,238,156);return;
                case "gamemode_switcher":Surface(6,5,113,65);return;
            }
            Bag(8,84); Label(6,71,73);
            switch(Id) {
                case "crafting_table": Grid(30,17,3,3);Slot(120,31,26);Label(27,4,114);Surface(88,35,22,10);break;
                case "crafter":Grid(26,17,3,3);Slot(134,35);Label(6,4,136);Surface(94,35,23,11);break;
                case "dispenser":Grid(62,17,3,3);Label(8,4,160);break;
                case "furnace":case "smoker":case "blast_furnace":
                    Slot(56,17);Slot(56,53);Slot(112,31,26);Surface(56,36,14,14);Surface(79,35,24,16);Label(8,4,160);break;
                case "brewing_stand":
                    Slot(17,17);Slot(79,17);Slot(56,51);Slot(79,58);Slot(102,51);
                    Surface(57,9,9,29);Surface(96,15,10,29);Label(9,3,158);break;
                case "anvil":Slot(27,47);Slot(76,47);Slot(134,47);Label(57,4,109);Surface(59,20,110,16);break;
                case "smithing":Grid(8,48,3,1);Slot(98,48);Label(43,5,125);Surface(126,17,40,52);break;
                case "enchanting_table":Slot(15,47);Slot(35,47);Label(6,4,100);Surface(59,13,109,57);break;
                case "grindstone":Slot(49,19);Slot(49,40);Slot(129,34);Label(6,4,158);break;
                case "stonecutter":Slot(20,33);Slot(143,33);Surface(51,14,81,56);Label(6,3,100);break;
                case "cartography_table":Slot(15,15);Slot(15,52);Slot(145,39);Surface(66,13,67,56);Label(6,3,164);break;
                case "loom":Slot(13,26);Slot(33,26);Slot(23,45);Slot(143,57);Surface(59,13,81,57);Label(6,3,108);break;
                case "horse":Surface(25,17,53,54); Label(6,4,162);break;
            }
        }
    }
}
