using System.Text.Json;
using System.Net.Http.Json;
using System.Drawing;
namespace LighterBot;
static class Program {
 [STAThread] static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainForm());}
}
class MainForm:Form {
 readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(5)};
 readonly TextBox url=new(){Text="http://127.0.0.1:8001",Width=260};
 readonly Label status=new(){AutoSize=true,Text="Disconnected"};
 readonly TabControl tabs=new(){Dock=DockStyle.Fill};
 readonly System.Windows.Forms.Timer timer=new(){Interval=2000};
 readonly JsonSerializerOptions fmt=new(){WriteIndented=true};
 readonly TextBox dashboard=Output(),paper=Output(),history=Output(),market=Output(),back=Output(),config=Output();
 bool polling=false;
 static TextBox Output()=>new(){Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,Dock=DockStyle.Fill,Font=new Font("Consolas",10),WordWrap=false};
 static FlowLayoutPanel Bar()=>new(){Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(5)};
 static Button Button(string text,Func<Task> action){var b=new Button(){Text=text,AutoSize=true}; b.Click+=async(s,e)=>{b.Enabled=false;try{await action();}catch(Exception ex){MessageBox.Show(ex.Message,"LighterBot");}finally{b.Enabled=true;}};return b;}
 void Page(string name,TextBox output,FlowLayoutPanel? bar=null){var t=new TabPage(name);t.Controls.Add(output);if(bar!=null)t.Controls.Add(bar);tabs.TabPages.Add(t);}
 public MainForm(){Text="LighterBot V1 — PAPER ONLY";Width=1200;Height=800;var top=Bar();top.Controls.Add(new Label(){Text="Backend URL",AutoSize=true});top.Controls.Add(url);top.Controls.Add(Button("Refresh",RefreshStatus));top.Controls.Add(status);Controls.Add(tabs);Controls.Add(top);
 Page("Dashboard",dashboard);
 var pb=Bar();foreach(var mode in new[]{"profit","always","profit_depth","always_depth"})foreach(var act in new[]{"start","stop","close","reset"}){var m=mode;var a=act;pb.Controls.Add(Button(m+" "+a,async()=>{if(a=="reset"&&MessageBox.Show("Delete this paper account history?","Reset",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;await Call($"/paper/{m}/{a}",new{});await RefreshStatus();}));}Page("Paper Trading",paper,pb);
 var bb=Bar();var dataset=new TextBox(){Text="BTCUSD_bitstamp_1min_2025.csv",Width=270};var tf=new NumericUpDown(){Minimum=1,Maximum=60,Value=1};var cost=new NumericUpDown(){DecimalPlaces=4,Increment=.005m,Maximum=5,Value=.01m};var delayed=new CheckBox(){Text="Delayed entry",AutoSize=true};var legacy=new CheckBox(){Text="Legacy fills",AutoSize=true};bb.Controls.AddRange(new Control[]{dataset,new Label(){Text="TF (min)",AutoSize=true},tf,new Label(){Text="Total cost %",AutoSize=true},cost,delayed,legacy});bb.Controls.Add(Button("Datasets",async()=>back.Text=await Call("/datasets")));bb.Controls.Add(Button("Run both",async()=>{back.Text="Running…";back.Text=await Call("/backtest",new{dataset=dataset.Text,timeframe=(int)tf.Value,cost_pct=cost.Value,mode="both",delay_entry=delayed.Checked,legacy_fills=legacy.Checked});}));Page("Backtest",back,bb);
 config.ReadOnly=false;var cb=Bar();cb.Controls.Add(Button("Load settings",async()=>config.Text=await Call("/settings")));cb.Controls.Add(Button("Apply JSON",async()=>{using var d=JsonDocument.Parse(config.Text);config.Text=await Call("/settings",d.RootElement.Clone());}));Page("Strategy Settings",config,cb);
 var hb=Bar();hb.Controls.Add(Button("Load trades",async()=>history.Text=await Call("/trades")));hb.Controls.Add(Button("Load rejected",async()=>history.Text=await Call("/rejected?limit=100")));hb.Controls.Add(Button("Load executions",async()=>history.Text=await Call("/executions?limit=100")));Page("Trade History",history,hb);var mb=Bar();mb.Controls.Add(Button("Load market data",async()=>market.Text=await Call("/market")));Page("Market Data",market,mb);
 timer.Tick+=async(s,e)=>await RefreshStatus();timer.Start();Shown+=async(s,e)=>await RefreshStatus();FormClosed+=(s,e)=>{timer.Stop();http.Dispose();};}
 async Task<string> Call(string path,object? payload=null){var endpoint=url.Text.TrimEnd('/')+path;using var r=payload==null?await http.GetAsync(endpoint):await http.PostAsJsonAsync(endpoint,payload);var text=await r.Content.ReadAsStringAsync();if(!r.IsSuccessStatusCode)throw new Exception($"HTTP {(int)r.StatusCode}: {text}");using var doc=JsonDocument.Parse(text);return JsonSerializer.Serialize(doc.RootElement,fmt);}
 async Task RefreshStatus(){if(polling)return;polling=true;try{var s=await Call("/status");dashboard.Text=s;using var d=JsonDocument.Parse(s);paper.Text=JsonSerializer.Serialize(d.RootElement.GetProperty("accounts"),fmt);status.Text="Backend connected | PAPER ONLY";}catch(Exception ex){status.Text="Offline: "+ex.Message;}finally{polling=false;}}
}
