using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

class Program {
    public static bool Test;
    [STAThread] static int Main(string[] args) {
        Test=args.Length>0 && args[0]=="--test";
        bool demo=args.Length>0 && args[0]=="--demo";
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(Test){Verify();return 0;}
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SteakOrderDesk");
            if(!demo)Directory.CreateDirectory(folder);
            using(var db=new Store(demo?":memory:":Path.Combine(folder,"desk.db"))){
                if(demo)db.Samples(DateTime.Today);
                using(var ui=new MainForm(db,DateTime.Today,demo))Application.Run(ui);
            }
        }catch(Exception e){
            if(Test){Console.Error.WriteLine(e);return 1;}
            MessageBox.Show(e.Message,"오류");return 1;
        }
        return 0;
    }
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static T Find<T>(Control root,string caption=null) where T:Control {
        foreach(Control view in root.Controls){
            if(view is T && (caption==null || view.Text==caption))return (T)view;
            T inside=Find<T>(view,caption);
            if(inside!=null)return inside;
        }
        return null;
    }
    static void Click(Form ui,string title){
        var button=Find<Button>(ui,title);
        if(button==null)throw new Exception("Button missing: "+title);
        button.PerformClick();
        Application.DoEvents();
    }
    static void VerifyEntry(MainForm ui,Store db,DateTime day){
        Click(ui,"메뉴 관리");
        Find<TextBox>(ui).Text="테스트 메뉴";
        Find<NumericUpDown>(ui).Value=15000;
        Click(ui,"새 메뉴 등록");
        Click(ui,"주문 내역");
        var menu=Find<ComboBox>(ui);
        menu.SelectedItem="테스트 메뉴";
        Find<NumericUpDown>(ui).Value=2;
        Click(ui,"주문 등록");
        Check(db.Report(day.AddDays(-6),day,false)[0][1]=="690000","add menu and order via UI");
        var grid=Find<DataGridView>(ui);
        grid.Rows[0].Selected=true;
        Find<NumericUpDown>(ui).Value=3;
        Click(ui,"주문 수정");
        Click(ui,"매출 분석");
        Click(ui,"조회");
        Check(Find<Label>(ui,"705,000원")!=null,"order revision reflected in sales UI");
    }
    static void Verify(){
        var day=new DateTime(2026,5,21);
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try{
            using(var db=new Store(path)){
                db.Menu(0,"Chef's 안심",37000);
                Check(db.Query("SELECT name FROM menu")[0][0]=="Chef's 안심","parameterized text");
                bool denied=false;
                try{db.Menu(0,"Chef's 안심",2000);}catch(InvalidOperationException){denied=true;}
                Check(denied,"duplicate menu rejected");
                db.Order(1,2,"미디엄",day);
                db.Menu(1,"안심",49000);
                db.Order(1,1,"레어",day.AddDays(1));
                Check(db.Report(day,day,false)[0][1]=="74000","previous price retained");
                db.Revise(1,3,"웰던");
                var totals=db.Report(day,day.AddDays(1),false)[0];
                Check(totals[0]=="2" && totals[1]=="160000" && totals[2]=="80000","date range, quantity and average");
                Check(db.Report(day,day.AddDays(1),true).Count==2,"menu history");
                db.Query("DELETE FROM menu WHERE id=?",1);
            }
            using(var db=new Store(path)){
                Check(db.Report(day,day,false)[0][0]=="1","persistent history after menu deletion");
                db.Query("DELETE FROM orders WHERE id=?",1);
                Check(db.Report(day,day,false)[0][1]=="0","empty period");
                bool denied=false;
                try{db.Order(1,1,"레어",day);}catch(InvalidOperationException){denied=true;}
                Check(denied,"missing menu rejected");
            }
        }finally{if(File.Exists(path))File.Delete(path);}
        using(var db=new Store(":memory:")){
            db.Samples(day);
            using(var ui=new MainForm(db,day,true)){
                ui.ShowInTaskbar=false;
                ui.StartPosition=FormStartPosition.Manual;
                ui.Location=new Point(-30000,-30000);
                ui.Opacity=0;
                ui.Show();
                Directory.CreateDirectory("docs");
                for(int i=0;i<3;i++){
                    ui.ShowTab(i);
                    Application.DoEvents();
                    using(var bmp=new Bitmap(ui.ClientSize.Width,ui.ClientSize.Height)){
                        using(Graphics g=Graphics.FromImage(bmp)){
                            g.Clear(ui.BackColor);
                            foreach(Control view in ui.Controls){
                                using(var surface=new Bitmap(view.Width,view.Height)){
                                    view.DrawToBitmap(surface,view.ClientRectangle);
                                    g.DrawImageUnscaled(surface,view.Location);
                                }
                            }
                        }
                        bmp.Save("docs/"+new[]{"menu","orders","sales"}[i]+".png");
                    }
                    Check(ui.Controls.Count==2,"render tab "+i);
                }
                VerifyEntry(ui,db,day);
                ui.Close();
            }
        }
    }
}
