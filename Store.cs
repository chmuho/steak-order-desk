using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Globalization;

// Windows 10/11 includes SQLite. No server instance or machine-specific MDF path.
sealed class Store : IDisposable {
    const string Lib="winsqlite3.dll";
    const CallingConvention C=CallingConvention.Cdecl;
    [DllImport(Lib, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] static extern int sqlite3_open16(string file,out IntPtr db);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_close(IntPtr db);
    [DllImport(Lib, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int size,out IntPtr stmt,IntPtr tail);
    [DllImport(Lib, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] static extern int sqlite3_bind_text16(IntPtr stmt,int i,string text,int size,IntPtr transient);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_bind_int64(IntPtr stmt,int i,long value);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_column_count(IntPtr stmt);
    [DllImport(Lib, CallingConvention=C)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Lib, CallingConvention=C)] static extern int sqlite3_changes(IntPtr db);
    IntPtr db;
    public Store(string path){
        if(sqlite3_open16(path,out db)!=0){ Dispose(); throw new Exception("데이터 파일을 열 수 없습니다."); }
        try{
            Query("PRAGMA busy_timeout=3000");
            Query("PRAGMA foreign_keys=ON");
            Query("CREATE TABLE IF NOT EXISTS menu(id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE, price INTEGER NOT NULL CHECK(price BETWEEN 1 AND 10000000))");
            Query("CREATE TABLE IF NOT EXISTS orders(id INTEGER PRIMARY KEY AUTOINCREMENT, day TEXT NOT NULL, name TEXT NOT NULL, price INTEGER NOT NULL, quantity INTEGER NOT NULL CHECK(quantity BETWEEN 1 AND 99), doneness TEXT NOT NULL)");
            Query("CREATE TABLE IF NOT EXISTS sides(order_id INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE, name TEXT NOT NULL, quantity INTEGER NOT NULL CHECK(quantity BETWEEN 1 AND 99), price INTEGER NOT NULL, PRIMARY KEY(order_id,name))");
            Query("CREATE TEMP VIEW bills AS SELECT o.*, COALESCE((SELECT SUM(s.quantity*s.price) FROM sides s WHERE s.order_id=o.id),0) AS extra FROM orders o");
            Query("CREATE INDEX IF NOT EXISTS orders_day ON orders(day)");
            Query("CREATE TABLE IF NOT EXISTS reservations(id INTEGER PRIMARY KEY AUTOINCREMENT, day TEXT NOT NULL, name TEXT NOT NULL, price INTEGER NOT NULL, quantity INTEGER NOT NULL CHECK(quantity BETWEEN 1 AND 99), doneness TEXT NOT NULL)");
        }catch{ Dispose();throw; }
    }
    public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
    static void Check(int rc){
        if(rc==19) throw new InvalidOperationException("이미 등록된 메뉴이거나 값이 허용 범위를 벗어났습니다.");
        if(rc!=0) throw new InvalidOperationException("데이터 처리 오류 ("+rc+")");
    }
    public List<string[]> Query(string sql,params object[] args){
        var rows=new List<string[]>();
        IntPtr st;
        Check(sqlite3_prepare16_v2(db,sql,-1,out st,IntPtr.Zero));
        try{
            for(int i=0;i<args.Length;i++){
                string text=args[i] as string;
                Check(text==null?sqlite3_bind_int64(st,i+1,Convert.ToInt64(args[i])):sqlite3_bind_text16(st,i+1,text,-1,new IntPtr(-1)));
            }
            int code;
            while((code=sqlite3_step(st))==100){
                string[] row=new string[sqlite3_column_count(st)];
                for(int i=0;i<row.Length;i++)row[i]=Marshal.PtrToStringUni(sqlite3_column_text16(st,i))??"";
                rows.Add(row);
            }
            if(code!=101) Check(code);
            return rows;
        }finally{sqlite3_finalize(st);}
    }
    public void Menu(int id,string name,int price){
        name=name.Trim();
        if(name.Length==0 || name.Length>28 || price<1 || price>10000000)
            throw new ArgumentException("메뉴명은 1~28자, 가격은 1~10,000,000원으로 입력하세요.");
        if(id==0)Query("INSERT INTO menu(name,price) VALUES(?,?)",name,price);
        else Query("UPDATE menu SET name=?,price=? WHERE id=?",name,price,id);
    }
    public void Order(int menuId,int qty,string doneness,DateTime day){
        if(qty<1 || qty>99 || String.IsNullOrWhiteSpace(doneness))throw new ArgumentException("수량과 굽기를 확인하세요.");
        Query("INSERT INTO orders(day,name,price,quantity,doneness) SELECT ?,name,price,?,? FROM menu WHERE id=?",DateKey(day),qty,doneness,menuId);
        if(sqlite3_changes(db)!=1)throw new InvalidOperationException("메뉴를 다시 선택하세요.");
    }
    public void Revise(int id,int qty,string doneness){
        if(String.IsNullOrWhiteSpace(doneness))throw new ArgumentException("굽기를 선택하세요.");
        Query("UPDATE orders SET quantity=?,doneness=? WHERE id=?",qty,doneness,id);
    }
    public static string DateKey(DateTime dt){return dt.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
    public void Reserve(int id,int menuId,DateTime day,int count,string grill,DateTime today){
        if(day.Date<today.Date || count<1 || count>99 || String.IsNullOrWhiteSpace(grill))
            throw new ArgumentException("예약일과 수량, 굽기를 확인하세요.");
        if(id==0)
            Query("INSERT INTO reservations(day,name,price,quantity,doneness) SELECT ?,name,price,?,? FROM menu WHERE id=?",DateKey(day),count,grill,menuId);
        else
            Query("UPDATE reservations SET day=?,quantity=?,doneness=? WHERE id=?",DateKey(day),count,grill,id);
        if(sqlite3_changes(db)!=1)throw new InvalidOperationException("메뉴 또는 예약을 다시 선택하세요.");
    }
    public void Cancel(int id){
        Query("DELETE FROM reservations WHERE id=?",id);
        if(sqlite3_changes(db)!=1)throw new InvalidOperationException("이미 처리된 예약입니다.");
    }
    public void Complete(int id,DateTime today){
        Query("BEGIN IMMEDIATE");
        try{
            Query("INSERT INTO orders(day,name,price,quantity,doneness) SELECT ?,name,price,quantity,doneness FROM reservations WHERE id=? AND day<=?",DateKey(today),id,DateKey(today));
            if(sqlite3_changes(db)!=1)throw new InvalidOperationException("예약일이 되지 않았거나 이미 처리된 예약입니다.");
            Cancel(id);
            Query("COMMIT");
        }catch{Query("ROLLBACK");throw;}
    }
    public static readonly string[] Sides={"식전 빵","양송이 수프","콜라","레몬에이드","아이스티"};
    public static readonly int[] Prices={2000,4500,2500,4000,3500};
    public void SaveSides(int id,int[] quantities){
        if(quantities==null || quantities.Length!=Sides.Length)throw new ArgumentException("메뉴를 확인하세요.");
        Query("BEGIN IMMEDIATE");
        try{
            if(Query("SELECT id FROM orders WHERE id=?",id).Count==0)throw new InvalidOperationException("주문을 찾을 수 없습니다.");
            for(int i=0;i<Sides.Length;i++){
                int qty=quantities[i];
                if(qty<0 || qty>99)throw new ArgumentException("수량은 0~99만 가능합니다.");
                if(qty==0)Query("DELETE FROM sides WHERE order_id=? AND name=?",id,Sides[i]);
                else {
                    Query("INSERT OR IGNORE INTO sides(order_id,name,quantity,price) VALUES(?,?,?,?)",id,Sides[i],qty,Prices[i]);
                    Query("UPDATE sides SET quantity=? WHERE order_id=? AND name=?",qty,id,Sides[i]);
                }
            }
            Query("COMMIT");
        }catch{Query("ROLLBACK");throw;}
    }
    public long[] Yearly(int year){
        var totals=new long[12];
        var start=new DateTime(year,1,1);
        foreach(var r in Query("SELECT substr(day,6,2),SUM(price*quantity+extra) FROM bills WHERE day>=? AND day<? GROUP BY substr(day,6,2)",DateKey(start),DateKey(start.AddYears(1))))
            totals[int.Parse(r[0])-1]=long.Parse(r[1]);
        return totals;
    }
    public List<string[]> Report(DateTime start,DateTime end,bool group){
        if(end.Date<start.Date)throw new ArgumentException("종료일이 시작일보다 빠릅니다.");
        string sql=group?
            "SELECT name,COUNT(*),SUM(quantity),SUM(quantity*price) FROM ("+
            "SELECT day,name,quantity,price FROM orders UNION ALL "+
            "SELECT o.day,'[사이드] '||s.name,s.quantity,s.price FROM sides s JOIN orders o ON o.id=s.order_id"+
            ") WHERE day BETWEEN ? AND ? GROUP BY name ORDER BY 4 DESC,name":
            "SELECT COUNT(*),COALESCE(SUM(price*quantity+extra),0),CAST(ROUND(COALESCE(AVG(price*quantity+extra),0)) AS INTEGER) FROM bills WHERE day BETWEEN ? AND ?";
        return Query(sql,DateKey(start),DateKey(end));
    }
    public void Samples(DateTime day){
        if(Query("SELECT id FROM menu UNION ALL SELECT id FROM orders UNION ALL SELECT id FROM reservations LIMIT 1").Count>0)
            throw new InvalidOperationException("예시는 빈 데이터베이스에서만 추가할 수 있습니다.");
        Query("BEGIN IMMEDIATE");
        try{
            string[] names={"안심 스테이크","채끝 스테이크","등심 스테이크","티본 스테이크","살치살 스테이크"};
            int[] prices={39000,35000,32000,58000,42000};
            for(int i=0;i<5;i++)Menu(0,names[i],prices[i]);
            for(int i=0;i<12;i++) Order(1+i%5,1+(i%3==0?1:0),new[]{"미디엄","레어","미디엄 웰"}[i%3],day.AddDays(i/3-3));
            Reserve(0,2,day,1,"미디엄 레어",day);
            Reserve(0,4,day.AddDays(1),2,"미디엄",day);
            Reserve(0,1,day.AddDays(2),2,"미디엄",day);
            Query("COMMIT");
        }catch{Query("ROLLBACK");throw;}
    }
}
