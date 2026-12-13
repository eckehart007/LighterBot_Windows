using System.Text.Json;
using System.Net.Http.Json;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Globalization;
namespace LighterBot;
static class Program {
 [STAThread] static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainForm());}
}
class MainForm:Form {
 readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(30)};
 readonly TextBox url=new(){Text="http://5.222.25.71:8001",Width=260};
 readonly Label status=new(){AutoSize=true,Text="Disconnected"};
 readonly TabControl tabs=new(){Dock=DockStyle.Fill};
 readonly System.Windows.Forms.Timer timer=new(){Interval=5000};
 readonly JsonSerializerOptions fmt=new(){WriteIndented=true};
 readonly TextBox dashboard=Output(),paper=Output(),history=Output(),market=Output(),back=Output(),config=Output();
 readonly DataGridView mainGrid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,RowHeadersVisible=false,AutoGenerateColumns=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
 readonly DataTable mainTable=new();
 readonly DataGridView costGrid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,RowHeadersVisible=false,AutoGenerateColumns=true};
 readonly CheckBox costMainOnly=new(){Text="MAIN only",Checked=true,AutoSize=true};
 static readonly (string Key,string Label,Type Type)[] CostColumns={
 ("name","Strategy",typeof(string)),("since_ms","Tracking since (local)",typeof(DateTime)),("closed_trades","Measured trades",typeof(int)),("untracked_closed_trades","Unmeasured trades",typeof(int)),("gross_mid_pnl_usdc","Gross PnL",typeof(double)),("spread_usdc","Spread",typeof(double)),("depth_usdc","Depth",typeof(double)),("extra_slippage_usdc","Extra Slip",typeof(double)),("fees_usdc","Fees",typeof(double)),("execution_cost_usdc","Total Cost",typeof(double)),("signal_drift_usdc","Signal Drift",typeof(double)),("gross_signal_pnl_usdc","Signal Gross",typeof(double)),("funding_pnl_usdc","Funding",typeof(double)),("net_pnl_usdc","Net PnL",typeof(double)),("avg_roundtrip_cost_usdc","Avg Cost",typeof(double)),("avg_roundtrip_cost_pct","Avg Cost %",typeof(double)),("open_execution_cost_usdc","Open Cost",typeof(double)),("open_untracked","Open unmeasured",typeof(bool)),("invalid_fills","Invalid fills",typeof(int))};
 void AddCostsPage(){var page=new TabPage("Trading Costs");var bar=Bar();bar.Controls.Add(costMainOnly);costMainOnly.CheckedChanged+=(s,e)=>RenderCosts();var note=new Label(){Dock=DockStyle.Top,Height=72,Text="USDC | Only fully measured closed trades since V1.3.26. Gross PnL uses fill-time mid prices. Total Cost = Spread + Depth + Extra Slip + Fees. Signal Drift is signed market movement, not pure latency. Funding not modelled. Net already includes costs; no second deduction. Open Cost is incurred cost on measured open positions. — = unavailable."};page.Controls.Add(costGrid);page.Controls.Add(note);page.Controls.Add(bar);tabs.TabPages.Add(page);}
 void RenderCosts(){using var doc=JsonDocument.Parse(paperAccounts);var table=new DataTable();foreach(var c in CostColumns)table.Columns.Add(c.Key,c.Type);foreach(var a in doc.RootElement.EnumerateArray().Where(a=>!costMainOnly.Checked||(a.TryGetProperty("main_candidate",out var m)&&m.ValueKind==JsonValueKind.True)).OrderBy(a=>a.TryGetProperty("main_rank",out var r)&&r.TryGetInt32(out int rank)?rank:9999)){var row=table.NewRow();row["name"]=Field(a,"display_name");if(a.TryGetProperty("trading_costs",out var c)&&c.ValueKind==JsonValueKind.Object){foreach(var col in CostColumns.Skip(1)){if(!c.TryGetProperty(col.Key,out var v)||v.ValueKind==JsonValueKind.Null)continue;if(col.Type==typeof(double)&&v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out var d))row[col.Key]=d;else if(col.Type==typeof(int)&&v.ValueKind==JsonValueKind.Number&&v.TryGetInt32(out var i))row[col.Key]=i;else if(col.Type==typeof(bool)&&(v.ValueKind==JsonValueKind.True||v.ValueKind==JsonValueKind.False))row[col.Key]=v.GetBoolean();else if(col.Type==typeof(DateTime)&&v.ValueKind==JsonValueKind.Number&&v.TryGetInt64(out var ms))row[col.Key]=DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;}}table.Rows.Add(row);}string? sort=(costGrid.DataSource as DataView)?.Sort;table.DefaultView.Sort=string.IsNullOrEmpty(sort)?"":sort;costGrid.DataSource=table.DefaultView;foreach(var col in CostColumns){var g=costGrid.Columns[col.Key];if(g==null)continue;g.HeaderText=col.Label;g.DefaultCellStyle.NullValue="—";if(col.Type==typeof(double))g.DefaultCellStyle.Format="0.0000";}}

 readonly SplitContainer paperSplit=new(){Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,Height=500,SplitterDistance=230};
 readonly TableLayoutPanel regimePanel=new(){Dock=DockStyle.Top,AutoSize=true,ColumnCount=8,RowCount=5,Padding=new Padding(5)};
 readonly Label regimeTime=new(){AutoSize=true,Text="BTC 1h — waiting for history"};
 readonly Label[,] regimeCells=new Label[3,7];
 static readonly (string Key,string Title,Type Type)[] MainColumns={
    ("rank","MAIN",typeof(int)),("name","Strategy",typeof(string)),("tf","TF (min)",typeof(int)),("state","Run",typeof(string)),
    ("balance","Balance",typeof(double)),("equity","Equity",typeof(double)),("pnl","PnL USDC",typeof(double)),("ret","Total Return %",typeof(double)),("daily","Avg Daily Return %",typeof(double)),("days","Test duration (d)",typeof(double)),
    ("wr","WR %",typeof(double)),("pf","PF",typeof(double)),("dd","Max DD %",typeof(double)),("min","MIN %",typeof(double)),("peak","Peak %",typeof(double)),("trades","Trades",typeof(int)),("wins","Wins",typeof(int)),("reject","Reject",typeof(int)),("reserve","Reserve",typeof(double)),("trading","Trading capital",typeof(double)),("compound","Compound",typeof(string)),("rolling","Rolling 7D %",typeof(double)),("usa","USA PnL",typeof(double)),("outside","Outside PnL",typeof(double)),("pos","Pos",typeof(string)),("pending","Pending",typeof(string)),("watch","Watch",typeof(string)),("bars","Bars",typeof(int)),("risk","Risk halt",typeof(string)),("vol","Trade volatility %",typeof(double)),("hold","Avg hold min",typeof(double)),("openmin","Open min",typeof(double))};
 static readonly HashSet<string> SignedColumns=new(){"pnl","ret","daily","min","peak","rolling","usa","outside"};
 static double? Numeric(JsonElement a,string k)=>a.ValueKind==JsonValueKind.Object&&a.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out double n)&&double.IsFinite(n)?n:null;
 static object Cell(double? v)=>v.HasValue?(object)v.Value:DBNull.Value;
 static object CountCell(double? v)=>v.HasValue?(object)(int)v.Value:DBNull.Value;
 void InitMainGrid(){
    mainTable.Columns.Add("mode",typeof(string));mainTable.PrimaryKey=new[]{mainTable.Columns["mode"]!};
    foreach(var spec in MainColumns){mainTable.Columns.Add(spec.Key,spec.Type);var c=new DataGridViewTextBoxColumn(){Name=spec.Key,DataPropertyName=spec.Key,HeaderText=spec.Title,ValueType=spec.Type,SortMode=DataGridViewColumnSortMode.Automatic};c.DefaultCellStyle.NullValue="—";if(spec.Type==typeof(double))c.DefaultCellStyle.Format="0.000";mainGrid.Columns.Add(c);}
    mainTable.DefaultView.Sort="rank ASC";mainGrid.DataSource=mainTable.DefaultView;mainGrid.Columns["rank"].HeaderCell.SortGlyphDirection=SortOrder.Ascending;
    mainGrid.CellFormatting+=(sender,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;var key=mainGrid.Columns[e.ColumnIndex].Name;if(key=="pf"&&e.Value is double pf&&double.IsPositiveInfinity(pf)){e.Value="∞";e.FormattingApplied=true;return;}if(!SignedColumns.Contains(key))return;double v=e.Value is double d?d:0;e.CellStyle.ForeColor=v>0?Color.DarkGreen:v<0?Color.Firebrick:mainGrid.DefaultCellStyle.ForeColor;e.CellStyle.SelectionForeColor=v>0?Color.PaleGreen:v<0?Color.MistyRose:SystemColors.HighlightText;};
 }
 void InitRegime(){
    regimePanel.Controls.Add(regimeTime,0,0);regimePanel.SetColumnSpan(regimeTime,8);
    var headers=new[]{"Indicator","Current","MAIN 16 / USA Trend","USA Bollinger","Low Volatility (outside USA)","MAIN 27–33 Trend","SMA 1–1.6%","SMA 1–2%"};for(int c=0;c<8;c++)regimePanel.Controls.Add(new Label(){Text=headers[c],AutoSize=true,Margin=new Padding(5,2,18,2)},c,1);
    var names=new[]{"ATR14 %","CHOP14","ER14"};var trend=new[]{"≥ 0.90%","≤ 60","≥ 0.20"};var range=new[]{"0.90–1.40%","≥ 50","< 0.20"};var low=new[]{"0.60–<0.90%","≤ 50","≥ 0.20"};
    for(int r=0;r<3;r++){regimePanel.Controls.Add(new Label(){Text=names[r],AutoSize=true},0,r+2);for(int c=0;c<7;c++){var l=new Label(){Text=c==0?"—":c==1?trend[r]:c==2?range[r]:c==3?low[r]:c==4?(r==0?"0.90–<2.00%":trend[r]):c==5?(r==0?"1.00–<1.60%":"—"):(r==0?"1.00–<2.00%":"—"),AutoSize=true,Margin=new Padding(5,2,18,2)};regimeCells[r,c]=l;regimePanel.Controls.Add(l,c+1,r+2);}}
 }
 void RenderRegime(JsonElement root){
    JsonElement h=root.ValueKind==JsonValueKind.Object&&root.TryGetProperty("hourly_regime",out var hr)?hr:default;bool ready=h.ValueKind==JsonValueKind.Object&&h.TryGetProperty("ready",out var rd)&&rd.ValueKind==JsonValueKind.True;
    regimeTime.Text=ready&&Numeric(h,"end_ms") is double ts?"BTC 1h | closed: "+DateTimeOffset.FromUnixTimeMilliseconds((long)ts).ToLocalTime().ToString("yyyy-MM-dd HH:mm zzz"):"BTC 1h | waiting for current closed hour";
    var values=new[]{Numeric(h,"atr14_pct"),Numeric(h,"chop14"),Numeric(h,"er14")};
    for(int r=0;r<3;r++){double? x=ready?values[r]:null;regimeCells[r,0].Text=x.HasValue?x.Value.ToString(r==1?"F2":"F3",CultureInfo.InvariantCulture)+(r==0?"%":""):"—";bool trend=r==0?x>=.9:r==1?x<=60:x>=.2;bool range=r==0?x>=.9&&x<=1.4:r==1?x>=50:x<.2;regimeCells[r,1].ForeColor=!x.HasValue?SystemColors.ControlText:trend?Color.DarkGreen:Color.Firebrick;regimeCells[r,2].ForeColor=!x.HasValue?SystemColors.ControlText:range?Color.DarkGreen:Color.Firebrick;bool low=r==0?x>=.6&&x<.9:r==1?x<=50:x>=.2;regimeCells[r,3].ForeColor=!x.HasValue?SystemColors.ControlText:low?Color.DarkGreen:Color.Firebrick;bool capped=r==0?x>=.9&&x<2:trend;regimeCells[r,4].ForeColor=!x.HasValue?SystemColors.ControlText:capped?Color.DarkGreen:Color.Firebrick;for(int c=5;c<7;c++)regimeCells[r,c].ForeColor=r!=0||!x.HasValue?SystemColors.ControlText:(x>=1&&x<(c==5?1.6:2))?Color.DarkGreen:Color.Firebrick;}
 }
 void RefreshMainGrid(JsonElement[] mains,Func<JsonElement,string,double> reportNumber,Func<JsonElement,double> openMinutes){
    var ids=new HashSet<string>();
    foreach(var a in mains){string id=Field(a,"mode");ids.Add(id);var row=mainTable.Rows.Find(id);bool fresh=row==null;row??=mainTable.NewRow();row.BeginEdit();row["mode"]=id;
       void Set(string key,double? val)=>row[key]=Cell(val.HasValue&&double.IsFinite(val.Value)?val:null);
       void Int(string key,string source)=>row[key]=CountCell(Numeric(a,source));
       Int("rank","main_rank");row["name"]=Choice(id).Name;Int("tf","timeframe");row["state"]=a.GetProperty("enabled").GetBoolean()?"ON":"OFF";
       Set("balance",Numeric(a,"balance"));Set("equity",Numeric(a,"equity"));double? eq=Numeric(a,"equity"),baseEq=Numeric(a,"initial_equity");double? pnl=Numeric(a,"total_pnl")??(baseEq>0?eq-baseEq:null);double? ret=Numeric(a,"total_return_pct")??(baseEq>0?100*pnl/baseEq:null);
       double? days=Numeric(a,"test_duration_days");if(!days.HasValue&&Numeric(a,"run_started_ms") is double start&&start>0)days=Math.Max(0,(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-start)/86400000);Set("pnl",pnl);Set("ret",ret);Set("days",days);Set("daily",days>=1?Numeric(a,"avg_daily_return_pct")??ret/days:null);
       double? trades=Numeric(a,"trades"),wins=Numeric(a,"wins");Set("wr",trades>0?100*wins/trades:null);double? pf=Numeric(a,"profit_factor");if(!pf.HasValue&&Numeric(a,"gp")>0&&Numeric(a,"gl")==0)row["pf"]=double.PositiveInfinity;else Set("pf",pf);
       Set("dd",Numeric(a,"drawdown_pct"));Set("min",Numeric(a,"min_pct"));Set("peak",Numeric(a,"peak_pct"));Int("trades","trades");Int("wins","wins");Int("reject","rejected");Set("reserve",Numeric(a,"profit_reserve"));Set("trading",Numeric(a,"trading_capital"));row["compound"]=Field(a,"compound_mode");Set("rolling",Numeric(a,"rolling7_return_pct"));
       var ss=a.TryGetProperty("session_stats",out var ses)?ses:default;Set("usa",ss.ValueKind==JsonValueKind.Object&&ss.TryGetProperty("usa",out var u)?Numeric(u,"pnl"):null);Set("outside",ss.ValueKind==JsonValueKind.Object&&ss.TryGetProperty("outside",out var o)?Numeric(o,"pnl"):null);
       row["pos"]=Flag(a,"position");row["pending"]=Flag(a,"pending");row["watch"]=Flag(a,"watch");Int("bars","warmup_bars");row["risk"]=Field(a,"risk_halt");Set("vol",reportNumber(a,"trade_volatility_pct"));Set("hold",reportNumber(a,"avg_hold_min"));Set("openmin",openMinutes(a));row.EndEdit();if(fresh)mainTable.Rows.Add(row);
    }
    foreach(DataRow row in mainTable.Rows.Cast<DataRow>().ToArray())if(!ids.Contains((string)row["mode"]))mainTable.Rows.Remove(row);
 }
 bool polling=false,paperControlBusy=false;
 readonly CheckBox rolling7=new(){Text="Rolling 7D (unchecked = Weekly)",Checked=true,AutoSize=true};
 readonly Label compoundStatus=new(){Text="Selected account: —",AutoSize=true};
 void ShowCompoundStatus(bool loadChoice=false){
    using var d=JsonDocument.Parse(paperAccounts);
    var id=SelectedId(individualMode);
    foreach(var a in d.RootElement.EnumerateArray())if(Field(a,"mode")==id){
       var mode=Field(a,"compound_mode");
       compoundStatus.Text=$"Selected: {mode} | Trading {Field(a,"trading_capital","F2")} | Reserve {Field(a,"profit_reserve","F2")} | 7D avg {Field(a,"rolling7_return_pct","F3")}%";
       if(loadChoice && (mode=="rolling7"||mode=="weekly"))rolling7.Checked=mode=="rolling7";
       return;
    }
    compoundStatus.Text="Selected account: —";
 }
 async Task ApplyCompound(bool all){
    if(paperControlBusy)return;
    if(!all && (individualMode.SelectedItem is not ModeChoice || !SelectedId(individualMode).StartsWith("v321_main"))){MessageBox.Show("Select a MAIN account first.");return;}
    var target=all?"main":SelectedId(individualMode);
    if(MessageBox.Show($"Set {(rolling7.Checked?"Rolling 7D":"Weekly")} for {(all?"all MAIN accounts":"selected MAIN account")}? Stop and close first. Existing funds and history are retained. For a fresh 1000 + 100 reserve run, reset separately.","Compound mode",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    paperControlBusy=true;
    try{await Call("/capital/compound/"+target,new{rolling7=rolling7.Checked});await RefreshStatus();}
    finally{paperControlBusy=false;}
 }
 readonly CheckBox hideInactive=new(){Text="Hide inactive strategies",Checked=false,AutoSize=true};
 readonly ComboBox individualMode=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=470};
 readonly CheckBox rawDashboard=new(){Text="Full JSON",AutoSize=true};
 readonly ComboBox paperSort=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=125};
 readonly CheckBox rawPaper=new(){Text="Full JSON",AutoSize=true};
 readonly CheckBox pauseRefresh=new(){Text="Pause auto-refresh",Checked=true,AutoSize=true};
 string[] availableModes=Array.Empty<string>();
 readonly Dictionary<string,(string Name,string Session,string Direction,string Tf)> modeInfo=new();
 readonly List<ComboBox> analyticsModes=new();
 sealed record ModeChoice(string Id,string Name){public override string ToString()=>Name;}
 ModeChoice Choice(string id)=>new(id,modeInfo.TryGetValue(id,out var info)?info.Name:id.Replace('_',' '));
 static string SelectedId(ComboBox c)=>c.SelectedItem is ModeChoice m?m.Id:c.SelectedItem?.ToString()??"all";
 void RefreshModeInfo(JsonElement accounts){
    var ids=accounts.EnumerateArray().Select(a=>Field(a,"mode")).ToArray();
    bool changed=!ids.SequenceEqual(availableModes)||ids.Any(id=>!modeInfo.ContainsKey(id));
    foreach(var a in accounts.EnumerateArray()){
       string id=Field(a,"mode"),name=Field(a,"display_name");
       modeInfo[id]=(name=="-"?id.Replace('_',' '):name,Field(a,"session"),Field(a,"direction"),Field(a,"timeframe")+"m");
    }
    availableModes=ids;
    if(changed){UpdateModeChoices();foreach(var c in analyticsModes){var chosen=SelectedId(c);var all=c.Items.Cast<object>().Select(x=>x is ModeChoice mc?mc.Id:x.ToString()??"all").Concat(ids).Distinct().ToArray();c.BeginUpdate();c.Items.Clear();c.Items.AddRange(all.Select(Choice).Cast<object>().ToArray());c.SelectedIndex=Math.Max(0,Array.IndexOf(all,chosen));c.EndUpdate();}}
 }
 string latestStatus="";
 readonly ComboBox directionGroup=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=125};
 static string Direction(string m){foreach(var tf in new[]{"_3m","_5m","_15m"})if(m.EndsWith(tf))m=m.Substring(0,m.Length-tf.Length);if(m.EndsWith("_usa_session"))m=m.Substring(0,m.Length-12);return m.EndsWith("_long_only")?"long":m.EndsWith("_short_only")?"short":"both";}
 static string WithoutTimeframe(string m){foreach(var tf in new[]{"_3m","_5m","_15m"})if(m.EndsWith(tf))return m.Substring(0,m.Length-tf.Length);return m;}
 static readonly string[] RestoredModes={"profit_depth_long_only","profit_long_only","all_patterns_close_aggressive_depth_long_only_usa_session","all_patterns_close_depth_long_only_usa_session"};
 string SelectedGroup=>directionGroup.SelectedItem?.ToString()??"all";
 bool GroupMatches(string m){var g=SelectedGroup;if(g=="main")return m.StartsWith("v321_main");if(g=="new")return m.StartsWith("v319_")||m.StartsWith("v320_")||m.StartsWith("v321_");if(modeInfo.TryGetValue(m,out var info)&&g!="restored"){if(g=="all"||g==info.Tf||g==info.Session||g==info.Direction)return true;if(g==info.Session+"_"+info.Direction)return true;return false;}if(g=="restored")return RestoredModes.Contains(WithoutTimeframe(m));if(new[]{"1m","3m","5m","15m"}.Contains(g)){var tf=new[]{"3m","5m","15m"}.FirstOrDefault(t=>m.EndsWith("_"+t))??"1m";return tf==g;}var session=WithoutTimeframe(m).EndsWith("_usa_session")?"usa":"continuous";if(g=="all"||g==session)return true;if(g.StartsWith("usa_")||g.StartsWith("continuous_")){var parts=g.Split('_');return session==parts[0]&&Direction(m)==parts[1];}return Direction(m)==g;}
 string paperAccounts="[]";
 string paperStats="{}";
 const int EM_GETFIRSTVISIBLELINE=0x00CE,EM_LINESCROLL=0x00B6;
 [DllImport("user32.dll",CharSet=CharSet.Auto)]
 static extern IntPtr SendMessage(IntPtr hWnd,int msg,IntPtr wParam,IntPtr lParam);
 static void UpdateOutput(TextBox box,string value){
    if(box.Text==value)return;
    // Do not change keyboard focus or jump to the beginning on refresh.
    int first=box.IsHandleCreated?(int)SendMessage(box.Handle,EM_GETFIRSTVISIBLELINE,IntPtr.Zero,IntPtr.Zero):0;
    int start=box.SelectionStart,len=box.SelectionLength;
    box.Text=value;
    box.Select(Math.Min(start,box.TextLength),Math.Min(len,Math.Max(0,box.TextLength-start)));
    if(box.IsHandleCreated){
        int current=(int)SendMessage(box.Handle,EM_GETFIRSTVISIBLELINE,IntPtr.Zero,IntPtr.Zero);
        SendMessage(box.Handle,EM_LINESCROLL,IntPtr.Zero,new IntPtr(first-current));
    }
 }
 void UpdateModeChoices(){
    string? selected=SelectedId(individualMode);
    var modes=availableModes.Where(GroupMatches).ToArray();
    individualMode.BeginUpdate();
    try{
       individualMode.Items.Clear();individualMode.Items.AddRange(modes.Select(Choice).Cast<object>().ToArray());
       int index=selected==null?-1:Array.IndexOf(modes,selected);
       if(modes.Length>0)individualMode.SelectedIndex=index>=0?index:0;
    }finally{individualMode.EndUpdate();}
 }
 static bool VisibleAccount(JsonElement a)=>a.GetProperty("enabled").GetBoolean()
    ||a.GetProperty("position").ValueKind!=JsonValueKind.Null
    ||a.GetProperty("pending").ValueKind!=JsonValueKind.Null;
 static string Field(JsonElement a,string key,string format=""){
    if(!a.TryGetProperty(key,out var v)||v.ValueKind==JsonValueKind.Null)return "-";
    if(v.ValueKind==JsonValueKind.Number&&format.Length>0&&v.TryGetDouble(out var n))
        return n.ToString(format,System.Globalization.CultureInfo.InvariantCulture);
    return v.ToString();
 }
 static string Flag(JsonElement a,string key)=>a.TryGetProperty(key,out var v)&&v.ValueKind!=JsonValueKind.Null?"Y":"-";
 void RenderPaper(){
    using var doc=JsonDocument.Parse(paperAccounts);
    var all=doc.RootElement.EnumerateArray().ToArray();
    bool IsMain(JsonElement a)=>a.TryGetProperty("main_candidate",out var v)&&v.ValueKind==JsonValueKind.True;
    var mains=all.Where(IsMain).OrderBy(a=>a.GetProperty("main_rank").GetInt32()).ToArray();
    var visible=all.Where(a=>!IsMain(a)&&GroupMatches(a.GetProperty("mode").GetString()??"")&&(!hideInactive.Checked||VisibleAccount(a))).ToArray();
    paperSplit.Panel1Collapsed=rawPaper.Checked;
    if(rawPaper.Checked){UpdateOutput(paper,JsonSerializer.Serialize(mains.Concat(visible),fmt));return;}
    double Number(JsonElement a,string k)=>a.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():double.NaN;
    using var stats=JsonDocument.Parse(paperStats);
    double ReportNumber(JsonElement a,string k){
       if(!stats.RootElement.TryGetProperty("rows",out var rows)||!rows.TryGetProperty(Field(a,"mode"),out var r)||Field(r,"run_started_ms")!=Field(a,"run_started_ms"))return double.NaN;
       return Number(r,k);
    }
    double OpenMinutes(JsonElement a)=>a.TryGetProperty("position",out var p)&&p.ValueKind==JsonValueKind.Object?Math.Max(0,(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-Number(p,"entry_ms"))/60000):double.NaN;
    double Wr(JsonElement a)=>Number(a,"trades")>0?100*Number(a,"wins")/Number(a,"trades"):double.NaN;
    string F(double v)=>double.IsNaN(v)?"-":v.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
    string sortKey=paperSort.SelectedItem?.ToString()??"Return %";
    double Key(JsonElement a)=>sortKey switch {"MIN %"=>Number(a,"min_pct"),"Tipp %"=>Number(a,"peak_pct"),"Max DD %"=>Number(a,"drawdown_pct"),"WR %"=>Wr(a),"Reserve"=>Number(a,"profit_reserve"),"Volatility %"=>ReportNumber(a,"trade_volatility_pct"),"Avg hold min"=>ReportNumber(a,"avg_hold_min"),"Open min"=>OpenMinutes(a),_=>100*(Number(a,"equity")/Number(a,"initial_equity")-1)};
    visible=visible.OrderByDescending(a=>double.IsNaN(Key(a))?double.NegativeInfinity:Key(a)).ToArray();
    var text=new StringBuilder();
    text.AppendLine($"Accounts shown: {visible.Length+mains.Length} | Group: {SelectedGroup} | Full JSON: checkbox above");
    void Header()=>text.AppendLine($"{"Strategy",-105} {"Run",3} {"Balance",10} {"Equity",10} {"Return%",9} {"MIN%",9} {"Tipp%",9} {"DD%",7} {"WR%",7} {"Reserve",9} {"Vol%",8} {"Avg min",8} {"Open min",9} {"Trades",6} {"Wins",5} {"PF",7} {"Reject",6} {"Pos",3} {"Pend",4} {"Watch",5} {"Bars",5} {"Risk halt"}");
    void AccountRow(JsonElement a){
       string m=(IsMain(a)?Field(a,"main_rank")+". ":"")+Choice(Field(a,"mode")).Name;string run=a.GetProperty("enabled").GetBoolean()?"ON":"OFF";
       text.AppendLine($"{m,-105} {run,3} {Field(a,"balance","F2"),10} {Field(a,"equity","F2"),10} {F(100*(Number(a,"equity")/Number(a,"initial_equity")-1)),9} {Field(a,"min_pct","F2"),9} {Field(a,"peak_pct","F2"),9} {Field(a,"drawdown_pct","F2"),7} {F(Wr(a)),7} {Field(a,"profit_reserve","F2"),9} {F(ReportNumber(a,"trade_volatility_pct")),8} {F(ReportNumber(a,"avg_hold_min")),8} {F(OpenMinutes(a)),9} {Field(a,"trades"),6} {Field(a,"wins"),5} {Field(a,"profit_factor","F2"),7} {Field(a,"rejected"),6} {Flag(a,"position"),3} {Flag(a,"pending"),4} {Flag(a,"watch"),5} {Field(a,"warmup_bars"),5} {Field(a,"risk_halt")}");
    }
    RefreshMainGrid(mains,ReportNumber,OpenMinutes);
    text.AppendLine();text.AppendLine("Other Strategies");Header();foreach(var a in visible)AccountRow(a);
    UpdateOutput(paper,text.ToString());
 }
 void RenderDashboard(){
    if(latestStatus.Length==0)return;
    using var doc=JsonDocument.Parse(latestStatus);var root=doc.RootElement;
    if(rawDashboard.Checked){UpdateOutput(dashboard,JsonSerializer.Serialize(root,fmt));return;}
    var accounts=root.GetProperty("accounts").EnumerateArray().ToArray();
    var summary=new{
       version=root.GetProperty("version"),
       paper_only=root.GetProperty("paper_only"),
       usa_session=root.GetProperty("usa_session"),
       market=root.GetProperty("market"),
       depth_market=root.GetProperty("depth_market"),
       market_regime=root.GetProperty("market_regime"),
       hourly_regime=root.TryGetProperty("hourly_regime",out var hr)?(JsonElement?)hr:null,
       account_count=accounts.Length,
       active_count=accounts.Count(a=>a.GetProperty("enabled").GetBoolean()),
       open_positions=accounts.Count(a=>Flag(a,"position")=="Y"),
       pending_orders=accounts.Count(a=>Flag(a,"pending")=="Y"),
       completed_paper_trades=accounts.Sum(a=>a.GetProperty("trades").GetInt64()),
       hint="See Paper Trading for account statistics or enable Full JSON."
    };
    UpdateOutput(dashboard,JsonSerializer.Serialize(summary,fmt));
 }
 void RenderCurrent(){
    if(tabs.SelectedTab?.Text=="Dashboard")RenderDashboard();
    else if(tabs.SelectedTab?.Text=="Paper Trading")RenderPaper();
    else if(tabs.SelectedTab?.Text=="Trading Costs")RenderCosts();
 }

 static TextBox Output()=>new(){Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,Dock=DockStyle.Fill,Font=new Font("Consolas",10),WordWrap=false};
 static FlowLayoutPanel Bar()=>new(){Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(5)};
 static Button Button(string text,Func<Task> action){var b=new Button(){Text=text,AutoSize=true}; b.Click+=async(s,e)=>{b.Enabled=false;try{await action();}catch(Exception ex){MessageBox.Show(ex.Message,"LighterBot");}finally{b.Enabled=true;}};return b;}
 void Page(string name,TextBox output,FlowLayoutPanel? bar=null){var t=new TabPage(name);t.Controls.Add(output);if(bar!=null)t.Controls.Add(bar);tabs.TabPages.Add(t);}
 public MainForm(){Text="LighterBot V1.3.27 MAIN33 SMA Trend / ATR Cap — PAPER ONLY";Width=1200;Height=800;var top=Bar();top.Controls.Add(new Label(){Text="Backend URL",AutoSize=true});top.Controls.Add(url);top.Controls.Add(Button("Refresh",RefreshStatus));top.Controls.Add(status);top.Controls.Add(pauseRefresh);InitMainGrid();InitRegime();Controls.Add(tabs);Controls.Add(regimePanel);Controls.Add(top);
 var db=Bar();db.Controls.Add(rawDashboard);rawDashboard.CheckedChanged+=(s,e)=>RenderDashboard();Page("Dashboard",dashboard,db);
 var pb=Bar();var bulk=Bar();bulk.Controls.Add(hideInactive);hideInactive.CheckedChanged+=(s,e)=>RenderPaper();bulk.Controls.Add(rawPaper);rawPaper.CheckedChanged+=(s,e)=>RenderPaper();
 var originals=new[]{"profit","always","profit_depth","always_depth","tr_profit","tr_profit_depth","tr_hybrid_profit","tr_hybrid_profit_depth","atr5_profit","atr5_profit_depth","pattern_close_hybrid_depth","all_patterns_breakout_depth","all_patterns_close_depth","all_patterns_close_micro_depth","profitable_patterns_breakout_depth","profitable_patterns_close_depth","tr_profit_defensive_depth","tr_profit_balanced_depth","tr_hybrid_profit_defensive_depth","tr_hybrid_profit_balanced_depth","atr5_profit_defensive_depth","atr5_profit_balanced_depth","all_patterns_breakout_defensive_depth","all_patterns_breakout_balanced_depth","all_patterns_close_defensive_depth","all_patterns_close_balanced_depth","all_patterns_close_micro_defensive_depth","all_patterns_close_micro_balanced_depth","tr_profit_aggressive_depth","tr_hybrid_profit_aggressive_depth","atr5_profit_aggressive_depth","all_patterns_breakout_aggressive_depth","all_patterns_close_aggressive_depth","all_patterns_close_micro_aggressive_depth"};
 var continuousModes=originals.Concat(new[]{"hammer_harami_hybrid_depth","all_patterns_close_sideways_depth","all_patterns_breakout_sideways_depth","profit_transition","profitable_patterns_close_unknown_depth","tr_profit_unknown","tr_profit_unknown_depth","trend_adaptive_patterns_breakout_depth","trend_adaptive_patterns_close_depth","all_patterns_close_aggressive_bullish_depth","profit_transition_long_only","hammer_breakout_depth_long_only","bearish_harami_close_depth_short_only","profitable_patterns_v2_depth","trend_extended","trend_early","trend_early_slip001","trend_extended_long_only","trend_extended_slip001_long_only","trend_extended_slip0025_long_only","trend_extended_short_only","trend_extended_slip001_short_only","trend_extended_slip0025_short_only","trend_early_long_only","trend_early_slip001_long_only","trend_early_slip0025_long_only","trend_early_short_only","trend_early_slip001_short_only","trend_early_slip0025_short_only"}).ToArray();
 var allModes=new[]{"","_3m","_5m","_15m"}.SelectMany(tf=>continuousModes.Concat(RestoredModes).Select(m=>m+tf)).ToArray();
 directionGroup.Items.AddRange(new object[]{"all","main","new","restored","1m","3m","5m","15m","both","long","short","continuous","usa","usa_long","japan","japan_short"});directionGroup.SelectedIndex=0;
 availableModes=Array.Empty<string>();bulk.Controls.Add(directionGroup);directionGroup.SelectedIndexChanged+=(s,e)=>{UpdateModeChoices();RenderPaper();};
 async Task BulkAction(string group,string action){
    if(paperControlBusy)return;
    if(action=="reset"&&MessageBox.Show($"Reset {group} accounts to initial capital and start a new run? Completed trade history is retained. All selected accounts must be stopped and flat. Audit events remain.","Confirm reset",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    if(action=="close"&&MessageBox.Show($"Stop new entries and request market exits for all open positions in {group}?","Confirm close",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    paperControlBusy=true;bulk.Enabled=false;pb.Enabled=false;
    try{
        var result=await Call($"/paper/group/{group}/{action}"+(action=="reset"?"?confirm=true":""),new{});
        await RefreshStatus();using var d=JsonDocument.Parse(result);
        var skipped=d.RootElement.GetProperty("risk_halted_skipped").GetArrayLength();
        if(skipped>0)MessageBox.Show($"{skipped} risk-halted accounts were not restarted.");
        if(action=="close"&&d.RootElement.TryGetProperty("flat",out var flat)&&!flat.GetBoolean())MessageBox.Show("Close requested. Some positions/orders remain pending. Keep the service running until every position and pending order is empty; check Execution Diagnostics.");
    }finally{paperControlBusy=false;bulk.Enabled=true;pb.Enabled=true;}
 }
 foreach(var action in new[]{"start","stop","close","reset"}){
    var a=action;var caption=char.ToUpper(a[0])+a.Substring(1);
    bulk.Controls.Add(Button(caption+" All",()=>BulkAction("all",a)));
 }
 foreach(var action in new[]{"start","stop","close","reset"}){
    var a=action;var caption=char.ToUpper(a[0])+a.Substring(1);
    bulk.Controls.Add(Button(caption+" group",()=>BulkAction(SelectedGroup,a)));
 }
 pb.Controls.Add(new Label(){Text="Individual strategy",AutoSize=true});
 pb.Controls.Add(individualMode);UpdateModeChoices();individualMode.SelectedIndexChanged+=(s,e)=>ShowCompoundStatus(true);
 foreach(var action in new[]{"start","stop","close","reset"}){
    var a=action;var caption=char.ToUpper(a[0])+a.Substring(1);
    pb.Controls.Add(Button(caption+" selected",async()=>{
        if(paperControlBusy||individualMode.SelectedItem is not ModeChoice choice)return;var m=choice.Id;
        if(a=="reset"&&MessageBox.Show("Start a new paper account run at initial capital? Completed trade history is retained.","Reset",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        paperControlBusy=true;bulk.Enabled=false;pb.Enabled=false;
        try{await Call($"/paper/{m}/{a}",new{});await RefreshStatus();}
        finally{paperControlBusy=false;bulk.Enabled=true;pb.Enabled=true;}
    }));
 }
 paperSort.Items.AddRange(new[]{"Return %","MIN %","Tipp %","Max DD %","WR %","Reserve","Volatility %","Avg hold min","Open min"});paperSort.SelectedIndex=0;paperSort.SelectedIndexChanged+=(s,e)=>RenderPaper();pb.Controls.Add(paperSort);pb.Controls.Add(Button("Load statistics",async()=>{paperStats=await Call("/dashboard/stats?period=all");RenderPaper();}));var paperPage=new TabPage("Paper Trading");var mainLabel=new Label(){Text="MAIN Candidates | Total Return incl. initial reserve; Avg Daily = total / elapsed days (min. 24h)",Dock=DockStyle.Top,Height=24};paperSplit.Panel1.Controls.Add(mainGrid);paperSplit.Panel1.Controls.Add(mainLabel);paperSplit.Panel2.Controls.Add(paper);paperPage.Controls.Add(paperSplit);paperPage.Controls.Add(pb);paperPage.Controls.Add(bulk);tabs.TabPages.Add(paperPage);
 var compoundBar=Bar();compoundBar.Controls.Add(rolling7);compoundBar.Controls.Add(Button("Apply selected MAIN",()=>ApplyCompound(false)));compoundBar.Controls.Add(Button("Apply all MAIN",()=>ApplyCompound(true)));compoundBar.Controls.Add(compoundStatus);tabs.TabPages[tabs.TabPages.Count-1].Controls.Add(compoundBar);RenderPaper();
 var bb=Bar();var dataset=new TextBox(){Text="BTCUSD_bitstamp_1min_2025.csv",Width=270};var tf=new NumericUpDown(){Minimum=1,Maximum=60,Value=1};var cost=new NumericUpDown(){DecimalPlaces=5,Increment=.0005m,Maximum=5,Value=.00294m};
 var mode=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=300};mode.Items.AddRange(new object[]{"tr_profit","tr_hybrid_profit","atr5_profit","tr_compare","all_patterns_breakout_depth","all_patterns_close_depth","all_patterns_close_micro_depth","profitable_patterns_breakout_depth","profitable_patterns_close_depth","profitable_patterns_compare","all_patterns_compare","close_tp_compare","ladder_compare","tr_profit_defensive","tr_profit_balanced","tr_hybrid_profit_defensive","tr_hybrid_profit_balanced","atr5_profit_defensive","atr5_profit_balanced","tr_profit_aggressive","tr_hybrid_profit_aggressive","atr5_profit_aggressive","all_patterns_breakout_defensive_depth","all_patterns_breakout_balanced_depth","all_patterns_close_defensive_depth","all_patterns_close_balanced_depth","all_patterns_close_micro_defensive_depth","all_patterns_close_micro_balanced_depth","both","profit","always","off"});foreach(var m in originals)if(!mode.Items.Contains(m))mode.Items.Add(m);mode.SelectedIndex=0;
 var execution=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=140};execution.Items.AddRange(new object[]{"next_open","ohlc_touch"});execution.SelectedIndex=0;
 var delayed=new CheckBox(){Text="Legacy delayed entry",AutoSize=true};var legacy=new CheckBox(){Text="Legacy fills",AutoSize=true};var entryFilter=new CheckBox(){Text="TR entry filter",Checked=true,AutoSize=true};
 bb.Controls.AddRange(new Control[]{dataset,new Label(){Text="TF (min)",AutoSize=true},tf,new Label(){Text="Total cost %",AutoSize=true},cost,mode,execution,delayed,legacy,entryFilter});
 object Request(string name)=>new{dataset=name,timeframe=(int)tf.Value,cost_pct=cost.Value,mode=mode.Text,delay_entry=delayed.Checked,legacy_fills=legacy.Checked,tr_execution=execution.Text,tr_entry_filter=entryFilter.Checked};
 bb.Controls.Add(Button("Datasets",async()=>back.Text=await Call("/datasets")));
 bb.Controls.Add(Button("Run selected",async()=>{back.Text="Running…";back.Text=await Call("/backtest",Request(dataset.Text));}));
 bb.Controls.Add(Button("Run all years",async()=>{
    var names=JsonSerializer.Deserialize<string[]>(await Call("/datasets"))??Array.Empty<string>();
    var annual=names.Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"^BTCUSD_bitstamp_1min_[0-9]{4}\.csv$")).OrderBy(n=>n).ToArray();
    if(annual.Length==0){back.Text="No annual datasets found.";return;}
    // Snapshot UI parameters once so the annual comparison stays consistent.
    var selectedMode=mode.Text;var selectedTf=(int)tf.Value;var selectedCost=cost.Value;var selectedExec=execution.Text;var selectedDelay=delayed.Checked;var selectedLegacy=legacy.Checked;var selectedEntryFilter=entryFilter.Checked;
    back.Clear();foreach(var name in annual){back.AppendText($"Running {name}…\r\n");try{
      var json=await Call("/backtest",new{dataset=name,timeframe=selectedTf,cost_pct=selectedCost,mode=selectedMode,delay_entry=selectedDelay,legacy_fills=selectedLegacy,tr_execution=selectedExec,tr_entry_filter=selectedEntryFilter});
      using var d=JsonDocument.Parse(json);back.AppendText(json+"\r\n\r\n");
    }catch(Exception ex){back.AppendText("ERROR: "+ex.Message+"\r\n");}}
 }));Page("Backtest",back,bb);
 config.ReadOnly=false;var cb=Bar();cb.Controls.Add(Button("Load settings",async()=>config.Text=await Call("/settings")));cb.Controls.Add(Button("Apply JSON",async()=>{using var d=JsonDocument.Parse(config.Text);config.Text=await Call("/settings",d.RootElement.Clone());}));Page("Strategy Settings",config,cb);
 var hb=Bar();hb.Controls.Add(Button("Load trades",async()=>history.Text=await Call("/trades")));hb.Controls.Add(Button("Load rejected",async()=>history.Text=await Call("/rejected?limit=100")));hb.Controls.Add(Button("Load executions",async()=>history.Text=await Call("/executions?limit=100")));Page("Trade History",history,hb);var mb=Bar();mb.Controls.Add(Button("Load market data",async()=>market.Text=await Call("/market")));Page("Market Data",market,mb);
 AddCostsPage();
 AddAnalyticsPage("Trading Analytics",allModes,false);
 AddAnalyticsPage("Execution Diagnostics",allModes,true);
 tabs.SelectedIndexChanged+=(s,e)=>RenderCurrent();timer.Tick+=async(s,e)=>{if(!pauseRefresh.Checked)await RefreshStatus();};Shown+=async(s,e)=>{timer.Start();await RefreshStatus();};FormClosed+=(s,e)=>{timer.Stop();http.Dispose();};}
 void AddAnalyticsPage(string title,string[] modes,bool diagnostics){
    var page=new TabPage(title);var bar=Bar();
    ComboBox Select(string[] items,int width){var c=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=width};c.Items.AddRange(items);c.SelectedIndex=0;return c;}
    var mode=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=420};mode.Items.AddRange(new[]{"all"}.Concat(modes).Select(Choice).Cast<object>().ToArray());mode.SelectedIndex=0;analyticsModes.Add(mode);var group=Select(new[]{"all","new","1m","3m","5m","15m","both","long","short","continuous","usa","japan"},95);var side=Select(new[]{"all","long","short"},90);
    var interval=Select(new[]{"60","15"},65);var breakdown=Select(new[]{"timeline","hour_of_day","weekday_hour","regime","session"},135);var tf=Select(new[]{"1m_ma","3m_ma","5m_ma","15m_ma","1m","3m","5m","15m"},85);
    TimeZoneInfo tz=TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");
    var today=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,tz).Date;
    var from=new DateTimePicker(){Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd",Value=today.AddDays(-1),Width=115};
    var to=new DateTimePicker(){Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd",Value=today.AddDays(1),Width=115};
    var combine=new CheckBox(){Text="Combine modes",AutoSize=true};
    var grid=new DataGridView(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,RowHeadersVisible=false};
    var info=new TextBox(){Dock=DockStyle.Bottom,Height=105,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical};
    var chart=new Panel(){Dock=DockStyle.Top,Height=180,BackColor=Color.White};
    var chartRows=new List<(string Bucket,double Long,double Short,double Pnl)>();
    chart.Paint+=(sender,args)=>{
        var g=args.Graphics;int w=chart.ClientSize.Width,h=chart.ClientSize.Height;if(w<150||h<100)return;
        using var font=new Font("Segoe UI",8);using var axis=new Pen(Color.Gray);using var longBrush=new SolidBrush(Color.SeaGreen);using var shortBrush=new SolidBrush(Color.SteelBlue);using var lossBrush=new SolidBrush(Color.IndianRed);
        var values=chartRows.TakeLast(48).ToArray();g.DrawString("Entry fills (long green / short blue) and realized P&L (USDC); last 48 buckets; combined paper counts",font,Brushes.Black,5,4);
        if(values.Length==0)return;float dx=(w-85f)/values.Length;double maxCount=Math.Max(1,values.Max(v=>Math.Max(v.Long,v.Short)));double maxPnl=Math.Max(.000001,values.Max(v=>Math.Abs(v.Pnl)));
        float y1=75,y2=124;g.DrawLine(axis,65,y1,w-5,y1);g.DrawLine(axis,65,y2,w-5,y2);g.DrawString(maxCount.ToString("0"),font,Brushes.Black,3,20);g.DrawString(maxPnl.ToString("0.##"),font,Brushes.Black,3,88);g.DrawString((-maxPnl).ToString("0.##"),font,Brushes.Black,3,145);
        for(int i=0;i<values.Length;i++){var v=values[i];float x=65+i*dx;float a=(float)(50*v.Long/maxCount),b=(float)(50*v.Short/maxCount),p=(float)(31*v.Pnl/maxPnl);g.FillRectangle(longBrush,x,y1-a,Math.Max(1,dx*.42f),a);g.FillRectangle(shortBrush,x+dx*.44f,y1-b,Math.Max(1,dx*.42f),b);g.FillRectangle(p>=0?longBrush:lossBrush,x,p>=0?y2-p:y2,Math.Max(1,dx*.83f),Math.Abs(p));if(i==0||i==values.Length-1||i%Math.Max(1,values.Length/5)==0){var label=v.Bucket.Length>=16&&v.Bucket.Contains("T")?v.Bucket.Substring(11,5):v.Bucket;g.DrawString(label,font,Brushes.Black,Math.Min(x,w-50),h-17);}}
    };
    void Add(string name,Control c){bar.Controls.Add(new Label(){Text=name,AutoSize=true});bar.Controls.Add(c);}
    Add("From (EE)",from);Add("To (exclusive)",to);Add("Strategy",mode);Add("Account group",group);Add("Trade side",side);Add("Minutes",interval);Add("Group by",breakdown);Add("Regime TF",tf);bar.Controls.Add(combine);
    long Ms(DateTime value)=>new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value.Date,DateTimeKind.Unspecified),tz)).ToUnixTimeMilliseconds();
    string PathFor(string format)=>$"/analytics?start_ms={Ms(from.Value)}&end_ms={Ms(to.Value)}&mode={Uri.EscapeDataString(SelectedId(mode))}&group={group.Text}&direction={side.Text}&bucket={interval.Text}&breakdown={breakdown.Text}&tf={tf.Text}&combine={combine.Checked.ToString().ToLowerInvariant()}&format={format}";
    string[] cols=diagnostics?new[]{"bucket","mode","side","entry_attempts","entry_fills","rejected","entry_reject_pct","buy_rejected","sell_rejected","buy_fills","sell_fills","buy_failed_exits","sell_failed_exits","exit_fills","partial_exit_fills","diagnostic_trades","exit_orders_attempts","exit_orders_failed_attempts","entry_delay_mean","exit_delay_mean","exit_fill_delay_mean","entry_spread_mean","entry_slippage_mean","entry_quote_age_mean","exit_spread_mean","exit_slippage_mean","exit_quote_age_mean","exit_available_qty_mean","exit_requested_qty_mean","stop_overshoot_mean"}:new[]{"bucket","mode","side","entry_fills","entries","completed","wins","win_pct","trade_volatility_pct","avg_hold_min","pnl","gross_profit","gross_loss","profit_factor","rejected","entry_reject_pct","buy_fills","sell_fills"};
    if(!diagnostics)cols=cols.Concat(new[]{"entry_ma20_slope_pct_mean","entry_ma50_slope_pct_mean","entry_ma100_slope_pct_mean","entry_price_distance_ma20_pct_mean","entry_price_distance_ma50_pct_mean","entry_price_distance_ma100_pct_mean","entry_ma20_vs_ma50_pct_mean","entry_ma50_vs_ma100_pct_mean","entry_ma_spread_pct_mean","exit_ma20_slope_pct_mean","exit_ma50_slope_pct_mean","exit_ma100_slope_pct_mean"}).ToArray();
    bar.Controls.Add(Button("Load",async()=>{
      info.Text="Loading…";using var doc=JsonDocument.Parse(await Call(PathFor("json")));var root=doc.RootElement;
      var table=new System.Data.DataTable();foreach(var c in cols)table.Columns.Add(c,c=="bucket"||c=="mode"||c=="side"?typeof(string):typeof(double));
      foreach(var item in root.GetProperty("rows").EnumerateArray()){
        var row=table.NewRow();foreach(var c in cols)if(item.TryGetProperty(c,out var v)&&v.ValueKind!=JsonValueKind.Null){if(v.ValueKind==JsonValueKind.Number)row[c]=v.GetDouble();else if(v.ValueKind==JsonValueKind.String)row[c]=c=="mode"?Choice(v.GetString()??"").Name:v.GetString()??"";}table.Rows.Add(row);
      }
      chartRows=root.GetProperty("rows").EnumerateArray().GroupBy(x=>x.GetProperty("bucket").GetString()??"").OrderBy(x=>x.Key).Select(x=>(x.Key,x.Where(v=>v.GetProperty("side").GetString()=="long").Sum(v=>v.GetProperty("entry_fills").GetDouble()),x.Where(v=>v.GetProperty("side").GetString()=="short").Sum(v=>v.GetProperty("entry_fills").GetDouble()),x.Sum(v=>v.GetProperty("pnl").GetDouble()))).ToList();chart.Invalidate();
      grid.DataSource=table;foreach(DataGridViewColumn col in grid.Columns)if(col.ValueType==typeof(double))col.DefaultCellStyle.Format="0.######";
      info.Text=root.GetProperty("notes").GetString()+"\r\nLegacy completed trades without exit diagnostics: "+root.GetProperty("legacy_completed_without_exit_diagnostics").GetInt32()+"\r\nFailure reasons: "+root.GetProperty("failure_reasons").GetRawText();
    }));
    bar.Controls.Add(Button("CSV export",async()=>{
      using var dlg=new SaveFileDialog(){Filter="CSV files|*.csv",FileName=diagnostics?"execution_diagnostics.csv":"trading_analytics.csv"};if(dlg.ShowDialog()!=DialogResult.OK)return;
      using var response=await http.GetAsync(url.Text.TrimEnd('/')+PathFor("csv"));response.EnsureSuccessStatusCode();await System.IO.File.WriteAllBytesAsync(dlg.FileName,await response.Content.ReadAsByteArrayAsync());
    }));
    if(diagnostics)bar.Controls.Add(Button("Pending exits / market regime",async()=>info.Text=await Call("/analytics/pending")));
    page.Controls.Add(grid);page.Controls.Add(info);if(!diagnostics)page.Controls.Add(chart);page.Controls.Add(bar);tabs.TabPages.Add(page);
 }
 async Task<string> Call(string path,object? payload=null){var endpoint=url.Text.TrimEnd('/')+path;using var r=payload==null?await http.GetAsync(endpoint):await http.PostAsJsonAsync(endpoint,payload);var text=await r.Content.ReadAsStringAsync();if(!r.IsSuccessStatusCode)throw new Exception($"HTTP {(int)r.StatusCode}: {text}");using var doc=JsonDocument.Parse(text);return JsonSerializer.Serialize(doc.RootElement,fmt);}
 async Task RefreshStatus(){if(polling)return;polling=true;try{var s=await http.GetStringAsync(url.Text.TrimEnd('/')+"/status");using var d=JsonDocument.Parse(s);var accounts=d.RootElement.GetProperty("accounts");paperAccounts=accounts.GetRawText();RefreshModeInfo(accounts);ShowCompoundStatus();latestStatus=s;RenderRegime(d.RootElement);RenderCurrent();status.Text="Backend connected | PAPER ONLY";}catch(Exception ex){RenderRegime(default);status.Text="Offline: "+ex.Message;}finally{polling=false;}}
}
