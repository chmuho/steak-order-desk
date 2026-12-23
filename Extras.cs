using System;
using System.Drawing;
using System.Windows.Forms;

sealed partial class MainForm {
    int salesYear;
    int sideOrder;
    void Sides() {
        LabelAt(page,"완료된 주문에 식전 메뉴와 음료를 추가합니다. 수량을 0으로 저장하면 해당 항목이 빠집니다.",32,67,994,30,11,false,Muted);
        var orders=db.Query("SELECT id,day,name,quantity,price*quantity FROM orders ORDER BY day DESC,id DESC");
        if(orders.Count==0) {
            LabelAt(page,"주문을 먼저 등록하거나 예약을 완료하세요.",32,160,900,50,14,true,Ink);
            return;
        }
        var list=Box(32,119,590,440);
        LabelAt(list,"주문 선택",22,12,500,34,13,true,Ink);
        var order=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=Face(11,false)};
        Put(list,order,22,56,546,38);
        foreach(var r in orders) order.Items.Add("#"+r[0]+"     "+r[1]+"     "+r[2]+"   "+r[3]+"개");
        var items=new NumericUpDown[Store.Sides.Length];
        var receipt=Box(640,119,387,440);
        LabelAt(receipt,"주문 금액",24,14,325,34,14,true,Ink);
        var main=LabelAt(receipt,"",24,84,340,34,12,false,Muted);
        var side=LabelAt(receipt,"",24,137,340,34,12,false,Muted);
        LabelAt(receipt,"합계",24,205,325,33,12,true,Ink);
        var total=LabelAt(receipt,"",24,237,340,62,24,true,Teal);
        var note=LabelAt(receipt,"",24,302,350,37,10,false,Muted);
        var prices=(int[])Store.Prices.Clone();
        bool loading=false;
        Action recalc=delegate{
            if(loading || order.SelectedIndex<0)return;
            long meal=long.Parse(orders[order.SelectedIndex][4]),extra=0;
            for(int j=0;j<items.Length;j++)extra+=prices[j]*(int)items[j].Value;
            main.Text="메인 메뉴      "+Won(meal.ToString());
            side.Text="사이드메뉴   "+Won(extra.ToString());
            total.Text=Won((meal+extra).ToString());
            note.Text="변경한 수량은 저장 후 매출에 반영됩니다.";
        };
        var units=new Label[items.Length];
        for(int i=0;i<items.Length;i++){
            int y=116+i*62;
            LabelAt(list,Store.Sides[i],24,y,205,40,12,true,Ink);
            units[i]=LabelAt(list,"",249,y,180,40,11,false,Muted);
            items[i]=new NumericUpDown{Minimum=0,Maximum=99,Font=Face(12,false)};
            Put(list,items[i],446,y+4,116,40);
            items[i].ValueChanged+=delegate{recalc();};
        }
        order.SelectedIndexChanged+=delegate{
            loading=true;
            sideOrder=int.Parse(orders[order.SelectedIndex][0]);
            Array.Copy(Store.Prices,prices,items.Length);
            foreach(var qty in items)qty.Value=0;
            foreach(var line in db.Query("SELECT name,quantity,price FROM sides WHERE order_id=?",sideOrder)){
                int j=Array.IndexOf(Store.Sides,line[0]);
                if(j<0)continue;
                items[j].Value=int.Parse(line[1]);prices[j]=int.Parse(line[2]);
            }
            for(int j=0;j<items.Length;j++)units[j].Text=Won(prices[j].ToString());
            loading=false;recalc();note.Text="저장된 주문을 불러왔습니다.";
        };
        int selected=orders.FindIndex(r=>int.Parse(r[0])==sideOrder);
        order.SelectedIndex=Math.Max(0,selected);
        Btn(receipt,"사이드메뉴 저장",24,360,336,53,delegate{
            db.SaveSides(sideOrder,Array.ConvertAll(items,q=>(int)q.Value));
            note.Text="주문 내역과 매출에 반영했습니다.";
        });
    }
    void Yearly() {
        if(salesYear==0)salesYear=BusinessDay.Year;
        var year=new NumericUpDown{Minimum=1900,Maximum=9998,Value=salesYear,Font=Face(12,true)};
        Put(page,year,749,29,123,38);
        Btn(page,"연도 조회",891,25,137,41,delegate{salesYear=(int)year.Value;ShowTab(5);});
        var first=new DateTime(salesYear,1,1);
        var sum=db.Report(first,first.AddYears(1).AddDays(-1),false)[0];
        LabelAt(page,salesYear+"년  /  완료 주문 "+sum[0]+"건    ·    합계 "+Won(sum[1])+"    ·    월평균 "+Won(Math.Round(long.Parse(sum[1])/12.0).ToString()),32,66,990,34,12,true,Teal);
        var totals=db.Yearly(salesYear);
        long peak=Math.Max(1L,System.Linq.Enumerable.Max(totals));
        var panel=Box(32,120,996,453);
        for(int i=0;i<12;i++){
            int y=15+i*35;
            LabelAt(panel,(i+1)+"월",23,y,63,33,11,true,Ink);
            Put(panel,new Panel{BackColor=Color.FromArgb(237,244,244)},96,y+8,655,17);
            if(totals[i]>0)Put(panel,new Panel{BackColor=Teal},96,y+8,Math.Max(2,(int)(655.0*totals[i]/peak)),17);
            LabelAt(panel,Won(totals[i].ToString()),773,y,215,33,11,true,totals[i]>0?Ink:Muted);
        }
    }
}
