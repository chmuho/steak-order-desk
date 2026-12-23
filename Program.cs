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
    static void CheckReservations(DateTime day){
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try{
            using(var db=new Store(path)){
                db.Menu(0,"안심",39000);
                bool denied=false;
                try{db.Reserve(0,1,day.AddDays(-1),1,"미디엄",day);}catch(ArgumentException){denied=true;}
                Check(denied,"past date rejected");
                db.Reserve(0,1,day.AddDays(2),2,"미디엄",day);
                db.Reserve(0,1,day.AddDays(2),2,"미디엄",day);
                Check(db.Query("SELECT DISTINCT id FROM reservations").Count==2,"same day, menu and quantity keep separate IDs");
                Check(db.Report(day,day.AddDays(3),false)[0][1]=="0","pending reservations excluded");
                denied=false;
                try{db.Complete(1,day);}catch(InvalidOperationException){denied=true;}
                Check(denied && db.Query("SELECT id FROM reservations").Count==2,"early completion rolled back");
                db.Menu(1,"변경",47000);
                db.Reserve(1,0,day.AddDays(1),3,"레어",day);
                db.Cancel(2);
            }
            using(var db=new Store(path)){
                var rows=db.Query("SELECT day,quantity,doneness FROM reservations");
                Check(rows.Count==1 && rows[0][0]==Store.DateKey(day.AddDays(1)) && rows[0][1]=="3" && rows[0][2]=="레어","revision and cancellation persisted");
                var done=day.AddDays(2);
                db.Complete(1,done);
                Check(db.Report(done,done,false)[0][1]=="117000" && db.Report(day,done.AddDays(-1),false)[0][1]=="0","original unit price on completion day");
                bool denied=false;
                try{db.Complete(1,done);}catch(InvalidOperationException){denied=true;}
                Check(denied && db.Report(done,done,false)[0][0]=="1","duplicate completion prevented");
            }
        }finally{if(File.Exists(path))File.Delete(path);}
    }
    static void Verify(){
        var day=new DateTime(2026,5,21);
        CheckReservations(day);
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
                for(int i=0;i<6;i++){
                    if(i==4)db.SaveSides(12,new[]{2,1,0,2,0});
                    if(i==5){
                        for(int month=1;month<day.Month;month++)db.Order(2,month+1,"미디엄",new DateTime(day.Year,month,1));
                    }
                    ui.ShowTab(i);
                    Application.DoEvents();
                    if(i==3){
                        Find<DataGridView>(ui).Rows[2].Selected=true;
                        Application.DoEvents();
                        Check(Find<Label>(ui,"합계   78,000원")!=null && !Find<Button>(ui,"주문 완료").Enabled,"selected reservation and total");
                    }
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
                        bmp.Save("docs/"+new[]{"menu","orders","sales","reservation","sides","year"}[i]+".png");
                    }
                    Check(ui.Controls.Count==2,"render tab "+i);
                }
                Check(db.Query("SELECT extra FROM bills WHERE id=12")[0][0]=="16500","side total");
                Check(db.Yearly(day.Year)[day.Month-1]==676500,"monthly total");
                Check(db.Yearly(day.Year-1)[11]==0,"year boundary");
                Check(db.Report(day.AddDays(-6),day,false)[0][0]=="12","no side double counting");
                bool rollback=false;
                try{db.SaveSides(12,new[]{0,0,0,100,0});}catch(ArgumentException){rollback=true;}
                Check(rollback && db.Query("SELECT extra FROM bills WHERE id=12")[0][0]=="16500","invalid change rolled back");
                ui.ShowTab(4);Find<NumericUpDown>(ui).Value=3;Click(ui,"사이드메뉴 저장");
                Check(db.Query("SELECT extra FROM bills WHERE id=12")[0][0]=="18500","save side through UI");
                db.SaveSides(12,new int[5]);
                db.Query("DELETE FROM orders WHERE id>12");
                Check(db.Query("SELECT COUNT(*) FROM sides")[0][0]=="0","clear sides");
                ui.ShowTab(0);
                VerifyEntry(ui,db,day);
                Click(ui,"예약 주문");Click(ui,"›");Click(ui,"2");Click(ui,"+");Click(ui,"예약 등록");
                Check(db.Query("SELECT id FROM reservations WHERE day='2026-06-02' AND quantity=2").Count==1,"calendar month and new reservation");
                Find<DataGridView>(ui).Rows[0].Selected=true;
                Click(ui,"+");
                Check(!Find<Button>(ui,"변경 저장 필요").Enabled,"unsaved edit blocks completion");
                Click(ui,"−");
                Click(ui,"주문 완료");
                Check(db.Report(day.AddDays(-6),day,false)[0][1]=="740000","complete due reservation through UI");
                ui.Close();
            }
        }
    }
}
