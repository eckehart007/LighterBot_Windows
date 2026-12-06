using System.Text.Json;
using System.Net.Http.Json;
using System.Drawing;
namespace LighterBot;
static class Program {
 [STAThread] static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainForm());}
}
class MainForm:Form {
 readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(30)};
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
 public MainForm(){Text="LighterBot V1.3 — PAPER ONLY";Width=1200;Height=800;var top=Bar();top.Controls.Add(new Label(){Text="Backend URL",AutoSize=true});top.Controls.Add(url);top.Controls.Add(Button("Refresh",RefreshStatus));top.Controls.Add(status);Controls.Add(tabs);Controls.Add(top);
 Page("Dashboard",dashboard);
 var pb=Bar();foreach(var strategyMode in new[]{"profit","always","profit_depth","always_depth","tr_profit","tr_profit_depth"})foreach(var act in new[]{"start","stop","close","reset"}){var m=strategyMode;var a=act;pb.Controls.Add(Button(m+" "+a,async()=>{if(a=="reset"&&MessageBox.Show("Delete this paper account history?","Reset",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;await Call($"/paper/{m}/{a}",new{});await RefreshStatus();}));}Page("Paper Trading",paper,pb);
 var bb=Bar();var dataset=new TextBox(){Text="BTCUSD_bitstamp_1min_2025.csv",Width=270};var tf=new NumericUpDown(){Minimum=1,Maximum=60,Value=1};var cost=new NumericUpDown(){DecimalPlaces=5,Increment=.0005m,Maximum=5,Value=.00294m};
 var mode=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=125};mode.Items.AddRange(new object[]{"tr_profit","both","profit","always","off"});mode.SelectedIndex=0;
 var execution=new ComboBox(){DropDownStyle=ComboBoxStyle.DropDownList,Width=140};execution.Items.AddRange(new object[]{"next_open","ohlc_touch"});execution.SelectedIndex=0;
 var delayed=new CheckBox(){Text="Legacy delayed entry",AutoSize=true};var legacy=new CheckBox(){Text="Legacy fills",AutoSize=true};
 bb.Controls.AddRange(new Control[]{dataset,new Label(){Text="TF (min)",AutoSize=true},tf,new Label(){Text="Total cost %",AutoSize=true},cost,mode,execution,delayed,legacy});
 object Request(string name)=>new{dataset=name,timeframe=(int)tf.Value,cost_pct=cost.Value,mode=mode.Text,delay_entry=delayed.Checked,legacy_fills=legacy.Checked,tr_execution=execution.Text};
 bb.Controls.Add(Button("Datasets",async()=>back.Text=await Call("/datasets")));
 bb.Controls.Add(Button("Run selected",async()=>{back.Text="Running…";back.Text=await Call("/backtest",Request(dataset.Text));}));
 bb.Controls.Add(Button("Run all years",async()=>{
    var names=JsonSerializer.Deserialize<string[]>(await Call("/datasets"))??Array.Empty<string>();
    var annual=names.Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"^BTCUSD_bitstamp_1min_[0-9]{4}\.csv$")).OrderBy(n=>n).ToArray();
    if(annual.Length==0){back.Text="No annual datasets found.";return;}
    // Snapshot UI parameters once so the annual comparison stays consistent.
    var selectedMode=mode.Text;var selectedTf=(int)tf.Value;var selectedCost=cost.Value;var selectedExec=execution.Text;var selectedDelay=delayed.Checked;var selectedLegacy=legacy.Checked;
    back.Clear();foreach(var name in annual){back.AppendText($"Running {name}…\r\n");try{
      var json=await Call("/backtest",new{dataset=name,timeframe=selectedTf,cost_pct=selectedCost,mode=selectedMode,delay_entry=selectedDelay,legacy_fills=selectedLegacy,tr_execution=selectedExec});
      using var d=JsonDocument.Parse(json);back.AppendText(json+"\r\n\r\n");
    }catch(Exception ex){back.AppendText("ERROR: "+ex.Message+"\r\n");}}
 }));Page("Backtest",back,bb);
 config.ReadOnly=false;var cb=Bar();cb.Controls.Add(Button("Load settings",async()=>config.Text=await Call("/settings")));cb.Controls.Add(Button("Apply JSON",async()=>{using var d=JsonDocument.Parse(config.Text);config.Text=await Call("/settings",d.RootElement.Clone());}));Page("Strategy Settings",config,cb);
 var hb=Bar();hb.Controls.Add(Button("Load trades",async()=>history.Text=await Call("/trades")));hb.Controls.Add(Button("Load rejected",async()=>history.Text=await Call("/rejected?limit=100")));hb.Controls.Add(Button("Load executions",async()=>history.Text=await Call("/executions?limit=100")));Page("Trade History",history,hb);var mb=Bar();mb.Controls.Add(Button("Load market data",async()=>market.Text=await Call("/market")));Page("Market Data",market,mb);
 timer.Tick+=async(s,e)=>await RefreshStatus();timer.Start();Shown+=async(s,e)=>await RefreshStatus();FormClosed+=(s,e)=>{timer.Stop();http.Dispose();};}
 async Task<string> Call(string path,object? payload=null){var endpoint=url.Text.TrimEnd('/')+path;using var r=payload==null?await http.GetAsync(endpoint):await http.PostAsJsonAsync(endpoint,payload);var text=await r.Content.ReadAsStringAsync();if(!r.IsSuccessStatusCode)throw new Exception($"HTTP {(int)r.StatusCode}: {text}");using var doc=JsonDocument.Parse(text);return JsonSerializer.Serialize(doc.RootElement,fmt);}
 async Task RefreshStatus(){if(polling)return;polling=true;try{var s=await Call("/status");dashboard.Text=s;using var d=JsonDocument.Parse(s);paper.Text=JsonSerializer.Serialize(d.RootElement.GetProperty("accounts"),fmt);status.Text="Backend connected | PAPER ONLY";}catch(Exception ex){status.Text="Offline: "+ex.Message;}finally{polling=false;}}
}
