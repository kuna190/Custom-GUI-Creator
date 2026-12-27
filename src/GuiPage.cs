using System;
using System.IO;
using System.Threading;
namespace Kadr {
    // A project holds references and edit decisions, never all decoded movies at once.
    internal sealed class GuiPage {
        public Settings Options;
        public string Media="";
        public int Offset;
        public double Position;
        public bool Enabled,Avatar=true,Playing=true;
        public GuiLayout Layout=>Options.Gui;
        public GuiPage(GuiLayout layout) {Options=new Settings{Gui=layout};}
        public GuiPage Snapshot() {
            var result=(GuiPage)MemberwiseClone();
            result.Options=Options.Copy();
            return result;
        }
        public Clip Open(Action<int> progress,CancellationToken cancel) {
            cancel.ThrowIfCancellationRequested();
            Clip clip=string.IsNullOrEmpty(Media)?Demo.Create():Clip.Open(Media,Offset,progress,cancel);
            if(Options.Start>=clip.Length || Options.End>clip.Length || Offset!=clip.Offset) {
                clip.Dispose();throw new InvalidDataException("The duration of the source file has changed. Import it again.");
            }
            return clip;
        }
        public Settings ForExport(Clip clip) {
            var saved=Options.Copy();
            if(saved.Still) {
                var live=Options.Copy();live.Still=false;
                var plan=new Plan(clip,live);
                saved.Start=plan.FrameTime(plan.FrameAt(Position));
            }
            return saved;
        }
    }
}
