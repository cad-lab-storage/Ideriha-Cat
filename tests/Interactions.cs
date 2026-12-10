using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
class Check {
    static Form cat;
    static Type type;
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(string field) { return type.GetField(field,flags).GetValue(cat); }
    static void Call(string method, params object[] args) {type.GetMethod(method,flags).Invoke(cat,args);}
    static void CheckState(string name) {
        if ((string)Get("current")!=name) throw new Exception("Expected "+name+", observed "+Get("current"));
        Console.WriteLine(name);
    }
    static void Wait(int ms) {
        var watch=Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds<ms) {
            Application.DoEvents();
            System.Threading.Thread.Sleep(4);
        }
    }
    static void Click() {
        Call("BeginPress", new Point(100,100));
        Call("Release",true);
    }
    [STAThread] static void Main() {
        type=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IderihaCat.exe")).GetType("IderihaCat");
        using (cat=(Form)Activator.CreateInstance(type)) {
            var timeout=(Timer)Get("inactivity");
            if (timeout.Interval!=30000 || !timeout.Enabled) throw new Exception("Idle timer");
            CheckState("idle");
            Click();
            Wait(SystemInformation.DoubleClickTime+100);
            CheckState("review");
            Wait(3750);
            CheckState("idle");
            Click();
            Wait(50);
            Click();
            CheckState("chasing");
            Wait(1850);
            CheckState("idle");
            Call("BeginPress",new Point(100,100));
            Call("MovePress",new Point(60,100));
            CheckState("running-left");
            Call("MovePress",new Point(110,100));
            CheckState("running-right");
            Wait(210);
            CheckState("idle");
            Call("Release",true);
            Wait(SystemInformation.DoubleClickTime+40);
            CheckState("idle");
            timeout.Interval=100;
            Wait(160);
            CheckState("waiting");
            timeout.Interval=30000;
            Wait(8000);
            CheckState("waiting");
            if (timeout.Enabled || !((Timer)Get("animation")).Enabled)
                throw new Exception("Waiting should keep animating without restarting the idle timer");
            Click();
            Wait(SystemInformation.DoubleClickTime+100);
            CheckState("review");
            Wait(3750);
            CheckState("idle");
            if (!timeout.Enabled) throw new Exception("Idle not rearmed");
            Call("Play","waiting",false);
            Click();
            Wait(50);
            Click();
            CheckState("chasing");
            Wait(1850);
            CheckState("idle");
            Call("Play","waiting",false);
            Call("BeginPress",new Point(100,100));
            Call("MovePress",new Point(60,100));
            CheckState("running-left");
            Call("Release",true);
            CheckState("idle");
            Call("Play","waiting",false);
            cat.ContextMenuStrip.Items[1].PerformClick();
            CheckState("waving");
            Wait(1900);
            CheckState("idle");
            Click();
            Call("BeginPress",new Point(100,100));
            Call("MovePress",new Point(100,180));
            Call("Release",true);
            Wait(SystemInformation.DoubleClickTime+40);
            CheckState("idle");
            Console.WriteLine("Passed");
        }
    }
}

