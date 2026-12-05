# LighterBot V1 — PAPER ONLY

Eraldi projekt StockBot V8 kõrval. **Ei saada pärisordereid ega vaja walleti/API privaatvõtmeid.**

## Windowsi C# projekt

Ava ZIP-ist lahti pakitud `LighterBot_Windows/LighterBot.csproj` Visual Studios. Ubuntu backend on eraldi paketis `LighterBot_Ubuntu.zip`. Windows ei vaja Pythonit, SQLite andmebaasi ega BTC CSV-faili.

## Ühendamine ja käivitamine

Ava PowerShell ja loo SSH tunnel (asenda kasutaja ning serveri aadress):

```powershell
ssh -N -L 8001:127.0.0.1:8001 kasutaja@SERVER_IP
```

Hoia see aken avatuna. PuTTY puhul SSH > Tunnels: Source port 8001, Destination 127.0.0.1:8001, Local, Add. Ära ava porti 8001 internetti, HTTP API ei sisalda autentimist.

Paigalda .NET 8 SDK või Visual Studio koos .NET desktop development töökoormusega. Ava `LighterBot.csproj` ja käivita F5. Alternatiiv Windowsi terminalis:

```powershell
dotnet run
```

## 3. Kasutamine

Dashboard näitab turuühendust, bid/ask, spreadi ja mõlemat kontot. Market Data lehel saab laadida viimased 300 hinnasämplit ja suletud küünalt. Paper Trading lehel Start Profit või Always (või mõlemad). Stop peatab uued sisenemised, kuid jätab olemasoleva positsiooni kaitse aktiivseks. Close peatab sisenemised ja ajastab paper-market väljumise; Reset kustutab selle konto tehingud, lubatud ainult suletud positsiooniga. Pärast serveri restarti on uued sisenemised peatatud; avatud virtuaalpositsioon säilib. Feed'i katkemisel ei sünteesita täitmisi. Esimene osaline minut jäetakse kõrvale ja oodatakse vähemalt kolme täielikku küünalt.

Backtest: vali failinimi (serveri data kaustas), timeframe (60 jagaja), kogukulu protsent; Run both. `Legacy fills` taastab võrdlustesti ajaloolise TP täitmismudeli. `Delayed entry` viivitab sisenemist järgmise minuti avamiseni, see ei modelleeri 300 ms. Strategy Settings: Load settings, muuda JSON-i, Apply JSON; enne tuleb kontod peatada, sulgeda ja reset'ida. `extra_slip_pct` on lisalibisemine *ühe orderi kohta* paper trading'us, bid/ask spread on juba hinnas. Backtesti `cost_pct` on mõlema tehingupoole kogukulu, millele lisandub seadete börsitasu per side. Hoia leverage 1× (koodis fikseeritud).

## Piirangud

C# lähtekoodi ei ole siin kompileeritud (.NET SDK puudub). V1 kasutab JSON-vaateid; graafikud puuduvad. Backtest ja paper trading töötavad Ubuntu serveris. Reaalajas Lighteri ühendus vajab serveris kontrolli.
