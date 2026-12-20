using System;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;

sealed partial class MainForm {
    DateTime BusinessDay { get { return sample ? today : DateTime.Today; } }

    void Reservations(){
        var items=db.Query("SELECT id,name,price FROM menu ORDER BY id");
        var pending=db.Query("SELECT id,day,name,quantity,doneness,price FROM reservations ORDER BY day,id");
        var selected=BusinessDay;
        var month=new DateTime(selected.Year,selected.Month,1);
        int ticket=0,unit=0;
        var activeDay=selected;
        Button complete=null;
        int originalCount=0;
        string originalGrill="";
        LabelAt(page,"예약 대기 금액은 주문을 완료한 날의 매출에 반영됩니다.",393,22,635,37,11,false,Muted).TextAlign=ContentAlignment.MiddleRight;
        var calendar=Box(32,79,328,302);
        var options=Box(374,79,300,302);
        var summary=Box(688,79,340,302);
        summary.BackColor=Ink;
        var period=LabelAt(calendar,"",60,8,208,39,14,true,Ink);
        period.TextAlign=ContentAlignment.MiddleCenter;
        string[] days={"일","월","화","수","목","금","토"};
        for(int i=0;i<7;i++)
            LabelAt(calendar,days[i],14+i*43,48,41,28,10,true,Muted).TextAlign=ContentAlignment.MiddleCenter;
        LabelAt(options,"메뉴",22,12,250,29,11,true,Muted);
        var menu=Options(options,46);
        foreach(var r in items)menu.Items.Add(r[1]);
        LabelAt(options,"굽기",22,92,250,29,11,true,Muted);
        var grill=Options(options,125);
        grill.Items.AddRange(new object[]{"레어","미디엄 레어","미디엄","미디엄 웰","웰던"});
        grill.SelectedIndex=2;
        LabelAt(options,"수량",22,175,252,30,11,true,Muted);
        var qty=new NumericUpDown{Minimum=1,Maximum=99,Font=Face(14,true),TextAlign=HorizontalAlignment.Center};
        Put(options,qty,88,220,110,42);
        Btn(options,"−",20,215,55,44,delegate{if(qty.Value>1)qty.Value--;});
        Btn(options,"+",211,215,55,44,delegate{if(qty.Value<99)qty.Value++;});
        var title=LabelAt(summary,"새 예약",20,13,290,32,12,true,Color.FromArgb(115,233,206));
        var date=LabelAt(summary,"",20,46,300,44,18,true,Color.White);
        var details=LabelAt(summary,"",20,92,300,56,12,false,Color.White);
        var total=LabelAt(summary,"",20,151,300,46,19,true,Color.White);
        var save=Btn(summary,"예약 등록",20,221,300,54,delegate{
            int menuId=ticket==0 && menu.SelectedIndex>=0 ? int.Parse(items[menu.SelectedIndex][0]) : 0;
            db.Reserve(ticket,menuId,selected,(int)qty.Value,grill.Text,BusinessDay);
            ShowTab(3);
        });
        save.BackColor=Color.FromArgb(121,237,211);save.ForeColor=Ink;
        Action refresh=delegate{
            int price=ticket==0 ? (menu.SelectedIndex<0 ? 0 : int.Parse(items[menu.SelectedIndex][2])) : unit;
            title.Text=ticket==0 ? "새 예약" : "예약 번호   #"+ticket.ToString("000");
            date.Text=selected.ToString("M월 d일 dddd",CultureInfo.GetCultureInfo("ko-KR"));
            details.Text=price==0?"메뉴를 먼저 등록하세요.":menu.Text+"   ·   "+grill.Text+"\n"+Won(price.ToString())+"   ×   "+qty.Value+"개";
            total.Text="합계   "+Won((price*(int)qty.Value).ToString());
            save.Text=ticket==0 ? "예약 등록":"변경 저장";
            save.Enabled=price>0 && selected>=BusinessDay;
            if(complete!=null){
                bool changed=ticket>0 && (selected!=activeDay || qty.Value!=originalCount || grill.Text!=originalGrill);
                complete.Enabled=ticket>0 && activeDay<=BusinessDay && !changed;
                complete.BackColor=complete.Enabled ? Teal : Color.FromArgb(214,226,228);
                complete.Text=changed?"변경 저장 필요":"주문 완료";
            }
        };
        menu.SelectedIndexChanged+=delegate{refresh();};
        grill.SelectedIndexChanged+=delegate{refresh();};
        qty.ValueChanged+=delegate{refresh();};
        if(items.Count>0)menu.SelectedIndex=0;
        var cells=new Button[42];
        var prev=Btn(calendar,"‹",14,10,39,34,delegate{});
        var next=Btn(calendar,"›",275,10,39,34,delegate{});
        prev.BackColor=next.BackColor=Color.FromArgb(226,243,239);prev.ForeColor=next.ForeColor=Teal;
        Action draw=delegate{
            period.Text=month.ToString("yyyy년 M월");
            prev.Enabled=month>new DateTime(BusinessDay.Year,BusinessDay.Month,1);
            next.Enabled=month.Year<9999||month.Month<12;
            for(int i=0;i<42;i++){
                int number=i+1-(int)month.DayOfWeek;
                var b=cells[i];
                b.Visible=number>=1 && number<=DateTime.DaysInMonth(month.Year,month.Month);
                if(number<1 || number>DateTime.DaysInMonth(month.Year,month.Month))continue;
                var day=month.AddDays(number-1);
                b.Tag=day;b.Text=number.ToString();b.Enabled=day>=BusinessDay;
                b.AccessibleName=Store.DateKey(day);
                b.BackColor=day<BusinessDay ? Color.FromArgb(244,246,247) : day==selected ? Teal : (day==BusinessDay?Color.FromArgb(219,246,239):Color.White);
                b.ForeColor=day==selected ? Color.White : Ink;
            }
            refresh();
        };
        for(int i=0;i<42;i++){
            int index=i;
            cells[i]=Btn(calendar,"",14+i%7*43,78+i/7*35,41,33,delegate{
                selected=(DateTime)cells[index].Tag;draw();
            });
        }
        prev.Click+=delegate{month=month.AddMonths(-1);draw();};
        next.Click+=delegate{month=month.AddMonths(1);draw();};
        LabelAt(page,"예약 대기   "+pending.Count+"건",29,391,305,42,14,true,Ink);
        var grid=Grid(32,443,996,145,new[]{"번호","예약일","메뉴","굽기","수량","예정 금액"},new[]{10,18,25,19,10,18});
        grid.RowTemplate.Height=34;grid.ColumnHeadersHeight=35;
        foreach(var row in pending)grid.Rows.Add(row[0],row[1],row[2],row[4],row[3],Won((int.Parse(row[3])*int.Parse(row[5])).ToString()));
        grid.ClearSelection();
        Btn(page,"새 예약",610,395,124,36,delegate{ShowTab(3);}).BackColor=Muted;
        var cancel=Btn(page,"예약 취소",744,395,132,36,delegate{
            if(MessageBox.Show("선택한 예약을 취소할까요?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            db.Cancel(ticket);ShowTab(3);
        });
        cancel.BackColor=Muted;cancel.Enabled=false;
        complete=Btn(page,"주문 완료",886,395,142,36,delegate{
            if(!Program.Test && MessageBox.Show("저장된 예약을 오늘의 주문 내역으로 옮길까요?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            db.Complete(ticket,BusinessDay);ShowTab(3);
        });
        complete.Enabled=false;
        grid.SelectionChanged+=delegate{
            if(grid.SelectedRows.Count!=1)return;
            var row=pending[grid.SelectedRows[0].Index];
            ticket=int.Parse(row[0]);unit=int.Parse(row[5]);
            selected=activeDay=DateTime.ParseExact(row[1],"yyyy-MM-dd",CultureInfo.InvariantCulture);
            month=new DateTime(selected.Year,selected.Month,1);
            menu.Items.Clear();menu.Items.Add(row[2]);menu.SelectedIndex=0;menu.Enabled=false;
            originalCount=int.Parse(row[3]);originalGrill=row[4];
            qty.Value=originalCount;grill.SelectedItem=originalGrill;
            cancel.Enabled=true;
            draw();
        };
        draw();
    }
}
