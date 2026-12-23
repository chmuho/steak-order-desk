using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Collections.Generic;

sealed partial class MainForm : Form {
    readonly Store db;
    readonly Panel page=new Panel();
    readonly Color Ink=Color.FromArgb(22,43,52), Teal=Color.FromArgb(0,109,98), Muted=Color.FromArgb(77,99,112);
    readonly Button[] nav=new Button[6];
    readonly DateTime today;
    readonly bool sample;
    DateTime since,until;
    int active;
    public MainForm(Store store, DateTime now,bool demo){
        db=store; today=now.Date;since=today.AddDays(-6);until=today;sample=demo;
        Text="스테이크 주문 관리";ClientSize=new Size(1060,680);FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;BackColor=Color.FromArgb(243,247,247);StartPosition=FormStartPosition.CenterScreen;
        Panel head=new Panel{BackColor=Ink};Put(this,head,0,0,1060,80);
        LabelAt(head,"STEAK  /  DESK",28,21,230,32,16,true,Color.White);
        string[] tabs={"메뉴 관리","주문 내역","매출 분석","예약 주문","사이드메뉴","연간 매출"};
        int[] positions={0,3,4,1,2,5};
        for(int i=0;i<tabs.Length;i++){
            int idx=i;nav[i]=Btn(head,tabs[i],209+positions[i]*121,17,118,45,delegate{ShowTab(idx);});
        }
        LabelAt(head,demo?"샘플 매장":"내 매장",950,24,100,30,10,true,Color.White);
        Put(this,page,0,80,1060,600);
        ShowTab(0);
    }
    static Font Face(float size,bool bold){return new Font("맑은 고딕",size,bold?FontStyle.Bold:FontStyle.Regular);}
    static void Put(Control host,Control c,int x,int y,int w,int h){
        host.Controls.Add(c);c.SetBounds(x,y,w,h);
    }
    Label LabelAt(Control host,string value,int x,int y,int w,int h,float size,bool bold,Color color){
        Label l=new Label{Text=value,Font=Face(size,bold),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        Put(host,l,x,y,w,h);return l;
    }
    Button Btn(Control parent,string caption,int x,int y,int w,int h,Action call){
        Button b=new Button{Text=caption,Font=Face(11,true),FlatStyle=FlatStyle.Flat,BackColor=Teal,ForeColor=Color.White,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate{try{call();}catch(Exception e){if(Program.Test)throw;MessageBox.Show(e.Message,"확인");}};
        Put(parent,b,x,y,w,h);return b;
    }
    Panel Box(int x,int y,int w,int h){
        Panel p=new Panel{BackColor=Color.White};
        Put(page,p,x,y,w,h);return p;
    }
    void Field(Control host,string title,int y){LabelAt(host,title,20,y,252,25,10,true,Muted);}
    DataGridView Grid(int x,int y,int w,int h,string[] columns,int[] widths){
        var g=new DataGridView{BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,
            EnableHeadersVisualStyles=false,ColumnHeadersHeight=44,ReadOnly=true,AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
            CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,
            GridColor=Color.FromArgb(233,239,240),Font=Face(10,false),AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
        g.DefaultCellStyle.ForeColor=Ink;g.DefaultCellStyle.Padding=new Padding(5,0,0,0);
        g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,244,238);g.DefaultCellStyle.SelectionForeColor=Teal;
        g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(219,230,232);
        g.ColumnHeadersDefaultCellStyle.ForeColor=Ink;g.ColumnHeadersDefaultCellStyle.Font=Face(10,true);
        g.RowTemplate.Height=43;
        for(int i=0;i<columns.Length;i++){
            g.Columns.Add("c"+i,columns[i]);g.Columns[i].FillWeight=widths[i];g.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;
        }
        Put(page,g,x,y,w,h);return g;
    }
    static string Won(string value){return long.Parse(value).ToString("#,0")+"원";}
    void Remove(string table,int id){
        if(id<1)throw new Exception("목록에서 항목을 선택하세요.");
        if(MessageBox.Show("선택한 항목을 삭제할까요?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        db.Query(table=="menu"?"DELETE FROM menu WHERE id=?":"DELETE FROM orders WHERE id=?",id);
        ShowTab(active);
    }
    public void ShowTab(int idx){
        active=idx;
        page.SuspendLayout();
        try{
            while(page.Controls.Count>0)page.Controls[0].Dispose();
            for(int i=0;i<nav.Length;i++)nav[i].BackColor=idx==i?Teal:Ink;
            LabelAt(page,new[]{"메뉴 관리","주문 내역","매출 분석","예약 주문","사이드메뉴","연간 매출"}[idx],27,17,290,47,21,true,Ink);
            if(idx==0)Menus();else if(idx==1)Orders();else if(idx==2)Sales();else if(idx==3)Reservations();else if(idx==4)Sides();else Yearly();
        }finally{page.ResumeLayout(true);}
    }
    void Menus(){
        var rows=db.Query("SELECT id,name,price FROM menu ORDER BY id");
        LabelAt(page,"등록된 메뉴  "+rows.Count+"종",32,65,420,28,11,false,Muted);
        if(!sample && rows.Count==0 && db.Query("SELECT id FROM orders UNION ALL SELECT id FROM reservations LIMIT 1").Count==0)
            Btn(page,"예시 데이터 추가",826,25,202,44,delegate{db.Samples(DateTime.Today);ShowTab(0);});
        var grid=Grid(32,114,642,441,new[]{"번호","메뉴명","판매 가격"},new[]{16,54,30});
        foreach(var r in rows)grid.Rows.Add(r[0],r[1],Won(r[2]));
        grid.ClearSelection();
        Panel p=Box(695,114,333,441);
        LabelAt(p,"메뉴 등록 및 편집",20,17,280,40,15,true,Ink);
        Field(p,"메뉴명",73);
        var name=new TextBox{Font=Face(12,false),MaxLength=28};Put(p,name,22,104,286,36);
        Field(p,"판매 가격 (원)",151);
        var price=new NumericUpDown{Font=Face(12,false),Minimum=1,Maximum=10000000,Increment=1000,ThousandsSeparator=true,Value=10000};
        Put(p,price,22,184,286,36);
        int id=0;
        grid.SelectionChanged+=delegate{
            if(grid.SelectedRows.Count!=1)return;
            var r=rows[grid.SelectedRows[0].Index];id=int.Parse(r[0]);name.Text=r[1];price.Value=int.Parse(r[2]);
        };
        Btn(p,"새 메뉴 등록",22,246,286,44,delegate{db.Menu(0,name.Text,(int)price.Value);ShowTab(0);});
        Btn(p,"선택 수정",22,301,138,42,delegate{if(id==0)throw new Exception("메뉴를 선택하세요.");db.Menu(id,name.Text,(int)price.Value);ShowTab(0);});
        Btn(p,"선택 삭제",170,301,138,42,delegate{Remove("menu",id);}).BackColor=Muted;
        LabelAt(p,"가격을 바꿔도 이전 주문 금액은 유지됩니다.",20,355,300,57,10,false,Muted);
        if(sample && rows.Count>0)grid.Rows[0].Selected=true;
    }
    ComboBox Options(Panel p,int y){
        var c=new ComboBox{Font=Face(11,false),DropDownStyle=ComboBoxStyle.DropDownList};
        Put(p,c,20,y,246,35);return c;
    }
    void Orders(){
        var menus=db.Query("SELECT id,name,price FROM menu ORDER BY id");
        var rows=db.Query("SELECT id,day,name,quantity,doneness,quantity*price+extra,price,extra FROM bills ORDER BY day DESC,id DESC");
        LabelAt(page,"전체 주문  "+rows.Count+"건    /    최근 주문부터 표시",32,65,560,27,11,false,Muted);
        var grid=Grid(32,114,687,452,new[]{"번호","주문일","메뉴","수량","굽기","금액"},new[]{10,18,26,10,17,19});
        foreach(var r in rows)grid.Rows.Add(r[0],r[1],r[2],r[3],r[4],Won(r[5]));
        grid.ClearSelection();
        var p=Box(739,114,289,452);
        Field(p,"메뉴",14);var menu=Options(p,43);
        foreach(var r in menus)menu.Items.Add(r[1]);
        Field(p,"굽기",86);var done=Options(p,114);
        done.Items.AddRange(new object[]{"레어","미디엄 레어","미디엄","미디엄 웰","웰던"});done.SelectedIndex=2;
        Field(p,"수량",158);
        var qty=new NumericUpDown{Font=Face(12,false),Minimum=1,Maximum=99};
        Put(p,qty,20,186,246,35);
        int selected=0,original=0,extra=0;
        var sum=LabelAt(p,"",18,224,262,46,16,true,Teal);
        Action refresh=delegate{
            int unit=selected>0?original:menu.SelectedIndex<0?0:int.Parse(menus[menu.SelectedIndex][2]);
            sum.Text="합계   "+Won((unit*(int)qty.Value+extra).ToString());
        };
        menu.SelectedIndexChanged+=delegate{refresh();};qty.ValueChanged+=delegate{refresh();};
        if(menus.Count>0)menu.SelectedIndex=0;else sum.Text="메뉴를 먼저 등록하세요";
        var save=Btn(p,"주문 등록",20,283,246,44,delegate{
            if(selected==0){
                if(menu.SelectedIndex<0)throw new Exception("메뉴를 선택하세요.");
                db.Order(int.Parse(menus[menu.SelectedIndex][0]),(int)qty.Value,done.Text,BusinessDay);
            }else db.Revise(selected,(int)qty.Value,done.Text);
            ShowTab(1);
        });
        grid.SelectionChanged+=delegate{
            if(grid.SelectedRows.Count!=1)return;
            var r=rows[grid.SelectedRows[0].Index];selected=int.Parse(r[0]);original=int.Parse(r[6]);extra=int.Parse(r[7]);
            menu.Items.Clear();menu.Items.Add(r[2]);menu.SelectedIndex=0;menu.Enabled=false;
            qty.Value=int.Parse(r[3]);done.SelectedItem=r[4];save.Text="주문 수정";refresh();
        };
        Btn(p,"새 주문",20,338,118,42,delegate{ShowTab(1);});
        Btn(p,"선택 삭제",148,338,118,42,delegate{Remove("orders",selected);}).BackColor=Muted;
        LabelAt(p,"합계는 사이드메뉴를 포함합니다. 수량과 굽기는 메인에 적용됩니다.",18,389,250,55,10,false,Muted);
    }
    DateTimePicker Calendar(DateTime value,int x){
        var c=new DateTimePicker{Font=Face(11,false),Format=DateTimePickerFormat.Short,Value=value};
        Put(page,c,x,30,160,34);return c;
    }
    void Sales(){
        var a=Calendar(since,500);var b=Calendar(until,680);
        LabelAt(page,"~",662,31,17,25,11,false,Muted);
        Btn(page,"조회",861,24,166,40,delegate{
            if(a.Value.Date>b.Value.Date)throw new Exception("조회 기간을 확인하세요.");
            since=a.Value.Date;until=b.Value.Date;ShowTab(2);
        });
        LabelAt(page,"주문일 기준   /   "+Store.DateKey(since)+"  ~  "+Store.DateKey(until),32,65,570,27,11,false,Muted);
        var totals=db.Report(since,until,false)[0];
        for(int i=0;i<3;i++){
            Panel card=Box(32+338*i,111,320,104);
            LabelAt(card,new[]{"주문 건수","총 매출","주문당 평균"}[i],18,12,276,29,11,true,Muted);
            LabelAt(card,i==0?totals[0]+"건":Won(totals[i]),16,40,280,52,21,true,i==1?Teal:Ink);
        }
        LabelAt(page,"메뉴별 매출",30,237,365,39,14,true,Ink);
        var g=Grid(32,291,996,274,new[]{"메뉴명","주문 건수","판매 수량","매출액"},new[]{42,18,18,22});
        foreach(var r in db.Report(since,until,true))g.Rows.Add(r[0],r[1],r[2],Won(r[3]));
        g.ClearSelection();
    }
}
